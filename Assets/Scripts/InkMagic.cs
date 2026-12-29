using UnityEngine;
using static UnityEngine.Mathf;

// Stable wardrobe order. No jewelry can teach, bind or replace a technique.
internal sealed class InkJewel {
    internal readonly int Price;
    internal readonly string Passive;
    internal InkJewel(int price,string passive){Price=price;Passive=passive;}
}
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
internal readonly partial struct InkArts {
    internal static readonly InkJewel[] Jewels={
        new InkJewel(12,"普攻加速 · 闪避少耗 5 体力 · 双星少耗 2 法力"),
        new InkJewel(24,"每两击追加一束 · 闪避间隔减 0.12 秒 · 花雨多一瓣"),
        new InkJewel(40,"每四击威力至少 5 · 全反击 +2 · 凝露冷却减 3 秒"),
        new InkJewel(15,"开场三瓣 · 精准格挡间隔减 0.15 秒 · 回风冷却减 2 秒"),
        new InkJewel(28,"净莲只需两瓣 · 格挡凝一瓣 · 回风延至 1.9 秒"),
        new InkJewel(48,"精准格挡回 10 体力 · 净莲回两点心光 · 回风延至 3 秒"),
        new InkJewel(18,"心光上限五点 · 闪过飞刺回 4 法力 · 凝霜少耗 8 法力"),
        new InkJewel(32,"精准窗口延长 0.07 秒 · 凝霜延至 2.8 秒"),
        new InkJewel(56,"受击保护 2.8 秒 · 闪避无敌 0.33 秒 · 凝霜延至 4.2 秒"),
        new InkJewel(21,"闪过飞刺凝一瓣 · 净莲清刺护身 · 点莲冷却减 2 秒"),
        new InkJewel(38,"精准格挡再凝一瓣 · 净莲追加六束 · 点莲凝聚两瓣"),
        new InkJewel(64,"全反击定身 1 秒 · 净莲追加三束并定身 · 点莲凝聚三瓣")
    };
    static readonly InkTechnique[] Boosts={
        new InkTechnique(3,6,2),new InkTechnique(10,26,6),new InkTechnique(11,30,2),
        new InkTechnique(6,18,1.5f),new InkTechnique(8,18,1.9f),new InkTechnique(8,18,3),
        new InkTechnique(10,14,2.4f),new InkTechnique(10,22,2.8f),new InkTechnique(10,22,4.2f),
        new InkTechnique(4,14,1),new InkTechnique(6,14,2),new InkTechnique(6,14,3)
    };
    internal static string Bonus(int id)=>School(id)+" · "+Jewels[id].Passive;
    readonly int worn,bindings;
    internal bool CanBloom=>Grants(InkManual.Bloom);
    internal readonly int Weapon;
    internal InkWeapon Arm=>InkWeapon.Rack[Weapon];
    internal int EvadeCost=>Has(0)?15:20;
    internal float EvadeTime=>Has(8)?.33f:.25f;
    internal float ParryWindow=>Arm.Window+(Has(7)?.07f:0);
    internal int Riposte=>Arm.Counter+(Has(2)?2:0);
    internal float CounterTime=>Weapon==InkWeapon.Bow?1.6f:1.1f;
    internal float GuardRecovery=>Has(3)?.4f:.55f;
    internal int GuardPetals=>Has(4)?1:0;
    internal int At(int slot)=>slot>=0 && slot<4?(bindings>>(slot*4))&15:0;
    internal int Key(int sign){
        if(sign>0)for(int i=0;i<4;i++)if(At(i)==sign)return i+1;
        return 0;
    }
    internal bool Grants(int sign)=>Key(sign)!=0;
    InkTechnique Technique(int id){
        int first=id switch{
            InkSigns.Stars=>0,InkSigns.Rain=>1,InkSigns.Dew=>2,InkSigns.Return=>3,
            InkSigns.Frost=>6,InkSigns.Lotus=>9,_=>-1
        };
        if(first<0)return InkSigns.Slottable(id)?InkTechnique.Base[id]:null;
        for(int i=first;i<(first<3?first+1:first+3);i++)if(Has(i))return Boosts[i];
        return InkTechnique.Base[id];
    }
    internal InkTechnique Equipped(int sign)=>Grants(sign)?Stats(sign):null;
    internal int ManaCost(int sign)=>Equipped(sign)?.Mana??0;
    // Remote equipment only selects the mesh, gesture and trail. The
    // spectator never receives a ledger, skill bindings or relic stats.
    InkArts(int model){worn=bindings=0;Weapon=Clamp(model,0,InkWeapon.Count);}
    internal static InkArts Replica(int model)=>new InkArts(model);
    internal InkArts(DewLedger data){
        worn=bindings=0;
        Weapon=data!=null && data.OwnWeapon(data.weapon)?data.weapon:0;
        if(data==null)return;
        for(int i=0;i<4;i++){
            int id=data.Bound(i);
            if(InkSigns.Slottable(id) && data.Studied(id))bindings|=id<<(4*i);
            if(data.worn==null || i>=data.worn.Length)continue;
            int style=data.worn[i];
            if(style>=0 && style/3==i && data.Has(style))worn|=1<<style;
        }
    }
    internal bool Has(int id)=>id>=0 && id<Jewels.Length && (worn&(1<<id))!=0;
    internal int Hearts=>Has(6)?5:3;
    internal int Petals=>Has(4)?2:4;
    internal int StartPetals=>Has(3)?3:0;
    internal float Safety=>Has(8)?2.8f:1.08f;
    internal float Delay=>(Has(0)?.48f:.77f)*Arm.Tempo;
    internal int Skill=>Has(9)?1:Has(10)?2:Has(11)?3:0;
    internal int Volley=>Has(9)?2:Has(10)?7:Has(11)?4:1;
    internal string Spell=>CanBloom?"净莲":"未装入";
    internal string Gift=>!CanBloom?"净莲须购买并装入四式轮盘。":
        Skill==0?"净莲    主目标散去三层墨，也波及其余墨影。":Jewels[Skill+8].Passive;
}

internal static class InkMood {
    internal const int Fear=0,Anger=1,Alone=2,Haste=3,Envy=4,Blame=5,Grief=6;
    internal static readonly string[] Names={"惊惧","愤怒","孤独","焦虑","嫉妒","自责","悲伤"};
    // A thought trapped in the ink, paired with the reply after cleansing.
    // Combat instructions live in the HUD so these lines can stay in voice.
    internal static readonly string[] Whisper={
        "雷声已经停了。可我还是不敢往前走。",
        "我喊了那么多遍，为什么没有人回头？",
        "我把声音送到很远的地方。回来的，还是我自己。",
        "快一点，再快一点。万一又赶不上呢？",
        "它们身上都有光。我的那一盏，怎么这么小？",
        "如果我那天拉住了它，就不会有后来的事了。",
        "好想再听一次，它叫我名字的声音。"
    };
    internal static readonly string[] Tell={
        "墨影一闪就会定住。看准红线，侧身避开快刺。",
        "三道墨刺扇形散开。飞近时按住 F 格挡。",
        "两团墨一前一后出手。留心身后的第二声。",
        "三团细墨接连亮起。沿一个方向移动，别急着折返。",
        "两面墨镜会同时出手。按住格挡能同时接下两束光。",
        "墨结把自己裹住了。先净化两侧的墨团，结心才会松开。",
        "大滴的墨缓慢落下。留一点心光，等它靠近再接住。"
    };
    internal static readonly string[] After={
        "我陪它走了一小步。下一步，是它自己走的。",
        "我听见了。那口气慢慢散开，成了一阵暖风。",
        "这次，远处也传来了一声铃响。",
        "它停了一会儿，听完了一滴雨从叶尖落到草地的声音。",
        "两盏灯挨在一起，照亮了脚下的路。",
        "这一次，它肯松开紧紧攥着的那根线了。",
        "最后一滴墨落下来。雨声里，还留着那个名字。"
    };
    internal static readonly int[] Hue={0x92cef8,0xff886c,0xb0a0fe,0xfab26e,0x79dfca,0xff8eb5,0x85aff5};
    internal static int Knots(int mood)=>mood switch{Alone or Envy=>2,Haste or Blame or Grief=>3,_=>1};
    internal static int Layers(int mood,int i)=>mood switch{
        Fear=>7,Anger=>9,Alone=>5,Haste=>4,Envy=>6,Blame=>i==0?7:3,_=>i==0?6:4
    };
    internal static float Delay(int mood,int i)=>mood switch{
        Fear=>1.77f,Anger=>2.58f,Alone=>3.24f,Haste=>2.83f,Envy=>2.51f,Blame=>i==0?1.95f:3.12f,_=>3.41f
    };
    internal static float Speed(int mood)=>mood==Fear?10.5f:mood==Grief?4.85f:mood==Haste?8.6f:7.25f;
}
