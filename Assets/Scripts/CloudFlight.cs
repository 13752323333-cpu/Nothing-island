using UnityEngine;

// The sky repeats continuously in both directions. The weather tile divides
// the wrap distance, so crossing a seam does not change the light or wind.
public sealed class CloudFlight {
    public const float Ceiling=340, HalfSpan=1536, Tile=768, Radius=13;
    public static readonly Vector3 Arrival=new Vector3(0,211,-43);
    // Waypoints are free-standing harps, not checkpoints. Fly in either direction.
    public static readonly Vector3[] Harps={
        new Vector3(0,212,54),new Vector3(7,212,205),
        new Vector3(132,237,307),new Vector3(310,255,252),
        new Vector3(301,208,34),new Vector3(183,184,-154),
        new Vector3(8,207,-293),new Vector3(-215,239,-224),
        new Vector3(-293,204,-22),new Vector3(-213,221,178)
    };
    public static Vector3 Normal(int i){
        if(i==0)return Vector3.forward;
        return (Harps[(i+1)%Harps.Length]-Harps[(i+Harps.Length-1)%Harps.Length]).normalized;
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
        return Mathf.Lerp(normal,Mathf.Lerp(fast?59:34,77,wind),Sky(y));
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

// Seven seas open the last encounter. Only the saved answer at the old
// door opens free flight, independently of the co-op partner and seeds.
internal static class FlightRules {
    internal const float Close=3.4f, LowHeight=8f, CoastLimit=69f;
    internal static bool Free(RainStory story)=>story.HomeAnswered;
    internal static bool BellVisit(RainStory story,bool letter)=>
        story.Clear && letter && !story.Healed;
    internal static float Ceiling(RainStory story,float ground){
        if(Free(story))return CloudFlight.Ceiling;
        // The chart uses -100 for gaps between shores. Never follow a tree,
        // roof or another elevated collider upwards when holding Space.
        return Mathf.Min(CoastLimit,(ground> -90?ground:0)+LowHeight);
    }

    // The bell is a local stage, never a launch point. The loop still needs
    // to catch the player, and the ten-metre pull remains under player control.
    internal static Vector3 BellStep(Vector3 p,Vector3 move,float dt,bool fight,bool holding,bool rise,bool sink){
        var origin=RainRitual.Start(p);
        var offset=p-origin;
        var flat=Vector3.ProjectOnPlane(offset,Vector3.up);
        flat=Vector3.ClampMagnitude(flat+move*((fight?9:6)*dt),10);
        float target=fight?(rise?2.5f:sink?-2.5f:0):
            holding?(rise?RainRitual.Knot(p).y-origin.y:sink?0:offset.y):0;
        return origin+flat+Vector3.up*Mathf.MoveTowards(offset.y,target,dt*6);
    }
}
