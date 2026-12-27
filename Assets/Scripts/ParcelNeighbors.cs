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
        float d=(court.center-visitor).sqrMagnitude;
        if(!AtResidence && d<9*9)MoveToAddress(true);
        else if(AtResidence && d>14*14)MoveToAddress(false);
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
