using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class DeepCheck {
    [MenuItem("Kongling/Check Deep Seas")]
    public static void Capture(){
        if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)throw new Exception("Use Edit mode");
        var prior=SceneManager.GetActiveScene();
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        var original=RenderTexture.active;
        bool async=ShaderUtil.allowAsyncCompilation;
        try{
            ShaderUtil.allowAsyncCompilation=false;
            SceneManager.SetActiveScene(scene);
            var world=new Meadow();
            using var sea=new DeepSea();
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
            for(int i=0;i<6;i++){
                sea.Open(i);
                var b=sea.Ruin;float t=18+i*1.14f;
                Shot("Gate"+i,b+new Vector3(-2.8f,7.4f,-19),b+new Vector3(.3f,7,0),t,7);
                Shot("Vista"+i,b+new Vector3(6,20,-30),b+Vector3.up*3,t+2,9);
                Shot("Cave"+i,sea.Passage(.365f),sea.Pearl,t+3,5);
                Shot("Entry"+i,sea.Passage(0)+new Vector3(-1,1,-9),sea.Passage(.035f),t+1,5);
            }
            Debug.Log("Deep water photos "+path);
        }finally{
            RenderTexture.active=original;ShaderUtil.allowAsyncCompilation=async;
            SceneManager.SetActiveScene(prior);EditorSceneManager.CloseScene(scene,true);
            EditorUtility.UnloadUnusedAssetsImmediate();
        }
    }
    static void Inspect(Meadow world,DeepSea sea,SpiritMotor motor){
        const float dt=1/60f;
        int springs=0;
        foreach(var pool in world.pools.all){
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
            var drift=Vector3.zero;
            void SwimTo(Vector3 point){
                for(int i=0;i<900;i++){
                    var delta=point-p;
                    if(delta.magnitude<.34f)return;
                    p=DeepSea.Swim(motor,Vector3.ClampMagnitude(delta/2.2f,1),false,false,false,dt,ref drift);
                }
                throw new Exception("Route "+sea.Isle+" stalled at "+(p-sea.Origin)+" heading to "+(point-sea.Origin));
            }
            SwimTo(sea.Ruin+Vector3.up*4);
            if(sea.Call(p,11)==null)throw new Exception("Silent ruin");
            SwimTo(sea.Passage(0));
            for(int j=1;j<=50;j++){
                SwimTo(sea.Passage(j/50f));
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
            var exit=motor.Reset(sea.Exit,false);
            if((exit-water).magnitude>1.3f || world.pools.At(exit)!=pool)throw new Exception("Wrong exit");
            Debug.Log("Deep swim pass "+springs+" island "+pool.isle);
            springs++;
        }
        if(springs!=9)throw new Exception("Spring count");
        Debug.Log("Deep checks passed");
    }
}
