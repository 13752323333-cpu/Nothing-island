using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

// Two camera angles sample the same skinned pose, including the eye targets.
// The backgrounds track the camera. No save, scene, or animation asset changes.
public static class TravelerReel {
    const int Width=960,Height=1080,Rate=24,Duration=9;
    const int Count=Rate*Duration;

    [MenuItem("Kongling/Player/Render hover sequence")]
    public static void Render()=>Record(false);
    public static void Stills()=>Record(true);

    static float Ease(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
    static void Record(bool stills){
        if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("Stop Play before rendering the travelers.");
        var oldTarget=RenderTexture.active;
        bool async=ShaderUtil.allowAsyncCompilation;
        var scene=EditorSceneManager.NewPreviewScene();
        var folder=Path.GetFullPath("Build/Photos/Hover-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
        var image=new Texture2D(Width*2,Height,TextureFormat.RGB24,false);
        var target=RenderTexture.GetTemporary(Width,Height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
        var pool=new Material(Resources.Load<Shader>("TravelerDawn")){
            mainTexture=Resources.Load<Texture2D>("Travelers/Glade")};
        try{
            Directory.CreateDirectory(folder);
            ShaderUtil.allowAsyncCompilation=false;
            var cam=new GameObject("Hover study").AddComponent<Camera>();
            SceneManager.MoveGameObjectToScene(cam.gameObject,scene);
            cam.scene=scene;cam.enabled=false;cam.orthographic=true;
            cam.allowHDR=false;cam.targetTexture=target;cam.aspect=(float)Width/Height;
            cam.clearFlags=CameraClearFlags.SolidColor;cam.nearClipPlane=.05f;cam.farClipPlane=15;
            var backdrop=GameObject.CreatePrimitive(PrimitiveType.Quad);
            SceneManager.MoveGameObjectToScene(backdrop,scene);
            Object.DestroyImmediate(backdrop.GetComponent<Collider>());
            backdrop.transform.SetParent(cam.transform,false);
            backdrop.transform.localPosition=Vector3.forward*10;
            backdrop.GetComponent<MeshRenderer>().sharedMaterial=pool;
            Debug.Log("Hover sequence "+folder);

            foreach(bool male in new[]{false,true}){
                using var travel=new Take(male,scene);
                for(int frame=0;frame<Count;frame++){
                    if(!Application.isBatchMode && frame%6==0 && EditorUtility.DisplayCancelableProgressBar(
                        "空灵岛","正在渲染漂浮和表情",((male?Count:0)+frame)/(2f*Count)))return;
                    float t=frame/(float)Rate;
                    travel.Advance(t);
                    if(stills && frame!=0 && frame!=1 && frame!=36 && frame!=63 && frame!=105 && frame!=139 && frame!=174 && frame!=208)continue;
                    travel.skin.Sample();
                    for(int detail=0;detail<=1;detail++){
                        travel.Frame(cam,pool,backdrop.transform,detail==1,t);
                        cam.Render();RenderTexture.active=target;
                        image.ReadPixels(new Rect(0,0,Width,Height),detail*Width,0,false);
                    }
                    int index=1+frame+(male?Count:0);
                    var pixels=image.GetRawTextureData<byte>();
                    int skin=0;
                    for(int y=Height/4;y<Height*3/4;y+=9)
                    for(int x=Width+Width/4;x<Width*7/4;x+=9){
                        int p=(y*Width*2+x)*3;
                        if(pixels[p]>158 && pixels[p]>pixels[p+2]+17)skin++;
                    }
                    if(skin<90)throw new InvalidDataException("Portrait missing in frame "+index);
                    File.WriteAllBytes(Path.Combine(folder,$"Glide{index:D4}.png"),image.EncodeToPNG());
                    if(index%72==0)Debug.Log("Hover frame "+index);
                }
            }
            Debug.Log("Completed hover "+folder);
        }finally{
            if(!Application.isBatchMode)EditorUtility.ClearProgressBar();
            ShaderUtil.allowAsyncCompilation=async;
            RenderTexture.active=oldTarget;
            EditorSceneManager.ClosePreviewScene(scene);
            RenderTexture.ReleaseTemporary(target);
            Object.DestroyImmediate(image);Object.DestroyImmediate(pool);
        }
    }

    sealed class Take : IDisposable {
        internal readonly LumenShots.PosePreview skin;
        readonly Spirit actor;
        readonly Transform skull;
        Vector3 position,close;
        float heading,arc;
        public Take(bool male,Scene scene){
            actor=new Spirit(male);
            SceneManager.MoveGameObjectToScene(actor.root.gameObject,scene);
            skull=actor.root.GetComponentsInChildren<Transform>().Single(o=>o.name=="Head");
            skin=new LumenShots.PosePreview(actor.root);
            actor.Cue(male?SpiritGestures.Gesture.Wonder:SpiritGestures.Gesture.CatchLight);
        }
        public void Advance(float t){
            // Acceleration, two changes in heading, braking and a soft stop.
            float moving=Ease(2.22f,2.75f,t)-Ease(7.06f,7.68f,t);
            float speed=moving*(5.1f+2*Ease(4.32f,5.3f,t));
            float turn=Ease(3.56f,4.53f,t)-2*Ease(5.18f,6.39f,t)+Ease(6.63f,7.3f,t);
            heading=(actor.Male?-31:31)*turn;
            arc=Ease(2.53f,4.9f,t)-Ease(5.8f,7.74f,t);
            position+=Quaternion.Euler(0,heading,0)*Vector3.forward*(speed/Rate);
            actor.Put(position,heading,speed,0,t+(actor.Male?-.47f:1.06f),0);
            // Follow the face with a small delay so the nod stays visible.
            var aim=actor.root.InverseTransformPoint(skull.position)+new Vector3(0,.107f,.031f);
            close=t==0?aim:Vector3.Lerp(close,aim,.23f);
        }
        public void Frame(Camera cam,Material pool,Transform background,bool detail,float t){
            float sign=actor.Male?-1:1;
            float angle=detail?sign*(12-19*Mathf.Sin(.63f*t))-heading*.25f:sign*(7+71*arc);
            Vector3 center=actor.root.TransformPoint(detail?close:new Vector3(0,.988f,-.09f-.17f*arc));
            var facing=Quaternion.Euler(0,heading+angle,0)*Vector3.forward;
            cam.transform.SetPositionAndRotation(center+facing*5,Quaternion.LookRotation(-facing));
            float size=cam.orthographicSize=detail?.462f:1.14f;
            background.localScale=new Vector3(cam.aspect,1,1)*(2*size);
            pool.SetFloat("_Study",detail?2:1);
            pool.SetVector("_Layout",new Vector4(720*cam.aspect,720,0,detail?570:.988f*360/size));
            pool.SetVector("_Choice",new Vector4(.38f,.38f,0,0));
            pool.SetVector("_Flow",new Vector4(t,(detail?1:-1)*sign*(.45f+position.z*.088f),0,0));
        }
        public void Dispose(){skin.Dispose();Object.DestroyImmediate(actor.root.gameObject);}
    }
}
