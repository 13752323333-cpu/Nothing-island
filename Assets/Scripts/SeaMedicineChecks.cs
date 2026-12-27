#if UNITY_EDITOR
using System;
using UnityEngine;
using UnityEditor.SceneManagement;
using static UnityEngine.Vector3;
using I=IslandItems;

public static class SeaMedicineChecks {
    static void Need(bool ok,string why){
        if(!ok)throw new InvalidOperationException("Sea medicine: "+why);
    }
    static DewLedger Reload(DewLedger d)=>DewLedger.Decode(JsonUtility.ToJson(d));
    public static void Run(){
        Need(Application.isBatchMode,"run in a test scene");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var d=DewLedger.Decode("{\"wild\":[3],\"herbs\":[3]}");
        var pack=d.OpenBag(false);
        var vitals=new TravelerVitals();
        var duel=new InkDuel();
        Need(pack.At(pack.Find(I.Herb)).count==3 && !d.Consume(0,vitals,duel),"wild migration and full health");
        duel.Begin(0,zero,zero,forward);duel.RestoreHearts(1);
        vitals.Record(duel);
        Need(d.Consume(0,vitals,duel) && duel.Hearts==2 && d.Packed(0)==2,"heal in battle");
        duel.Stop();Need(vitals.Life(duel,d)==2,"carry health");
        for(int i=0;i<200;i++)vitals.Accelerate(true,.1f);
        Need(!vitals.Accelerate(true,.1f) && vitals.energy==0,"fatigue");
        Need(vitals.Pay(100) && !vitals.Pay(1),"cannot overspend");
        Need(d.Pick(1) && d.Pick(2) && d.Consume(1,vitals,duel) && d.Consume(2,vitals,duel) &&
            vitals.energy==40 && vitals.mana==35,"land remedies");
        vitals.Tick(22,false,true);
        Need(vitals.Life(duel,d)==3 && vitals.energy==100 && vitals.mana==100,"rest");
        d=new DewLedger();
        using var sea=new DeepSea(false);
        int visits=0;
        for(int s=0;s<7;s++){
            sea.Open(s);
            sea.TideHarvest(d,0,0);
            for(int i=0;i<DeepSea.HarvestCount;i++){
                var point=sea.HarvestPoint(i);
                Need(Physics.Raycast(point,-up,2,1<<IslandContact.Layer),"unsupported "+s+"/"+i);
                var feet=point+up*.48f;
                Need(!Physics.CheckCapsule(feet+up*.6f,feet+up*2,.5f,IslandContact.Obstacles,QueryTriggerInteraction.Ignore),
                    "blocked "+s+"/"+i);
                Need(sea.ClosestHarvest(d,feet,out float gap)==i && gap<=3.4f,"reach "+s+"/"+i);
                if(i<DewLedger.SeaKinds)Need(d.PickSea(s,i) && !d.PickSea(s,i),"regrow lock");
                else{
                    int key=i-DewLedger.SeaKinds;
                    Need(d.OpenSeaChest(s,key)>0 && d.OpenSeaChest(s,key)==0,"open once");
                }
                sea.TideHarvest(d,i,1);
                visits++;
            }
            d=Reload(d);
            Need(sea.ClosestHarvest(d,zero,out _)<0 && d.dew==(s+1)*30,"persistent loot "+s);
            sea.Close();
        }
        d.Grow(119);d=Reload(d);
        Need(!d.PickSea(0,1),"cooldown saved");
        d.Grow(1);Need(d.PickSea(0,1) && d.SeaOpen(0,1),"only plants regrow");
        for(int i=0;i<DewLedger.SeaKinds;i++){
            int id=I.SeaHerb+i,k=I.PlantType(id),count=d.Packed(k);
            var bag=d.OpenBag(false);
            Need(count>=7 && bag.Find(id)>=0 && VillageMarket.Seller(id)<0,"marine stack "+i);
            duel.Begin(0,zero,zero,forward);duel.RestoreHearts(1);
            vitals.energy=vitals.mana=0;
            var v=TravelerVitals.Remedies[k];
            Need(d.Consume(k,vitals,duel) && bag.At(bag.Find(id)).count==count-1 &&
                duel.Hearts==1+v.life && vitals.mana==v.mana && vitals.energy==v.energy,"dose "+i);
        }
        Debug.Log($"MEDICINE {visits} seabed sites, 10 remedies, recovery and save checks passed");
    }
}
#endif
