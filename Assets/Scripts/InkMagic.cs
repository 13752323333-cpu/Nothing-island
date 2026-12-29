using UnityEngine;
using static UnityEngine.Mathf;

// Stable wardrobe order. No jewelry can teach, bind or replace a technique.
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
internal sealed class InkJewel {
    internal readonly int Price;
    internal readonly string Passive;
    internal InkJewel(int price,string passive){Price=price;Passive=passive;}
}
internal readonly struct InkArts {
    internal static readonly InkJewel[] Jewels={
        new InkJewel(12,"普攻加速 · 双星少耗 2 法力"),
        new InkJewel(24,"每两击追加一束 · 花雨多一瓣"),
        new InkJewel(40,"每四击触发五倍威力 · 凝露冷却减 3 秒"),
        new InkJewel(15,"开场三瓣莲光 · 回风冷却减 2 秒"),
        new InkJewel(28,"净莲只需两瓣 · 回风延至 1.9 秒"),
        new InkJewel(48,"净莲回复两点心光 · 回风延至 3 秒"),
        new InkJewel(18,"心光上限五点 · 凝霜少耗 8 法力"),
        new InkJewel(32,"护翼延至 1.1 秒 · 凝霜延至 2.8 秒"),
        new InkJewel(56,"受击保护 2.8 秒 · 凝霜延至 4.2 秒"),
        new InkJewel(21,"净莲清刺并护身 · 点莲冷却减 2 秒"),
        new InkJewel(38,"净莲追加六束 · 点莲凝聚两瓣"),
        new InkJewel(64,"净莲追加三束并定身 · 点莲凝聚三瓣")
    };
    static readonly InkTechnique[] Boosts={
        new InkTechnique(3,6,2),new InkTechnique(10,26,6),new InkTechnique(11,30,2),
        new InkTechnique(6,18,1.5f),new InkTechnique(8,18,1.9f),new InkTechnique(8,18,3),
        new InkTechnique(10,14,2.4f),new InkTechnique(10,22,2.8f),new InkTechnique(10,22,4.2f),
        new InkTechnique(4,14,1),new InkTechnique(6,14,2),new InkTechnique(6,14,3)
    };
    internal static string Bonus(int id)=>Jewels[id].Passive;
    readonly int worn,bindings;
    internal readonly bool CanBloom;
    internal int At(int slot)=>slot>=0 && slot<4?(bindings>>(slot*4))&15:0;
    internal int Key(int sign){
        if(sign>0)for(int i=0;i<4;i++)if(At(i)==sign)return i+1;
        return 0;
    }
    internal bool Grants(int sign)=>Key(sign)!=0;
    internal InkTechnique Stats(int id){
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
    internal InkArts(DewLedger data){
        worn=bindings=0;
        CanBloom=data!=null && data.Studied(InkManual.Bloom);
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
    internal float Guard=>Has(7)?1.1f:InkDuel.GuardTime;
    internal float Safety=>Has(8)?2.8f:1.08f;
    internal float Delay=>Has(0)?.48f:.77f;
    internal int Skill=>Has(9)?1:Has(10)?2:Has(11)?3:0;
    internal int Volley=>Has(9)?2:Has(10)?7:Has(11)?4:1;
    internal string Spell=>CanBloom?"净莲":"未习得";
    internal string Gift=>!CanBloom?"向"+InkManual.Teacher(InkManual.Bloom)+" 请教净莲。":
        Skill==0?"G   净莲    主目标散去三层墨，也波及其余墨影。":Jewels[Skill+8].Passive;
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
        "三道墨刺扇形散开。等它们飞近再用护翼。",
        "两团墨一前一后出手。留心身后的第二声。",
        "三团细墨接连亮起。沿一个方向移动，别急着折返。",
        "两面墨镜会同时出手。一次护翼能把两束光都送回去。",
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
