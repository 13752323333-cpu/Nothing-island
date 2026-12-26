using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class IslandGame {
    DewLedger dew;
    DewCraft craft;
    DewPortrait fitting;
    DewDress dress;
    bool dewOpen,sailing,leftSkiff;
    int tracking {get=>dew==null?-1:dew.follow-1;set=>dew.follow=value+1;}
    int petId=-1,vistaId=-1,returnedTo=-1;
    float holdDew,patAge,petHeight,skiffAngle;
    Transform buddy,friendStar,vista,droplet,beacon,keepsake,skiff,lamp,visitor,nest;
    bool FreeToVisit=>CanForage && craft.terrace && FlightRules.Free(rain);
    bool CanForage=>dew!=null && !menu && !journalOpen && CanOpenJournal &&
        !duel.Active && !ritual.Talking && !ritual.Raising && !study.Showing && !ride.Active &&
        !visitShore.Active && passage.Cover<.01f && !Surfacing && !takingPhoto;
    bool OnDeck=>craft!=null && craft.terrace && Abs(p.y-craft.Home.y)<3.6f &&
        Abs(p.x-craft.Home.x)<7 && Abs(p.z-craft.Home.z)<6.5f;
    void BeginHerbs(){
        dew=DewLedger.Load();craft=new DewCraft();dress=new DewDress();
        var echoOutfit=new DewDress();
        mirrors.DressEcho=body=>echoOutfit.Pose(body,craft,dew);
        beacon=craft.Spark(null);
        if(tracking>=DewLedger.HerbTrail)dewTab=5;
    }
    void BeginDew(){
        craft.BuildHome(meadow.stories.spots[0],dew);
        if(dew.album!=0)ReadFrames();
        chapter=0;
        while(chapter<6 && dew.Finished(chapter))chapter++;
        if(tracking>=0 && tracking<7)chapter=tracking;
        if(tracking>=WeatherTrail && tracking<DewLedger.HerbTrail){dewTab=3;landmark=tracking-ChartTrail;}
        petChoice=Max(0,dew.active);
        droplet=craft.Spark(null);
        lamp=craft.Spark(null);
        skiff=craft.Boat();
        skiffAngle=0;
    }
    void GoTerrace(){
        if(!FreeToVisit)return;
        CloseDew();Return(0);
        craft.terrace.gameObject.SetActive(true);Physics.SyncTransforms();
        p=motor.Reset(craft.Home-Vector3.forward*3.58f);
        yaw=face=0;opening=0;pitch=11;
        Say("树冠小屋    ·    M 布置    ·    R 回到雾杉岛");
    }
    void DisposeDew(){
        if(dew==null)return;
        if(Application.isPlaying)dew.Save();
        fitting?.Dispose();craft.Dispose();landscapes?.Dispose();dew=null;
    }
    void OnApplicationPause(bool paused){if(paused)dew?.Save();}
    void OnApplicationQuit(){dew?.Save();}
    bool DewInput(float dt){
        leftSkiff=false;
        if(dew==null)BeginHerbs();
        if(!craft.terrace && FlightRules.Free(rain))BeginDew();
        if(dewOpen){
            if(Input.GetKeyDown(KeyCode.M) || Input.GetKeyDown(KeyCode.Escape) || dewTab==5 && Input.GetKeyDown(KeyCode.U))CloseDew();
            else if(Input.GetKeyDown(KeyCode.U))SwitchDew(5);
            else DewKeys();
            return true;
        }
        if(!CanForage)return false;
        if(sailing){
            if(Input.GetKeyDown(KeyCode.Escape))return false;
            if(Input.GetKeyDown(KeyCode.F8))StartCoroutine(Photo());
            if(Input.GetKeyDown(KeyCode.H))hidden=!hidden;
            MoveSkiff(dt);return true;
        }
        if(Input.GetKeyDown(KeyCode.U) && !Input.GetKeyDown(KeyCode.Tab)){OpenDew(5);return true;}
        if(Input.GetKeyDown(KeyCode.Y)){
            if(tracking>=0 && (FreeToVisit || tracking>=DewLedger.HerbTrail)){
                TurnToDew();return true;
            }
            if(tracking<0 && flowerGuide>=0 && grove.Island==current){
                FaceDewPoint(grove.At(flowerGuide));return true;
            }
        }
        if(!FreeToVisit)return false;
        if(Input.GetKeyDown(KeyCode.M) && !Input.GetKeyDown(KeyCode.Tab)){
            OpenDew();return true;
        }
        return false;
    }
    void DewStep(float dt){
        if(dew==null)return;
        bool loose=CanForage && !dewOpen && !hidden && !sailing;
        bool play=FreeToVisit && !dewOpen && !hidden;
        grove.Step(craft,dew,meadow,kin,kin.Island==current && !deep.Active && !aloft?kin.Island:-1);
        if(loose){
            dew.Grow(dt);
            if(Input.GetKeyDown(KeyCode.Z))GatherHerbs();
        }
        if(!play)holdDew=0;
        if(play){
            if(dew.Tick(dt)){
                if(tracking==WeatherTrail)Say("风向变了    ·    "+DewLedger.Events[dew.weather]);
                dew.Save();
            }
            if(Input.GetKeyDown(KeyCode.E) && !sailing){
                int mark=NearbyMark();
                if(mark>=0)Survey(mark);
            }
            bool press=!leftSkiff && Input.GetKeyDown(KeyCode.V);
            bool onTask=tracking>=0 && tracking<DewLedger.HerbTrail && Within(TaskGoal(tracking));
            StepDewGoal(dt,press,Input.GetKey(KeyCode.V));
            if(!onTask && press && !sailing){
                if(OnDeck)AtHome();
                else if(dew.Finished(2) && NearSkiff)BoardSkiff();
            }
            if(Input.GetKeyDown(KeyCode.N) && buddy && dew.active>=0 && !sailing)PetFriend();
        }
        craft.TimeOfDay(clock);
        GuideButterfly(dt,!dewOpen && !sailing && !OnDeck && (CanForage || takingPhoto));
        if(dewOpen && (dewTab==4 || dewTab==2 || dewTab==5)){
            fitting??=new DewPortrait(self.Male);
            if(dewTab==2)fitting.Companion(craft,petChoice,clock);
            else if(dewTab==5)fitting.Makeup(craft,dew,previewFlower?rouge+1:dew.makeup,fitYaw,clock);
            else if(jewelOnly && styleChoice<6)fitting.Inspect(craft,styleChoice,fitYaw);
            else fitting.Show(craft,dew,styleChoice,fitYaw,clock,fullLook,showEquipped);
        }else fitting?.Hide();
        DewGuide(play || loose && tracking>=DewLedger.HerbTrail);
        if(!craft.terrace)return;
        bool scene=!ritual.Talking && !study.Showing && !duel.Active && trial==null && transfer<0;
        bool show=p.y>craft.Home.y-38 && (p-craft.Home).sqrMagnitude<125*125;
        if(craft.terrace.gameObject.activeSelf!=show)craft.terrace.gameObject.SetActive(show);
        if(show && (p-craft.Home).sqrMagnitude<30*30)craft.HomeFriends(dew,clock);
        StepPet(dt,scene);
        StepWeather(play,scene);
        StepReturns(scene);
    }
    void DewGuide(bool play){
        bool guide=play && tracking>=0;
        if(guide){
            var task=TaskGoal(tracking);
            TravelHint(task,out var at);
            guide=task.act!=DewAct.Gather && at!=p && (at-p).sqrMagnitude<300*300 && !Within(task);
            if(guide)beacon.SetPositionAndRotation(at+Vector3.up*(1.74f+.18f*Sin(clock*3)),Quaternion.Euler(0,clock*72,0));
        }
        beacon.gameObject.SetActive(guide);
    }
    void FlightMark(Vector3 position){
        if(dew==null || tracking!=3 || dew.story[3]<1 || dew.story[3]>3 || !FreeToVisit)return;
        var goal=TaskGoal(3);
        // Cross has already verified the swept segment against the disk.
        if((position-goal.at).sqrMagnitude<18*18)FinishStep(3);
    }
    void AtHome(){
        int plot=NearestPlot();
        if(plot<0){OpenDew(1);return;}
        int type=dew.garden[plot];
        if(type==1){
            int gift=dew.Water();
            if(gift<0){Say(dew.harvest==3?"花开了，风会帮忙照顾它。":"再过 "+CeilToInt(60-dew.waterAge)+" 秒来浇水吧");return;}
            dew.Save();craft.Layout(dew);
            CloseSound(IslandSound.Fx.Ripple,.3f);
            Say((dew.harvest==3?"花开了":"新芽长高了")+"    ·    雨露 +"+gift);
            self.Cue(SpiritGestures.Gesture.Bow);Ring();
        }else if(type==11){OpenDew(0);chapter=6;readingAlbum=true;}
        else if(type==7)OpenDew(0);
        else if(type==3 || type==8){
            rest=!rest;Say(rest?"坐下来听风    ·    移动起身":"和风说一声再见");
        }else if(type==2){CloseSound(IslandSound.Fx.Bamboo,.28f);Ring();Say("一缕风从竹管里钻过去了。");}
        else{plotChoice=plot;OpenDew(1);}
    }
    int NearestPlot(){
        int id=-1;float best=2.4f*2.4f;
        for(int i=0;i<DewLedger.Plots;i++){
            float d=(p-craft.Home-DewCraft.Plot(i)).sqrMagnitude;
            if(d<best){id=i;best=d;}
        }
        return id;
    }
    void PetFriend(){
        if((buddy.position-p).sqrMagnitude>16){Say("等它靠近一些吧。");return;}
        patAge=2.6f;
        CloseSound(Companion(dew.active),.29f);petIn=11;
        self.Cue(SpiritGestures.Gesture.Bow);
        int grant=dew.Befriend();
        string name=DewLedger.Animals[dew.active];
        if(grant>=0)dew.Save();
        Say(name+(grant>0?" 更信任你了    ·    雨露 +"+grant:grant==0?" 轻轻碰了碰你的手。":
            dew.Level(dew.active)==3?" 把头贴在你的掌心。":" 想一起去寻访下一处风景。"));
    }
    MaterialPropertyBlock friendPose;
    static readonly int PetStrideVector=Shader.PropertyToID("_DewStep");
    Renderer friendSkin;
    float stride,pace;
    void StepPet(float dt,bool scene){
        if(petId!=dew.active){
            DewCraft.Release(buddy);friendStar=null;petId=dew.active;patAge=0;
            buddy=petId<0?null:craft.Pet(petId);
            friendSkin=buddy?buddy.GetComponent<Renderer>():null;
            friendPose??=new MaterialPropertyBlock();
            pace=stride=0;
            if(buddy)buddy.position=p+Vector3.up;
        }
        if(!buddy)return;
        buddy.gameObject.SetActive(scene && !ride.Seated && !sailing);
        if(!buddy.gameObject.activeSelf)return;
        patAge=Max(0,patAge-dt);
        bool pat=patAge>0;
        var heading=Quaternion.Euler(0,pat?face:yaw,0);
        bool earth=petId<3 && grounded && !swimming && !deep.Active && !sailing;
        var target=p+heading*(pat?new Vector3(.68f,0,1.12f):new Vector3(1.39f,0,.58f));
        int level=dew.Level(petId);
        if(!pat && level>=2 && tracking>=0 && !dewOpen){
            var goal=TaskGoal(tracking);
            if(!Within(goal)){
                TravelHint(goal,out var point);
                Vector3 along=point-p;
                along.y=0;
                if(along.sqrMagnitude>16 && Vector3.Dot(along,heading*Vector3.forward)>0){
                    along.Normalize();
                    // Walk on the outside of the path so the destination stays visible.
                    var shoulder=Vector3.Cross(Vector3.up,along);
                    target=p+along*2.43f+shoulder*1.42f;
                }
            }
        }
        float lift=earth?0:petId==3?.92f:1.28f;
        if(earth){
            float y=IslandContact.Surface(target,.65f);
            lift=Abs(y-p.y)<.72f?y-p.y:.64f;
        }
        target.y+=lift;
        var gap=target-buddy.position;
        // A dive, turn or quick flight can leave the companion between
        // the lens and the traveler. Rejoin at the far shoulder in that case.
        var eye=view.transform;
        var local=eye.InverseTransformPoint(buddy.position);
        bool cut=gap.sqrMagnitude>81 || local.z<1.8f || !pat && Abs(local.x)<.79f && local.z<eye.InverseTransformPoint(p).z;
        var previous=buddy.position;
        buddy.position=cut?target:Vector3.Lerp(buddy.position,target,1-Exp(-dt*(pat?9:6)));
        var travel=buddy.position-previous;
        travel.y=0;
        float walked=cut?0:travel.magnitude;
        bool step=earth && (petId==1 || petId==2);
        pace=MoveTowards(pace,step?Clamp01(walked/Max(.0001f,dt*1.241f)):0,dt*12);
        stride=Repeat(stride+Min(walked*(petId==1?7.4f:9.2f),dt*21),2*PI);
        friendPose.SetVector(PetStrideVector,new Vector4(stride,pace,pat?Clamp01(patAge*4):0,earth?0:1));
        friendSkin.SetPropertyBlock(friendPose);
        var delta=pat?p-buddy.position:gap.sqrMagnitude>.4f?gap:p-buddy.position;
        delta.y=0;
        if(delta.sqrMagnitude>.001f)buddy.rotation=Quaternion.Slerp(buddy.rotation,Quaternion.LookRotation(delta),1-Exp(-dt*8));
        var basePoint=buddy.position;
        if(step){
            float ground=IslandContact.Surface(basePoint,.71f);
            basePoint.y=(Abs(ground-p.y)<.86f?ground:target.y)+.021f*pace*Abs(Sin(stride));
        }else basePoint.y=target.y+(earth?(gap.sqrMagnitude>.16f?.17f*Abs(Sin(clock*8)):0):.14f*Sin(clock*3.4f));
        if(pat)basePoint.y+=Abs(Sin(patAge*5))*.21f;
        buddy.position=basePoint;
        if(level==3){
            if(!friendStar){
                friendStar=craft.Spark(buddy);
                friendStar.localScale=Vector3.one*(.235f/buddy.localScale.x);
                petHeight=buddy.GetComponent<MeshFilter>().sharedMesh.bounds.max.y*buddy.localScale.y;
            }
            friendStar.SetPositionAndRotation(basePoint+Vector3.up*(petHeight+.19f+.034f*Sin(clock*3.5f)),Quaternion.Euler(0,clock*68,0));
        }
    }
    void StepWeather(bool play,bool scene){
        var g=WeatherGoal();
        bool here=scene && InDewRegion(g);
        if(vistaId!=dew.weather){
            DewCraft.Release(vista);vista=null;vistaId=dew.weather;
        }
        if(here && !vista)vista=vistaId==2?winds.PassingRays(craft.root):craft.Vista(vistaId);
        if(vista)vista.gameObject.SetActive(here);
        if(here){
            var at=WeatherCentre();
            float speed=vistaId==3?21:vistaId==1?1.1f:vistaId==2?12:7;
            if(vistaId==6)at=HiddenCove.Center+Vector3.up*.19f;
            else at+=Vector3.up*Sin(clock)*.55f;
            vista.SetPositionAndRotation(at,Quaternion.Euler(0,speed*clock,0));
        }
        droplet.gameObject.SetActive(here && dew.gathered<3);
        if(!here || dew.gathered>=3)return;
        droplet.SetPositionAndRotation(g.at,Quaternion.Euler(0,clock*110,0));
        droplet.localScale=Vector3.one*(1.41f+.22f*Sin(clock*4));
        if(play && Within(g)){
            int gift=dew.Gather();Ring();CloseSound(IslandSound.Fx.Drops,.25f);
            Say(DewLedger.Events[vistaId]+(gift>0?"    ·    雨露 +"+gift:"    ·    光滴 "+dew.gathered+" / 3"));
            if(gift>0 && tracking==WeatherTrail)tracking=-1;
            dew.Save();
        }
    }
    void StepReturns(bool scene){
        int i=kin.Island;
        if(!scene || i<0 || deep.Active || aloft || !dew.Finished(i))i=-1;
        if(i!=returnedTo){
            DewCraft.Release(keepsake);keepsake=null;returnedTo=i;
            if(i>=0){
                var at=i==1?kin.Sites[1]:kin.Heart;
                at+=kin.Front(i==1?1:ShoreVisit.Heart(i))*2.42f;
                float floor=IslandContact.Surface(at,1.07f);
                if(Abs(floor-at.y)<1.3f)at.y=floor;
                int kind=i==0?6:i==1?4:i==2?5:i==3?8:i==4?10:i==5?9:11;
                keepsake=craft.Piece(kind,craft.root,at);
                if(i==3)craft.Pet(3,keepsake).localPosition=Vector3.up*2.76f;
            }
        }
        if(dew.Finished(5) && deep.Active && deep.Isle==5)deep.WelcomeAnswer();
        if(!nest && dew.story[0]>=3)nest=craft.Piece(6,craft.terrace,new Vector3(3.21f,0,-.28f));
        if(!visitor && dew.Chapters==7)visitor=craft.Piece(3,craft.terrace,new Vector3(1.48f,0,-1.59f),1);
        bool boat=scene && !deep.Active && !aloft && current==2 && dew.story[2]>=3;
        skiff.gameObject.SetActive(boat);
        lamp.gameObject.SetActive(boat && !dew.Finished(2));
        if(boat){
            var foot=sailing?p-Vector3.up*.21f:SkiffDock;
            skiff.SetPositionAndRotation(foot+Vector3.up*.033f*Sin(2*clock),Quaternion.Euler(0,sailing?skiffAngle:0,2*Sin(1.4f*clock)));
            lamp.position=SkiffFinish+Vector3.up*.91f;
        }
    }
    Vector3 SkiffDock=>Spring(2)-Vector3.forward*3.63f;
    Vector3 SkiffFinish=>Spring(2)+Vector3.forward*3.63f;
    bool NearSkiff=>!deep.Active && current==2 && (p-SkiffDock).sqrMagnitude<16;
    void BoardSkiff(){
        sailing=true;rest=true;grounded=swimming=false;
        skiffAngle=yaw=face=up=travelSpeed=0;velocity=Vector3.zero;
        pitch=16;p=motor.Reset(SkiffDock+Vector3.up*.21f,false);
        Say("WASD 划船    ·    V 下船");
    }
    void MoveSkiff(float dt){
        if(Input.GetKeyDown(KeyCode.R)){Return(2);return;}
        if(Input.GetKeyDown(KeyCode.V) || Input.GetKeyDown(KeyCode.Space)){
            leftSkiff=true;
            sailing=rest=false;up=travelSpeed=0;velocity=Vector3.zero;
            p=motor.Reset(p+Vector3.up*.24f,false);return;
        }
        if(Input.GetMouseButton(1)||Input.GetMouseButton(0))yaw+=Input.GetAxisRaw("Mouse X")*3.1f*mouseSensitivity;
        var move=Quaternion.Euler(0,yaw,0)*Vector3.ClampMagnitude(new Vector3(Axis(KeyCode.D,KeyCode.A),0,Axis(KeyCode.W,KeyCode.S)),1);
        if(move.sqrMagnitude>.01f)face=skiffAngle=LerpAngle(skiffAngle,Atan2(move.x,move.z)*Rad2Deg,1-Exp(-dt*6));
        velocity=Vector3.MoveTowards(velocity,move*3.2f,dt*6.5f);
        var center=Spring(2)+Vector3.up*.21f;
        p=motor.Reset(center+Vector3.ClampMagnitude(p+velocity*dt-center,4.6f),false);
    }
}

internal sealed partial class DewCraft {
    public Transform Boat()=>Make("榕渡 · 小舟",root,m=>{
        for(int i=-8;i<8;i++){
            Vector3 Board(int n,int side){
                float k=n/8f;
                return V(side*(.72f-.59f*k*k),.12f+.36f*k*k,1.83f*k);
            }
            var a=Board(i,1);var b=Board(i+1,1);
            var c=Board(i,-1);var d=Board(i+1,-1);
            m.Quad(a,b,d,c,i%2==0?Oak:Beam,1);
            for(int s=-1;s<=1;s+=2){
                var u=Board(i,s);var v=Board(i+1,s);
                m.Quad(u,v,v+Y*.28f,u+Y*.28f,Bark,1);
                m.Tube(u+Y*.28f,v+Y*.28f,.041f,.041f,Beam,7);
                m.Quad(u,u-Y*.23f,v-Y*.23f,v,Oak,1);
            }
        }
        m.Box(Y*.24f,V(1.37f,.08f,.46f),Tile);
        m.Tube(V(.28f,.44f,1.37f),V(.28f,1.48f,1.37f),.046f,.022f,Bark);
        Lantern(m,V(.28f,1.47f,1.37f),.16f);
    });
}
