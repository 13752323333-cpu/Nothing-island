using System;

// Volumes never move with inventory slots. The old wardrobe and its save IDs
// are independent of both the learned pages and the active bindings.
internal sealed partial class DewLedger {
    public int learnedScrolls,scrollSlots;
    internal bool Studied(int id)=>id>0 && id<=InkSigns.Count && (learnedScrolls&(1<<id))!=0;
    internal int Bound(int slot)=>slot<0 || slot>=4?0:(scrollSlots>>(slot*4))&15;
    void SetPage(int slot,int id){
        int shift=slot*4;
        scrollSlots=(scrollSlots&~(15<<shift))|(id<<shift);
    }
    internal void ValidateScrolls(){
        ValidateWeapons();
        learnedScrolls&=(1<<(InkSigns.Count+1))-2;
        for(int who=0;who<7;who++)
            if(!Studied(InkManual.Lesson(who)))learnedScrolls&=~(1<<InkManual.Sequel(who));
        scrollSlots&=0xffff;
        int used=0;
        for(int i=0;i<4;i++){
            int id=Bound(i);
            if(!InkSigns.Slottable(id) || !Studied(id) || (used&(1<<id))!=0)SetPage(i,0);
            else used|=1<<id;
        }
    }
    internal bool Study(int teacher,int id){
        if(!InkManual.Teaches(teacher,id) || Studied(id))return false;
        if(id>InkManual.Bloom && !Studied(InkManual.Lesson(teacher)))return false;
        int price=Tuition(id);
        if(dew<price)return false;
        dew-=price;
        if(scrollLeaves>=2)scrollLeaves-=2;
        learnedScrolls|=1<<id;
        for(int i=0;i<4;i++)if(Bound(i)==0){SetPage(i,id);break;}
        return true;
    }
    internal bool BindScroll(int slot,int id){
        if(slot<0 || slot>=4 || id!=0 && (!InkSigns.Slottable(id) || !Studied(id)))return false;
        int before=Bound(slot);
        if(before==id)return false;
        if(id>0)for(int i=0;i<4;i++)if(Bound(i)==id)SetPage(i,before);
        SetPage(slot,id);return true;
    }
}

internal static class InkManual {
    internal const int Bloom=7;
    static readonly int[] Tuition={0,6,8,10,12,10,8,16,16,15,20,18,16,22,18};
    internal static int Price(int id)=>id>0 && id<=InkSigns.Count?Tuition[id]:0;
    static readonly int[] Teachers={-1,0,1,2,3,5,6,4,0,1,2,3,4,5,6};
    internal static int Sequel(int who)=>who>=0 && who<7?Bloom+1+who:0;
    internal static bool Teaches(int who,int id)=>id>0 && id<=InkSigns.Count && Teachers[id]==who;
    internal static int Lesson(int who)=>who<0?0:Math.Max(0,Array.IndexOf(Teachers,who));
    internal static string Name(int id)=>InkSigns.Names[id];
    internal static int Instructor(int id)=>Teachers[id];
    internal static string Teacher(int id){
        int who=Teachers[id];
        string island=who==HiddenCove.Index?HiddenCove.Name:IslandWoods.Names[who];
        return island+" · "+IslandFolk.Names[who];
    }
    internal static readonly string[] Detail={
        "","双束铃光交错飞出，追击露出破绽的墨影。",
        "弹回飞刺并护身。凝霜后接回风，可震散多团墨。",
        "冻住墨影和飞刺。接普攻碎霜，接回风震开霜雾。",
        "五瓣花光依次分向露出的墨影，适合对付成群的敌人。",
        "回复一点心光，短暂获得保护。","凝聚一瓣莲光。交锋前施放，八秒内入战也能带入。",
        "交锋中积满莲光后从轮盘释放，击破三层墨并波及其余墨影。",
        "落雷净化三层墨，削去六层墨甲。普通墨影蓄势会被打断。",
        "放出三只纸鹤，从两侧包抄，分头追击墨影。",
        "浪潮清除全部飞刺，削四层墨甲，净化露出目标各一层。",
        "引蝶入梦，让墨影安睡 3 秒。已射出的飞刺仍需闪避。",
        "借火 6 秒。下一次左键普攻打出破势重击，不消耗莲光。",
        "五颗流星追落，每颗削两层墨甲。击败目标后余星转向别处。",
        "立起竹屏，8 秒内挡下两次伤害。格挡和闪避会保留竹叶。"
    };
    internal static readonly string[] Verse={
        "","看这两颗露珠，分开时各有方向，落下时却在同一片叶上。",
        "翻书不要硬掰书脊。顺着风把纸送回去，它自己就平了。",
        "风浪最急的时候，先稳住一桨。等水面静下来，再看下一步。",
        "一朵花不必独自接住整场雨。把手松开，让花瓣各自去吧。",
        "星星在水里碎了，也还能聚拢。试着把散开的光捧回来。",
        "榫头要留一线余地，光也一样。给下一次出手留一瓣。",
        "铜铃里有一圈又一圈的回声。等最后一圈合拢，再敲响它。",
        "雷落之前，青苔上的水珠会齐齐站起来。就趁那一下。",
        "把旧信的角折成翅膀。它要去的地方，风还记得。",
        "浪头下面藏着一整座山。听见鲸唱，就把桨收起来。",
        "小声些。蝶翅一合拢，整座花园都会跟它一起睡。",
        "别急着把火吹旺。掌心留一粒，出手时它自己会飞。",
        "星子落到海里以前，还能听你许最后一个愿。",
        "竹有空节，才经得起风。留两片叶子替你接住它。"
    };
}

// A scroll has a complete base effect without any gear.
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
internal sealed class InkTechnique {
    internal readonly int Seconds,Mana;
    internal readonly float Power;
    internal InkTechnique(int seconds,int mana,float power){
        Seconds=seconds;Mana=mana;Power=power;
    }
    InkTechnique thrifty,swift;
    // At most two variants per shared technique. The HUD and payment use
    // exactly the same object, including on a two-set mixed loadout.
    internal InkTechnique Thrifty(bool full){
        int need=Math.Max(1,Mana-2);
        if(full)return swift??=new InkTechnique(Math.Max(1,Seconds-1),need,Power);
        return thrifty??=new InkTechnique(Seconds,need,Power);
    }
    internal string Timing=>Seconds+" 秒冷却  ·  "+Mana+" 法力";
    internal static readonly InkTechnique[] Base={
        null,new InkTechnique(3,8,2),new InkTechnique(8,18,1.5f),
        new InkTechnique(10,22,2.4f),new InkTechnique(10,26,5),
        new InkTechnique(14,30,2),new InkTechnique(6,14,1),new InkTechnique(4,TravelerVitals.BloomCost,3),
        new InkTechnique(8,20,3),new InkTechnique(7,18,3),new InkTechnique(12,24,1),
        new InkTechnique(13,22,3),new InkTechnique(12,22,6),new InkTechnique(14,32,5),
        new InkTechnique(15,26,8)
    };
}
