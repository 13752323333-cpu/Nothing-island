using UnityEngine;
using static UnityEngine.Mathf;

// Remember the height of the feet above the island or water, not the
// world Y at takeoff. Nearby props may lift the capsule but not its set point.
internal sealed class LowFlight {
    internal const float Height=5;
    internal float LimitHeight=Height;
    const float Clearance=.64f,FollowRate=5.9f;
    readonly CharacterController body;
    readonly IslandPools pools;
    float datum,clearance,glideY,pace;
    bool manual,turning;
    internal bool Wings { get; private set; }

    internal LowFlight(CharacterController capsule,IslandPools water){
        body=capsule;pools=water;
    }
    internal void Reset(Vector3 p){
        datum=pools.FlightFloor(p);
        if(datum< -90)datum=Min(FlightRules.CoastLimit-LimitHeight,p.y-LimitHeight);
        clearance=Clamp(p.y-datum,0,LimitHeight);glideY=p.y;pace=1;manual=turning=Wings=false;
    }

    // Look only a short distance above the soil for steps and roots. A
    // branch over the trail must not pull the traveller up into the canopy.
    float Support(Vector3 p,float soil){
        if(soil< -90)return -100;
        Vector3 head=p;head.y=soil+1.48f;
        if(Physics.Raycast(head,Vector3.down,out var hit,2.13f,1<<IslandContact.Layer,
            QueryTriggerInteraction.Ignore) && hit.normal.y>.58f)
            return Max(soil,hit.point.y);
        return soil;
    }
    float Ahead(Vector3 p,float margin)=>Support(p,pools.FlightFloor(p))+margin;
    float Limit(Vector3 p,Vector3 velocity,float seconds){
        float ground=pools.FlightFloor(p+velocity*seconds);
        return ground< -90?FlightRules.CoastLimit:ground+LimitHeight+FollowRate*seconds;
    }

    internal Vector3 Step(Vector3 velocity,float dt,bool rise,bool sink,ref bool grounded,ref float up,bool sit){
        var p=body.transform.position;
        if(dt<=0)return p;
        bool moving=velocity.sqrMagnitude>.01f;
        var lake=pools.At(p);
        bool wet=lake!=null && p.y<=lake.level+.13f;
        if(wet && !sink)velocity=lake.SurfaceDrift(p,velocity,rise);
        if(grounded && !rise && !moving && !wet){up=0;return p;}
        var soil=pools.FlightFloor(p);
        bool overWater=lake!=null && (soil<=lake.level || p.y<soil-.5f);
        bool dive=sink && !rise && overWater;
        bool land=(sit || sink && !rise && !moving) && !overWater;
        if(rise)Wings=true;
        else if(wet || grounded)Wings=false;
        if(soil>-90)datum=soil;
        float cap=datum+LimitHeight;
        // Follow ordinary grades immediately. Clamp the contribution of a
        // single ledge and let the spring take up the remaining difference.
        float carry=0;
        float target,smooth=.22f;
        if(dive || wet && !rise){
            // Buoyancy is confined to the water. Holding Space can carry us
            // through the surface without touching down and relaunching.
            target=dive?lake.level-6:lake.level+.025f;
            smooth=dive?.17f:.31f;
            manual=turning=dive && !wet;
        }else if(land){
            target=p.y-1;
            float surface=IslandContact.Surface(p,.06f);
            if(surface>-90)target=Max(target,surface-.045f);
            smooth=.16f;manual=turning=true;
        }else{
            float support=Support(p,soil);
            float low=support+Clearance;
            if(moving){
                // Measure speed along a steep incline rather than forcing
                // the capsule straight into it at the flat-ground speed.
                float ahead=pools.FlightFloor(p+velocity*.36f);
                float climb=soil>-90 && ahead>-90?(ahead-soil)/.36f:0;
                float slope=Max(0,Abs(climb)/3.4f-1);
                float ease=1/Sqrt(1+slope*slope);
                if((climb>0 && p.y>ahead+Clearance) || (climb<0 && manual && p.y<ahead+LimitHeight))ease=1;
                pace=Lerp(pace,Max(.52f,ease),1-Exp(-dt*12));
                velocity*=pace;
                if((manual || rise || sink) && soil>-90){
                    float nextSoil=pools.FlightFloor(p+velocity*dt);
                    if(nextSoil>-90)carry=Clamp(nextSoil-soil,-FollowRate*dt,FollowRate*dt);
                }
                // Anticipate only descents steeper than the capsule can follow.
                if(rise || manual || p.y>cap-1.6f){
                    cap=Min(cap,Limit(p,velocity,.11f));
                    cap=Min(cap,Limit(p,velocity,.24f));
                    cap=Min(cap,Limit(p,velocity,.38f));
                    cap=Min(cap,Limit(p,velocity,.56f));
                    cap=Max(cap,support+.38f);
                }
                low=Max(low,Ahead(p+velocity*.115f,.53f));
                low=Max(low,Ahead(p+velocity*.24f,.35f));
                low=Max(low,Ahead(p+velocity*.36f,.02f));
            }else pace=1;
            if(rise || sink){
                manual=turning=true;
                target=rise?cap:Max(low-.3f,p.y-2);
                smooth=.17f;
            }else{
                if(turning){
                    clearance=Clamp(p.y-datum,0,LimitHeight);
                    up=0;turning=false;
                }
                if(manual){
                    target=datum+clearance;
                    // Passing roots cannot permanently raise the set point.
                    if(moving)target=Max(target,p.y<support+.21f?low:low-.28f);
                    target=Min(target,cap);
                }else{
                    // Walking has its own narrow glide band. Retain the
                    // step-up clearance until the capsule clears the root.
                    if(support>-90)glideY=Min(glideY,support+1.06f);
                    target=glideY=Min(Max(glideY,low),cap);
                }
                if(target<p.y)smooth=.35f;
            }
            if(p.y>cap && !sink)smooth=.14f;
        }
        float speed=dive?3.95f:wet && !rise?2.2f:moving && (!manual || target<p.y)?FollowRate:5;
        // Slow commanded climbs and dives. Leave automatic clearance
        // and flotation free to follow abrupt terrain changes.
        if(rise || sink && (dive || !wet))speed*=TravelPace.Vertical;
        float y=SmoothDamp(p.y,target,ref up,smooth,speed,dt);
        if(!dive && !wet && !land && y>p.y)y=Min(y,Max(p.y,cap));
        y+=carry;
        var delta=velocity*dt;
        delta.y=y-p.y;
        int count=Max(1,CeilToInt(delta.magnitude/.14f));
        CollisionFlags flags=CollisionFlags.None;
        for(int j=0;j<count;j++)flags|=body.Move(delta/count);
        var next=body.transform.position;
        if((flags&CollisionFlags.Above)!=0 && up>0){
            up=0;glideY=Min(glideY,next.y);
        }
        bool supported=(flags&CollisionFlags.Below)!=0 && !wet && !rise;
        if(supported && up<0)up=0;
        grounded=supported && !moving && !dive;
        if(grounded){manual=turning=Wings=false;glideY=next.y;}
        return next;
    }
}

// A spring on the follow pivot leaves mouse input and collision checks
// immediate. Teleports and authored shots start from their own camera pose.
internal struct LowView {
    float y,speed;
    bool active;
    internal Vector3 Follow(Vector3 focus,float dt,bool enabled){
        if(!enabled || !active || Abs(y-focus.y)>3.5f){
            active=enabled;speed=0;y=focus.y;
        }else if(dt>0){
            y=SmoothDamp(y,focus.y,ref speed,.145f,12,dt);
            y=Clamp(y,focus.y-.68f,focus.y+.68f);
        }
        focus.y=y;return focus;
    }
}
