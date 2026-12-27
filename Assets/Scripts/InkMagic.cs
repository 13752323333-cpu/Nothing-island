using UnityEngine;
using static UnityEngine.Mathf;

// Only the four pieces actually worn at the start of a clash can change its rules.
// Empty slots and previews never grant an active or passive skill.
internal readonly struct InkArts {
    internal static readonly string[] Effects={
        "涟漪    铃光间隔从 0.77 秒缩到 0.60 秒",
        "并蒂    每三次铃光，多飞出一瓣追踪花光",
        "星芒    每四次铃光，第四次净墨力增至三倍",
        "月初    开场就有两瓣莲光",
        "结穗    三瓣莲光就能施放大法术，平常需四瓣",
        "花信    施放大法术时，补回一点心光",
        "新芽    心光上限从三点增至四点",
        "余晖    护翼多维持 0.25 秒",
        "夜幕    受击后多获得 0.9 秒保护",
        "G   晨雾屏    化去飞刺，护住自己并送出三束光",
        "G   落英雨    放出五片花光，分别追向尚未散去的墨",
        "G   月海潮    定住所有墨影两秒，送出三束光"
    };
    static readonly string[] Spells={"净莲","晨雾屏","落英雨","月海潮"};
    static readonly int[] Signs={
        InkSigns.Stars,InkSigns.Rain,InkSigns.Dew,
        InkSigns.Return,InkSigns.Return,InkSigns.Return,
        InkSigns.Frost,InkSigns.Frost,InkSigns.Frost,
        InkSigns.Lotus,InkSigns.Lotus,InkSigns.Lotus
    };
    internal static int Sign(int id)=>id>=0 && id<Signs.Length?Signs[id]:0;
    internal static string Bonus(int id)=>(id/3+1)+" 键  "+InkSigns.Names[Sign(id)]+"    ·    "+Effects[id];
    internal bool Active=>worn!=0;
    internal int At(int slot){
        if(slot<0 || slot>=4)return 0;
        for(int i=slot*3;i<slot*3+3;i++)if(Has(i))return Sign(i);
        return 0;
    }
    internal bool Grants(int sign){
        if(sign<=0)return false;
        for(int i=0;i<4;i++)if(At(i)==sign)return true;
        return false;
    }
    readonly int worn;
    internal InkArts(DewLedger data){
        worn=0;
        if(data?.worn==null)return;
        for(int i=0;i<Min(4,data.worn.Length);i++){
            int id=data.worn[i];
            if(id>=0 && id/3==i && data.Has(id))worn|=1<<id;
        }
    }
    internal bool Has(int id)=>id>=0 && id<12 && (worn&(1<<id))!=0;
    internal int Hearts=>Has(6)?4:3;
    internal int Petals=>Has(4)?3:4;
    internal float Guard=>InkDuel.GuardTime+(Has(7)?.25f:0);
    internal float Safety=>Has(8)?1.98f:1.08f;
    internal float Delay=>Has(0)?.60f:.77f;
    internal int Skill=>Has(9)?1:Has(10)?2:Has(11)?3:0;
    internal string Spell=>Active?Spells[Skill]:"未佩戴";
    internal string Gift=>!Active?"佩戴任意首饰后获得护翼反击和净莲。翼饰会改变莲光法术。":Skill==0?"G   净莲    一束强光追向目标，也为其余墨影洗去一层墨":Effects[Skill+8];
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
