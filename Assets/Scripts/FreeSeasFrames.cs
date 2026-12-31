#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.Vector3;

public static class FreeSeasFrames {
    const int W=1440,H=810;
    // The bridge is wider than a point on the chart. Check the whole
    // approach with the player's capsule, including a metre of steering error.
    static void CheckInlets(Meadow world){
        var host=new GameObject("七海 · 潭口通行检查");
        try{
            var motor=new SpiritMotor(host.transform,world.pools){branches=world.canopy};
            Physics.SyncTransforms();
            int tries=0;
            void Dive(IslandPools.Pool lake){
                const float dt=1f/30;
                var at=DeepSea.Inlet(lake);
                for(int k=-1;k<8;k++)foreach(bool free in new[]{false,true}){
                    var spot=k<0?at:at+Quaternion.Euler(0,45*k,0)*forward;
                    var feet=motor.Reset(spot+up*3,false);
                    bool landed=false,entered=false;float rise=0;
                    var path=new SpringTransit();
                    for(int n=0;n<120;n++){
                        feet=free?motor.Move(zero,dt,false,true,ref landed,ref rise):
                            motor.Glide(zero,dt,false,true,ref landed,ref rise);
                        var pool=world.pools.At(feet);
                        if(pool==lake && path.Descend(pool,feet,true,dt)){entered=true;break;}
                    }
                    if(!entered)throw new Exception($"Cannot dive on {lake.isle} at {spot:F2}, stopped {feet:F2}, free {free}");
                    feet=motor.Reset(new Vector3(feet.x,lake.level-.61f,feet.z),false);
                    landed=false;rise=0;
                    for(int n=0;n<72;n++)feet=free?motor.Move(zero,dt,true,false,ref landed,ref rise):
                        motor.Glide(zero,dt,true,false,ref landed,ref rise);
                    if(feet.y<lake.level+.15f)throw new Exception($"Cannot rise on {lake.isle} at {spot:F2}, stopped {feet:F2}, free {free}");
                    tries++;
                }
            }
            foreach(var lake in world.pools.all)if(!lake.shallow)Dive(lake);
            Dive(world.pools.secret);
            Debug.Log("Free seas: dive and exit approaches passed "+tries);
        }finally{UnityEngine.Object.DestroyImmediate(host);}
    }
    public static void Capture(Func<Transform,(IDisposable skin,Action sample)> preview){
        if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)throw new Exception("Edit mode required");
        var old=SceneManager.GetActiveScene();
        bool batch=Application.isBatchMode;
        if(!batch && string.IsNullOrEmpty(old.path))throw new Exception("Save the current scene before running review.");
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,batch?NewSceneMode.Single:NewSceneMode.Additive);
        bool async=ShaderUtil.allowAsyncCompilation;
        var saved=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(W,H,24,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear,2);
        var pic=new Texture2D(W,H,TextureFormat.RGB24,false,true);
        string path=Path.GetFullPath("Build/Photos/FreeSeas");Directory.CreateDirectory(path);
        try{
            SceneManager.SetActiveScene(scene);
            ShaderUtil.allowAsyncCompilation=false;
            var world=new Meadow();
            using var cove=new HiddenCove(world.pools,world.canopy);
            using var water=new DeepSea(false);
            using var reefs=new TideGardens(world);
            CheckInlets(world);
            var cam=new GameObject("风标验收").AddComponent<Camera>();
            cam.enabled=false;cam.nearClipPlane=.066f;cam.farClipPlane=1160;
            cam.clearFlags=CameraClearFlags.Skybox;cam.fieldOfView=62;cam.aspect=(float)W/H;
            cam.targetTexture=rt;
            var clouds=cam.gameObject.AddComponent<CloudSea>();clouds.enabled=false;
            var hero=new Spirit(world);
            var other=new Spirit(world,true);other.root.gameObject.SetActive(false);
            var pose=preview(hero.root);
            using var skin=pose.skin;
            using var mirrors=new IslandMirror(world,cam,hero,other);
            using var kin=new ShoreKin();
            using var shrine=new RainBell();
            using var art=new RainVista(world);
            using var masks=new InkMasks();
            var route=new RainRoute();
            var fight=new InkDuel();
            var story=new RainStory();
            Vector3 start=world.chart.Home(0);
            float yaw=world.trees.paths.Route(0).ArrivalYaw;
            float t=6.1f;
            void Shot(string name,Vector3 p,Vector3 look,bool dusk=false,int island=0,float arm=3.4f){
                bool below=water.Active;
                Vector3 focus=p+up*1.48f;
                float reach=0;
                var dir=(look-focus).normalized;
                Vector3 eye=IslandContact.CameraPosition(focus,-dir,arm,.1f,ref reach);
                float face=Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg;
                cam.farClipPlane=below?325:1160;
                cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(focus-eye));
                int shore=below || p.y>120?-1:island;
                int mainland=shore==HiddenCove.Index?-1:shore;
                kin.Bind(world,shore,story);
                for(int k=0;k<3;k++){
                    world.wake.Tick(t,.02f,p,false,zero);
                    world.Step(t,cam.transform,p,0,shore);
                    cove.Step(t,world);reefs.Step(t,p,cam.transform,mainland);
                    if(below)water.Step(t,p);
                    kin.Animate(t,.02f,story,new ShoreVisit(),p,hero);
                }
                if(dusk)IslandGame.CloudCover(1,0);
                clouds.SetHeight(eye.y,t);
                hero.Put(p,face,below?3:0,below || p.y>12?1:0,t,below?-100:IslandContact.Surface(p),onFoot:!below && p.y<12);
                pose.sample();
                route.Bind(below?water.Isle:shore,below,world,water);
                var act=new RainRitual(story);
                var pool=zero;
                foreach(var lake in world.pools.all)if(!lake.shallow && lake.isle==island){pool=lake.At(0,0);break;}
                shrine.Step(p,water,shore,pool,story,act,.025f);
                art.Above(story,p,t,name=="dawn"?0:-1,1.88f,below);
                art.Landmarks(route,story,p,kin.Heart,below?water.Encounter:zero,route.Target(story,0),t,fight.Active);
                art.CastWing(hero,!story.Wander,t);
                art.Storm(name=="squall",0,p);
                art.Weather(p,name=="squall",dusk?1:0,name=="dawn"?0:-1,1.88f);
                masks.Show(fight,p,eye);
                for(int k=0;k<3;k++){mirrors.Step(mainland,p,face,0,below?1:0,t,.02f);cam.Render();}
                RenderTexture.active=rt;
                pic.ReadPixels(new Rect(0,0,W,H),0,0,false);RenderTexture.active=saved;
                File.WriteAllBytes(Path.Combine(path,name+".png"),pic.EncodeToPNG());
                Debug.Log("Free seas image "+name+" : "+eye+" -> "+look+" yaw "+yaw+" bell "+art.Crown);
            }
            Shot("arrival",start,start+up*1.48f+Quaternion.Euler(IslandGame.FirstPitch,yaw,0)*forward*12,true);
            Shot("cage",start+right*2.4f,world.wild.ShoreSite(0,0)+up*1.55f,true);
            fight.Begin(0,world.wild.ShoreSite(0,0),start, right);
            fight.AwakenGuard(start);
            for(int n=0;n<96;n++)fight.Step(.02f,start,right,false,false,false);
            Shot("guardian",start+right*2+forward*1.6f,fight.Foes[0].Position+right-forward*2.77f,true,0,4.9f);
            fight.Stop();
            Shot("overlook",start+new Vector3(-7,24,-42),start+new Vector3(56,34,37),false,0,5);
            var seaPath=new RainRoute();
            void CheckRoute(RainRoute road,int j){
                int shore=road.Island;
                var mark=road.Task(j);
                for(int sample=0;sample<(mark==RainRoute.Action.Catch?48:1);sample++){
                    Vector3 spot=road.Spot(j,sample*.587f);
                    if(Physics.CheckSphere(spot,.52f,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore))
                        throw new Exception("Obstructed "+mark+" "+shore+" / "+j+" dive "+road.Sea+" at "+spot);
                    if(road.Sea){
                        if(DeepSea.Region(spot)!=shore || DeepSea.Depth(spot)<2)
                            throw new Exception("Beyond underwater bounds "+shore+" / "+j);
                    }else{
                        float gap=spot.y-world.pools.FlightFloor(spot);
                        if(gap>(shore==0?6:16))
                            throw new Exception("Target above ceiling "+shore+" / "+j+" gap "+gap);
                    }
                }
            }
            for(int i=0;i<7;i++){
                water.Open(i);
                water.Step(t,DeepSea.Arrival(i));
                seaPath.Bind(i,true,world,water);
                route.Bind(i,false,world,water);
                for(int j=0;j<3;j++){
                    var at=seaPath.Centre(j);var on=route.Centre(j);
                    if(DeepSea.Region(at)!=i || DeepSea.Depth(at)<3 ||
                        !ShoreVisit.Allowed(new RainStory(false,i==0?0:1),world.chart,on))
                        throw new Exception("Point outside playable area "+i+" / "+j);
                    CheckRoute(route,j);CheckRoute(seaPath,j);
                    if(i==0 && j==0){
                        var lake=world.pools.At(on);
                        if(Place.Deck(on.x,on.z)< -90 || lake!=null && Place.Deck(on.x,on.z)<=lake.level+.27f)
                            throw new Exception("The opening bell needs dry footing on the root bridge.");
                    }
                    if(Physics.CheckSphere(at,.5f,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore))
                        throw new Exception("Blocked sea pillar "+i+" / "+j);
                    if(on.y-world.pools.FlightFloor(on)>FlightRules.Height(new RainStory(false,i==0?0:1))+1)
                        throw new Exception("Bell above ceiling "+i+" / "+j);
                }
                // From the arrival and every pillar, check all remaining
                // choices plus the final seal. The player may pick any order.
                for(int from=-1;from<3;from++)for(int to=0;to<4;to++){
                    if(to==from)continue;
                    var feet=from<0?DeepSea.Arrival(i):seaPath.Spot(from,t)-up;
                    var target=to==3?water.Encounter:seaPath.Spot(to,t);
                    water.HideMemory();
                    water.GuideMemory(feet,target,to==3?null:seaPath.Task(to));
                    var flow=water.Guidance;
                    if(flow==null || !flow.Ready || !float.IsFinite(flow.Distance))
                        throw new Exception("Unroutable sea "+i+" / "+from+" to "+to+" at "+target);
                    var end=flow.Sample(feet,flow.Distance+1);
                    if((end+up-target).magnitude>(to==3?i==5?12.8f:4.66f:2.1f))
                        throw new Exception("Route ended out of reach "+i+" / "+from+" to "+to);
                }
                if(i==0){
                    Shot("pillar",seaPath.Centre(0)-forward*9-up*.7f,seaPath.Centre(0));
                    Shot("seal",water.Encounter-forward*8,water.Encounter);
                }
                water.Close();
                if(i==0)continue;
                story=new RainStory(false,1);
                int slot=i==4 || i==5?1:0;
                Vector3 centre=route.Centre(slot);
                Vector3 focus=route.Spot(slot,t);
                var axis=i==1 || i==6?(focus-centre).normalized:back;
                var across=Cross(axis,up);
                var look=Lerp(focus,centre,i==1 || i==6?.41f:0);
                var eye=look+axis*3.16f+across*2.04f+up*(i==3?1.75f:-.48f);
                Shot("device"+i,eye,look+across*1.87f,true,i,3.2f);
            }
            story=new RainStory(false,1);
            foreach(var spring in world.pools.all)if(spring.isle==0 && !spring.shallow){
                var source=spring.At(0,0);
                Shot("dawn",source+new Vector3(-36,15,-33),source+new Vector3(-16,17,-2),false,0,6.4f);
                break;
            }
            story=new RainStory(false,43);
            var entry=BellStorm.Gate(CloudFlight.Arrival,-1);
            Shot("squall",entry,BellStorm.Gate(entry,1),false,-1);
            foreach(string shader in new[]{"RainSignal","RainRelief","RainWeather","Undersea"}){
                var s=Resources.Load<Shader>(shader);
                if(!s || ShaderUtil.ShaderHasError(s) || !s.isSupported)throw new Exception("Shader "+shader);
            }
            cam.targetTexture=null;
            Debug.Log("Free seas: 42 anchor bounds, 91 underwater routes and world captures passed "+path);
        }finally{
            ShaderUtil.allowAsyncCompilation=async;RenderTexture.active=saved;
            RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(pic);
            if(!batch){SceneManager.SetActiveScene(old);EditorSceneManager.CloseScene(scene,true);}
            EditorUtility.UnloadUnusedAssetsImmediate();
        }
    }
}
#endif
