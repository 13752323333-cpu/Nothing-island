using UnityEngine;
using static UnityEngine.Mathf;
using static VillageMesh;

internal sealed partial class Islander {
    CapsuleCollider[] joints;
    void Contacts(){
        // Each swept shape stays on the same pivot as the visible part.
        // The shaft of a paddle and the rounded blade have different widths.
        void Solid(Transform parent,Vector3 center,float radius,float height,int axis=1){
            parent.gameObject.layer=IslandContact.MovingLayer;
            var body=parent.gameObject.AddComponent<CapsuleCollider>();
            body.direction=axis;
            body.center=center;
            body.radius=radius;
            body.height=Max(2*radius,height);
        }
        void Segment(Transform parent,Vector3 start,Vector3 end,float radius){
            var frame=new GameObject("随动碰撞").transform;
            frame.SetParent(parent,false);
            var along=end-start;
            frame.SetLocalPositionAndRotation((start+end)*.5f,Quaternion.FromToRotation(Y,along));
            Solid(frame,Vector3.zero,radius,along.magnitude+2*radius);
        }
        float tall=1.81f+HeadSize*.462f;
        Solid(root,Y*(tall*.5f),Max(.402f,.318f/scale),tall);
        Solid(root,V(0,.114f,.041f),.339f,Max(.717f,Stance*2+.448f),0);
        Solid(spine,V(0,.296f,0),id==4?.261f:.213f,2*Shoulder+.307f,0);
        Solid(head,V(0,.286f,-.019f),.242f,.572f);
        Solid(head,V(0,.204f,.07f),.184f,.398f);
        if(id==0 || id==1 || id==6)Solid(head,V(0,.479f,-.163f),.129f,.271f);
        if(id==3)Solid(head,V(0,.332f,-.087f),.121f,.697f,0);
        if(id==5)Solid(head,V(0,.193f,-.229f),.145f,.301f);
        if(id==2){
            Solid(spine,V(0,.232f,-.061f),.234f,.964f,0);
            for(int i=0;i<10;i++)
                Solid(hat,V(0,.321f,-.025f)+Rad(Tau*i/10)*.347f+Z*.016f,.134f,.337f);
            Solid(hat,V(0,.486f,-.026f),.142f,.285f);
        }
        for(int s=-1;s<=1;s+=2){
            var sleeve=s>0?upper:other;
            var wrist=s>0?elbow:palm;
            var d=Grip(s)-Bend(s);
            Segment(sleeve,Vector3.zero,Bend(s)-Arm(s),id==4?.149f:.127f);
            Segment(wrist,Vector3.zero,d*.87f,id==3?.139f:Paired?.112f:.092f);
            Solid(wrist,d,.087f,.197f,2);
        }
        switch(id){
            case 0:
                Solid(tool,lanternOffset,.121f,.413f);
                Segment(tool,lanternAxis*.197f,lanternOffset,.032f);
                break;
            case 1:
                Segment(tool,-scrollAxis*.319f,scrollAxis*.319f,.051f);
                break;
            case 2:
                Solid(tool,-Y*.043f,.032f,1.423f);
                Solid(tool,Y*.642f,.029f,.192f,0);
                Solid(tool,-Y*.999f,.091f,.602f);
                break;
            case 3:
                Solid(tool,Y*.083f,.231f,.612f,0);
                break;
            case 4:
                Segment(tool,-hammerAxis*.186f,hammerAxis*.331f,.034f);
                var c=hammerAxis*.314f;
                var direction=Quaternion.LookRotation(hammerAxis)*Y;
                Segment(tool,c-direction*.119f,c+direction*.119f,.101f);
                break;
            case 5:
                Solid(tool,Vector3.zero,.176f,.356f);
                break;
            default:
                Solid(tool,-Y*.053f,.054f,.128f);
                Segment(tool,-Y*.089f,-Y*.338f,.027f);
                break;
        }
        joints=root.GetComponentsInChildren<CapsuleCollider>(true);
    }

    // Test the visitor's upright CharacterController against each moving
    // segment before committing a pose. The nearest pair can be in the
    // middle of both segments, at either cap or along two parallel shafts.
    static float Separation(Vector3 a,Vector3 b,Vector3 feet){
        var l=feet+Y*.51f;
        var h=feet+Y*1.43f;
        var d=b-a;
        float den=Max(1e-12f,d.sqrMagnitude);
        var first=a+d*Clamp01(Vector3.Dot(l-a,d)/den);
        var last=a+d*Clamp01(Vector3.Dot(h-a,d)/den);
        float best=Min((first-l).sqrMagnitude,(last-h).sqrMagnitude);
        float along=((feet.x-a.x)*d.x+(feet.z-a.z)*d.z)/Max(1e-12f,d.x*d.x+d.z*d.z);
        var middle=a+d*Clamp01(along);
        var near=feet;near.y=Clamp(middle.y,l.y,h.y);
        return Min(best,(middle-near).sqrMagnitude);
    }

    float Intrusion(Vector3 feet,Vector3? friend){
        float depth=0;
        foreach(var joint in joints){
            var part=joint.transform;
            if(part==root || !joint.enabled || !part.gameObject.activeInHierarchy)continue;
            var c=part.TransformPoint(joint.center);
            var axis=joint.direction==1?part.up:joint.direction==2?part.forward:part.right;
            float size=part==head || part==hat?scale*HeadSize:scale;
            var extent=axis*(size*Max(0,.5f*joint.height-joint.radius));
            float distance=Separation(c-extent,c+extent,feet);
            if(friend.HasValue)distance=Min(distance,Separation(c-extent,c+extent,friend.Value));
            depth=Max(depth,joint.radius*size+.532f-Sqrt(distance));
        }
        return depth;
    }

    internal void Meet(float time,float dt,Vector3 look,bool dialogue,float speech,bool showing,
                       float callAge,Vector3 guest,Vector3? friend){
        bool Close(Vector3 p){
            var gap=p-Foot;
            return gap.y<2.97f && gap.y>-2.28f && gap.x*gap.x+gap.z*gap.z<3.39f;
        }
        bool crowded=Close(guest) || friend.HasValue && Close(friend.Value);
        if(!crowded){
            Pose(time,dt,look,dialogue,speech,showing,callAge);
            return;
        }
        var previous=Intrusion(guest,friend);
        var chest=spine.localRotation;
        var neckAt=head.localPosition;
        var face=head.localRotation;
        var left=other.localRotation;
        var right=upper.localRotation;
        var forearm=elbow.localRotation;
        var hand=palm.localRotation;
        var craft=tool.localRotation;
        bool carrying=tool.gameObject.activeSelf;
        Pose(time,dt,look,dialogue,speech,showing,callAge);
        // Yield the arm instead of launching a still visitor up the sleeve.
        // Blinking, speech and the clock continue while the hands are held.
        if(Intrusion(guest,friend)>previous){
            spine.localRotation=chest;
            head.localPosition=neckAt;
            head.localRotation=face;
            other.localRotation=left;
            upper.localRotation=right;
            elbow.localRotation=forearm;
            palm.localRotation=hand;
            tool.localRotation=craft;
            if(!carrying && tool.gameObject.activeSelf)tool.gameObject.SetActive(false);
        }
    }
}
