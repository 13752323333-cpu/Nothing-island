using System;
using System.Net;
using UnityEngine;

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
    float boom,travelSpeed,panorama;
    bool wide,swimming;
    readonly BreezeRoom room=new BreezeRoom();
    Vector3 p,velocity,other;
    const float HomePitch=10,HomeZoom=11.8f;
    float up,yaw,pitch=HomePitch,face,otherFace,clock,toastEnd,pulseTime=-9,zoom=HomeZoom,opening;
    int mask,home,current,resident=-1;
    bool grounded,rest,menu,quiet,hidden,paired;
    byte calls,heard;
    string address="127.0.0.1",localAddress="",toast="";
    GUIStyle text,button,field;
    Texture2D panel;
    AudioSource bell,air,bg;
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
        Application.runInBackground=true;
        Application.targetFrameRate=75;
        QualitySettings.antiAliasing=4;
        view=Camera.main;
        if(view==null){
            view=new GameObject("Breeze").AddComponent<Camera>();
            view.gameObject.tag="MainCamera";view.gameObject.AddComponent<AudioListener>();
        }
        view.clearFlags=CameraClearFlags.Skybox;view.nearClipPlane=.066f;view.farClipPlane=1160;
        view.fieldOfView=58;
        sea=view.gameObject.AddComponent<CloudSea>();sea.enabled=false;
        winds=new WindGarden();
        meadow=new Meadow();self=new Spirit(meadow);friend=new Spirit(meadow,true);
        cove=new HiddenCove(meadow.pools);
        reefs=new TideGardens(meadow);
        memories=new Keepsakes(meadow,deep);
        motor=new SpiritMotor(transform,meadow.pools);
        prints=new Footprints(meadow);
        mirrors=new IslandMirror(meadow,view,self,friend);
        friend.root.gameObject.SetActive(false);
        mask=PlayerPrefs.GetInt(SaveKey,0)&262143;
        quiet=PlayerPrefs.GetInt("isle.quiet",0)!=0;
        Sound();BeginRain();StartShores();forestLife=new QuietGrove(meadow);Return(rain.Clear?0:rain.Frontier);
#if UNITY_EDITOR
    }
    void Restore(PlayState state){
            home=rain.Open(state.home)?state.home:0;
            if(DeepSea.Region(state.position)>=0 || !ShoreVisit.Allowed(rain,meadow.chart,state.position)){Return(home);return;}
            p=motor.Reset(state.position,state.grounded);
            grounded=state.grounded;face=state.face;clock=state.clock;
            yaw=state.yaw;pitch=state.pitch;zoom=state.zoom;opening=state.opening;
            meadow.chart.Floor(p,out current);
            if(HiddenCove.Above(p))current=HiddenCove.Index;
#endif
    }
    void Sound(){
        narrator=new IslandNarrator(gameObject,true);
        bell=gameObject.AddComponent<AudioSource>();air=gameObject.AddComponent<AudioSource>();
        var rng=new System.Random(111);
        float[] a=new float[22050*5];float b=0;
        for(int i=0;i<a.Length;i++){
            b=.971f*b+.029f*((float)rng.NextDouble()*2-1);
            a[i]=b*Mathf.Sin(i*Mathf.PI/a.Length);
        }
        var wind=AudioClip.Create("Meadow air",a.Length,1,22050,false);wind.SetData(a,0);
        air.clip=wind;air.loop=true;air.Play();
        a=new float[44100];
        for(int i=0;i<a.Length;i++){
            float t=i/22050f;
            a[i]=Mathf.Min(t*72,1)*Mathf.Exp(-3.5f*t)*(.51f*Mathf.Sin(3028*t)+.13f*Mathf.Sin(8154*t)*Mathf.Exp(-5*t));
        }
        chime=AudioClip.Create("Wind bell",a.Length,1,22050,false);chime.SetData(a,0);
        var music=Resources.Load<AudioClip>("Breeze");
        if(music!=null){bg=gameObject.AddComponent<AudioSource>();bg.loop=true;bg.clip=music;bg.volume=.38f;bg.Play();}
        AudioListener.volume=quiet?0:1;
    }
    void Ring(){bell.PlayOneShot(chime,.46f);pulseTime=Time.time;}
    void Say(string s){toast=s;toastEnd=Time.time+3;}
    void Return(int i){
        if(!rain.Open(i))i=rain.Frontier;
        transfer=-1;visitShore.Reset();pinned=-1;traceReturn=false;ritual.Cancel();duel.Stop();
        deep.Close();passage.Clear();
        ride.End();haven=-1;flight.Reset();aloft=false;
        home=current=i;
        if(i==HiddenCove.Index)p=HiddenCove.Spawn;
        else p=meadow.chart.Home(i);
        p=motor.Reset(p);boom=travelSpeed=panorama=0;wide=swimming=false;
        meadow.wake.Clear();
        yaw=0;face=i==0?87:0;pitch=HomePitch;opening=i==0?1:0;zoom=HomeZoom;velocity=Vector3.zero;up=0;rest=false;grounded=true;
    }
    void Save(int next){
        if(mask==next)return;
        mask=next;PlayerPrefs.SetInt(SaveKey,mask);PlayerPrefs.Save();Ring();
        Say(mask==262143?"风已吹遍六座岛，慢慢回家吧":"拾到一颗光种    "+Count()+" / 18");
    }
    int Count(){int n=0;for(int a=mask;a>0;a>>=1)n+=a&1;return n;}
    void EnterSky(){
        if(!rain.Clear)return;
        deep.Close();passage.Clear();
        p=motor.Reset(CloudFlight.Arrival,false);
        flight.Reset();meadow.wake.Clear();
        current=resident=-1;
        opening=panorama=face=yaw=up=boom=travelSpeed=0;
        velocity=Vector3.zero;
        pitch=5;zoom=8;
        rest=grounded=swimming=wide=false;
    }
    void ReleaseRay(){
        if(ride.Seated)p+=Vector3.up*1.38f;
        ride.End();p=motor.Reset(p,false);
        grounded=swimming=rest=false;velocity=Vector3.zero;up=travelSpeed=0;
        flight.Reset();
    }
    void FollowRay(float dt){
        bool seated=ride.Seated;
        Vector3 last=p;
        if(!ride.Step(clock,dt,Rear,ref p,ref face)){
            ReleaseRay();Say("上方有遮挡，飞到开阔处再按 G");return;
        }
        travelSpeed=ride.Seated?0:Mathf.Min(56,(p-last).magnitude/Mathf.Max(.001f,dt));
        if(!seated){
            yaw=Mathf.LerpAngle(yaw,face,1-Mathf.Exp(-dt*4));
            pitch=Mathf.Lerp(pitch,12,1-Mathf.Exp(-dt*3));
            if(ride.Seated){Ring();Say("坐稳了    ·    随云鳐去看海");}
        }else yaw+=ride.Turn;
    }
    void DiveThrough(IslandPools.Pool pool){
        if(!rain.CanDive(pool.isle))return;
        shoreYaw=yaw;shorePitch=pitch;shoreFace=face;
        home=pool.isle;
        p=motor.Reset(deep.Enter(pool,p),false);
        opening=boom=panorama=face=yaw=up=travelSpeed=0;
        wide=rest=grounded=aloft=false;swimming=true;current=resident=-1;
        pitch=24;velocity=Vector3.zero;
        meadow.wake.Clear();flight.Reset();
        Say(DeepSea.Names[deep.Isle]+"    ·    "+DeepSea.Themes[deep.Isle]+"    ·    Tab 海图");
    }
    void Resurface(){
        p=motor.Reset(deep.Exit,false);current=home=deep.Isle;
        deep.Close();swimming=true;grounded=false;
        yaw=shoreYaw;pitch=shorePitch;face=shoreFace;
        velocity=Vector3.zero;boom=up=travelSpeed=0;
        meadow.wake.Clear();Say("回到"+NameOf(home)+"的潭口");
    }
    void Explore(float x,float z,bool rise,bool sink,float dt){
        if(passage.Returning || Input.GetKeyDown(KeyCode.B)){
            travelSpeed=0;
            if(passage.Ascend(true,dt))Resurface();
            return;
        }
        var move=Quaternion.Euler(pitch,yaw,0)*new Vector3(x,0,z);
        if(x*x+z*z>.01f)face=Mathf.LerpAngle(face,Mathf.Atan2(move.x,move.z)*Mathf.Rad2Deg,1-Mathf.Exp(-dt*7));
        var prior=p;
        p=DeepSea.Swim(motor,move,rise,sink,Input.GetKey(KeyCode.Q),dt,ref velocity);
        travelSpeed=(p-prior).magnitude/Mathf.Max(.001f,dt);
        // Stop below the wave trough during the short return dissolve.
        bool surface=DeepSea.Depth(p)<2.6f || DeepSea.Region(p)!=deep.Isle;
        if(passage.Ascend(surface,dt))Resurface();
    }
    bool OnFirstShore=>resident==0 && !deep.Active && !ride.Active && !swimming &&
        passage.Cover<.01f && !Input.GetKey(KeyCode.Tab);
    bool CanAnswerDoor=>narrator.ReadyToAnswer && OnFirstShore && (p-meadow.stories.spots[0]).sqrMagnitude<81;
    bool CanCallWind=>narrator.CanCall && OnFirstShore && memories.Caption==null;
    bool CanTakeName(){
        if(!narrator.CanName || !OnFirstShore || hidden || memories.Opacity>.25f)return false;
        var root=meadow.stories.LilyRoot;
        if((p-root).sqrMagnitude>25)return false;
        var flower=root+new Vector3(-.26f,.74f,-.14f);
        var at=view.WorldToViewportPoint(flower);
        return at.z>0 && at.x>.04f && at.x<.96f && at.y>.04f && at.y<.96f &&
            !Physics.Linecast(view.transform.position,flower,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore);
    }
    void Travel(float dt){
        if(transfer>=0){CrossInput(dt);return;}
        if(duel.Active){
            if(PlayClash(dt))return;
        }else{
            if(RainInput(dt) || CrossInput(dt))return;
            if(Input.GetKeyDown(KeyCode.R)){Return(aloft && HomePending?0:home);return;}
            if(Input.GetKeyDown(KeyCode.C) && !aloft){EnterSky();return;}
        }
        if(!duel.Active && Input.GetKeyDown(KeyCode.E)){
            if(deep.Active && deep.TouchStory(p)){
                if(deep.Isle==TideMoment.Shell || deep.Isle==TideMoment.Ship ||
                   deep.Isle==TideMoment.Pearl || deep.Isle==TideMoment.Whale){Ring();unchecked{calls++;}}
                TideChanged(true);
                if(deep.Story.Reading)narrator.Listen(TideMoment.LetterText);
                return;
            }
            Ring();unchecked{calls++;}
            if(CanAnswerDoor && narrator.Answer())return;
            if(CanTakeName() && narrator.TakeName())return;
            if(CanCallWind && narrator.Call())return;
            string memory=ride.Active?null:memories.Listen(p,clock);
            if(memory!=null)narrator.Listen(memory);
            if(deep.Active){
                var reply=deep.Call(p,clock);
                if(reply!=null){
                    Say(reply);
                    if(memory==null)narrator.Listen(WindStory.Detail(WindStory.Sea+deep.Isle,p,meadow,deep));
                }else if(memory==null)Say("顺着石道寻找遗迹，沿着双排灯光进入洞穴");
            }else if(swimming)reefs.Play(p,clock);
            else if(aloft && winds.havens.Play(p,clock)){
                int island=CloudHavens.Nearby(p);
                Say(CloudHavens.Names[island]+"    ·    回响");
                if(memory==null)narrator.Listen(WindLines.Shrine[island]);
            }
            else if(resident==0&&!aloft)forestLife.Listen(p,view.transform.forward);
        }
        if(!duel.Active && Input.GetKeyDown(KeyCode.F)&&grounded&&!swimming)rest=!rest;
        if(Input.GetKeyDown(KeyCode.V)){wide=!wide;opening=0;Say(wide?"远眺    ·    V 返回":"自由视角");}
        if(Input.GetMouseButton(1)||Input.GetMouseButton(0)){
            yaw+=Input.GetAxisRaw("Mouse X")*3.1f;
            pitch-=Input.GetAxisRaw("Mouse Y")*2.2f;
        }
        yaw=(yaw+Axis(KeyCode.RightArrow,KeyCode.LeftArrow)*dt*91)%360;
        pitch=Mathf.Clamp(pitch+Axis(KeyCode.DownArrow,KeyCode.UpArrow)*dt*60,deep.Active?-62:-23,deep.Active?75:61);
        zoom=Mathf.Clamp(zoom-Input.mouseScrollDelta.y*.72f,3.4f,21);
        float x=Axis(KeyCode.D,KeyCode.A),z=Axis(KeyCode.W,KeyCode.S);
        bool rise=Input.GetKey(KeyCode.Space);
        bool sink=passage.CanSink(Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift));
        if(deep.Active){Explore(x,z,rise,sink,dt);return;}
        bool mount=!duel.Active && Input.GetKeyDown(KeyCode.G);
        if(ride.Active && (mount||Input.GetKeyDown(KeyCode.Space)||Input.GetKeyDown(KeyCode.LeftShift)||Input.GetKeyDown(KeyCode.RightShift))){
            ReleaseRay();Say("已离开云鳐    ·    自由飞行");
        }else if(aloft && mount){
            ride.Start(clock,p);rest=grounded=swimming=wide=false;
            current=resident=haven=-1;velocity=Vector3.zero;up=opening=0;flight.Reset();
            Say("正飞向云鳐    ·    G 取消");
        }
        if(ride.Active){FollowRay(dt);return;}
        Vector3 move=Quaternion.Euler(0,yaw,0)*Vector3.ClampMagnitude(new Vector3(x,0,z),1);
        if(move.sqrMagnitude>.01f || rise)rest=false;
        if(move.sqrMagnitude>.01f||rise||rest||Input.GetMouseButton(0)||Input.GetMouseButton(1)||
            Input.mouseScrollDelta.y!=0||yaw!=0||pitch!=HomePitch||opening<1)
            opening=Mathf.MoveTowards(opening,0,dt*1.08f);
        float floor=HiddenCove.Above(p)?HiddenCove.Floor(p):meadow.chart.Floor(p,out _);
        float speed=grounded?6.1f:Mathf.Lerp(11.4f,22,Mathf.InverseLerp(4,14,p.y-floor));
        if(swimming)speed=5.25f;
        else if(!grounded)speed=Mathf.Lerp(speed,31,Mathf.InverseLerp(25,90,p.y));
        if(!grounded)speed=CloudFlight.TargetSpeed(speed,p.y,Input.GetKey(KeyCode.Q),flight.boost);
        if(aloft && CloudHavens.Nearby(p,13)>=0 && (sink||grounded||!Input.GetKey(KeyCode.Q))){
            speed=Mathf.Min(speed,grounded?6.1f:12);
            velocity=Vector3.MoveTowards(velocity,move*speed,dt*86);
        }
        flight.Steer(ref velocity,move,speed,p.y,swimming?34:grounded?29:17,dt);
        if(move.sqrMagnitude>.01f)face=Mathf.LerpAngle(face,Mathf.Atan2(move.x,move.z)*Mathf.Rad2Deg,1-Mathf.Exp(-dt*12))%360;
        var prior=p;
        p=motor.Move(velocity,dt,rise,sink,ref grounded,ref up);
        RespectCoast(prior);
        if(flight.Cross(prior,p,dt)){Ring();Say("风弦共鸣    ·    顺风加速");}
        var folded=CloudFlight.Fold(p);
        if(folded!=p){
            prior+=folded-p;
            p=motor.Reset(folded,false);
            meadow.wake.Clear();
        }
        if(!aloft && p.y>=137){
            aloft=true;Say("风眠云海    ·    自由    ·    按住 Q 乘风");
        }else if(aloft && p.y<105)aloft=false;
        var pool=meadow.pools.At(p);
        bool dipped=pool!=null && p.y<pool.level+.13f;
        bool sealedPool=pool!=null && !pool.shallow && !rain.CanDive(pool.isle);
        if(dipped && !swimming && !pool.shallow)
            Say(sealedPool?"潭口还缠着墨丝，跟着金光净化岸上的九处逆雨":reefs.Caption(p)+"    ·    按住 Shift 下潜");
        swimming=dipped;
        if(passage.Descend(pool,p,!duel.Active&&!sealedPool&&sink&&!rise,dt)){DiveThrough(pool);return;}
        if(swimming)rest=false;
        meadow.chart.Floor(p,out current);
        if(HiddenCove.Above(p))current=HiddenCove.Index;
        // Animate actual movement so pressing into a wall never looks like flight.
        var travelled=p-prior;travelled.y=0;
        travelSpeed=Mathf.Min(velocity.magnitude,travelled.magnitude/Mathf.Max(.001f,dt));
        int landed=grounded && aloft?CloudHavens.Nearby(p):-1;
        if(landed>=0 && landed!=haven){Ring();Say(CloudHavens.Names[landed]+"    ·    在地标旁按 E 摇铃");}
        haven=landed;
        if(aloft)current=-1;
        else if(grounded||swimming){
            if(home!=current&&current>=0){home=current;Say(NameOf(current)+"    ·    "+IslandWoods.Themes[current]);Ring();}
        }
        if(meadow.chart.NeedsRescue(p)){Return(home);Say("风送你回到了"+NameOf(home));}
        for(int k=0;k<meadow.chart.seeds.Length;k++){
            if((mask&(1<<k))==0 && (p+Vector3.up-meadow.chart.seeds[k].P).sqrMagnitude<2.65f)Save(mask|(1<<k));
        }
    }
    int Axis(KeyCode a,KeyCode b)=>(Input.GetKey(a)?1:0)-(Input.GetKey(b)?1:0);
#if UNITY_EDITOR
    // Script recompilation keeps scene objects, but discards plain C# objects
    // such as the chart and prop pools. Rebuild the generated runtime only.
    sealed class PlayState {
        public Vector3 position;
        public int home;
        public float yaw,pitch,zoom,opening,face,clock;
        public bool grounded;
    }
    void RecoverPlay(){
        enabled=false;
        var scene=gameObject.scene;
        if(scene.path!="Assets/Scenes/Meadow.unity" || scene.buildIndex<0 ||
            UnityEngine.SceneManagement.SceneManager.sceneCount!=1)return;
        var snapshot=new PlayState{position=p,home=home,yaw=yaw,pitch=pitch,zoom=zoom,
            opening=opening,face=face,clock=clock,grounded=grounded};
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
        float dt=Mathf.Min(Time.deltaTime,.06f);
        clock+=dt;
        if(Input.GetKeyDown(KeyCode.Escape))ToggleMenu();
        if(!menu){
            if(Input.GetKeyDown(KeyCode.H))hidden=!hidden;
            if(!takingPhoto&&Input.GetKeyDown(KeyCode.F8))StartCoroutine(Photo());
            Travel(dt);
        }else if(ride.Active)FollowRay(dt);
        int mode=ride.Seated?RayVoyage.FirstMode+ride.Index:rest?2:!grounded?1:opening>.35f||Time.time-pulseTime<1?3:0;
        room.Tick(new BreezeRoom.Pose{x=p.x,y=p.y,z=p.z,yaw=face,speed=travelSpeed,
            time=clock,seeds=mask,mode=(byte)mode,call=calls},Time.realtimeSinceStartupAsDouble);
        var guest=room.Friend;
        bool together=room.Paired && DeepSea.Region(new Vector3(guest.x,guest.y,guest.z))==deep.Isle;
        friend.root.gameObject.SetActive(together);
        if(room.Paired){
            var v=room.Friend;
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
            if(together && v.mode>=RayVoyage.FirstMode)RayVoyage.Sit(friend,v.mode-RayVoyage.FirstMode,room.Host,clock,other);
            else if(together)friend.Put(other,otherFace,v.speed,v.mode,clock,IslandContact.Surface(other));
            Save(mask|v.seeds);
            if(paired&&heard!=v.call){Ring();Say("旅伴在向你问好");}
            if(!paired)Say("有一位旅伴来到了岛上");
            heard=v.call;
        }
        paired=room.Paired;
        if(ride.Seated)RayVoyage.Sit(self,ride.Index,Rear,clock,p);
        else if(ritual.Performing){
            float shot=ritual.PageAge;
            self.Put(p,face+RainFinale.Turn(shot),0,1,clock,IslandContact.Surface(p),shot,rain.Ending==2);
        }else self.Put(p,face,travelSpeed,mode,clock,IslandContact.Surface(p));
        self.root.localRotation*=Quaternion.Euler(0,0,flight.bank);
        prints.Step(dt,self,grounded&&!rest&&!swimming,friend,paired,paired&&room.Friend.mode==0);
        var lake=meadow.pools.At(p);
        float depth=lake==null?0:Mathf.Max(0,lake.level-p.y);
        float dive=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.25f,1.85f,depth));
        float high=Mathf.SmoothStep(0,1,Mathf.InverseLerp(11,76,p.y));
        panorama=Mathf.MoveTowards(panorama,wide?1:0,dt*1.24f);
        float vista=Mathf.SmoothStep(0,1,panorama)*(1-dive);
        float sky=CloudFlight.Sky(p.y);
        float angle=Mathf.Lerp(Mathf.Clamp(pitch+high*11*(1-sky)+vista*16,-23,73),Mathf.Clamp(pitch*.48f,-17,17),dive);
        if(ride.Seated)angle=RayVoyage.ViewPitch(angle,yaw-face);
        if(deep.Active)angle=pitch;
        float intro=Mathf.SmoothStep(0,1,opening);
        angle=Mathf.Lerp(angle,0,intro);
        var rot=Quaternion.Euler(angle,yaw,0);
        var focus=p+Vector3.up*Mathf.Lerp(ride.Seated?.91f:rest?.98f:1.54f,1.04f,dive);
        focus=Vector3.Lerp(focus,new Vector3(0,2.79f,-13),intro);
        float distance=Mathf.Lerp(zoom+(grounded?0:1.47f)+high*6.5f*(1-sky)+vista*(17+high*42),Mathf.Min(zoom,5.2f),dive);
        distance=Mathf.Lerp(distance,10.25f,intro);
        if(ride.Seated)distance+=wide?4:1;
        if(deep.Active)distance=zoom*.9f+vista*9;
        view.fieldOfView=Mathf.Lerp(62,58,intro)+high*5+vista*9+dive*5+sky*Mathf.InverseLerp(31,72,travelSpeed)*12;
        view.fieldOfView+=Breath*7;
        var back=rot*Vector3.back;
        Vector3 eye=IslandContact.CameraPosition(focus,back,distance,dt,ref boom);
        if(lake!=null && !lake.shallow)
            eye=SpringTransit.SubmergedEye(focus,eye,lake.level-(deep.Active?.42f:0),depth);
        if(ritual.Performing){
            float lens=view.fieldOfView;
            RainFinale.Frame(ritual.PageAge,p,view.aspect,ref eye,ref focus,ref lens);
            view.fieldOfView=lens;
        }
        view.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(focus-eye));
        view.farClipPlane=deep.Active?325:1160;
        resident=current>=0 && current!=HiddenCove.Index && (grounded || p.y-meadow.chart.Floor(p,out _)<16)?current:-1;
        meadow.wake.Tick(clock,dt,p,paired,other);
        forestLife.Step(dt,p,rest&&grounded&&travelSpeed<.12f,grounded&&!swimming,resident==0);
        meadow.Step(clock,view.transform,p,mask,resident);
        cove.Step(clock);
        reefs.Step(clock,p,view.transform,resident);
        if(!springMist && passage.Cover>0)springMist=view.gameObject.AddComponent<SpringMist>();
        covered=springMist && springMist.Show(passage.Cover,clock);
        deep.Step(clock,p);
        if(!deep.Active || !deep.Story.Reading)narrator.CloseLetter();
        sea.SetHeight(eye.y,clock);
        sea.SetRainSky(RainFinale.Weather(ritual));
        winds.Step(clock,p,face,travelSpeed,paired,other,otherFace,paired?room.Friend.speed:0);
        memories.Step(p,clock,!ride.Active && !menu && passage.Cover<.01f,view);
        meadow.stories.Step(resident,p,clock,menu?0:dt,narrator.Delivered);
        mirrors.Step(resident,p,face,travelSpeed,mode,clock,dt);
        int shore=current==HiddenCove.Index && p.y<HiddenCove.Floor(p)+16?current:resident;
        RainStep(dt,shore);
        int cloud=aloft && !ride.Active?CloudHavens.Nearby(p,2):-1;
        int place=WindStory.Place(shore,deep.Isle,aloft,cloud);
        var visit=new WindStory.Visit {
            place=place,detail=WindStory.Detail(place,p,meadow,deep),keepsake=memories.Narration,
            moving=ride.Seated || travelSpeed>.45f || Mathf.Abs(up)>.7f,
            rest=rest,swimming=swimming,riding=ride.Seated,together=together,seeds=Count()
        };
        narrator.Step(visit,Mathf.Min(.25f,Time.unscaledDeltaTime),menu || Input.GetKey(KeyCode.Tab),passage.Cover>.05f,quiet,RainVoice);
        float hush=RainFinale.Hush(ritual);
        air.volume=(swimming?.064f:grounded?.116f:.32f)*(1-.84f*forestLife.Calm)*narrator.Mix*(1-.99f*hush);
        if(bg)bg.volume=.38f*(1-.43f*forestLife.Calm)*narrator.Mix*(1-hush);
    }
    bool takingPhoto;
    System.Collections.IEnumerator Photo(){
        takingPhoto=true;
        yield return new WaitForEndOfFrame();
        try{
            string folder=System.IO.Path.Combine(Application.isEditor?"Build":Application.persistentDataPath,"Photos");
            System.IO.Directory.CreateDirectory(folder);
            string path=System.IO.Path.GetFullPath(System.IO.Path.Combine(folder,"Kongling-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".png"));
            var frame=ScreenCapture.CaptureScreenshotAsTexture();
            try{System.IO.File.WriteAllBytes(path,frame.EncodeToPNG());}finally{Destroy(frame);}
            Debug.Log("Kongling photo "+path);Say("已拍照    ·    Photos");
        }catch(Exception ex){ Debug.LogWarning(ex.Message);Say("无法保存照片，请检查磁盘空间和权限"); }
        finally{takingPhoto=false;}
    }
    void ToggleMenu(){
        menu=!menu;
        if(!menu)return;
        if(visitShore.Chapter<0)visitShore.Reset();
        localAddress="";
        try{foreach(var ip in Dns.GetHostAddresses(Dns.GetHostName()))if(BreezeRoom.Lan(ip)&&!IPAddress.IsLoopback(ip))localAddress+=ip+"  ";}catch(Exception){}
    }
    void Styles(){
        Font font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Microsoft YaHei","SimHei","PingFang SC","Noto Sans CJK SC","Arial"},36);
        text=new GUIStyle(GUI.skin.label){font=font,alignment=TextAnchor.MiddleCenter};
        button=new GUIStyle(GUI.skin.button){font=font,fontSize=17,alignment=TextAnchor.MiddleCenter};
        field=new GUIStyle(GUI.skin.textField){font=font,fontSize=17,alignment=TextAnchor.MiddleCenter};
        panel=new Texture2D(49,49,TextureFormat.RGBA32,false);
        for(int x=0;x<49;x++)for(int y=0;y<49;y++)
            panel.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(24.5f-Vector2.Distance(new Vector2(x,y),new Vector2(24,24)))));
        panel.Apply();
        var pattern=new GUIStyleState{background=panel,textColor=Color.white};
        button.normal=button.hover=button.active=pattern;
        button.border=new RectOffset(22,22,22,22);button.padding=new RectOffset(4,4,3,3);
    }
    void Box(Rect r,float opacity=.62f){
        GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,new Color(.053f,.162f,.219f,opacity),0,Mathf.Min(21,r.height*.5f));
    }
    void Label(Rect r,string s,int size=17,float alpha=1,bool inward=false){
        text.fontSize=size;
        text.normal.textColor=new Color(.05f,.11f,.16f,alpha*.41f);
        GUI.Label(new Rect(r.x,r.y+1,r.width,r.height),s,text);
        text.normal.textColor=inward?new Color(.81f,1,.975f,alpha):new Color(1,.991f,.925f,alpha);
        GUI.Label(r,s,text);
    }
    bool Action(Rect r,string s){
        GUI.backgroundColor=r.Contains(Event.current.mousePosition)?new Color(.89f,.58f,.31f):new Color(.18f,.49f,.53f);
        bool hit=GUI.Button(r,s,button);GUI.backgroundColor=Color.white;return hit;
    }
    void IslandMap(float w,float h){
        // North-up and to scale. The chart is only visible while Tab is held.
        float factor=Mathf.Min(1,(h-178)/465);
        if(factor<.4f)return;
        Matrix4x4 previous=GUI.matrix;
        GUI.matrix=previous*Matrix4x4.TRS(new Vector3((w-500*factor)*.5f,(h-462*factor)*.5f-12,0),
            Quaternion.identity,new Vector3(factor,factor,1));
        Box(new Rect(0,0,500,462),.84f);
        Label(new Rect(18,10,464,32),aloft?"云 海     ·     自 由     ·     北 ↑":deep.Active?DeepSea.Names[deep.Isle]+"    ·    "+DeepSea.Themes[deep.Isle]+"    ·    北 ↑":"空 灵 岛     ·     北 ↑",17,.88f);
        Vector2 Pin(Vector3 q)=>aloft?new Vector2(250+(q.x-p.x)*.56f,233-(q.z-p.z)*.56f):
            ShoreMap.Pin(q);
        void Disc(Vector2 center,float r,Color color){
            GUI.DrawTexture(new Rect(center.x-r,center.y-r,2*r,2*r),Texture2D.whiteTexture,
                ScaleMode.StretchToFill,true,0,color,0,r);
        }
        if(deep.Active){
            Vector2 Mark(Vector3 point){
                var q=point-deep.Origin;
                return new Vector2(250+q.x*1.69f,232-q.z*1.69f);
            }
            Disc(Mark(deep.Origin),179,new Color(.07f,.27f,.32f,.86f));
            for(int j=0;j<=30;j++)Disc(Mark(deep.Passage(j/30f)),7,new Color(.16f,.52f,.58f));
            void Site(Vector3 where,string name,int bit,float side){
                var q=Mark(where);
                Disc(q,5,(deep.Progress&bit)!=0?new Color(1,.82f,.42f):Color.white);
                float left=side>0?q.x+8:q.x-152;
                // Keep both coloured quay pins clear of labels in the middle of the chart.
                if(q.y>=222 && q.y<=289)left=side>0?342:14;
                Label(new Rect(left,q.y-14,144,27),name+" "+Mathf.RoundToInt(DeepSea.Depth(where))+" m",15);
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
                Disc(new Vector2(left,398),5,tint);
                Label(new Rect(left+8,384,171,28),deep.DockName(j)+"  "+Mathf.RoundToInt(DeepSea.Depth(dock))+" m",15);
            }
            var pos=Mark(p);
            Disc(pos,5,new Color(1,.78f,.23f));
            Disc(pos+new Vector2(Mathf.Sin(yaw*Mathf.Deg2Rad),-Mathf.Cos(yaw*Mathf.Deg2Rad))*10,2,Color.white);
            if(paired && DeepSea.Region(other)==deep.Isle)Disc(Mark(other),4,Color.cyan);
            Label(new Rect(15,425,470,29),"回响 "+deep.Count+" / 2      青线 洞道      数字 水深      B 返回潭口",15);
            GUI.matrix=previous;return;
        }
        if(!aloft){
            var q=Pin(HiddenCove.Center);
            shores.Draw(null,HiddenCove.Index,q,current==HiddenCove.Index);
            Label(new Rect(q.x-56,q.y-25,112,27),HiddenCove.Name,17);
            Label(new Rect(q.x-49,q.y+3,98,24),rain.Open(HiddenCove.Index)?IslandWoods.Themes[HiddenCove.Index]:"墨雨封岸",13,.85f);
            Disc(q,3,new Color(.3f,.96f,1));
        }
        for(int k=0;!aloft && k<Names.Length;k++){
            var a=meadow.chart.islands[k];Vector2 q=Pin(a.P);
            shores.Draw(a,k,q,k==current);
            Label(new Rect(q.x-56,q.y-24,112,27),Names[k],17);
            Label(new Rect(q.x-49,q.y+3,98,24),rain.Open(k)?IslandWoods.Themes[k]:"墨雨封岸",13,.85f);
        }
        if(aloft){
            // The six islands are fixed in the world. Follow the local wind
            // cell at altitude, including when the home island leaves the map.
            var direction=Pin(home==HiddenCove.Index?HiddenCove.Center:meadow.chart.islands[home].P)-Pin(p);
            float edge=Mathf.Max(Mathf.Abs(direction.x)/206,Mathf.Abs(direction.y)/168);
            if(edge>.83f){
                var q=Pin(p)+direction/edge;
                Label(new Rect(q.x-41,q.y-12,82,24),"R 回岛",14);
            }
            for(int i=0;i<CloudFlight.Harps.Length;i++){
                var q=Pin(CloudFlight.Nearest(CloudFlight.Harps[i],p));
                if(q.x>7 && q.x<493 && q.y>45 && q.y<420){
                    Disc(q,5,new Color(.8f,.98f,1));Disc(q,3,new Color(.21f,.5f,.66f));
                    Label(new Rect(q.x-19,q.y+3,38,19),Mathf.RoundToInt(CloudFlight.Harps[i].y).ToString(),12,.91f);
                }
            }
        }
        if(aloft){
            for(int i=0;i<CloudHavens.Names.Length;i++){
                Vector2 q=Pin(CloudHavens.Center(i,p));
                if(q.y<54 || q.y>409)continue;
                Disc(q,CloudHavens.Radius[i]*.56f,new Color(.23f,.51f,.44f));
                Label(new Rect(q.x-54,q.y-21,108,24),CloudHavens.Names[i],15);
                Label(new Rect(q.x-35,q.y,70,21),CloudHavens.Places[i].y+" m",12);
            }
            for(int i=0;i<RayVoyage.Count;i++){
                var q=Pin(RayVoyage.Sample(i,clock,p).center);
                if(q.y>46&&q.y<420)Disc(q,3.4f,new Color(1,.93f,.83f));
            }
        }else foreach(var l in meadow.pools.all)if(!l.shallow)
            Disc(Pin(l.At(0,0)),3.05f,new Color(.3f,.96f,1));
        if(aloft){
            var beacon=Pin(RainRitual.Start(p));
            if(beacon.x>35 && beacon.x<465 && beacon.y>60 && beacon.y<390){
                Disc(beacon,7,rain.Healed?new Color(.51f,1,.91f):new Color(1,.46f,.32f));
                Disc(beacon,3,Color.white);
                Label(new Rect(beacon.x-48,beacon.y+6,96,24),"雨钟 209 m",14);
            }
        }else if(Destination(out var aim,out _)){
            var point=Pin(aim);
            Disc(point,7,new Color(.99f,.72f,.27f));
            Disc(point,4,new Color(.11f,.51f,.53f));
        }
        var marker=Pin(p);
        marker.x=Mathf.Clamp(marker.x,12,488);
        marker.y=Mathf.Clamp(marker.y,52,420);
        Vector2 heading=new Vector2(Mathf.Sin(yaw*Mathf.Deg2Rad),-Mathf.Cos(yaw*Mathf.Deg2Rad));
        for(int i=1;i<=4;i++)Disc(marker+heading*(i*3.1f),2.8f-.46f*i,new Color(1,.79f,.39f));
        Disc(marker,6,new Color(.09f,.19f,.23f));
        Disc(marker,4,new Color(1,.85f,.46f));
        Label(new Rect(20,427,460,24),aloft?"青环 风弦门    ·    白点 云鳐    ·    绿洲 浮岛    ·    R 回岛":"蓝点 深潭    ·    金点 你的位置和朝向    ·    松开 Tab 收起",14,.82f);
        GUI.matrix=previous;
    }
    void OnGUI(){
        if(takingPhoto || meadow==null)return;
        if(text==null)Styles();
        float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
        GUI.matrix=Matrix4x4.Scale(Vector3.one*scale);
        float w=Screen.width/scale,h=Screen.height/scale;
        // Shader fallback for devices without image effects.
        if(passage.Cover>.001f && !covered)
            GUI.DrawTexture(new Rect(0,0,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,new Color(.035f,.19f,.245f,passage.Cover),0,0);
        if(!menu && transfer>=0){DrawCross(w,h);return;}
        if(!menu && ritual.Talking){
            if(Input.GetKey(KeyCode.Tab))DrawJournal(w,h);else DrawRitual(w,h);
            return;
        }
        if(!hidden&&!menu){
            Box(new Rect(30,28,233,54));Label(new Rect(31,28,132,54),deep.Active?DeepSea.Names[deep.Isle]:aloft?(haven>=0?CloudHavens.Names[haven]:"风眠云海"):current<0?"云海":NameOf(current),23);
            Label(new Rect(160,28,96,54),deep.Active?Mathf.RoundToInt(DeepSea.Depth(p))+" m":aloft?Mathf.RoundToInt(p.y)+" m":Count()+"  /  18",18);
            Box(new Rect(w-240,28,210,48));Label(new Rect(w-240,28,210,48),room.Status+"    ·    Esc 菜单",16);
            if(aloft||deep.Active||current>=0){
                Box(new Rect(40,85,82,29),.54f);
                Label(new Rect(40,85,82,29),aloft?(haven>=0?CloudHavens.Themes[haven]:"自 由"):deep.Active?DeepSea.Themes[deep.Isle]:IslandWoods.Themes[current],15);
            }
            float subtitleBottom=h-88;
            if(deep.Active&&!Input.GetKey(KeyCode.Tab)){
                var story=deep.Story;
                bool pending=!rain.Free(deep.Isle);
                string task=rain.Hint(story,deep.EchoWindow);
                bool leaving=deep.Isle==TideMoment.Pearl && rain.Promise ||
                             deep.Isle==TideMoment.Ship && rain.Lit;
                string hint=pending && (story.InReach || leaving || story.Released)?task:story.Hint;
                if(hint!=null){
                    bool reading=story.Reading;
                    float height=reading?112:72;
                    subtitleBottom=h-99-height;
                    Box(new Rect(w/2-200,h-89-height,400,height),.74f);
                    Label(new Rect(w/2-196,h-88-height,392,height-34),reading?TideMoment.LetterText:
                        pending?"「"+RainLines.Stuck[deep.Isle]+"」":
                        TideMoment.Titles[deep.Isle]+"    ·    "+TideMoment.Thoughts[deep.Isle],17);
                    Label(new Rect(w/2-196,h-126,392,31),hint,15,.91f);
                }
            }
            Vector3 point=default;
            float ink=0;
            bool showMemory=!duel.Active && !visitShore.Active && !Input.GetKey(KeyCode.Tab) && !(deep.Active && deep.Story.InReach) &&
                memories!=null && memories.ScreenPoint(view,out point);
            if(showMemory){
                float x=point.x/scale, y=h-point.y/scale;
                float width=Mathf.Min(464,w-20),left=Mathf.Clamp(x-width/2,10,w-width-10);
                ink=memories.Opacity*Mathf.InverseLerp(84,144,y);
                var r=new Rect(left,y-121,width,107);
                Box(r,.78f*ink);
                Label(new Rect(left,r.y+4,width,30),memories.Caption,16,.85f*ink);
                Label(new Rect(left,r.y+34,width,30),memories.Story,17,ink);
                Label(new Rect(left,r.y+64,width,34),"「"+memories.Reply+"」",18,ink);
                GUI.DrawTexture(new Rect(x-1,y-14,2,11),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,
                    new Color(1,.85f,.59f,.8f*ink),0,1);
            }
            string spoken=narrator.Caption;
            if(spoken!=null && !Input.GetKey(KeyCode.Tab) && !(ink>.45f && spoken==memories.Narration) &&
                !(deep.Active && deep.Story.Reading && spoken==TideMoment.LetterText)){
                bool inward=WindLines.IsThought(spoken);
                float width=Mathf.Clamp(spoken.Length*(inward?22:20)+66,280,986);
                float height=spoken.Contains("\n")?78:50;
                var r=new Rect((w-width)*.5f,subtitleBottom-height,width,height);
                Box(r,.68f*narrator.Opacity);
                Label(r,spoken,inward?21:19,narrator.Opacity,inward);
            }
            if(Time.time<toastEnd){Box(new Rect(w/2-184,107,368,45));Label(new Rect(w/2-184,107,368,45),toast);}
            if(Time.time-pulseTime<1.1f){
                float dt=Time.time-pulseTime;
                Vector3 pt=view.WorldToScreenPoint(p+Vector3.up);
                float r=23+133*dt;
                GUI.DrawTexture(new Rect(pt.x/scale-r,h-pt.y/scale-r,2*r,2*r),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,new Color(1,.94f,.61f,1-dt/1.1f),2,r);
            }
            if(Input.GetKey(KeyCode.Tab)){DrawJournal(w,h);return;}
            if(duel.Active){DrawClash(w,h);return;}
            DrawRain(w,h);DrawShore();
            string prompt=RainPrompt()??(CanAnswerDoor?"E    回应门里的孩子":CanTakeName()?"E    叫自己「铃兰」":CanCallWind?"E    试着回答峰":null);
            if(prompt!=null){
                float width=Mathf.Clamp(prompt.Length*18+42,274,750);
                var bar=new Rect((w-width)*.5f,h-73,width,45);
                Box(bar,.72f);Label(bar,prompt,18);
            }else if(Time.timeSinceLevelLoad<32||aloft||rest||swimming||Input.GetKey(KeyCode.Tab)){
                Box(new Rect(w/2-400,h-73,800,45),.51f);
                Label(new Rect(w/2-400,h-73,800,45),rest?"F  起身      ·      E  摇铃      ·      H  隐藏界面":
                ride.Active?(ride.Seated?"随云鳐遨游     鼠标  环视     G  离开     空格  飞起     Shift  下降     R  回岛":"正在靠近云鳐     G  取消     R  回岛"):
                haven>=0?"WASD  漫游     E  地标共鸣     F  坐下     空格  飞起     G  骑云鳐     Tab  岛图":
                aloft?"WASD  飞行     Q  乘风     G  骑云鳐     空格  上升     Shift  降落     Tab  岛图     R  回岛":
                deep.Active?(deep.Nearby(p)??DeepSea.Themes[deep.Isle])+"    Q 加速    Shift 下潜    空格 上浮"+(deep.Story.InReach?"":"    E 共鸣")+"    Tab 海图    B 返回":
                swimming?reefs.Caption(p)+(meadow.pools.At(p)?.shallow==false?(rain.CanDive(meadow.pools.At(p).isle)?"     长按 Shift 进深海    空格 上浮    E 摇铃":"    岸上净化后可下潜    空格 上浮"):"    浅水    空格 飞起    E 摇铃"):
                rain.Clear?"WASD  移动      鼠标  环视      空格  飞起      Shift  下降      C  云海      V  远眺      E  回应      F  坐下      R  回岛":"WASD 移动    空格 飞起    Shift 下降    E 互动    Tab 手记    J 光路    C 随风    R 回岛",16);
            }
        }
        if(!menu)return;
        Box(new Rect(0,0,w,h),.28f);
        float a=w*.5f-280,b=h*.5f-276;
        Box(new Rect(a,b,560,552),.94f);
        Label(new Rect(a,b+22,560,48),"空  灵  岛",34);
        Label(new Rect(a,b+75,560,30),room.Status+"   ·   已收集 "+Count()+" 颗光种",17);
        Label(new Rect(a,b+122,560,31),"双人同行  /  同一局域网    ·    共同点亮光种",17);
        if(!room.Online){
            if(Action(new Rect(a+55,b+168,450,44),"创建双人房间"))room.Open(null,Time.realtimeSinceStartupAsDouble);
            address=GUI.TextField(new Rect(a+55,b+224,244,42),address,15,field);
            if(Action(new Rect(a+307,b+224,198,42),"加入房主 IP"))room.Open(address,Time.realtimeSinceStartupAsDouble);
        }else{
            Label(new Rect(a+12,b+161,536,52),room.Host?"本机地址  "+localAddress:"房主地址  "+address,16);
            if(Action(new Rect(a+55,b+224,450,42),"离开房间，回到单机"))room.Dispose();
        }
        Label(new Rect(a,b+286,560,28),"方向键或拖动鼠标环视    ·    滚轮调整距离",16);
        Label(new Rect(a,b+316,560,28),"空格上升    Shift 下降    C 云海    Q 乘风    G 骑云鳐",16);
        Label(new Rect(a,b+346,560,28),"Tab  岛图      H  隐藏界面      F8  拍照      R  回岛",16);
        if(Action(new Rect(a+55,b+400,134,45),quiet?"开启声音":"关闭声音")){
            quiet=!quiet;AudioListener.volume=quiet?0:1;PlayerPrefs.SetInt("isle.quiet",quiet?1:0);PlayerPrefs.Save();
        }
        if(Action(new Rect(a+199,b+400,162,45),narrator.Setting))narrator.Cycle();
        if(Action(new Rect(a+371,b+400,134,45),"回到雾杉岛")){Return(0);menu=false;}
        if(Action(new Rect(a+55,b+461,450,51),"继续漫游"))menu=false;
    }
#if UNITY_EDITOR
    public void AuditMap(){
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
        rainSound?.Dispose();shadows?.Dispose();kin?.Dispose();motes?.Dispose();rainBell?.Dispose();
        narrator?.Dispose();
        if(sea){sea.enabled=false;Destroy(sea);}
        shores.Release();memories?.Dispose();cove?.Dispose();deep.Dispose();reefs?.Dispose();winds?.Dispose();mirrors?.Dispose();forestLife?.Dispose();room.Dispose();
    }
}
