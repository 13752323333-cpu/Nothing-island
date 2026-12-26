using UnityEngine;
using static UnityEngine.Mathf;

// A light bell has one axis at its hook. The tassel starts to move before
// the visitor reaches the bronze. After release gravity brings it back.
internal sealed class HangingBell {
    readonly Transform hook,tongue;
    readonly WaterBody bronze,pendant;
    readonly Quaternion rest;
    readonly Vector3 across,axis;
    readonly float drop,width;
    float angle,speed,cooldown;
    bool pressed;
    internal HangingBell(Transform hook,CapsuleCollider gauge,float drop,float width,Transform tongue=null){
        this.hook=hook;this.tongue=tongue;
        this.drop=drop;this.width=width;
        rest=hook.rotation;
        axis=tongue?Vector3.forward:Vector3.right;
        across=rest*Vector3.Cross(axis,Vector3.down);
        bronze=new WaterBody(hook,gauge,drop+.29f,IslandContact.MovingLayer);
        if(tongue)pendant=new WaterBody(tongue,gauge,1.05f,IslandContact.MovingLayer);
    }
    internal Vector3 Point=>hook.position-hook.up*(drop*.48f);
    internal float Pitch=>Clamp(Sqrt(1.95f/drop),.78f,1.18f);
    float Pressure(Vector3 p){
        var v=p-hook.position;
        float height=Clamp(-v.y-.93f,drop*.28f,drop);
        v.y+=height;
        v.y+=Clamp(-v.y,.4f,1.59f);
        float reach=.51f+width*(height>drop*.7f?.41f:1);
        float t=SmoothStep(0,1,InverseLerp(reach+.43f,reach-.04f,v.magnitude));
        return -Clamp(Vector3.Dot(v,across)*3,-1,1)*t;
    }
    bool Fits(Quaternion first,Quaternion second,Vector3 p,Vector3? other){
        if(!bronze.TurnTo(first,p,other))return false;
        if(!tongue)return true;
        // The tongue is itself hinged. Its root describes an arc with
        // the bell, in addition to its rotation relative to the bell.
        int count=Max(1,CeilToInt((Quaternion.Angle(hook.rotation,first)*1.37f+
            Quaternion.Angle(tongue.localRotation,second))*Deg2Rad/.064f));
        for(int i=1;i<=count;i++){
            float f=(float)i/count;
            var turn=Quaternion.Slerp(hook.rotation,first,f);
            var q=hook.position+turn*tongue.localPosition;
            var rot=turn*Quaternion.Slerp(tongue.localRotation,second,f);
            if(!pendant.Free(q,rot,p,other))return false;
        }
        return true;
    }
    internal bool Step(float dt,Vector3 feet,Vector3? other,float air=0,float clack=0,
        float drift=0,float ribbon=0){
        if(dt<=0)return false;
        cooldown=Max(0,cooldown-dt);
        if(Abs(angle)<.03f && Abs(speed)<.04f && Abs(air)+Abs(clack)<.01f &&
            (hook.position-feet).sqrMagnitude>49 && (!other.HasValue || (hook.position-other.Value).sqrMagnitude>49))
            return false;
        float push=Pressure(feet)+(other.HasValue?Pressure(other.Value):0);
        bool now=Abs(push)>.24f;
        bool note=now && !pressed && cooldown<=0;
        if(note)cooldown=1.31f;
        pressed=now;
        int steps=Clamp(CeilToInt(dt*90),1,9);
        float h=Min(.1f,dt)/steps;
        float target=Clamp(push,-1,1)*22;
        for(int j=0;j<steps;j++){
            speed+=(57*(target-angle)-6.7f*speed)*h;
            angle=Clamp(angle+h*speed,-26,26);
        }
        var goal=rest*Quaternion.AngleAxis(Clamp(air+angle,-29,29),axis);
        var inside=Quaternion.AngleAxis(Clamp(clack-speed*.12f,-28,28),axis);
        if(drift!=0)goal*=Quaternion.AngleAxis(drift,Vector3.right);
        if(ribbon!=0)inside*=Quaternion.AngleAxis(ribbon,Vector3.right);
        if(Fits(goal,inside,feet,other)){
            hook.rotation=goal;
            if(tongue)tongue.localRotation=inside;
        }else speed*=.34f;
        return note;
    }
}
