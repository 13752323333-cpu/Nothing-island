using System;
using I=IslandItems;

// Stable item IDs are shared by the bag, the wheel and the seven counters.
internal static class VillageMarket {
    static readonly int[] Sellers={
        -1,
        0,0,2,2,5,4,4,4, 6,6,6,1,2,2,0,5, 6,6,1,6,6,4,6,1,
        3,3,0,3,0,2,3,3, 0,0,3,0,1,2,3,5,
        -1,-1,-1,-1,-1,-1,-1,-1,
        0,4,6,1,4,0,1,3,5,2,1,6,
        0,3,4,1,4,3,0,2,5,1,3,5,
        3,0,5,2, 3,5,2,6, 0,1,2,3,4,5,6,
        0,0,1,5,0,1,1,4, 6,4,3,0,2,2
    };
    internal static bool Plan(int id)=>id>=41 && id<I.Home;
    internal static int Seller(int id)=>!I.Valid(id) || I.Marine(id)?-1:Plan(id)?BuildingTrade.Seller[id-41]:Sellers[id];
    internal static int Price(int id){
        if(Plan(id))return BuildingTrade.Price[id-41];
        if(id<I.Home)return id<25?4:id<36?6:10;
        if(id<I.Clear)return DewLedger.Cost(12+I.Furniture(id));
        if(id>=I.Wear && id<I.Herb)return DewLedger.Cost(id-I.Wear);
        if(I.Stackable(id))return 2;
        if(id>=I.Flower && id<I.Bell)return id<I.Pet?8:12;
        return 4;
    }
    internal static string Cost(int id)=>I.Marine(id)?"潜入深海采集":Price(id)+" 雨露";
    internal static int[] Stock(int who){
        var items=new System.Collections.Generic.List<int>();
        foreach(int page in new[]{I.OutfitPage,I.TravelPage,I.PlantsPage,I.PetPage,I.PlanPage,
            I.ToolPage,I.HomePage,I.FarmPage,I.BuildPage})
            for(int id=1;id<=I.Port;id++)if(I.Page(id)==page && Seller(id)==who)items.Add(id);
        return items.ToArray();
    }
}

internal sealed partial class DewLedger {
    // Older saves recorded wild harvests as a subset of herbs. The total
    // already includes them, so no conversion or second credit is needed.
    public bool[] purchased=new bool[I.Port+1];
    void ValidateMarket(bool legacy){
        if(purchased==null || purchased.Length!=I.Port+1)Array.Resize(ref purchased,I.Port+1);

        drawings&=255;
        if(!legacy)return;
        // Preserve old placements and friendships once, before applying the new ownership rules.
        for(int i=0;i<Plots;i++)if(garden[i]==1 || garden[i]==2)owned|=1<<(12+garden[i]);
        for(int i=0;i<7;i++)if(active==i || bond[i]>0 || story[i]>0 || (chart&(3<<(2*i)))!=0)
            purchased[I.Pet+i]=true;
    }
    internal bool Owns(int id){
        if(!I.Valid(id))return false;
        if(VillageMarket.Plan(id))return (drawings&(1<<(id-41)))!=0;
        if(id>=I.Home && id<I.Clear)return Has(12+I.Furniture(id));
        if(id>=I.Wear && id<I.Herb)return Has(id-I.Wear);
        if(I.Stackable(id))return Packed(I.PlantType(id))>0;
        if(id>=I.Flower && id<I.Pet)return Made(id-I.Flower);
        return purchased[id];
    }
    internal string Exchange(int who,int id,bool plants){
        if(plants)return "草药可服用或交付委托，交易请使用雨露";
        if(!I.Valid(id) || I.Marine(id) || VillageMarket.Seller(id)!=who)return "这位村民没有这件物品";
        if(I.Stackable(id)){
            if(herbs[id-I.Herb]>=99)return "这种草药已满";
        }else if(Owns(id))return "已经拥有，无需重复兑换";
        int cost=VillageMarket.Price(id);
        if(dew<cost)return "雨露不足，需要 "+cost+" 雨露";
        dew-=cost;ReceiveGoods(id);return null;
    }
    void ReceiveGoods(int id){
        if(VillageMarket.Plan(id))drawings|=1<<(id-41);
        else if(id>=I.Home && id<I.Clear)owned|=1<<(12+I.Furniture(id));
        else if(id>=I.Wear && id<I.Herb)owned|=1<<(id-I.Wear);
        else if(I.Stackable(id))herbs[id-I.Herb]++;
        else if(id>=I.Flower && id<I.Pet)pigments|=1<<(id-I.Flower);
        else purchased[id]=true;
        var pack=OpenBag(false);
        if(!I.Stackable(id))pack.Receive(id);
    }
}
