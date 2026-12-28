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
    float boom,lift;
    internal bool OnFoot=>lift<=.001f && Abs(Local.y-Floor)<.27f;
    internal float Pace(bool quick)=>OnFoot?FootTravel.Speed(quick):quick?9.5f:5.35f;
    internal EchoPilot(EchoGrotto cave,IslandPools pools){
        room=cave;
        plan=cave.plan;
        motor=new SpiritMotor(cave.Owner.transform,pools);
        Reset();
    }
    internal void Reset(){
        float z=Max(0,EchoPassage.Depth(plan.Stage)-28);
        var start=plan.Ground(0,z);
        Floor=start.y;
        motor.Reset(EchoGrotto.Origin+start);
        var dir=plan.Ground(0,z+11)-start;
        yaw=face=Atan2(dir.x,dir.z)*Rad2Deg;pitch=7.5f;
        velocity=arm=Vector3.zero;Speed=lift=boom=0;
    }
    internal void Move(Vector3 wish,float vertical,float dt){
        var p=Local;
        float z=Clamp(p.z,EchoPassage.Start+2,EchoPassage.End-2);
        if(!float.IsFinite(p.x) || !float.IsFinite(p.y) || !float.IsFinite(p.z) ||
            Abs(p.x-plan.Spine(z))>plan.Radius(z)+2 || Abs(z-p.z)>3 || p.y<plan.Rise(z)-3){
            Reset();return;
        }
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
        camera.fieldOfView=63;
        var focus=point+Vector3.up*1.51f;
        var back=Quaternion.Euler(pitch,yaw,0)*Vector3.back;
        var eye=IslandContact.FollowPosition(focus,back,5.32f,dt,ref boom,ref arm,focus-last);
        last=focus;
        camera.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(focus-eye));
        room.Shadow(Local);
        Shader.SetGlobalVector("_Traveller",point);
        Shader.SetGlobalFloat("_Breeze",time);
    }
}
