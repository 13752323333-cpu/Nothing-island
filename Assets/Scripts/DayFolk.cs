using UnityEngine;
using static UnityEngine.Mathf;
using Moment=DayPlan.Moment;

internal sealed partial class IslandFolk {
    readonly WalkRoute lanes=new WalkRoute(true);
    readonly DayPath[] roads=new DayPath[7];
    readonly DayWalk owner=new DayWalk(),caller=new DayWalk();
    DayPath road;
    Moment moment;
    bool scheduled,atBench,invited,escortHome,restPose,rejoining;
    float stayUntil,bedMotion,lastMinute;
    int visitorId=-1;
    // A celebration never rewrites the day clock or summons a villager
    // who is visiting a neighbour on another island.
    float festivalEnd;
    bool celebrating;
    internal void Welcome(float clock){
        if(Index>=0)festivalEnd=clock+19;
    }
    internal Islander Guest=>visitorId<0?null:people[visitorId];
    internal bool OffIsland {get;private set;}
    internal bool InWind {get;private set;}
    internal bool Sleeping {get;private set;}
    internal bool WaitingForBed {get;private set;}
    internal bool Passing=>scheduled && !OffIsland && !Sleeping && owner.Passing;
    internal bool GuestPassing=>caller.Passing;
    internal Islander WaitingForRoom=>Guest!=null && caller.Held?Guest:
        !Sleeping && !OffIsland && !atBench && owner.Held?Actor:null;
    internal bool BedTaken(HearthMap.House h)=>Sleeping && address==h;
    internal bool Chatting=>Guest!=null && !Speaking && moment.Chat &&
        (caller.distance<.05f || caller.Held && caller.distance<2.77f) &&
        (owner.distance<.05f || owner.Held && owner.distance<2.77f) && !Sleeping &&
        Vector3.Distance(Guest.Foot,Actor.Foot)>.96f;
    internal Vector3 GuidePoint=>OffIsland || Sleeping?address.At(Vector3.back*3.27f):Actor.Foot;
    internal Moment Today=>moment;
    internal bool Invited=>invited;
    internal bool AtWorkshop=>atBench;

    void HideGuest(){
        if(Guest!=null)Guest.root.gameObject.SetActive(false);
        caller.placed=false;
        visitorId=-1;
        ClearPhrase();
    }
    void EndDay(){
        festivalEnd=0;celebrating=false;
        HideGuest();
        if(!scheduled)return;
        if(Actor!=null){
            Actor.Wake();
            Actor.Equip(true);
        }
        scheduled=owner.placed=invited=Sleeping=OffIsland=InWind=atBench=restPose=rejoining=false;
        bedMotion=0;
        road=null;
    }
    void Escort(bool home){
        invited=true;escortHome=home;
        stayUntil=lastMinute+48;
        owner.placed=true;
        owner.distance=home?0:road.Length;
        atBench=!home;
        Actor.Equip(!home);
    }

    void FindRoad(Meadow world,HearthMap.House h,int revision){
        address=h;
        var known=roads[Index];
        if(known==null || known.revision!=revision){
            // A resident's own moving shapes must not close the workplace.
            bool active=Actor.root.gameObject.activeSelf;
            Actor.root.gameObject.SetActive(false);
            Physics.SyncTransforms();
            known=roads[Index]=new DayPath(lanes,world,Index,h,errands[Index].door,revision);
            Actor.root.gameObject.SetActive(active);
        }
        if(road!=null && owner.placed)owner.distance=owner.distance/road.Length*known.Length;
        road=known;
    }
    internal void Live(Meadow world,HearthMap.House h,float minute,float clock,float dt,Vector3 player,
                       Vector3? companion,bool usingBed,IslandSound sound,int revision=0,bool relocate=false){
        if(Actor==null || h==null || Speaking)return;
        bool jump=!scheduled || relocate || Abs(minute-lastMinute)>3 && Abs(minute-lastMinute)<DayPlan.Cycle-3;
        if(jump || road==null || road.revision!=revision && (atBench || AtResidence && Guest==null))
            FindRoad(world,h,revision);
        lastMinute=minute;
        moment=new Moment(Index,minute);
        scheduled=true;
        if(jump){
            owner.placed=atBench=invited=restPose=rejoining=false;
            HideGuest();
            Actor.Wake();
            bedMotion=0;
            var work=errands[Index];
            work.going=work.back=false;work.pause=6;
        }
        if(invited && (minute>=stayUntil || minute+48<stayUntil ||
           moment.InBed || moment.Travelling || moment.Abroad || moment.state==DayPlan.State.Hosting ||
           Horizontal(player,Actor.Foot)>11*11))invited=false;
        OffIsland=moment.Abroad;
        celebrating=clock<festivalEnd && !OffIsland && !moment.Travelling && !moment.WithGuest && !invited;
        Sleeping=moment.InBed && !celebrating;
        WaitingForBed=false;
        InWind=moment.wind>0;
        ClearPhrase();
        if(!moment.WithGuest && Guest!=null)HideGuest();
        if(Index==0)mat.SetVector(HandLamp,Vector4.zero);
        if(OffIsland){
            if(Actor.root.gameObject.activeSelf)Actor.root.gameObject.SetActive(false);
            owner.placed=atBench=false;
            Inside(false);
            Shader.SetGlobalVector(Steps,Vector4.zero);
            return;
        }
        if(!Actor.root.gameObject.activeSelf)Actor.root.gameObject.SetActive(true);
        bool shift=invited?!escortHome:moment.OnDuty;
        if(atBench && (!shift || !invited && moment.change-moment.time<9)){
            // Finish the short workshop errand before joining the main path.
            var work=errands[Index];
            work.going=work.back=false;work.pause=10;
            atBench=false;
            rejoining=true;
        }
        if(rejoining){
            var work=errands[Index];
            var gap=work.door-Actor.Foot;gap.y=0;
            if(!jump && gap.sqrMagnitude>.001f){
                if(!DayWalk.Crowded(Actor.Foot,player,1.29f) &&
                   (!companion.HasValue || !DayWalk.Crowded(Actor.Foot,companion.Value,1.29f)))
                    Actor.Advance(gap.normalized,work.door,1.12f,dt);
                return;
            }
            rejoining=false;
        }
        float target=invited?(escortHome?0:road.Length):moment.trip*(moment.Travelling?road.Landing:road.Length);
        if(celebrating && !shift)target=Min(road.Length,Max(target,6.27f));
        if(Sleeping && (!owner.placed || owner.distance<.035f)){
            Inside(true);
            Bedtime(h,clock,dt,player,companion,usingBed,jump,sound);
            return;
        }
        if(restPose){
            Actor.MoveHome(road.At(0),-h.origin.forward);
            restPose=false;
        }
        var bench=errands[Index].door;
        bool space=!DayWalk.Crowded(bench,player,1.32f) &&
            (!companion.HasValue || !DayWalk.Crowded(bench,companion.Value,1.32f));
        atBench=shift && (invited || moment.change-moment.time>=9) &&
            (owner.placed?owner.distance>=road.Length-.025f:space);
        if(atBench){
            if(!owner.placed)Actor.MoveHome(road.At(road.Length),facing[Index]);
            owner.distance=road.Length;owner.placed=true;
            Inside(false);Actor.Equip(true);
            if(jump)Physics.SyncTransforms();
            return;
        }
        var look=moment.WithGuest?h.origin.TransformDirection(new Vector3(.54f,0,-.84f)):-h.origin.forward;
        if(Guest!=null && caller.Held && Horizontal(Actor.Foot,Guest.Foot)>.1f)look=Toward(Actor.Foot,Guest.Foot);
        else if(target>=road.Length-.02f)look=facing[Index];
        else if(!moment.WithGuest && DayWalk.Crowded(Actor.Foot,player,3.8f) && Horizontal(Actor.Foot,player)>1)
            look=Toward(Actor.Foot,player);
        Actor.Equip(Showing==Page.Craft);
        owner.Walk(Actor,road,target,moment.wind,h,false,look,player,companion,dt,sound);
        InWind|=owner.Flying;
        Inside(owner.distance<3.23f);
        if(InWind)Shader.SetGlobalVector(Steps,Vector4.zero);
        if(moment.WithGuest)CallOn(h,clock,dt,player,companion,sound);
        if(jump || InWind || Sleeping)Physics.SyncTransforms();
    }

    void Bedtime(HearthMap.House h,float clock,float dt,Vector3 player,Vector3? friend,bool inUse,bool jump,IslandSound sound){
        owner.distance=0;owner.placed=true;
        atBench=false;
        Shader.SetGlobalVector(Steps,Vector4.zero);
        var pillow=h.At(new Vector3(-2.16f,.55f,.56f));
        bool occupied=inUse || DayWalk.Crowded(pillow,player,1.05f) ||
            friend.HasValue && DayWalk.Crowded(pillow,friend.Value,1.14f);
        WaitingForBed=occupied;
        float want=occupied?0:moment.sleep;
        float last=bedMotion;
        bedMotion=jump?want:MoveTowards(last,want,.42f*dt);
        if(!jump && (last>.52f)!=(bedMotion>.52f))
            sound?.Play(IslandSound.Fx.Cloth,pillow,.097f,7,.52f);
        restPose=true;
        if(bedMotion<=.34f){
            var seat=h.At(new Vector3(-1.02f,0,.44f));
            var q=Vector3.Lerp(road.At(0),seat,SmoothStep(0,1,bedMotion/.34f));
            var aim=h.origin.right;
            if(jump || last>.34f)Actor.MoveHome(q,aim);
            Actor.Equip(false);
            Actor.StepTo(q,bedMotion>last?seat:road.At(0),aim,Abs(last-bedMotion)>.0001f?1:0,dt);
            Actor.Pose(clock,dt,seat+Vector3.up*1.2f,false,0,false);
        }else Actor.Sleep(h,(bedMotion-.34f)/.66f,clock,mat);
        if(jump || bedMotion!=last)Physics.SyncTransforms();
    }
    void CallOn(HearthMap.House h,float clock,float dt,Vector3 player,Vector3? friend,IslandSound sound){
        var visit=moment.visit;
        bool arrived=visitorId!=visit.guest;
        var face=h.origin.TransformDirection(new Vector3(-.54f,0,.84f));
        if(arrived){
            HideGuest();
            visitorId=visit.guest;
            if(Guest==null){
                people[visitorId]=new Islander(visitorId,mat);
                Guest.Stand(road.At(road.Landing),face);
            }
            Guest.Wake();
            Guest.root.gameObject.SetActive(true);
            Guest.Equip(false);
        }
        var guest=Guest;
        float elapsed=moment.time;
        float distance=visit.ToGate(elapsed)*road.Landing;
        if(caller.Held && Horizontal(Actor.Foot,guest.Foot)>.1f)face=Toward(guest.Foot,Actor.Foot);
        caller.Walk(guest,road,distance,visit.Wind(elapsed),h,true,face,player,friend,dt,sound);
        if(Chatting)Exchange(visit,moment.day,(elapsed-visit.start)/DayPlan.Rate);
        bool speaking=Speaker==visitorId;
        float voice=guest.Speak(speaking?Said:null,speaking?PhraseAge:0,false,dt);
        guest.Meet(clock,dt,Actor.Face,Chatting,voice,false,10,player,friend);
        if(arrived || DayWalk.Crowded(guest.Foot,player,8) ||
           friend.HasValue && DayWalk.Crowded(guest.Foot,friend.Value,8))Physics.SyncTransforms();
    }
}
