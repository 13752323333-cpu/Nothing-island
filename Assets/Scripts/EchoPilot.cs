using UnityEngine;
using static UnityEngine.Mathf;

// The island capsule follows the bed on foot. Space lifts the traveller
// over the pools, Shift lowers them back onto the path.
internal sealed class EchoPilot {
    readonly EchoGrotto room;
    internal readonly EchoPassage plan;
    internal readonly SpiritMotor motor;
    internal float yaw,pitch,face;
    internal Vector3 Local=>motor.Feet-EchoGrotto.Origin;
    internal float Speed {get;private set;}
    internal float Floor {get;private set;}
    Vector3 velocity,arm,last;
    float boom,lift,shoulder;
    internal bool Drifting {get;private set;}
    internal bool Catchable=>lift>0 && plan.InWind(Local);
    internal bool OnFoot=>lift<=.001f && Abs(Local.y-Floor)<.27f;
    internal float Pace(bool quick)=>OnFoot?FootTravel.Speed(quick):quick?9.5f:5.35f;
    internal EchoPilot(EchoGrotto cave,IslandPools pools){
        room=cave;
        plan=cave.plan;
        motor=new SpiritMotor(cave.Owner.transform,pools);
        Reset();
    }
    internal void Reset(){
        Drifting=false;
        float z=Max(0,EchoPassage.Depth(plan.Stage)-28);
        var start=plan.Ground(0,z);
        Floor=start.y;
        motor.Reset(EchoGrotto.Origin+start);
        var dir=plan.Ground(0,z+11)-start;
        yaw=face=Atan2(dir.x,dir.z)*Rad2Deg;pitch=7.5f;
        velocity=arm=Vector3.zero;Speed=lift=boom=shoulder=0;
    }
    // Steer through the existing capsule, bed, walls and camera sweep. F is
    // voluntary and releasing it (or descending) immediately returns control.
    void Drift(Vector3 p,ref Vector3 wish,ref float vertical,float dt,bool held){
        bool active=Drifting;
        float left=plan.WindEnd-p.z;
        Drifting=held && vertical>=0 && plan.HasWind && left>.58f && (active || Catchable);
        if(!Drifting){
            if(active)velocity=Vector3.ClampMagnitude(velocity,5.35f);
            return;
        }
        float z=p.z+Min(3.2f,left);
        var direction=new Vector3(plan.Spine(z)-p.x,0,z-p.z).normalized;
        wish=direction*Min(17.6f,left*5.6f);
        lift=MoveTowards(lift,2.46f,dt*2.8f);
        vertical=0;
    }
    internal void Move(Vector3 wish,float vertical,float dt,bool wind=false){
        var p=Local;
        float z=Clamp(p.z,EchoPassage.Start+2,EchoPassage.End-2);
        if(!float.IsFinite(p.x) || !float.IsFinite(p.y) || !float.IsFinite(p.z) ||
            Abs(p.x-plan.Spine(z))>plan.Radius(z)+2 || Abs(z-p.z)>3 || p.y<plan.Rise(z)-3){
            Reset();return;
        }
        if(wind || Drifting)Drift(p,ref wish,ref vertical,dt,wind);
        lift=Clamp(lift+vertical*dt*3.1f,0,3.55f);
        velocity=lift>0?Vector3.Lerp(velocity,wish,1-Exp(-dt*10.8f)):
            FootTravel.Accelerate(velocity,wish.normalized,wish.magnitude,dt);
        var goal=p+velocity*dt;
        goal.z=Clamp(goal.z,EchoPassage.Start+2,EchoPassage.End-2);
        float shore=plan.Radius(goal.z)-1;
        float offset=Clamp(goal.x-plan.Spine(goal.z),-shore,shore);
        var bed=plan.Ground(offset,goal.z);
        Floor=Max(bed.y,plan.Rise(goal.z)-.3f);
        goal.x=bed.x;
        goal.y=MoveTowards(p.y,Floor+(lift>0?lift:-.065f),dt*4.6f);
        var moved=motor.Displace(goal-p)-EchoGrotto.Origin-p;
        moved.y=0;
        Speed=Lerp(Speed,Min(10,moved.magnitude/Max(dt,.001f)),1-Exp(-dt*9));
        if(moved.sqrMagnitude>1e-5f)
            face=LerpAngle(face,Atan2(moved.x,moved.z)*Rad2Deg,1-Exp(-dt*12));
    }
    internal void Compose(Camera camera,Spirit hero,float time,float dt){
        var point=motor.Feet;
        bool grounded=OnFoot;
        float surface=grounded?IslandContact.Surface(point,.54f):Floor;
        hero.Put(point,face,Speed,grounded?0:1,time,surface,onFoot:grounded);
        room.Shadow(Local);
        Shader.SetGlobalVector("_Traveller",point);
        Shader.SetGlobalFloat("_Breeze",time);
        Frame(camera,dt);
    }
    internal void Frame(Camera camera,float dt){
        var point=motor.Feet;
        camera.fieldOfView=63;
        var focus=point+Vector3.up*1.51f;
        // Ease across the right shoulder as the tunnel opens. The wing used to
        // hide the middle lamp from directly in front. Sweep the full offset
        // boom against the existing hull; never displace an already safe eye.
        var view=Quaternion.Euler(pitch,yaw,0);
        float open=VistaFade.Rise(7.3f,13.6f,plan.Radius(Local.z));
        shoulder=Lerp(shoulder,.342f*open,boom<=0?1:1-Exp(-dt*6));
        var back=view*(Vector3.back+Vector3.right*shoulder).normalized;
        var eye=IslandContact.FollowPosition(focus,back,5.32f,dt,ref boom,ref arm,focus-last);
        last=focus;
        float shift=shoulder*Max(0,Vector3.Dot(eye-focus,view*Vector3.back));
        var aim=focus+view*Vector3.right*shift;
        camera.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(aim-eye));
    }
}
