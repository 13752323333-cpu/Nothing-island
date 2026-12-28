using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using Use=HearthMap.Use;

// p stays with the collision capsule in the aisle. The seated visual root
// rests on the cushion, so getting up always leaves a clear exit.
public sealed partial class IslandGame {
    // Walking across a threshold and standing at a book, stove or
    // telescope still require contact. Ladders and seats have their own IK.
    static bool FeetOnFloor(int style)=>style==0 || style==3 || style>=5 && style<=7;
    void VisitPose(ref BreezeRoom.Pose pose){
        var s=houseSpot;
        pose.mode=0;
        if(visitBlend<=0)return;
        pose.poseAmount=SmoothStep(0,1,visitBlend);
        pose.posePhase=visitPhase;
        if(s.Stairs)pose.pastime=1;
        else if(s.Sitting){
            pose.pastime=(byte)(readingHere?4:s.use==Use.Row?8:s.swing?9:2);
            if(s.swing)pose.posePhase=InverseLerp(-.432f,.432f,swingAngle);
            var anchor=Vector3.Lerp(p,s.mark+s.front*.133f,pose.poseAmount);
            if(s.use==Use.Row)anchor.y+=.294f*Sin(PI*pose.poseAmount);
            pose.x=anchor.x;pose.y=anchor.y;pose.z=anchor.z;
        }else if(s.Reading)pose.pastime=3;
        else if(s.use==Use.Tea)pose.pastime=5;
        else if(!s.Lens)pose.pastime=6;
        else pose.pastime=7;
    }
    Vector3 VisitFocus(Vector3 normal){
        var s=houseSpot;
        if(s.Sitting)return Vector3.Lerp(normal,s.mark+Vector3.up*.68f,visitBlend);
        if(s.Stairs)return p+Vector3.up*1.23f;
        return normal;
    }
    void VisitCamera(ref Vector3 eye,ref Vector3 focus){
        var s=houseSpot;
        if(s.Lens && houseStep==VisitStep.Busy){
            var direction=Quaternion.Euler(pitch,yaw,0)*Vector3.forward;
            eye=s.mark+Vector3.up*.65f+s.front*.87f;
            focus=eye+direction*8;
            view.fieldOfView=lensZoom;
            return;
        }
        // A short boom shows the hands and feet even in a small room.
        // The normal camera collision solver can still shorten it further.
        float span=s.Sitting?3.12f:s.Stairs?4.83f:3.67f;
        eye=focus+Vector3.ClampMagnitude(eye-focus,span);
        if((eye-focus).sqrMagnitude<.004f)eye=focus-Quaternion.Euler(pitch,yaw,0)*Vector3.forward*.09f;
    }
}

internal sealed partial class HearthMap {
    readonly Transform[,] carried=new Transform[2,3];
    Transform HandProp(int actor,int id){
        if(carried[actor,id])return carried[actor,id];
        var m=new ForestMesh(772+actor);
        if(id==2){
            // The shaft runs along local X. Its grip is centred between
            // the palms so both hands and the blade travel on one arc.
            m.Tube(-X*.294f,X*1.15f,.027f,.035f,Board,10,8,false);
            m.Oval(-X*.31f,V(.043f,.048f,.049f),Brass,7);
            m.Oval(X*1.19f,V(.383f,.026f,.109f),Board,8,11,6);
            m.Oval(X*1.23f+Y*.023f,V(.319f,.009f,.026f),Ink,8);
            for(int j=0;j<4;j++)m.Tube(X*(.413f+j*.027f),X*(.432f+j*.027f),.041f,.041f,Cord,10,9,false);
        }else if(id==1){
            m.Tube(-Y*.07f,Y*.065f,.061f,.099f,C(0x81b2a0),13,7,false);
            m.Tube(Y*.065f,Y*.074f,.102f,.102f,Brass,14,7,false);
            m.Tube(Y*.074f,Y*.075f,.091f,.091f,C(0x964122),14,7,false);
            m.Hoop(Y*.036f,X,Z,.093f,.006f,Cord,7,19);
            m.Hoop(-Y*.066f,X,Z,.064f,.008f,Ink,7,17);
        }else{
            var page=C(0xffe7ae);
            m.Box(-Y*.026f,V(.055f,.054f,.287f),Beam,0,false);
            for(int s=-1;s<=1;s+=2){
                var center=X*s*.127f;
                m.Box(center-Y*.021f,V(.253f,.023f,.31f),Ink,8,false);
                m.Box(center,V(.239f,.033f,.292f),page,9,false);
                for(int j=0;j<9;j++){
                    var a=center+Z*(.105f-.023f*j)+Y*.018f;
                    m.Box(a,V(m.Range(.123f,.191f),.002f,.005f),j==0?C(0xba432a):C(0x966c4c),8,false);
                }
                m.Box(center+X*s*.096f-Z*.125f+Y*.018f,V(.019f,.002f,.023f),Brass,7,false);
            }
            m.Box(V(.006f,.022f,-.059f),V(.014f,.003f,.283f),C(0xb13b2e),9,false);
        }
        return carried[actor,id]=Build(m,id==2?"短木桨":id==1?"青釉茶盏":"掌中小书",Vector3.zero,Quaternion.identity,false);
    }
    static void Rotate(TravelerRig.Joint joint,Quaternion target,float weight){
        var before=joint.bone.localRotation;
        joint.Rotate(target);
        if(weight<1)joint.bone.localRotation=Quaternion.Slerp(before,joint.bone.localRotation,weight);
    }
    // Analytic two-bone reach. Preserve each rig's bone lengths and use the
    // existing hand or sole as the contact instead of stretching its mesh.
    static void Reach(Transform start,Transform middle,Transform end,Vector3 contact,Vector3 target,Vector3 pole,float blend){
        var goal=target+(end.position-contact);
        Vector3 d=goal-start.position;
        float a=Vector3.Distance(start.position,middle.position),b=Vector3.Distance(middle.position,end.position);
        float length=Clamp(d.magnitude,Abs(a-b)+.004f,a+b-.005f);
        Vector3 along=d.normalized,side=Vector3.ProjectOnPlane(pole,along).normalized;
        float t=(length*length+a*a-b*b)/(2*length);
        var next=along*t+side*Sqrt(Max(0,a*a-t*t));
        var tip=end.rotation;
        var arc=Quaternion.FromToRotation(middle.position-start.position,next);
        start.rotation=Quaternion.Slerp(Quaternion.identity,arc,blend)*start.rotation;
        arc=Quaternion.FromToRotation(end.position-middle.position,start.position+along*length-middle.position);
        middle.rotation=Quaternion.Slerp(Quaternion.identity,arc,blend)*middle.rotation;
        end.rotation=Quaternion.Slerp(end.rotation,tip,blend);
    }
    internal void Pose(Spirit spirit,BreezeRoom.Pose pose,int actor,float clock){
        int style=pose.pastime;
        bool oar=style==8,swing=style==9,ladder=style==1,seat=style==2 || style==4 || oar || swing;
        bool book=style==3 || style==4,tea=style==5;
        int prop=book?0:tea?1:oar?2:-1;
        for(int j=0;j<3;j++){
            var item=carried[actor,j];bool show=prop==j && pose.poseAmount>.26f;
            if(item && item.gameObject.activeSelf!=show)item.gameObject.SetActive(show);
        }
        if(style==0 || pose.poseAmount<.001f)return;
        float b=pose.poseAmount;
        var r=spirit.CostumeRig;
        var body=r.model.parent;var root=spirit.root;
        if(seat && actor==0)root.position=V(pose.x,pose.y,pose.z);
        float breath=Sin(clock*1.95f+actor*3.46f);
        float f=pose.posePhase;
        float pull=oar?Sin(f*2*PI):0;
        float sway=swing?Lerp(-.432f,.432f,f):0;
        var tilt=Quaternion.Euler((seat?4:ladder?8:5)+1.31f*breath+pull*7-38*sway,pull*-9,ladder?Sin(f*2*PI)*2:0);
        if(seat || ladder || !spirit.Walking)body.localRotation=Quaternion.Slerp(body.localRotation,tilt,b);
        if(seat || ladder){
            Vector3 hip=seat?Y*(.15f+.004f*breath):Y*(r.hip.y-.07f+.024f*Cos(4*PI*f))+Z*.082f;
            body.localPosition=Vector3.Lerp(body.localPosition,hip-body.localRotation*r.hip,b);
        }
        Rotate(r.head,Quaternion.Euler(book?24:ladder?-17:tea?-7*f:style==6?14:0,0,breath*1.8f),b);
        float stoop=spirit.Walking && !seat && !ladder?5+1.31f*breath:0;
        Rotate(r.chest,Quaternion.Euler(stoop+(book?5:ladder?1:3*f),ladder?5*Sin(f*2*PI):0,0),b);
        float lift=tea?SmoothStep(0,1,Clamp01(f)):0;
        var page=V(0,seat?.395f:1.27f,.457f);
        var cup=V(.034f,Lerp(1.21f,1.53f,lift),Lerp(.44f,.264f,lift));
        var grip=V(.133f,.397f+.056f*Cos(f*PI*2),.391f+.083f*pull);
        var shaft=Quaternion.Euler(15,-19*pull,-16+11*Cos(f*PI*2))*X;
        for(int i=0;i<2;i++){
            int side=i*2-1;
            var a=r.sides[i];
            float wave=Sin(2*PI*f)*side;
            Quaternion Flex(float x)=>Quaternion.AngleAxis(-x,X);
            if(seat){
                Rotate(a.thigh,Quaternion.Euler(0,side*4,0)*Flex(94+side*2.3f),b);
                Rotate(a.calf,Flex(-85+side*4+breath*2+49*sway),b);
                Rotate(a.foot,Flex(-18-side*5),b);
            }else if(ladder){
                float cycle=Repeat(f+i*.5f,1);
                float plant=cycle<.5f?1-2*cycle:1-Cos((cycle-.5f)*2*PI)-2*(cycle-.5f);
                float arch=Max(0,-Sin(cycle*2*PI));
                Rotate(a.thigh,Flex(33+11*wave),b);
                Rotate(a.calf,Flex(-54-21*wave),b);
                Rotate(a.foot,Flex(17+9*wave),b);
                var foot=root.TransformPoint(V(side*.161f,.028f+.331f*plant,.479f-.18f*arch));
                Reach(a.thigh.bone,a.calf.bone,a.foot.bone,a.Tip,foot,root.forward+root.right*side*.33f,b);
            }
            Vector3 hand;
            if(swing)hand=V(.54f*side,.509f*Cos(sway),-.133f-.509f*Sin(sway));
            else if(oar)hand=grip+shaft*(.178f*side);
            else if(book)hand=page+V(side*.207f,-.011f,-.074f);
            else if(tea)hand=cup+V(side*.087f,-.026f,-.034f);
            else if(ladder)hand=V(side*.226f,1.453f+.164f*wave,.49f-.056f*Max(0,side*Cos(f*2*PI)));
            else if(seat)hand=V(side*.203f,.171f,.368f);
            else if(style==7)hand=V(side*.103f,1.79f,.203f);
            else hand=V(side*(.19f+.053f*f),1.24f+.113f*side*f,.339f+.254f*(i==0?f:1-f));
            float raise=ladder?78+16*wave:style==7?82:seat && !book?22:44+lift*18;
            Rotate(a.arm,Quaternion.AngleAxis(5*side,Z)*Flex(raise),b);
            Rotate(a.forearm,Flex(ladder?25:seat && !book?33:54+lift*26),b);
            Rotate(a.palm,Flex(-14)*Quaternion.AngleAxis(-side*(book?39:21),a.handAxis),b);
            var elbow=root.TransformDirection(V(side*.63f,-1,-.43f));
            Reach(a.arm.bone,a.forearm.bone,a.palm.bone,a.Hand,root.TransformPoint(hand),elbow,b);
        }
        if(prop>=0 && b>.26f){
            var item=HandProp(actor,prop);
            item.localScale=Vector3.one*SmoothStep(0,1,InverseLerp(.26f,.89f,b));
            var center=(spirit.Palm(0)+spirit.Palm(1))*.5f;
            if(oar){
                var direction=spirit.Palm(1)-spirit.Palm(0);
                item.SetPositionAndRotation(center,Quaternion.FromToRotation(root.right,direction)*root.rotation);
                return;
            }
            item.SetPositionAndRotation(center+root.TransformDirection(tea?V(0,.027f,.031f):V(0,.017f,.073f)),
                root.rotation*Quaternion.Euler(tea?-27*lift:-23,0,breath));
        }
    }
}
