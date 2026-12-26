using UnityEngine;

// A personal reading of the islands. A shared light seed, a replay, or an
// interrupted line must never stand in for hearing a new object's story.
#if UNITY_6000_7_OR_NEWER
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
internal sealed class FengLetter {
    const string Key="isle.feng.letter.1";
    readonly bool remember;
    readonly char[] read=new string('0',Keepsakes.StoryCount).ToCharArray();
    int page,links;
    internal int Count {get;private set;}
    internal bool Fresh=>page==0 && Count==0;
    internal bool Waiting=>page==WindLines.Journey.Length;
    internal bool Delivered=>page>WindLines.Journey.Length;
    internal bool InEnding=>Delivered && page<=WindLines.Journey.Length+WindLines.Ending.Length;
    internal bool Named {get;private set;}
    internal bool CanName=>Delivered && !InEnding && !Named;
    internal bool LateNight=>page==5 || page==6;
    // Each pairing works in either direction. All eighteen regions have a
    // counterpart, but the player never needs a particular combination.
    internal static readonly (int a,int b,string line)[] Pairs={
        (5,75,"那两截红绳，我认得。水底的铃，也打着一模一样的结。"),
        (10,35,"原来，咬笔杆的那个小姑娘，已经能给自己签下一个家了。"),
        (12,55,"那条缺了一针的小鱼，绕了半个海，还是和另一条碰了头。"),
        (21,85,"难怪它飞起来总往左偏。左边翅膀里，藏了两个家。"),
        (28,99,"我一直记着那七次熄灭。多亏你，让我也看见了第八次。"),
        (40,80,"海底那截蓝，是日记里掉下来的羽毛。墨水倒还没干。"),
        (44,64,"从前只敢迈出一只脚的那只小鸟，后来飞过了整片落英海。"),
        (53,91,"长椅早就不在了。可你看，那朵迟到的花，还是有人戴上了。"),
        (68,102,"写下明早见的人，真的来敲窗了。守约的声音，真好听。"),
        (108,109,"我在屋檐下听过这支曲子。雷一声，鼓一声，小铃还总抢拍。"),
        (110,111,"那天，邮局破天荒地早关了门。他赶着回家吃饺子呢。"),
        (112,113,"后来船帆上有一小段红。母亲站在岸上，一眼就认出了它。"),
        (114,115,"坐到船头他才发现，原来自己摆了一辈子渡的河，这么好看。"),
        (116,117,"那只壶后来补好了吗？我看见壶底又多了两个小洞。"),
        (118,119,"台上唱一句，台下跟一句。那晚最跑调的，嗯，是我。"),
        (120,121,"她开口前，外婆起身关了窗。那回，我乖乖留在了外面。")
    };
    internal FengLetter(bool remember=false,string snapshot=null){
        this.remember=remember;
        string state=snapshot??(remember?PlayerPrefs.GetString(Key,""):"");
        if(state.Length==0)return;
        var parts=state.Split('|');
        if((parts.Length!=3 && parts.Length!=4) || !int.TryParse(parts[0],out int stage) || stage<0 ||
            stage>WindLines.Journey.Length+1+WindLines.Ending.Length ||
            !int.TryParse(parts[1],out int pairs) || pairs<0 || pairs>=1<<Pairs.Length ||
            (parts[2].Length!=read.Length && parts[2].Length!=Keepsakes.OriginalCount))return;
        foreach(char c in parts[2])if(c!='0' && c!='1')return;
        parts[2].CopyTo(0,read,0,parts[2].Length);
        foreach(char c in read)if(c=='1')Count++;
        page=stage;links=pairs;
        // In the original three-field save, a completed ending already used
        // the name. An unfinished letter must never reveal it on load.
        Named=Delivered && !InEnding && (parts.Length==3 || parts[3]=="1");
    }
    internal string Snapshot=>page+"|"+links+"|"+new string(read)+"|"+(Named?"1":"0");
    void Save(){
        if(!remember)return;
        PlayerPrefs.SetString(Key,Snapshot);
        PlayerPrefs.Save();
    }
    internal string Next {
        get{
            if(InEnding)return WindLines.Ending[page-WindLines.Journey.Length-1];
            if(Delivered || Waiting || Count<WindLines.Journey[page].stories)return null;
            return WindLines.Journey[page].line;
        }
    }
    internal string Echo {
        get{
            for(int i=0;i<Pairs.Length;i++){
                var pair=Pairs[i];
                if((links&(1<<i))==0 && read[pair.a]=='1' && read[pair.b]=='1')return pair.line;
            }
            return null;
        }
    }
    internal bool Answer(){
        if(!Waiting)return false;
        page++;Save();return true;
    }
    // The seven seas offer a second, fully written route through the same
    // letter for quiet play. No fabricated readings and no forced name.
    internal void FinishAtThreshold(){
        if(Delivered && !InEnding)return;
        page=WindLines.Journey.Length+WindLines.Ending.Length+1;
        Save();
    }
    internal bool TakeName(){
        if(!CanName)return false;
        Named=true;Save();return true;
    }
    internal void Finish(string line){
        if(line==null)return;
        if(line==Next)page++;
        else{
            int id=Keepsakes.IndexOfStory(line);
            if(id>=0){
                if(read[id]=='1')return;
                read[id]='1';Count++;
            }else{
                for(int i=0;i<Pairs.Length;i++){
                    if(line!=Pairs[i].line)continue;
                    links|=1<<i;Save();return;
                }
                return;
            }
        }
        Save();
    }
}
