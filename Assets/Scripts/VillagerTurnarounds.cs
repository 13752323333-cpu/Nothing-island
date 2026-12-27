#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static UnityEngine.Mathf;

// Run with -executeMethod VillagerTurnarounds.Capture. Build the production
// actor and orbit it under one light. No scene or imported asset is edited.
public static class VillagerTurnarounds {
    public static void Capture(){
        if(!Application.isBatchMode)throw new System.InvalidOperationException("Use Unity batch mode.");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        const string folder="Build/Villagers";
        Directory.CreateDirectory(folder);
        ShaderUtil.allowAsyncCompilation=false;
        var mat=new Material(Resources.Load<Shader>("Islanders"));
        var cam=new GameObject("四视图").AddComponent<Camera>();
        cam.enabled=false;
        cam.orthographic=true;
        cam.clearFlags=CameraClearFlags.SolidColor;
        cam.backgroundColor=Color.clear;
        cam.nearClipPlane=.1f;
        cam.farClipPlane=14;
        cam.allowHDR=false;
        var key=new GameObject("天光").AddComponent<Light>();
        key.type=LightType.Directional;
        key.shadows=LightShadows.Soft;
        key.shadowStrength=.79f;
        key.shadowBias=.014f;
        key.shadowNormalBias=.09f;
        key.transform.rotation=Quaternion.LookRotation(new Vector3(-.42f,-.76f,-.47f));
        RenderSettings.sun=key;
        QualitySettings.shadows=ShadowQuality.All;
        QualitySettings.shadowDistance=12;
        QualitySettings.shadowResolution=ShadowResolution.VeryHigh;
        QualitySettings.shadowCascades=0;
        Shader.SetGlobalFloat("_SkyClock",.28f);
        const int w=768,h=1024;
        var old=RenderTexture.active;
        var image=new Texture2D(w,h,TextureFormat.RGBA32,false);
        var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
        cam.targetTexture=rt;
        try{
            for(int i=0;i<IslandFolk.Names.Length;i++){
                using var a=new Islander(i,mat);
                var crown=a.root.Find("衣襟与佩饰/面容与发髻").GetComponent<Renderer>();
                float high=crown.bounds.max.y;
                var brim=crown.transform.Find("斗笠");
                if(brim)high=Max(high,brim.GetComponent<Renderer>().bounds.max.y);
                string label=(i+1).ToString("00");
                void Photograph(string tag,float angle,Vector3 target,float height,float slope){
                    a.root.rotation=Quaternion.Euler(0,-angle,0);
                    var wick=a.WickPosition;
                    mat.SetVector("_HandLamp",new Vector4(wick.x,wick.y,wick.z,i==0?1:0));
                    var view=new Vector3(0,slope,1).normalized;
                    cam.transform.SetPositionAndRotation(target+view*6,Quaternion.LookRotation(-view));
                    cam.orthographicSize=height*.5f;
                    cam.Render();
                    RenderTexture.active=rt;
                    image.ReadPixels(new Rect(0,0,w,h),0,0);
                    image.Apply(false);
                    File.WriteAllBytes(Path.Combine(folder,label+"-"+tag+".png"),image.EncodeToPNG());
                }
                int k=0;
                foreach(int angle in new[]{0,42,90,180}){
                    var center=Vector3.up*(high*.493f);
                    Photograph((k++).ToString(),angle,center,high*1.118f,.069f);
                }
                Photograph("face",12,new Vector3(0,a.Face.y-.056f*a.scale,0),high*(i==3?.487f:.39f),.025f);
                float unit=crown.transform.lossyScale.y;
                for(int angle=0;angle<3;angle++){
                    Vector3 center=Vector3.up*(a.Face.y+.042f*unit);
                    Photograph("portrait"+angle,angle==0?0:angle==1?41:89,center,.868f*unit,0);
                }
                Debug.Log("Turnaround "+label+" "+IslandFolk.Names[i]+" height "+high.ToString("F3"));
            }
        }finally{
            cam.targetTexture=null;
            RenderTexture.active=old;
            RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(image);
            Object.DestroyImmediate(mat);
            Object.DestroyImmediate(key.gameObject);
            Object.DestroyImmediate(cam.gameObject);
        }
    }
}
#endif
