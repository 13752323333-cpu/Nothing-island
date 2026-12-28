using UnityEngine;
using static UnityEngine.Mathf;

// Low flight follows the bed, with enough lift to skim the side pools and
// read a lamp from above. Collision and camera clearance use the island capsule.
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
        motor.Reset(EchoGrotto.Origin+start+Vector3.up*.52f,false);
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
        velocity=Vector3.Lerp(velocity,wish,1-Exp(-dt*10.8f));
        var goal=p+velocity*dt;
        goal.z=Clamp(goal.z,EchoPassage.Start+2,EchoPassage.End-2);
        float shore=plan.Radius(goal.z)-1;
        float offset=Clamp(goal.x-plan.Spine(goal.z),-shore,shore);
        var bed=plan.Ground(offset,goal.z);
        Floor=Max(bed.y,plan.Rise(goal.z)-.3f);
        goal.x=bed.x;
        goal.y=MoveTowards(p.y,Floor+.52f+lift,dt*4.6f);
        var moved=motor.Displace(goal-p)-EchoGrotto.Origin-p;
        moved.y=0;
        Speed=Lerp(Speed,Min(10,moved.magnitude/Max(dt,.001f)),1-Exp(-dt*9));
        if(moved.sqrMagnitude>1e-5f)
            face=LerpAngle(face,Atan2(moved.x,moved.z)*Rad2Deg,1-Exp(-dt*12));
    }
    internal void Compose(Camera camera,Spirit hero,float time,float dt){
        var point=motor.Feet;
        hero.Put(point,face,Speed,1,time,Floor);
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
