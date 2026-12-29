// The seven moods in a wave are a permutation. Rotate a fixed bag instead
// of rolling on entry. Removing a neighbour can never reroll a survivor.
internal enum InkWeight : byte { Thin, Deep, Great }
internal enum InkForm : byte { None, Crag, Gale, Reef }

internal readonly struct InkThreat {
    internal readonly InkWeight Weight;
    internal readonly InkForm Form;
    internal InkThreat(InkWeight weight,InkForm form=InkForm.None){
        Weight=weight;Form=weight!=InkWeight.Great?InkForm.None:form==InkForm.None?InkForm.Crag:form;
    }
    internal bool Giant=>Weight==InkWeight.Great;
    internal bool Deep=>Weight==InkWeight.Deep;
    internal int Bonus=>Giant?8:Deep?3:0;
    internal string Name=>Form switch{
        InkForm.Crag=>"裂岳狻猊",InkForm.Gale=>"逐岚鸮",InkForm.Reef=>"沉潮鲛",
        _=>Deep?"浓墨":"淡墨"
    };
    internal string Title=>Giant?"巨墨 · "+Name:Name;
    internal string Tip=>Form switch{
        InkForm.Crag=>"狻猊抬爪会震地，向侧面闪开冲撞。",
        InkForm.Gale=>"双翼合拢即将俯冲，避开地面的长条。",
        InkForm.Reef=>"潮涡会锁住落点，先离开湿痕再还击。",
        _=>Deep?"浓墨会连发追刺，留意第二次蓄力。":""
    };
    internal int Hide=>Form==InkForm.Crag?20:Form==InkForm.Reef?18:16;
    internal int Life=>Form==InkForm.Crag?68:Form==InkForm.Reef?62:56;
    internal int Hue=>Form==InkForm.Crag?0xff8847:Form==InkForm.Reef?0x53e5f6:0xd7a8ff;
    internal static InkThreat Of(int seed,long deadline,int mood){
        if(mood<0 || mood>=7 || deadline<=0)return default;
        long wave=deadline/DewLedger.InkPeriod;
        int slot=(int)((mood+(uint)seed+wave*3)%7);
        if(slot>=4)return default;
        if(slot>=2)return new InkThreat(InkWeight.Deep);
        return new InkThreat(InkWeight.Great,(InkForm)(1+(((uint)seed/7+wave+slot)%3)));
    }
}
internal sealed partial class DewLedger {
    internal InkThreat ThreatFor(int key,int mood){
        // Additional meadow pairs use the other six moods. Do not promote
        // them when a main host vanishes. The primary can itself be a local
        // grazier or swimmer, so testing the animal family is insufficient.
        if(mood<0 || nextInkUtc<=0 || key==0)return default;
        int turn=unchecked((int)(nextInkUtc/InkPeriod)),isle=(key>>20)&15;
        int first=(int)(Roll(21,turn)%7),step=1+(int)(Roll(22,turn)%6);
        if(mood==(first+isle*step)%7)return InkThreat.Of(inkSeed,nextInkUtc,mood);
        return new InkThreat(Roll(key,turn)%3==0?InkWeight.Deep:InkWeight.Thin);
    }
    internal string MarkName(InkFate mark){
        var danger=ThreatFor(mark.key,mark.mood);
        return danger.Giant?danger.Title:InkMood.Names[mark.mood]+" · "+danger.Name;
    }
    internal int PurgeWild(int ticket,int key,int mood,out (int kind,int count) remedy){
        int previous=dew,serial=purifications;
        ClearInk(ticket,key,mood,out remedy);
        // A full wallet can return zero even on a successful purification.
        // Use the consumed ticket, never the amount, to grant a bounty.
        if(serial==ticket && purifications>serial){
            Grant(ThreatFor(key,mood).Bonus);
        }
        return dew-previous;
    }
}
