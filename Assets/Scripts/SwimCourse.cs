using UnityEngine;
using static UnityEngine.Mathf;

// A school's authored path is its resting course. A passing swimmer creates
// a short-lived sideways deviation, followed by a slower return. Body
// clearance is independent of the camera and works with a second diver.
internal struct SwimCourse {
    Vector3 center,prior,veer,escape;
    Vector3 lastFeet;
    Vector3? lastGuest;
    float last;
    bool ready;
    static Vector3 Aside(Vector3 q,Vector3 feet,float reach,Vector3 fallback,bool level){
        var d=q-feet;
        d.y-=Clamp(d.y,.26f,1.77f);
        if(d.sqrMagnitude>=reach*reach)return default;
        if(level){
            reach=Sqrt(Max(0,reach*reach-d.y*d.y));
            d.y=0;
        }
        float dist=d.magnitude;
        return (dist>.001f?d/dist:fallback)*(reach-dist);
    }
    // A witness keeps its story site. A visitor coming straight down the
    // path should pass beside the animal, never herd it over a cliff.
    Vector3 Sidestep(Vector3 at,Vector3 goal,Vector3 feet,Vector3 prev,float dt,float reach,Vector3 side){
        var y=Vector3.up;
        var path=Vector3.ProjectOnPlane(feet-prev,y);
        float speed=path.magnitude/Max(.003f,dt);
        if(speed<.38f || speed>30)return default;
        float height=at.y-feet.y;
        if(height>reach+1.63f || height<.2f-reach)return default;
        var toward=Vector3.ProjectOnPlane(at-feet,y);
        var dir=path.normalized;
        float along=Vector3.Dot(toward,dir);
        if(along<-.12f || along>reach+speed*.38f)return default;
        var across=Vector3.Cross(y,dir);
        float d=Vector3.Dot(toward,across);
        if(Abs(d)>=reach+.23f)return default;
        float flank=Vector3.Dot(at-goal,across);
        if(Abs(d)<.18f)d=Abs(flank)>.16f?flank:Vector3.Dot(side,across);
        if(Abs(d)<.001f)d=Vector3.Dot(side,dir);
        float force=1-SmoothStep(0,1,InverseLerp(reach,speed*.38f+reach,along));
        float delta=reach+.24f-Abs(Vector3.Dot(toward,across));
        return across*(Sign(d)*force*delta);
    }
    static bool Clear(Vector3 center,float radius)=>!Physics.CheckSphere(center,radius,
        IslandContact.Obstacles,QueryTriggerInteraction.Ignore);
    static Vector3 Slide(Vector3 from,Vector3 to,float radius,Vector3 side,bool level){
        var v=to-from;
        float d=v.magnitude;
        if(d<.0001f || !Physics.SphereCast(from,radius,v/d,out var hit,d+.026f,
            IslandContact.Obstacles,QueryTriggerInteraction.Ignore))return to;
        var normal=hit.normal;
        if(level){normal.y=0;normal.Normalize();}
        var tangent=Vector3.ProjectOnPlane(v,normal);
        if(tangent.sqrMagnitude<.36f*d*d){
            var exit=Vector3.Cross(Vector3.up,normal);
            if(!level)exit+=Vector3.up*.84f;
            if(Vector3.Dot(side,exit)<0)exit=-exit;
            tangent+=exit*(.62f*d);
        }
        var along=from+Vector3.ClampMagnitude(tangent+normal*.017f,d);
        return Clear(along,radius)?along:from;
    }
    internal Vector3 Follow(float t,Vector3 goal,Vector3 feet,Vector3? guest,
        Vector3 side,float radius,float trunk,bool level=false,Vector3? eye=null,bool shore=false){
        float dt=t-last;
        bool warp=!ready || dt<0 || dt>.32f;
        float limit=radius+.82f;
        Vector3 now=warp?goal:center;
        var facing=warp?Vector3.zero:Vector3.ClampMagnitude((goal-prior)*(.16f/Max(.006f,dt)),.93f);
        var aim=now+facing;
        Vector3 push=Aside(aim,feet,limit+.92f,side,level);
        if(guest.HasValue)push+=Aside(aim,guest.Value,limit+.92f,side,level);
        if(eye.HasValue){
            var sight=feet+Vector3.up*1.12f-eye.Value;
            var d=now-eye.Value;
            d-=sight*Clamp01(Vector3.Dot(d,sight)/Max(.001f,sight.sqrMagnitude));
            if(d.sqrMagnitude<limit*limit)push+=d.normalized*(limit-d.magnitude)*.72f;
        }
        // Break away before swimmers on opposite sides close the gap.
        // Retain that direction through the squeeze, even as they cross.
        if(guest.HasValue){
            var line=guest.Value-feet;line.y=0;
            float across=Vector3.Dot(now-feet,line)/Max(.001f,line.sqrMagnitude);
            if(across>.03f && across<.97f && line.sqrMagnitude>1 &&
                (now-feet-Vector3.up).sqrMagnitude<(limit+3)*(limit+3) &&
                (now-guest.Value-Vector3.up).sqrMagnitude<(limit+3)*(limit+3)){
                var exit=Vector3.Cross(Vector3.up,line).normalized;
                float dist=Vector3.Dot(exit,now-feet);
                if(Abs(dist)<limit+.71f){
                    float sign=Abs(dist)>.17f?dist:Vector3.Dot(exit,escape);
                    escape=exit*(sign<0?-1:1);
                    push+=escape*(limit+3-Abs(dist));
                }
            }
        }
        if(shore && !warp){
            var step=Sidestep(now,goal,feet,lastFeet,dt,limit,side);
            if(guest.HasValue && lastGuest.HasValue){
                var other=Sidestep(now,goal,guest.Value,lastGuest.Value,dt,limit,side);
                if(other.sqrMagnitude>step.sqrMagnitude)step=other;
            }
            if(step.sqrMagnitude>.001f){
                // Use a single flank through a narrowing two-person gap.
                var shift=Vector3.ProjectOnPlane(now-goal,Vector3.up);
                push=Vector3.Lerp(push,shift+step,InverseLerp(0,.41f,step.magnitude));
            }
            push=Vector3.ClampMagnitude(push,limit+.63f);
        }
        if(level)push.y=0;
        veer=warp?push:Vector3.Lerp(veer,push,1-Exp(-dt*(push.sqrMagnitude>.003f?8:3.4f)));
        var next=warp?goal+veer:Vector3.MoveTowards(now,goal+veer,dt*14);
        if(level)next.y=warp?goal.y:MoveTowards(now.y,goal.y,dt*4.2f);
        if(!warp && trunk>0)next=Slide(now,next,trunk,side,level);
        // Never choose a return stroke through a pursuer. A bound on the
        // heading change keeps the centre on its original side of contact.
        if(!warp){
            var repel=Aside(now,feet,limit,side,level);
            if(guest.HasValue)repel+=Aside(now,guest.Value,limit,side,level);
            if(repel.sqrMagnitude>.000001f){
                float contact=Vector3.Dot(next-now,repel)/repel.sqrMagnitude;
                if(contact<1)next+=repel*(1-contact);
            }
        }
        // In a squeeze, solve against both capsules. Prefer the animal's
        // previous side of the gap. A full-radius sidestep in one frame is
        // very visible on a broad ray even when the overlap is microscopic.
        for(int pass=0;pass<10;pass++){
            var a=Aside(next,feet,limit,side,level);next+=a;
            if(!guest.HasValue)break;
            var b=Aside(next,guest.Value,limit,side,level);next+=b;
            if(a.sqrMagnitude+b.sqrMagnitude<.00001f)break;
            if(pass==2 && Vector3.Dot(a,b)<-.0001f){
                var exit=Vector3.Cross(Vector3.up,guest.Value-feet).normalized;
                if(exit.sqrMagnitude<.1f)exit=side;
                float relief=Min(limit*.24f,2*(a.magnitude+b.magnitude));
                next+=exit*(Vector3.Dot(now-feet,exit)<0?-relief:relief);
            }
        }
        // Preserve velocity continuity even when the two safety margins
        // meet. The normal escape speed is higher than a full sprint. A
        // teleported player must instead get immediate clearance.
        if(!warp && (feet-lastFeet).sqrMagnitude<4 && (!guest.HasValue ||
            lastGuest.HasValue && (guest.Value-lastGuest.Value).sqrMagnitude<4))
            next=Vector3.MoveTowards(now,next,Max(0,dt)*18.3f);
        lastFeet=feet;lastGuest=guest;
        if(trunk>0 && !Clear(next,trunk)){
            // Pick a clear point close to the preceding pose rather than
            // skipping a wall to rejoin the school on its far side.
            float speed=warp?6:Max(.08f,19.4f*dt);
            for(int k=0;k<23;k++){
                var dir=Quaternion.AngleAxis(k*137.51f,Vector3.up)*side;
                if(!level)dir.y=k%3==0?1.38f:.23f;
                var attempt=next+dir*(trunk*(.71f+.29f*k)+.043f);
                var alt=now+Vector3.ClampMagnitude(attempt-now,speed);
                if(Aside(alt,feet,limit,side,level).sqrMagnitude>.0001f ||
                    guest.HasValue && Aside(alt,guest.Value,limit,side,level).sqrMagnitude>.0001f)continue;
                if(Clear(alt,trunk)){next=alt;break;}
            }
        }
        center=next;prior=goal;last=t;ready=true;
        return next;
    }
}
