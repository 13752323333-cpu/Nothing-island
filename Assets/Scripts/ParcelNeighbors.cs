using UnityEngine;

// An explicit invitation takes both people through the same transition.
// Merely approaching someone's house never relocates its owner.
internal sealed partial class IslandFolk {
    internal bool AtResidence {get;private set;}
    HearthMap.House address;
    internal Vector3 WorkApproach=>errands[Index].door+WorkForward*2.43f;
    internal Vector3 WorkForward=>facing[Index];
    internal void Address(HearthMap.House court)=>address=court;
    internal void LeaveAddress(){
        EndDay();
        address=null;
        Inside(false);
    }
    void Inside(bool home){
        if(AtResidence==home)return;
        AtResidence=home;
        HearthMap.FaceLights(mat,home?address.origin:null);
    }
    internal bool CanEscort=>!scheduled || !Sleeping && !moment.Abroad && !moment.Travelling &&
        moment.state!=DayPlan.State.Hosting;
    internal void MoveToAddress(bool home){
        if(AtResidence==home || Actor==null || address==null || !CanEscort)return;
        var shop=errands[Index];
        shop.going=shop.back=false;shop.pause=6;
        Inside(home);
        var seat=address.At(new Vector3(.061f,0,1.4f));
        Actor.MoveHome(home?seat:shop.door,home?-address.origin.forward:WorkForward);
        if(scheduled)Escort(home);
        CanSpeak=false;waiting=true;
        Physics.SyncTransforms();
    }
}

internal sealed partial class Islander {
    internal void MoveHome(Vector3 point,Vector3 forward){
        Wake();
        basePoint=point;
        root.rotation=Quaternion.LookRotation(forward);
        FaceTo(forward,2);Arrive();
    }
}
