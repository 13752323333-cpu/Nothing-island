using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Render the lighting, colour study and player checks together, without moving
// a live character, changing saves or watching for files in a second project.
public static class ForestSmoke {
    [MenuItem("Kongling/Check Forest",true)]
    static bool Ready() => !EditorApplication.isPlayingOrWillChangePlaymode &&
        !EditorApplication.isCompiling && SceneManager.GetActiveScene().path=="Assets/Scenes/Meadow.unity";

    [MenuItem("Kongling/Check Forest")]
    public static void Check(){
        if(!Ready())throw new InvalidOperationException("Open Meadow in Edit mode first.");
        var path=Path.GetFullPath("Build/Photos/Forest-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
        Directory.CreateDirectory(path);
        var original=SceneManager.GetActiveScene();
        var asyncShaders=ShaderUtil.allowAsyncCompilation;
        var previousTarget=RenderTexture.active;
        var floats=new[]{"_WakeActors","_Woods","_Dusk","_Breeze","_HasPaint","_GroveMix","_GroveCalm","_HighView","_WaterView","_IslandPresence","_IslandNumber","_MistDistance"}.ToDictionary(k=>k,k=>Shader.GetGlobalFloat(k));
        var textures=new[]{"_WaysideSoil","_Loam","_BarkPaint","_LeafCookie","_TrunkColor","_TrunkMask","_TrunkNormal","_OrchardCanopy","_WoodlandGaps","_ForestLitter","_ForestOcclusion"}.ToDictionary(k=>k,k=>Shader.GetGlobalTexture(k));
        var vectors=new[]{"_WaysideWindow","_GroveLight","_GroveDir","_GroveFog","_GroveSky","_GroveMid","_GroveGround",
            "_BrushEnd","_GuestFar","_GuestEnd","_SoleL","_SoleR","_GuestL","_GuestR",
            "_ToesL","_ToesR","_OtherToesL","_OtherToesR",
            "_BrushNow","_BrushNear","_BrushFar","_BrushGuest","_BrushTail","_LeafLight","_Traveller","_IslandSun","_IslandMist","_IslandSky","_IslandLight","_IslandOrigin","_TeaLamp","_PorchA","_PorchB"}.ToDictionary(k=>k,k=>Shader.GetGlobalVector(k));
        var canopy=Shader.GetGlobalMatrix("_ToCanopy");
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        try {
            SceneManager.SetActiveScene(scene);
            ShaderUtil.allowAsyncCompilation=false;
            Render(path);
            Debug.Log("Kongling forest check passed. "+path);
        } finally {
            ShaderUtil.allowAsyncCompilation=asyncShaders;
            RenderTexture.active=previousTarget;
            // Release the transient camera's settings before switching scenes.
            foreach(var root in scene.GetRootGameObjects())
                if(root.TryGetComponent<GroveLighting>(out var lighting))lighting.enabled=false;
            SceneManager.SetActiveScene(original);
            EditorSceneManager.CloseScene(scene,true);
            foreach(var kv in floats)Shader.SetGlobalFloat(kv.Key,kv.Value);
            foreach(var kv in textures)Shader.SetGlobalTexture(kv.Key,kv.Value);
            foreach(var kv in vectors)Shader.SetGlobalVector(kv.Key,kv.Value);
            Shader.SetGlobalMatrix("_ToCanopy",canopy);
            EditorUtility.UnloadUnusedAssetsImmediate();
        }
    }

    // Probe actual capsule motion, including sliding, steps and buoyancy.
    // A two-second run at 6 m/s should retain 95% of its forward distance.
    static void CheckPaths(Meadow world,SpiritMotor motor){
        var map=world.chart;
        Physics.SyncTransforms();
        for(int i=0;i<map.islands.Length;i++){
            int clear=0,total=0;
            void Sample(Vector3 start){
                for(int k=0;k<16;k++){
                    var dir=Quaternion.Euler(0,k*22.5f,0)*Vector3.forward;
                    var p=motor.Reset(start);
                    var origin=p;
                    bool grounded=true;
                    float up=0;
                    for(int j=0;j<40;j++)p=motor.Move(dir*6,.05f,false,false,ref grounded,ref up);
                    if(Vector3.Dot(p-origin,dir)>11.4f)clear++;
                    total++;
                }
            }
            Sample(map.Home(i));
            foreach(var seed in map.seeds){
                float h=map.Floor(seed.P,out int owner);
                if(owner!=i)continue;
                var start=new Vector3(seed.x,h,seed.z);
                if((motor.Reset(start)+Vector3.up-seed.P).sqrMagnitude>=2.65f)
                    throw new InvalidOperationException("Blocked seed "+seed.P);
                Sample(start);
            }
            Debug.Log("Open runs on island "+i+" "+clear+"/"+total);
            if(clear*3<total*2)throw new InvalidOperationException("Crowded trails on island "+i);
        }
        world.CheckGardens();
        world.CheckApproaches(motor);
        // Verify that both meshes meet around every deformed coastline.
        var colliders=UnityEngine.Object.FindObjectsByType<MeshCollider>();
        for(int i=0;i<map.islands.Length;i++){
            var land=map.islands[i];
            var shore=Array.Find(colliders,c=>c.name=="Rock"+i);
            var field=Array.Find(colliders,c=>c.name=="Field"+i);
            if(!shore||!field)throw new InvalidOperationException("Missing island shell "+i);
            var points=shore.sharedMesh.vertices;
            var top=field.sharedMesh.vertices;
            var triangles=field.sharedMesh.triangles;
            for(int j=0;j<triangles.Length;j+=3){
                var a=top[triangles[j]];
                if(Vector3.Cross(top[triangles[j+1]]-a,top[triangles[j+2]]-a).y<=0)
                    throw new InvalidOperationException("Folded field on island "+i+" at "+a);
            }
            var rim=new System.Collections.Generic.HashSet<Vector3>(top);
            int seam=0;
            foreach(var v in points)if(rim.Contains(v))seam++;
            if(seam<128)throw new InvalidOperationException("Open coast "+i+" joined "+seam);
            float highest=float.MinValue,lowest=float.MaxValue;
            for(int j=0;j<96;j++){
                var dir=Quaternion.Euler(0,j*3.75f,0)*Vector3.forward;
                for(float r=.5f;r<1.22f;r+=.07f){
                    var q=land.P+dir*(r*land.s);
                    if(!field.Raycast(new Ray(q+Vector3.up*50,Vector3.down),out var hit,90))continue;
                    highest=Mathf.Max(highest,hit.point.y);
                    lowest=Mathf.Min(lowest,hit.point.y);
                }
            }
            if(highest-lowest<7)throw new InvalidOperationException("Flat coast "+i);
            Debug.Log("Coast "+i+" joined "+seam+" range "+(highest-lowest));
        }
        var cove=HiddenCove.Center;
        var deck=cove+new Vector3(.79f,0,-.613f)*9.9f;
        float deckHeight=IslandContact.Surface(deck,2.5f)-cove.y;
        if(deckHeight<.52f||deckHeight>1.1f)throw new InvalidOperationException("Jetty contact "+deckHeight);
        var fly=motor.Reset(cove+new Vector3(0,6.6f,17),false);
        for(int i=0;i<140;i++)fly=motor.Dive(Vector3.forward*7,1/60f);
        if(fly.z<cove.z+32)throw new InvalidOperationException("Blocked moon gate "+fly);
        Debug.Log("Moon gate and jetty passed");
        for(int side=-1;side<=1;side++){
            var p=motor.Reset(new Vector3(-4.5f,1,-13+side*1.55f));
            bool grounded=true;
            float up=0;
            for(int j=0;j<90;j++){
                p=motor.Move(Vector3.right*6,1f/60,false,false,ref grounded,ref up);
                if(Mathf.Abs(p.y-map.islands[0].Floor(p))>.14f)
                    throw new InvalidOperationException("Lost bridge contact at "+p);
            }
            if(p.x<4.3f)throw new InvalidOperationException("Blocked crossing at "+p);
        }
    }

    // Glide along two independent lanes. Inspect the air wake and water.
    static void CheckContacts(Meadow world,Spirit a,Spirit b,Footprints prints){
        var marks=SceneManager.GetActiveScene().GetRootGameObjects().Single(o=>o.name=="Footprints")
            .GetComponent<MeshFilter>().sharedMesh;
        const float step=.02f;
        float t=8;
        Vector3 Ground(float x,float z){
            var p=world.chart.islands[0].P+new Vector3(x,0,z);
            p.y=world.chart.islands[0].Floor(p);
            p.y=IslandContact.Surface(p,1.7f);
            return p;
        }
        world.wake.Clear();
        b.root.gameObject.SetActive(true);
        void Frame(float z,float speed){
            var p=Ground(0,z);var q=Ground(1.45f,z);
            t+=step;
            a.Put(p,0,speed,0,t,p.y);b.Put(q,0,speed,0,t,q.y);
            world.wake.Tick(t,step,p,true,q);
            prints.Step(step,a,true,b,true,true);
        }
        for(int i=0;i<=80;i++)Frame(4.4f+i*.06f,3);
        var head=Shader.GetGlobalVector("_BrushNow");
        var peer=Shader.GetGlobalVector("_BrushGuest");
        if(Shader.GetGlobalFloat("_WakeActors")!=2 || head.w<.6f || peer.w<.6f ||
           head.z-Shader.GetGlobalVector("_BrushEnd").z<2 || peer.z-Shader.GetGlobalVector("_GuestEnd").z<2)
            throw new InvalidOperationException("Missing swept path");
        var uv=marks.uv;var v=marks.vertices;
        int first=0,second=0;
        for(int i=Footprints.PatchPoints/2;i<uv.Length;i+=Footprints.PatchPoints)if(uv[i].y>0){
            if(v[i].x<head.x+.7f)first++;else second++;
        }
        if(first<4 || second<4)throw new InvalidOperationException($"Missing low glide paths {first} / {second}");
        for(int i=0;i<60;i++)Frame(9.2f,0);
        if(!uv.SequenceEqual(marks.uv) || Shader.GetGlobalVector("_GuestEnd").w>0)
            throw new InvalidOperationException("Motion continued at rest");
        var pool=world.pools.all[0];
        var water=pool.renderer.sharedMaterial;
        var left=pool.At(0,.15f);var right=pool.At(Mathf.PI,.15f);
        world.wake.Tick(t+=step,step,left,true,right);
        if((left-(Vector3)Shader.GetGlobalVector("_BrushEnd")).sqrMagnitude>.001f ||
           water.GetFloat("_HasRipples")!=0)throw new InvalidOperationException("Trail across teleport");
        for(int i=1;i<=8;i++)world.wake.Tick(t+=step,step,left+Vector3.forward*(i*.04f),true,right+Vector3.back*(i*.04f));
        var waves=water.GetVectorArray("_Ripples");
        if(water.GetFloat("_HasRipples")!=1 || !waves.Any(x=>x.w>0 && x.x>pool.x) || !waves.Any(x=>x.w>0 && x.x<pool.x))
            throw new InvalidOperationException("Missing simultaneous ripples");
        for(int i=0;i<80;i++)world.wake.Tick(t+=step,step,left,false,right);
        if(Shader.GetGlobalFloat("_WakeActors")!=1 || Shader.GetGlobalVector("_BrushGuest").y>-400 ||
           water.GetFloat("_HasRipples")!=0)throw new InvalidOperationException("Guest or ripple survived timeout");
        b.root.gameObject.SetActive(false);
        world.wake.Clear();
        Debug.Log($"Hover contact passed. Ground wisps {first} / {second}, two wakes, idle, teleport and departure");
    }

    static void Render(string path){
        CameraChecks.Run();
        var cam=new GameObject("Forest check").AddComponent<Camera>();
        cam.enabled=false;
        cam.clearFlags=CameraClearFlags.Skybox;
        cam.nearClipPlane=.066f;cam.farClipPlane=770;
        var world=new Meadow();
        using var cove=new HiddenCove(world.pools);
        var probe=new GameObject("Trail check");
        try{
            var motor=new SpiritMotor(probe.transform,world.pools);
            CheckPaths(world,motor);
            IslandGame.CheckSkiff(world,motor);
        }
        finally{UnityEngine.Object.DestroyImmediate(probe);}
        var spirit=new Spirit(world);
        var guest=new Spirit(world,true);guest.root.gameObject.SetActive(false);
        var prints=new Footprints(world);
        using var mirror=new IslandMirror(world,cam,spirit,guest);
        var forest=new QuietGrove(world);
        if(forest.TwigCount<1)throw new InvalidOperationException("No windfall");
        Vector3 twig=forest.FirstTwig;
        var feet=twig-Vector3.up*.10f;
        var away=feet+Vector3.forward*1.62f;
        void Simulate(int frames,Vector3 pos,bool sitting=false,bool onFoot=true,bool here=true){
            for(int i=0;i<frames;i++)forest.Step(.02f,pos,sitting,onFoot,here);
        }
        Simulate(1,away);
        var tree=world.ReferenceTree;
        if(tree==null)
            throw new InvalidOperationException("Incomplete grove coverage");
        var o=tree.P;
        var ambient=RenderSettings.ambientMode;
        var distance=QualitySettings.shadowDistance;
        var hdr=cam.allowHDR;
        var sun=RenderSettings.sun;
        var fog=RenderSettings.fog;
        const float time=4;
        void CheckLighting(int index){
            var component=cam.GetComponent<GroveLighting>();
            if(index>=0){
                if(!component || !component.enabled || (Shader.GetGlobalFloat("_GroveMix")>0)!=(index==0) || Shader.GetGlobalFloat("_IslandPresence")<=0 ||
                   !cam.allowHDR || !RenderSettings.sun || RenderSettings.sun.shadows!=LightShadows.Soft)
                    throw new InvalidOperationException("Missing grove lighting");
            }else if(cam.transform.position.y<100){
                if(!component || !component.enabled || !cam.allowHDR || !RenderSettings.sun ||
                   RenderSettings.sun.shadows!=LightShadows.Soft || QualitySettings.shadowDistance<38 ||
                   Vector3.Dot(-RenderSettings.sun.transform.forward,Shader.GetGlobalVector("_IslandSun"))<.999f)
                    throw new InvalidOperationException("Lost shared sunlight in flight");
            }else if((component && component.enabled) || Shader.GetGlobalFloat("_GroveMix")!=0 ||
                     QualitySettings.shadowDistance!=distance || RenderSettings.ambientMode!=ambient ||
                     RenderSettings.sun!=sun || cam.allowHDR!=hdr || RenderSettings.fog!=fog)
                throw new InvalidOperationException("Forest settings leaked outside the grove");
        }
        void Photo(string name,int index,Vector3 p,Vector3 eye,Vector3 aim,float face=0,int pose=0,int fov=58,bool hero=true){
            if(index>=0)p.y=world.chart.Floor(p,out _);
            if(name.StartsWith("house")){
                var ground=IslandContact.Surface(p,2.23f);
                if(ground>p.y-2)p.y=ground;
            }
            spirit.root.gameObject.SetActive(hero);
            world.wake.Clear();
            if(hero){
                spirit.Put(p,face,0,pose,time,world.chart.Floor(p,out _));
                world.wake.Tick(time,.02f,p,false,default);
                prints.Step(.02f,spirit,false,guest,false,false);
            }
            cam.fieldOfView=fov;
            cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(aim-eye));
            forest.Step(.02f,p,false,false,index==0);
            world.Step(time,cam.transform,p,0,index);
            cove.Step(time);
            world.CheckDetail(index,p);
            CheckLighting(index);
            if(name=="path"||name=="flight"||name.StartsWith("story"))world.CheckForestLight(index);
            const int w=1600,h=900;
            var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear,4);
            var prev=RenderTexture.active;
            var tex=new Texture2D(w,h,TextureFormat.RGB24,false,true);
            try {
                cam.targetTexture=rt;
                mirror.Step(index,p,face,0,pose,time,.0333f);
                cam.Render();cam.Render();
                RenderTexture.active=rt;
                tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
                File.WriteAllBytes(Path.Combine(path,name+".png"),tex.EncodeToPNG());
            } finally {
                cam.targetTexture=null;
                RenderTexture.active=prev;
                RenderTexture.ReleaseTemporary(rt);
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }
        var start=new Vector3(-2.43f,0,-13);
        void Bridge(string name)=>Photo(name,0,start,new Vector3(0,2.79f,-21.53f),new Vector3(0,2.79f,-13),87,3);
        void Roots(string name)=>Photo(name,0,o,o+new Vector3(4.3f,2.54f,-5.7f),o+new Vector3(.86f,1.31f,-.45f),fov:50,hero:false);
        Bridge("bridge");
        Photo("face",0,start,new Vector3(-2.43f,2.46f,-16.4f),new Vector3(-2.43f,2.16f,-13),155);
        Photo("path",0,new Vector3(0,0,9),new Vector3(0,3.6f,1.65f),new Vector3(0,1.62f,9));
        var clearing=new Vector3(0,0,9);
        var pivot=clearing+Vector3.up*(world.chart.Floor(clearing,out _)+1.54f);
        Photo("side-near",0,clearing,pivot-Vector3.right*3.4f,pivot);
        Photo("side-far",0,clearing,pivot-Vector3.right*13f,pivot);
        Photo("reverse",0,clearing,pivot+Vector3.forward*7f,pivot);
        Roots("roots");
        Photo("bark",0,o,o+new Vector3(-.73f,2.18f,-6.29f),o+new Vector3(.58f,1.37f,-.56f),fov:49,hero:false);
        Photo("clearing",0,o,o+new Vector3(5.78f,3.34f,-5.05f),o+new Vector3(1.07f,1.43f,-.52f),fov:52,hero:false);
        for(int i=1;i<world.chart.islands.Length;i++){
            var island=world.chart.islands[i].P;
            Photo("isle"+i,i,island+Vector3.back*13,island+new Vector3(i==2?4.5f:0,3.2f,-20),island+new Vector3(0,1,-13));
            var place=world.StorySpot(i);
            var at=place+new Vector3(-.94f,0,i==4?-4.12f:-2.7f);
            var camera=place+new Vector3(-1.43f,2.35f,-7.5f);
            var storyAim=place+new Vector3(.25f,1.47f,0);
            if(i==1){camera=place+new Vector3(-3.4f,2.9f,8.51f);at=place+new Vector3(-2.18f,0,3.74f);}
            if(i==2){camera=place+new Vector3(1.25f,2.5f,-8.9f);storyAim=place+new Vector3(.52f,1.03f,-.72f);at=place+new Vector3(.12f,0,-3.43f);}
            if(i==3){camera=place+new Vector3(-.45f,1.87f,-10.9f);at=place+new Vector3(1.76f,0,-6.72f);storyAim=place+Vector3.up*1.03f;}
            if(i==4){camera=place+new Vector3(.91f,2.69f,-9.42f);storyAim=place+Vector3.up*1.64f;}
            if(i==5){camera=place+new Vector3(2.4f,2.12f,-6.14f);storyAim=place+Vector3.up*1.24f;}
            Photo("story"+i,i,at,camera,storyAim,i==1?149:33,fov:54);
        }
        string[] homes={"Moss keeper's hut","Binder's cottage","Wind gallery","Rain pavilion","Woodworker's lodge","Moon landing"};
        for(int i=0;i<homes.Length;i++){
            var home=GameObject.Find(homes[i]).transform;
            Vector3 From(float x,float y,float z)=>home.TransformPoint(new Vector3(x,y,z));
            bool pier=i==5;
            var standing=From(pier?.15f:-.61f,0,pier?3.8f:i==4||i==2?-3.97f:-4.93f);
            var viewpoint=From(i==0?-1.05f:i==1?3.83f:pier?-.6f:i==4?-.25f:i==2?-.61f:2.3f,pier?2.32f:2.48f,pier?9.43f:i==2?-8.35f:i==4?-9.78f:-11.35f);
            var houseAim=From(0,pier?1.76f:i==2?1.81f:i==4?1.82f:2.08f,pier?-3.47f:-1.54f);
            Photo("house"+i,i,standing, viewpoint,houseAim,pier?180:i==0?-63:i==1?48:i==3?-50:i==2?41:38,fov:i==2?72:i==4?66:58,hero:!pier);
            if(i==0||i==1||i==4)
                Photo("room"+i,i,home.position,From(-.81f,1.67f,-1.76f),From(.38f,1.41f,1.01f),fov:69,hero:false);
        }
        Roots("roots-return");
        Bridge("bridge-return");
        world.CheckFlightWeather(cam);
        for(int i=0;i<world.chart.islands.Length;i++){
            var q=world.GardenCenter(i);
            var shoreEye=q+new Vector3(0,i==4?5.1f:2.6f,i==4?-16:-11);
            Photo("shore"+i,i,shoreEye,shoreEye,q+new Vector3(0,i==4?8.6f:4.31f,4),hero:false);
        }
        var lagoon=HiddenCove.Center;
        Photo("willows",-1,HiddenCove.Spawn,lagoon+new Vector3(0,4.55f,-19),lagoon+new Vector3(0,5.3f,3),fov:53,hero:false);
        Photo("inlet",-1,HiddenCove.Spawn,lagoon+new Vector3(-31,41,-89),lagoon+Vector3.up,fov:53,hero:false);
        Photo("flight",-1,new Vector3(0,26,-13),new Vector3(0,30,-20),new Vector3(0,25,-13),pose:1);
        // The gate, both sides of the flight boundary and the lower garden
        // are captured with the same settings as the ground-level frames.
        Photo("upper",-1,new Vector3(3,124,68),new Vector3(3,136,47),new Vector3(0,38,116),hero:false);
        Photo("gate",-1,new Vector3(3,63,96),new Vector3(3,81,72),new Vector3(3,39,114),pose:1,fov:63);
        Photo("arch",-1,new Vector3(4,49,41),new Vector3(4,53,31),new Vector3(3,56,112),pose:1,fov:70);
        Photo("terrace",-1,new Vector3(54,34,102),new Vector3(50,40,91),new Vector3(59,35,118),pose:1);
        Photo("fall",-1,new Vector3(60,19,68),new Vector3(76,17,63),new Vector3(59,24,111),hero:false);
        Photo("aqueduct",-1,new Vector3(-83,26,-43),new Vector3(-79,31,-39),new Vector3(-86,21,-76),hero:false);
        Photo("ascent",-1,new Vector3(0,16.4f,-13),new Vector3(0,20,-20),new Vector3(0,15,-13),pose:1);
        Photo("rim",-1,new Vector3(-1,24,81),new Vector3(-12,32,87),new Vector3(0,8,41),hero:false);
        using(var havens=new CloudHavens()){
            for(int i=0;i<CloudHavens.Places.Length;i++){
                var center=CloudHavens.Places[i];
                havens.Step(center,time);
                var sky=SceneManager.GetActiveScene().GetRootGameObjects().Single(o=>o.name==CloudHavens.Names[i]);
                var mesh=sky.GetComponent<MeshFilter>().sharedMesh;
                var v=mesh.vertices;var uv=mesh.uv;var tri=mesh.triangles;
                int n=0;
                for(int k=0;k<tri.Length && uv[tri[k]].x==0;k+=3){
                    var a=v[tri[k]];
                    if(Vector3.Cross(v[tri[k+1]]-a,v[tri[k+2]]-a).y<=0)
                        throw new InvalidOperationException("Folded sky meadow "+i);
                    n++;
                }
                var p=center+new Vector3(-3.16f,0,-9.32f);
                if(n<5000 || !sky.GetComponent<MeshCollider>().Raycast(new Ray(p+Vector3.up*2,Vector3.down),out var hit,4)
                   || !uv.Any(x=>x.x==2 && x.y<-.5f) || !uv.Any(x=>x.x==3 && x.y<-.5f))
                    throw new InvalidOperationException("Missing sky meadow, rooted grass or flowers "+i);
                for(int j=0;j<19;j++){
                    float z=2-j*.99f;
                    var q=center+new Vector3(1.29f*Mathf.Sin(z*.22f),0,z);
                    if(!sky.GetComponent<MeshCollider>().Raycast(new Ray(q+Vector3.up*3,Vector3.down),out var step,6)
                       || step.normal.y<.9f)throw new InvalidOperationException($"Sky step {i}/{j} has no footing");
                }
                p=hit.point;
                Photo("haven"+i,-1,p,p+new Vector3(-1.54f,1.94f,-3.22f),p+Vector3.up*.69f,36,fov:56);
                Debug.Log($"Sky meadow {i} passed. Terrain triangles {n}");
            }
        }
        // Use the real scene placement, without synthesizing input or changing saves.
        var eye=twig+new Vector3(.31f,.68f,-1.55f);
        var aim=twig+new Vector3(.035f,.17f,0);
        Simulate(20,feet+Vector3.up*1.7f,false,false);
        Simulate(10,away);
        if(forest.FirstGrowth!=0)throw new InvalidOperationException("Windfall grew without contact");
        Photo("dry",0,away,eye,aim,fov:43,hero:false);
        forest.Step(.02f,away,false,true,true,feet,true);
        Simulate(82,away);
        if(forest.FirstGrowth!=1)throw new InvalidOperationException("Unfinished shoot");
        Photo("shoot",0,away,eye,aim,fov:43,hero:false);
        Simulate(225,away,true);
        if(forest.Calm!=1)throw new InvalidOperationException("Wind did not settle");
        forest.Listen(away,Vector3.forward);
        forest.Listen(away,Vector3.forward);
        Simulate(50,away);
        if(forest.Replies!=0)throw new InvalidOperationException("Immediate answer");
        Simulate(51,away);
        if(forest.Replies!=1||(forest.ReplyPoint-away).magnitude<8)
            throw new InvalidOperationException("Missing or duplicate distant answer");
        Simulate(27,away);
        if(forest.Calm!=0)throw new InvalidOperationException("Wind did not return");
        forest.Listen(away,Vector3.forward);
        Simulate(1,away,false,false,false);
        Simulate(120,away);
        if(forest.Replies!=1||forest.FirstGrowth!=1)throw new InvalidOperationException("Island transition leaked");
        forest.Leave();
        CheckContacts(world,spirit,guest,prints);
        foreach(var shader in Resources.LoadAll<Shader>(""))
            if(ShaderUtil.ShaderHasError(shader))
                throw new InvalidOperationException("Shader error in "+shader.name);
    }
}
