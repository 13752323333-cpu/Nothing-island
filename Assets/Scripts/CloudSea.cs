using UnityEngine;

// One bounded GPU pass through world-space cloud density. Never enabled on
// the forest or reflection camera. Depth keeps peaks and travellers in front.
[ExecuteAlways, RequireComponent(typeof(Camera)), DisallowMultipleComponent]
public sealed class CloudSea : MonoBehaviour {
    Camera eye;
    Material air;
    Texture3D noise;
    bool requestedDepth;
    // The ground pass may relinquish its request during this same ascent.
    internal void TakeDepthRequest()=>requestedDepth=true;
    float strength;
    RenderTexture waterMask;
    static readonly int WaterMask=Shader.PropertyToID("_CloudWaterMask");
    static readonly int WaterEye=Shader.PropertyToID("_CloudWaterEye");

    // Opaque image effects run before transparent rivers. Keep just the same
    // half-size target until the last draw of this camera, including in photos.
    void ReleaseMask(){
        if(!waterMask)return;
        Shader.SetGlobalVector(WaterEye,Vector4.zero);
        Shader.SetGlobalTexture(WaterMask,Texture2D.blackTexture);
        RenderTexture.ReleaseTemporary(waterMask);waterMask=null;
    }
    void OnPostRender()=>ReleaseMask();
    void OnDisable(){
        ReleaseMask();
        if(eye && requestedDepth)eye.depthTextureMode&=~DepthTextureMode.Depth;
        requestedDepth=false;
    }
    // The lower sky can sample the same tile as the upper cloud deck. Only
    // its density is shared. The full-screen pass still stays off on land.
    static readonly int Strata=Shader.PropertyToID("_LowSkyDensity");
    static readonly int HasStrata=Shader.PropertyToID("_HasLowSkyDensity");
    void BindStrata(){
        if(!SystemInfo.supports3DTextures || SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)return;
        if(!noise)noise=Weather();
        if(Shader.GetGlobalTexture(Strata)==noise)return;
        Shader.SetGlobalTexture(Strata,noise);
        Shader.SetGlobalFloat(HasStrata,1);
    }
    void OnDestroy(){
        if(noise && Shader.GetGlobalTexture(Strata)==noise){
            Shader.SetGlobalFloat(HasStrata,0);
            Shader.SetGlobalTexture(Strata,null);
        }
        IslandResources.Free(air);IslandResources.Free(noise);
    }

    // Bake seamless, band-limited octaves once. Hardware interpolates between
    // neighbouring voxels. A second channel supplies the smaller billows.
    static Texture3D Weather(){
        const int n=96;
        var rng=new System.Random(1451);
        var data=new Color32[n*n*n];
        var broad=new float[data.Length];
        var fine=new float[data.Length];
        void Add(float[] output,int scale,float weight){
            int m=n/scale;
            var lattice=new float[m*m*m];
            for(int i=0;i<lattice.Length;i++)lattice[i]=(float)rng.NextDouble();
            var f=new float[scale];
            for(int i=0;i<scale;i++){
                float t=i/(float)scale;f[i]=t*t*(3-2*t);
            }
            int k=0;
            for(int z=0;z<n;z++)for(int y=0;y<n;y++){
                int za=z/scale*m*m,zb=(z/scale+1)%m*m*m;
                int ya=y/scale*m,yb=(y/scale+1)%m*m;
                float dz=f[z%scale],dy=f[y%scale];
                float Line(int x){
                    float a=lattice[za+ya+x],b=lattice[za+yb+x];
                    float c=lattice[zb+ya+x],d=lattice[zb+yb+x];
                    return (a+(b-a)*dy)*(1-dz)+(c+(d-c)*dy)*dz;
                }
                float left=Line(0);
                for(int x=0;x<m;x++){
                    float right=Line((x+1)%m);
                    for(int i=0;i<scale;i++)output[k++]+=weight*(left+(right-left)*f[i]);
                    left=right;
                }
            }
        }
        Add(broad,12,.64f);Add(broad,6,.25f);Add(broad,3,.11f);
        Add(fine,6,.60f);Add(fine,3,.26f);Add(fine,1,.14f);
        for(int k=0;k<data.Length;k++)data[k]=new Color32((byte)(255*broad[k]),(byte)(255*fine[k]),0,255);
        var volume=new Texture3D(n,n,n,TextureFormat.RGBA32,true){
            name="Strata",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Repeat};
        volume.SetPixels32(data);volume.Apply(true,true);
        return volume;
    }
    public void SetRainSky(Vector4 value){
        if(air)air.SetVector("_RainSky",value);
    }
    public void SetHeight(float height,float clock){
        BindStrata();
        strength=Mathf.SmoothStep(0,1,Mathf.InverseLerp(25,76,height));
        if(strength<.001f){enabled=false;return;}
        if(!eye)eye=GetComponent<Camera>();
        if(!air){
            var shader=Resources.Load<Shader>("CloudSea");
            if(!shader || !shader.isSupported || !SystemInfo.supports3DTextures){enabled=false;return;}
            air=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
            air.SetTexture("_Density",noise);
        }
        if((eye.depthTextureMode&DepthTextureMode.Depth)==0){
            eye.depthTextureMode|=DepthTextureMode.Depth;requestedDepth=true;
        }
        air.SetFloat("_CloudClock",clock);
        enabled=true;
    }
    [ImageEffectOpaque]
    void OnRenderImage(RenderTexture src,RenderTexture dst){
        ReleaseMask();
        if(!air || !eye){Graphics.Blit(src,dst);return;}
        float tangent=Mathf.Tan(eye.fieldOfView*Mathf.Deg2Rad*.5f);
        air.SetVector("_East",transform.right*(tangent*eye.aspect));
        air.SetVector("_North",transform.forward);
        air.SetVector("_Zenith",transform.up*tangent);
        air.SetVector("_Eye",transform.position);
        air.SetFloat("_Weight",strength);
        int w=Mathf.Clamp(src.width/2,1,864),h=Mathf.Max(1,w*src.height/src.width);
        var rt=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
        rt.filterMode=FilterMode.Bilinear;rt.wrapMode=TextureWrapMode.Clamp;
        try{
            Graphics.Blit(src,rt,air,0);
            air.SetTexture("_Mist",rt);
            Graphics.Blit(src,dst,air,1);
            var p=transform.position;
            Shader.SetGlobalTexture(WaterMask,rt);
            Shader.SetGlobalVector(WaterEye,new Vector4(p.x,p.y,p.z,strength));
            waterMask=rt;
        }finally{if(!waterMask)RenderTexture.ReleaseTemporary(rt);}
    }
}
