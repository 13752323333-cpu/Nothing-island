using System;

// Volumes never move with inventory slots. The old wardrobe and its save IDs
// are independent of both the learned pages and the active bindings.
internal sealed partial class DewLedger {
    public int learnedScrolls,scrollSlots;
    internal bool Studied(int id)=>id>0 && id<=InkManual.Bloom && (learnedScrolls&(1<<id))!=0;
    internal int Bound(int slot)=>slot<0 || slot>=4?0:(scrollSlots>>(slot*4))&15;
    void SetPage(int slot,int id){
        int shift=slot*4;
        scrollSlots=(scrollSlots&~(15<<shift))|(id<<shift);
    }
    internal void ValidateScrolls(){
        learnedScrolls&=(1<<(InkManual.Bloom+1))-2;
        scrollSlots&=0xffff;
        int used=0;
        for(int i=0;i<4;i++){
            int id=Bound(i);
            if(id>InkSigns.Count || !Studied(id) || (used&(1<<id))!=0)SetPage(i,0);
            else used|=1<<id;
        }
    }
    internal bool Study(int teacher,int id){
        if(!InkManual.Teaches(teacher,id) || Studied(id))return false;
        learnedScrolls|=1<<id;
        if(id!=InkManual.Bloom)for(int i=0;i<4;i++)if(Bound(i)==0){SetPage(i,id);break;}
        return true;
    }
    internal bool BindScroll(int slot,int id){
        if(slot<0 || slot>=4 || id<0 || id>InkSigns.Count || id>0 && !Studied(id))return false;
        int before=Bound(slot);
        if(before==id)return false;
        if(id>0)for(int i=0;i<4;i++)if(Bound(i)==id)SetPage(i,before);
        SetPage(slot,id);return true;
    }
}

internal static class InkManual {
    internal const int Bloom=7;
    static readonly int[] Teachers={-1,0,1,2,3,5,6,4};
    internal static bool Teaches(int who,int id)=>id>0 && id<=Bloom && Teachers[id]==who;
    internal static int Lesson(int who)=>who<0?0:Math.Max(0,Array.IndexOf(Teachers,who));
    internal static string Name(int id)=>id==Bloom?"净莲":InkSigns.Names[id];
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
        "回复一点心光，短暂获得保护。","凝聚莲光。满蓄重击可借力，学会净莲后也可按 G 释放。",
        "命中积攒莲光。蓄满后按 G 释放强光，并波及其他墨影。"
    };
    internal static readonly string[] Verse={
        "","看这两颗露珠，分开时各有方向，落下时却在同一片叶上。",
        "翻书不要硬掰书脊。顺着风把纸送回去，它自己就平了。",
        "风浪最急的时候，先稳住一桨。等水面静下来，再看下一步。",
        "一朵花不必独自接住整场雨。把手松开，让花瓣各自去吧。",
        "星星在水里碎了，也还能聚拢。试着把散开的光捧回来。",
        "榫头要留一线余地，光也一样。给下一次出手留一瓣。",
        "铜铃里有一圈又一圈的回声。等最后一圈合拢，再敲响它。"
    };
}

// A scroll has a complete base effect without any gear.
internal sealed class InkTechnique {
    internal readonly int Seconds,Mana;
    internal readonly float Power;
    internal InkTechnique(int seconds,int mana,float power){
        Seconds=seconds;Mana=mana;Power=power;
    }
    internal string Timing=>Seconds+" 秒冷却  ·  "+Mana+" 法力";
    internal static readonly InkTechnique[] Base={
        null,new InkTechnique(3,8,2),new InkTechnique(8,18,1.5f),
        new InkTechnique(10,22,2.4f),new InkTechnique(10,26,5),
        new InkTechnique(14,30,2),new InkTechnique(6,14,1)
    };
}
