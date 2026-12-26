using UnityEngine;
using static UnityEngine.Mathf;

// No state is shared with the network bell. Stop a gesture if its owner moves
// out of reach, switches sites, opens the menu or travels to another region.
internal sealed class ShoreVisit {
    public int Site {get;private set;}=-1;
    public float Progress {get;private set;}
    public bool Active {get;private set;}
    public bool Reply {get;private set;}
    public string Prompt{
        get{
            if(Site<0)return null;
            switch(Site%3){
                case 0:return !Active?"E  收起铃，陪在身边":"停在它身边，等它靠近";
                case 1:return "按住 E  把手心的光给它";
                default:return !Active?"E  轻触旧物":Reply?"E  回应它":"听，等它响一声";
            }
        }
    }
    public void Reset(){Site=-1;Active=Reply=false;Progress=0;}
    public bool Step(int site,bool pressed,bool held,bool still,float dt){
        if(site!=Site){Reset();Site=site;}
        if(site<0)return false;
        if(!Active){
            if(!pressed)return false;
            Active=true;
        }else if(Reply && pressed)return true;
        if(site%3==1 && !held){Active=false;Progress=0;return false;}
        if(site%3==0 && !still){Progress=Max(0,Progress-dt*.78f);return false;}
        Progress=Clamp01(Progress+dt/(site%3==0?2.65f:site%3==1?1.74f:1.18f));
        if(Progress<1)return false;
        if(site%3!=2)return true;
        Reply=true;
        return false;
    }

    // Distance past the irregular rim, independent of flight altitude.
    internal static float Margin(Chart chart,Vector3 p,int i){
        bool cove=i==HiddenCove.Index;
        var delta=p-(cove?HiddenCove.Center:chart.islands[i].P);
        float r=cove?HiddenCove.Coast(Atan2(delta.z,delta.x)):
            chart.islands[i].relief.Coast(delta.x,delta.z);
        return Sqrt(delta.x*delta.x+delta.z*delta.z)-r;
    }
    public static bool Allowed(RainStory story,Chart map,Vector3 p){
        if(story.Clear)return true;
        if(p.y>69)return false;
        if(story.Count==0)return Margin(map,p,0)<11;
        for(int i=0;i<7;i++)
            if(!story.Open(i) && Margin(map,p,i)<7)return false;
        return true;
    }
#if UNITY_EDITOR
    internal static void Check(){
        void Assert(bool value){if(!value)throw new System.Exception("Shore gesture");}
        var v=new ShoreVisit();
        for(int i=0;i<9;i++){
            Assert(!v.Step(i,false,true,true,5)); // Holding through travel isn't an action.
            Assert(!v.Step(i,true,true,true,.1f));
            Assert(!v.Step(-1,false,true,true,5) && !v.Active);
            Assert(!v.Step(i,true,true,true,.1f));
            if(i%3==0){
                Assert(!v.Step(i,false,false,false,4));
                Assert(v.Step(i,false,false,true,3));
            }else if(i%3==1){
                Assert(!v.Step(i,false,false,true,4) && !v.Active);
                Assert(v.Step(i,true,true,true,2));
            }else{
                Assert(!v.Step(i,true,true,true,2) && v.Reply);
                Assert(v.Step(i,true,true,true,.1f));
            }
        }
    }
#endif
}

#if UNITY_6000_7_OR_NEWER
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
internal static class ShoreVoice {
    // The three witnesses are a small animal, a plant and something left in
    // human hands. Each set of three tells a complete story, in any order.
    static readonly string[] Animals={"小野兔","蓝尾雀","幼鹿"};
    static readonly string[] Plants={"垂铃花","卷叶蕨","星瓣花"};
    static readonly string[] Things={"归途灯","旧风铃","空椅子"};
    public static string Name(int id)=>(id%3==0?Animals:id%3==1?Plants:Things)[id/3];
    // Reserve the object-specific recollections for the matching witness.
    public static string Heard(int i,int id){
        if(id%3==0 && id!=(i==0?0:i==1 || i==4 || i==5?3:6))
            return id==0?"它终于肯把耳朵竖起来了。":id==3?"听，小雀在试自己的声音。":"它认出你的气味了。";
        if(id%3==2 && id!=(i==1 || i==2?2:i==4?5:8))
            return id==2?"灯芯还暖着。有人替你留了灯。":id==5?"听，第二声是从山那边回来的。":"坐一会儿也好。我不催你。";
        if(id%3==1 && id!=(i==0 || i==2 || i==5?4:i==1 || i==3?7:1))
            return id==1?"那朵小花，像不像一只在听的耳朵？":id==4?"有一片叶子，悄悄伸到你手心里了。":"它慢慢张开了。像手掌松开一样。";
        return Witness[i*3+id%3];
    }
    public static readonly string[] Arrival={
        "我叫峰。你听见了吗？雾里有一对耳朵，抖得比树叶还厉害。我陪你去。",
        "纸上的字被雨泡开了。先别替谁写结尾，我们听听还剩下什么。",
        "一到傍晚，它们就往渡口跑。好多年了，连灯都没敢歇一晚。",
        "她在这里种过一棵树。花谢以后，大家就把掉下来的花瓣缝回枝头。",
        "它们把花苞都藏起来了。去年开花的时候，约好来看花的人没有来。",
        "你听，这里连回声都很轻。上一次有人听它们唱歌，是什么时候呢？",
        "这座岛有一件事没告诉我。以前我总想问个明白。今天，听你的。"
    };
    // Three short beats per island, followed by a pause at the water's edge.
    public static readonly string[] Witness={
        "我把铃收起来了。你看，它把下巴放在你手心里了。",
        "这些叶子一直抱着自己。它们也在等谁说一句，慢慢来。",
        "那把椅子原先在饭桌旁。她自己把它挪到了门边。",
        "小雀学会的第一句话，只有半句。可它每天都在练。",
        "她把写坏的信埋在这里。春天，纸上长出了新叶。",
        "信没寄出去，收信的人却把这盏灯留了好久。",
        "它每天都来，今天终于肯先回家吃饭了。",
        "根还在这儿。新叶已经往海的另一边长了。",
        "渡船来过很多次。那个人没回来，别的人却靠着这点光找到了家。",
        "它叼走一片落花。你猜，它会拿去垫谁的窝？",
        "掉下来的花瓣底下，藏着一颗还没熟的小果子。",
        "她离开的时候把椅子推回了桌下。她知道还会有人坐在这里。",
        "它悄悄练习了好几遍，才敢把第一声叫出来。",
        "明明还没到春天。它把第一点颜色留给了你。",
        "风铃上的日期是明天。原来它每天都会改一次。",
        "它唱完没有走。以前，我总在它唱到一半时就急着回答。",
        "你停下之后，这一小片叶子才敢响。",
        "两把椅子挨得这么近。空着的那个位置，原来留给了听众。",
        "它把藏身的地方指给了你。我们不跟过去，好吗？",
        "叶子合起来，给里面的小东西留了一小片夜色。",
        "只有里面的人才碰得到门闩。你在外面等了一会儿，就够了。"
    };
    public static readonly string[] Rise={
        "你看，它还是怕雷。可这一次，它知道自己能往谁身边跑了。",
        "我想了很多年，要是那晚我说对了话就好了。你却肯听我把说错的也讲完。",
        "灯可以替人守夜。想念一个人的人，也可以好好地去睡一觉。",
        "我刚才差一点又伸手去接。原来花落到水上，也这么好看。",
        "你真的回来了。原来一句明天见，可以被人这样小心地放在心上。",
        "刚才接上鲸歌的那一声，我也听见了。谢谢你在那么远的地方，还肯回答我。",
        "你替它关上了门。现在，轮到我自己把门打开了。陪我去见那晚的她吧。"
    };
    public static readonly string[] Below={
        "潭里那只贝也听见雷了。我们下去，像刚才那样，陪一陪它。",
        "还有半句在水底。要是写信的人不想说完，就把笔还给她。",
        "水底还有一盏灯。去告诉它，今晚岸上也亮着。",
        "有把钥匙，攥久了，连手心都生了锈。它在水下等你。",
        "如果你愿意回来一次，就去水下，和那颗珍珠约个明天。",
        "水下会传来一段很长的歌。等它唱完，给它一个回声。",
        "水下的门开着一条缝。我们去看看，站在外面就好。"
    };
}
