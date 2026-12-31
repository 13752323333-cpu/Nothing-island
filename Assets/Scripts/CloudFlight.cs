using UnityEngine;

// The sky repeats continuously in both directions. The weather tile divides
// the wrap distance, so crossing a seam does not change the light or wind.
public sealed class CloudFlight {
    public const float Ceiling=480, HalfSpan=3072, Tile=768, Radius=13;
    public static readonly Vector3 Arrival=new Vector3(0,211,-43);
    public const int UpperStart=10;
    // Waypoints are free-standing harps, not checkpoints. Fly in either direction.
    public static readonly Vector3[] Harps={
        new Vector3(0,212,54),new Vector3(7,212,205),
        new Vector3(132,237,307),new Vector3(310,255,252),
        new Vector3(301,208,34),new Vector3(183,184,-154),
        new Vector3(8,207,-293),new Vector3(-215,239,-224),
        new Vector3(-293,204,-22),new Vector3(-213,221,178),
        // A second circuit climbs above the cloud sheet to seven gardens.
        new Vector3(-49,309,142),new Vector3(134,346,248),
        new Vector3(268,389,69),new Vector3(186,430,-159),
        new Vector3(-33,456,-286),new Vector3(-241,408,-182),
        new Vector3(-274,358,74)
    };
    public static Vector3 Normal(int i){
        if(i==0)return Vector3.forward;
        int first=i<UpperStart?0:UpperStart;
        int n=i<UpperStart?UpperStart:Harps.Length-first;
        return (Harps[first+(i-first+1)%n]-Harps[first+(i-first+n-1)%n]).normalized;
    }
    public static Vector3 Nearest(Vector3 q,Vector3 p,float repeat=Tile){
        q.x+=repeat*Mathf.Round((p.x-q.x)/repeat);
        q.z+=repeat*Mathf.Round((p.z-q.z)/repeat);
        return q;
    }
    public static Vector3 Fold(Vector3 p){
        if(Mathf.Abs(p.x)<=HalfSpan && Mathf.Abs(p.z)<=HalfSpan)return p;
        return Nearest(p,Vector3.zero,2*HalfSpan);
    }
    public static float Sky(float y)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(83,149,y));
    public static float TargetSpeed(float normal,float y,bool fast,float wind){
        return Mathf.Lerp(normal,Mathf.Lerp(fast?TravelPace.CloudQuick:TravelPace.Cloud,TravelPace.Wind,wind),Sky(y));
    }
    public float boost,bank;
    float cooldown;
    public void Reset(){boost=bank=cooldown=0;}
    public void Steer(ref Vector3 velocity,Vector3 move,float speed,float height,float acceleration,float dt){
        float sky=Sky(height);
        float steer=Vector3.Cross(velocity.normalized,move).y;
        float lean=-sky*Mathf.Clamp(steer*75,-29,29);
        bank=Mathf.Lerp(bank,lean,1-Mathf.Exp(-dt*4.8f));
        if(sky>0 && move.sqrMagnitude>.01f){
            // Turn on a curve while keeping the speed built up in a current.
            float signed=Vector3.SignedAngle(velocity,move,Vector3.up);
            float turn=sky*dt*133;
            velocity=Quaternion.Euler(0,Mathf.Clamp(signed,-turn,turn),0)*velocity;
        }
        velocity=Vector3.MoveTowards(velocity,move*speed,dt*Mathf.Lerp(acceleration,move.sqrMagnitude>.01f?33:54,sky));
    }
    public bool Cross(Vector3 previous,Vector3 now,float dt){
        cooldown=Mathf.Max(0,cooldown-dt);
        boost=Mathf.MoveTowards(boost,0,dt/4.6f);
        if(now.y<118){boost=0;return false;}
        if(cooldown>0)return false;
        var travel=now-previous;
        for(int i=0;i<Harps.Length;i++){
            var center=Nearest(Harps[i],now);
            var axis=Normal(i);
            float a=Vector3.Dot(previous-center,axis);
            float b=Vector3.Dot(now-center,axis);
            if(a*b>0 || Mathf.Abs(a-b)<.0001f)continue;
            // Intersect the swept segment, including at a low frame rate.
            var contact=previous+travel*(a/(a-b));
            if((contact-center).sqrMagnitude>Radius*Radius)continue;
            boost=1;cooldown=1.15f;
            return true;
        }
        return false;
    }
}

// Story powers are independent. A cloud visit and a bell encounter use
// different movement rules, even when both destinations are available.
internal static class FlightRules {
    internal const float Close=3.4f, CoastLimit=69f, PlateRadius=2.57f;
    internal static bool Free(RainStory story)=>story.Wander && story.Free(4);
    internal static float Height(RainStory story)=>story.Wander?15:LowFlight.Height;
    internal static bool Rider(RainStory story)=>story.Wander && story.Free(2);
    internal static bool Deep(RainStory story)=>story.Wander && story.Free(3);
    internal static bool Shatter(RainStory story)=>story.Wander && story.Free(1);
    internal static bool Star(RainStory story)=>story.Wander && story.Free(5);
    internal static bool BellVisit(RainStory story,bool letter)=>
        story.Awake && letter && !story.Healed;
    // The braid is bolted to the forward edge. Board from the open
    // half of the disk so the rider never has to cross its crossbar.
    internal static bool OnPlate(Vector3 flat)=>flat.z<=.43f &&
        flat.x*flat.x+flat.z*flat.z<=PlateRadius*PlateRadius+.001f;
    // After a duel the rider may be behind the rig. Route the marker
    // around the nearest column, then back across the open half of the deck.
    internal static Vector3 Boarding(Vector3 p){
        var origin=RainRitual.Start(p);
        var q=p-origin;
        if(q.z>.43f && (q.z>1.09f || Mathf.Abs(q.x)>3.43f)){
            float side=q.x>=0?1:-1;
            bool outside=Mathf.Abs(q.x)>4.91f;
            return origin+new Vector3(5.27f*side,0,outside?-1.39f:Mathf.Max(q.z,3.61f));
        }
        return origin+Vector3.back*1.15f;
    }
    // A walkable circular stage with a counterweighted inset. Only the plate
    // can move vertically. Once it leaves the deck the rider stays on it.
    internal static Vector3 BellStep(Vector3 p,Vector3 move,float dt,bool fight,bool holding,bool rise,bool sink){
        var origin=RainRitual.Start(p);
        var offset=p-origin;
        var flat=Vector3.ProjectOnPlane(offset,Vector3.up);
        bool lift=holding && !fight && OnPlate(flat);
        if(lift && (offset.y>.001f || rise))flat=Vector3.MoveTowards(flat,Vector3.zero,dt*2.6f);
        else flat=Vector3.ClampMagnitude(flat+Vector3.ProjectOnPlane(move,Vector3.up)*((fight?TravelPace.BellDodge:TravelPace.Walk)*dt),10);
        float target=lift?(rise?RainRitual.Knot(p).y-origin.y:sink?0:offset.y):0;
        return origin+flat+Vector3.up*Mathf.MoveTowards(offset.y,target,dt*6);
    }
}
