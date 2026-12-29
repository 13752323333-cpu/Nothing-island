using UnityEngine;
using static UnityEngine.Mathf;

// F on firm ground. The collision capsule stays at the standing mark, so
// the same action remains interruptible by a step, a turn or a takeoff.
public sealed partial class Spirit {
    internal static Vector3 Stirrup(int s)=>new Vector3(s*.374f,.054f,.427f);
    internal static Vector3 Rein(int s)=>new Vector3(s*.169f,.472f,.353f);
    internal static Quaternion StirrupAngle(int s)=>Quaternion.Euler(-8,s*15,-s*2);

    void SitAstride(float weight,float dt){
        // The model and all four anchors share saddle space. Local
        // targets work equally for the driver, passenger and reflections.
        var center=(rig.sides[0].thigh.bone.position+rig.sides[1].thigh.bone.position)*.5f;
        var pad=new Vector3(0,Male?.34f:.331f,-.027f);
        var correction=pad-root.InverseTransformPoint(center);
        body.localPosition+=weight*correction;
        var transfer=root.TransformDirection((weight-1)*correction);
        for(int i=0;i<2;i++){
            int s=2*i-1;
            var a=rig.sides[i];
            var toe=root.rotation*StirrupAngle(s);
            var ankle=root.TransformPoint(Stirrup(s))+transfer-toe*a.leg.heel;
            var axis=ankle-a.thigh.bone.position;
            var pole=root.up+root.right*(s*.41f)+root.forward*.27f;
            a.leg.Fit(axis,axis.magnitude,root.rotation,pole,out var femur,out var shin,out _,out _);
            var fromThigh=a.thigh.Frame;var fromShin=a.calf.Frame;var fromFoot=a.foot.Frame;
            a.thigh.SetFrame(Quaternion.Slerp(fromThigh,femur,weight));
            a.calf.SetFrame(Quaternion.Slerp(fromShin,shin,weight));
            a.foot.SetFrame(Quaternion.Slerp(fromFoot,toe,weight));
            var goal=root.TransformPoint(Rein(s))+transfer;
            var guide=root.right*(s*1.26f)-root.up*.86f-root.forward*.43f;
            TravelerRig.Hold(a,goal,guide,weight,dt);
            for(int j=0;j<4;j++){
                float close=Ease(.14f+j*.08f,1,weight);
                var knuckle=a.knuckles[j];var tip=a.tips[j];
                var bend=knuckle.bone.localRotation;var turn=tip.bone.localRotation;
                knuckle.Rotate(Quaternion.AngleAxis(46+j*3,a.knuckleAxis));
                tip.Rotate(Quaternion.AngleAxis(26,a.knuckleAxis));
                knuckle.bone.localRotation=Quaternion.Slerp(bend,knuckle.bone.localRotation,close);
                tip.bone.localRotation=Quaternion.Slerp(turn,tip.bone.localRotation,close);
            }
        }
    }

    float supportWeight;
    float SeatFloor(Vector3 world,float baseline){
        if(!terrain)return baseline;
        float h=IslandContact.Surface(world,.49f);
        return Abs(h-baseline)<.18f?h:baseline;
    }
    void Settle(float progress,float weight,float floor,float dt){
        if(weight<=0 || progress<=0)return;
        var up=Vector3.up;
        var forward=root.forward;
        var shape=Ease(.026f,.923f,progress);
        var here=root.position;
        float depth=.36f*(Male?1.032f:1)*Ease(.021f,.861f,progress);
        if(terrain){
            float clear=IslandContact.Reach(here+up*.32f,-forward,.56f,.145f);
            depth=Min(depth,Max(0,clear-.057f));
        }
        var support=here-forward*depth;
        float height=SeatFloor(support,floor)-here.y+(Male?.141f:.132f);
        var hip=body.localPosition+body.localRotation*rig.hip;
        hip.y=Lerp(hip.y,height,shape*weight);
        hip.z-=weight*depth;
        body.localPosition=hip-body.localRotation*rig.hip;
        for(int i=0;i<2;i++){
            var a=rig.sides[i];var leg=a.leg;
            int s=leg.side;
            bool first=(i==0)!=Male;
            // Two short heel placements. Each foot bears weight while
            // the other passes, with one plant between the two arcs.
            float step=Ease(first?.182f:.469f,first?.455f:.816f,progress);
            float arc=4*step*(1-step);
            float advance=step*(first?.319f:.231f)*(Male?1.035f:1);
            var aim=root.rotation*Quaternion.Euler(0,s*(4+3.1f*step),0);
            var facing=aim*Quaternion.AngleAxis(-40*Ease(.32f,.94f,progress)-6*arc,Vector3.right);
            var heel=here+root.right*(s*leg.width)+forward*(advance-.006f)+aim*leg.heel;
            var y=SeatFloor(heel,floor);
            heel.y=y+.003f+.054f*arc;
            var target=heel-facing*leg.heel;
            var origin=a.thigh.bone.position;
            var d=target-origin;
            var guide=Vector3.Lerp(forward,up,.69f*shape);
            leg.Fit(d,d.magnitude,root.rotation,guide,out var thigh,out var shin,out _,out _);
            float blend=weight*Ease(0,.103f,progress);
            var thighFrom=a.thigh.Frame;var shinFrom=a.calf.Frame;var footFrom=a.foot.Frame;
            a.thigh.SetFrame(Quaternion.Slerp(thighFrom,thigh,blend));
            a.calf.SetFrame(Quaternion.Slerp(shinFrom,shin,blend));
            a.foot.SetFrame(Quaternion.Slerp(footFrom,facing,blend));
            if(blend>.99f)a.toes.Rotate(Flex(-1.2f*arc));
            var hand=a.calf.bone.position+up*.074f+root.right*(s*.028f)+forward*.026f;
            var elbow=root.right*(s*.52f)-up-forward*.39f;
            TravelerRig.Hold(a,hand,elbow,weight*Ease(.591f,.96f,progress),dt);
        }
    }
}
