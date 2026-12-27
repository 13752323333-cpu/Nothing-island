using UnityEngine;
using static UnityEngine.Mathf;

// Style indices are shared with DewLedger and existing saves. Power is the
// bolt count, protection/freeze time in seconds, or number of lotus petals.
internal sealed class InkJewel {
    internal readonly int Sign,Price,Seconds,Mana;
    internal readonly float Power;
    internal readonly string Timing,Action,Passive;
    internal InkJewel(int sign,int price,int seconds,int mana,float power,string passive){
        Sign=sign;Price=price;Seconds=seconds;Mana=mana;Power=power;Passive=passive;
        Timing=$"{seconds} 秒冷却 · {mana} 法力";
        switch(sign){
            case InkSigns.Stars:case InkSigns.Rain:Action=$"追踪 {power} 束";break;
            case InkSigns.Return:Action=$"反弹并护身 {power} 秒";break;
            case InkSigns.Frost:Action=$"冰封墨影与飞刺 {power} 秒";break;
            case InkSigns.Dew:Action=$"回复 1 点心光，护身 {power} 秒";break;
            case InkSigns.Lotus:Action=$"积攒 {power} 瓣莲光";break;
        }
    }
}

// Only the four pieces actually worn at the start of a clash can change its rules.
internal readonly struct InkArts {
    // Gesture, price, cooldown, mana, power, passive or G effect.
    internal static readonly InkJewel[] Jewels={
        new InkJewel(InkSigns.Stars, 12, 3, 8,2,   "普攻间隔 0.48 秒"),
        new InkJewel(InkSigns.Rain,  24,10,26,5,   "每 2 次普攻追加 1 束"),
        new InkJewel(InkSigns.Dew,   40,14,30,2,   "每 4 次普攻触发 5 倍威力"),
        new InkJewel(InkSigns.Return,15, 5,12,1,   "开场带 3 瓣莲光"),
        new InkJewel(InkSigns.Return,28, 9,20,1.9f,"G 只需 2 瓣莲光"),
        new InkJewel(InkSigns.Return,48,13,32,3,   "G 回复 2 点心光"),
        new InkJewel(InkSigns.Frost, 18, 6,14,1.5f,"心光上限增至 5 点"),
        new InkJewel(InkSigns.Frost, 32,11,24,2.8f,"F 护翼延长至 1.1 秒"),
        new InkJewel(InkSigns.Frost, 56,16,38,4.2f,"受击保护 2.8 秒"),
        new InkJewel(InkSigns.Lotus, 21, 4,10,1,   "G 晨雾屏 · 2 束，清刺护身 2.4 秒"),
        new InkJewel(InkSigns.Lotus, 38, 8,18,2,   "G 落英雨 · 7 束追踪"),
        new InkJewel(InkSigns.Lotus, 64,12,28,3,   "G 月海潮 · 4 束，定身 3.5 秒")
    };
    static readonly string[] Spells={"净莲","晨雾屏","落英雨","月海潮"};
    internal static int Sign(int id)=>id>=0 && id<Jewels.Length?Jewels[id].Sign:0;
    internal static string Bonus(int id){
        var jewel=Jewels[id];
        return $"{id/3+1} 键 {InkSigns.Names[jewel.Sign]} · {jewel.Timing} · {jewel.Passive}";
    }
    internal bool Active=>worn!=0;
    internal int At(int slot){
        if(slot<0 || slot>=4)return 0;
        for(int i=slot*3;i<slot*3+3;i++)if(Has(i))return Sign(i);
        return 0;
    }
    internal InkJewel Equipped(int sign){
        if(sign>0)for(int i=0;i<Jewels.Length;i++)
            if(Has(i) && Jewels[i].Sign==sign)return Jewels[i];
        return null;
    }
    internal bool Grants(int sign)=>Equipped(sign)!=null;
    internal int ManaCost(int sign)=>Equipped(sign)?.Mana??0;
    readonly int worn;
    internal InkArts(DewLedger data){
        worn=0;
        if(data?.worn==null)return;
        for(int i=0;i<Min(4,data.worn.Length);i++){
            int id=data.worn[i];
            if(id>=0 && id/3==i && data.Has(id))worn|=1<<id;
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
    internal string Spell=>Active?Spells[Skill]:"未佩戴";
    internal string Gift=>!Active?"佩戴任意首饰后获得护翼反击和净莲。翼饰会改变莲光法术。":Skill==0?"G   净莲    一束强光追向目标，也为其余墨影洗去一层墨":Jewels[Skill+8].Passive;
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
