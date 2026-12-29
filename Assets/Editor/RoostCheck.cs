using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Rebuild and inspect the live meshes, not a separate set of prop prefabs.
public static class RoostCheck {
    // The photo checks open additive scenes, which need a saved scene as the active one.
    public static void Batch(){
        if(!Application.isBatchMode)throw new InvalidOperationException("Batch mode only.");
        EditorSceneManager.OpenScene("Assets/Scenes/Meadow.unity");
        Capture();
        CloudStudy.Capture();
    }

    [MenuItem("Kongling/Check Havens and Pools")]
    public static void Capture(){
        if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("Use Edit mode for these checks.");
        var previous=SceneManager.GetActiveScene();
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        bool asyncShaders=ShaderUtil.allowAsyncCompilation;
        var original=RenderTexture.active;
        try{
            SceneManager.SetActiveScene(scene);ShaderUtil.allowAsyncCompilation=false;
            string path=Path.GetFullPath("Build/Photos/Roost");
            Directory.CreateDirectory(path);
            var eye=new GameObject("Roost").AddComponent<Camera>();
            eye.enabled=false;eye.clearFlags=CameraClearFlags.Skybox;eye.nearClipPlane=.066f;
            eye.farClipPlane=1160;eye.fieldOfView=61;
            var world=new Meadow();var hero=new Spirit(world);
            using var preview=new LumenShots.PosePreview(hero.root);
            using var garden=new WindGarden();
            using var reefs=new TideGardens(world);
            var sea=eye.gameObject.AddComponent<CloudSea>();
            var motor=new SpiritMotor(new GameObject("Traveler").transform,world.pools);
            Vector3 up=Vector3.up,forward=Vector3.forward;
            const int w=1600,h=900;
            void Photo(string name,Vector3 player,Vector3 camera,Vector3 target,float t,int isle=-1){
                eye.transform.SetPositionAndRotation(camera,Quaternion.LookRotation(target-camera));
                world.Step(t,eye.transform,player,0,isle);
                reefs.Step(t,player,eye.transform,isle);
                garden.Step(t,player,0,0);sea.SetHeight(player.y,t);
                preview.Sample();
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
            float dt=1/60f;
            // Allow a 17 m descent at the current 7.2 m/s cruise speed plus acceleration and contact.
            int landingFrames=Mathf.CeilToInt((17f/7.2f+.6f)/dt);
            for(int i=0;i<CloudHavens.Places.Length;i++){
                var center=CloudHavens.Places[i];float t=8+i;
                var p=center+up*17-forward*3;
                garden.Step(t,p,0,0);
                Physics.SyncTransforms();
                p=motor.Reset(p,false);float climb=0;bool grounded=false;
                for(int j=0;j<landingFrames && !grounded;j++)p=motor.Move(Vector3.zero,dt,false,true,ref grounded,ref climb);
                if(!grounded || Mathf.Abs(p.y-center.y)>.24f || CloudHavens.Nearby(p)!=i)
                    throw new Exception("Landing "+i+" missed "+p);
                for(int j=0;j<48;j++)p=motor.Move(forward*4,dt,false,false,ref grounded,ref climb);
                if(!grounded || !garden.havens.Play(p,t-.64f))throw new Exception("Shrine "+i+" missed "+p);
                hero.Put(p,14,0,0,t,p.y);
                Photo("Haven"+i,p,p+new Vector3(-.88f,3.15f,-9.5f),p+up*3.2f+forward*3,t);
                p=center+new Vector3(21,24,-53);
                hero.Put(p,-23,24,1,t,-100);
                Photo("Isle"+i,p,p+new Vector3(3,5,-8),center,t);
            }
            // A passing traveller can ride the centre in either direction,
            // but cannot cross the metal frame, even on a repeated tile.
            for(int i=0;i<CloudFlight.Harps.Length;i++){
                var axis=CloudFlight.Normal(i);
                var turn=Quaternion.LookRotation(axis);
                foreach(int side in new[]{-1,1}){
                    var hub=CloudFlight.Harps[i]+Vector3.right*(side<0?CloudFlight.Tile:0);
                    garden.Step(5,hub,0,22);
                    var direction=axis*side;
                    bool Blocked(Vector3 local)=>Physics.SphereCast(hub+turn*local-direction*3,
                        .51f,direction,out _,6,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore);
                    if(Blocked(Vector3.zero) || Blocked(Vector3.right*10.6f) ||
                       !Blocked(up*15.6f) || !Blocked(new Vector3(1.84f,-19,0)))
                        throw new Exception("Harp opening or fitting "+i+" from "+side);
                }
            }
            var trip=new RayVoyage();
            for(int i=-1;i<RayVoyage.Count;i++){
                float t=6.33f;var p=i<0?CloudFlight.Arrival:RayVoyage.Sample(i,t,Vector3.zero).Seat(false)+up*6;
                float face=0;
                trip.Start(t,p);
                if(i>=0 && trip.Index!=i)throw new Exception("Incorrect ray "+i);
                for(int j=0;j<660&&!trip.Seated;j++){
                    t+=dt;if(!trip.Step(t,dt,false,ref p,ref face))throw new Exception("Approach blocked "+i);
                }
                if(!trip.Seated)throw new Exception("Boarding timeout "+i);
                for(int j=0;j<260;j++){
                    t+=dt;trip.Step(t,dt,false,ref p,ref face);
                    var sample=RayVoyage.Sample(trip.Index,t,p);
                    if((sample.Seat(false)-p).sqrMagnitude>.001f || (p-sample.Seat(true)).magnitude<1.2f)
                        throw new Exception("Seat drift "+i);
                }
                if(i==0 || i==3 || i==6 || i<0){
                    RayVoyage.Sit(hero,trip.Index,false,t,p);
                    var look=p+up*.8f;
                    Photo("Ride"+(i+1),p,look+Quaternion.Euler(16,face,0)*Vector3.back*9,look,t);
                    Photo("Sail"+(i+1),p,look+Quaternion.Euler(RayVoyage.ViewPitch(12,-120),face-120,0)*Vector3.back*5.91f,look,t);
                }
                trip.End();
                var freed=motor.Reset(p+up*1.38f,false);
                if(trip.Active || freed.y<p.y)throw new Exception("Release "+i);
            }
            int deep=0,shallow=0;
            foreach(var l in world.pools.all){
                float t=14+l.isle;
                var a=l.At(0,0);
                if(l.shallow){shallow++;reefs.Step(t,a,eye.transform,l.isle);continue;}
                var p=a+new Vector3(-.81f,0,-.34f);
                p=motor.Reset(p,false);
                float climb=0;bool grounded=false;
                for(int j=0;j<125;j++)p=motor.Move(Vector3.zero,dt,false,true,ref grounded,ref climb);
                if(l.level-p.y<2.2f)throw new Exception("Dive "+deep+" missed "+p);
                hero.Put(p,34,1,1,t,-100);
                var target=p+up*1.04f;
                float boom=0;
                var camera=IslandContact.CameraPosition(target,Quaternion.Euler(4,-11,0)*Vector3.back,3.82f,dt,ref boom);
                if(camera.y<IslandContact.Surface(new Vector3(camera.x,l.level-.04f,camera.z),0) || camera.y>=l.level)
                    throw new Exception("Invalid dive camera "+deep+" at "+camera);
                eye.transform.position=camera;
                reefs.Step(t-1,p,eye.transform,l.isle);
                reefs.Play(p,t-.8f);
                Photo("Pool"+deep,p,camera,target,t,l.isle);
                deep++;
            }
            if(deep!=9||shallow!=4)throw new Exception("Unexpected pool count.");
            eye.transform.position=CloudFlight.Arrival;
            reefs.Step(31,CloudFlight.Arrival,eye.transform,-1);
            if(eye.TryGetComponent<TideLens>(out var lens) && lens.enabled)
                throw new Exception("Water effect remained active above the surface.");
            Debug.Log("Checked four landings, nine moving seats, nine dives and four shallows. "+path);
        }finally{
            ShaderUtil.allowAsyncCompilation=asyncShaders;
            RenderTexture.active=original;SceneManager.SetActiveScene(previous);
            EditorSceneManager.CloseScene(scene,true);EditorUtility.UnloadUnusedAssetsImmediate();
        }
    }
}
