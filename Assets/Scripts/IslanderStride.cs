using UnityEngine;
using static UnityEngine.Mathf;
using static VillageMesh;

// Feet live in world space between steps. Only the swinging leg changes
// its landing point, including when the resident turns to greet someone.
internal sealed partial class Islander {
    int hemStart;
    readonly Feet leftFoot,rightFoot;
    Transform drape;
    static readonly int LeftSole=Shader.PropertyToID("_VillageLeft");
    static readonly int RightSole=Shader.PropertyToID("_VillageRight");
    float walk,lean,roll,stepRise,turnLead;
    Vector3 lastStep,lastForward;
    Feet raised;

    sealed class Feet {
        internal readonly int sign;
        internal readonly Vector3 hip,knee,ankle;
        internal Transform thigh,shin,shoe;
        internal Vector3 point;
        Quaternion turn;
        Vector3 start,target;
        Quaternion from,to;
        float phase;
        internal float Lift{get;private set;}
        internal Feet(int side,float stance){
            sign=side;
            hip=V(side*stance*.83f,1.098f,0);
            knee=V(side*stance*.97f,.571f,.083f+side*.019f);
            ankle=V(side*stance,.126f,side*.038f);
        }
        static Vector3 Land(Vector3 q,out Vector3 up){
            up=Y;
            if(Physics.Raycast(q+Y*.59f,-Y,out var hit,1.18f,1<<IslandContact.Layer,
                    QueryTriggerInteraction.Ignore) && hit.normal.y>.823f){
                q.y=hit.point.y;
                up=hit.normal;
            }
            return q+Y*.0085f;
        }
        Vector3 Offset=>new Vector3(ankle.x,0,ankle.z);
        internal void Place(Transform actor){
            point=Land(actor.TransformPoint(Offset),out var up);
            turn=Quaternion.FromToRotation(Y,up)*actor.rotation;
            Lift=0;
        }
        internal float Error(Transform actor){
            var diff=actor.TransformPoint(Offset)-point;
            float yaw=Abs(DeltaAngle(turn.eulerAngles.y,actor.eulerAngles.y));
            return Sqrt(diff.x*diff.x+diff.z*diff.z)+Min(yaw,100)*.0026f;
        }
        internal void LiftTo(Vector3 at,Quaternion aim,float scale){
            start=point;
            from=turn;
            target=Land(at+aim*(Offset*scale),out var up);
            to=Quaternion.FromToRotation(Y,up)*aim;
            phase=0;
        }
        internal bool Step(float dt,float seconds,float scale){
            phase=Min(1,phase+dt/seconds);
            float t=SmoothStep(0,1,phase);
            float reach=(target-start).magnitude;
            float arc=Sin(PI*phase);
            Lift=arc*arc*Min(.109f*scale,.037f+reach*.13f);
            point=Vector3.Lerp(start,target,t)+Y*Lift;
            turn=Quaternion.Slerp(from,to,t)*Quaternion.Euler(11*arc*Sin(Tau*phase),0,0);
            return phase<1;
        }
        internal void Solve(Transform actor){
            var p=actor.InverseTransformPoint(point+turn*Y*(ankle.y*actor.lossyScale.y));
            var axis=p-hip;
            // Bend the knee in the plane of the thigh. A nearly straight
            // leg still has a small forward bend to avoid an IK flip.
            float d=axis.magnitude;
            var bend=Vector3.ProjectOnPlane(Z,axis).normalized;
            float height=Min(.188f,Sqrt(Max(.0018f,.2474f-.25f*d*d)));
            var mid=hip+axis*.541f+bend*height;
            thigh.localRotation=Quaternion.FromToRotation(knee-hip,mid-hip);
            shin.SetLocalPositionAndRotation(mid,Quaternion.FromToRotation(ankle-knee,p-mid));
            shoe.SetLocalPositionAndRotation(p,Quaternion.Inverse(actor.rotation)*turn);
        }
    }

    void BindLegs(Transform actor,Mesh mesh,Material material){
        Transform Bone(string name,Vector3 p){
            var bone=new GameObject(name).transform;
            bone.SetParent(actor,false);
            bone.localPosition=p;
            return bone;
        }
        void Leg(Feet foot,string side){
            foot.thigh=Bone(side+"膝上",foot.hip);
            foot.shin=Bone(side+"小腿",foot.knee);
            foot.shoe=Bone(side+"鞋底",foot.ankle);
        }
        Leg(leftFoot,"左");Leg(rightFoot,"右");
        drape=Bone("衣摆",V(0,1.152f,0));
        var bones=new[]{actor,leftFoot.thigh,leftFoot.shin,leftFoot.shoe,
            rightFoot.thigh,rightFoot.shin,rightFoot.shoe,drape};
        var bind=new Matrix4x4[bones.Length];
        for(int i=0;i<bind.Length;i++)bind[i]=bones[i].worldToLocalMatrix*actor.localToWorldMatrix;
        var vertices=mesh.vertices;
        var weights=new BoneWeight[vertices.Length];
        for(int i=0;i<weights.Length;i++){
            var q=vertices[i];
            if(i>=hemStart){
                // Keep embroidery and pocket contents sewn to the same
                // panel. The waist is anchored to the stationary pelvis.
                float skirt=SmoothStep(0,1,InverseLerp(1.119f,.53f,q.y));
                weights[i]=Between(0,7,skirt);
                continue;
            }
            int side=q.x<0?1:4;
            if(q.y<.411f)weights[i]=Between(side+2,side+1,SmoothStep(0,1,InverseLerp(.159f,.314f,q.y)));
            else if(q.y<.799f)weights[i]=Between(side+1,side,SmoothStep(0,1,InverseLerp(.417f,.673f,q.y)));
            else weights[i]=Between(side,0,SmoothStep(0,1,InverseLerp(.801f,1.117f,q.y)));
        }
        mesh.bindposes=bind;
        mesh.boneWeights=weights;
        var renderer=actor.gameObject.AddComponent<SkinnedMeshRenderer>();
        renderer.rootBone=actor;
        renderer.bones=bones;
        renderer.sharedMesh=mesh;
        renderer.localBounds=new Bounds(Y*.676f,V(1.41f,1.957f,1.87f));
        renderer.sharedMaterial=material;
        renderer.quality=SkinQuality.Bone2;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.TwoSided;
    }
    static BoneWeight Between(int a,int b,float t){
        if(t>.5f)return new BoneWeight{boneIndex0=b,weight0=t,boneIndex1=a,weight1=1-t};
        return new BoneWeight{boneIndex0=a,weight0=1-t,boneIndex1=b,weight1=t};
    }

    internal void SoleShadows(){
        Vector4 Contact(Feet leg){
            var p=leg.point+leg.shoe.forward*(.055f*scale);
            return new Vector4(p.x,p.y,p.z,1-.86f*SmoothStep(0,1,leg.Lift/.092f));
        }
        Shader.SetGlobalVector(LeftSole,Contact(leftFoot));
        Shader.SetGlobalVector(RightSole,Contact(rightFoot));
    }

    void Arrive(){
        leftFoot.Place(root);
        rightFoot.Place(root);
        leftFoot.Solve(root);
        rightFoot.Solve(root);
        lastStep=Foot;
        raised=null;
        walk=0;
        roll=0;
        lean=stepRise=turnLead=0;
        lastForward=Forward;
        drape.localScale=Vector3.one;
        drape.localRotation=Quaternion.identity;
        ResetMotion();
    }

    void Gait(float dt,Vector3 destination,Vector3 heading,float pace){
        const float still=.031f;
        // Shorter strides for the florist. At a brisk pace plant the next
        // foot sooner instead of stretching the supporting knee.
        float normal=elder?.348f:id==3?.257f:female?.325f:.304f;
        float seconds=Clamp(.424f*scale/Max(.1f,pace),.182f,normal);
        if(raised==null){
            float l=leftFoot.Error(root),r=rightFoot.Error(root);
            if(Max(l,r)>still){
                raised=l>r?leftFoot:rightFoot;
                var aim=Quaternion.RotateTowards(root.rotation,Quaternion.LookRotation(heading),
                    seconds*103);
                var lead=Vector3.MoveTowards(basePoint,destination,pace*seconds*1.34f);
                raised.LiftTo(lead,aim,scale);
            }
        }
        if(raised!=null && !raised.Step(dt,seconds,scale))raised=null;
        leftFoot.Solve(root);
        rightFoot.Solve(root);
        float blend=1-Exp(-dt*13);
        var offset=Foot-lastStep;
        float motion=Clamp01(new Vector2(offset.x,offset.z).magnitude/Max(.0001f,.677f*dt));
        float turning=Vector3.SignedAngle(lastForward,Forward,Y)/Max(.0001f,dt*120);
        turnLead=Lerp(turnLead,Clamp(turning,-1,1),blend);
        lastForward=Forward;
        lastStep=Foot;
        walk=Lerp(walk,motion,blend);
        float step=(leftFoot.Lift-rightFoot.Lift)/scale;
        lean=Lerp(lean,step*31,blend);
        // Use actual fore/aft separation, excluding the bind stance. A
        // planted right foot brings the left arm forward, including on turns.
        float leadFoot=Vector3.Dot(rightFoot.point-leftFoot.point,Forward)-.076f*scale;
        float span=Max(.13f*scale,seconds*pace);
        roll=Lerp(roll,walk*Clamp(leadFoot/span,-1,1),1-Exp(-dt*19));
        stepRise=Lerp(stepRise,Abs(step)*(elder?.134f:id==3?.28f:.193f),blend);
        float gait=Abs(step)+.23f*walk;
        float length=1+gait*(female?1.61f:1.43f);
        drape.localScale=V(1+.22f*gait,1,length);
        var hem=Quaternion.Euler(-2.6f*roll,lean*2.35f-7*turnLead,-lean*.72f);
        drape.localRotation=Quaternion.Slerp(drape.localRotation,hem,1-Exp(-dt*9));
    }
}
