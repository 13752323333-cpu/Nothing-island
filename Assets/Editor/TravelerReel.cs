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
    const int Count=Rate*Duration,GestureCount=Rate*48;

    [MenuItem("Kongling/Player/Render hover sequence")]
    public static void Render()=>Record(false);
    public static void Stills()=>Record(true);

    [MenuItem("Kongling/Player/Render gesture sequence")]
    public static void Gestures()=>Record(false,true);
    public static void GestureStills()=>Record(true,true);

    [MenuItem("Kongling/Player/Render hand and foot sequence")]
    public static void Details()=>Record(false,false,true);
    public static void DetailStills()=>Record(true,false,true);

    static float Ease(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
    static void Record(bool stills,bool gestures=false,bool details=false){
        if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("Stop Play before rendering the travelers.");
        var oldTarget=RenderTexture.active;
        bool async=ShaderUtil.allowAsyncCompilation;
        var scene=EditorSceneManager.NewPreviewScene();
        var prefix=details?"Details-":gestures?"Gestures-":"Hover-";
        var folder=Path.GetFullPath("Build/Photos/"+prefix+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
        var image=new Texture2D(Width*2,Height,TextureFormat.RGB24,false);
        int width=details?832:gestures?Width*2:Width;
        var target=RenderTexture.GetTemporary(width,Height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
        var pool=new Material(Resources.Load<Shader>("TravelerDawn")){
            mainTexture=Resources.Load<Texture2D>("Travelers/Glade")};
        try{
            Directory.CreateDirectory(folder);
            ShaderUtil.allowAsyncCompilation=false;
            var cam=new GameObject("Hover study").AddComponent<Camera>();
            SceneManager.MoveGameObjectToScene(cam.gameObject,scene);
            cam.scene=scene;cam.enabled=false;cam.orthographic=true;
            cam.allowHDR=false;cam.targetTexture=target;cam.aspect=(float)width/Height;
            cam.clearFlags=CameraClearFlags.SolidColor;cam.nearClipPlane=.05f;cam.farClipPlane=15;
            var backdrop=GameObject.CreatePrimitive(PrimitiveType.Quad);
            SceneManager.MoveGameObjectToScene(backdrop,scene);
            Object.DestroyImmediate(backdrop.GetComponent<Collider>());
            backdrop.transform.SetParent(cam.transform,false);
            backdrop.transform.localPosition=Vector3.forward*10;
            backdrop.GetComponent<MeshRenderer>().sharedMaterial=pool;
            if(details){
                RecordDetails(scene,cam,pool,backdrop.transform,image,folder,stills);
                return;
            }
            if(gestures){
                RecordGestures(scene,cam,pool,backdrop.transform,image,folder,stills);
                return;
            }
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

    // Watch both performances in a shared shot, driven by the very same
    // calls as the gate, the island and its final scene.
    static void RecordGestures(Scene scene,Camera cam,Material pool,Transform backdrop,
                               Texture2D image,string folder,bool stills){
        var water=LumenShots.PreviewWater(0);
        var girl=new Spirit(false,water);
        var boy=new Spirit(true,water);
        SceneManager.MoveGameObjectToScene(girl.root.gameObject,scene);
        SceneManager.MoveGameObjectToScene(boy.root.gameObject,scene);
        using var left=new LumenShots.PosePreview(girl.root);
        using var right=new LumenShots.PosePreview(boy.root);
        pool.SetFloat("_Study",1);
        pool.SetVector("_Choice",new Vector4(.52f,.52f,0,0));
        for(int frame=0;frame<GestureCount;frame++){
            if(!Application.isBatchMode && frame%6==0 && EditorUtility.DisplayCancelableProgressBar(
                "空灵岛","正在渲染双人动作",frame/(float)GestureCount))return;
            float t=frame/(float)Rate;
            float sit=Ease(28.18f,28.78f,t)-Ease(33.13f,33.81f,t);
            float depth=Ease(41.91f,43.32f,t)-Ease(46.41f,47.91f,t);
            float narrative=t>=34 && t<42?14.5f+t-34:-1;
            int mode=t>=28.25f && t<33.25f?2:t>=25.75f && t<27.62f?3:0;
            float gap=1.064f-.12f*sit+.048f*depth;
            float elevation=.989f-.24f*sit+.031f*depth;
            float size=1.224f-.116f*sit+.066f*depth;
            float level=-2.06f*depth;
            void Pose(Spirit actor,int delay){
                const int step=102;
                int n=frame-delay;
                if(n>=0 && n<6*step && n%step==0)
                    actor.Cue((SpiritGestures.Gesture)(n/step));
                float sign=actor.Male?-1:1;
                float turn=13+8*Mathf.Sin(.78f*t+.28f*sign)+22*sit+37*depth;
                actor.Put(new Vector3(gap*sign,level,0),-sign*turn,
                    3*depth,mode,t+4.24f,level,narrative,actor.Male);
            }
            Pose(girl,0);Pose(boy,5);
            if(stills && frame%36!=0 && frame!=GestureCount-1)continue;
            cam.orthographicSize=size;
            cam.transform.SetPositionAndRotation(new Vector3(0,level+elevation,5),Quaternion.LookRotation(Vector3.back));
            backdrop.localScale=new Vector3(cam.aspect,1,1)*(2*size);
            pool.SetVector("_Layout",new Vector4(720*cam.aspect,720,gap*360/size,elevation*360/size));
            pool.SetVector("_Flow",new Vector4(t,.17f*Mathf.Sin(.29f*t),0,0));
            left.Sample();right.Sample();
            cam.Render();RenderTexture.active=cam.targetTexture;
            image.ReadPixels(new Rect(0,0,Width*2,Height),0,0,false);
            File.WriteAllBytes(Path.Combine(folder,$"Gesture{frame+1:D4}.png"),image.EncodeToPNG());
            if(frame%96==0)Debug.Log("Gesture frame "+(frame+1));
        }
        Debug.Log("Completed gestures "+folder);
    }

    // One sample feeds all three views. The side cameras follow the actual
    // knuckles and ankle joints throughout the greeting and lift.
    static void RecordDetails(Scene scene,Camera cam,Material pool,Transform backdrop,
                              Texture2D image,string folder,bool stills){
        const int panel=544,center=2*(Width-panel),frames=8*Rate;
        var main=cam.targetTexture;
        var zoom=RenderTexture.GetTemporary(panel,Height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
        try{
            pool.SetVector("_Choice",new Vector4(.37f,.37f,0,0));
            foreach(bool male in new[]{false,true}){
                var hero=new Spirit(male);
                SceneManager.MoveGameObjectToScene(hero.root.gameObject,scene);
                var body=hero.root.GetComponentsInChildren<SkinnedMeshRenderer>().Single(s=>s.name=="Body");
                var joints=body.bones;
                var bones=joints.ToDictionary(b=>b.name);
                using var preview=new LumenShots.PosePreview(hero.root);
                var display=preview.Display(body);
                display.gameObject.layer=30;
                var sampled=display.sharedMesh;
                // The full view uses all the baked faces. For the two close
                // views, draw just the relevant triangles of that same sample.
                var source=body.sharedMesh;
                var faces=source.triangles;
                var weights=source.boneWeights;
                int[] Region(params string[] parents){
                    var include=joints.Select(j=>parents.Any(key=>j.IsChildOf(bones[key]))).ToArray();
                    bool Show(int index)=>include[weights[faces[index]].boneIndex0];
                    return Enumerable.Range(0,faces.Length/3).Select(i=>i*3)
                        .Where(i=>Show(i)&&Show(i+1)&&Show(i+2))
                        .SelectMany(i=>new[]{faces[i],faces[i+1],faces[i+2]}).ToArray();
                }
                var arm=Region("Forearm.L");
                var lower=Region("Shin.L","Shin.R");
                cam.backgroundColor=new Color(.093f,.216f,.234f);
                Vector3 origin=Vector3.zero;
                void Frame(int x,Vector3 target,float yaw,float elevation,float scale,bool detail){
                    cam.cullingMask=detail?1<<30:~0;
                    cam.targetTexture=detail?zoom:main;
                    cam.aspect=(float)cam.targetTexture.width/Height;
                    var eye=hero.root.rotation*Quaternion.Euler(-elevation,yaw,0)*Vector3.forward;
                    cam.transform.SetPositionAndRotation(target+eye*5,Quaternion.LookRotation(-eye));
                    cam.orthographicSize=scale;
                    backdrop.localScale=new Vector3(cam.aspect,1,1)*(2*scale);
                    pool.SetFloat("_Study",detail?2:1);
                    pool.SetVector("_Layout",new Vector4(720*cam.aspect,720,0,detail?580:.98f*360/scale));
                    cam.Render();RenderTexture.active=cam.targetTexture;
                    image.ReadPixels(new Rect(0,0,cam.targetTexture.width,Height),x,0,false);
                }
                for(int i=0;i<frames;i++){
                    int frame=(male?frames:0)+i;
                    if(!Application.isBatchMode && i%6==0 && EditorUtility.DisplayCancelableProgressBar(
                        "空灵岛","正在渲染手脚动作",frame/(2f*frames)))return;
                    float t=i/(float)Rate;
                    float reach=Ease(.46f,.98f,t)-Ease(2.13f,2.65f,t);
                    float drive=Ease(2.95f,3.79f,t)-Ease(6.31f,7.59f,t);
                    float rise=Ease(4.09f,4.98f,t)-Ease(5.34f,6.34f,t);
                    float speed=drive*(4.5f+4.9f*rise);
                    float yaw=drive*22*Mathf.Sin(1.4f*t);
                    origin+=Quaternion.Euler(0,yaw,0)*Vector3.forward*(speed/Rate);
                    origin.y=rise*1.81f;
                    int mode=t>=.46f && t<2.13f?3:rise>0?1:0;
                    hero.Put(origin,yaw,speed,mode,t+.28f,0);
                    if(stills && i%18!=0 && i!=frames-1)continue;
                    preview.Sample();
                    pool.SetVector("_Flow",new Vector4(t,.28f+t*.043f,0,0));
                    var hand=Vector3.Lerp(bones["Hand.L"].position,bones["MiddleTip.L"].position,.57f);
                    var feet=(bones["Foot.L"].position+bones["Foot.R"].position+
                              bones["Second.L"].position+bones["Second.R"].position)*.25f;
                    Frame(panel,hero.root.TransformPoint(0,.978f,-.16f-.13f*rise),-16-33*rise,2,1.146f+.065f*rise,false);
                    sampled.triangles=arm;
                    Frame(0,hand,-51+23*reach+8*Mathf.Sin(t*1.35f),8-7*reach,.187f,true);
                    sampled.triangles=lower;
                    Frame(panel+center,feet,(male?1:-1)*(23+15*drive+3*Mathf.Sin(t)),11,.336f+.094f*drive,true);
                    sampled.triangles=faces;
                    File.WriteAllBytes(Path.Combine(folder,$"Detail{frame+1:D4}.png"),image.EncodeToPNG());
                    if(frame%64==0)Debug.Log("Detail frame "+(frame+1));
                }
                hero.root.gameObject.SetActive(false);
            }
            Debug.Log("Completed details "+folder);
        }finally{
            cam.targetTexture=main;
            RenderTexture.active=main;
            RenderTexture.ReleaseTemporary(zoom);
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
            // Skim, climb, bank, descend to the surface and ease to a stop.
            float moving=Ease(2.22f,2.75f,t)-Ease(7.06f,7.68f,t);
            float soar=Ease(3.23f,4.97f,t)-Ease(5.22f,6.92f,t);
            float speed=moving*(5.1f+5.3f*soar);
            float turn=Ease(3.56f,4.53f,t)-2*Ease(5.18f,6.39f,t)+Ease(6.63f,7.3f,t);
            heading=(actor.Male?-31:31)*turn;
            arc=Ease(2.08f,4.77f,t)-Ease(5.74f,8.52f,t);
            position+=Quaternion.Euler(0,heading,0)*Vector3.forward*(speed/Rate);
            position.y=2.1f*soar;
            actor.Put(position,heading,speed,soar>0?1:0,t+(actor.Male?-.47f:1.06f),0);
            // Follow the face with a small delay so the nod stays visible.
            var aim=actor.root.InverseTransformPoint(skull.position)+new Vector3(0,.091f,.024f);
            close=t==0?aim:Vector3.Lerp(close,aim,.23f);
        }
        public void Frame(Camera cam,Material pool,Transform background,bool detail,float t){
            float sign=actor.Male?-1:1;
            float angle=detail?sign*(12-19*Mathf.Sin(.63f*t))-heading*.25f:sign*(7+173*arc);
            Vector3 center=actor.root.TransformPoint(detail?close:new Vector3(0,.988f-.1f*arc,-.09f-.19f*Mathf.Sin(Mathf.PI*arc)));
            var facing=Quaternion.Euler(0,heading+angle,0)*Vector3.forward;
            cam.transform.SetPositionAndRotation(center+facing*5,Quaternion.LookRotation(-facing));
            float size=cam.orthographicSize=detail?.379f:1.14f;
            background.localScale=new Vector3(cam.aspect,1,1)*(2*size);
            pool.SetFloat("_Study",detail?2:1);
            pool.SetVector("_Layout",new Vector4(720*cam.aspect,720,0,detail?570:.988f*360/size));
            pool.SetVector("_Choice",new Vector4(.38f,.38f,0,0));
            pool.SetVector("_Flow",new Vector4(t,(detail?1:-1)*sign*(.45f+position.z*.088f),0,0));
        }
        public void Dispose(){skin.Dispose();Object.DestroyImmediate(actor.root.gameObject);}
    }
}
