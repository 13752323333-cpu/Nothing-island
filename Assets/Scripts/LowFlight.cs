using UnityEngine;
using static UnityEngine.Mathf;

// Chapter flight holds a world-space altitude. Only the island and open water
// set the ceiling. Roots, props, the player and other colliders cannot raise it.
internal sealed class LowFlight {
    internal const float Height=5;
    const float Clearance=.64f;
    readonly CharacterController body;
    readonly IslandPools pools;
    float datum,hold,pace;
    bool manual,turning;
    internal bool Wings { get; private set; }

    internal LowFlight(CharacterController capsule,IslandPools water){
        body=capsule;pools=water;
    }
    internal void Reset(Vector3 p){
        datum=pools.FlightFloor(p);
        if(datum< -90)datum=Min(FlightRules.CoastLimit-Height,p.y-Height);
        hold=p.y;pace=1;manual=turning=Wings=false;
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
    float Limit(Vector3 p,float soon){
        float ground=pools.FlightFloor(p);
        return ground< -90?FlightRules.CoastLimit:ground+Height+soon;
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
        float cap=Min(FlightRules.CoastLimit,datum+Height);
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
                if((climb>0 && p.y>ahead+Clearance) || (climb<0 && manual && p.y<ahead+Height))ease=1;
                pace=Lerp(pace,Max(.52f,ease),1-Exp(-dt*12));
                velocity*=pace;
                // Start descending before the edge of a bridge or a long
                // downslope. A nearly level path should keep the same Y.
                if(rise || manual || p.y>cap-1.6f){
                    cap=Min(cap,Limit(p+velocity*.11f,0));
                    cap=Min(cap,Limit(p+velocity*.24f,0));
                    cap=Min(cap,Limit(p+velocity*.38f,.12f));
                    cap=Min(cap,Limit(p+velocity*.56f,.82f));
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
                // Latch once on release. Do not integrate a 'gravity' term or
                // constantly rebase this height on tiny changes of support.
                if(turning){hold=p.y;up=0;turning=false;}
                if(!manual && support>-90)hold=Min(hold,support+1.06f);
                if(!manual || moving && p.y<support+.21f)hold=Max(hold,low);
                else if(moving)hold=Max(hold,low-.28f);
                hold=Min(hold,cap);
                target=hold;
                if(target<p.y)smooth=.35f;
            }
            if(p.y>cap && !sink)smooth=.14f;
        }
        float speed=dive?3.95f:wet && !rise?2.2f:moving && (!manual || target<p.y)?5.9f:5;
        // Slow commanded climbs and dives. Leave automatic clearance
        // and flotation free to follow abrupt terrain changes.
        if(rise || sink && (dive || !wet))speed*=TravelPace.Vertical;
        float y=SmoothDamp(p.y,target,ref up,smooth,speed,dt);
        if(!dive && !wet && !land && y>p.y)y=Min(y,Max(p.y,cap));
        var delta=velocity*dt;
        delta.y=y-p.y;
        int count=Max(1,CeilToInt(delta.magnitude/.14f));
        CollisionFlags flags=CollisionFlags.None;
        for(int j=0;j<count;j++)flags|=body.Move(delta/count);
        var next=body.transform.position;
        if((flags&CollisionFlags.Above)!=0 && up>0){
            up=0;hold=Min(hold,next.y);
        }
        bool supported=(flags&CollisionFlags.Below)!=0 && !wet && !rise;
        if(supported && up<0)up=0;
        grounded=supported && !moving && !dive;
        if(grounded){manual=turning=Wings=false;hold=next.y;}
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
