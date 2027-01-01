using System;
using System.Net;
using UnityEngine;

[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public sealed partial class IslandGame : MonoBehaviour {
    static string[] Names=>IslandWoods.Names;
    IslandMirror mirrors;
    readonly CloudFlight flight=new CloudFlight();
    CloudSea sea;
    WindGarden winds;
    bool aloft;
    int haven=-1;
    readonly RayVoyage ride=new RayVoyage();
    bool Rear=>room.Paired&&!room.Host;
    static string NameOf(int i)=>i==HiddenCove.Index?HiddenCove.Name:Names[i];
    HiddenCove cove;
    readonly ShoreMap shores=new ShoreMap();
    TideGardens reefs;
    Keepsakes memories;
    IslandNarrator narrator;
    readonly DeepSea deep=new DeepSea();
    readonly SpringTransit passage=new SpringTransit();
    float shoreYaw,shorePitch,shoreFace;
    SpringMist springMist;
    bool covered;
    const string SaveKey="isle.lights.1";
    Camera view;
    Meadow meadow;
    Spirit self,friend;
    SpiritMotor motor;
    Footprints prints;
    float boom,travelSpeed;
    Vector3 cameraArm,lastFocus;
    bool swimming;
    bool bellLanding;
    bool AtBellStage=>aloft && !InStorm && (bellLanding && !rain.Healed || !FlightRules.Free(rain));
    readonly BreezeRoom room=new BreezeRoom();
    Vector3 p,velocity,other;
    internal const float HomePitch=10,FirstPitch=-3;
    float up,yaw,pitch=HomePitch,face,otherFace,clock,toastEnd,pulseTime=-9,opening;
    int mask,home,current,resident=-1;
    bool grounded,rest,menu,quiet,hidden,paired;
    bool WantsCursorFree=>skyPanel || PackBlocking || landscaping || menu || journalOpen || dewOpen || Visiting || TalkingToLocal ||
        menuAnim>.01f || journalAnim>.01f || ritual==null || ritual.Talking ||
        (trial!=null && !trial.ForestRun) || transfer>=0 || takingPhoto ||
        Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
    void OnApplicationFocus(bool focused){
        if(!focused){
            ReleaseMouseLook();
            ResetPackHand();packHeld=false;
        }
    }
    LowView lowView;
    bool ShoreHover=>!aloft && !deep.Active && !swimming && current>=0 && (motor.Gliding || !FlightRules.Free(rain));
    bool NearGround=>grounded || ShoreHover && p.y-GroundForFlight(p)<1.7f;
    byte calls,heard;
    string address="127.0.0.1",localAddress="",toast="";
    GUIStyle text,field;
    Texture2D panel;
    AudioSource bell;
    QuietGrove forestLife;
    AudioClip chime;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init(){
        if(FindAnyObjectByType<IslandGame>()==null)new GameObject("空灵岛").AddComponent<IslandGame>();
    }
    void Awake(){
        if(!Resources.Load<TextAsset>("Meadow") || !Resources.Load<TextAsset>("Isles")){
            Debug.LogError("请先退出 Play 模式，选择 Kongling > Generate with Blender 生成模型。");
            enabled=false;return;
        }
        useGUILayout=false; // All controls use explicit rectangles.
        if(Application.isPlaying)PrepareSatchelArt();
        Application.runInBackground=true;
        Application.targetFrameRate=75;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        // Opt in per launch. Leave the saved quality preset and simulation clock alone.
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-uncapped")>=0){
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=-1;
        }
#endif
#if UNITY_EDITOR
        if(PlayState.rebuilding){
            PlayState.rebuilding=false;
            BeginJourney(PlayerPrefs.GetInt(TravelerRig.Preference,0)==1);
            return;
        }
#endif
        if(Application.isPlaying){
            enabled=false;
            var entrance=gameObject.AddComponent<TravelerEntrance>();
            entrance.Show(this);
            OpeningSound(entrance);
            return;
        }
        BeginJourney(PlayerPrefs.GetInt(TravelerRig.Preference,0)==1);
    }
    internal void BeginJourney(bool male){
        enabled=true;
        view=Camera.main;
        if(view==null){
            view=new GameObject("Breeze").AddComponent<Camera>();
            view.gameObject.tag="MainCamera";view.gameObject.AddComponent<AudioListener>();
        }
        view.clearFlags=CameraClearFlags.Skybox;view.nearClipPlane=.066f;view.farClipPlane=1160;
        view.fieldOfView=58;
        sea=view.gameObject.AddComponent<CloudSea>();sea.enabled=false;
        winds=new WindGarden();
        meadow=new Meadow();self=new Spirit(meadow,false,male);friend=new Spirit(meadow,true);
        PrepareHands();
        cove=new HiddenCove(meadow.pools,meadow.canopy);
        reefs=new TideGardens(meadow);
        memories=new Keepsakes(meadow,deep);
        hearths=new HearthMap(meadow);
        motor=new SpiritMotor(transform,meadow.pools){branches=meadow.canopy};
        prints=new Footprints(meadow);
        mirrors=new IslandMirror(meadow,view,self,friend);
        friend.root.gameObject.SetActive(false);
        mask=PlayerPrefs.GetInt(SaveKey,0)&262143;
        LoadMail();
        Sound();LoadPreferences();BeginRain();motor.GlideHeight=FlightRules.Height(rain);StartShores();forestLife=new QuietGrove(meadow);Return(rain.Clear?0:rain.Frontier);
        ReleaseMouseLook();
#if UNITY_EDITOR
    }
    void Restore(PlayState state){
            home=rain.Open(state.home)?state.home:0;
            if(DeepSea.Region(state.position)>=0 || !ShoreVisit.Allowed(rain,meadow.chart,state.position)){Return(home);return;}
            var saved=state.position;
            // A hot reload may restore an old airborne pose. Never restore a
            // suspended player above this chapter's shore or bell platform.
            if(!FlightRules.Free(rain) && saved.y>Mathf.Max(-8,GroundForFlight(saved))+FlightRules.Height(rain)+.12f){Return(home);return;}
            meadow.sky.Follow(saved);
            p=motor.Reset(saved,state.grounded);
            aloft=FlightRules.Free(rain) && p.y>=137;
            grounded=state.grounded;face=state.face;clock=state.clock;
            yaw=state.yaw;pitch=state.pitch;opening=state.opening;
            meadow.chart.Floor(p,out current);
            if(aloft)current=-1;
            else if(HiddenCove.Above(p))current=HiddenCove.Index;
#endif
    }
    void Sound(){
        narrator=new IslandNarrator(gameObject,true);
        bell=gameObject.AddComponent<AudioSource>();
        bell.playOnAwake=false;bell.priority=40;
        sound??=new IslandSound(transform);
        meadow.Sound=sound;
        var a=new float[44100];
        for(int i=0;i<a.Length;i++){
            float t=i/22050f;
            a[i]=Mathf.Min(t*72,1)*Mathf.Exp(-3.5f*t)*(.51f*Mathf.Sin(3028*t)+.13f*Mathf.Sin(8154*t)*Mathf.Exp(-5*t));
        }
        chime=AudioClip.Create("Wind bell",a.Length,1,22050,false);chime.SetData(a,0);
    }
    void Ring(){bell.PlayOneShot(chime,.46f);pulseTime=Time.time;}
    void Say(string s){toast=s;toastStart=Time.time;toastEnd=Time.time+3.2f;}
    void Return(int i){
        stormStep=-1;
        CloseParcel();
        EndVisit();
        EndMail();
        sailing=false;
        witnessLens.Clear();
        StopTrial();
        if(!rain.Open(i))i=rain.Frontier;
        uiWantReturn=uiWantCross=uiClickE=uiClickF=false;
        transfer=-1;visitShore.Reset();pinned=optional=-1;traceReturn=false;ritual.Cancel();duel.Stop();
        inkRequest=false;wash.Leave(1.2f);ResetHands();
        deep.Close();passage.Clear();
        ClearSky();haven=-1;flight.Reset();windRush=0;aloft=bellLanding=false;
        home=current=i;
        if(i==HiddenCove.Index)p=HiddenCove.Spawn;
        else p=meadow.chart.Home(i);
        p=motor.Reset(p);boom=travelSpeed=0;swimming=false;lowView=default;
        meadow.wake.Clear();
        yaw=0;face=i==0?87:0;pitch=HomePitch;opening=i==0?1:0;velocity=Vector3.zero;up=0;rest=false;grounded=true;
        if(rain.Helped(i)==0){
            var trail=meadow.trees.paths.Route(i);
            face=trail.Facing;yaw=trail.ArrivalYaw;
            if(i==0 && !rain.Wander)pitch=FirstPitch;
        }
    }
    void Save(int next){
        if(mask==next)return;
        mask=next;PlayerPrefs.SetInt(SaveKey,mask);PlayerPrefs.Save();Ring();
        Say(mask==262143?"风已吹遍六座岛，慢慢回家吧":"拾到一颗光种    "+Count()+" / 18");
    }
    int Count(){int n=0;for(int a=mask;a>0;a>>=1)n+=a&1;return n;}
    float GroundForFlight(Vector3 point)=>meadow.pools.FlightFloor(point);
    void EnterSky(bool touring=false){
        bool free=FlightRules.Free(rain) && (touring || !HeadingToBell);
        if(!free && !FlightRules.BellVisit(rain,narrator.LetterComplete))return;
        deep.Close();passage.Clear();
        ClearSky();
        bellLanding=!free;
        var spawn=free?CloudFlight.Arrival:RainRitual.Start(CloudFlight.Arrival)+Vector3.back*4;
        p=motor.Reset(spawn,false);
        flight.Reset();meadow.wake.Clear();
        current=resident=haven=-1;
        opening=face=yaw=up=boom=travelSpeed=0;
        velocity=Vector3.zero;
        pitch=5;aloft=true;
        rest=swimming=false;grounded=!free;
        if(!free && !rain.CalmBell)StartStorm();
        else if(!free){FaceBell();Say("落泉钟台    ·    E 听红绳里的声音");}
        else Say(CloudGreeting);
    }
    void MoveAtBell(Vector3 move,float dt,bool rise,bool sink){
        if(HomePending){travelSpeed=0;return;}
        // Keep the bell's combat dodge and moving platform. On the quiet deck
        // use the same pace as ashore, without changing the pulley speed.
        if(!duel.Active)move*=FootTravel.Speed(Input.GetKey(KeyCode.Q))/TravelPace.Walk;
        if(signs.dodge.Active)move=signs.dodge.Motion(dt)/(duel.Active?TravelPace.BellDodge:TravelPace.Walk);
        var target=FlightRules.BellStep(p,move,dt,duel.Active,ritual.Holding,rise,sink);
        var before=p;
        p=motor.Displace(target-p);
        travelSpeed=Vector3.ProjectOnPlane(p-before,Vector3.up).magnitude/Mathf.Max(.001f,dt);
        if(move.sqrMagnitude>.01f)
            face=Mathf.LerpAngle(face,Mathf.Atan2(move.x,move.z)*Mathf.Rad2Deg,1-Mathf.Exp(-12*dt));
    }
    void DiveThrough(IslandPools.Pool pool){
        if(!rain.CanDive(pool.isle))return;
        currentRush=0;
        shoreYaw=yaw;shorePitch=pitch;shoreFace=face;
        home=pool.isle;
        p=motor.Reset(deep.Enter(pool,p),false);
        deep.ClearSight(FlightRules.Deep(rain));
        opening=boom=face=yaw=up=travelSpeed=0;
        rest=grounded=aloft=false;swimming=true;current=resident=-1;
        pitch=24;velocity=Vector3.zero;
        meadow.wake.Clear();flight.Reset();
        if(!compass)Say(DeepSea.Names[deep.Isle]+"    "+GuideMapKey+" 海图");
    }
    void Resurface(){
        p=motor.Reset(deep.Exit,false);current=home=deep.Isle;
        deep.Close();swimming=true;grounded=false;
        yaw=shoreYaw;pitch=shorePitch;face=shoreFace;
        velocity=Vector3.zero;boom=up=travelSpeed=0;
        meadow.wake.Clear();Say("回到"+NameOf(home)+"的潭口");
    }
    float currentRush;
    void Explore(float x,float z,bool rise,bool sink,float dt){
        if(passage.Returning || !duel.Active && Input.GetKeyDown(KeyCode.R)){
            travelSpeed=0;
            if(passage.Ascend(true,dt))Resurface();
            return;
        }
        var move=Quaternion.Euler(pitch,yaw,0)*new Vector3(x,0,z);
        if(x*x+z*z>.01f)face=Mathf.LerpAngle(face,Mathf.Atan2(move.x,move.z)*Mathf.Rad2Deg,1-Mathf.Exp(-dt*7));
        var prior=p;
        bool swimRush=!signs.dodge.Active && Input.GetKey(KeyCode.Q) && (move.sqrMagnitude>.01f || rise || sink);
        currentRush=Mathf.Max(0,currentRush-dt);
        bool swift=FlightRules.Deep(rain) || currentRush>0;
        bool fast=swift?swimRush:vitals.Accelerate(swimRush,dt);
        if(signs.dodge.Active){var step=signs.dodge.Motion(dt);p=motor.Dive(ref step,dt);}
        else p=DeepSea.Swim(motor,move,rise,sink,fast,dt,ref velocity,deep);
        travelSpeed=(p-prior).magnitude/Mathf.Max(.001f,dt);
        // Stop below the wave trough during the short return dissolve.
        bool surface=DeepSea.Depth(p)<2.6f || DeepSea.Region(p)!=deep.Isle;
        if(passage.Ascend(surface,dt))Resurface();
    }
    bool OnFirstShore=>resident==0 && !deep.Active && !ride.Active && !swimming &&
        passage.Cover<.01f && !journalOpen;
    bool CanAnswerDoor=>narrator.ReadyToAnswer && OnFirstShore && (p-meadow.stories.spots[0]).sqrMagnitude<81;
    bool CanCallWind=>narrator.CanCall && OnFirstShore && memories.Caption==null;
    bool CanTakeName(){
        if(!narrator.CanName || !OnFirstShore || memories.Opacity>.25f)return false;
        var root=meadow.stories.LilyRoot;
        if((p-root).sqrMagnitude>25)return false;
        var flower=root+new Vector3(-.26f,.74f,-.14f);
        var at=view.WorldToViewportPoint(flower);
        return at.z>0 && at.x>.04f && at.x<.96f && at.y>.04f && at.y<.96f &&
            !Physics.Linecast(view.transform.position,flower,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore);
    }
    // Hand bells respond to water and landmarks from either input path.
    bool EchoBell(){
        bool snap=SealReady;
        if(deep.Active && deep.TouchStory(p)){
            if(snap){
                var centre=deep.Encounter;
                signs.echoes.Start(InkEchoes.Kind.Shatter,centre,centre-p,life:1.19f);
                signs.echoes.Start(InkEchoes.Kind.Clear,centre,Vector3.up,3,1,1.56f);
                sound.Play(IslandSound.Fx.ShellRupture,centre,.41f,34);
            }
            if(deep.Isle==TideMoment.Shell || deep.Isle==TideMoment.Ship ||
               deep.Isle==TideMoment.Pearl || deep.Isle==TideMoment.Whale){Ring();unchecked{calls++;}}
            TouchTide();
            TideChanged(true);
            if(deep.Story.Reading)narrator.Listen(TideMoment.LetterText);
            return true;
        }
        Ring();unchecked{calls++;}
        if(CanAnswerDoor && narrator.Answer())return true;
        if(CanTakeName() && narrator.TakeName())return true;
        if(CanCallWind && narrator.Call())return true;
        string memory=ride.Active?null:memories.Listen(p,clock);
        if(memory!=null){memories.Resonate(sound);narrator.Listen(memory);}
        if(deep.Active){
            var reply=deep.Call(p,clock);
            if(reply!=null){
                deep.AnswerSound(sound,p);
                Say(reply);
                if(memory==null)narrator.Listen(WindStory.Detail(WindStory.Sea+deep.Isle,p,meadow,deep));
            }else if(memory==null)Say("顺着石道寻找遗迹，沿着双排灯光进入洞穴");
        }else if(swimming){
            reefs.Play(p,clock);
            CloseSound(IslandSound.Fx.Bubbles,.16f,.94f);
        }
        else if(aloft && !ride.Active && meadow.sky.Ring(p,clock)){
            CloseSound(IslandSound.Fx.String,.27f,.82f+.056f*(SkyIslands.Nearby(p)-SkyIslands.HighGardens));
            Say(SkyIslands.Name(SkyIslands.Nearby(p))+"    ·    风过花庭");
        }else if(aloft && winds.havens.Play(p,clock)){
            int island=CloudHavens.Nearby(p);
            CloseSound(island==2?IslandSound.Fx.Drops:IslandSound.Fx.String,.29f,.93f+.08f*island);
            Say(CloudHavens.Names[island]+"    ·    回响");
            if(memory==null)narrator.Listen(WindLines.Shrine[island]);
        }
        else if(resident==0&&!aloft)forestLife.Listen(p,view.transform.forward);
        return false;
    }
    void Travel(float dt){
        if(transfer>=0){CrossInput(dt);return;}
        if(journalOpen && SignKeys())return;
        QuickMedicine();
        ReadHands(dt);
        if(sailing && !journalOpen){
            if(uiWantReturn || Input.GetKeyDown(KeyCode.R)){Return(2);return;}
            if(!uiWantCross && !Input.GetKeyDown(KeyCode.C)){MoveSkiff(dt);return;}
            LeaveSkiff();
            uiWantCross=false;
            if(!CrossInput(dt,true))EnterSky();
            return;
        }
        if(trial!=null){
            if(PlayTrial(dt))return;
        }else if(uiWantReturn){
            Return(aloft && HomePending?0:home);return;
        }else if(duel.Active){
            if(journalOpen || PlayClash(dt))return;
        }else{
            bool wantC=uiWantCross;
            uiWantCross=false;
            if(RainInput(dt) || CrossInput(dt,wantC))return;
            if(!deep.Active && Input.GetKeyDown(KeyCode.R)){Return(aloft && HomePending?0:home);return;}
            if((Input.GetKeyDown(KeyCode.C) || wantC) && !aloft){EnterSky();return;}
        }
        if(!ride.Active && trial==null && !duel.Active && Input.GetKeyDown(KeyCode.E) && EchoBell())return;
        if(trial==null && !duel.Active && Input.GetKeyDown(KeyCode.Home)&&NearGround&&!swimming)rest=!rest;
        if(MouseLookReady){
            yaw+=Input.GetAxisRaw("Mouse X")*2.45f*mouseSensitivity;
            pitch-=Input.GetAxisRaw("Mouse Y")*1.85f*mouseSensitivity*(invertY?-1:1);
        }
        yaw=(yaw+Axis(KeyCode.RightArrow,KeyCode.LeftArrow)*dt*91)%360;
        pitch=Mathf.Clamp(pitch+Axis(KeyCode.DownArrow,KeyCode.UpArrow)*dt*60,deep.Active?-62:-23,deep.Active?75:61);
        float x=Axis(KeyCode.D,KeyCode.A),z=Axis(KeyCode.W,KeyCode.S);
        bool rise=RiseKey;
        bool sink=passage.CanSink(ShiftKey);
        if(deep.Active){Explore(x,z,rise,sink,dt);return;}
        Vector3 move=Quaternion.Euler(0,yaw,0)*Vector3.ClampMagnitude(new Vector3(x,0,z),1);
        if(InStorm){SailStorm(move,rise,sink,dt);return;}
        if(AtBellStage){MoveAtBell(move,dt,rise,sink);return;}
        if(MountInput(dt,move,rise,sink))return;
        if(move.sqrMagnitude>.01f || rise || sink)rest=false;
        if(move.sqrMagnitude>.01f||rise||rest||MouseLooking||
            yaw!=0||pitch!=HomePitch||opening<1)
            opening=Mathf.MoveTowards(opening,0,dt*1.08f);
        bool fly=FlightRules.Free(rain);
        if(!fly && !FlightRules.Rider(rain) && trial==null && !duel.Active && Input.GetKeyDown(KeyCode.G)){
            compass=true;
            if(Destination(out var dest,out _) && LocalTrail){
                FacePath(dest);opening=0;
            }
        }
        bool quick=!signs.dodge.Active && TravelKey(KeyCode.Q) && move.sqrMagnitude>.01f && !swimming;
        bool fast=trial!=null?quick:vitals.Accelerate(quick,dt);
        // Returning from the sky should keep the same gentle glide over the
        // island. Rising hands control back to free flight after home.
        bool glide=!fly || !rise && !aloft && !swimming && current>=0 &&
            (motor.Gliding || grounded && Mathf.Abs(p.y-GroundForFlight(p))<1.7f);
        float height=glide?0:motor.AirHeight(p);
        bool onFoot=grounded && !rise && !swimming && trial==null;
        float speed=onFoot?FootTravel.Speed(fast):TravelPace.Ground(swimming,glide,fast);
        if(!glide && !grounded && !swimming){
            speed=TravelPace.Air(height,fast,flight.boost);
        }
        if(aloft && (CloudHavens.Nearby(p,13)>=0 || SkyIslands.Nearby(p,13)>=0)
            && (sink||grounded||!fast)){
            speed=Mathf.Min(speed,grounded?TravelPace.Walk:TravelPace.NearLanding);
            velocity=Vector3.MoveTowards(velocity,move*speed,dt*86);
        }
        if(!glide && !fast && MailRun && !grounded){
            // Ease off close to the marked lawn. Holding Q always overrides
            // the approach speed and the direction remains fully manual.
            float d=rimMail.ForDeck?meadow.wild.ports.docks[rimMail.Target].Range(p):
                RimLetters.Range(meadow.chart.rim[rimMail.Target],p);
            speed=TravelPace.Approach(speed,d);
        }
        if(!onFoot && !swimming && trial==null && !duel.Active)speed=RideCurrent(speed,height,move,dt,fast);
        if(onFoot)velocity=FootTravel.Accelerate(velocity,move,speed,dt);
        else if(!glide)flight.Steer(ref velocity,move,speed,height,swimming?34:grounded?29:17,dt);
        else velocity=Vector3.MoveTowards(velocity,move*speed,dt*(swimming?34:41));
        if(move.sqrMagnitude>.01f)face=Mathf.LerpAngle(face,Mathf.Atan2(move.x,move.z)*Mathf.Rad2Deg,1-Mathf.Exp(-dt*12))%360;
        var prior=p;
        if(signs.dodge.Active){move=signs.dodge.Direction;velocity=signs.dodge.Motion(dt);}
        motor.GlideHeight=FlightRules.Height(rain);
        motor.pilot=move;
        if(onFoot || !glide)p=motor.Move(velocity,dt,rise,sink,ref grounded,ref up,
            trial!=null?GroundForFlight(p)+9:CloudFlight.Ceiling);
        else p=motor.Glide(velocity,dt,rise,sink,ref grounded,ref up,rest);
        if(signs.dodge.Active)velocity=Vector3.zero;
        RespectCoast(prior);
        if(FlightRules.Free(rain) && flight.Cross(prior,p,dt)){
            sound.Play(IslandSound.Fx.String,p,.38f,28,.35f,1,true);
            Ring();Say("风弦共鸣    ·    顺风加速");FlightMark(p);
        }
        var folded=CloudFlight.Fold(p);
        if(folded!=p){
            prior+=folded-p;
            p=motor.Reset(folded,false);
            meadow.wake.Clear();
        }
        if(FlightRules.Free(rain) && !aloft && p.y>=137){
            aloft=true;Say(CloudGreeting);
        }else if(aloft && p.y<105)aloft=false;
        var pool=meadow.pools.At(p);
        bool dipped=pool!=null && p.y<pool.level+.13f;
        bool sealedPool=pool!=null && !pool.shallow && !rain.CanDive(pool.isle);
        if(dipped && !swimming && !pool.shallow)
            Say(sealedPool?"先跟着金光去岸上，帮风学会你的脚步":reefs.Caption(p)+"    ·    按住 Shift 下潜");
        swimming=dipped;
        if(passage.Descend(pool,p,trial==null&&!duel.Active&&!sealedPool&&sink&&!rise,dt)){DiveThrough(pool);return;}
        if(swimming)rest=false;
        meadow.chart.Floor(p,out current);
        if(HiddenCove.Above(p))current=HiddenCove.Index;
        // Animate actual movement so pressing into a wall never looks like flight.
        var travelled=p-prior;travelled.y=0;
        travelSpeed=Mathf.Min(signs.dodge.Active?11:velocity.magnitude,travelled.magnitude/Mathf.Max(.001f,dt));
        int landed=grounded && aloft?CloudHavens.Nearby(p):-1;
        if(landed>=0 && landed!=haven){Ring();Say(CloudHavens.Names[landed]+"    ·    在地标旁按 E 摇铃");}
        haven=landed;
        if(aloft)current=-1;
        else if(grounded||swimming||ShoreHover){
            if(home!=current&&current>=0){home=current;Say(NameOf(current)+"    ·    "+IslandWoods.Themes[current]);Ring();}
        }
        if(meadow.chart.NeedsRescue(p)){Return(home);Say("风送你回到了"+NameOf(home));}
        for(int k=0;k<meadow.chart.seeds.Length;k++){
            if((mask&(1<<k))==0 && (p+Vector3.up-meadow.chart.seeds[k].P).sqrMagnitude<2.65f)Save(mask|(1<<k));
        }
    }
    static bool TravelKey(KeyCode key){
#if VALE_REVIEW
        if(checkingSteps)return key==stepKey || key==stepModifier;
#elif FREE_SEAS_REVIEW && !UNITY_EDITOR
        if(walkKey!=KeyCode.None)return key==walkKey;
#endif
        return Input.GetKey(key);
    }
    int Axis(KeyCode a,KeyCode b)=>(TravelKey(a)?1:0)-(TravelKey(b)?1:0);
#if UNITY_EDITOR
    // Script recompilation keeps scene objects, but discards plain C# objects
    // such as the chart and prop pools. Rebuild the generated runtime only.
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    sealed partial class PlayState {
        public static bool rebuilding;
        public Vector3 position;
        public int home;
        public float yaw,pitch,opening,face,clock;
        public bool grounded;
    }
    void RecoverPlay(){
        enabled=false;
        var scene=gameObject.scene;
        if(scene.path!="Assets/Scenes/Meadow.unity" || scene.buildIndex<0 ||
            UnityEngine.SceneManagement.SceneManager.sceneCount!=1)return;
        var snapshot=new PlayState{position=p,home=home,yaw=yaw,pitch=pitch,
            opening=opening,face=face,clock=clock,grounded=grounded};
        PlayState.rebuilding=true;
        UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(scene.buildIndex).completed+=_=>{
            var game=FindAnyObjectByType<IslandGame>();
            if(game)game.Restore(snapshot);
        };
    }
#endif
    void Update() {
#if UNITY_EDITOR
        if(meadow==null || motor==null){RecoverPlay();return;}
#endif
        float dt=CombatTime(Mathf.Min(Time.deltaTime,.06f));
        clock+=dt;
        if(StepEcho(dt))return;
        StepVillageTime(dt);
        HandClock(dt);
        if(HandsFree)vitals.Tick(dt,duel.Active,rest);
        StepFrameRate(Time.unscaledDeltaTime);
        StepUI(Mathf.Min(.1f,Time.unscaledDeltaTime));
        StepCursorCapture();
        bool airInput=SkyPageInput();
        bool inventory=!airInput && PackInput();
        bool building=!airInput && !inventory && ParcelInput(dt);
        bool lifeInput=airInput || FolkInput(dt,Visiting || building || inventory) || inventory || building || VisitInput(dt) || DewInput();
        if(!lifeInput && Input.GetKeyDown(KeyCode.Escape))ToggleMenu();
        if(!menu && !lifeInput){
            if(trial==null && Input.GetKeyDown(KeyCode.H) && !journalOpen)hidden=!hidden;
            if(!takingPhoto&&Input.GetKeyDown(KeyCode.F8))StartCoroutine(Photo());
            if(sailing || !StudyInput(dt))Travel(dt);
        }else if(ride.Active)FollowRay(dt);
        StepLessons();
        EndCombatFrame(dt);
        FaceCast(dt);
        bool gliding=!grounded && ShoreHover && !motor.Wings;
        int mode=NewSeat?1:ride.Seated?RayVoyage.FirstMode+ride.Index:rest?2:!grounded && !gliding?1:opening>.35f||Time.time-pulseTime<1?3:0;
        var pose=new BreezeRoom.Pose{x=p.x,y=p.y,z=p.z,yaw=face,speed=travelSpeed,
            time=clock,seeds=mask,mode=(byte)mode,call=calls,male=self.Male,hasDay=true,village=villageTime};
        SendMount(ref pose);
        if(Visiting)VisitPose(ref pose);
        room.Tick(pose,Time.realtimeSinceStartupAsDouble);
        var guest=room.Friend;
        bool together=room.Paired && DeepSea.Region(new Vector3(guest.x,guest.y,guest.z))==deep.Isle;
        friend.root.gameObject.SetActive(together);
        ReadPartnerCast(together,guest,dt);
        if(room.Paired){
            var v=room.Friend;
            friend.SetAppearance(v.male);
            if(!room.Host){
                clock=!paired||Mathf.Abs(clock-v.time)>.4f?v.time:Mathf.Lerp(clock,v.time,1-Mathf.Exp(-dt*5));
                if(ride.Seated)FollowRay(0);
            }
            float blend=paired?1-Mathf.Exp(-dt*17):1;
            var next=CloudFlight.Nearest(new Vector3(v.x,v.y,v.z),p,2*CloudFlight.HalfSpan);
            var gap=next-other;
            // Interpolate only along a clear path. Never drag a remote avatar
            // through a trunk on a return, packet gap or sharp corner.
            float snap=other.y>112 && next.y>112?196:16;
            if(paired && (gap.sqrMagnitude>snap || (gap.sqrMagnitude>.01f &&
                IslandContact.Reach(other+Vector3.up,gap.normalized,gap.magnitude,.34f)<gap.magnitude)))blend=1;
            other=Vector3.Lerp(other,next,blend);
            otherFace=Mathf.LerpAngle(otherFace,v.yaw,blend);
            if(together && v.steed>0)GuestRider(v,blend);
            else if(together && v.mode>=RayVoyage.FirstMode)RayVoyage.Sit(friend,v.mode-RayVoyage.FirstMode,room.Host,clock,other);
            else if(together){
                float support=IslandContact.Surface(other);
                friend.Put(other,otherFace,v.speed,v.mode,clock,support,hopping:v.hopping,
                    onFoot:FeetOnFloor(v.pastime) && Mathf.Abs(other.y-support)<.20f);
            }
            Save(mask|v.seeds);
            if(paired&&heard!=v.call){Ring();FriendPost();}
            if(!paired)Say("有一位旅伴来到了岛上");
            heard=v.call;
        }
        paired=room.Paired;
        StepWildlife(dt);
        ParcelStep();
        hearths.Doors(p,together?(Vector3?)other:null,dt,sound,villagers);
        deep.Step(clock,p,together?(Vector3?)other:null);
        meadow.canopy.Draw(p,travelSpeed,clock,dt,meadow.trees.wood,
            !grounded && !aloft && !swimming && !deep.Active && !ride.Active && !menu && transfer<0);
        self.leafBrush=meadow.canopy.Brush;
        if(ride.Seated)CloudSaddle.Dress(self,ride.Saddle,p,clock);
        else if(ritual.Performing){
            float shot=ritual.PageAge;
            self.Put(p,face+RainFinale.Turn(shot),0,AtBellStage?0:1,clock,AtBellStage?p.y:IslandContact.Surface(p),shot,rain.Ending==2);
        }else self.Put(p,face,travelSpeed,mode,clock,AtBellStage?p.y:IslandContact.Surface(p),
            onFoot:grounded && !swimming && !deep.Active && !sailing && FeetOnFloor(pose.pastime) && trial==null);
        if(!grounded)self.root.localRotation*=Quaternion.Euler(0,0,flight.bank);
        if(sailing){
            self.root.position+=Vector3.up*DewSkiff.Bob(clock);
            self.root.localRotation*=Quaternion.Euler(0,0,DewSkiff.Roll(clock));
        }
        hearths.Pose(self,pose,0,clock,houseSpot,houseBeat);
        hearths.Pose(friend,together?guest:default,1,clock);
        if(dew!=null)dress.Pose(self,craft,dew);
        bool guestLow=together && !guest.hopping && (guest.mode==0 || guest.mode==3) &&
            Mathf.Abs(other.y-IslandContact.Surface(other))<.115f;
        prints.Step(dt,self,grounded&&!rest&&!Visiting&&!swimming&&!AtBellStage,friend,together,guestLow);
        var lake=meadow.pools.At(p);
        float depth=lake==null?0:Mathf.Max(0,lake.level-p.y);
        float dive=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.25f,1.85f,depth));
        float angle=Mathf.Lerp(pitch,Mathf.Clamp(pitch*.48f,-17,17),dive);
        if(ride.Seated)angle=ride.Fish?Mathf.Max(-4,angle):
            RayVoyage.ViewPitch(angle,yaw-face)-Mathf.Clamp(ride.reins.momentum.y*.32f,-6,9);
        if(deep.Active)angle=pitch;
        float reveal=DawnView(dt);
        angle=Mathf.LerpAngle(angle,18,reveal);
        var rot=Quaternion.Euler(angle,yaw,0);
        var focus=p+Vector3.up*Mathf.Lerp(ride.Seated?.91f:rest?.98f:1.54f,1.04f,dive);
        if(Visiting)focus=VisitFocus(focus);
        focus=lowView.Follow(focus,menu || journalOpen?0:dt,!deep.Active && !aloft && transfer<0 &&
            !study.Showing && !ritual.Talking && (!FlightRules.Free(rain) || motor.AirHeight(p)<FlightRules.CoastLimit));
        // Keep the nearest stop, including the old underwater multiplier.
        // Only obstruction avoidance may shorten the player-controlled boom.
        float distance=landscaping?7.35f:FlightRules.Close*(deep.Active?.9f:1);
        view.fieldOfView=62;
        distance=SkyBoom(dt,view.fieldOfView,distance);
        distance+=reveal*10.4f;
        view.fieldOfView+=reveal*4;
        var back=rot*Vector3.back;
        var look=Visiting || landscaping?Vector3.zero:ObserveNearby(focus,ref back,distance,dt);
        Vector3 eye=IslandContact.FollowPosition(focus,back,distance,dt,ref boom,ref cameraArm,focus-lastFocus);
        lastFocus=focus;
        if(lake!=null && !lake.shallow)
            eye=SpringTransit.SubmergedEye(focus,eye,lake.level-(deep.Active?.42f:0),depth);
        HandView(ref eye,ref focus,dt);
        var followEye=eye;
        focus+=look*Mathf.InverseLerp(.54f,1.89f,(eye-focus).magnitude);
        focus+=Vector3.up*(2.48f*reveal*Mathf.InverseLerp(3,10,(eye-focus).magnitude));
        FrameInk(eye,ref focus);
        if(trialStage!=null && trialStage.Scenic){
            view.fieldOfView=trialStage.Frame(view.aspect,ref eye,ref focus);
        }else if(ritual.Threshold){
            float lens=view.fieldOfView;
            RainThreshold.Frame(meadow.stories.spots[0],ritual,view.aspect,ref eye,ref focus,ref lens);
            view.fieldOfView=lens;
        }else if(ritual.AtWindow){
            float lens=view.fieldOfView;
            RainWindow.Frame(Spring(ritual.VisitIsland),p,ritual,view.aspect,ref eye,ref focus,ref lens);
            view.fieldOfView=lens;
        }else if(aloft && ritual.Talking){
            float lens=view.fieldOfView;
            RainFinale.Compose(ritual,p,view.aspect,ref eye,ref focus,ref lens);
            view.fieldOfView=lens;
        }
        if(!FolkCamera(ref eye,ref focus))StudyCamera(dt,ref eye,ref focus);
        // A portrait or detail shot can also put the lens inside the other
        // traveller's wings. Match the close view on this camera only.
        mirrors.Insert(!self.root.gameObject.activeSelf || ritual.AtWindow || ritual.Threshold ||
            trial!=null && !trial.ForestRun);
        if(Visiting)VisitCamera(ref eye,ref focus);
        if(dewOpen && dewTab==1 && OnDeck)TerraceView(ref eye,ref focus);
        view.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(focus-eye));
        WatchLens(dt);
        Shader.SetGlobalVector("_TravelerLens",eye==followEye && !study.Showing ?
            IslandContact.NearLens(p,eye):Vector4.zero);
        trialStage?.Show(view);
        view.farClipPlane=deep.Active?325:ritual.Performing && RainFinale.Overhead(ritual.PageAge)?1160*IslandRelief.Reach:1160;
        resident=current>=0 && current!=HiddenCove.Index && (grounded || p.y-meadow.chart.Floor(p,out _)<16)?current:-1;
        FlyWithAnimals(dt,together,guest);
        meadow.wake.Tick(clock,dt,p,together,other);
        forestLife.Step(dt,p,rest&&grounded&&travelSpeed<.12f,grounded&&!swimming,resident==0,other,guestLow,ambientVolume);
        meadow.Step(clock,view.transform,p,mask,resident);
        CheckMooring();
        cove.Step(clock,meadow);
        reefs.Step(clock,p,view.transform,resident,together?(Vector3?)other:null);
        if(!springMist && passage.Cover>0)springMist=view.gameObject.AddComponent<SpringMist>();
        covered=springMist && springMist.Show(passage.Cover,clock);

        if(!deep.Active || !deep.Story.Reading)narrator.CloseLetter();
        sea.SetHeight(eye.y,clock);
        sea.SetRainSky(RainFinale.Weather(ritual));
        winds.Step(clock,p,face,travelSpeed,paired,other,otherFace,paired?room.Friend.speed:0);
        memories.Step(p,clock,!Visiting && !TalkingToLocal && !ride.Active && !menu && !study.Showing && passage.Cover<.01f,view);
        meadow.stories.Step(resident,p,clock,Visiting || TalkingToLocal || menu || journalOpen || dewOpen || inventory || trial!=null?0:dt,narrator.Delivered,ritual,rain.Mask,ambientVolume);
        bool portrait=!deep.Active && !aloft && !swimming && !sailing && !ride.Active &&
            !duel.Active && !signs.hold.Held && !study.Showing && !landscaping && !FollowingAnimal &&
            !Visiting && !ritual.Performing && !ritual.Talking && trial==null && !menu && !journalOpen;
        mirrors.Compose(portrait,TalkingToLocal?villagers.Actor.Eyes:(Vector3?)null);
        mirrors.Step(resident,trialStage!=null && trialStage.WaterSet?trialStage.Pond:p,face,travelSpeed,mode,clock,dt);
        int shore=current==HiddenCove.Index && p.y<HiddenCove.Floor(p)+16?current:resident;
        RainStep(inventory || landscaping || dewOpen || Visiting || TalkingToLocal?0:dt,shore);
        DewStep(dt);
        StepSeaHarvest();
        if(!inventory)StepWash(dt);
        FinishWatch();
        int cloud=aloft && !ride.Active?CloudHavens.Nearby(p,2):-1;
        int place=WindStory.Place(shore,deep.Isle,aloft,cloud);
        var visit=new WindStory.Visit {
            place=place,detail=WindStory.Detail(place,p,meadow,deep),keepsake=memories.Narration,
            moving=ride.Seated || travelSpeed>.45f || Mathf.Abs(up)>.7f,
            rest=rest,swimming=swimming,riding=ride.Seated,together=together,seeds=Count()
        };
        narrator.Step(visit,Mathf.Min(.25f,Time.unscaledDeltaTime),Visiting || TalkingToLocal || menu || journalOpen || dewOpen || inventory || study.Showing || trial!=null,passage.Cover>.05f,quiet,RainVoice);
        neighbours.Hear(villagers,view.transform,quiet || !TownSquare || !narrator.RoomForSpeech || landscaping?0:ambientVolume);
        ListenToWorld(dt,shore,cloud,dive,together,guestLow);
    }
    bool takingPhoto;
    System.Collections.IEnumerator Photo(){
        takingPhoto=true;
        yield return new WaitForEndOfFrame();
        try{
            string folder=System.IO.Path.Combine(Application.isEditor?"Build":Application.persistentDataPath,"Photos");
            System.IO.Directory.CreateDirectory(folder);
            string path=System.IO.Path.GetFullPath(System.IO.Path.Combine(folder,"Kongling-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".png"));
            var frame=FollowingAnimal?AnimalPhoto():ScreenCapture.CaptureScreenshotAsTexture();
            try{System.IO.File.WriteAllBytes(path,frame.EncodeToPNG());}finally{Destroy(frame);}
            CloseSound(IslandSound.Fx.Shutter,.218f);
            Debug.Log("Kongling photo "+path);Say("已拍照    ·    Photos");
        }catch(Exception ex){ Debug.LogWarning(ex.Message);Say("无法保存照片，请检查磁盘空间和权限"); }
        finally{takingPhoto=false;}
    }
    void ToggleMenu(){
        menu=!menu;
        PlayUiTone(.12f,menu?1.16f:.94f);
        if(!menu)return;
        journalOpen=false;
        if(visitShore.Chapter<0)visitShore.Reset();
        localAddress="";
        try{foreach(var ip in Dns.GetHostAddresses(Dns.GetHostName()))if(BreezeRoom.Lan(ip)&&!IPAddress.IsLoopback(ip))localAddress+=ip+"  ";}catch(Exception){}
    }
    readonly CloudChart cloudChart=new CloudChart();
    void IslandMap(float alpha,ChartRect page){
        if(ReadingRim){MailChart(alpha,page);return;}
        if(ReadingField){DrawField(alpha,page);return;}
        fieldIsland=-1;
        Card(page.Box(0,0,500,468),.88f*alpha,16,UiBorderSoft,UiMistDeep);
        if(deep.Active){
            string layer=deep.GardenChart?"海庭":DeepSea.Themes[deep.Isle];
            Label(page.Box(15,7,342,32),DeepSea.Names[deep.Isle]+"   ·   "+layer+"   ·   北 ↑",17,.92f*alpha);
            if(ActionButton(page.Box(358,7,127,30),deep.GardenChart?"G   返回海图":"G   六处海庭",false,deep.GardenChart,alpha,14))
                deep.GardenChart=!deep.GardenChart;
        }else Label(page.Box(18,10,464,30),AtBellStage?"落 泉 岛   ·   雨 钟   ·   北 ↑":aloft?"云 海   ·   自 由   ·   北 ↑":"空 灵 岛   ·   北 ↑",17,.92f*alpha);
        if(RimOpen && ActionButton(page.Box(355,7,130,30),"G   远屿来信",false,MailRun,alpha,14))ChangeMailChart();
        Hairline(page.x+24,page.y+42,452);
        Vector2 Pin(Vector3 q)=>aloft?CloudChart.Pin(q,p):
            ShoreMap.Pin(q);
        void Disc(Vector2 center,float r,Color color){
            GUI.DrawTexture(page.Box(center.x-r,center.y-r,2*r,2*r),Texture2D.whiteTexture,
                ScaleMode.StretchToFill,true,0,WithAlpha(color,alpha),0,r);
        }
        if(deep.Active){
            if(deep.GardenChart){DrawSeaGardens(alpha,page);return;}
            Vector2 Mark(Vector3 point){
                var q=point-deep.Origin;
                return new Vector2(250+q.x*1.69f,234-q.z*1.69f);
            }
            Disc(Mark(deep.Origin),177,new Color(.07f,.27f,.32f,.86f));
            for(int j=0;j<=30;j++)Disc(Mark(deep.Passage(j/30f)),7,new Color(.16f,.52f,.58f));
            void Site(Vector3 where,string name,int bit,float side){
                var q=Mark(where);
                Disc(q,5,(deep.Progress&bit)!=0?new Color(1,.82f,.42f):Color.white);
                float left=side>0?q.x+8:q.x-152;
                // Keep both coloured quay pins clear of labels in the middle of the chart.
                if(q.y>=222 && q.y<=289)left=side>0?342:14;
                Label(page.Box(left,q.y-14,144,27),name+" "+Mathf.RoundToInt(DeepSea.Depth(where))+" m",14,alpha);
            }
            Site(deep.Ruin+Vector3.up*4,DeepSea.Sites[deep.Isle],1,-1);
            Site(deep.Pearl,DeepSea.Caves[deep.Isle],2,1);
            Site(deep.Passage(0),"洞口",0,1);
            Site(deep.Encounter,TideMoment.Titles[deep.Isle],0,1);
            Site(DeepSea.Arrival(deep.Isle),"入口",0,-1);
            for(int j=0;j<2;j++){
                var dock=deep.Dock(j);
                var tint=j==0?new Color(.45f,1,.82f):new Color(1,.71f,.48f);
                var pin=Mark(dock);
                Disc(pin,7,new Color(.04f,.16f,.21f));Disc(pin,4.7f,tint);
                float left=dock.x<deep.Origin.x?45:277;
                Disc(new Vector2(left,402),5,tint);
                Label(page.Box(left+8,388,171,28),deep.DockName(j)+"  "+Mathf.RoundToInt(DeepSea.Depth(dock))+" m",14,alpha);
            }
            string loot=HarvestPins(page,alpha,false);
            var pos=Mark(p);
            Disc(pos,5,new Color(1,.78f,.23f));
            Disc(pos+new Vector2(Mathf.Sin(yaw*Mathf.Deg2Rad),-Mathf.Cos(yaw*Mathf.Deg2Rad))*10,2,Color.white);
            if(paired && DeepSea.Region(other)==deep.Isle)Disc(Mark(other),4,Color.cyan);
            Hairline(page.x+24,page.y+427,452);
            LabelColored(page.Box(15,433,470,26),loot??("回响 "+deep.Count+" / 2   ·   青点 草药   ·   金环 宝箱   ·   R 返回潭口"),13,UiMuted,.9f*alpha);
            return;
        }
        void IslandNode(Place land,int id,Vector2 q,string title,float hitRadius){
            bool sel=(pinned==id) || (pinned<0 && id==current);
            var hit=page.Box(q.x-hitRadius,q.y-hitRadius,hitRadius*2,hitRadius*2);
            bool hover=hit.Contains(Event.current.mousePosition);
            shores.Draw(land,id,page.Point(q),sel || hover);
            if(rain.Open(id))FieldMap(id,alpha,page);
            if(pinned==id){
                GUI.DrawTexture(page.Box(q.x-hitRadius-2,q.y-hitRadius-2,(hitRadius+2)*2,(hitRadius+2)*2),
                    Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,WithAlpha(UiGold,.85f*alpha),1.5f,hitRadius+2);
            }
            Label(page.Box(q.x-56,q.y-24,112,26),title,16,alpha);
            LabelColored(page.Box(q.x-49,q.y+2,98,22),rain.Open(id)?IslandWoods.Themes[id]:"墨雨封岸",12,
                rain.Open(id)?UiCeladon:UiMuted,.86f*alpha);
            if(GUI.Button(hit,GUIContent.none,GUIStyle.none))SelectJournalIsland(id);
        }
        if(!aloft){
            var q=Pin(HiddenCove.Center);
            IslandNode(null,HiddenCove.Index,q,HiddenCove.Name,30);
            Disc(q,3,new Color(.42f,.74f,.78f));
        }
        for(int k=0;!aloft && k<Names.Length;k++){
            var a=meadow.chart.islands[k];Vector2 q=Pin(a.P);
            float hr=Mathf.Clamp(a.s*ShoreMap.PixelsPerMetre,24,46);
            IslandNode(a,k,q,Names[k],hr);
        }
        if(aloft){
            var start=home==HiddenCove.Index?HiddenCove.Center:meadow.chart.islands[home].P;
            cloudChart.Plot(p,start,AtBellStage,clock,caravan);
            foreach(var q in cloudChart.koi){
                Disc(q,4.2f,UiCoral);
                Disc(q,1.71f,UiIvory);
            }
            foreach(var q in cloudChart.rays)Disc(q,3.4f,new Color(.89f,.72f,.52f));
            // Leave a fine dotted guide for captions displaced by the page edge.
            foreach(var m in cloudChart.marks){
                if(m.kind==CloudChart.Kind.Home || m.label.width<=0)continue;
                Vector2 to=CloudChart.Closest(m.label,m.point)-m.point;
                float length=to.magnitude;
                for(float step=m.radius+3;step<length-3;step+=4)
                    Disc(m.point+to*(step/length),.9f,UiBorderSoft);
            }
            foreach(var m in cloudChart.marks){
                var q=m.point;
                var r=m.label;
                var box=page.Box(r.x,r.y,r.width,r.height);
                switch(m.kind){
                case CloudChart.Kind.Haven:
                    Disc(q,m.radius,new Color(.21f,.43f,.36f));
                    if(r.width>0){
                        Label(page.Box(r.x,r.y,r.width,22),CloudHavens.Names[m.index],15,alpha);
                        Label(page.Box(r.x,r.y+21,r.width,19),CloudHavens.Places[m.index].y+" m",12,alpha);
                    }
                    break;
                case CloudChart.Kind.Bell:
                    Disc(q,m.radius,rain.Healed?UiJade:UiCoral);
                    Disc(q,3,UiMistDeep);
                    if(r.width>0)Label(box,"雨钟 209 m",14,alpha);
                    break;
                case CloudChart.Kind.Garden:
                    Disc(q,m.radius,new Color(.21f,.43f,.36f));
                    Disc(q,4,Color.Lerp(SkyIslands.Accent(m.index),UiGold,.42f)*.91f);
                    if(r.width>0)Label(box,SkyIslands.Ledges[m.index].y+" m",12,alpha);
                    break;
                case CloudChart.Kind.Gate:
                    Disc(q,m.radius,UiCeladon);
                    Disc(q,3,new Color(.14f,.39f,.38f));
                    if(r.width>0)Label(box,Mathf.RoundToInt(CloudFlight.Harps[m.index].y).ToString(),12,.91f*alpha);
                    break;
                case CloudChart.Kind.Home:
                    if(r.width>0)Label(box,"R 回岛",14,alpha);
                    break;
                }
            }
        }else{
            foreach(var l in meadow.pools.all)if(!l.shallow)
                Disc(Pin(l.At(0,0)),3.05f,new Color(.42f,.74f,.78f));
        }
        if(!aloft && !MailRun && Destination(out var aim,out _)){
            var point=Pin(aim);
            Disc(point,7,new Color(.99f,.72f,.27f));
            Disc(point,4,new Color(.11f,.51f,.53f));
        }
        var marker=Pin(p);
        marker.x=Mathf.Clamp(marker.x,14,486);
        marker.y=Mathf.Clamp(marker.y,54,420);
        Vector2 heading=new Vector2(Mathf.Sin(yaw*Mathf.Deg2Rad),-Mathf.Cos(yaw*Mathf.Deg2Rad));
        for(int i=1;i<=4;i++)Disc(marker+heading*(i*3.1f),2.8f-.46f*i,new Color(1,.79f,.39f));
        Disc(marker,6,new Color(.09f,.19f,.23f));
        Disc(marker,4,new Color(1,.85f,.46f));
        Hairline(page.x+24,page.y+427,452);
        if(OnTrialShore && !ritual.Raising){WalkButton(alpha,page);return;}
        LabelColored(page.Box(18,433,464,26),
            AtBellStage?"红绳   ·   R 回岛":
            aloft && p.y>282?"青环 风弦门   ·   珊瑚点 锦鲤   ·   杏点 云鳐   ·   彩点 花庭":
            aloft?"青环 风弦门   ·   杏点 云鳐   ·   绿洲 浮岛   ·   "+(rain.Healed?"玉环":"朱环")+" 雨钟":
            "蓝点 深潭   ·   金点 你的位置   ·   点击岛屿可选作指引",13,UiMuted,.9f*alpha);
    }
    void OnGUI(){
        if(takingPhoto || meadow==null || Event.current.type==EventType.Layout)return;
        DrawGameUI();
        FocusWorld();
        CheckHudClick();
    }
    void DrawGameUI()=>DrawViewport(Screen.width,Screen.height);
    void DrawViewport(int pixelWidth,int pixelHeight){
        if(text==null)Styles();
        float scale=Mathf.Min(pixelWidth/1280f,pixelHeight/720f);
        GUI.matrix=Matrix4x4.Scale(Vector3.one*scale);
        float w=pixelWidth/scale,h=pixelHeight/scale;
        if(echoVisit==null || echoVisit.cave==null)DrawShoreUI(w,h,scale);
        EchoUI(w,h);
        if(wheel.Open)DrawWheel(w,h);
        DrawFrameRate(w,h);
    }
    void DrawShoreUI(float w,float h,float scale){
        if(skyPanel){DrawSkyPage(w,h);return;}
        if(PackShowing){DrawSatchel(w,h);return;}
        if(PackBlocking && Event.current.isMouse){Event.current.Use();return;}
        if(landscaping){DrawParcels(w,h);return;}
        if(dewOpen){DrawJournal(w,h);return;}
        if(Visiting && !menu){DrawVisit(w,h);return;}
        // Shader fallback for devices without image effects.
        if(passage.Cover>.001f && !covered)
            GUI.DrawTexture(new Rect(0,0,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,new Color(.035f,.19f,.245f,passage.Cover),0,0);
        if(!menu && study.Showing){StudyCard(w,h);return;}
        if(!menu && transfer>=0){DrawCross(w,h);return;}
        if(!menu && TalkingToLocal){DrawLocal(w,h);return;}
        if(!menu && trial!=null){DrawTrial(w,h);return;}
        if(!menu && ritual.Talking){
            if(journalAnim>.01f)DrawJournal(w,h);else DrawRitual(w,h);
            return;
        }
        if(!hidden && !menu && !journalOpen && !wheel.Open && menuAnim<.05f && journalAnim<.05f){
            if(Observe(w,h))return;
            DrawFieldHud(w,h);
            float subtitleBottom=h-76;
            if(deep.Active && !journalOpen && !duel.Active){
                var story=deep.Story;
                bool pending=!rain.Free(deep.Isle);
                string task=rain.Hint(story,deep.EchoWindow);
                bool answered=!pending && returningLight==deep.Isle && !story.Reading && !deep.Charting &&
                    (story.InReach || story.Released && story.Hint!=null);
                string hint=answered?"R  回到水面，看看岸上":pending && (story.InReach || story.Released)?task:story.Hint;
                if(hint!=null){
                    bool reading=story.Reading;
                    float height=reading?118:76;
                    subtitleBottom=h-88-height;
                    float width=answered?504:448;
                    var box=new Rect((w-width)*.5f,h-76-height,width,height);
                    Card(box,.82f,14,reading?UiBorderGold:UiBorderSoft,UiMistDeep);
                    DrawStyledText(new Rect(box.x+18,box.y+8,box.width-36,height-38),
                        reading?TideMoment.LetterText:
                        answered?"「"+RainLines.Whole[deep.Isle]+"」":
                        pending?"「"+RainLines.Stuck[deep.Isle]+"」":
                        TideMoment.Titles[deep.Isle]+"   ·   "+TideMoment.Thoughts[deep.Isle],
                        reading?prose:proseCenter,16,UiIvory,1);
                    Hairline(box.x+32,box.yMax-32,box.width-64);
                    DrawStyledText(new Rect(box.x+16,box.yMax-30,box.width-32,26),hint,text,14,UiCeladon,.95f);
                }
            }
            string spoken=narrator.Caption;
            bool showSub=spoken!=null && !journalOpen &&
                !(deep.Active && deep.Story.Reading && spoken==TideMoment.LetterText) &&
                !(deep.Active && returningLight==deep.Isle && spoken==RainLines.Whole[deep.Isle] &&
                  (deep.Story.InReach || deep.Story.Released && deep.Story.Hint!=null));
            float subTop=subtitleBottom;
            Vector3 point=default;
            float ink=0;
            bool showMemory=!duel.Active && !visitShore.Active && !journalOpen && !(deep.Active && deep.Story.InReach) &&
                memories!=null && memories.ScreenPoint(view,out point);
            if(showMemory){
                float x=point.x/scale, y=h-point.y/scale;
                float width=Mathf.Min(452,w-24),left=Mathf.Clamp(x-width*.5f,12,w-width-12);
                ink=memories.Opacity*Mathf.InverseLerp(72,130,y);
                float maxBottom=showSub?subtitleBottom-74:subtitleBottom-16;
                float boxTop=Mathf.Clamp(y-124,84,Mathf.Max(84,maxBottom-110));
                var r=new Rect(left,boxTop,width,110);
                Card(r,.84f*ink,14,new Color(1,.84f,.50f,.46f),UiMistDeep);
                DrawStyledText(new Rect(left+16,r.y+7,width-32,24),memories.Caption,textLeft,15,UiGold,.95f*ink);
                Hairline(left+16,r.y+33,width-32);
                DrawStyledText(new Rect(left+16,r.y+38,width-32,34),memories.Story,prose,15,UiIvory,ink);
                DrawStyledText(new Rect(left+16,r.y+74,width-32,30),"「"+memories.Reply+"」",prose,15,UiCeladon,ink);
                if(y>r.yMax+6 && y<r.yMax+68)
                    GUI.DrawTexture(new Rect(x-1,r.yMax+2,2,Mathf.Min(18,y-r.yMax-4)),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,
                        new Color(1,.85f,.59f,.75f*ink),0,1);
            }
            if(showSub && !(ink>.45f && spoken==memories.Narration)){
                bool inward=WindLines.IsThought(spoken);
                float width=Mathf.Clamp(MeasureWidth(spoken,text,inward?20:18)+58,260,Mathf.Min(920,w-60));
                float height=spoken.Contains("\n")?74:46;
                // Leave the feet, gold trail and the interaction timer in
                // view. On open ground the area below the journal is free.
                bool shoreCaption=!deep.Active && !aloft && !ride.Active && !swimming && !duel.Active && !showMemory;
                if(shoreCaption){
                    width=Mathf.Min(width,Mathf.Min(w*.35f,470));
                    measureContent.text=spoken;
                    proseCenter.fontSize=inward?20:18;
                    height=Mathf.Max(height,Mathf.Ceil(proseCenter.CalcHeight(measureContent,width-54))+20);
                    subTop=h-94;
                }
                var r=new Rect(shoreCaption?32:(w-width)*.5f,subTop-height,width,height);
                Card(r,.76f*narrator.Opacity,14,inward?new Color(.64f,.95f,.93f,.42f):UiBorderSoft,UiMistDeep);
                DrawStyledText(r,spoken,proseCenter,inward?20:18,inward?UiCeladon:UiIvory,narrator.Opacity);
            }
            if(Time.time-pulseTime<1.1f){
                float dt=Time.time-pulseTime;
                Vector3 pt=view.WorldToScreenPoint(p+Vector3.up);
                if(pt.z>0){
                    float r=23+133*dt;
                    GUI.DrawTexture(new Rect(pt.x/scale-r,h-pt.y/scale-r,2*r,2*r),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,new Color(1,.94f,.61f,1-dt/1.1f),2,r);
                }
            }
            if(duel.Active){
                DrawClash(w,h);
                HandBar(w,h,true);
            }else{
                DrawShore(w,h);
                if(foundAnim<=.01f && passage.Cover<.02f && !Surfacing){
                    if(HudDetails)ObservationHint(w,h);
                    if(wash.Revealed && CanSeekInk)ShowStain(w,h);
                    if(!ride.Active)HandBar(w,h,false);
                    string prompt=LocalPrompt?villagers.Prompt:RainPrompt()??(CanAnswerDoor?"E   回应门里的孩子":CanTakeName()?"E   叫自己「铃兰」":CanCallWind?"E   回答风":null);
                    if(!sailing && !VisitPrompt(w,h,prompt)){
                        if(HudDetails && string.IsNullOrEmpty(prompt))DrawControlHints(w,h);
                        else DrawFieldAction(w,h,prompt??FieldHint());
                    }
                    if(AirBook)DrawSkyGuide(w,h);
                }
            }
        }
        if(journalAnim>.01f && !menu)DrawJournal(w,h);
        if(menuAnim>.01f)DrawMenu(w,h);
    }
#if UNITY_EDITOR
    public void AuditMap(){
        if(meadow==null){
            Debug.Log("请先选择形象并进入空灵岛，再检查岛屿。");
            return;
        }
        if(room.Online)throw new InvalidOperationException("Run the check in single player.");
        var islands=meadow.chart.islands;
        int prior=resident;
        try {
            float[] old={25,18,22,18,16,19};
            if(islands.Length!=6||meadow.chart.seeds.Length!=18)throw new Exception("Map data missing");
            for(int i=0;i<6;i++){
                var a=islands[i];
                if(Mathf.Abs(a.s*a.s/(old[i]*old[i])-10*IslandRelief.Scale*IslandRelief.Scale)>.0001f)throw new Exception("Area "+i);
                for(int j=0;j<i;j++)
                    if(Vector2.Distance(new Vector2(a.x,a.z),new Vector2(islands[j].x,islands[j].z))<a.s+islands[j].s)throw new Exception("Overlap "+i);
                for(int k=0;k<3;k++){
                    var seed=meadow.chart.seeds[i*3+k].P;
                    float h=meadow.chart.Floor(seed,out int owner);
                    if(owner!=i||Mathf.Abs(seed.y-h-1.06f)>.15f)throw new Exception("Seed "+(i*3+k));
                }
                meadow.CheckDetail(i,a.P);
                meadow.CheckDetail(-1,a.P+Vector3.up*26);
            }
            for(int i=-62;i<=62;i++){
                float x=i*.1f;
                if(Mathf.Abs(islands[0].Floor(new Vector3(x,0,-13))-(1.16f+.087f*Mathf.Cos(1.1f*x)-.019f*x*x))>.09f)
                    throw new Exception("Deck contact "+x);
            }
            Debug.Log("Kongling audit passed: 6 expanded islands, 18 seeds, 125 bridge samples, detail on/off.");
        }finally{meadow.CheckDetail(prior,p);}
    }
#endif
    void OnDestroy(){
        IslandResources.Free(wheelInlay);wheelInlay=null;
        caravan?.Dispose();caravan=null;
        echoVisit?.cave?.Dispose();echoVisit=null;
        ReleaseSatchelArt();
        UnlockMouseLook();
        DisposePlots();
        EndVillageTime();
        villagers?.Dispose();
        Shader.SetGlobalVector("_TravelerLens",Vector4.zero);
        Shader.SetGlobalVector(AnimalPortrait,Vector4.zero);
        hearths?.Dispose();
        if(hearthPlate)Destroy(hearthPlate);
        DisposeDew();
        meadow?.wake.Clear();
        meadow?.sky.Dispose();
        meadow?.beacons.Dispose();
        meadow?.wild.Dispose();
        meadow?.friends.Dispose();
        StopTrial();
        if(panel)Destroy(panel);
        if(corner)Destroy(corner);
        if(chime)Destroy(chime);
        meadow?.canopy.Dispose();
        sound?.Dispose();
        rainVista?.Dispose();rainVista=null;
        rainSound?.Dispose();shadows?.Dispose();kin?.Dispose();motes?.Dispose();rainBell?.Dispose();
        meadow?.stories.threshold.Dispose();
        neighbours.Dispose();narrator?.Dispose();
        if(sea){sea.enabled=false;Destroy(sea);}
        shores.Release();memories?.Dispose();cove?.Dispose();deep.Dispose();reefs?.Dispose();winds?.Dispose();mirrors?.Dispose();forestLife?.Dispose();room.Dispose();
    }
}
