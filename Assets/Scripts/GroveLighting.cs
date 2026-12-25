using UnityEngine;
using UnityEngine.Rendering;

// The built-in pipeline renders gamma-encoded vertex colours. Only this camera
// gets an HDR image effect, and only while the player is under the first canopy.
[ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Camera))]
public sealed class GroveLighting : MonoBehaviour {
    static Color RGB(byte r,byte g,byte b) => new Color32(r,g,b,255);
    Camera eye;
    Light sun,canopy,cap,insect,previousSun;
    Material finish;
    Texture2D cookie;
    AmbientMode previousMode;
    Color previousSky,previousHorizon,previousGround;
    bool previousHDR,active;
    float previousDistance,mix;

    Light Lamp(string label,LightType type,Color color,float strength,float range){
        var lamp=new GameObject(label).AddComponent<Light>();
        lamp.enabled=false;
        lamp.type=type;lamp.color=color;lamp.intensity=strength;lamp.range=range;
        lamp.shadows=LightShadows.None;
        return lamp;
    }

    // Seamless, deterministic dapple mask. The central clearing is anchored
    // above the root bridge; the cookie UVs use the light's own transform.
    static Texture2D Canopy(){
        const int n=256;
        var map=new Texture2D(n,n,TextureFormat.RGBA32,true,true) {
            wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,name="Gaps in the leaves"
        };
        var pixels=new Color32[n*n];
        float Noise(float x,float y,float freq){
            x*=freq;y*=freq;
            float a=Mathf.SmoothStep(0,1,x/freq),b=Mathf.SmoothStep(0,1,y/freq);
            return Mathf.Lerp(
                Mathf.Lerp(Mathf.PerlinNoise(x,y),Mathf.PerlinNoise(x-freq,y),a),
                Mathf.Lerp(Mathf.PerlinNoise(x,y-freq),Mathf.PerlinNoise(x-freq,y-freq),a),b);
        }
        for(int j=0;j<n;j++)for(int i=0;i<n;i++){
            float u=(i+.5f)/n,v=(j+.5f)/n;
            float f=.52f*Noise(u,v,7)+.31f*Noise(u,v,19)+.17f*Noise(u,v,47);
            float opening=Mathf.Exp(-70*(u-.5f)*(u-.5f)-35*(v-.5f)*(v-.5f));
            float leaf=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.47f,.63f,f+.15f*opening));
            byte alpha=(byte)Mathf.RoundToInt(Mathf.Lerp(19,255,leaf));
            pixels[j*n+i]=new Color32(255,255,255,alpha);
        }
        map.SetPixels32(pixels);map.Apply(true,true);
        return map;
    }

    void Prepare(){
        eye=GetComponent<Camera>();
        finish=new Material(Resources.Load<Shader>("GroveFinish")){hideFlags=HideFlags.HideAndDontSave};
        finish.SetFloat("_Threshold",1.1f);finish.SetFloat("_Intensity",.6f);
        finish.SetFloat("_Vignette",.115f);
        sun=Lamp("Grove | canopy",LightType.Directional,RGB(216,245,160),1.2f,10);
        sun.transform.SetPositionAndRotation(new Vector3(-2.15f,1,-13),
            Quaternion.LookRotation(new Vector3(-1.23f,-1,-.52f)));
        sun.shadows=LightShadows.Soft;sun.shadowStrength=.66f;
        sun.shadowBias=.035f;
        sun.shadowResolution=LightShadowResolution.High;
        // A directional with a cookie is not selected for the built-in
        // ForwardBase shadow map. Use a co-axial fill for leaf transmission.
        canopy=Lamp("Grove | leaf transmission",LightType.Directional,RGB(255,239,145),.24f,10);
        canopy.transform.SetParent(sun.transform,false);
        canopy.cookieSize2D=Vector2.one*13f;canopy.cookie=cookie=Canopy();
        cap=Lamp("Grove | amber mushrooms",LightType.Point,RGB(255,168,67),.82f,2.25f);
        insect=Lamp("Grove | first firefly",LightType.Point,RGB(255,202,83),.68f,1.8f);
    }

    void Enter(){
        if(!sun)Prepare();
        previousSun=RenderSettings.sun;
        previousMode=RenderSettings.ambientMode;
        previousSky=RenderSettings.ambientSkyColor;
        previousHorizon=RenderSettings.ambientEquatorColor;
        previousGround=RenderSettings.ambientGroundColor;
        previousHDR=eye.allowHDR;previousDistance=QualitySettings.shadowDistance;
        RenderSettings.sun=sun;
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=RGB(79,168,168);
        RenderSettings.ambientEquatorColor=RGB(31,95,107);
        RenderSettings.ambientGroundColor=RGB(12,42,51);
        QualitySettings.shadowDistance=38;
        eye.allowHDR=true;
        active=true;enabled=true;sun.enabled=canopy.enabled=true;
        Shader.SetGlobalColor("_GroveFog",RGB(62,140,146));
    }
    void Leave(){
        if(!active)return;
        active=false;
        Shader.SetGlobalFloat("_GroveMix",0);
        if(eye)eye.allowHDR=previousHDR;
        RenderSettings.sun=previousSun;
        RenderSettings.ambientSkyColor=previousSky;
        RenderSettings.ambientEquatorColor=previousHorizon;
        RenderSettings.ambientGroundColor=previousGround;
        RenderSettings.ambientMode=previousMode;
        QualitySettings.shadowDistance=previousDistance;
        if(sun)sun.enabled=false;
        if(canopy)canopy.enabled=false;
        if(cap)cap.enabled=false;
        if(insect)insect.enabled=false;
    }
    void OnDisable(){Leave();}
    static void Release(Object obj){
        if(!obj)return;
        if(Application.isPlaying)Destroy(obj);else DestroyImmediate(obj);
    }
    void OnDestroy(){
        if(sun)Release(sun.gameObject);
        if(cap)Release(cap.gameObject);
        if(insect)Release(insect.gameObject);
        Release(cookie);Release(finish);
    }

    // The painted surfaces have no ForwardAdd pass. Feed the two local lights
    // directly to that shader to avoid drawing the whole forest two extra times.
    static void Accent(Light light,Vector3 anchor,Vector3 viewer,string pos,string color){
        light.transform.position=anchor;
        light.enabled=(anchor-viewer).sqrMagnitude<26*26 && anchor.y> -50;
        Shader.SetGlobalVector(pos,new Vector4(anchor.x,anchor.y,anchor.z,1/(light.range*light.range)));
        Shader.SetGlobalColor(color,light.enabled?light.color*light.intensity:Color.black);
    }
    public void Illuminate(float weight,Vector3 player,Vector3 guide,Vector3 mushroom){
        if(weight<=.001f){Leave();enabled=false;return;}
        if(!active)Enter();
        mix=weight;
        Shader.SetGlobalFloat("_GroveMix",mix);
        Shader.SetGlobalVector("_GroveDir",-sun.transform.forward);
        Shader.SetGlobalColor("_GroveLight",sun.color*sun.intensity);
        Shader.SetGlobalColor("_GroveSky",RenderSettings.ambientSkyColor);
        Shader.SetGlobalColor("_GroveMid",RenderSettings.ambientEquatorColor);
        Shader.SetGlobalColor("_GroveGround",RenderSettings.ambientGroundColor);
        Shader.SetGlobalTexture("_LeafCookie",canopy.cookie);
        Shader.SetGlobalColor("_LeafLight",canopy.color*canopy.intensity);
        Shader.SetGlobalMatrix("_ToCanopy",Matrix4x4.Scale(Vector3.one/canopy.cookieSize2D.x)*canopy.transform.worldToLocalMatrix);
        Accent(cap,mushroom,player,"_CapPos","_CapLight");
        Accent(insect,guide,player,"_FlyPos","_FlyLight");
    }

    void OnRenderImage(RenderTexture source,RenderTexture target){
        if(!active || !finish || !finish.shader.isSupported || !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf)){
            Graphics.Blit(source,target);return;
        }
        RenderTexture Small(int divisor){
            var rt=RenderTexture.GetTemporary(Mathf.Max(1,source.width/divisor),Mathf.Max(1,source.height/divisor),0,RenderTextureFormat.ARGBHalf);
            rt.filterMode=FilterMode.Bilinear;rt.wrapMode=TextureWrapMode.Clamp;return rt;
        }
        var pre=Small(2);var glow=Small(4);var wide=Small(8);
        try{
            Graphics.Blit(source,pre,finish,0);
            Graphics.Blit(pre,glow,finish,1);
            Graphics.Blit(glow,wide,finish,1);
            finish.SetFloat("_Mix",mix);
            finish.SetTexture("_Glow",glow);finish.SetTexture("_Wide",wide);
            Graphics.Blit(source,target,finish,2);
        }finally{
            RenderTexture.ReleaseTemporary(pre);
            RenderTexture.ReleaseTemporary(glow);
            RenderTexture.ReleaseTemporary(wide);
        }
    }
}
