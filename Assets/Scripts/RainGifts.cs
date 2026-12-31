using UnityEngine;
using I=IslandItems;

// Island number is a stable key. The two receipts are stored with the purse,
// never with a network pose. Reconciliation repairs a crash between saves.
internal static class RainGifts {
    static readonly string[] names={"御风","碎墨","同行","迅游","高飞","星辉","归潮"};
    static readonly string[] power={
        "飞高 15 米 · Q 御风加速 · B 营造家园",
        "普攻第三击破墨 · 可击碎海底墨晶",
        "G 唤云鳐 · 榕树潭南岸 E 登叶舟",
        "深海迅游 · 水下 Q 免耗 · 透海明视",
        "自由高飞 · 穿云直达浮空花庭",
        "风弦星冲 · 净莲强化，向洪九购正卷",
        "普攻第三击激起潮浪 · 扫开周围墨弹"
    };
    static readonly int[] furnishings={1,4,5,8,2,9,10};
    internal static string Short(int i)=>names[i];
    internal static string Power(int i)=>power[i];
    internal static int Furniture(int i)=>furnishings[i];
    // Reward identity belongs to the island. Merchant stock may move to a
    // different workshop without changing a plan or duplicating a receipt.
    static readonly Piece[] blueprints={Piece.Grove,Piece.Pavilion,Piece.Bridge,Piece.Garden,
        Piece.Pen,Piece.Tower,Piece.Cottage};
    internal static int Plan(int i)=>41+(int)blueprints[i]-(int)Piece.Cottage;
    internal static int Jewel(int i)=>I.Wear+newJewel[i];
    static readonly int[] newJewel={0,3,7,1,4,8,9};
    internal const int Win=12,Return=22;
    internal static string Souvenir(int i)=>I.Name(Plan(i))+"图纸 · "+DewLedger.Furniture[Furniture(i)];
}

internal sealed partial class DewLedger {
    public int shorePrizes,tidePrizes,scrollLeaves,festivalGifts;
    internal bool Wrapped(int i)=>(uint)i<7 && (festivalGifts&(1<<i))!=0;
    internal string Unwrap(RainStory story,int i){
        if(!story.Wander || !story.Free(i) || story.Extras(i)<1)return "先净化本岛，完成一段岛上支线";
        if(Wrapped(i))return "已换过这份回晴礼";
        int kind=i%Varieties;
        if(herbs[kind]>97)return Herbs[kind]+"需要留出两株的位置";
        if(dew<3)return "回晴礼需要 3 雨露";
        dew-=3;festivalGifts|=1<<i;scrollLeaves+=2;
        ReceiveGoods(I.Herb+kind);ReceiveGoods(I.Herb+kind);
        return null;
    }
    internal void ValidatePrizes(){
        shorePrizes&=127;tidePrizes&=127;
        festivalGifts&=127;
        reefOpened&=127;reefTaken&=reefOpened;
        scrollLeaves=Mathf.Clamp(scrollLeaves,0,2*(Count(shorePrizes)+Count(festivalGifts)));
    }
    internal int Tuition(int id)=>scrollLeaves>=2?(InkManual.Price(id)+1)/2:InkManual.Price(id);
    void Keepsake(int item){
        if(Owns(item)){Grant(VillageMarket.Price(item));return;}
        ReceiveGoods(item);
    }
    internal bool Claim(RainStory story,int i){
        if((uint)i>=7)return false;
        int bit=1<<i;
        bool changed=false;
        if((shorePrizes&bit)==0 && story.Restored(i,ShoreVisit.Heart(i))){
            shorePrizes|=bit;Grant(RainGifts.Win);scrollLeaves+=2;
            Keepsake(RainGifts.Jewel(i));changed=true;
        }
        if((tidePrizes&bit)==0 && story.Free(i)){
            tidePrizes|=bit;Grant(RainGifts.Return);
            Keepsake(RainGifts.Plan(i));
            Keepsake(I.Home+RainGifts.Furniture(i)-1);
            changed=true;
        }
        return changed;
    }
}

public sealed partial class IslandGame {
    string CloudGreeting=>FlightRules.Rider(rain)?"风眠云海    ·    G 骑乘    ·    K 云上行记":
        "风眠云海    ·    穿过青色风弦门加速    ·    净化榕树岛后可骑乘";
    float windRush;
    float RideCurrent(float speed,float height,Vector3 move,float dt,bool fast){
        if(!rain.Wander)return speed;
        // Catch the column above a restored spring, or sprint over the open sea.
        bool jet=rain.Free(current) && (p-Spring(current)).sqrMagnitude<19*19;
        if(jet && p.y>GroundForFlight(p)+1.3f)windRush=3;
        else windRush=Mathf.Max(0,windRush-dt);
        if(move.sqrMagnitude<.01f)return speed;
        if(height>=105)return FlightRules.Star(rain) && flight.boost>0?
            speed+22*flight.boost:speed;
        float wind=windRush>0?Mathf.Clamp01(windRush):0;
        float pace=current<0?21:12.8f;
        return Mathf.Max(speed,Mathf.Lerp(fast?pace:speed,pace*1.36f,wind));
    }
    void RestorePrizes(){
        bool changed=false;
        for(int i=0;i<7;i++)changed|=dew.Claim(rain,i);
        if(changed)dew.Save();
    }
    string tideReceipt;
    void AwardTide(int island){
        tideReceipt=RainGifts.Souvenir(island);
        if(dew==null)return;
        int before=dew.dew;
        bool plan=dew.Owns(RainGifts.Plan(island)),decor=dew.Owns(I.Home+RainGifts.Furniture(island)-1);
        if(!dew.Claim(rain,island))return;
        dew.Save();
        string items=plan && decor?"图纸与摆件折价":plan?DewLedger.Furniture[RainGifts.Furniture(island)]+" · 图纸折价":
            decor?I.Name(RainGifts.Plan(island))+"图纸 · 摆件折价":tideReceipt;
        tideReceipt="雨露 +"+(dew.dew-before)+"   ·   "+items;
    }
    void AwardShore(int island){
        if(dew==null)return;
        int was=dew.dew;
        bool converted=dew.Owns(RainGifts.Jewel(island));
        if(!dew.Claim(rain,island))return;
        dew.Save();
        Say("守护者净化    ·    雨露 +"+(dew.dew-was)+"    ·    "+I.Name(RainGifts.Jewel(island))+(converted?"折价":"")+"    ·    卷页 ×2");
    }
    int chimePlot=-1;
    static int MementoIsland(RainStory story,int furnishing){
        if(furnishing>0)for(int i=0;i<7;i++)
            if(RainGifts.Furniture(i)==furnishing && story.Free(i))return i;
        return -1;
    }
    void ShineMementos(){
        bool visible=craft!=null && craft.terrace && dew!=null && !deep.Active && !aloft &&
            (p-craft.Home).sqrMagnitude<75*75;
        for(int j=0;j<DewLedger.Plots;j++){
            craft?.Nursery(dew,j,visible);
            int source=visible?MementoIsland(rain,dew.garden[j]):-1;
            rainVista.Memento(j,source,source<0?default:craft.Home+craft.Plot(j)+Vector3.up*.93f);
        }
    }
    void PlayMemento(){
        int near=-1,shore=-1;
        if(OnDeck && !menu && !dewOpen && !PackBlocking && !ritual.Talking){
            for(int j=0;j<DewLedger.Plots;j++){
                if(dew.garden[j]==0 || (craft.Home+craft.Plot(j)-p).sqrMagnitude>2.7f)continue;
                shore=MementoIsland(rain,dew.garden[j]);
                if(shore>=0){near=j;break;}
            }
        }
        if(near>=0 && chimePlot!=near){
            CloseSound(IslandSound.Fx.Chimes,.24f,.76f+shore*.085f);
            Say(NameOf(shore)+"    ·    "+RainLines.Whole[shore]);
        }
        chimePlot=near;
    }
}
