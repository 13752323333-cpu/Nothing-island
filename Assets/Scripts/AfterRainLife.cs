using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class IslandGame {
    // Unity restores serializable fields during a script reload, but the
    // meshes, dress driver and lookup tables are runtime-only. Always
    // rehydrate this group from the same validated save.
    [System.NonSerialized] DewLedger dew;
    bool DewReady=>dew!=null && craft!=null && dress!=null;
    DewCraft craft;
    DewPortrait fitting;
    DewDress dress;
    bool sailing,leftSkiff;
    int tracking {get=>dew==null?-1:dew.follow-1;set=>dew.follow=value+1;}
    int petId=-1,vistaId=-1,returnedTo=-1;
    readonly VistaGroup homeView=new VistaGroup(),weatherView=new VistaGroup();
    float holdDew,patAge,petHeight,skiffAngle;
    Transform buddy,friendStar,vista,droplet,beacon,keepsake,lamp,visitor,nest;
    bool FreeToVisit=>CanForage && craft.terrace && FlightRules.Free(rain);
    bool DewPlaying=>FreeToVisit && !dewOpen;
    bool CanForage=>!journalOpen && ForageContext;
    bool ForageContext=>!skyPanel && !landscaping && !Visiting && !TalkingToLocal && DewReady && !menu && CanOpenJournal &&
        !duel.Active && !ritual.Talking && !ritual.Raising && !study.Showing && !ride.Active &&
        !visitShore.Active && passage.Cover<.01f && !Surfacing && !takingPhoto;
    bool OnDeck=>craft!=null && craft.terrace && Abs(p.y-craft.Home.y)<3.6f &&
        Abs(p.x-craft.Home.x)<7 && Abs(p.z-craft.Home.z)<6.5f;
    void BeginHerbs(){
        var saved=DewLedger.Load();
        craft=new DewCraft();dress=new DewDress();
        dew=saved;
        caches.Survey(meadow,craft);
        var echoOutfit=new DewDress();
        mirrors.DressEcho=body=>echoOutfit.Pose(body,craft,dew);
        beacon=craft.Spark(null);
        if(tracking>=DewLedger.HerbTrail)dewTab=5;
#if UNITY_EDITOR
        if(Application.isPlaying)UnityEditor.AssemblyReloadEvents.beforeAssemblyReload+=SaveLiveDew;
#endif
    }
    void BeginDew(){
        dew.StartInk();
        craft.BuildHome(dew);
        if(dew.album!=0)ReadFrames();
        chapter=0;
        while(chapter<6 && dew.Finished(chapter))chapter++;
        if(tracking>=0 && tracking<7)chapter=tracking;
        if(tracking>=WeatherTrail && tracking<DewLedger.HerbTrail){dewTab=3;landmark=tracking-ChartTrail;}
        petChoice=Max(0,dew.active);
        droplet=craft.Spark(null);
        lamp=craft.Spark(null);
        skiffAngle=0;
    }
    void GoTerrace(){
        if(!FreeToVisit)return;
        CloseDew();Return(0);
        craft.terrace.gameObject.SetActive(true);Physics.SyncTransforms();
        p=motor.Reset(craft.Landing);
        yaw=face=0;opening=0;pitch=11;
        Say("林间花园    ·    长按 B 选摆件    ·    R 回到岛岸");
    }
    void SaveLiveDew(){
        if(Application.isPlaying && DewReady)dew.Save();
    }
    void DisposeDew(){
#if UNITY_EDITOR
        UnityEditor.AssemblyReloadEvents.beforeAssemblyReload-=SaveLiveDew;
#endif
        if(lotusStamp)Destroy(lotusStamp);
        if(dewStamp)Destroy(dewStamp);
        if(emptyStamp)Destroy(emptyStamp);
        Shader.SetGlobalVector(FriendGround,Vector4.zero);
        SaveLiveDew();
        wildlife=null;
        caches.Dispose();
        CloseLesson();
        outfitHost=-1;
        fitting?.Dispose();craft?.Dispose();landscapes?.Dispose();
        fitting=null;craft=null;dress=null;dew=null;
    }
    void OnApplicationPause(bool paused){if(paused){RememberDay();KeepPlots();SaveLiveDew();}}
    void OnApplicationQuit(){RememberDay();KeepPlots();SaveLiveDew();}
    bool DewInput(){
        leftSkiff=false;
        if(!DewReady)BeginHerbs();
        if(!craft.terrace && FlightRules.Free(rain))BeginDew();
        bool seek=inkRequest;
        inkRequest=false;
        if(JournalInput())return true;
        if(dewOpen){DewKeys();return true;}
        // General controls (journal, return, map and photo) still work aboard.
        if(!CanForage || sailing || uiWantReturn || uiWantCross)return false;

        if(Input.GetKeyDown(KeyCode.Y)){
            if(tracking>=0 && (FreeToVisit || tracking>=DewLedger.HerbTrail)){
                TurnToDew();return true;
            }
            if(FollowButterfly){
                FaceDewPoint(grove.At(flowerGuide));return true;
            }
            if(Seeking && ByCaches && FreeToVisit){TurnToCache();return true;}
        }
        if(!FreeToVisit)return false;
        return (seek || Input.GetKeyDown(KeyCode.X)) && SeekInk();
    }
    void DewStep(float dt){
        if(!DewReady)return;
        bool loose=!PackBlocking && CanForage && !dewOpen && !sailing;
        bool play=!PackBlocking && DewPlaying;
        int bank=deep.Active || aloft?-1:ShoreGrowth.Neighbour(meadow,current,p,view.transform.position,grove.Island);
        grove.Step(craft,dew,meadow,kin,bank,p);
        grove.Shade(p);
        if(loose)dew.Grow(dt);
        CacheTick(dt,loose);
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
            bool press=!leftSkiff && Input.GetKeyDown(KeyCode.E);
            bool onTask=tracking>=0 && tracking<DewLedger.HerbTrail && Within(TaskGoal(tracking));
            StepDewGoal(dt,press,Input.GetKey(KeyCode.E));
            if(!onTask && press && !sailing){
                if(OnDeck)AtHome();
                else if(dew.Finished(2) && NearSkiff)BoardSkiff();
            }
            if(Input.GetKeyDown(KeyCode.N) && buddy && dew.active>=0 && !sailing)PetFriend();
        }
        craft.TimeOfDay(clock);
        GuideButterfly(dt,!dewOpen && !sailing && !OnDeck && (CanForage || takingPhoto));
        if(AtTailor || packMode==PackMode.Wardrobe){
            fitting??=new DewPortrait(self.Male);
            fitting.Outfit(craft,dew,compareOutfit?dew.outfit:outfitChoice,outfitTurn,clock,outfitDetail);
        }else if(dewOpen && (dewTab==4 || dewTab==2 || dewTab==5)){
            fitting??=new DewPortrait(self.Male);
            if(dewTab==2)fitting.Companion(craft,petChoice,clock);
            else if(dewTab==5)fitting.Makeup(craft,dew,previewFlower?rouge+1:dew.makeup,fitYaw,clock);
            else if(jewelOnly)fitting.Inspect(craft,styleChoice,fitYaw);
            else fitting.Show(craft,dew,styleChoice,fitYaw,clock,fullLook,showEquipped);
        }else fitting?.Hide();
        DewGuide(play || loose && tracking>=DewLedger.HerbTrail);
        bool scene=!ritual.Talking && !study.Showing && !duel.Active && trial==null && transfer<0;
        StepSkiffs(scene,dt);
        if(!craft.terrace)return;
        float terraceLight=VistaFade.Terrace(p-craft.Home);
        bool show=terraceLight>0;
        homeView.Show(craft.terrace,terraceLight);
        if(show && (p-craft.Home).sqrMagnitude<30*30)craft.HomeFriends(dew,clock);
        StepPet(dt,scene || duel.Wild);
        StepWeather(play,scene || duel.Wild,dt);
        StepReturns(scene || duel.Wild);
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
        if(dew==null || tracking!=3 || dew.story[3]<1 || dew.story[3]>3 ||
            !(FreeToVisit || ride.Seated && FlightRules.Free(rain) && !menu && !journalOpen && !dewOpen))return;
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
            hearths.Home(craft,dew);
            var seat=hearths.SeatAt(plot);
            if(seat!=null)BeginVisit(seat);
        }else if(type==2){CloseSound(IslandSound.Fx.Bamboo,.28f);Ring();Say("一缕风从竹管里钻过去了。");}
        else{plotChoice=plot;OpenDew(1);}
    }
    int NearestPlot(){
        int id=-1;float best=2.4f*2.4f;
        for(int i=0;i<DewLedger.Plots;i++){
            float d=(p-craft.Home-craft.Plot(i)).sqrMagnitude;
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
    // DewPaw in the vertex shader and the local footprint on the soil
    // use the same diagonal pairs, stride and scale.
    static readonly int FriendGround=Shader.PropertyToID("_FriendGround");
    static readonly int FriendStride=Shader.PropertyToID("_FriendStride");
    static readonly int FriendPads=Shader.PropertyToID("_FriendPads");
    internal static void PetContact(Transform tr,int id,float y,float stride,float pace){
        var p=tr.position;
        var f=tr.forward / Max(.01f,tr.lossyScale.x);
        float weight=1-SmoothStep(0,1,InverseLerp(.017f,.39f,Abs(p.y-y)));
        Shader.SetGlobalVector(FriendGround,new Vector4(p.x,y,p.z,weight));
        Shader.SetGlobalVector(FriendStride,new Vector4(f.x,f.z,.165f*Sin(stride)*pace,Cos(stride)*pace));
        var toes=id==1?new Vector4(.176f,.356f,.014f,1):id==2?
            new Vector4(.17f,.319f,.031f,1):new Vector4(.16f,.22f,.012f,0);
        Shader.SetGlobalVector(FriendPads,toes);
    }
    void StepPet(float dt,bool scene){
        Shader.SetGlobalVector(FriendGround,Vector4.zero);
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
        var day=wildlife?.Get(InkId.Of(InkId.Buddy,0,petId),(AnimalKind)petId);
        var heading=Quaternion.Euler(0,pat?face:yaw,0);
        bool earth=petId<3 && grounded && !swimming && !deep.Active && !sailing;
        var target=p+heading*(pat?new Vector3(.68f,0,1.12f):new Vector3(petId==5?2.38f:1.39f,0,.58f));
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
        // Returning to a call and guiding a traveller take priority over play.
        float wander=pat || tracking>=0 && level>=2?0:1-InverseLerp(.21f,3.3f,travelSpeed);
        if(day!=null && wander>0){
            var aim=day.Aim(target,p,.79f*wander);
            var offset=aim-p;
            if(earth && offset.sqrMagnitude>.01f)
                aim=p+offset.normalized*IslandContact.Reach(p+Vector3.up*.5f,offset.normalized,offset.magnitude,.19f);
            target=aim;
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
        if(day!=null){
            friendPose.SetVector(AnimalDay.Pose,day.Shape*(pat?0:.29f+.71f*wander));
            friendPose.SetFloat(AnimalDay.Clock,day.travel);
        }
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
        if(day!=null && !pat){
            basePoint.y+=wander*(day.Bounce*.19f-(earth?0:.41f*day.Tuck+.23f*day.taste));
            if(day.mood==InkMood.Fear || day.mood==InkMood.Blame){
                var away=Vector3.ProjectOnPlane(basePoint-p,Vector3.up);
                if(away.sqrMagnitude>.01f)buddy.rotation=Quaternion.LookRotation(away);
            }
        }
        buddy.position=basePoint;
        if(day!=null){
            float size=WildSize.Radius(petId);
            var head=basePoint+Vector3.up*WildSize.Centre(petId);
            var food=(earth?target+Vector3.up*.027f:target)+buddy.forward*WildSize.Nose(petId);
            var diff=target-basePoint;
            if(earth)diff.y=0;
            day.Reach(food,pat || wander<.32f?10:diff.magnitude,earth?size*.36f+.01f:.32f);
            wildlife.See(day,head,size,DewLedger.Animals[petId],buddy.forward);
        }
        if(earth)PetContact(buddy,petId,IslandContact.Surface(basePoint,.39f),stride,pace);
        if(level==3){
            if(!friendStar){
                friendStar=craft.Spark(buddy);
                friendStar.localScale=Vector3.one*(.235f/buddy.localScale.x);
                petHeight=buddy.GetComponent<MeshFilter>().sharedMesh.bounds.max.y*buddy.localScale.y;
            }
            friendStar.SetPositionAndRotation(basePoint+Vector3.up*(petHeight+.19f+.034f*Sin(clock*3.5f)),Quaternion.Euler(0,clock*68,0));
        }
    }
    void StepWeather(bool play,bool scene,float dt){
        var g=WeatherGoal();
        bool here=scene && InDewRegion(g);
        // Fade the old weather at its own anchor before switching shore
        // or species. Never move a visible flock across the island.
        if(vistaId!=dew.weather && vista && weatherView.Visibility>0){
            weatherView.Show(vista,MoveTowards(weatherView.Visibility,0,dt*2.8f));
            droplet.gameObject.SetActive(false);
            return;
        }
        if(vistaId!=dew.weather){
            DewCraft.Release(vista);vista=null;vistaId=dew.weather;
        }
        if(here && !vista)vista=vistaId==2?winds.PassingRays(craft.root):craft.Vista(vistaId);
        if(vista){
            float target=here?1:0;
            if(here && !g.Sky && !g.Below)target*=VistaFade.Coast(meadow,g.shore,p);
            weatherView.Show(vista,MoveTowards(weatherView.Visibility,target,dt*1.65f));
        }
        if(here){
            var at=WeatherCentre();
            float speed=vistaId==3?21:vistaId==1?1.1f:vistaId==2?12:7;
            if(vistaId==6)at=HiddenCove.Center+Vector3.up*.19f;
            else at+=Vector3.up*Sin(clock)*.55f;
            vista.SetPositionAndRotation(at,Quaternion.Euler(0,speed*clock,0));
            VisitAnimals();
            if(vistaId==2 && caravan!=null){
                for(int k=0;k<vista.childCount;k++){
                    var animal=vista.GetChild(k);
                    float size=(.26f+.046f*(k%3))*caravan.Wild(CloudSaddle.Parade+k);
                    animal.localScale=Vector3.one*size;
                }
            }
        }
        droplet.gameObject.SetActive(here && dew.gathered<3);
        if(!here || dew.gathered>=3)return;
        droplet.SetPositionAndRotation(g.at,Quaternion.Euler(0,clock*110,0));
        droplet.localScale=Vector3.one*((1.41f+.22f*Sin(clock*4))*weatherView.Visibility);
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
        if(i==3 && keepsake && wildlife!=null){
            var finch=wildlife.Get(InkId.Of(InkId.Return,3,3),AnimalKind.Finch);
            finch.Perch(wildlife,keepsake.GetChild(keepsake.childCount-1),.21f,WildSize.Radius(3),"青羽雀");
        }
        if(dew.Finished(5) && deep.Active && deep.Isle==5)deep.WelcomeAnswer();
        if(!nest && dew.story[0]>=3)nest=craft.Piece(6,craft.terrace,craft.OnGrass(new Vector3(3.21f,0,-.28f)));
        if(!visitor && dew.Chapters==7)visitor=craft.Piece(3,craft.terrace,craft.OnGrass(new Vector3(1.48f,0,-1.59f)),1);
    }
}
