using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class InkDuel {
    internal int UsedSign {get;private set;}
    internal float GuardLength {get;private set;}
    internal float Frost {get;private set;}
    // A ward or an unopened flower belongs to the traveller, even when
    // the stain rises one beat after the gesture.
    internal void Carry(InkSigns hands){
        echoes=hands.echoes;defense=hands.defense;hands.defense=default;
        blessings=hands.blessings;hands.blessings=default;
        if(hands.Warding>Guard){Guard=hands.Warding;GuardLength=hands.WardLength;}
        Frost=hands.Cold;BindInk(Max(blessings.dream,Frost));
        Grace=Max(Grace,hands.Protection);
        if(hands.Seed>0)Gather(hands.SeedPetals);
        if(blessings.starlight>0){Gather(2);blessings.starlight=0;}
        Fired=Max(Fired,hands.Interval);
        rhythm=hands.rhythm;
        hands.Warding=hands.Cold=hands.Protection=hands.Seed=0;
    }
    // A shorter guard or mist screen must never trim a pre-cast ward.
    void RaiseGuard(float duration){
        if(duration>Guard)Guard=GuardLength=duration;
    }
    void HandSign(int id,Vector3 hand,Vector3 aim){
        var technique=Arts.Equipped(id);
        if(technique==null)return;
        if(id==InkManual.Bloom){
            if(!Ready)return;
            Release(hand,aim);
            if(!Blossomed)return;
        }else if(id>InkManual.Bloom){
            if(!ContinueScroll(id,hand,aim,technique))return;
        }else if(InkSigns.Offensive(id)){
            int count=(int)technique.Power;
            int free=0;
            foreach(var bolt in Sparks)if(bolt.Life<=0)free++;
            if(free<count)return;
            int at=Target;
            for(int k=0;k<count;k++){
                float side=k-(count-1)*.5f;
                var drift=aim*5+right*(side*(count==2?16:6))+Vector3.up*(3+Abs(side)*3);
                Emit(hand,drift,at,true,1,false,true,id,joined:k==0 && blessings.pair.Next==id,satellite:k!=0);
                at=NextOpen(at);
            }
        }else if(id==InkSigns.Return){
            for(int k=0;k<Sparks.Length;k++){
                ref var bolt=ref Sparks[k];
                if(bolt.Life<=0 || bolt.Friendly)continue;
                int to=bolt.Owner;
                if(to<0 || to>=Count || to==0 && Protected || Foes[to].Hearts<=0)to=Target;
                echoes?.Start(InkEchoes.Kind.Return,bolt.At,-bolt.Velocity,id,1,.51f);
                bolt.Friendly=bolt.Returned=true;bolt.Owner=to;bolt.Power=2;
                bolt.Life=3;bolt.Sign=id;
            }
            RaiseGuard(technique.Power);
            if(FrostReady)React(Combo.Gale,Target);
        }else if(id==InkSigns.Frost){
            spentFrost=false;Frost=technique.Power;BindInk(Frost);
        }else if(id==InkSigns.Dew){
            Hearts=Min(Arts.Hearts,Hearts+1);
            Grace=Max(Grace,technique.Power);
        }else if(id==InkSigns.Lotus)Gather((int)technique.Power);
        ResolvePair(id,hand,aim);
        UsedSign=id;Fired=Max(Fired,.24f);
    }
}
