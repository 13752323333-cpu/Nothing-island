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
        Solid(root,Y*1.17f,.402f,2.408f);
        Solid(root,V(0,.114f,.041f),.348f,.847f,0);
        // Keep the fringe of the cape and the knot at the back of the hair
        // separate from the body so their empty corners stay passable.
        Solid(spine,V(0,.292f,0),.254f,id==2?1.069f:.864f,0);
        Solid(head,V(0,.374f,-.08f),.326f,.66f);
        Solid(head,V(0,.237f,.031f),.298f,.606f);
        if(female)Solid(head,V(0,.374f,.081f),.162f,.73f,0);
        if(id==3)Solid(head,V(0,.417f,-.094f),.151f,.862f,0);
        if(id==4 || id==6)Solid(head,V(-.272f,.164f,-.188f),.156f,.346f);
        if(id==2){
            Solid(spine,V(0,.124f,-.063f),.262f,1.071f,0);
            for(int i=0;i<8;i++)
                Solid(hat,V(0,.368f,-.022f)+Rad(Tau*i/8)*.36f,.25f,.5f);

        }
        for(int s=-1;s<=1;s+=2){
            var sleeve=s>0?upper:other;
            var wrist=s>0?elbow:palm;
            var d=Grip(s)-Bend(s);
            Solid(sleeve,(Bend(s)-Arm(s))*.55f,.185f,.675f);
            Solid(wrist,d*.357f,.183f,.495f,2);
            Solid(wrist,d+(s>0?X*.01f:d.normalized*.025f),.143f,.308f,2);
        }
        switch(id){
            case 0:
                Solid(tool,-Y*.385f,.171f,.787f);
                break;
            case 1:
                Solid(tool,V(.121f,.197f,.044f),.129f,.502f,0);
                Solid(tool,-Y*.16f,.071f,.452f);
                break;
            case 2:
                Solid(tool,Y*.057f,.078f,1.478f);
                Solid(tool,V(0,-.878f,.023f),.135f,.678f);
                break;
            case 3:
                Solid(tool,Y*.295f,.302f,.627f);
                Solid(tool,-Y*.095f,.064f,.481f);
                break;
            case 4:
                Solid(tool,Y*.126f,.074f,.716f);
                Solid(tool,V(.017f,.391f,0),.122f,.618f,0);
                break;
            case 5:
                Solid(tool,Y*.369f,.226f,.449f);
                Solid(tool,-Y*.086f,.09f,.612f);
                break;
            default:
                Solid(tool,Y*.368f,.126f,.258f);
                Solid(tool,V(.034f,.063f,0),.114f,.769f);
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
            var extent=axis*(scale*Max(0,.5f*joint.height-joint.radius));
            float distance=Separation(c-extent,c+extent,feet);
            if(friend.HasValue)distance=Min(distance,Separation(c-extent,c+extent,friend.Value));
            depth=Max(depth,joint.radius*scale+.532f-Sqrt(distance));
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
        }
    }
}
