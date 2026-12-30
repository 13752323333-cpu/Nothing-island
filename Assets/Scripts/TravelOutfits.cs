using UnityEngine;
using static ForestMesh;

// The save stores these IDs, independent of the satchel, its hotbar and
// the four combat relic slots. Zero is always the original pair of garments.
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
internal readonly struct TravelOutfit {
    internal readonly string name,stitch;
    internal readonly int price;
    internal readonly Color ground,panel,thread,wing;
    TravelOutfit(string name,string stitch,int price,int ground,int panel,int thread,int wing){
        this.name=name;this.stitch=stitch;this.price=price;
        this.ground=C(ground);this.panel=C(panel);this.thread=C(thread);this.wing=C(wing);
    }

    // The maker for each new outfit is the resident of shore id - 1.
    internal static readonly TravelOutfit[] All={
        new TravelOutfit("初遇","素白花衣，保留最初的翅色。",0,0xfffbeb,0xb8c799,0xffd888,0xffe6bf),
        new TravelOutfit("苔铃晨露","层叠的苔叶间，藏着一串白铃兰。",0,0x12605a,0x8fd674,0xffdf86,0x65efbc),
        new TravelOutfit("秋笺","折纸披肩收进晚霞，朱红的信结留在领口。",12,0x943d2a,0xffd990,0xffedb4,0xffb252),
        new TravelOutfit("潮汐水手","海浪沿着深蓝衣摆翻涌，领巾系成水手结。",16,0x154789,0x47d6e7,0xfff4cc,0x55bdff),
        new TravelOutfit("樱雨花信","肩头盛放的重瓣樱，和落在衣摆上的碎花。",20,0xb32b62,0xffacbb,0xffe7b3,0xff83bb),
        new TravelOutfit("赤焰金铃","赤红肩甲镶着金边，三枚铜铃悬在胸前。",24,0x422238,0xf04b24,0xffc04b,0xff714c),
        new TravelOutfit("星河入梦","弯月扣住夜色，星点从肩头铺到衣角。",32,0x28245f,0x9672f8,0x89ffff,0x9785ff),
        new TravelOutfit("竹影听潮","细竹篾交叠成纹，长叶收在青玉扣下。",28,0x124458,0x2bc097,0xffcd6b,0x42d6d6)
    };
    internal static bool Valid(int id)=>id>=0 && id<All.Length;
}

internal sealed partial class DewLedger {
    public int outfits,outfit;
    internal bool HasOutfit(int id)=>id==0 || TravelOutfit.Valid(id) && (outfits&(1<<id))!=0;
    void ValidateOutfits(){
        outfits=outfits<0?0:outfits&((1<<TravelOutfit.All.Length)-2);
        if(!HasOutfit(outfit))outfit=0;
    }

    // Any resident can sell the six paid designs. Gifts are collected
    // directly from the maker. A player without a seller may only change.
    internal bool MakerGift(int id)=>id>0 && TravelOutfit.Valid(id) && !HasOutfit(id) &&
        (id==1 || Finished(id-1));

    internal int OutfitPrice(int host,int id){
        if(!TravelOutfit.Valid(id) || id==0 || host<0 || host>=IslandFolk.Names.Length || HasOutfit(id))return -1;
        // A ready gift stays free even when browsing a different shop.
        if(MakerGift(id))return host==id-1?0:-1;
        return TravelOutfit.All[id].price;
    }

    internal bool ChangeOutfit(int id){
        if(!HasOutfit(id) || outfit==id)return false;
        outfit=id;
        return true;
    }

    internal bool AcquireOutfit(int host,int id){
        int price=OutfitPrice(host,id);
        if(price<0 || dew<price)return false;
        dew-=price;
        outfits|=1<<id;
        outfit=id;
        return true;
    }
}
