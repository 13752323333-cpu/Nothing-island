using System;
using UnityEngine;

// Each plant has a stable shore and patch number. Timers count play time,
// including time on another island, and survive saving halfway through.
internal sealed partial class DewLedger {
    public const int NearbyPatches=8, Varieties=4, Patches=NearbyPatches+Varieties, OrderGift=14;
    internal const int TrailSlots=Patches+Varieties, WildPatches=160;
    internal const int FieldSlots=TrailSlots+WildPatches, ShootCount=7*FieldSlots;
    // Append the wild patches after the 84 original and 28 trail timers.
    // All blocks are multiples of four so Species works for slots and save ids.
    internal static int PatchIndex(int island,int slot)=>slot<Patches?island*Patches+slot:
        slot<TrailSlots?7*Patches+island*Varieties+slot-Patches:
        7*TrailSlots+island*WildPatches+slot-TrailSlots;
    public const float Regrow=120;
    public const int HerbTrail=8+Sites, PickTrail=HerbTrail+7, RimTrail=PickTrail+Varieties, EndTrail=RimTrail+Varieties;
    public static readonly string[] Herbs={"绯露花","月白草","星灯穗","碧波叶"};
    public static readonly int[] Petal={0xff7897,0xfff6da,0xffc054,0x54eacc};
    public static readonly string[] Rouge={"绯云胭脂","星灯引蝶","月芽耳坠","七岛花信"};
    public static readonly string[] Scent={
        "暖调胭脂，耳畔开出一对小花","金蝶寻找 18 米内的药草，按 Y 转向",
        "弯月下悬着一滴碧色露珠","花耳坠与双蝶，优先找 26 米内未采过的外环药草"
    };
    public static readonly string[] Requests={
        "给雪耳兔做一个闻得到花香的软枕。","小鹿想把月白草夹进回信里。",
        "给守灯人编一根会发光的灯芯。","雏鸟要为第一次远行准备花冠。",
        "留两种颜色，补好伞面上的花。","把星灯和碧叶编成送给鲸的花环。",
        "让旧门上也开出四种颜色的花。"
    };
    public static readonly string[] Replies={
        "小兔枕着花香，慢慢合上了眼睛。","送信的小鹿在纸上印了一枚蹄印。",
        "灯芯亮了，渡口的人也笑了。","小花冠跟着雏鸟飞过了枝头。",
        "两个人把伞举高了些，好让你也走进来。","花环顺水漂下去，远处有一声回应。",
        "老门吱呀一声，像是在说谢谢。"
    };
    // Preserve the original pigment bits and active slot in older saves.
    // Rows 0..2 are floral recipes. Rows 3..9 are one-time commissions.
    static readonly int[,] Need={
        {1,1,0,0},{0,1,1,0},{0,0,1,1},
        {1,0,0,1},{0,2,1,0},{0,0,2,1},{2,1,0,0},{1,0,1,0},{0,0,1,2},{1,1,1,1}
    };
    public int[] herbs=new int[Varieties];
    public float[] shoots=new float[ShootCount];
    public int pigments,makeup,orders,outer;
    public static int Species(int patch)=>patch%Varieties;
    public bool Made(int i)=>i>=0 && i<4 && (pigments&(1<<i))!=0;
    public bool Delivered(int i)=>i>=0 && i<7 && (orders&(1<<i))!=0;
    void ValidateHerbs(){
        if(herbs==null || herbs.Length!=Varieties)Array.Resize(ref herbs,Varieties);
        if(shoots!=null && shoots.Length==7*NearbyPatches){
            var old=shoots;shoots=new float[ShootCount];
            for(int i=0;i<7;i++)Array.Copy(old,i*NearbyPatches,shoots,i*Patches,NearbyPatches);
        }else if(shoots==null || shoots.Length!=ShootCount)Array.Resize(ref shoots,ShootCount);
        for(int i=0;i<herbs.Length;i++)herbs[i]=Mathf.Clamp(herbs[i],0,99);
        for(int i=0;i<shoots.Length;i++)if(!(shoots[i]>=0 && shoots[i]<=Regrow))shoots[i]=0;
        ValidateSeaPlants();
        orders&=127;outer&=(1<<(7*Varieties))-1;
        pigments&=15;
        if(makeup<1 || makeup>4 || !Made(makeup-1))makeup=0;
        if(follow>HerbTrail && follow<=PickTrail && Delivered(follow-1-HerbTrail))follow=0;
    }
    public void Grow(float dt){
        for(int i=0;i<seaRegrow.Length;i++)seaRegrow[i]=Mathf.Max(0,seaRegrow[i]-dt);
        for(int i=0;i<shoots.Length;i++)if(shoots[i]>0)shoots[i]=Mathf.Max(0,shoots[i]-dt);
    }
    static int OuterMark(int patch)=>patch>=7*Patches || patch%Patches<NearbyPatches?0:1<<(patch/Patches*Varieties+Species(patch));
    public bool FirstSprig(int patch)=>patch>=0 && patch<shoots.Length && (OuterMark(patch)&~outer)!=0;
    public bool Pick(int patch){
        if(patch<0 || patch>=shoots.Length || shoots[patch]>0)return false;
        int type=Species(patch);
        if(herbs[type]>=99)return false;
        herbs[type]++;shoots[patch]=Regrow;
        if(doublePicks>0 && herbs[type]<99){
            doublePicks--;herbs[type]++;
        }
        if(FirstSprig(patch)){outer|=OuterMark(patch);Grant(3);Adventure();}
        if(follow==1+PickTrail+type || follow==1+RimTrail+type && OuterMark(patch)!=0)follow=0;
        return true;
    }
    public int Missing(int plan){
        for(int i=0;i<Varieties;i++)if(herbs[i]<Need[plan,i])return i;
        return -1;
    }
    public string Ingredients(int plan){
        string s="";
        for(int i=0;i<Varieties;i++){
            int n=Need[plan,i];
            if(n>0)s+=(s.Length>0?"   ":"")+Herbs[i]+" ×"+n;
        }
        return s;
    }
    void Use(int plan){
        for(int i=0;i<Varieties;i++)herbs[i]-=Need[plan,i];
    }
    public bool ApplyMakeup(int i){
        if(!Made(i))return false;
        makeup=makeup==i+1?0:i+1;
        return true;
    }
    public int Deliver(int island){
        if(island<0 || island>=7 || Delivered(island) || Missing(island+3)>=0)return 0;
        Use(island+3);orders|=1<<island;
        if(follow==1+HerbTrail+island)follow=0;
        Adventure();
        return Grant(OrderGift);
    }
}
