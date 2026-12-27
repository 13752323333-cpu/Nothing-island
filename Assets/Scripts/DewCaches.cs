using System;
using UnityEngine;

// Five fixed sites per island. The first survey is permanent. After that,
// just one box is replenished at a time and it always moves on collection.
internal sealed partial class DewLedger {
    internal const int CacheCount=5, FullShore=(1<<CacheCount)-1;
    static readonly int[] CachePay={4,6,8,12,16};
    internal static readonly string[] CacheTitles={"迎风木匣","苔径藏匣","花信药匣","石窟铜匣","山心宝匣"};
    public int[] foundBoxes=new int[7],seenBoxes=new int[7],springBoxes=new int[7];
    public int cachePin, springHarvest;
    // Zero also works for existing saves that predate the field guide.
    internal void ValidateCaches(){
        void Fit(ref int[] data){if(data==null || data.Length!=7)Array.Resize(ref data,7);}
        Fit(ref foundBoxes);Fit(ref seenBoxes);Fit(ref springBoxes);
        for(int i=0;i<7;i++){
            foundBoxes[i]&=FullShore;
            seenBoxes[i]=(seenBoxes[i]|foundBoxes[i])&FullShore;
            springBoxes[i]=foundBoxes[i]==FullShore?Mathf.Clamp(springBoxes[i],0,CacheCount-1):0;
        }
        springHarvest=Mathf.Clamp(springHarvest,0,999999);
        if(cachePin<1 || cachePin>7*CacheCount || !CacheAvailable((cachePin-1)/CacheCount,(cachePin-1)%CacheCount))
            cachePin=0;
    }
    internal int Surveyed {
        get{int count=0;foreach(int bits in foundBoxes)count+=Count(bits);return count;}
    }
    internal int Finds(int island)=>Count(foundBoxes[island]);
    internal bool Spring(int island)=>foundBoxes[island]==FullShore;
    internal bool CacheAvailable(int island,int slot){
        if(island<0 || island>=7 || slot<0 || slot>=CacheCount)return false;
        return Spring(island)?springBoxes[island]==slot:(foundBoxes[island]&(1<<slot))==0;
    }
    internal int Suggested(int island){
        if(cachePin>0 && (cachePin-1)/CacheCount==island && CacheAvailable(island,(cachePin-1)%CacheCount))
            return (cachePin-1)%CacheCount;
        if(Spring(island))return springBoxes[island];
        for(int j=0;j<CacheCount;j++)if(CacheAvailable(island,j))return j;
        return 0;
    }
    internal bool NeedsHerbs(int island,int slot)=>slot==2 || slot==4 || Spring(island);
    internal string CacheName(int island,int slot)=>Spring(island) && CacheAvailable(island,slot)?"回春匣":CacheTitles[slot];
    internal int CacheValue(int island,int slot)=>!CacheAvailable(island,slot)?0:
        Spring(island)?6:CachePay[slot]+(Finds(island)==CacheCount-1?8:0);
    // The two story locks on a shore consume one of each species in total.
    internal static int CacheHerb(int island,int slot,int side)=>(island+slot+side)%Varieties;
    internal int MissingHerb(int island,int slot){
        if(NeedsHerbs(island,slot)){
            for(int k=0;k<2;k++){
                int herb=CacheHerb(island,slot,k);
                if(herbs[herb]<1)return herb;
            }
        }
        return -1;
    }
    internal string CachePair(int island,int slot)=>Herbs[CacheHerb(island,slot,0)]+"、"+Herbs[CacheHerb(island,slot,1)];
    internal bool WalletFits(int island,int slot)=>dew<=999999-CacheValue(island,slot);
    internal int Unseal(int island,int slot){
        if(!CacheAvailable(island,slot) || MissingHerb(island,slot)>=0 || !WalletFits(island,slot))return 0;
        int value=CacheValue(island,slot);
        if(NeedsHerbs(island,slot))
            for(int k=0;k<2;k++)herbs[CacheHerb(island,slot,k)]--;
        if(Spring(island))springHarvest=Mathf.Min(999999,springHarvest+1);
        foundBoxes[island]|=1<<slot;
        seenBoxes[island]|=1<<slot;
        if(Spring(island))springBoxes[island]=(slot+2)%CacheCount;
        if(cachePin==island*CacheCount+slot+1)cachePin=0;
        Adventure();
        return Grant(value);
    }
}
