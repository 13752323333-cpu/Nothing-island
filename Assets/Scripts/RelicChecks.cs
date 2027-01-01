#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

internal sealed partial class ShoreKin {
    internal void CheckHome(){
        if(!HasVisit(Island) || Island<2)return;
        var tr=returned[Island];
        var c=tr.GetComponent<MeshCollider>();
        var skin=tr.GetComponent<Renderer>();
        var block=new MaterialPropertyBlock();
        skin.GetPropertyBlock(block);
        if(!c || !c.enabled || !c.sharedMesh || c.isTrigger ||
           block.GetVector("_Floor")!=homeFeet || Shader.GetGlobalVector(HomeGround).w==0)
            throw new InvalidOperationException("Return fixture missing on "+Island);
        void Base(float x,float z,float reach){
            int corner=(x<0?0:1)+(z<0?0:2);
            var p=tr.TransformPoint(x,homeFeet[corner],z);
            var floor=IslandContact.Surface(p,.74f);
            if(Mathf.Abs(p.y-floor)>.052f)
                throw new InvalidOperationException("Return foot "+Island+"/"+corner+" at "+p+" floor "+floor);
            // Probe the actual welded support at ankle height. A decorative
            // shadow or nearby (unrelated) terrain cannot satisfy this ray.
            var from=p+Vector3.up*.049f-tr.forward*reach;
            if(!c.Raycast(new Ray(from,tr.forward),out _,2*reach))
                throw new InvalidOperationException("No solid support "+Island+"/"+corner+" at "+p);
        }
        switch(Island){
            case 2:
                foreach(float x in new[]{-.636f,.636f})foreach(float z in new[]{-.382f,.382f})Base(x,z,.19f);
                break;
            case 3:Base(0,0,.68f);break;
            case 4:Base(-.627f,-.067f,.32f);Base(.627f,.067f,.32f);break;
            case 5:Base(-.69f,.04f,.34f);Base(.811f,.034f,.34f);break;
            case 6:Base(0,-.633f,.31f);Base(0,.633f,.31f);break;
        }
    }
}

// Recreate the player's two framing choices and check the live materials.
// The scene is temporary. No player preferences or packaged stills are used.
internal static class RelicChecks {
    static void Check(bool ok,string what){
        if(!ok)throw new InvalidOperationException("Story relics / "+what);
    }
    internal static void Gestures(){
        var lens=new RelicLens();
        lens.Turn(8,true,165,0,.12f,.5f);
        Check(lens.Showing && lens.Close && lens.Reverse,"inspect back");
        lens.Leave();
        lens.Turn(15,false,0,0,0,.02f);
        Check(lens.Showing && !lens.Close && !lens.Reverse,"release resets both angles");
        lens.Leave();
        Check(!lens.Showing,"exit");
        foreach(int id in new[]{TideMoment.Ship,TideMoment.Pearl}){
            var item=new TideMoment(id);
            item.Advance(.1f,10,0,false);
            Check(!item.Touch() && !item.Answered,"distant prop "+id);
            item.Advance(.1f,2,0,false);
            Check(item.Touch() && item.Answered,"wake prop "+id);
        }
        var instruments=new System.Collections.Generic.HashSet<string>();
        for(int i=0;i<7;i++){
            int site=BreezeTrial.Site(i),heart=ShoreVisit.Heart(i);
            Check(instruments.Add(BreezeTrial.Subject(i,site)),"distinct toy "+i);
            Check(BreezeTrial.Subject(i,heart)==ShoreVoice.Name(heart),"witness name "+i);
            var state=new RainStory(false,(1<<i)-1);
            Check(FlightRules.Free(state)==(i>4) && !state.CanDive(i),"no skip "+i);
            Check(state.Help(i,site) && !state.Help(i,site) && !state.CanDive(i) && FlightRules.Free(state)==(i>4),"replay "+i);
        }
        var cabinet=new ShoreKin.CabinetWalk();
        Check(cabinet.Count>2 && cabinet.Count<65,"cabinet length");
        Check(cabinet.Follow(30,false,false)==Vector4.zero,"no solution before play");
        Check(cabinet.Follow(30,true,false)==Vector4.one,"both found a way home");
        Check(cabinet.Follow(0,true,true)==Vector4.zero,"turn back the cabinet");
        Check(cabinet.Follow(30,true,true)==Vector4.one,"retrace the path on inspection");
        var flower=new ShoreVisit();
        Check(!flower.Step(7,true,true,true,.08f,3),"wait for petal");
        Check(!flower.Step(7,false,true,true,3,3),"holding still cannot catch the petal");
        Check(!flower.Step(7,true,true,false,.05f,3),"button alone cannot replace the climb");
        Check(!flower.Step(7,false,false,false,.05f,3,Vector3.up*2) &&
            flower.Step(7,false,false,false,.05f,3),"catch on descent");
        flower.Reset();
        Check(flower.PetalAge==0,"release petal");
    }

    // Rebuild after binding. The scenery, chair and instrument must all be
    // present when the walking route chooses its final standing point.
    // The target is often inside a shell. Verify the actual camera body
    // stays clear when the player orbits below the rim or behind a hinge.
    static int Orbit(string tag,RelicView wide,RelicView close){
        Physics.SyncTransforms();
        int n=0;
        foreach(bool detail in new[]{false,true})
        foreach(float aspect in new[]{16/9f,4/3f})
        foreach(float vertical in new[]{-46f,-22f,0,27f,62f}){
            var lens=new RelicLens();
            for(int k=0;k<36;k++){
                lens.Turn(1,k==0 && detail,k==0?0:10,k==0?vertical:0,0,1);
                Vector3 eye=default,at=default;
                lens.Place(wide,close,aspect,1,ref eye,ref at,out float fov);
                if(!float.IsFinite(fov) || fov>=87.9f || (eye-at).sqrMagnitude<.1521f ||
                    Physics.CheckSphere(eye,.074f,IslandContact.Obstacles,QueryTriggerInteraction.Ignore))
                    throw new InvalidOperationException($"Story relics / {tag} detail={detail} yaw={k*10} tilt={vertical} at {eye}");
                n++;
            }
        }
        return n;
    }
    static void Landing(Meadow world,ShoreKin kin,int island){
        int toy=BreezeTrial.Site(island);
        Vector3 home=island==HiddenCove.Index?HiddenCove.Spawn:world.chart.Home(island);
        var route=new WalkRoute();
        for(int j=0;j<kin.Sites.Length;j++){
            var p=kin.Sites[j];
            bool solid=j==toy?island!=3:j%3==2;
            if(solid){
                Check(world.pools.At(p)==null,"wet footing "+island+"/"+j);
                float edge=world.trees.paths.Route(island).PathSide(p).magnitude;
                Check(edge>=1.6f && edge<=4.16f,"outside trail verge "+island+"/"+j);
                for(int side=0;side<8;side++){
                    var dir=ForestMesh.Rad(side*Mathf.PI*.25f);
                    var q=p+dir*3.23f;
                    Check(Physics.CapsuleCast(q+Vector3.up*.51f,q+Vector3.up*1.43f,.49f,-dir,4.31f,
                        1<<IslandContact.MovingLayer,QueryTriggerInteraction.Ignore),"missing surface "+island+"/"+j);
                }
            }
            if(j!=toy && j!=ShoreVisit.Heart(island))continue;
            route.Hide();
            var goal=p+Vector3.up*1.18f;
            route.Guide(world,island,home,goal,13000);
            Check(route.Ready && Vector3.Distance(route.Sample(home,1000),goal)<2.52f,"unreachable "+island+"/"+j);
        }
    }
    // Start in front of and behind the rig. Approach the same marker
    // shown by the game, then test an interrupted ascent and both answers.
    static void BellDeck(IslandPools pools,DeepSea sea){
        using var bell=new RainBell();
        var start=RainRitual.Start(CloudFlight.Arrival);
        var obj=new GameObject("Bell deck check");
        try{
            var motor=new SpiritMotor(obj.transform,pools);
            int n=0;
            for(int i=0;i<24;i++){
                float dt=i%3==0?.05f:i%3==1?1/60f:1/24f;
                var story=new RainStory(false,127,0,2);
                var act=new RainRitual(story);
                var p=motor.Reset(start+ForestMesh.Rad(Mathf.PI*i/12)*6.6f,false);
                bell.Step(p,sea,-1,default,story,act,dt);
                Physics.SyncTransforms();
                Check(act.Enter(true,false,true),"missing bell");
                for(int k=0;k<8 && !act.Raising;k++)act.Tick(.6f,p,true,false);
                void Move(bool board,bool rise,bool sink){
                    var dir=board?FlightRules.Boarding(p)-p:Vector3.zero;
                    dir.y=0;
                    var next=FlightRules.BellStep(p,dir.normalized,dt,false,act.Holding,rise,sink);
                    p=motor.Displace(next-p);
                    act.Tick(dt,p,false,false);
                    bell.Step(p,sea,-1,default,story,act,dt);
                    Physics.SyncTransforms();
                }
                for(float t=0;t<6 && !act.Holding;t+=dt)Move(true,false,false);
                Check(act.Holding,"cannot board from "+i);
                if(i<6){
                    for(float t=0;t<.63f;t+=dt)Move(false,true,false);
                    for(float t=0;t<.91f;t+=dt)Move(false,false,true);
                    Check(Mathf.Abs(p.y-start.y)<.05f,"plate will not come down");
                    for(float t=0;t<3 && act.Raising;t+=dt)Move(false,true,false);
                    Check(act.Stage==RainRitual.Act.Listen && Vector3.Distance(p,RainRitual.Knot(p))<.09f,
                        "interrupted ascent "+i);
                    act.Tick(2.3f,p,false,false);
                    act.Tick(.5f,p,i%2==0,i%2!=0);
                    Check(act.Performing,"missing bell answer");
                }
                n++;
            }
            Debug.Log($"Rain bell passed / {n} approaches, descent and both answers");
        }finally{UnityEngine.Object.DestroyImmediate(obj);}
    }
    [MenuItem("Kongling/Check and Photograph Story Relics")]
    internal static void Capture(){
        Check(!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling,"run in edit mode");
        Gestures();
        var prior=SceneManager.GetActiveScene();
        // Command-line startup can leave Unity on an untitled scene, where
        // opening an additive preview is forbidden. Preserve interactive work.
        if(Application.isBatchMode && string.IsNullOrEmpty(prior.path))
            prior=EditorSceneManager.OpenScene("Assets/Scenes/Meadow.unity");
        Check(!string.IsNullOrEmpty(prior.path),"save the open scene before photographing");
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        bool original=ShaderUtil.allowAsyncCompilation;
        var active=RenderTexture.active;
        const int w=1440,h=810;
        var target=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear,4);
        var image=new Texture2D(w,h,TextureFormat.RGB24,false,true);
        try{
            ShaderUtil.allowAsyncCompilation=false;
            SceneManager.SetActiveScene(scene);
            var world=new Meadow();
            using var cove=new HiddenCove(world.pools,world.canopy);
            using var tide=new DeepSea(false);
            using var reefs=new TideGardens(world);
            using var kin=new ShoreKin();
            var eye=new GameObject("细看").AddComponent<Camera>();
            eye.enabled=false;eye.targetTexture=target;
            eye.farClipPlane=325;eye.nearClipPlane=.066f;
            eye.clearFlags=CameraClearFlags.Skybox;
            string path=Path.GetFullPath("Build/Photos/StoryRelics");
            Directory.CreateDirectory(path);
            int count=0,views=0;
            void Shoot(string tag,Vector3 at,Vector3 focus,float fov,Vector3 player,float time,int resident){
                eye.fieldOfView=fov;
                eye.transform.SetPositionAndRotation(at,Quaternion.LookRotation(focus-at));
                world.Step(time,eye.transform,player,0,resident);
                reefs.Step(time,player,eye.transform,resident);
                eye.Render();RenderTexture.active=target;
                image.ReadPixels(new Rect(0,0,w,h),0,0);
                image.Apply(false);
                File.WriteAllBytes(Path.Combine(path,tag+".png"),image.EncodeToPNG());
                count++;
            }
            void Look(string tag,Vector3 player,int resident,float time,RelicView wide,RelicView close,bool back=false){
                views+=Orbit(tag,wide,close);
                var lens=new RelicLens();
                for(int frame=0;frame<(back?3:2);frame++){
                    lens.Turn(1,frame==1,frame==2?180:0,0,0,1);
                    kin.Inspect(frame==1);
                    Vector3 at=default,focus=default;
                    lens.Place(wide,close,w/(float)h,1,ref at,ref focus,out float fov);
                    Check(float.IsFinite(fov) && float.IsFinite((at-focus).sqrMagnitude) &&
                        (at-focus).sqrMagnitude>.19f && fov<88,"blocked view "+tag+"."+frame);
                    Shoot(tag+"_"+frame,at,focus,fov,player,time,resident);
                }
            }
            for(int island=0;island<7;island++){
                float time=12.6f;
                var story=new RainStory(false,(1<<island)-1);
                int id=ShoreVisit.Heart(island);
                kin.Bind(world,island,story);
                Landing(world,kin,island);
                var player=kin.Sites[id]+kin.Front(id)*2;
                var visit=new ShoreVisit();
                for(int k=0;k<30;k++)kin.Animate(time,.033f,story,visit,player);
                Look("shore"+island,player,island==HiddenCove.Index?-1:island,time,kin.Study(id,false),kin.Study(id,true));
                int index=BreezeTrial.Site(island);
                player=kin.Sites[index]+kin.Front(index)*2.27f;
                int region=island==HiddenCove.Index?-1:island;
                var opening=kin.Sites[index];
                var slot=world.wild.ShoreSite(island,index);
                Check((opening-slot).sqrMagnitude<.0001f,"detached setting "+island);
                var play=new BreezeTrial(island,false,kin.Sites);
                play.FitToGround(world);
                kin.Inspect(false);
                using(var stage=new BreezeStage(play,world,kin,player)){
                    kin.OnStage(island,stage.Scenic);
                    var at=player+Vector3.up*1.44f;
                    var focus=play.ForestRun?play.Gates[0]:opening;
                    float lens=stage.Scenic?stage.Frame(w/(float)h,ref at,ref focus):61;
                    Check(float.IsFinite((focus-at).sqrMagnitude) && lens>20 && lens<85,"stage lens "+island);
                    eye.fieldOfView=lens;
                    eye.transform.SetPositionAndRotation(at,Quaternion.LookRotation(focus-at));
                    stage.Show(eye);
                    Shoot("play"+island,at,focus,lens,player,time,region);
                    kin.OnStage(island,false);
                }
                for(int step=0;step<2;step++){
                    if(step==1)Check(story.Help(island,index),"play "+island);
                    for(int k=0;k<104;k++)kin.Animate(time+=.043f,.043f,story,visit,player);
                    Look((step==0?"toy":"kept")+island,player,region,time,kin.Study(index,false),kin.Study(index,true));
                }
                kin.Bind(world,-1,story);
                var healed=new RainStory(false,383,0,4);
                kin.Bind(world,island,healed);
                Landing(world,kin,island);
                Check(kin.HasVisit(island),"aftermath "+island);
                kin.CheckHome();
                player=kin.Sites[id]+kin.Front(id)*2.186f;
                var visitAct=new RainRitual(healed);
                Check(visitAct.Visit(island),"enter aftermath");
                for(int j=0;j<2;j++){
                    visitAct.Tick(j==0?.719f:1.623f,player,false,false);
                    kin.Inspect(false);
                    for(int n=0;n<12;n++)kin.Animate(time+=.053f,.053f,healed,visit,player);
                    Vector3 from=default,toward=default;
                    kin.PoseFamily();
                    kin.FrameVisit(visitAct,w/(float)h,ref from,ref toward,out float field);
                    Check(float.IsFinite(field) && field<=78 && (from-toward).sqrMagnitude>.306f,"return view");
                    Shoot("hearth"+island+"_"+j,from,toward,field,player,time,region);
                    visitAct.Tick(.51f,player,true,false);
                }
                visitAct.Tick(.531f,player,true,false);
                Check(!visitAct.Visiting && FlightRules.Free(healed),"leave aftermath");
                kin.Bind(world,-1,healed);
                tide.Open(island);
                tide.Step(time,DeepSea.Arrival(island));
                void FloatNear(int frames){
                    for(int k=0;k<frames;k++){
                        time+=.045f;
                        player=tide.Encounter-Vector3.up*.71f-Vector3.forward*(island==5?7:3.4f);
                        tide.Step(time,player);
                    }
                }
                FloatNear(2);
                Look("sea"+island,player,-1,time,tide.Study(false),tide.Study(true));
                if(island==TideMoment.Whale){
                    Check(!tide.EchoWindow && !tide.Duet,"no early echo");
                    FloatNear(32);
                    Check(tide.EchoWindow,"missing reply beat");
                }
                Check(tide.TouchStory(player),"cannot touch "+island);
                FloatNear(island==0?154:island==5?133:47);
                if(island==TideMoment.Whale)Check(tide.Duet,"second whale");
                if(island==TideMoment.Shell)Check(tide.Story.Opening>.97f,"hinge");
                if(island==TideMoment.Door)Check(tide.Story.Opening>.97f,"open door");
                Look("reply"+island,player,-1,time,tide.Study(false),tide.Study(true),island==1);
                tide.Close();
            }
            BellDeck(world.pools,tide);
            var house=world.stories;
            var door=house.spots[0];
            var reader=door+Vector3.back*2.28f;
            var doorstep=house.threshold;
            var sealedLetter=new RainStory(false,127);
            var pen=new RainRitual(sealedLetter);
            house.Step(0,reader,21,.02f,false,pen,127);
            Look("door",reader,0,21,doorstep.Study(false,false),doorstep.Study(true,false),true);
            Check(pen.Enter(false,true,false),"first letter");
            for(int i=0;i<4;i++)pen.Tick(.5f,reader,true,false);
            pen.Tick(.98f,reader,false,false);
            pen.Tick(.6f,reader,false,true);
            void Pen(float delta,float amount,string suffix){
                pen.Tick(delta,reader,false,false,amount);
                float time=24+pen.PageAge;
                house.Step(0,reader,time,.04f,false,pen,127);
                Vector3 at=default,focus=default;
                float fov=62;
                RainThreshold.Frame(door,pen,w/(float)h,ref at,ref focus,ref fov);
                Shoot("stroke"+suffix,at,focus,fov,reader,time,0);
            }
            Pen(1.43f,0,"0");
            Pen(.57f,.51f,"1");
            Pen(.68f,.49f,"2");
            Pen(.81f,0,"3");
            Check(pen.BrushDone,"stroke did not reach the seal");
            var returned=new RainRitual(new RainStory(false,383,0,4));
            house.Step(0,reader,37,2,true,returned,127);
            Look("return",reader,0,37,doorstep.Study(false,true),doorstep.Study(true,true));
            eye.targetTexture=null;
            foreach(string key in new[]{"TideGlass","Undersea","ShoreKin","RainLetter","RainKeeper","TrailSetting","BreezeStage","RainPaper"}){
                var shader=Resources.Load<Shader>(key);
                Check(shader && shader.isSupported && !ShaderUtil.ShaderHasError(shader),"shader "+key);
            }
            Debug.Log("Story relics passed / "+count+" frames / "+views+" angles / "+path);
        }finally{
            ShaderUtil.allowAsyncCompilation=original;
            RenderTexture.active=active;
            RenderTexture.ReleaseTemporary(target);
            UnityEngine.Object.DestroyImmediate(image);
            SceneManager.SetActiveScene(prior);
            EditorSceneManager.CloseScene(scene,true);
        }
    }
}
#endif
