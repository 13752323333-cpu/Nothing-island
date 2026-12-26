#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

// Exercises the persisted state through JSON without consulting PlayerPrefs.
// Play checks and artwork previews never need to unlock a user's real save.
internal static class DewChecks {
    static void Require(bool ok,string label){
        if(!ok)throw new InvalidOperationException("After rain · "+label);
    }
    static DewLedger RoundTrip(DewLedger d)=>DewLedger.Decode(JsonUtility.ToJson(d));
    static void CheckFlowers(){
        var d=RoundTrip(new DewLedger());
        Require(!d.Pick(-1) && !d.Pick(d.shoots.Length) && !d.ApplyMakeup(0) && d.Deliver(0)==0,"empty herb bag");
        d.follow=1+DewLedger.PickTrail;
        Require(d.Pick(0) && d.follow==0 && !d.Pick(0) && d.herbs[0]==1,"picked once");
        d.Grow(63);d=RoundTrip(d);
        Require(!d.Pick(0) && d.shoots[0]==57 && !d.ApplyMakeup(0) && d.herbs[0]==1,"partial ingredients and reload");
        d.Grow(57);
        Require(d.Pick(0) && d.Pick(1) && d.ApplyMakeup(0) && d.makeup==1 && d.herbs[0]==1 && d.herbs[1]==0,"first recipe");
        Require(d.ApplyMakeup(0) && d.makeup==0 && d.ApplyMakeup(0) && d.herbs[0]==1 && !d.ApplyMakeup(3),"reusable and locked");
        d=RoundTrip(d);
        Require(d.Made(0) && d.makeup==1 && d.shoots[0]>0 && d.Deliver(0)==0 && d.herbs[0]==1,"retained cosmetic");
        d.herbs[0]=99;Require(!d.Pick(4) && d.shoots[4]==0,"full bag");
        d=RoundTrip(new DewLedger());
        for(int island=0;island<7;island++){
            for(int j=0;j<DewLedger.Patches;j++)Require(d.Pick(island*DewLedger.Patches+j),"local supply");
            d.follow=1+DewLedger.HerbTrail+island;
            Require(d.Deliver(island)==14 && d.Deliver(island)==0 && d.follow==0,"one handover");
            d=RoundTrip(d);
            Require(d.Made(3)==(island==6),"seven island reward");
            Array.Clear(d.herbs,0,d.herbs.Length);
        }
        Require(d.dew==98+84 && d.ApplyMakeup(3) && d.makeup==4 && DewLedger.Count(d.outer)==28,"all herb gifts");
        d.Grow(120);d.follow=1+DewLedger.RimTrail;
        Require(d.Pick(0) && d.follow!=0 && d.Pick(8) && d.follow==0 && d.dew==182,"outer patrol does not repay");
        d=DewLedger.Decode("{\"orders\":1,\"makeup\":4,\"follow\":27,\"herbs\":[-4,428],\"shoots\":[-1,140]}");
        Require(d.makeup==0 && d.follow==0 && d.herbs[0]==0 && d.herbs[1]==99 && d.shoots[1]==0 && d.shoots.Length==84,"herb migration");
    }
    [MenuItem("Kongling/Check After Rain")]
    internal static void Run(){
        CheckFlowers();
        foreach(int ending in new[]{0,1,2}){
            for(int seas=0;seas<128;seas++)foreach(int answer in new[]{0,4}){
                var record=new RainStory(false,seas|(ending<<7),memory:answer);
                Require(FlightRules.Free(record)==(seas==127 && ending!=0 && answer==4),"old door gate");
            }
        }
        var d=RoundTrip(new DewLedger());
        d.follow=7;Require(RoundTrip(d).follow==7,"resume tracking");
        Require(!d.Purchase(0) && !d.Wear(0) && !d.Call(0) && d.dew==0 && d.active==-1,"empty purse");
        Require(!d.Purchase(-1) && !d.Purchase(24) && !d.Wear(15) && d.Arrange(8,1,0)<0,"bounds");
        Require(d.Explore(0)==18 && d.Explore(0)==0 && d.Call(0) && d.Befriend()==6 && d.Befriend()<0,"first ruin");
        Require(d.Purchase(0) && d.Wear(0) && !d.Purchase(0) && d.dew==12,"single debit");
        d=RoundTrip(d);
        Require(d.worn[0]==0 && d.Has(0) && d.Wear(0) && d.worn[0]==-1 && d.dew==12,"unwear");
        Require(d.Explore(1)==12 && d.Explore(14)==24 && d.circuit==0 && d.circuits==1,"sea and sky circuit");
        Require(d.Explore(14)==0 && d.Explore(0)==0 && d.Explore(1)==12 && d.circuits==2,"repeat tour");
        for(int i=2;i<18;i++)d.Explore(i);
        Require(DewLedger.Count(d.chart)==18 && d.Explore(-1)==0 && d.Explore(18)==0,"eighteen destinations");
        int saved=d.dew;
        for(int i=6;i>=0;i--){
            for(int step=0;step<DewLedger.Steps(i);step++){
                Require(d.Advance(i,step+1)==0 && d.story[i]==step,"no skipped chapter");
                int photo=i==6?d.NextPage:-1;
                if(i==6 && step==2)Require(d.Advance(6,2,0)==0 && d.story[6]==2,"duplicate landscape");
                d.Advance(i,step,photo);d=RoundTrip(d);
                Require(d.story[i]==step+1 && d.Advance(i,step,photo)==0,"single chapter credit");
            }
            Require(d.Finished(i) && d.CanCall(i),"chapter gift");
        }
        Require(d.Chapters==7 && d.dew==saved+7*DewLedger.ChapterGift && d.album==63,"all letters");
        Require(d.follow==0,"completed trail clears on reload");
        saved=d.dew;
        for(int i=0;i<7;i++){
            Require(d.weather==i && d.Gather()==0,"event begins");
            d=RoundTrip(d);
            Require(d.Gather()==0 && d.Gather()==16 && d.Gather()==0,"event once");
            Require(!d.Tick(119) && d.Tick(61) && d.gathered==0,"event rotation");
        }
        Require(d.dew==saved+112 && d.attended==127 && d.weather==0,"full season");
        d.Gather();d.Gather();Require(d.Gather()==8,"return event");
        Require(d.Arrange(0,1,5)==3 && d.Arrange(0,1,1)==0 && d.turn[0]==1,"one-time gardening");
        Require(d.Water()==3 && d.Water()<0,"watering cadence");
        d.Tick(60);Require(d.Water()==3,"bud");
        d.Tick(60);Require(d.Water()==10 && d.Water()<0,"flower");
        for(int i=0;i<12;i++){
            if(!d.Has(i))Require(d.Purchase(i),"reachable wardrobe");
            Require(d.Wear(i),"equip");
        }
        for(int i=1;i<12;i++){
            if(!d.Has(i+12))Require(d.Purchase(i+12),"reachable garden");
            Require(d.Arrange(i%8,i,3)>=0,"layout");
        }
        d=RoundTrip(d);
        for(int i=0;i<4;i++)Require(d.worn[i]==i*3+2,"four independent slots");
        for(int i=0;i<7;i++){
            if(d.active!=i)Require(d.Call(i),"adopt");
            for(int j=d.bond[i];j<6;j++){
                d.Adventure();Require(d.Befriend()>=0 && d.Befriend()<0,"bond needs activity");
            }
            d.Adventure();Require(d.Befriend()<0 && d.Level(i)==3,"bond limit");
        }
        var old=DewLedger.Decode("{\"dew\":-22,\"weather\":-1,\"story\":[100],\"active\":73,\"garden\":[89],\"worn\":[0,1,2,3]}");
        Require(old.dew==0 && old.active==-1 && old.weather==0 && old.worn[0]==-1 && old.garden[0]==0,"safe migration");
        Debug.Log("After rain passed: 768 unlocks, 18 sites, 7 chapters, 7 events, 7 companions, 12 looks, 8 plots, 84 sprigs, 7 commissions, 4 pigments, reload and duplicate guards.");
    }
}
#endif
