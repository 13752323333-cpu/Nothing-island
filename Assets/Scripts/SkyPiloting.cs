#if VALE_REVIEW
using Input=ReviewControls;
#endif
using UnityEngine;
using static UnityEngine.Mathf;
using static CloudSaddle;
using Frame=RayVoyage.Frame;

public sealed partial class IslandGame {
    readonly SkyJourney skyTrip=new SkyJourney();
    readonly SkyHelm helpWind=new SkyHelm();
    SkyCaravan caravan;
    Frame guestBody;
    int guestMount=-1;
    float wingView,rideTurn,rideSlope,skyHintAt,skyResultUntil;
    bool skyPanel;
    int skyTab,skyPick,rideRequest=-1;
    bool CanFlyWith=>FlightRules.Rider(rain) && !InStorm && !AtBellStage && !deep.Active && !swimming && !sailing &&
        !ritual.Talking && !ritual.Raising && !ritual.Performing && trial==null && !duel.Active &&
        !Visiting && !TalkingToLocal && !visitShore.Active && transfer<0 && !study.Showing &&
        !FollowingAnimal && passage.Cover<.01f && !landscaping && !takingPhoto;
    bool AboveClouds=>aloft || ride.Active || p.y>=70 && !grounded;
    bool AirBook=>DewReady && FlightRules.Free(rain) && AboveClouds && CanFlyWith && !journalOpen && !menu && !dewOpen && !PackBlocking && !hidden;
    bool NewSeat=>ride.Seated && (ride.FreeHelm || ride.Index>=Upper);
    void ClearSky(){
        skyPanel=false;rideRequest=-1;skyZoom=skyZoomTarget=1;
        skyTrip.End();helpWind.Reset();skyResultUntil=wingView=0;
        ride.End();
    }
    int NearbySteed(int preference,out Frame live){
        int id=-1;
        live=default;
        float best=float.MaxValue;
        if(aloft){
            if(preference!=1)id=Closest(p,clock,ref best,false,Rear,caravan);
            if(preference!=0){
                int fish=Closest(p,clock,ref best,true,Rear,caravan);
                if(fish>=0)id=fish;
            }
            if(id>=0)live=Orbit(id,clock,p);
        }
        if(preference!=1 && vista && vistaId==2 && weatherView.Visibility>.9f && vista.gameObject.activeInHierarchy){
            for(int i=0;i<Min(vista.childCount,Shoal-Parade);i++){
                var animal=vista.GetChild(i);
                if(animal.lossyScale.x<.18f || caravan!=null && caravan.Wild(Parade+i)<.99f)continue;
                float d=Vector3.Distance(p,animal.position);
                if(d>39 || d>=best)continue;
                id=Parade+i;live=Read(animal);best=d;
            }
        }
        if(preference!=0){
            int fish=meadow.wild.ports.shoal.OfferRide(p,ref best,out var pose);
            if(fish>=0){live=pose;id=fish;}
        }
        return id;
    }
    // G boards the animal in reach. The book explicitly requests a species.
    bool TakeSkySeat(int preference){
        if(!CanFlyWith || !FlightRules.Free(rain) || !AboveClouds)return false;
        int id=NearbySteed(preference,out var live);
        if(id<0){Say("附近没有同伴    ·    升到云海再呼唤");return false;}
        if(ride.Active)ReleaseRay();
        ride.Board(id,live);
        ResetHands();rest=grounded=swimming=false;aloft=true;
        current=resident=haven=-1;velocity=Vector3.zero;up=opening=0;
        flight.Reset();helpWind.Reset();
        Say("正飞向"+CloudSaddle.Name(id)+"    ·    G 取消");
        return true;
    }
    void SelectRace(int route){
        skyTrip.Start(route);helpWind.Reset();skyResultUntil=0;
        if(!skyTrip.Race)return;
        int best=dew.harpTimes[route];
        var replay=!dew.hideSkyTrace && best>0?
            SkyTrace.Decode(route,best,PlayerPrefs.GetString(SkyTrace.Key(route),"")):null;
        skyTrip.Prepare((SkyJourney.Sail)Clamp(dew.skySail,0,2),best,replay);
    }
    bool CanRetryRace=>ride.Seated && skyTrip.Race && (skyTrip.Active || clock<skyResultUntil);
    bool RetryRace(){
        if(!AirBook || !CanRetryRace)return false;
        int route=skyTrip.Id;
        var start=SkyJourney.Approach(route,p,out float direction);
        if(Physics.CheckCapsule(start+Vector3.up*.2f,start-Vector3.up*2.3f,1.88f,IslandContact.Obstacles,
            QueryTriggerInteraction.Ignore)){
            Say("起跑处有遮挡    ·    按住 F 沿风线靠近");return false;
        }
        ride.Lead(Rear,p,face);
        ride.reins.Restart(direction);
        p=motor.Reset(start,false);
        face=yaw=direction;pitch=5;boom=up=travelSpeed=0;
        velocity=Vector3.zero;skyHintAt=0;
        flight.Reset();meadow.wake.Clear();meadow.sky.Follow(p);
        ride.SetSeat(p,Rear);
        SelectRace(route);
        Say(SkyJourney.Name(route)+"    ·    穿过首门起跑");
        return true;
    }
    float SeatHeadroom(){
        if(FlightRules.Free(rain))return 2;
        float ground=GroundForFlight(p);
        float cap=Min(FlightRules.CoastLimit,(ground> -90?ground:0)+FlightRules.Height(rain));
        return Max(0,cap-p.y);
    }
    void CallYoungRay(){
        float room=IslandContact.Reach(p+Vector3.up*.65f,Vector3.up,2.12f,.46f);
        if(room<1.45f){Say("到树冠外的开阔处呼唤云鳐");return;}
        p+=Vector3.up*Min(Min(room,1.55f),SeatHeadroom());
        ride.Summon(p,yaw,Rear);
        ResetHands();rest=grounded=swimming=aloft=false;
        current=resident=haven=-1;velocity=Vector3.zero;up=opening=0;
        flight.Reset();helpWind.Reset();Ring();
        Say("云鳐应召    ·    WASD 驾驭    ·    E 疾掠    ·    G 离鞍");
    }
    void LeaveCompanion(){
        string who=CloudSaddle.Name(ride.Index);
        bool racing=skyTrip.Active && skyTrip.Race && skyTrip.Step>0;
        ReleaseRay();
        Say(racing?"已离鞍    ·    再次骑乘可从起点重试":"已离开"+who+"    ·    自由飞行");
    }
    void ReleaseRay(){
        if(ride.Seated){
            float room=IslandContact.Reach(p+Vector3.up*.85f,Vector3.up,1.58f,.61f);
            p+=Vector3.up*Min(room,SeatHeadroom());
        }
        ride.End();p=motor.Reset(p,false);
        grounded=swimming=rest=false;velocity=Vector3.zero;up=travelSpeed=0;
        aloft=p.y>=105;
        if(!aloft){
            meadow.chart.Floor(p,out current);
            if(HiddenCove.Above(p))current=HiddenCove.Index;
        }
        skyTrip.Dismount();helpWind.Reset();flight.Reset();
    }
    void FollowRay(float dt){
        if(ride.FreeHelm)return;
        bool seated=ride.Seated;
        Vector3 last=p;
        if(!ride.Step(clock,dt,Rear,ref p,ref face)){
            ReleaseRay();Say("上方有遮挡，飞到开阔处再按 G");return;
        }
        travelSpeed=ride.Seated?0:Min(56,(p-last).magnitude/Max(.001f,dt));
        if(!seated){
            yaw=LerpAngle(yaw,face,1-Exp(-dt*4));
            pitch=Lerp(pitch,12,1-Exp(-dt*3));
            if(ride.Seated){
                if(ride.NeedsLift)ride.Lead(Rear,p,face);
                Ring();Say("坐稳了    ·    WASD 驾驭"+CloudSaddle.Name(ride.Index)+"    ·    K 选航线");
            }
        }else yaw+=ride.Turn;
    }
    bool MountInput(float dt,Vector3 move,bool rise,bool sink){
#if SKY_REVIEW
        if(testHands && ride.Active){RideFrame(dt,testStick,testCall);testCall=false;return true;}
#endif
        bool g=Input.GetKeyDown(KeyCode.G);
        if(g && ride.Active){LeaveCompanion();return true;}
        if(g && CanFlyWith){
            if(FlightRules.Free(rain) && AboveClouds)TakeSkySeat(-1);
            else CallYoungRay();
        }
        if(!ride.Active)return false;
        if(Input.GetKeyDown(KeyCode.Backspace) && RetryRace())return true;
        if(ride.Seated && Input.GetKeyDown(KeyCode.Z) && skyTrip.ReleaseWind()){
            CloseSound(IslandSound.Fx.Swoop,.36f,1.24f);
            caravan?.Celebrate(p,UiGold);
        }
        bool guide=skyTrip.Active && Input.GetKey(KeyCode.F);
        var stick=new SkyReins.Input{direction=move,vertical=(rise?1:0)-(sink?1:0),
            sprint=Input.GetKey(KeyCode.Q),guide=guide};
        RideFrame(dt,stick,Input.GetKeyDown(KeyCode.E));
        return true;
    }
    void RideFrame(float dt,SkyReins.Input hand,bool call){
        if(!ride.Seated){FollowRay(dt);return;}
        if(!ride.FreeHelm){
            if(!hand.Held && !hand.guide && !call){FollowRay(dt);return;}
            ride.Lead(Rear,p,face);
        }
        var drive=ride.reins;
        var prior=p;
        if(hand.guide && skyTrip.Active){
            helpWind.Aim(skyTrip,p,clock,drive,ride.Index,dt,ref hand);
            if(hand.direction.sqrMagnitude>.001f)
                yaw=LerpAngle(yaw,Atan2(hand.direction.x,hand.direction.z)*Rad2Deg,1-Exp(-dt*4.2f));
            pitch=Lerp(pitch,Clamp(12-12*hand.vertical,2,30),1-Exp(-dt*3));
        }else helpWind.Reset();
        bool answer=call && skyTrip.Responds(p,clock);
        if(call && !answer){
            if(drive.Signal()){
                CloseSound(ride.Fish?IslandSound.Fx.Drops:IslandSound.Fx.Swoop,.3f,ride.Fish?1.21f:.89f);
            }else if(clock>skyHintAt){
                skyHintAt=clock+1.5f;
                Say("再等 "+CeilToInt(drive.Cool)+" 秒，风就蓄满了");
            }
        }
        var priorTurn=drive.Rotation;
        hand.rush=skyTrip.Power;hand.sail=skyTrip.Trim;
        if(!aloft && ride.Index==2){
            float ground=GroundForFlight(p);
            float floor=ground> -90?ground+1.28f:-7;
            float cap=FlightRules.Free(rain)?SkyReins.Cap:Min(FlightRules.CoastLimit,(ground> -90?ground:0)+FlightRules.Height(rain));
            if(p.y<floor)hand.vertical=1;
            p=drive.Step(ride.Index,dt,p,hand,flight.boost,true,floor,cap);
            if(p.y>=105 && FlightRules.Free(rain))aloft=true;
            if(meadow.chart.NeedsRescue(p)){Return(home);return;}
        }else p=drive.Step(ride.Index,dt,p,hand,flight.boost);
        travelSpeed=drive.Speed;face=drive.Heading;
        ride.SetSeat(p,Rear);
        Vector3 next=CloudFlight.Nearest(p,prior,2*CloudFlight.HalfSpan);
        if((next-p).sqrMagnitude>1){meadow.wake.Clear();boom=0;}
        bool harp=flight.Cross(prior,next,dt);
        if(harp){
            sound.Play(IslandSound.Fx.String,p,.36f,28,.35f,1,true);
            FlightMark(p);
        }
        var result=skyTrip.Advance(prior,p,dt,clock,answer,dew,priorTurn,drive.Rotation,ride.Fish);
        if(result!=SkyJourney.Event.None)FlightReply(result);
        else if(harp && !skyTrip.Active){Ring();Say("风弦共鸣    ·    顺风加速");}
        if(drive.Braking && hand.Held && clock>skyHintAt){
            skyHintAt=clock+4;Say("前方有遮挡    ·    按空格抬升或转向绕过");
        }
    }
    void FlightReply(SkyJourney.Event response){
        bool through=skyTrip.Race && skyTrip.Centered && response!=SkyJourney.Event.WrongWay;
        if(through){
            ride.reins.Refill();
            CloseSound(IslandSound.Fx.Drops,.19f,1.43f);
        }
        if(skyTrip.Eddy && response is SkyJourney.Event.Start or SkyJourney.Event.Gate){
            CloseSound(IslandSound.Fx.Chimes,.28f,1.06f+.095f*skyTrip.Feathers);
            caravan?.Celebrate(p,UiGold);
        }
        switch(response){
            case SkyJourney.Event.WrongWay:
                if(clock>skyHintAt){Say("迎着金羽穿过门心    ·    按住 F 校正方向");skyHintAt=clock+2;}
                return;
            case SkyJourney.Event.Start:Say("计时开始    ·    青心回绝技    金环攒双羽");break;
            case SkyJourney.Event.Stray:
                Say(skyTrip.AtHome?"小锦鲤都跟上来了    ·    飞回"+SkyJourney.Name(skyTrip.Id):
                    "小锦鲤游到了身边    ·    "+skyTrip.Found+" / 3");
                break;
            case SkyJourney.Event.Finished:
                if(skyTrip.Race && skyTrip.Trace!=null && (skyTrip.Record ||
                    skyTrip.Ghost==null && skyTrip.Result==skyTrip.PriorBest)){
                    // A full preferences store must not cancel a legitimate result.
                    try{PlayerPrefs.SetString(SkyTrace.Key(skyTrip.Id),skyTrip.Trace.Encode());}
                    catch(PlayerPrefsException){Say("本次未能保存飞行留影");}
                }
                dew.Save();
                skyResultUntil=clock+8;
                if(!skyTrip.Race){
                    int island=SkyIslands.HighGardens+skyTrip.Garden;
                    meadow.sky.Ring(SkyIslands.Center(island,p),clock);
                    caravan?.Celebrate(CloudFlight.Nearest(SkyJourney.Home(skyTrip.Garden),p),SkyIslands.Accent(island));
                }else caravan?.Celebrate(p,UiGold);
                break;
        }
        helpWind.Reset();
        Ring();CloseSound(IslandSound.Fx.String,.29f,skyTrip.Race?
            1+.04f*skyTrip.Step+.08f*Min(4,skyTrip.Streak):1+.065f*skyTrip.Step);
    }
    float SkyBoom(float dt,float lens,float normal){
        guardianRoom=MoveTowards(guardianRoom,GuardianArm,dt*(duel.Active?8.2f:3.8f));
        normal+=guardianRoom;
        if(ride.Seated && !skyPanel && !menu && !PackBlocking && !journalOpen && !dewOpen && !FollowingAnimal)
            skyZoomTarget=Clamp(skyZoomTarget*Exp(-UnityEngine.Input.mouseScrollDelta.y*.14f),.165f,1.8f);
        skyZoom=Lerp(skyZoom,skyZoomTarget,1-Exp(-dt*9));
        wingView=MoveTowards(wingView,ride.Seated?1:0,dt*1.8f);
        float u=SmoothStep(0,1,wingView);
        if(ride.Active){
            float s=ride.Saddle.scale;
            mountedArm=Max(2.43f,(ride.Fish?5.94f+1.82f*s:6.77f+8.95f*s)*skyZoom);
        }
        float ease=VistaFade.Rise(28,73,travelSpeed);
        view.fieldOfView=Lerp(lens,60+6*ease,u);
        return Lerp(normal,mountedArm+ease*.85f,u);
    }
    float mountedArm=8,skyZoom=1,skyZoomTarget=1;
    void SendMount(ref BreezeRoom.Pose pose){
        if(!NewSeat)return;
        var e=ride.Saddle.rotation.eulerAngles;
        pose.steed=(ushort)(ride.Index+1);
        pose.tandem=!ride.FreeHelm && ride.Fish && ride.Index<Parade;
        pose.pitch=(sbyte)Clamp(RoundToInt(DeltaAngle(0,e.x)),-45,45);
        pose.bank=(sbyte)Clamp(RoundToInt(DeltaAngle(0,e.z)),-45,45);
        pose.mode=1;
    }
    void GuestRider(BreezeRoom.Pose v,float blend){
        int id=v.steed-1;
        if(v.tandem){
            // Both machines sample the shared patrol with the host's clock.
            // Reuse the wild fish instead of creating a second moving mesh.
            guestMount=-1;
            var tour=Orbit(id,clock,other);
            CloudSaddle.Dress(friend,tour,Seat(id,tour,room.Host),clock);
            return;
        }
        if(guestMount!=id)blend=1;
        rideTurn=Lerp(rideTurn,v.bank,blend);
        rideSlope=Lerp(rideSlope,v.pitch,blend);
        guestBody=FromSeat(id,other,Quaternion.Euler(rideSlope,otherFace,rideTurn),room.Host);
        guestMount=id;
        CloudSaddle.Dress(friend,guestBody,other,clock);
    }
    void FlyWithAnimals(float dt,bool together,BreezeRoom.Pose otherPose){
        if(!together || otherPose.steed==0)guestMount=-1;
        bool clear=deep.Active || AtBellStage || !ride.Active && guestMount<0 && (p.y<54 || !FlightRules.Free(rain));
        if(clear && caravan==null)return;
        if(clear && skyTrip.Active)skyTrip.End();
        caravan??=new SkyCaravan(meadow.wild.ports.shoal,winds);
        int passenger=together && otherPose.tandem?otherPose.steed-1:
            together && otherPose.mode>=RayVoyage.FirstMode?otherPose.mode-RayVoyage.FirstMode:-1;
        caravan.Pad(0,self.root,!clear && ride.Seated);
        caravan.Pad(1,friend.root,!clear && together && (guestMount>=0 || passenger>=0));
        caravan.Step(p,clock,dt,ride,guestMount,guestBody,otherPose.speed,passenger,skyTrip,dew,ride.reins.momentum,clear);
    }
}
