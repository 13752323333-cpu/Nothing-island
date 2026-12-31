using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class DeepCheck {
    internal static void CheckShaders(){
        foreach(string name in new[]{"Undersea","Traveler"}){
            var shader=Resources.Load<Shader>(name);
            if(!shader || !shader.isSupported || ShaderUtil.ShaderHasError(shader))
                throw new InvalidDataException("Cannot render dive with "+name+" on "+SystemInfo.graphicsDeviceType);
        }
    }
    [MenuItem("Kongling/Check Deep Seas")]
    public static void Capture(){
        if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)throw new Exception("Use Edit mode");
        var prior=SceneManager.GetActiveScene();
        // Batch mode can start with only an untitled scene. Unity refuses
        // to add another scene to it. Never replace an interactive scene.
        bool batch=Application.isBatchMode;
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,batch?NewSceneMode.Single:NewSceneMode.Additive);
        var original=RenderTexture.active;
        bool async=ShaderUtil.allowAsyncCompilation;
        try{
            ShaderUtil.allowAsyncCompilation=false;
            CheckShaders();
            SceneManager.SetActiveScene(scene);
            var world=new Meadow();
            using var cove=new HiddenCove(world.pools);
            using var sea=new DeepSea(false);
            var motor=new SpiritMotor(new GameObject("Dive check").transform,world.pools);
            Inspect(world,sea,motor);
            var eye=new GameObject("Below the spring").AddComponent<Camera>();
            eye.enabled=false;eye.nearClipPlane=.066f;eye.farClipPlane=325;
            eye.clearFlags=CameraClearFlags.Skybox;eye.fieldOfView=63;
            var hero=new Spirit(world);
            using var preview=new LumenShots.PosePreview(hero.root);
            using var reefs=new TideGardens(world);
            string path=Path.GetFullPath("Build/Photos/Deep");
            Directory.CreateDirectory(path);
            void Shot(string name,Vector3 p,Vector3 aim,float t,float distance){
                Vector3 target=p+Vector3.up*1.17f;
                var d=(aim-target).normalized;
                float boom=0;
                var camera=IslandContact.CameraPosition(target,-d,distance,1/60f,ref boom);
                eye.transform.SetPositionAndRotation(camera,Quaternion.LookRotation(target-camera));
                world.Step(t,eye.transform,p,0,-1);
                reefs.Step(t,p,eye.transform,-1);sea.Step(t,p);
                hero.Put(p,Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg+18,3,1,t,-100);
                preview.Sample();
                const int w=1600,h=900;
                var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear,4);
                var tex=new Texture2D(w,h,TextureFormat.RGB24,false,true);
                try{
                    eye.targetTexture=rt;eye.Render();eye.Render();
                    RenderTexture.active=rt;
                    tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
                    File.WriteAllBytes(Path.Combine(path,name+".png"),tex.EncodeToPNG());
                }finally{
                    eye.targetTexture=null;RenderTexture.active=original;
                    RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(tex);
                }
            }
            for(int i=0;i<DeepSea.Names.Length;i++){
                sea.Open(i);
                var cell=Shader.GetGlobalVector("_SwimCell");
                var sun=Shader.GetGlobalVector("_SwimSun");
                if((Vector3)cell!=sea.Origin || cell.w<=0 || sun.y<.66f ||
                   !Shader.GetGlobalTexture("_SwimDepth"))
                    throw new Exception("Traveler light not bound to sea "+i);
                sea.CheckGardens(motor);
                var b=sea.Ruin;float t=18+i*1.14f;
                sea.Step(t,b);
                Shot("Memory"+i,sea.Encounter+new Vector3(-1,0,-5),sea.Encounter,t,4);
                Shot("Window"+i,sea.Origin+new Vector3(0,-12,-34),sea.Origin+new Vector3(8,0,-24),t,4);
                // Keep the swimmer and the whole camera arm clear of the
                // wreck's gunwale and the bamboo screen behind the last gate.
                var gate=b+((i==TideMoment.Ship || i==TideMoment.Door)
                    ?new Vector3(-6.65f,8.36f,-12.8f):new Vector3(-2.8f,7.4f,-19));
                var look=b+new Vector3(.3f,7,0);
                var focus=gate+Vector3.up*1.17f;
                float arm=0;
                var view=IslandContact.CameraPosition(focus,(focus-look).normalized,7,1/60f,ref arm);
                if(Physics.CheckCapsule(gate+Vector3.up*.51f,gate+Vector3.up*1.43f,.50f,
                    1<<IslandContact.Layer,QueryTriggerInteraction.Ignore) || (view-focus).sqrMagnitude<6.9f*6.9f)
                    throw new Exception("Obstructed ruin approach "+i);
                Shot("Gate"+i,gate,look,t,7);
                Shot("Vista"+i,b+new Vector3(6,20,-30),b+Vector3.up*3,t+2,9);
                Shot("Flank"+i,sea.Origin+new Vector3(24,-19,-38),sea.Origin+new Vector3(48,-34,-9),t,6);
                Shot("Cave"+i,sea.Passage(.365f),sea.Pearl,t+3,5);
                Shot("Entry"+i,sea.Passage(0)+new Vector3(-1,1,-9),sea.Passage(.035f),t+1,5);
            }
            CheckShaders(); // Some variants compile only on the first draw.
            Debug.Log("Deep water photos "+path);
        }finally{
            RenderTexture.active=original;ShaderUtil.allowAsyncCompilation=async;
            if(!batch){SceneManager.SetActiveScene(prior);EditorSceneManager.CloseScene(scene,true);}
            EditorUtility.UnloadUnusedAssetsImmediate();
        }
    }
    static void Inspect(Meadow world,DeepSea sea,SpiritMotor motor){
        const float dt=1/60f;
        int springs=0;
        CheckStories();
        var shore=motor.Reset(HiddenCove.Spawn);
        if(!HiddenCove.Above(shore)||Mathf.Abs(shore.y-HiddenCove.Center.y-1.35f)>.4f)
            throw new Exception("Missing shore "+shore);
        var entrances=new System.Collections.Generic.List<IslandPools.Pool>(world.pools.all){world.pools.secret};
        foreach(var pool in entrances){
            if(pool.shallow){
                if(DeepSea.CanDive(pool,pool.At(0,0)-Vector3.up*4))throw new Exception("Shallow entrance");
                continue;
            }
            var water=pool.At(0,0)-Vector3.forward*.43f;
            var p=motor.Reset(water,false);
            float up=0;bool grounded=false;
            for(int k=0;k<102;k++)p=motor.Move(Vector3.zero,dt,false,true,ref grounded,ref up);
            if(!DeepSea.CanDive(pool,p))throw new Exception("Entrance inaccessible "+springs);
            p=motor.Reset(sea.Enter(pool,p),false);
            if(DeepSea.Region(p)!=pool.isle || world.pools.At(p)?.isle!=pool.isle)throw new Exception("Water identity");
            sea.Step(9,p);
            float deepest=0;
            for(int x=-90;x<=90;x+=3)for(int z=-90;z<=90;z+=3){
                if(x*x+z*z>86*86)continue;
                var probe=sea.Origin+new Vector3(x,0,z);
                float floorY=IslandContact.Surface(probe,0);
                if(floorY>DeepSea.Surface)throw new Exception("Missing floor at "+probe);
                deepest=Mathf.Max(deepest,DeepSea.Surface-floorY);
            }
            if(deepest<50 || deepest>90)throw new Exception("Unexpected depth "+deepest);
            Debug.Log("Measured seabed "+pool.isle+" depth "+deepest);
            // Leave room for the swimmer and chase camera to turn off the
            // descent at 19 m and follow either bank past the keepsakes.
            void OpenWater(Vector3 start,Vector3 end){
                Vector3 delta=end-start;
                if(IslandContact.Reach(sea.Origin+start,delta.normalized,delta.magnitude,2.5f)<delta.magnitude)
                    throw new Exception("Blocked sea flank "+sea.Isle+" from "+start+" to "+end);
            }
            for(int side=-1;side<=1;side+=2){
                var turn=new Vector3(38*side,-19,-39);
                OpenWater(new Vector3(0,-19,-45),turn);
                OpenWater(turn,new Vector3(43*side,-27,54));
            }
            var drift=Vector3.zero;
            void SwimTo(Vector3 point){
                for(int i=0;i<900;i++){
                    var delta=point-p;
                    if(delta.magnitude<.34f)return;
                    p=DeepSea.Swim(motor,Vector3.ClampMagnitude(delta/2.2f,1),false,false,false,dt,ref drift);
                }
                throw new Exception("Route "+sea.Isle+" stalled at "+(p-sea.Origin)+" heading to "+(point-sea.Origin));
            }
            // Approach from the opening, including inside the wreck.
            var target=sea.Encounter;
            SwimTo(target+Vector3.back*7+Vector3.up*4);
            SwimTo(target+Vector3.back*(pool.isle==TideMoment.Ship?.86f:3.1f)+Vector3.up*(pool.isle==TideMoment.Ship?-.55f:2));
            for(int k=0;k<=65;k++)sea.Step(9+.1f*k,p);
            if(!sea.Story.InReach)throw new Exception("Cannot reach "+sea.Isle);
            if(pool.isle==TideMoment.Shell && sea.Story.Revealed)throw new Exception("Shell opened before knock");
            if(!sea.TouchStory(p))throw new Exception("Missing interaction");
            for(int k=1;k<=146;k++)sea.Step(15.5f+.1f*k,p);
            if(!sea.Story.Revealed)throw new Exception("Unseen story "+pool.isle);
            Debug.Log("Emotion pass "+pool.isle+" "+TideMoment.Titles[pool.isle]);
            SwimTo(target+Vector3.back*6+Vector3.up*(pool.isle==TideMoment.Ship?0:4));
            SwimTo(target+Vector3.back*6+Vector3.up*10);
            SwimTo(sea.Ruin+Vector3.up*4);
            if(sea.Call(p,11)==null)throw new Exception("Silent ruin");
            // A raised chase camera needs an unobstructed view through both
            // mouths, including the last crossbar of the submerged reed hall.
            for(int end=0;end<=1;end++){
                var outward=Vector3.forward*(end*2-1);
                var eye=sea.Passage(end)+Vector3.up*3;
                if(IslandContact.Reach(eye,outward,11,.32f)<11)
                    throw new Exception("Blocked cave approach "+sea.Isle+" at end "+end);
            }
            SwimTo(sea.Passage(0));
            for(int j=1;j<=50;j++){
                var channel=sea.Passage(j/50f);
                SwimTo(channel);
                if(IslandContact.Reach(channel,Vector3.left,8,.51f)<8 ||
                   IslandContact.Reach(channel,Vector3.right,8,.51f)<8)
                    throw new Exception("Narrow passage "+sea.Isle+" at "+j);
                if(j==27 && sea.Call(p,16)==null)throw new Exception("Silent pearl");
            }
            if(sea.Count!=2)throw new Exception("Echo count");
            for(int j=49;j>=0;j--)SwimTo(sea.Passage(j/50f));
            SwimTo(sea.Passage(.54f));
            for(int j=0;j<185;j++)p=DeepSea.Swim(motor,Vector3.zero,true,false,true,dt,ref drift);
            if(p.y<sea.Pearl.y+3 || p.y>sea.Pearl.y+15)throw new Exception("Missing cave roof "+p);
            float floor=IslandContact.Surface(sea.Pearl,0);
            if(Mathf.Abs(sea.Pearl.y-floor-3.39f)>.43f)throw new Exception("Missing cave floor "+floor);
            // Fast swimming from the entrance to the outer bank should
            // meet the rising seabed rather than crossing into empty space.
            p=motor.Reset(DeepSea.Arrival(sea.Isle),false);
            drift=Vector3.zero;
            for(int frame=0;frame<530;frame++){
                p=DeepSea.Swim(motor,Vector3.back,false,false,true,dt,ref drift);
                if(DeepSea.Region(p)!=sea.Isle || (p-sea.Origin).magnitude>112)
                    throw new Exception("Escaped water volume");
            }
            sea.Close();
            if(Shader.GetGlobalVector("_SwimCell").w!=0 || Shader.GetGlobalTexture("_SwimDepth"))
                throw new Exception("Sea lighting leaked into the spring");
            var exit=motor.Reset(sea.Exit,false);
            if((exit-water).magnitude>1.3f || world.pools.At(exit)!=pool)throw new Exception("Wrong exit");
            Debug.Log("Deep swim pass "+springs+" island "+pool.isle);
            springs++;
        }
        if(springs!=10)throw new Exception("Spring count");
        Debug.Log("Deep checks passed");
    }
    static void CheckStories(){
        if(DeepSea.Names.Length!=7 || TideMoment.Titles.Length!=7)throw new Exception("Missing island");
        var shell=new TideMoment(TideMoment.Shell);
        for(int j=0;j<50;j++)shell.Advance(.1f,2,1,false);
        if(shell.Opening!=0)throw new Exception("Moving diver startled shell");
        for(int j=0;j<55;j++)shell.Advance(.1f,2,0,false);
        if(shell.Revealed || shell.Opening>0 || !shell.Touch())throw new Exception("Shell ignored knock");
        shell.Advance(1,2,.9f,false);
        shell.Touch();shell.Advance(.4f,2,0,false);
        if(!shell.Revealed||shell.Opening>0)throw new Exception("Shell did not retreat");
        var letter=new TideMoment(TideMoment.Letter);
        if(letter.Touch())throw new Exception("Remote reading");
        letter.Advance(.1f,2,0,false);letter.Touch();
        if(!letter.Reading)throw new Exception("Letter did not open");
        letter.Advance(.1f,9,1,false);
        if(letter.Reading)throw new Exception("Letter stuck open");
        var whale=new TideMoment(TideMoment.Whale);
        whale.Advance(.1f,8,0,false);
        if(!whale.Echoing)throw new Exception("No reply");
        whale.Advance(.1f,14,0,false);
        if(whale.Echoing)throw new Exception("Distant echo");
        if(TideMoment.Age(62,62,63)!=1 || TideMoment.Age(62,65,61)!=3)throw new Exception("Calendar");
    }
}
