using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

// Holding F follows a wind line. Never press a bell, spend a boost, or
// complete a rescue on the player's behalf. Releasing F gives control back.
internal sealed class SkyHelm {
    int trip=-1,stage=-1;
    SkyClearance clearance;
    internal void Reset(){trip=stage=-1;clearance=default;}
    // The opening is directional. If travelling backwards or approaching
    // edge-on, show a point on the correct side before aiming at the ring.
    internal static Vector3 Line(SkyJourney trip,Vector3 p,float clock,out bool reverse){
        var q=trip.Goal(p,clock);
        reverse=false;
        if(!trip.Race)return q;
        var n=trip.Normal;
        float front=Dot(p-q,n);
        float side=ProjectOnPlane(p-q,n).magnitude;
        reverse=front>=-.01f || side>10 && side>Max(0,-front)*.86f;
        return reverse?q-n*34:q;
    }
    internal void Aim(SkyJourney path,Vector3 p,float t,SkyReins drive,int id,float dt,ref SkyReins.Input input){
        if(path.Id!=trip || path.Step!=stage){
            Reset();trip=path.Id;stage=path.Step;
        }
        Vector3 target=Line(path,p,t,out bool reverse);
        float lift=CloudSaddle.Carp(id)?24:19;
        bool divert=clearance.Route(p,ref target,dt,drive.Braking,false);
        var next=target-p;
        float altitude=next.y;
        float desired=Clamp(altitude*2.11f,-lift,lift);
        input.vertical=desired/lift;
        input.guide=true;
        var flat=ProjectOnPlane(next,up);
        float dx=flat.magnitude;
        float pace=input.sprint?(CloudSaddle.Carp(id)?52:59):(CloudSaddle.Carp(id)?30:35);
        bool racing=path.Race && !reverse && !divert;
        float speed=Min(pace,Sqrt(75*dx));
        if(racing){
            speed=Max(18,speed);
            if(dx<18 && Abs(altitude)<6){
                flat+=ProjectOnPlane(path.Normal,up).normalized*4;
            }
        }else speed=Min(speed,dx*2.02f);
        if(Abs(altitude)>7)speed=Min(speed,dx*lift/(Abs(altitude)+4));
        if(divert)speed=Min(speed,32);
        float azimuth=Atan2(flat.x,flat.z)*Rad2Deg;
        float angle=Abs(DeltaAngle(drive.Heading,azimuth));
        if(angle>54)speed=Min(9,speed);
        if(speed>.02f && flat.sqrMagnitude>.0001f)
            input.direction=flat.normalized*Max(.08f,speed/pace);
        else {input.direction=zero;input.sprint=false;}
    }
}

// Probe a corridor ahead even before a large island's keel comes into view.
// Choose a side once; never warp the rider past the obstruction. The sweeps
// in SkyReins and RayVoyage remain authoritative on every simulation step.
internal struct SkyClearance {
    Vector3 via;
    float nextCheck,expiry,stopped;
    static float Reach(Vector3 a,Vector3 b,float width){
        var d=b-a;return IslandContact.Reach(a,d.normalized,d.magnitude,width);
    }
    internal bool Route(Vector3 p,ref Vector3 goal,float dt,bool stuck,bool boarding){
        stopped=stuck?stopped+dt:Max(0,stopped-dt*.58f);
        expiry-=dt;nextCheck-=dt;
        if(expiry>0){
            var q=CloudFlight.Nearest(via,p,2*CloudFlight.HalfSpan);
            if(stopped<.26f && (q-p).sqrMagnitude>(boarding?10:82)){
                goal=q;return true;
            }
            expiry=nextCheck=0;
        }
        bool escape=stopped>.17f;
        if(nextCheck>0 && !escape)return false;
        nextCheck=.16f;stopped=0;
        var offset=up*(boarding?.86f:-.69f);
        var start=p+offset;
        var path=goal-p;
        float length=path.magnitude;
        if(length<(boarding?2:9))return false;
        float width=boarding?1.17f:3.71f;
        float clear=Reach(start,goal+offset,width);
        if(!escape && clear>=length-.1f)return false;
        var axis=path/length;
        var side=Cross(up,axis);
        if(side.sqrMagnitude<.002f)side=right;
        side.Normalize();
        var vertical=Cross(axis,side);
        float best=float.PositiveInfinity;
        for(int j=0;j<3;j++){
            float span=j==0?26:j==1?47:75;
            var basePoint=start+axis*(escape?-14:Min(length*.8f,clear+9));
            for(int k=0;k<8;k++){
                float a=PI*k*.25f;
                var option=basePoint+span*(side*Cos(a)+vertical*Sin(a));
                if(option.y>SkyReins.Cap-1 || option.y<SkyReins.Floor+1)continue;
                float first=(option-start).magnitude,second=(goal+offset-option).magnitude;
                float cost=first+second+Abs(start.y-option.y)*.36f;
                if(cost>=best || Reach(start,option,width)<first-.1f)continue;
                float tail=Reach(option,goal+offset,width);
                if(tail<second-.1f)cost+=115+second-tail;
                if(cost>=best)continue;
                best=cost;via=option-offset;
            }
            if(best<length+85)break;
        }
        if(float.IsPositiveInfinity(best))return false;
        expiry=Clamp(Distance(p,via)/(boarding?32:19)+1.3f,1,8);
        goal=via;
        return true;
    }
}
