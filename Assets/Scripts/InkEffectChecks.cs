#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System;
using System.IO;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

// Render the same cast, arm pose, enemies, projectiles and world-space mesh
// as play mode. Batch only, in a throwaway scene, without entering a save.
public static class InkEffectChecks {
    static InkArts Load(int id,int opener=0){
        var ledger=new DewLedger{dew=999};
        for(int i=0;i<7;i++){
            Require(ledger.Study(i,InkManual.Lesson(i)),"first volume");
            Require(ledger.Study(i,InkManual.Sequel(i)),"second volume");
        }
        if(InkSigns.Slottable(id))ledger.BindScroll(0,id);
        if(opener>0)ledger.BindScroll(1,opener);
        if(id==InkManual.Bloom){
            ledger.BindScroll(opener>0?2:1,InkSigns.Lotus);
            ledger.owned|=1<<3;
            ledger.Wear(3);
        }
        return new InkArts(ledger);
    }
    static void Require(bool ok,string what){
        if(!ok)throw new InvalidOperationException("Scroll check: "+what);
    }
    public static void Verify(){
        Require(Application.isBatchMode && !Application.isPlaying,"batch test");
        InkHuntChecks.Verify();
        IslandGame.CheckScrollCombat();
        RainChecks.Run();
        Loopback();
        CastingChecks.Run();
        Stress();
        WindVisualChecks.Run();
        Debug.Log("INK FX verified.");
    }
    public static void Loopback(){
        Require(Application.isBatchMode && !Application.isPlaying,"batch test");
        BreezeRoom.CheckCastChannel();
    }
    public static void Stress(){
        Require(Application.isBatchMode && !Application.isPlaying,"batch test");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        InkPainter.CheckSight();
        var lens=new GameObject("Cast lens").transform;
        var actor=new Spirit(false){Signs=new InkSigns()};
        var friend=new Spirit(true){Signs=new InkSigns()};
        using var brush=new InkPainter();
        var host=actor.Signs;var visitor=friend.Signs;
        var fight=new InkDuel();
        var pos=up*93;
        var center=pos+up;
        actor.root.position=pos;
        friend.root.position=pos+right*3;
        lens.position=center-forward*6;
        int peak=0,prisms=0;
        var arts=Load(InkSigns.Bamboo);
        void Draw(float t){
            brush.Draw(lens,t,pos,actor,fight,friend);
            peak=Max(peak,brush.Count);prisms=Max(prisms,brush.Faces);
        }
        try{
            // Exercise the capacity limiter both with only embers and with
            // every projectile slot occupied. Include vertical camera angles.
            for(int k=0;k<84;k++){
                var dir=k%3==0?up:k%3==1?down:forward;
                lens.forward=k%4==0?up:forward;
                fight.Begin(InkDuel.Roaming,pos+forward*6,pos,forward,arts,k%7);
                foreach(var foe in fight.Foes){foe.Charging=true;foe.Next=.74f;}
                if(k%2==0){
                    for(int i=0;i<fight.Sparks.Length;i++)
                        fight.Sparks[i]=new InkDuel.Spark {Life=3.4f,At=center+forward*3,Velocity=dir*29,
                            Friendly=true,Sign=k%14+1,Power=4,Heavy=true};
                    for(int i=0;i<host.shots.Length;i++)
                        host.shots[i]=new InkSigns.Light{time=.92f,at=center+forward*2,aim=dir,sign=k%14+1,force=6};
                }
                for(int j=0;j<2;j++){
                    var hands=j==0?host:visitor;
                    hands.hold.Read(true,true,true,1.25f);
                    hands.blessings.Apply(InkSigns.Bamboo,8);
                    for(int i=0;i<46;i++){
                        var at=center+right*(j*3)+dir*(i*.034f);
                        hands.echoes.Cast(at,dir,k%3==0?i%15:k%15,6);
                        hands.echoes.items[hands.echoes.Count-1].age=.12f+(i%4)*.07f;
                    }
                    Require(hands.echoes.Count==40,"bounded queue");
                }
                Draw(k*.075f);brush.Validate();
                host.ClearField();visitor.ClearField();fight.Stop();
                Draw(k*.075f);brush.Validate();
                Require(brush.Count==0 && brush.Faces==0,"no lingering effects");
            }
            Require(peak>4400 && prisms>6000,"heavy load");
            lens.forward=forward;
            int minShapes=int.MaxValue,maxShapes=0;
            for(int id=1;id<=InkSigns.Count;id++){
                int rich=0;
                foreach(var axis in new[]{up,down,forward}){
                    host.echoes.Cast(center,axis,id,1);
                    for(int k=0;k<60;k++){
                        host.Tick(1/30f);
                        Draw(k/30f);
                        brush.Validate();
                        if(k==9)rich=brush.Faces;
                    }
                    Require(brush.Faces==0 && brush.Count==0,"skill lifetime "+id);
                    Require(rich>=48,"skill has modelled geometry "+id);
                    minShapes=Min(minShapes,rich);maxShapes=Max(maxShapes,rich);
                }
            }
            Debug.Log($"Spell models passed: 14 signs at three pitches, 2520 samples, {minShapes}..{maxShapes} faces at 1/3 s.");
            lens.forward=forward;
            int hitChecks=0;
            foreach(var id in new[]{0,InkSigns.Stars,InkSigns.Return,InkSigns.Rain,InkManual.Bloom,
                InkSigns.Thunder,InkSigns.Crane,InkSigns.Tide,InkSigns.Ember,InkSigns.Comet}){
                foreach(var axis in new[]{up,down,forward}){
                    lens.forward=axis;
                    lens.position=center-axis*6;
                    host.echoes.Start(InkEchoes.Kind.Strike,center,axis,id,id==0?7:3,.72f);
                    for(int k=0;k<24;k++){
                        host.Tick(1/30f);Draw(k/30f);brush.Validate();
                        if(k==4)Require(brush.Faces>=32,"solid impact "+id);
                        hitChecks++;
                    }
                    Require(brush.Faces==0 && brush.Count==0,"impact lifetime "+id);
                }
            }
            for(int arm=1;arm<=InkWeapon.Count;arm++){
                foreach(var aim in new[]{forward,up,down}){
                    host.echoes.Cast(center,aim,0,7,arm);
                    host.Tick(.119f);Draw(1);brush.Validate();
                    Require(brush.Faces>=44,"armed counter swing "+arm);
                    host.echoes.Start(InkEchoes.Kind.Strike,center,aim,0,7,.26f,weapon:arm);
                    host.Tick(.089f);Draw(2);brush.Validate();
                    Require(brush.Faces>=60,"armed contact "+arm);
                    host.Tick(.33f);Draw(3);brush.Validate();
                    Require(brush.Faces==0 && brush.Count==0,"armed counter expiry "+arm);
                }
                host.echoes.Start(InkEchoes.Kind.Reply,center,forward,0,arm,.77f);
                host.Tick(.22f);Draw(1);brush.Validate();
                Require(brush.Faces>=48,"solid counter "+arm);
                host.Tick(.61f);Draw(2);brush.Validate();
                Require(brush.Faces==0 && brush.Count==0,"counter lifetime "+arm);
            }
            lens.position=center-forward*6;
            lens.forward=forward;
            foreach(var axis in new[]{forward,up,down}){
                foreach(int strength in new[]{1,3}){
                    host.echoes.Start(InkEchoes.Kind.Return,center,axis,InkSigns.Return,strength,.69f);
                    host.Tick(.16f);Draw(1);brush.Validate();
                    Require(brush.Faces>=260,"faceted return "+strength);
                    host.Tick(.55f);Draw(2);brush.Validate();
                    Require(brush.Faces==0 && brush.Count==0,"return lifetime");
                }
            }
            int landings=0;
            foreach(var face in new[]{forward,up,down}){
                lens.position=center-face*6;lens.forward=face;
                foreach(var move in new[]{InkBlow.Sweep,InkBlow.Crush,InkBlow.Rush,InkBlow.Undertow}){
                    int rock=0,wind=0;
                    foreach(var form in new[]{InkForm.Crag,InkForm.Gale,InkForm.Reef}){
                        if(move==InkBlow.Undertow && form==InkForm.Gale)continue;
                        host.echoes.Start(InkEchoes.Kind.Quake,center,forward,0,(int)move,.92f,form);
                        for(int k=0;k<30;k++){
                            host.Tick(1/30f);Draw(k/30f);brush.Validate();
                            if(k==4){
                                Require(brush.Faces>240,"sculpted landing "+form);
                                if(form==InkForm.Crag)rock=brush.Faces;
                                else if(form==InkForm.Gale)wind=brush.Faces;
                                else Require(brush.Faces!=rock && brush.Faces!=wind,"distinct water crown");
                            }
                            landings++;
                        }
                        Require(brush.Faces==0 && brush.Count==0,"landing lifetime "+form);
                    }
                    if(move!=InkBlow.Undertow)Require(wind!=rock,"distinct wing wake");
                }
            }
            lens.position=center-forward*6;lens.forward=forward;
            Debug.Log($"Giant landings passed: {landings} samples including expiry.");
            Debug.Log($"Impact models passed: {hitChecks} samples at three camera angles.");
            foreach(var fx in new[]{IslandSound.Fx.Bark,IslandSound.Fx.Grass,IslandSound.Fx.Soil,
                IslandSound.Fx.Litter,IslandSound.Fx.Rock}){
                host.echoes.Surface(new InkSigns.Light{at=center,end=center,material=fx,normal=up});
                host.Tick(.16f);Draw(1);brush.Validate();
                Require(brush.Count>25,"terrain contact "+fx);
                host.ClearField();
            }
            lens.forward=forward;
            for(int model=1;model<=InkWeapon.Count;model++){
                host.Sync(InkArts.Replica(InkWeapon.Twins));visitor.Sync(InkArts.Replica(model));
                host.BeginMotion(0);visitor.BeginMotion(0);
                host.rhythm.Land(1);visitor.rhythm.Land(2);
                host.Tick(.12f);visitor.Tick(.12f);
                Draw(0);brush.Validate();
                var mine=actor.root.Find("握兵 · 左");
                var theirs=friend.root.Find("握兵 · 左");
                Require(mine && theirs && mine.gameObject.activeSelf && theirs.gameObject.activeSelf &&
                    (mine.GetComponent<MeshFilter>().sharedMesh==theirs.GetComponent<MeshFilter>().sharedMesh)==
                    (model==InkWeapon.Twins),"separate partner grips, shared mesh "+model);
                var blade=friend.root.Find("握兵 · 右");
                Require((blade && blade.gameObject.activeSelf)==(model==InkWeapon.Twins),"offhand visibility");
                brush.Draw(lens,.13f,pos,actor,fight,null);
                Require(mine.gameObject.activeSelf && !theirs.gameObject.activeSelf,"partner left, keep owner");
                host.ClearField();visitor.ClearField();
            }
            host.Sync(default);visitor.Sync(default);
            host.echoes.Cast(center,forward,InkSigns.Ember,1);
            visitor.echoes.Cast(center+right*3,forward,InkSigns.Dream,1);
            host.hold.Read(true,true,true,1.21f);
            host.Tick(.23f);visitor.Tick(.23f);
            for(int i=0;i<48;i++)Draw(i/60f);
            var timer=System.Diagnostics.Stopwatch.StartNew();
            long bytes=GC.GetAllocatedBytesForCurrentThread();
            for(int i=0;i<240;i++)Draw(i/60f);
            long allocated=GC.GetAllocatedBytesForCurrentThread()-bytes;
            timer.Stop();
            brush.Validate();
            Debug.Log($"INK FX stress passed, peak {peak} ink + {prisms} faces, typical {brush.Count} ink + {brush.Faces} faces, 240 two-player draws: {timer.Elapsed.TotalMilliseconds:F1} ms / {allocated} managed bytes.");
        } finally {
            UnityEngine.Object.DestroyImmediate(lens.gameObject);
            UnityEngine.Object.DestroyImmediate(actor.root.gameObject);
            UnityEngine.Object.DestroyImmediate(friend.root.gameObject);
        }
    }

    public static void Record(bool reel,Func<Transform,(IDisposable lifetime,Action bake)> preview){
        Require(Application.isBatchMode && !Application.isPlaying,"run in Unity batch mode");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var output=Path.GetFullPath("Build/Photos/Scrolls-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff"));
        Directory.CreateDirectory(output);
        Debug.Log("Reel folder "+output);
        var world=new Meadow();
        using var cove=new HiddenCove(world.pools,world.canopy);
        using var motes=new WindMotes();
        using var enemies=new InkMasks();
        using var kin=new ShoreKin();
        var camera=new GameObject("Scroll review").AddComponent<Camera>();
        camera.enabled=false;
        camera.clearFlags=CameraClearFlags.Skybox;
        camera.nearClipPlane=.066f;camera.farClipPlane=1160;
        const int w=1280,h=720;
        camera.aspect=(float)w/h;
        var outputImage=new Texture2D(w,h,TextureFormat.RGB24,false);
        var original=RenderTexture.active;
        var target=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,2);
        camera.targetTexture=target;
        var before=ShaderUtil.allowAsyncCompilation;
        ShaderUtil.allowAsyncCompilation=false;
        try{
            var tr=camera.transform;
            var actor=new Spirit(world);
            var skin=preview(actor.root);
            using var pose=skin.lifetime;
            var story=new RainStory(false,127);
            var duel=new InkDuel();
            var hands=actor.Signs=new InkSigns();
            actor.Casting=duel;
            int frames=0,peak=0;
            const float dt=1/30f;
            Physics.SyncTransforms();
            kin.Bind(world,-1,story);
            int wetTests=0;
            void CheckPond(IslandPools.Pool lake){
                for(int j=0;j<13;j++){
                    var point=lake.At(PI*j/6.5f,.42f);
                    if(world.pools.At(point)!=lake)continue;
                    var before=point+up*2-right;
                    var after=point-up*2+right;
                    Require(InkEchoes.Crossing(world.pools,before,after,out var cross) &&
                        (cross-point).sqrMagnitude<.0001f,"exact pool impact");
                    Require(InkEchoes.Crossing(world.pools,after,before,out _),"rising bolt");
                    Require(!InkEchoes.Crossing(world.pools,before,before+right*.32f,out _),"dry bolt");
                    Require(!InkEchoes.Crossing(world.pools,point,after,out _),"one crossing");
                    wetTests++;
                }
            }
            foreach(var pool in world.pools.all)CheckPond(pool);
            CheckPond(world.pools.secret);
            Require(wetTests>=90,"pool coverage");
            Debug.Log("INK FX water passed "+wetTests+" pairs of crossings, horizontal and repeated contacts.");
            float t=21;
            // Negative cues perform input sequences, positive cues demonstrate
            // a single page. Each row records its timing for the film editor.
            int[] order={-3,-4,-5,-8,1,2,3,4,5,6,8,9,10,11,12,13,14,-6,-7,-10,-11,-12,-13,-14,-15,-16,-17,7};
            using var timing=new StreamWriter(Path.Combine(output,"timeline.tsv"));
            foreach(int action in order){
                int opener=action switch{
                    -4=>InkSigns.Ember,-6 or -7=>InkSigns.Frost,-10=>InkSigns.Tide,-11=>InkSigns.Return,
                    -12=>InkSigns.Rain,-13=>InkSigns.Dream,-14=>InkSigns.Dew,
                    -15=>InkSigns.Lotus,-16=>InkSigns.Frost,-17=>InkSigns.Stars,_=>0
                };
                int id=action switch{
                    -7=>InkSigns.Return,-10=>InkSigns.Thunder,-11=>InkSigns.Crane,
                    -12=>InkSigns.Ember,-13=>InkSigns.Comet,-14=>InkSigns.Bamboo,
                    -15=>InkSigns.Stars,-16=>InkSigns.Rain,-17=>InkManual.Bloom,_=>Max(0,action)
                };
                bool fire=action==-4,parry=action==-5,chain=action==-3;
                bool combat=action!=-8 && !fire && action!=InkSigns.Ember && action!=InkSigns.Lotus;
                int shore=action switch{
                    1 or 8 or -6=>0,2 or 9 or -11=>1,4 or 11 or -13 or -8=>3,
                    12 or -4 or -12=>4,5 or 13 or -7=>5,6 or 14=>HiddenCove.Index,_=>2
                };
                var p=shore==HiddenCove.Index?HiddenCove.Spawn:world.chart.Home(shore);
                if(shore==HiddenCove.Index)p.y=HiddenCove.Floor(p);
                // Step clear of the first island's lantern and the cliff
                // awning on the sixth. Leave the actual scenery in view.
                if(shore==0 || shore==5){
                    p+=right*(shore==0?3.41f:-6.83f);
                    p.y=world.chart.Floor(p,out _);
                }
                p.y=Max(p.y,world.pools.FlightFloor(p));
                var pond=world.pools.all[6];
                if(action==-8)p=pond.At(-PI*.5f,.41f)+up*.18f;
                int mood=action switch{
                    -3 or -5 or 8=>InkMood.Fear,2 or 14 or -12=>InkMood.Anger,
                    1 or -11=>InkMood.Alone,4 or 11=>InkMood.Haste,9 or 5=>InkMood.Envy,
                    13 or -10=>InkMood.Blame,_=>InkMood.Grief
                };
                hands=actor.Signs=new InkSigns();
                var arts=Load(id,opener);
                hands.Sync(arts);
                duel.Begin(InkDuel.Roaming,p+forward*6.78f,p,forward,arts,mood);
                if(id==InkManual.Bloom)hands.FreeCast(InkSigns.Lotus,p+up,forward,arts);
                duel.Carry(hands);
                if(!combat)duel.Stop();
                const int start=8;
                int release=fire?42:parry?start+13:chain?start+34:opener>0?start+23:start;
                int finish=release+(parry?61:id==InkManual.Bloom?55:chain?34:42);
                timing.WriteLine($"{action}\t{frames}\t{finish}\t{start}\t{release}\t{opener}\t{id}\t{shore}");
                bool linked=false;
                for(int k=-30;k<finish;k++){
                    t+=dt;
                    hands.echoes.Bind(world,t);
                    hands.Tick(dt);
                    var palm=actor.Palm(hands.Palm);
                    var aim=action==-8?(pond.At(PI*.5f,.16f)-palm).normalized:forward;
                    bool primary=chain && (k==start || k==start+17 || k==release) || action==-6 && k==release;
                    if(combat && duel.Active){
                        int request=k==start && opener>0?opener:k==release?id:0;
                        bool guard=parry && k>=start && k<=release;
                        if(parry && k==start-6){
                            duel.Sparks[0]=new InkDuel.Spark{At=p+up+forward*2.21f,Owner=0,Velocity=-forward*6,Life=3};
                        }
                        var end=duel.Step(dt,p,aim,primary || parry && k==release,guard,false,
                            parry && k==release,palm,request);
                        if(request!=0){
                            Require(duel.UsedSign==request,"cast "+request);
                            hands.Performed(request,.24f);
                        }
                        if(k==release && id==InkManual.Bloom)Require(duel.Blossomed,"wheel finisher");
                        if(primary || parry && k==release){
                            Require(duel.Shot && (!parry || duel.Countered),"hit "+action);
                            hands.rhythm.Land(duel.Beat);
                            hands.Performed(0,duel.Fired);hands.riposte=duel.Countered;
                        }
                        linked|=action switch{
                            -3=>duel.Reaction==InkDuel.Combo.Chime,-5=>duel.Countered,
                            -6=>duel.Reaction==InkDuel.Combo.Shatter,-7=>duel.Reaction==InkDuel.Combo.Gale,
                            <=-10=>duel.blessings.pair.Joined==id,_=>true
                        };
                        if(end!=InkDuel.End.Playing){
                            if(end==InkDuel.End.Cleared)
                                hands.echoes.Start(InkEchoes.Kind.Clear,duel.Foes[0].Position,aim,mood+1,1,2.16f);
                            duel.Stop();
                        }
                    }else if(fire && k==start){
                        hands.FreeCast(opener,palm,aim,arts);
                        Require(hands.blessings.fire>0,"arm ember");
                    }else if(!combat && k==release){
                        hands.FreeCast(id,palm,aim,arts);
                        if(fire)Require(hands.Beat==4 && hands.blessings.fire==0,"ember on primary");
                        if(action==-8)Debug.Log($"INK FX pool {pond.level} from {palm} to {hands.shots[0].end}.");
                        hands.hold.Cancel();
                    }
                    if(action==-8)for(int i=hands.echoes.Count-1;i>=0;i--)
                        linked|=hands.echoes.items[i].kind==InkEchoes.Kind.Splash;
                    actor.Put(p,0,0,0,t,p.y);
                    bool capture=reel?k>=0:k==release+(id==8?4:action<0?6:11) || k==release+19 ||
                        action<0 && k==start+6 || parry && k==release+39;
                    if(!capture)continue;
                    float orbit=reel?(k-release)*dt:0;
                    float azimuth=(id==InkSigns.Tide?-.76f:combat?-.39f:-.74f)+orbit*.17f;
                    tr.position=p+new Vector3(Sin(azimuth)*5.3f,2.41f,-Cos(azimuth)*5.3f);
                    tr.LookAt(p+up*(id is InkSigns.Comet or InkSigns.Thunder?1.78f:action==-8?.8f:1.41f)+
                        forward*(combat || action==-8?2.51f:1.32f));
                    camera.fieldOfView=id is InkSigns.Comet or InkSigns.Thunder?53:combat?49:47;
                    world.wake.Tick(t,dt,p,false,zero);
                    // The cove has its own renderer outside the six chart indices.
                    world.Step(t,tr,p,262143,shore==HiddenCove.Index?-1:shore);
                    cove.Step(t,world);
                    enemies.Show(duel,p,tr.position);
                    motes.Draw(world,kin,story,p,tr,t,dt,0,false,zero,true,false,zero,-1,-1,false,
                        fight:duel,player:actor);
                    motes.Validate();
                    peak=Max(peak,motes.InkCount);
                    skin.bake();
                    camera.Render();
                    RenderTexture.active=target;
                    outputImage.ReadPixels(new Rect(0,0,w,h),0,0,false);
                    outputImage.Apply(false);
                    var file=reel?frames.ToString("D5")+".jpg":action+"-"+(k-start)+".png";
                    File.WriteAllBytes(Path.Combine(output,file),reel?outputImage.EncodeToJPG(95):outputImage.EncodeToPNG());
                    frames++;
                }
                Require(!combat && action!=-8 || linked,"cue "+action);
            }
            Require(!ShaderUtil.ShaderHasError(Resources.Load<Shader>("ScrollInk")),"ScrollInk shader");
            Require(!ShaderUtil.ShaderHasError(Resources.Load<Shader>("SpellPrism")),"SpellPrism shader");
            Require(peak>180,"decorative pass");
            Debug.Log("Reel passed "+frames+" frames, peak "+peak+" quads.");
        } finally {
            ShaderUtil.allowAsyncCompilation=before;
            camera.targetTexture=null;RenderTexture.active=original;
            RenderTexture.ReleaseTemporary(target);
            UnityEngine.Object.DestroyImmediate(outputImage);
        }
    }
}

internal sealed partial class InkPainter {
    // Probe the actual shader. Foreground fragments fade, while fragments
    // behind the same target and material used after a duel stay unchanged.
    internal static void CheckSight(){
        if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)return;
        const int size=96;
        var was=ShaderUtil.allowAsyncCompilation;
        var before=RenderTexture.active;
        var camera=new GameObject("Sight test").AddComponent<Camera>();
        camera.enabled=false;camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=Color.clear;camera.aspect=1;
        camera.allowHDR=false;camera.allowMSAA=false;
        var tex=new Texture2D(size,size,TextureFormat.RGBA32,false,true);
        var canvas=RenderTexture.GetTemporary(size,size,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
        var sim=new InkDuel();
        using var brush=new InkPainter();
        var center=Up*118;
        camera.transform.position=brush.eye=center-5*North;
        camera.targetTexture=canvas;
        float Cover(){
            brush.prism.Begin(brush.eye,0);
            var dye=new Color(.31f,.41f,.38f);
            brush.Face(center-East-Up,center+East-Up,center+East+Up,center-East+Up,dye,dye,.84f,Finish.Silk);
            brush.KeepSight(sim,center-Up);
            brush.prism.Flush();
            camera.Render();RenderTexture.active=canvas;
            tex.ReadPixels(new Rect(0,0,size,size),0,0,false);tex.Apply(false);
            return tex.GetPixel(size/2,size/2).g;
        }
        try{
            ShaderUtil.allowAsyncCompilation=false;
            float normal=Cover();
            sim.Begin(0,center+North*4,center-Up,North);
            var mask=sim.Foes[0];
            mask.Position=center-North;
            float behind=Cover();
            mask.Position=center+North*4;
            float shade=Cover();
            mask.Charging=true;mask.Next=.08f;
            float danger=Cover();
            mask.Position+=East*3;
            float aside=Cover();
            sim.Sparks[0]=new InkDuel.Spark{At=center+North*2,Life=1,Velocity=-North*6};
            float dart=Cover();
            sim.Stop();float clear=Cover();
            Debug.Log($"Spell visibility: base {normal:F3}, behind {behind:F3}, mask {shade:F3}, charging {danger:F3}, aside {aside:F3}, thorn {dart:F3}, clear {clear:F3}");
            if(normal<.04f || shade>=normal*.8f || danger>=shade*.8f || dart>=normal*.31f ||
                Abs(behind-normal)>.01f || Abs(clear-normal)>.01f || Abs(aside-normal)>.01f)
                throw new System.InvalidOperationException("Spell sight test");
        }finally{
            camera.targetTexture=null;RenderTexture.active=before;
            RenderTexture.ReleaseTemporary(canvas);
            ShaderUtil.allowAsyncCompilation=was;
            UnityEngine.Object.DestroyImmediate(tex);UnityEngine.Object.DestroyImmediate(camera.gameObject);
        }
    }
}

internal sealed partial class WindMotes {
    internal int InkCount=>combatInk.Count;
}
// Exercise the actual pose, parcel and brush paths on ephemeral loopback
// endpoints. Nothing binds to the game's LAN port or reads the player's save.
public sealed partial class BreezeRoom {
    internal static void CheckCastChannel(){
        static BreezeRoom Peer(int id){
            var ep=new System.Net.IPEndPoint(System.Net.IPAddress.Loopback,0);
            return new BreezeRoom{socket=new System.Net.Sockets.UdpClient(ep),own=id};
        }
        using var a=Peer(81);
        using var b=Peer(29);
        a.partner=(System.Net.IPEndPoint)b.socket.Client.LocalEndPoint;
        b.partner=(System.Net.IPEndPoint)a.socket.Client.LocalEndPoint;
        int parcels=0;
        b.ParcelIn=bytes=>{if(bytes.Length==20 && bytes[19]==96)parcels++;};
        var pose=new Pose{x=10,y=51,z=3,time=1,hasDay=true,village=693};
        var local=new InkSigns();
        var visitor=new InkCompanion();
        var axis=new Vector3(-1,.33f,1).normalized;
        void Pump(int frame){
            // Tick sends a pose. Reading a second time at the same timestamp
            // consumes any received data without sending an extra packet.
            double now=frame*.08;
            a.Tick(pose,now);
            b.Tick(pose,now);
            if(a.Paired)a.ShareCast(InkCompanion.Pack(local));
            if(frame==7){
                var parcel=new byte[20];parcel[19]=96;a.ParcelOut(parcel);
            }
            if(frame==7 && !b.socket.Client.Poll(50000,System.Net.Sockets.SelectMode.SelectRead))
                throw new InvalidOperationException("Local parcel timed out");
            b.Tick(pose,now);
            a.Tick(pose,now);
            visitor.Read(b.Session,b.CastSequence,b.CastStamp,Vector3.up,.08f);
            local.Tick(.08f);
        }
        for(int i=1;i<=3;i++)Pump(i);
        if(!a.Paired || !b.Paired || b.Friend.x!=10)throw new InvalidOperationException("Pose");
        local.echoes.Cast(Vector3.up,axis,InkSigns.Tide,1);
        for(int i=4;i<=8;i++)Pump(i);
        var stream=visitor.Hands.echoes;
        if(parcels!=1 || stream.Count!=1 || stream.items[0].sign!=InkSigns.Tide ||
            Vector3.Dot(axis,stream.items[0].axis)<.997f)throw new InvalidOperationException("Pose / parcel / cast coexistence");
        local.hold.Read(true,true,true,.69f);
        for(int i=9;i<=12;i++)Pump(i);
        if(!visitor.Hands.hold.Held)throw new InvalidOperationException("Missing hold");
        local.hold.Cancel();local.echoes.Cast(Vector3.up,axis,0,6);
        for(int i=13;i<=15;i++)Pump(i);
        if(visitor.Hands.hold.Held || stream.Count!=2 || stream.items[1].power!=6)
            throw new InvalidOperationException("Missing release");
        for(int i=16;i<=27;i++)Pump(i);
        if(stream.Count!=0 || b.CastStamp!=0)throw new InvalidOperationException("Stale visual");
        local.Sync(InkArts.Replica(InkWeapon.Twins));
        local.echoes.Cast(Vector3.up,axis,0,2);
        for(int i=28;i<=30;i++)Pump(i);
        if(visitor.Hands.Gear.Weapon!=InkWeapon.Twins || visitor.Hands.Beat!=2 || stream.Count!=1)
            throw new InvalidOperationException("Missing partner blades");
        local.defense.Step(.08f,local.Gear,true,true);
        Pump(31);Pump(32);
        if(!visitor.Hands.defense.Held || visitor.Hands.defense.Precise)
            throw new InvalidOperationException("Missing visual guard");
        local.defense=default;
        local.dodge.Begin(new TravelerVitals(),local.Gear,Vector3.right);
        Pump(33);Pump(34);
        if(!visitor.Hands.dodge.Active || visitor.Hands.dodge.Invulnerable || visitor.Hands.defense.Held)
            throw new InvalidOperationException("Missing visual evade");
        Debug.Log("INK FX loopback passed, ordinary pose with day, 20-byte parcel, wave, charge, heavy, expiry, blades, guard, evade.");
    }
}
#endif
