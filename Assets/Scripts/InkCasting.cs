using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class InkDuel {
    internal int UsedSign {get;private set;}
    internal float Frost {get;private set;}
    // A ward or an unopened flower belongs to the traveller, even when
    // the stain rises one beat after the gesture.
    internal void Carry(InkSigns hands){
        Guard=Max(Guard,hands.Warding);
        Frost=hands.Cold;Lull=Max(Lull,Frost);
        Grace=Max(Grace,hands.Protection);
        if(hands.Seed>0)Gather(2);
        Fired=Max(Fired,hands.Interval);
        hands.Warding=hands.Cold=hands.Protection=hands.Seed=0;
    }
    // A shorter guard or mist screen must never trim a pre-cast ward.
    void RaiseGuard(float duration){
        Guard=Max(Guard,duration);
        Rest=Max(Rest,GuardDelay);
    }
    void HandSign(int id,Vector3 hand,Vector3 aim){
        if(id<1 || id>InkSigns.Count)return;
        if(InkSigns.Offensive(id)){
            int count=id==InkSigns.Stars?2:5;
            int free=0;
            foreach(var bolt in Sparks)if(bolt.Life<=0)free++;
            if(free<count)return;
            int at=Target;
            for(int k=0;k<count;k++){
                float side=k-(count-1)*.5f;
                var drift=aim*5+right*(side*(count==2?16:6))+Vector3.up*(3+Abs(side)*3);
                Emit(hand,drift,at,true,1,false,true,id);
                at=NextOpen(at);
            }
        }else if(id==InkSigns.Return){
            for(int k=0;k<Sparks.Length;k++){
                ref var bolt=ref Sparks[k];
                if(bolt.Life<=0 || bolt.Friendly)continue;
                int to=bolt.Owner;
                if(to<0 || to>=Count || to==0 && Protected || Foes[to].Hearts<=0)to=Target;
                bolt.Friendly=bolt.Returned=true;bolt.Owner=to;bolt.Power=2;
                bolt.Life=3;bolt.Sign=id;
            }
            RaiseGuard(1.5f);
        }else if(id==InkSigns.Frost){
            Frost=2.4f;Lull=Max(Lull,Frost);
        }else if(id==InkSigns.Dew){
            Hearts=Min(Arts.Hearts,Hearts+1);
            Grace=Max(Grace,2);
        }else if(id==InkSigns.Lotus)Gather(2);
        UsedSign=id;Fired=Max(Fired,.24f);
    }
}
