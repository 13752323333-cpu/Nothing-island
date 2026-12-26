using UnityEngine;

// Kinematic pieces follow the same hinges and pivots as the artwork.
// A gauge in unscaled world space tests the complete sweep before a closing
// surface is allowed to move. Neither the host nor a guest can be crushed.
internal sealed class WaterBody {
    readonly Transform part;
    readonly Collider[] hull;
    readonly CapsuleCollider gauge;
    readonly float arm;
    Vector3 last;
    Quaternion angle;
    bool ready;

    internal static CapsuleCollider Gauge(Transform world){
        var proxy=world.gameObject.AddComponent<CapsuleCollider>();
        // PhysX needs a live shape for ComputePenetration. Use a trigger on
        // the cell root, outside the blocking layer and without a rigidbody.
        proxy.isTrigger=true;
        proxy.center=Vector3.up*1.015f;
        proxy.height=2.05f;proxy.radius=.55f;
        return proxy;
    }
    internal static void Ball(Transform part,Vector3 center,float radius){
        var ball=part.gameObject.AddComponent<SphereCollider>();
        ball.center=center;ball.radius=radius;
    }
    internal static void Box(Transform part,Vector3 center,Vector3 size){
        var box=part.gameObject.AddComponent<BoxCollider>();
        box.center=center;box.size=size;
    }
    internal static void Pill(Transform part,Vector3 center,float radius,float height,int axis=1){
        var pill=part.gameObject.AddComponent<CapsuleCollider>();
        pill.direction=axis;pill.center=center;pill.radius=radius;pill.height=height;
    }
    internal WaterBody(Transform part,CapsuleCollider gauge,float arm,int layer=IslandContact.Layer){
        this.part=part;this.gauge=gauge;this.arm=arm;
        part.gameObject.layer=layer;
        hull=part.GetComponents<Collider>();
        var body=part.gameObject.AddComponent<Rigidbody>();
        body.isKinematic=true;body.useGravity=false;
    }
    internal void Reset(){
        last=part.position;angle=part.rotation;ready=true;
    }
    bool Touch(Vector3 position,Quaternion turn,Vector3 feet,out Vector3 separation){
        separation=default;
        if((position-feet).sqrMagnitude>(arm+3)*(arm+3))return false;
        float longest=.0002f;
        foreach(var c in hull){
            if(!c.enabled)continue;
            if(!Physics.ComputePenetration(gauge,feet,Quaternion.identity,c,position,turn,
                out var dir,out float depth) || depth<=longest)continue;
            longest=depth;
            separation=-dir*(depth+.002f);
        }
        return longest>.0002f;
    }
    internal bool Free(Vector3 p,Quaternion rot,Vector3 feet,Vector3? guest){
        return !Touch(p,rot,feet,out _) &&
            (!guest.HasValue || !Touch(p,rot,guest.Value,out _));
    }
    // A fast return of the shell can move its lip several metres per second.
    // Check the swept arc as well as its end, even at a low simulation rate.
    internal bool TurnTo(Quaternion goal,Vector3 feet,Vector3? guest){
        var start=part.rotation;
        int count=Mathf.Max(1,Mathf.CeilToInt(arm*Mathf.Deg2Rad*Quaternion.Angle(start,goal)/.114f));
        for(int j=1;j<=count;j++)
            if(!Free(part.position,Quaternion.Slerp(start,goal,(float)j/count),feet,guest))return false;
        return true;
    }
    // A heavy striker keeps the last safe point of its arc. The bell's
    // real scalloped lip is the stop, including the inside of the casting.
    internal void Swing(Quaternion goal,Collider stop,Vector3 feet,Vector3? guest){
        var from=part.rotation;
        float travel=arm*Mathf.Deg2Rad*Quaternion.Angle(from,goal);
        if(travel<.0001f)return;
        int count=Mathf.Max(1,Mathf.CeilToInt(travel/.058f));
        var at=part.position;
        var accepted=from;
        for(int i=1;i<=count;i++){
            var q=Quaternion.Slerp(from,goal,(float)i/count);
            if(!Free(at,q,feet,guest))break;
            foreach(var c in hull){
                if(c.enabled && Physics.ComputePenetration(c,at,q,stop,stop.transform.position,
                    stop.transform.rotation,out _,out _)){
                    part.rotation=accepted;
                    return;
                }
            }
            accepted=q;
        }
        part.rotation=accepted;
    }
    // Light objects give way under pressure. Limit the return speed so a
    // released item never snaps straight through the visitor on the way back.
    internal void Float(Vector3 feet,Vector3? guest,float dt,float speed,float give){
        if(!ready || dt<0){Reset();return;}
        var goal=part.position;
        var turn=part.rotation;
        var position=Vector3.MoveTowards(last,goal,dt*speed);
        turn=Quaternion.RotateTowards(angle,turn,dt*135);
        float travel=(position-last).magnitude+arm*Quaternion.Angle(turn,angle)*Mathf.Deg2Rad;
        int count=Mathf.Max(1,Mathf.CeilToInt(travel/.116f));
        var start=last;
        var rotation=angle;
        for(int k=1;k<=count;k++){
            float u=k/(float)count;
            var q=Vector3.Lerp(start,position,u);
            var r=Quaternion.Slerp(rotation,turn,u);
            if(give>0){
                for(int j=0;j<3;j++){
                    bool touch=Touch(q,r,feet,out var push);
                    if(touch)q+=push;
                    if(guest.HasValue && Touch(q,r,guest.Value,out push)){q+=push;touch=true;}
                    if(!touch)break;
                    q=goal+Vector3.ClampMagnitude(q-goal,give);
                }
            }
            if(!Free(q,r,feet,guest))break;
            last=q;angle=r;
        }
        part.SetPositionAndRotation(last,angle);
    }
}
