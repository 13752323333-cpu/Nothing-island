using UnityEngine;
using static UnityEngine.Mathf;

// Identity follows the animal, never a pooled renderer. The nine original rays
// keep their old indices so old saves, photographs and passenger packets work.
internal static class CloudSaddle {
    internal const int Upper=RayVoyage.Count, Parade=Upper+7, Shoal=Parade+6;
    internal const int Count=Shoal+RimSurface.Count*SkyShoal.Lanes*6;
    internal static bool Carp(int id)=>id>=Shoal || id>=Upper && id<Parade;
    internal static string Name(int id)=>Carp(id)?"云锦鲤":"云鳐";
    internal static int Livery(int id)=>id<Shoal?(id-Upper)%6:((id-Shoal)/6+5*((id-Shoal)%6))%6;
    internal static float Size(int id)=>id>=Shoal?1.92f:id>=Parade?.61f:id>=Upper?2.46f+.19f*(id%3):
        id%3==0?1.61f:id%3==1?.8f:.53f;
    internal static Vector3 Seat(int id,RayVoyage.Frame frame,bool rear){
        if(!Carp(id))return frame.Seat(rear && id<Upper);
        // The second seat is tucked against the left shoulder, clear of
        // the dorsal fin. Only the large garden guardians carry a pair.
        if(rear && id<Parade)
            return frame.center+frame.rotation*(new Vector3(-.241f,.317f,.063f)*frame.scale+Vector3.up*.016f);
        // Just ahead of the moving dorsal fin. The tail shader bends only
        // behind this station, so the rider doesn't slide with the fin beat.
        return frame.center+frame.rotation*new Vector3(0,.438f*frame.scale+.015f,.302f*frame.scale);
    }
    internal static RayVoyage.Frame FromSeat(int id,Vector3 anchor,Quaternion rotation,bool rear){
        var pose=new RayVoyage.Frame{scale=Size(id),rotation=rotation};
        pose.center=anchor-Seat(id,pose,rear);
        return pose;
    }
    internal static RayVoyage.Frame Orbit(int id,float time,Vector3 near){
        if(id<Upper)return RayVoyage.Sample(id,time,near);
        int n=id-Upper;
        // One adult keeps watch above each flower garden, clear of both its
        // roof and the harp. The family circles even when no tour is active.
        float a=time*(.147f-.004f*n)+n*2.39f;
        Vector3 centre=SkyIslands.Center(n+SkyIslands.HighGardens,near);
        var d=new Vector3(51*Cos(a),9*Cos(2*a),-42*Sin(a));
        return new RayVoyage.Frame{
            center=centre+new Vector3(51*Sin(a),35+4.5f*Sin(2*a),42*Cos(a)),
            rotation=Quaternion.LookRotation(d)*Quaternion.Euler(0,0,-10+6*Cos(a*3)),
            scale=Size(id)
        };
    }
    internal static RayVoyage.Frame Read(Transform body)=>new RayVoyage.Frame{
        center=body.position,rotation=body.rotation,scale=body.lossyScale.x
    };
    internal static int Closest(Vector3 p,float clock,ref float distance,bool carp,bool rear=false,SkyCaravan riders=null){
        int best=-1;
        for(int i=carp?Upper:0;i<(carp?Parade:Upper);i++){
            if(riders!=null && riders.OnCourse(i)<.98f)continue;
            var pose=Orbit(i,clock,p);
            float d=Vector3.Distance(Seat(i,pose,rear),p);
            if(d<distance){distance=d;best=i;}
        }
        return best;
    }
    internal static void Dress(Spirit player,RayVoyage.Frame mount,Vector3 anchor,float t){
        player.Put(anchor,mount.Heading,0,2,t,-100,riding:true);
        player.root.SetPositionAndRotation(anchor,mount.rotation);
    }
}

public sealed partial class RayVoyage {
    internal Frame Saddle {get;private set;}
    internal bool FreeHelm {get;private set;}
    internal bool MovingSeat=>Active && (FreeHelm || Index>=CloudSaddle.Parade);
    internal bool Fish=>CloudSaddle.Carp(Index);
    internal bool NeedsLift=>Active && Index>=CloudSaddle.Parade;
    internal float WaitTime {get;private set;}
    internal readonly SkyReins reins=new SkyReins();
    Frame boarding;
    SkyClearance approach;
    internal void Board(int id,Frame live){
        if((uint)id>=CloudSaddle.Count)throw new System.ArgumentOutOfRangeException(nameof(id));
        End();
        Index=id;boarding=Saddle=live;
    }
    internal void Summon(Vector3 anchor,float heading,bool rear){
        const int yearling=2;
        Board(yearling,CloudSaddle.FromSeat(yearling,anchor,Quaternion.Euler(0,heading,0),rear));
        Seated=true;Lead(rear,anchor,heading);reins.momentum=Vector3.zero;
    }
    void DropReins(){
        FreeHelm=false;WaitTime=0;approach=default;
        reins.Clear();
    }
    internal void Lead(bool rear,Vector3 p,float yaw){
        if(!Seated || FreeHelm)return;
        FreeHelm=true;
        reins.Take(Index,Saddle,p,yaw,rear);
    }
    Frame BoardFrame(float t,float dt,Vector3 p){
        if(!Seated)WaitTime+=dt;
        if(!NeedsLift)return Saddle=CloudSaddle.Orbit(Index,t,p);
        // A fish that has been following the player would otherwise try to
        // keep its normal 3 m safety distance right through the boarding.
        float amount=SmoothStep(0,1,Min(1,WaitTime/1.18f));
        var frame=boarding;
        frame.scale=Lerp(boarding.scale,CloudSaddle.Size(Index),amount);
        frame.rotation=Quaternion.Slerp(boarding.rotation,Quaternion.Euler(0,boarding.Heading,0),amount);
        frame.center+=Vector3.up*(1.28f*amount);
        return Saddle=frame;
    }
    internal void SetSeat(Vector3 p,bool rear){
        Saddle=CloudSaddle.FromSeat(Index,p,reins.Rotation,rear);
    }
}

// Movement and collision use a seat in world space. Roll and fin deformation
// happen about that point, not about the camera or the character's head.
internal sealed class SkyReins {
    internal Vector3 momentum;
    internal float Bank {get;private set;}
    internal float Pitch {get;private set;}
    internal float Heading {get;private set;}
    internal float Cool {get;private set;}
    internal float Pulse {get;private set;}
    internal float Speed=>momentum.magnitude;
    internal bool Braking {get;private set;}
    internal Quaternion Rotation=>Quaternion.Euler(Pitch,Heading,Bank);
    internal const float Recovery=4.5f;
    internal const float Floor=72,Cap=CloudFlight.Ceiling-1;
    internal void Clear(){
        Bank=Pitch=Cool=Pulse=Heading=0;Braking=false;momentum=Vector3.zero;
    }
    internal void Take(int id,RayVoyage.Frame saddle,Vector3 p,float yaw,bool rear){
        Clear();
        Heading=saddle.Heading;
        var e=saddle.rotation.eulerAngles;
        Pitch=Clamp(DeltaAngle(0,e.x),-27,27);Bank=Clamp(DeltaAngle(0,e.z),-26,26);
        momentum=(saddle.rotation*Vector3.forward)*7;
    }
    internal void Restart(float yaw){Clear();Heading=yaw;}
    internal void Refill(){Cool=0;}
    internal bool Signal(){
        if(Cool>0)return false;
        Cool=Recovery;Pulse=1;return true;
    }
    internal struct Input {
        internal Vector3 direction;
        internal float vertical;
        internal bool sprint,guide;
        internal float rush;
        internal SkyJourney.Sail sail;
        internal bool Held=>sprint || Abs(vertical)>.01f || direction.sqrMagnitude>.01f;
    }
    // Collision is checked at speed, including the core under the saddle.
    // Slide tangentially and allow the player to climb clear of an overhang.
    static Vector3 ClearTravel(Vector3 p,Vector3 move,float r,float drop,out bool blocked){
        float d=move.magnitude;
        blocked=false;
        if(d<.000001f)return move;
        Vector3 dir=move/d,from=p+Vector3.up*.19f,to=p-Vector3.up*drop;
        if(!Physics.CapsuleCast(from,to,r,dir,out var hit,d+.07f,IslandContact.Obstacles,QueryTriggerInteraction.Ignore))return move;
        blocked=true;
        var step=dir*Clamp(hit.distance-.08f,0,d);
        var skim=Vector3.ProjectOnPlane(move-step,hit.normal);
        float room=skim.magnitude;
        if(room>.0001f){
            if(Physics.CapsuleCast(from+step,to+step,r,skim/room,out var next,room+.07f,
                IslandContact.Obstacles,QueryTriggerInteraction.Ignore))skim*=Clamp01((next.distance-.08f)/room);
            step+=skim;
        }
        return step;
    }
    internal Vector3 Step(int id,float dt,Vector3 p,Input hand,float boost,bool collide=true,float floor=Floor,float limit=Cap){
        if(dt<=0)return p;
        bool fish=CloudSaddle.Carp(id);
        var horizontal=Vector3.ProjectOnPlane(hand.direction,Vector3.up);
        float push=Clamp01(horizontal.magnitude);
        bool burst=Pulse>.005f;
        if(push<.01f && (hand.sprint || burst || hand.rush>0 && !hand.guide)){
            horizontal=Quaternion.Euler(0,Heading,0)*Vector3.forward;push=1;
        }
        float yaw=push>.01f?Atan2(horizontal.x,horizontal.z)*Rad2Deg:Heading;
        float prior=Heading;
        float turnAid=hand.sail==SkyJourney.Sail.Turn?hand.rush:0;
        float liftAid=hand.sail==SkyJourney.Sail.Climb?hand.rush:0;
        float sailAid=hand.sail==SkyJourney.Sail.Gale?hand.rush:0;
        Heading=MoveTowardsAngle(Heading,yaw,dt*(fish?178:126)*(1+turnAid*.78f));
        float turn=DeltaAngle(prior,Heading)/dt;
        var forward=Quaternion.Euler(0,Heading,0)*Vector3.forward;
        float speed=hand.sprint? (fish?52:59):(fish?30:35);
        float power=Clamp01(Max(boost,Sin(PI*Pulse)));
        speed=Lerp(speed,fish?60:72,Max(power,hand.rush*.86f));
        speed=Lerp(speed,fish?70:74,sailAid);
        if(floor<Floor)speed*=.42f;
        float bend=Clamp01(1-Abs(DeltaAngle(Heading,yaw))/120);
        float climb=Clamp(hand.vertical,-1,1)*(fish?24:19)*(1+liftAid*.89f);
        if(fish && burst && Abs(hand.vertical)<.1f && !hand.guide)
            climb+=Sin(Pulse*PI)*24;
        Vector3 desired=forward*(push*speed*bend)+Vector3.up*climb;
        var flat=Vector3.ProjectOnPlane(momentum,Vector3.up);
        float lean=-Clamp(turn*.16f,-24,24)*InverseLerp(.2f,16,flat.magnitude);
        Bank=Lerp(Bank,lean,1-Exp(-dt*4));
        float lift=MoveTowards(momentum.y,desired.y,dt*(fish?60:45)*(1+1.1f*liftAid));
        float response=push<.05f?70:fish?67:53;
        flat=Vector3.MoveTowards(flat,desired-Vector3.up*climb,dt*response*(1+turnAid*1.15f+sailAid*.48f));
        Pitch=Lerp(Pitch,Clamp(-.64f*lift,-19,19),1-Exp(-dt*5));
        momentum=Vector3.ClampMagnitude(flat+Vector3.up*lift,74);
        var delta=momentum*dt;
        delta.y=Clamp(p.y+delta.y,Min(floor,p.y),Max(limit,p.y-dt*12))-p.y;
        float r=fish?.79f:Max(.76f,1.14f*CloudSaddle.Size(id));
        bool stop=false;
        var step=collide?ClearTravel(p,delta,r,fish?1.12f:r*1.22f,out stop):delta;
        Braking=stop && step.sqrMagnitude<delta.sqrMagnitude*.5f;
        momentum=step/dt;
        Cool=Max(0,Cool-dt);Pulse=Max(0,Pulse-dt/(fish?1.16f:1.6f));
        return CloudFlight.Fold(p+step);
    }
}
