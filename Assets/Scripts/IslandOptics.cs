using System;
using UnityEngine;
using UnityEngine.Rendering;

// Only the world camera owns this pass. In particular the oblique pond camera
// must never collect the light's shadow atlas or inherit the portrait lens.
[ExecuteAlways,DisallowMultipleComponent,RequireComponent(typeof(Camera))]
public sealed class IslandOptics : MonoBehaviour {
    [Flags] public enum Effects { None=0, Sun=1, Surfaces=2, Ponds=4, Air=8, Portrait=16, All=31 }
    public Effects Features {get;set;}=Effects.All;
    internal bool Has(Effects effect)=>(Features&effect)!=0;
    internal static bool Available(Effects effect){
        int quality=QualitySettings.GetQualityLevel();
        if(effect==Effects.Air)return true;
        if(effect==Effects.Surfaces)return quality>=1;
        if(quality<2)return false;
        if(effect==Effects.Ponds)return true;
        if(effect==Effects.Sun && (!SystemInfo.supportsShadows || QualitySettings.shadows==ShadowQuality.Disable))return false;
        return SystemInfo.graphicsShaderLevel>=35 && SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.Depth) &&
            SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf);
    }
    Camera eye;
    Material lens;
    Texture2D relief;
    static readonly int AtlasReliefID=Shader.PropertyToID("_GrainAtlas");
    static readonly int FinishID=Shader.PropertyToID("_Handwork");
    Light key,hook;
    RenderTexture shafts;
    CommandBuffer atlas,integrate;
    bool requestedDepth;
#if UNITY_EDITOR
    public RenderTexture SunSamples=>shafts;
#endif
    float sun,aperture,focus,radius;
    bool focusedSpeaker;
    static readonly int LensID=Shader.PropertyToID("_PortraitLens");
    static readonly int BokehID=Shader.PropertyToID("_Bokeh");
#if UNITY_EDITOR
    public float FocusMetres=>focus;
    public float BlurRadius=>radius;
#endif
    static readonly int DistanceID=Shader.PropertyToID("_AerialWeight");
    static readonly int PathID=Shader.PropertyToID("_SunPath");
    static readonly int OriginID=Shader.PropertyToID("_LensOrigin");
    static readonly int ForwardID=Shader.PropertyToID("_RayAhead");
    static readonly int RightID=Shader.PropertyToID("_RaySide");
    static readonly int UpID=Shader.PropertyToID("_RayRise");
    static readonly int AtlasID=Shader.PropertyToID("_LightAtlas");
    static readonly int ScatterID=Shader.PropertyToID("_Scattered");
    static readonly int MarchID=Shader.PropertyToID("_March");

    void OnEnable(){eye=GetComponent<Camera>();}
    void Portrait(Spirit hero,bool allow,Vector3? speaker,float speed,int mode,float dt){
        radius=0;
        if(!allow || !Has(Effects.Portrait) || eye.orthographic ||
           (!speaker.HasValue && (!hero.root.gameObject.activeInHierarchy || speed>1.62f || (mode!=0 && mode!=2)))){
            aperture=0;return;
        }
        Vector3 target=speaker??hero.CostumeRig.Eyes;
        Vector3 screen=eye.WorldToViewportPoint(target);
        if(screen.x<.02f || screen.x>.98f || screen.y<.03f || screen.y>.97f || screen.z<.28f || screen.z>4.25f){
            aperture=0;return;
        }
        float strength=1;
        if(!speaker.HasValue){
            // On the ordinary boom only open the iris when orbiting to see
            // the traveller's face. Never soften obstacles behind their back.
            float front=Vector3.Dot(hero.root.forward,(transform.position-target).normalized);
            strength=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.045f,.59f,front))*
                Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.62f,.42f,speed))*
                Mathf.SmoothStep(0,1,Mathf.InverseLerp(4.25f,3.25f,screen.z));
        }
        if(focusedSpeaker!=speaker.HasValue)aperture=0;
        focusedSpeaker=speaker.HasValue;
        aperture=Mathf.MoveTowards(aperture,strength,Mathf.Max(0,dt)*6.9f);
        focus=screen.z; // axial distance, not Euclidean distance to the actor
        const float sensor=.024f;
        float focal=.5f*sensor/Mathf.Tan(.5f*eye.fieldOfView*Mathf.Deg2Rad);
        float fNumber=speaker.HasValue?1.29f:1.45f;
        float pixels=.5f*eye.pixelHeight*focal*focal/(sensor*fNumber*Mathf.Max(.058f,focus-focal));
        radius=Mathf.Min(eye.pixelHeight*.019f,Mathf.Min(26,pixels))*aperture;
        if(radius<.64f)radius=0;
    }
    internal void Frame(Spirit hero,bool portraits,Vector3? speaker,float speed,int mode,float dt){
        if(!eye)eye=GetComponent<Camera>();
        bool physical=Has(Effects.Surfaces) && Available(Effects.Surfaces);
        if(physical && !relief){
            relief=IslandReliefMap.Create();
            Shader.SetGlobalTexture(AtlasReliefID,relief);
        }
        Shader.SetGlobalFloat(FinishID,physical?1:0);
        float air=Mathf.Clamp01(1-Shader.GetGlobalFloat("_WaterView"));
        Shader.SetGlobalFloat(DistanceID,Has(Effects.Air)?air:0);
        float height=transform.position.y-Shader.GetGlobalVector("_IslandOrigin").y;
        int island=Mathf.RoundToInt(Shader.GetGlobalFloat("_IslandNumber"));
        key=RenderSettings.sun;
        bool depth=(Has(Effects.Portrait) || Has(Effects.Sun)) && Available(Effects.Portrait);
        sun=0;
        if(Has(Effects.Sun) && depth && key && key.enabled && key.shadows!=LightShadows.None &&
           QualitySettings.shadows!=ShadowQuality.Disable && SystemInfo.supportsShadows &&
           island>=0 && island<6 && !eye.orthographic){
            sun=air*Shader.GetGlobalFloat("_IslandPresence")*(1-.31f*Shader.GetGlobalFloat("_OpenSky"))*
                Mathf.SmoothStep(0,1,Mathf.InverseLerp(30,8,height))*(island==5?.24f:1);
        }
        if(sun<.012f)sun=0;
        Portrait(hero,depth && portraits && air>.97f,speaker,speed,mode,dt);
        if(sun==0 && radius==0){enabled=false;return;}
        if(!lens){
            var shader=Resources.Load<Shader>("IslandLens");
            if(!shader||!shader.isSupported){enabled=false;return;}
            lens=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
        }
        enabled=true;
        Shader.SetGlobalFloat(PathID,sun);
    }

    // The callbacks are scoped to this camera's render. AfterShadowMap exposes
    // the depth atlas. AfterScreenspaceMask still has the corresponding split
    // spheres and light matrices, even when a different camera drew first.
    void OnPreCull(){
        Detach();
        if(!lens)return;
        if((eye.depthTextureMode&DepthTextureMode.Depth)==0){
            eye.depthTextureMode|=DepthTextureMode.Depth;
            requestedDepth=true;
        }
        if(!key || sun<=0){ReleaseField();return;}
        int divisor=QualitySettings.GetQualityLevel()>=4?3:4;
        int w=Mathf.Clamp((eye.pixelWidth+divisor-1)/divisor,1,800);
        int h=Mathf.Clamp((eye.pixelHeight+divisor-1)/divisor,1,600);
        if(!shafts || shafts.width!=w || shafts.height!=h){
            ReleaseField();
            var format=SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RGHalf)?
                RenderTextureFormat.RGHalf:RenderTextureFormat.ARGBHalf;
            shafts=new RenderTexture(w,h,0,format,RenderTextureReadWrite.Linear){
                name="Grove | single scattering",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,
                hideFlags=HideFlags.HideAndDontSave};
            shafts.Create();
            atlas=new CommandBuffer{name="Grove | sun visibility"};
            atlas.SetGlobalTexture(AtlasID,BuiltinRenderTextureType.CurrentActive);
            integrate=new CommandBuffer{name="Grove | integrate atmosphere"};
            integrate.Blit(BuiltinRenderTextureType.None,shafts,lens,0);
            lens.SetTexture(ScatterID,shafts);
        }
        var previous=RenderTexture.active;
        RenderTexture.active=shafts;
        GL.Clear(false,true,Color.clear); // Also cover a frame with no casters.
        RenderTexture.active=previous;
        float half=Mathf.Tan(eye.fieldOfView*Mathf.Deg2Rad*.5f);
        var tr=transform;
        lens.SetVector(OriginID,tr.position);
        lens.SetVector(ForwardID,tr.forward);
        lens.SetVector(RightID,tr.right*(eye.aspect*half));
        lens.SetVector(UpID,tr.up*half);
        lens.SetVector(MarchID,new Vector4(divisor==3?38:22,Mathf.Min(32,QualitySettings.shadowDistance*.91f),
            QualitySettings.shadowCascades,QualitySettings.shadowProjection==ShadowProjection.StableFit?1:0));
        hook=key;
        hook.AddCommandBuffer(LightEvent.AfterShadowMap,atlas);
        hook.AddCommandBuffer(LightEvent.AfterScreenspaceMask,integrate);
    }
    void OnPostRender(){Detach();}
    void Detach(){
        if(hook){
            hook.RemoveCommandBuffer(LightEvent.AfterScreenspaceMask,integrate);
            hook.RemoveCommandBuffer(LightEvent.AfterShadowMap,atlas);
        }
        hook=null;
    }
    void ReleaseField(){
        Detach();
        atlas?.Release();atlas=null;
        integrate?.Release();integrate=null;
        if(shafts){shafts.Release();IslandResources.Free(shafts);shafts=null;}
    }
    void OnDisable(){
        Shader.SetGlobalFloat(PathID,0);
        if(eye && requestedDepth){
            if(eye.TryGetComponent<CloudSea>(out var sky) && sky.isActiveAndEnabled)sky.TakeDepthRequest();
            else eye.depthTextureMode&=~DepthTextureMode.Depth;
        }
        requestedDepth=false;
        ReleaseField();
    }
    void OnDestroy(){
        Shader.SetGlobalFloat(DistanceID,0);
        if(relief && Shader.GetGlobalTexture(AtlasReliefID)==relief){
            Shader.SetGlobalFloat(FinishID,0);Shader.SetGlobalTexture(AtlasReliefID,null);
        }
        IslandResources.Free(relief);IslandResources.Free(lens);
    }
    void OnRenderImage(RenderTexture src,RenderTexture dst){
        if(!lens || (!shafts && radius<=0)){Graphics.Blit(src,dst);return;}
        // Keep the source crisp. Only the two bokeh gathers run at half size.
        lens.SetVector(LensID,new Vector4(focus,radius,.031f,Mathf.Max(.001f,src.height)));
        if(radius<=0){Graphics.Blit(src,dst,lens,1);return;}
        RenderTexture Temporary(int scale){
            var temp=RenderTexture.GetTemporary(Mathf.Max(1,src.width/scale),Mathf.Max(1,src.height/scale),
                0,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear);
            temp.wrapMode=TextureWrapMode.Clamp;temp.filterMode=FilterMode.Bilinear;
            return temp;
        }
        RenderTexture full=null,half=null,disk=null;
        try{
            full=Temporary(1);half=Temporary(2);disk=Temporary(2);
            Graphics.Blit(src,full,lens,1);
            Graphics.Blit(full,half,lens,2);
            Graphics.Blit(half,disk,lens,3);
            lens.SetTexture(BokehID,disk);
            Graphics.Blit(full,dst,lens,4);
        }finally{
            if(full)RenderTexture.ReleaseTemporary(full);
            if(half)RenderTexture.ReleaseTemporary(half);
            if(disk)RenderTexture.ReleaseTemporary(disk);
        }
    }
}
