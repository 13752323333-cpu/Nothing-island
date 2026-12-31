using System;
using UnityEngine;

// The round planter has four seed trays. Its saved quarter-turn chooses the
// NEXT planting. Lifting or turning a full pot never replaces a live crop.
internal sealed partial class DewLedger {
    internal const float GrowSeconds=60;
    public int[] seedlings=new int[Plots];  // zero for fallow, otherwise species + 1
    public float[] ripening=new float[Plots];
    internal void ValidateNursery(){
        if(seedlings==null || seedlings.Length!=Plots)Array.Resize(ref seedlings,Plots);
        if(ripening==null || ripening.Length!=Plots)Array.Resize(ref ripening,Plots);
        for(int i=0;i<Plots;i++){
            if(seedlings[i]<1 || seedlings[i]>Varieties || !Has(13))seedlings[i]=0;
            if(!(ripening[i]>=0 && ripening[i]<=GrowSeconds))ripening[i]=GrowSeconds;
            if(seedlings[i]==0)ripening[i]=0;
        }
    }
    internal bool GrowAtHome(float dt){
        bool ripe=false;
        if(dt<=0)return false;
        for(int i=0;i<Plots;i++)if(garden[i]==1 && seedlings[i]>0 && ripening[i]>0){
            ripening[i]=Mathf.Max(0,ripening[i]-dt);
            ripe|=ripening[i]<=0;
        }
        return ripe;
    }
    internal string GardenHint(int i){
        if(seedlings[i]==0)return "E 播种浇水 · "+Herbs[turn[i]];
        int kind=seedlings[i]-1;
        return ripening[i]>0?Herbs[kind]+" · "+Mathf.CeilToInt(ripening[i])+" 秒成熟":
            herbs[kind]>=99?Herbs[kind]+" · 药草已满":"E 收获 · "+Herbs[kind];
    }
    internal bool Tend(int i,out string message){
        message=null;
        if((uint)i>=Plots || garden[i]!=1)return false;
        int kind=seedlings[i]-1;
        if(kind<0){
            kind=turn[i];seedlings[i]=kind+1;ripening[i]=GrowSeconds;
            int gift=Water();
            message="种下"+Herbs[kind]+"    ·    一分钟后采收"+(gift>0?"    ·    雨露 +"+gift:"");
            return true;
        }
        if(ripening[i]>0 || herbs[kind]>=99){message=GardenHint(i);return false;}
        ReceiveGoods(IslandItems.Herb+kind);
        seedlings[i]=0;ripening[i]=0;
        message=Herbs[kind]+" +1    ·    按 E 再种一株";
        return true;
    }
}

internal sealed partial class DewCraft {
    readonly Transform[] crop=new Transform[DewLedger.Plots];
    readonly int[] shownCrop=new int[DewLedger.Plots];
    internal void Nursery(DewLedger data,int i,bool show){
        int species=show && types[i]==1 && data.garden[i]==1?data.seedlings[i]:0;
        var plant=crop[i];
        if(species==0){
            if(plant && plant.gameObject.activeSelf)plant.gameObject.SetActive(false);
            return;
        }
        if(!plant || shownCrop[i]!=species){
            Release(plant);
            shownCrop[i]=species;
            crop[i]=plant=GrowSprig(species-1);
            plant.SetParent(terrace,false);
        }
        if(!plant.gameObject.activeSelf)plant.gameObject.SetActive(true);
        float maturity=1-data.ripening[i]/DewLedger.GrowSeconds;
        plant.localPosition=Plot(i)+Vector3.up*(.42f+.10f*data.harvest);
        plant.localScale=Vector3.one*Mathf.Lerp(.27f,.92f,maturity);
    }
}
