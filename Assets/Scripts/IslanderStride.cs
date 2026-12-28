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
    Vector3 lastForward;
    FootTravel gait;
    Transform pelvis;
    float hipsHeight;
    static readonly Vector3 HipCentre=new Vector3(0,1.098f,0);

    sealed class Feet {
        internal readonly int sign;
        internal readonly Vector3 hip,knee,ankle;
        internal Transform thigh,shin,shoe;
        internal FootTravel.Leg leg;
        internal float Lift{get;private set;}
        internal Vector3 point=>leg.planted?leg.support:leg.point+leg.turn*leg.heel;

        internal Feet(int side,float stance){
            sign=side;
            hip=V(side*stance*.83f,1.098f,0);
            knee=V(side*stance*.97f,.571f,.083f+side*.019f);
            ankle=V(side*stance,.126f,side*.038f);
        }
        internal FootTravel.Leg Fit(int id,float scale,float length){
            var shoeTurn=Quaternion.Euler(0,sign*(id==4?13:8),0);
            var heel=V(ankle.x,0,ankle.z)+shoeTurn*Z*(.059f-length);
            var ball=V(ankle.x,0,ankle.z)+shoeTurn*Z*(.059f+length);
            return leg=new FootTravel.Leg(sign,hip*scale,knee*scale,ankle*scale,heel*scale,ball*scale,ball*scale);
        }
        internal Vector3 Hip(Transform actor,Vector3 seat,Quaternion turn)=>
            actor.TransformPoint(seat+turn*(hip-HipCentre));
        internal void Solve(Transform actor,Vector3 seat,Quaternion turn){
            var origin=Hip(actor,seat,turn);
            leg.Solve(origin,actor.rotation,out var femur,out var calf);
            thigh.SetPositionAndRotation(origin,femur);
            shin.SetPositionAndRotation(leg.Knee,calf);
            shoe.SetPositionAndRotation(leg.point,leg.turn);
            Lift=leg.planted?0:Max(.001f,
                leg.point.y+Min((leg.turn*leg.heel).y,(leg.turn*leg.tip).y)-actor.position.y);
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
        pelvis=Bone("骨盆",HipCentre);
        var bones=new[]{pelvis,leftFoot.thigh,leftFoot.shin,leftFoot.shoe,
            rightFoot.thigh,rightFoot.shin,rightFoot.shoe,drape};
        var bind=new Matrix4x4[bones.Length];
        for(int i=0;i<bind.Length;i++)bind[i]=bones[i].worldToLocalMatrix*actor.localToWorldMatrix;
        var vertices=mesh.vertices;
        var weights=new BoneWeight[vertices.Length];
        for(int i=0;i<weights.Length;i++){
            var q=vertices[i];
            if(i>=hemStart){
                // Keep embroidery and pocket contents sewn to the same
                // panel. The waist is anchored to the pelvis.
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
            var p=leg.point;
            return new Vector4(p.x,p.y,p.z,1-.86f*SmoothStep(0,1,leg.Lift/.092f));
        }
        Shader.SetGlobalVector(LeftSole,Contact(leftFoot));
        Shader.SetGlobalVector(RightSole,Contact(rightFoot));
    }

    void ResetStance(){
        pelvis.SetLocalPositionAndRotation(HipCentre,Quaternion.identity);
        spine.localPosition=Y*1.19f;
        drape.SetLocalPositionAndRotation(Y*1.152f,Quaternion.identity);
        leftFoot.thigh.localPosition=leftFoot.hip;
        rightFoot.thigh.localPosition=rightFoot.hip;
    }

    void Arrive(){
        ResetStance();
        if(gait==null){
            float tempo=id switch{0=>1.03f,1=>.97f,2=>1.06f,3=>1.13f,4=>.91f,5=>1.04f,_=>1f};
            gait=new FootTravel(leftFoot.Fit(id,scale,ShoeLength),rightFoot.Fit(id,scale,ShoeLength),tempo,true);
        }
        hipsHeight=walk=roll=lean=stepRise=turnLead=0;
        lastForward=Forward;
        drape.localScale=Vector3.one;
        ResetMotion();
        Gait(0);
    }

    void Gait(float dt){
        if(gait==null){Arrive();return;}
        gait.Advance(Foot,root.rotation,Foot.y,true,dt,dt<=0,true);
        float turning=Vector3.SignedAngle(lastForward,Forward,Y)/Max(.0001f,dt*120);
        turnLead=Lerp(turnLead,Clamp(turning,-1,1),1-Exp(-dt*13));
        lastForward=Forward;
        walk=gait.Move;
        roll=-gait.Front;
        lean=gait.Bank*.68f;
        // Keep the walking capsule vertical. The new pelvis carries the
        // belt and shifts weight under the torso. The two hips share the
        // reach correction so the drape and coat cannot separate.
        float side=gait.Sway*.78f/scale;
        var turn=Quaternion.Euler(0,gait.Pelvis*.79f,lean);
        var seat=HipCentre+X*side;
        float rise=gait.Drop*.53f;
        foreach(var f in gait.feet){
            var boot=f.side<0?leftFoot:rightFoot;
            rise+=f.Ceiling(boot.Hip(root,seat,turn)+rise*Y);
        }
        hipsHeight=dt<=0?rise:Min(hipsHeight+dt*.67f,Max(-.21f*scale,rise));
        seat.y+=hipsHeight/scale;
        pelvis.SetLocalPositionAndRotation(seat,turn);
        spine.localPosition=seat+turn*Y*.092f;
        leftFoot.Solve(root,seat,turn);
        rightFoot.Solve(root,seat,turn);
        stepRise=-.23f*hipsHeight/scale;
        float sway=Min(.31f,Max(leftFoot.Lift,rightFoot.Lift)/scale+.15f*walk);
        drape.localPosition=seat+turn*Y*.054f;
        drape.localScale=V(1+.22f*sway,1,1+sway*(female?1.61f:1.43f));
        var hem=Quaternion.Euler(-2.6f*roll,lean*2.35f-7*turnLead,-lean*.72f);
        drape.localRotation=Quaternion.Slerp(drape.localRotation,hem,1-Exp(-dt*9));
    }
}
