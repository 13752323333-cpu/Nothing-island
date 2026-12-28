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

    [MenuItem("Kongling/Player/Render idle flight and attack")]
    public static void Motion()=>Record(false,gestures:true,motion:true);

    [MenuItem("Kongling/Player/Render hand and foot sequence")]
    public static void Details()=>Record(false,false,true);
    public static void DetailStills()=>Record(true,false,true);

    [MenuItem("Kongling/Player/Render face hand and foot orbits")]
    public static void Orbits()=>Record(false,orbits:true);
    public static void OrbitStills()=>Record(true,orbits:true);

    [MenuItem("Kongling/Player/Render reference angles")]
    public static void Profiles()=>Record(true,profiles:true);

    [MenuItem("Kongling/Player/Render smile and lip contact")]
    public static void Smiles()=>Record(false,smiles:true);

    static float Ease(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
    static void Record(bool stills,bool gestures=false,bool details=false,bool orbits=false,bool profiles=false,bool motion=false,bool smiles=false){
        if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("Stop Play before rendering the travelers.");
        var oldTarget=RenderTexture.active;
        bool async=ShaderUtil.allowAsyncCompilation;
        var scene=EditorSceneManager.NewPreviewScene();
        var prefix=smiles?"Smiles-":motion?"Motion-":profiles?"Profiles-":orbits?"Orbit-":details?"Details-":gestures?"Gestures-":"Hover-";
        var folder=Path.GetFullPath("Build/Photos/"+prefix+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
        int width=profiles?1792:details?832:gestures?Width*2:Width;
        int height=profiles?2016:Height;
        var image=new Texture2D(profiles?width:Width*2,height,TextureFormat.RGB24,false);
        var target=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
        var pool=new Material(Resources.Load<Shader>("TravelerDawn")){
            mainTexture=Resources.Load<Texture2D>("Travelers/Glade")};
        try{
            Directory.CreateDirectory(folder);
            ShaderUtil.allowAsyncCompilation=false;
            var cam=new GameObject("Hover study").AddComponent<Camera>();
            SceneManager.MoveGameObjectToScene(cam.gameObject,scene);
            cam.scene=scene;cam.enabled=false;cam.orthographic=true;
            cam.allowHDR=false;cam.targetTexture=target;cam.aspect=(float)width/height;
            cam.clearFlags=CameraClearFlags.SolidColor;cam.nearClipPlane=.05f;cam.farClipPlane=15;
            if(profiles){
                RecordProfiles(scene,cam,image,folder);
                return;
            }
            var backdrop=GameObject.CreatePrimitive(PrimitiveType.Quad);
            SceneManager.MoveGameObjectToScene(backdrop,scene);
            Object.DestroyImmediate(backdrop.GetComponent<Collider>());
            backdrop.transform.SetParent(cam.transform,false);
            backdrop.transform.localPosition=Vector3.forward*10;
            backdrop.GetComponent<MeshRenderer>().sharedMaterial=pool;
            if(smiles){
                RecordSmiles(scene,cam,pool,backdrop.transform,image,folder);
                return;
            }
            if(orbits){
                RecordOrbits(scene,cam,pool,backdrop.transform,image,folder,stills);
                return;
            }
            if(details){
                RecordDetails(scene,cam,pool,backdrop.transform,image,folder,stills);
                return;
            }
            if(gestures){
                RecordGestures(scene,cam,pool,backdrop.transform,image,folder,stills,motion);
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
                    // The descent exposes the far cheek and underside of the jaw.
                    if(stills && frame!=0 && frame!=1 && frame!=36 && frame!=63 && frame!=105 &&
                       frame!=139 && frame!=155 && frame!=161 && frame!=174 && frame!=208)continue;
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

    // Follow the head without setting any blend shape in the preview.
    // The first pause is seen head-on, the second in flight from the side.
    static void RecordSmiles(Scene scene,Camera cam,Material pool,Transform background,Texture2D frame,string folder){
        const int fps=30,count=14*fps;
        var actors=new[]{new Spirit(false),new Spirit(true)};
        foreach(var actor in actors)SceneManager.MoveGameObjectToScene(actor.root.gameObject,scene);
        var heads=actors.Select(a=>a.root.GetComponentsInChildren<Transform>().Single(b=>b.name=="Head")).ToArray();
        using var girl=new LumenShots.PosePreview(actors[0].root);
        using var boy=new LumenShots.PosePreview(actors[1].root);
        pool.SetFloat("_Study",2);
        pool.SetVector("_Layout",new Vector4(720*cam.aspect,720,0,570));
        for(int i=0;i<count;i++){
            if(!Application.isBatchMode && i%6==0 && EditorUtility.DisplayCancelableProgressBar(
                "空灵岛","渲染微笑与合唇",i/(float)count))return;
            float t=i/(float)fps;
            float turn=Ease(4.8f,7.8f,t)-Ease(12.1f,14,t);
            for(int j=0;j<2;j++){
                var hero=actors[j];
                actors[1-j].root.gameObject.SetActive(false);
                hero.root.gameObject.SetActive(true);
                hero.Put(Vector3.up*(2*Ease(6,7,t)),0,5*Ease(6,8,t),t>=6?1:0,t,0);
                (j==0?girl:boy).Sample();
                float side=j==0?1:-1;
                var dir=Quaternion.Euler(0,side*turn*42,0)*Vector3.forward;
                var pivot=heads[j].position+Vector3.up*.10f+Vector3.forward*.072f;
                cam.transform.SetPositionAndRotation(pivot+dir*4,Quaternion.LookRotation(-dir));
                cam.orthographicSize=.279f-.036f*turn;
                background.localScale=new Vector3(cam.aspect,1,1)*(2*cam.orthographicSize);
                pool.SetVector("_Flow",new Vector4(t,side*.5f,0,0));
                cam.Render();RenderTexture.active=cam.targetTexture;
                frame.ReadPixels(new Rect(0,0,Width,Height),j*Width,0,false);
            }
            File.WriteAllBytes(Path.Combine(folder,$"Smile{i+1:D4}.jpg"),frame.EncodeToJPG(97));
        }
        Debug.Log("Completed smiles "+folder);
    }

    // Watch both performances in a shared shot, driven by the very same
    // calls as the gate, the island and its final scene.
    static void RecordGestures(Scene scene,Camera cam,Material pool,Transform backdrop,
                               Texture2D image,string folder,bool stills,bool motion){
        var water=LumenShots.PreviewWater(0);
        var girl=new Spirit(false,water);
        var boy=new Spirit(true,water);
        SceneManager.MoveGameObjectToScene(girl.root.gameObject,scene);
        SceneManager.MoveGameObjectToScene(boy.root.gameObject,scene);
        using var left=new LumenShots.PosePreview(girl.root);
        using var right=new LumenShots.PosePreview(boy.root);
        pool.SetFloat("_Study",1);
        pool.SetVector("_Choice",new Vector4(.52f,.52f,0,0));
        int fps=motion?48:Rate;
        int count=motion?18*fps:GestureCount;
        for(int frame=0;frame<count;frame++){
            if(!Application.isBatchMode && frame%6==0 && EditorUtility.DisplayCancelableProgressBar(
                "空灵岛","正在渲染双人动作",frame/(float)count))return;
            float t=frame/(float)fps;
            float sit=Ease(28.18f,28.78f,t)-Ease(33.13f,33.81f,t);
            float depth=Ease(41.91f,43.32f,t)-Ease(46.41f,47.91f,t);
            float narrative=t>=34 && t<42?14.5f+t-34:-1;
            int mode=t>=28.25f && t<33.25f?2:t>=25.75f && t<27.62f?3:0;
            float gap=1.064f-.12f*sit+.048f*depth;
            float elevation=.989f-.24f*sit+.031f*depth;
            float size=1.224f-.116f*sit+.066f*depth;
            float level=-2.06f*depth;
            if(motion){
                level=1.8f*(Ease(4.5f,5.52f,t)-Ease(11.4f,12.5f,t));
                elevation+=.1f*Ease(6,8,t)-.1f*Ease(10,11.5f,t);
                gap+=.13f*(Ease(5,6.5f,t)-Ease(11,12.5f,t));
            }
            void Pose(Spirit actor,int delay){
                if(motion){
                    MotionPose(actor,frame,fps,gap,level);
                    return;
                }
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
            if(motion)File.WriteAllBytes(Path.Combine(folder,$"Move{frame+1:D4}.jpg"),image.EncodeToJPG(96));
            else File.WriteAllBytes(Path.Combine(folder,$"Gesture{frame+1:D4}.png"),image.EncodeToPNG());
            if(frame%96==0)Debug.Log("Gesture frame "+(frame+1));
        }
        Debug.Log((motion?"Completed motion ":"Completed gestures ")+folder);
    }

    // Keep the camera level with the two roots for a clear view of leg
    // travel, then turn back to see the supporting hand on each strike.
    static void MotionPose(Spirit actor,int frame,int fps,float gap,float level){
        float t=frame/(float)fps;
        float side=actor.Male?-1:1;
        float bank=Ease(4.4f,6.4f,t)-Ease(10.25f,12.65f,t);
        float speed=9*(Ease(7.6f,8.85f,t)-Ease(10.25f,11.65f,t));
        float turn=12+bank*(actor.Male?44:72)+32*(Ease(12.4f,13.7f,t)-Ease(15.4f,17.4f,t));
        int beat=frame-13*fps-(actor.Male?fps/4:0);
        int sign=beat==0 || beat==fps*3/4?0:beat==fps*2?(actor.Male?2:1):beat==fps*3?(actor.Male?4:3):-1;
        actor.PreviewCast(1f/fps,sign);
        actor.Put(new Vector3(side*gap,level,0),-side*turn,speed,level>0?1:0,t+4.24f,0);
    }

    // Same orthographic sensor, aim and yaw as the first three cameras
    // in traveler_views.py. Render the runtime skin directly, at spawn.
    static void RecordProfiles(Scene scene,Camera cam,Texture2D frame,string folder){
        cam.backgroundColor=new Color(.215f,.238f,.245f);
        foreach(bool male in new[]{false,true}){
            var hero=new Spirit(male);
            var name=male?"Rowan":"Muguet";
            string path=Path.Combine(folder,name);
            Directory.CreateDirectory(path);
            SceneManager.MoveGameObjectToScene(hero.root.gameObject,scene);
            var model=hero.root.GetComponentsInChildren<Transform>().Single(t=>t.name==name);
            var skins=model.GetComponentsInChildren<SkinnedMeshRenderer>();
            foreach(var skin in skins){
                if(skin.name=="Wings")skin.enabled=false;
                skin.updateWhenOffscreen=true;
            }
            var face=skins.Single(s=>s.name=="Face");
            int smile=face.sharedMesh.GetBlendShapeIndex("Open smile");
            if(smile<0||Mathf.Abs(face.GetBlendShapeWeight(smile)-94)>.01f)
                throw new InvalidOperationException("Spawn smile changed: "+name);
            var scale=model.lossyScale;
            if(Mathf.Abs(scale.y-scale.x)+Mathf.Abs(scale.y-scale.z)>.0001f)
                throw new InvalidOperationException("Nonuniform model scale: "+name);
            // The fitted head joint lies at portrait row 321.364. Keep
            // its small depth offset out of the camera pivot.
            var head=face.bones.Single(b=>b.name=="Head");
            var middle=model.position;
            middle.y=head.position.y+(321.364f-258)*.0015f*scale.y;
            cam.orthographicSize=.487f*scale.y*.5f;
            void Capture(string file){
                cam.Render();
                RenderTexture.active=cam.targetTexture;
                frame.ReadPixels(new Rect(0,0,frame.width,frame.height),0,0,false);
                File.WriteAllBytes(Path.Combine(path,file),frame.EncodeToPNG());
            }
            int index=0;
            foreach(float yaw in new[]{0f,17f,90f}){
                var point=middle+(yaw==17?Vector3.left*.024f*scale.x:Vector3.zero);
                var dir=Quaternion.AngleAxis(-yaw,Vector3.up)*Vector3.forward;
                cam.transform.SetPositionAndRotation(point+dir*4,Quaternion.LookRotation(-dir,Vector3.up));
                Capture($"Head{++index}.png");
            }
            // Render the second pose independently. Editor camera renders
            // in one frame can reuse the previous skinned vertex buffer.
            var rest=Object.Instantiate(face,face.transform.parent,false);
            try{
                face.enabled=false;
                rest.SetBlendShapeWeight(smile,0f);
                Capture("HeadRest.png");
                if(File.ReadAllBytes(Path.Combine(path,"Head3.png")).SequenceEqual(
                   File.ReadAllBytes(Path.Combine(path,"HeadRest.png"))))
                    throw new InvalidOperationException("Unchanged lip contact: "+name);
            }finally{
                face.enabled=true;
                Object.DestroyImmediate(rest.gameObject);
            }
            Debug.Log($"Spawn portrait {name} at {middle:F5}, scale {scale:F5}");
            hero.root.gameObject.SetActive(false);
            Object.DestroyImmediate(hero.root.gameObject);
        }
        Debug.Log("Registered game heads "+folder);
    }

    // Orbit the game meshes with the pose held fixed. A moving shoulder
    // or a yaw-dependent expression would obscure the profile comparison.
    sealed class Closeup : IDisposable {
        readonly Spirit hero;
        readonly LumenShots.PosePreview preview;
        readonly Vector3 origin,front,up;
        readonly float radius;
        readonly string detail;

        public Closeup(bool male,Scene scene,string detail){
            this.detail=detail;
            hero=new Spirit(male);
            SceneManager.MoveGameObjectToScene(hero.root.gameObject,scene);
            var skins=hero.root.GetComponentsInChildren<SkinnedMeshRenderer>();
            var body=skins.Single(s=>s.name=="Body");
            foreach(var skin in skins)
                skin.enabled=detail=="Face"?skin.name!="Wings":skin==body;
            preview=new LumenShots.PosePreview(hero.root);
            preview.Sample();
            hero.root.gameObject.SetActive(false);
            var bones=body.bones.ToDictionary(t=>t.name);
            Vector3 Joint(string id)=>bones[id].position;
            if(detail=="Face"){
                // Centre on the ear axis, allowing the fringe and the top
                // curl to turn in frame. Use the character's default open smile.
                var hair=preview.Display(skins.Single(s=>s.name=="Hair"));
                var face=preview.Display(skins.Single(s=>s.name=="Face"));
                float top=hair.sharedMesh.vertices.Max(p=>hair.transform.TransformPoint(p).y);
                float chin=face.sharedMesh.vertices.Min(p=>face.transform.TransformPoint(p).y);
                float depth=Joint("Head").z;
                float width=face.sharedMesh.vertices.Max(v=>{
                    var p=face.transform.TransformPoint(v);
                    return new Vector2(p.x,p.z-depth).magnitude;
                });
                radius=Mathf.Max((top-chin)*.827f,width*1.071f*Height/Width);
                origin=new Vector3(0,top-.865f*radius,depth);
                front=Vector3.forward;
                up=Vector3.up;
                return;
            }

            // Keep only one side so the opposite limb cannot enter the
            // silhouette. Trim the forearm or shin beyond the crop.
            var display=preview.Display(body);
            bool hand=detail=="Hand";
            var anchor=bones[hand?"Forearm.L":"Shin.R"];
            var selected=body.bones.Select(b=>b.IsChildOf(anchor)).ToArray();
            var weights=body.sharedMesh.boneWeights;
            var mesh=display.sharedMesh;
            var faces=mesh.triangles;
            bool Keep(int i)=>selected[weights[faces[i]].boneIndex0];
            var indices=Enumerable.Range(0,faces.Length/3).Select(i=>3*i)
                .Where(i=>Keep(i)&&Keep(i+1)&&Keep(i+2))
                .SelectMany(i=>new[]{faces[i],faces[i+1],faces[i+2]}).ToArray();
            mesh.triangles=indices;
            var points=mesh.vertices;
            var region=indices.Distinct().Select(i=>display.transform.TransformPoint(points[i])).ToArray();
            if(hand){
                var wrist=Joint("Hand.L");
                up=(Joint("Middle.L")-wrist).normalized;
                var knuckles=Joint("Little.L")-Joint("Index.L");
                front=Vector3.Cross(knuckles,up).normalized;
                if(Vector3.Dot(front,Joint("ThumbTip.L")-wrist)>0)front=-front;
                var axis=Vector3.Cross(up,front);
                var palm=region.Select(p=>p-wrist).Where(v=>Vector3.Dot(v,up)>=0).ToArray();
                float Mid(Vector3 a)=>(palm.Min(v=>Vector3.Dot(a,v))+palm.Max(v=>Vector3.Dot(a,v)))*.5f;
                float reach=palm.Max(v=>Vector3.Dot(up,v));
                radius=reach*.708f;
                origin=wrist+up*(reach-.84f*radius)+axis*Mid(axis)+front*Mid(front);
            }else{
                up=Vector3.up;
                var ankle=Joint("Foot.R");
                front=Vector3.ProjectOnPlane(Joint("Third.R")-ankle,up).normalized;
                var foot=region.Where(p=>p.y<ankle.y+.03f).ToArray();
                var across=Vector3.Cross(up,front);
                float toe=foot.Max(p=>Vector3.Dot(p,front));
                float heel=foot.Min(p=>Vector3.Dot(p,front));
                float middle=(foot.Max(p=>Vector3.Dot(p,across))+foot.Min(p=>Vector3.Dot(p,across)))*.5f;
                radius=(toe-heel)*.7f;
                origin=front*((toe+heel)*.5f)+across*middle+up*(ankle.y+.017f);
            }
        }

        public void Capture(Camera camera,Transform background,Texture2D frame,int offset,float t){
            hero.root.gameObject.SetActive(true);
            float turn=360*t;
            float elevation=detail=="Face"?2:0;
            var point=origin;
            camera.farClipPlane=15;
            if(detail=="Foot"){
                // First a complete revolution, then a continuous tilt to
                // the sole and back. Keep a stable up vector at the pole.
                turn=360*Ease(0,.72f,t);
                float sole=Ease(.73f,.837f,t)-Ease(.89f,.994f,t);
                elevation=Mathf.Lerp(14+19*Mathf.Pow(Mathf.Max(0,Mathf.Cos(turn*Mathf.Deg2Rad)),4),-90,sole);
                point.y=Mathf.Lerp(origin.y,.031f,sole);
                // Keep the calf behind the heel plane when looking up from below.
                camera.farClipPlane=5+Mathf.Lerp(.62f,.034f,Ease(.72f,.99f,sole));
            }
            float a=elevation*Mathf.Deg2Rad;
            var axis=Quaternion.AngleAxis(turn,up)*front;
            var direction=axis*Mathf.Cos(a)+up*Mathf.Sin(a);
            var rise=up*Mathf.Cos(a)-axis*Mathf.Sin(a);
            camera.transform.SetPositionAndRotation(point+5*direction,Quaternion.LookRotation(-direction,rise));
            camera.orthographicSize=radius;
            background.localPosition=Vector3.forward*Mathf.Min(10,camera.farClipPlane-.002f);
            background.localScale=new Vector3(camera.aspect,1,1)*(2*radius);
            camera.Render();
            RenderTexture.active=camera.targetTexture;
            frame.ReadPixels(new Rect(0,0,Width,Height),offset,0,false);
            hero.root.gameObject.SetActive(false);
        }
        public void Dispose(){
            preview.Dispose();
            Object.DestroyImmediate(hero.root.gameObject);
        }
    }

    static void RecordOrbits(Scene scene,Camera camera,Material mat,Transform background,
                             Texture2D image,string folder,bool stills){
        const int count=12*Rate;
        var field=new Texture2D(128,128,TextureFormat.RGB24,false);
        try{
            // Soft light across the neutral backdrop, constant for every angle.
            for(int y=0;y<128;y++)for(int x=0;x<128;x++){
                float d=new Vector2((x-63.5f)/80,(y-69)/93f).sqrMagnitude;
                field.SetPixel(x,y,Color.Lerp(new Color(.10f,.151f,.165f),new Color(.258f,.36f,.365f),Mathf.Exp(-1.99f*d)));
            }
            field.wrapMode=TextureWrapMode.Clamp;
            field.Apply();
            mat.shader=Shader.Find("Unlit/Texture");
            mat.mainTexture=field;
            foreach(var part in new[]{"Face","Hand","Foot"}){
                string path=Path.Combine(folder,part);
                Directory.CreateDirectory(path);
                using var left=new Closeup(false,scene,part);
                using var right=new Closeup(true,scene,part);
                for(int i=0;i<count;i++){
                    if(stills && i%12!=0)continue;
                    float t=i/(float)count;
                    if(!Application.isBatchMode && i%8==0 && EditorUtility.DisplayCancelableProgressBar(
                        "空灵岛","渲染双人环绕特写 "+part,t))return;
                    left.Capture(camera,background,image,0,t);
                    right.Capture(camera,background,image,Width,t);
                    File.WriteAllBytes(Path.Combine(path,$"Orbit{i+1:D4}.png"),image.EncodeToPNG());
                }
                Debug.Log("Completed orbit "+path);
            }
        }finally{
            Object.DestroyImmediate(field);
        }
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
