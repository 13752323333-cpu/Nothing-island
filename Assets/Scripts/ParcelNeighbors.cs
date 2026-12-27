using UnityEngine;

// One actor and one set of collision shapes per person. When we return to the
// workbench we resume the same shore route, including the original shop pose.
internal sealed partial class IslandFolk {
    internal bool AtResidence { get;private set; }
    HearthMap.House address;
    Outing workRoute;
    Vector3 towardWork;
    internal Vector3 WorkApproach=>workRoute.door+towardWork*2.43f;
    internal Vector3 WorkForward=>towardWork;
    internal void LeaveAddress(){
        if(AtResidence)MoveToAddress(false);
        address=null;
    }
    internal void NearResidence(HearthMap.House court,Vector3 visitor){
        if(Actor==null || court==null)return;
        address=court;
        // The bindery is only a few steps from the entrance. Approaching a
        // workbench, a side window or the roof is not a visit to the house.
        var q=court.origin.InverseTransformPoint(visitor);
        if(!AtResidence){
            bool porch=Mathf.Abs(q.x)<1.67f && q.z>=-4.92f && q.z<=-1.69f;
            bool room=Mathf.Abs(q.x)<2.955f && q.z> -1.94f && q.z<2.33f;
            if((porch || room) && q.y>=-.71f && q.y<=2.61f)MoveToAddress(true);
        }else if(q.z< -5.52f || q.z>3.81f || Mathf.Abs(q.x)>4.12f || q.y< -1.75f || q.y>4.68f){
            // Do not put a returning worker inside a visitor after a warp.
            if((workRoute.door-visitor).sqrMagnitude>1.92f*1.92f)MoveToAddress(false);
        }
    }
    internal void MoveToAddress(bool home){
        if(AtResidence==home || Actor==null || address==null)return;
        if(home){
            workRoute=errands[Index];towardWork=facing[Index];
            facing[Index]=-address.origin.forward;
            var seat=address.At(new Vector3(.061f,.018f,1.4f));
            errands[Index]=new Outing{door=seat,stop=seat,gaze=facing[Index]};
        }else{
            errands[Index]=workRoute;facing[Index]=towardWork;
            workRoute.going=false;workRoute.back=false;workRoute.pause=6;
        }
        Actor.MoveHome(errands[Index].door,facing[Index]);
        AtResidence=home;
        HearthMap.FaceLights(mat,home?address.origin:null);
        CanSpeak=false;waiting=true;
        Physics.SyncTransforms();
    }
}

internal sealed partial class Islander {
    internal void MoveHome(Vector3 point,Vector3 forward){
        basePoint=point;
        FaceTo(forward,2);Arrive();
    }
}
