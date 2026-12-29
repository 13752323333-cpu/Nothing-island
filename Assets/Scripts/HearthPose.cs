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
            var anchor=Vector3.Lerp(p,s.mark+s.front*(s.swing?.032f:.133f),pose.poseAmount);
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
    // Guest packets carry the animation phase, not a reference into the
    // host's scene. Resolve a nearby work surface only for these two uses.
    readonly Spot[] nearby=new Spot[2];
    readonly float[] lastWork={-2,-2};
    Spot NearWork(int actor,bool ladder,Vector3 p){
        bool Matches(Spot s)=>s!=null && (ladder?s.Stairs:!s.Passage && !s.Reading && !s.Stairs && !s.Sitting);
        float Score(Spot s){
            if(!ladder)return (s.at-p).sqrMagnitude;
            var b=s.ladder.foot;
            b.y=Clamp(p.y,b.y,s.ladder.lip.y);
            return (b-p).sqrMagnitude;
        }
        var cached=nearby[actor];
        if(Matches(cached) && Score(cached)<.25f)return cached;
        float best=1.77f;
        nearby[actor]=null;
        foreach(var h in houses)foreach(var s in h.items){
            if(!Matches(s))continue;
            float score=Score(s);
            if(score>=best)continue;
            best=score;nearby[actor]=s;
        }
        return nearby[actor];
    }
    internal static float RungLift(float u,float start,float finish){
        return SmoothStep(0,1,InverseLerp(start,finish,u));
    }
    // A full stride crosses two rungs. During support, subtract the exact
    // vertical distance the capsule has moved. The hand is a quarter
    // cycle ahead of the foot, and releases before crossing the next rung.
    static Vector3 Climb(TravelerRig.Side part,Transform root,Ladder line,int i,float f,float weight){
        float rise=line?.Rise??.33f;
        float side=2*i-1;
        float foot=Repeat(f+i*.5f,1);
        float fly=RungLift(foot,.425f,.865f);
        float up=4*fly*(1-fly);
        float high=(1-2*foot+2*fly)*rise+.041f+.128f*(1-weight);
        float reach=.505f-.151f*up;
        var turn=root.rotation*Quaternion.Euler(6+14*up,side*4,side*1.5f);
        var ankle=root.TransformPoint(V(side*.151f,high,reach))-turn*part.leg.tip;
        var axis=ankle-part.thigh.bone.position;
        var pole=root.forward+root.right*(side*.47f);
        part.leg.Fit(axis,axis.magnitude,root.rotation,pole,out var upper,out var lower,out _,out _);
        var oldThigh=part.thigh.Frame;var oldShin=part.calf.Frame;var oldFoot=part.foot.Frame;
        part.thigh.SetFrame(Quaternion.Slerp(oldThigh,upper,weight));
        part.calf.SetFrame(Quaternion.Slerp(oldShin,lower,weight));
        part.foot.SetFrame(Quaternion.Slerp(oldFoot,turn,weight));
        Rotate(part.toes,Quaternion.identity,weight);
        float hand=Repeat(foot+.25f,1);
        float carry=RungLift(hand,.418f,.832f);
        float arch=4*carry*(1-carry);
        // Take the third rung above the foot. The higher rung puts
        // the shorter traveler's whole forearm beyond full extension.
        float y=(3.5f-2*hand+2*carry)*rise+.021f;
        var target=V(side*(.223f+.061f*arch),y,.495f-.099f*arch);
        if(line!=null){
            float remaining=line.lip.y-root.position.y;
            // Follow the rails and the two handholds over the last step.
            float top=SmoothStep(0,1,InverseLerp(.14f,-.59f,remaining-y));
            target.x=Lerp(target.x,side*(.39f+.22f*top),top);
            target.y=Lerp(target.y,Min(y,Max(.89f,remaining+.787f)),top);
        }
        return target;
    }
    // Both boats share the same narrow bow. Brace the heels over the
    // rising keel rather than letting the legs hang through the planks.
    static void Brace(TravelerRig.Side part,Transform root,int side,float weight,Vector3 transfer){
        var footTurn=root.rotation*Quaternion.Euler(-28,side*2,0);
        // The feet travel with the pelvis until the seat has weight.
        // A fixed goal here would fully extend the shin halfway in.
        var heel=root.TransformPoint(V(side*.103f,-.256f,.463f)+transfer);
        var ankle=heel-footTurn*part.leg.heel;
        var axis=ankle-part.thigh.bone.position;
        var pole=root.up*.76f+root.forward*.64f+root.right*(side*.19f);
        part.leg.Fit(axis,axis.magnitude,root.rotation,pole,out var thigh,out var calf,out _,out _);
        var thighFrom=part.thigh.Frame;var calfFrom=part.calf.Frame;var footFrom=part.foot.Frame;
        part.thigh.SetFrame(Quaternion.Slerp(thighFrom,thigh,weight));
        part.calf.SetFrame(Quaternion.Slerp(calfFrom,calf,weight));
        part.foot.SetFrame(Quaternion.Slerp(footFrom,footTurn,weight));
        Rotate(part.toes,Quaternion.identity,weight);
    }
    static Vector3 WorkHand(Use use,int beat,float side,float f,float t){
        bool lead=side>0;
        float arc=4*f*(1-f);
        // The supporting hand stays at the rim, paper or rope while the
        // working hand follows the distinct path of each tool.
        return use switch {
            Use.Grind=>V(side*.135f+.083f*Sin(f*PI),1.047f+.036f*arc,.399f+side*.119f*(2*f-1)),
            Use.Clay=>V(side*(.164f-.069f*f),1.009f+.104f*f,.461f+side*.027f*arc),
            Use.Weave=>V(side*(.244f-.23f*f),1.226f+side*.082f*arc,.431f+.062f*f),
            Use.Write=>lead?V(.17f-.137f*f,1.079f+.031f*arc+(beat==3?.356f*f:0),.438f+.044f*Sin(f*PI*2)):
                           V(-.172f,1.075f,.381f),
            Use.Print=>V(side*.219f,1.238f-.22f*f,.412f+.087f*arc),
            Use.Rig or Use.Kite=>V(side*.12f,1.274f+.143f*side*(1-2*f),.445f-side*.13f*(1-2*f)),
            Use.Light or Use.Chart=>V(side*.18f*Cos(f*1.3f),1.286f+.203f*side*Sin(f*1.3f),.49f),
            Use.Play=>V(side*.211f,1.153f-.073f*f+.023f*Sin(t*5+side),.424f+side*.087f*arc),
            Use.Chimes=>lead?V(.163f-f*.19f,1.393f+.19f*f,.361f+.172f*f):V(-.186f,1.159f,.301f),
            Use.Stoke=>V(side*(.209f-.044f*arc),1.053f+.131f*arc,.346f+.262f*f),
            Use.Birds=>lead?V(.127f+.244f*f,1.061f+.281f*arc,.221f+.314f*f):V(-.09f,1.18f,.343f),
            Use.Honey=>lead?V(.104f,1.05f+f*.395f,.49f-.166f*f):V(-.151f,1.14f,.408f),
            _=>V(side*.166f,1.119f+.071f*side*arc,.356f+.14f*f)
        };
    }
    static Vector3 Lips(Spirit actor){
        var head=actor.CostumeRig.head;
        return head.bone.position+head.Frame*(actor.Male?V(0,.0086f,.1182f):V(0,.0047f,.1175f));
    }
    internal void Pose(Spirit spirit,BreezeRoom.Pose pose,int actor,float clock,Spot source=null,int beat=0){
        int style=pose.pastime;
        bool oar=style==8,swing=style==9,ladder=style==1,seat=style==2 || style==4 || oar || swing;
        bool book=style==3 || style==4,tea=style==5;
        int prop=book?0:tea?1:oar?2:-1;
        for(int j=0;j<3;j++){
            var item=carried[actor,j];bool show=prop==j && pose.poseAmount>.26f;
            if(item && item.gameObject.activeSelf!=show)item.gameObject.SetActive(show);
        }
        float elapsed=clock-lastWork[actor];lastWork[actor]=clock;
        if(style==0 || pose.poseAmount<.001f)return;
        float b=pose.poseAmount;
        var r=spirit.CostumeRig;
        var body=r.model.parent;var root=spirit.root;
        if(seat && actor==0)root.position=V(pose.x,pose.y,pose.z);
        float breath=Sin(clock*1.95f+actor*3.46f);
        float f=Clamp01(pose.posePhase);
        float dt=elapsed<0 || elapsed>.22f?1:elapsed;
        if(source==null && (ladder || style==6))source=NearWork(actor,ladder,root.position);
        var line=source?.ladder;
        if(ladder && line!=null)f=Repeat((root.position.y-line.foot.y)/(2*line.Rise),1);
        float swingCycle=Sin(2*PI*f);
        float sway=swing?Lerp(-.432f,.432f,f):0;
        // Catch, drive, finish and a longer feathered recovery.
        float set=oar?RungLift(f,0,.129f)*(1-RungLift(f,.16f,.441f)):0;
        float drive=oar?RungLift(f,.122f,.426f)*(1-RungLift(f,.544f,.964f)):0;
        float pull=oar?RungLift(f,.194f,.49f)*(1-RungLift(f,.522f,.831f)):0;
        float release=oar?RungLift(f,.424f,.621f)*(1-RungLift(f,.715f,1)):0;
        float bank=ladder?4*Sin(f*2*PI-.64f):0;
        float stroke=11*set-13*drive+4*release;
        var tilt=Quaternion.Euler((seat?5:ladder?8:5)+1.31f*breath+stroke-33*sway,
            -7*drive+bank,ladder?-bank*.94f:0);
        if(seat || ladder || !spirit.Walking)body.localRotation=Quaternion.Slerp(body.localRotation,tilt,b);
        var transfer=Vector3.zero;
        if(seat || ladder){
            Vector3 hip=seat?Y*(.15f+.004f*breath)+Z*(.034f*set-.046f*drive):
                Y*(r.hip.y-.073f+.025f*Cos(4*PI*f))+Z*.085f-X*bank*.007f;
            body.localPosition=Vector3.Lerp(body.localPosition,hip-body.localRotation*r.hip,b);
            transfer=body.localPosition+body.localRotation*r.hip-hip;
        }
        float lift=tea?SmoothStep(0,1,f):0;
        float read=book?Sin(clock*2.31f)*2.3f:0;
        float nod=book?19:ladder?-16:tea?5-16*lift:style==6?11-4*f:style==7?-9:-stroke*.51f;
        float gaze=ladder?bank*1.25f:book?read*2:tea?2*lift:style==6?7*Sin(f*PI):sway*11;
        Rotate(r.head,Quaternion.Euler(nod,gaze,breath*1.71f),b);
        float stoop=spirit.Walking && !seat && !ladder?4+1.29f*breath:0;
        Rotate(r.chest,Quaternion.Euler(stoop+(book?5:tea?-4*lift:style==6?6*f:stroke*.24f),
            ladder?-bank*2.28f:style==6?7*f:drive*9,swing?-4*sway:bank*.31f),b);
        var page=V(.013f*Sin(clock*1.23f),seat?.423f:1.245f,.436f)+Y*.008f*breath;
        var teaTurn=Quaternion.Euler(-24*lift,0,breath);
        var cup=V(.018f,1.138f,.429f);
        if(tea){
            // Track the closed lips on the animated head, including its
            // pitch and the height difference between the two faces.
            var lip=root.InverseTransformPoint(Lips(spirit));
            var center=lip+Z*.003f-teaTurn*V(0,.074f,-.096f);
            cup=Vector3.Lerp(cup,center-V(0,.015f,.007f),lift)+Y*(.026f*Sin(PI*lift));
        }
        var grip=V(.114f+.026f*drive,.402f-.123f*set+.109f*release,.374f+.143f*set-.164f*pull);
        var shaft=Quaternion.Euler(0,-23*drive+9*set,-7-19*set+13*release)*X;
        for(int i=0;i<2;i++){
            int side=i*2-1;
            var a=r.sides[i];
            float wave=swingCycle*side;
            Quaternion Flex(float x)=>Quaternion.AngleAxis(-x,X);
            if(oar)Brace(a,root,side,b,transfer);
            else if(seat){
                Rotate(a.thigh,Quaternion.Euler(0,side*4,0)*Flex(94+side*2.3f),b);
                Rotate(a.calf,Flex(-85+side*4+breath*1.4f+52*sway),b);
                Rotate(a.foot,Flex(-18-side*5-8*sway),b);
            }
            Vector3 hand;
            if(ladder)hand=Climb(a,root,line,i,f,b);
            else if(swing)hand=V(.514f*side,.499f*Cos(sway),-.032f-.499f*Sin(sway));
            else if(oar)hand=grip+shaft*(.184f*side);
            else if(book)hand=page+V(side*.198f,-.021f,-.064f);
            else if(tea)hand=cup+V(side*.086f,-.012f,-.024f);
            else if(seat)hand=V(side*.143f,.242f+.007f*breath,.329f);
            else if(style==7)hand=V(side*.118f,1.565f+side*.023f,.337f);
            else hand=WorkHand(source?.use??Use.Write,beat,side,f,clock);
            float raise=ladder?78+16*wave:style==7?82:seat && !book?22:44+lift*18;
            Rotate(a.arm,Quaternion.AngleAxis(5*side,Z)*Flex(raise),b);
            Rotate(a.forearm,Flex(ladder?25:seat && !book?33:54+lift*26),b);
            Rotate(a.palm,Flex(-11)*Quaternion.AngleAxis(-side*(book?39:tea?11:21),a.handAxis),b);
            var elbow=root.TransformDirection(V(side*(ladder?.88f:.631f),-1,-.43f));
            TravelerRig.Hold(a,root.TransformPoint(hand),elbow,b,dt);
            float curl=ladder||oar||swing?48:tea?28:book?12:style==6?13+12*f:8;
            for(int j=0;j<4;j++){
                float strength=Clamp01(b*1.29f-.069f*j);
                Rotate(a.knuckles[j],Quaternion.AngleAxis(curl+j*2.16f,a.knuckleAxis),strength);
                Rotate(a.tips[j],Quaternion.AngleAxis(curl*.51f,a.knuckleAxis),strength);
            }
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
                root.rotation*(tea?teaTurn:Quaternion.Euler(-23,0,breath)));
        }
    }
}
