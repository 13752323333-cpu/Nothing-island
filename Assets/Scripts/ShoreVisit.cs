using UnityEngine;
using static UnityEngine.Mathf;

// No state is shared with the network bell. Stop a gesture if its owner moves
// out of reach, switches sites, opens the menu or travels to another region.
internal sealed class ShoreVisit {
    public int Site {get;private set;}=-1;
    public float Progress {get;private set;}
    public bool Active {get;private set;}
    public bool Reply {get;private set;}
    // One pivotal scene per shore. The other witnesses keep the familiar
    // gestures. A scene's input never carries into the next one.
    internal static int Heart(int i){
        switch(i){
            case TideMoment.Shell:return 0;
            case TideMoment.Letter:return 8;
            case TideMoment.Ship:return 2;
            case TideMoment.Bubbles:return 7;
            case TideMoment.Pearl:return 5;
            case TideMoment.Whale:return 3;
            case TideMoment.Door:return 8;
            default:return -1;
        }
    }
    public int Chapter {get;private set;}=-1;
    public int Light {get;private set;}
    public int Beat {get;private set;}
    public bool Pulse {get;private set;}
    public bool Leaving=>Active && (Chapter==2 || (Chapter==4 && !Reply));
    public bool SteppingOut=>Leaving || (Chapter==4 && Active);
    public bool ClosingEyes=>Chapter==6 && Active && Progress>0;
    public bool Choosing=>Chapter==0 && Reply;
    float elapsed,petalStart;
    internal float Age=>elapsed;
    internal float PetalAge=>Chapter==3 && Active?elapsed:0;
    public string Title{
        get{
            switch(Chapter){
                case 0:return "让它自己选";
                case 1:return "停在半句话";
                case 2:return "灯替你守夜";
                case 3:return "接一片落花";
                case 4:return "明天见";
                case 5:return "听到最后一拍";
                case 6:return "门外的人";
                default:return null;
            }
        }
    }
    string ScenePrompt(){
        switch(Chapter){
            case 0:return !Active?"E   收起铃":!Reply?"在它旁边静静等一会儿":"E   把光放在它脚边        F   照亮它回家的路";
            case 1:return !Active?"按住 E   看清椅背上的字":Reply?"松开 E   把最后一行留白":"按住 E   读到省略号";
            case 2:return !Active?"E   点亮归途灯":"灯亮了，离它远些，让它替你守夜";
            case 3:return !Active?"E   摇落一片花瓣":"按住空格   升起接花，或按住 E 等它落下";
            case 4:return !Active?"E   和小风铃约好明天见":!Reply?"离开六米，让风铃等你一次":"回来吧，再靠近一点";
            case 5:return !Active?"E   听蓝尾雀唱歌":Reply?"两声都听见了。E   和它唱第三声":Beat==0?"它在吸气……":"第一声……先不要回答";
            case 6:return !Active?"E   在空椅旁停下":"转开视线，或按住 F 闭上眼睛";
            default:return null;
        }
    }
    bool Scene(bool pressed,bool held,bool still,float dt,bool other,Vector3 relative,bool lookingAway){
        if(!Active){
            if(!pressed)return false;
            Active=true;
            if(Chapter==2 || Chapter==4)Pulse=true;
            if(Chapter==3)petalStart=relative.y;
            return false;
        }
        float age=elapsed;
        elapsed+=dt;
        float distance=new Vector2(relative.x,relative.z).magnitude;
        switch(Chapter){
            case 0:
                if(Reply){
                    if(!pressed && !other)return false;
                    Light=other?2:1;
                    return true;
                }
                Progress=MoveTowards(Progress,still?1:0,dt*.48f);
                Reply=Progress>=1;
                return false;
            case 1:
                if(!held){
                    if(Reply)return true;
                    Active=false;Progress=elapsed=0;
                    return false;
                }
                Progress=Clamp01(elapsed/1.8f);
                Reply=Progress>=1;
                return false;
            case 2:
                Progress=Clamp01(distance/8);
                return distance>=8;
            case 3:
                Progress=Max(Clamp01((relative.y-petalStart)/.78f),MoveTowards(Progress,held?1:0,dt*.38f));
                return Progress>=1;
            case 4:
                if(!Reply && distance>=6){Reply=true;Pulse=true;}
                Progress=Reply?.55f+.45f*InverseLerp(6,2.9f,distance):.55f*Clamp01(distance/6);
                return Reply && relative.magnitude<=2.9f;
            case 5:
                if(Reply)return pressed;
                if(age<.53f && elapsed>=.53f){Beat=1;Pulse=true;}
                if(age<1.55f && elapsed>=1.55f){Beat=2;Pulse=true;Reply=true;}
                Progress=Clamp01(elapsed/1.55f);
                return false;
            case 6:
                Progress=MoveTowards(Progress,other || lookingAway?1:0,dt*.54f);
                return Progress>=1;
            default:return false;
        }
    }
    public string Prompt{
        get{
            if(Site<0)return null;
            if(Chapter>=0)return ScenePrompt();
            switch(Site%3){
                case 0:return !Active?"E  收起铃，陪在身边":"停在它身边，等它靠近";
                case 1:return "按住 E  把手心的光给它";
                default:return !Active?"E  轻触旧物":Reply?"E  回应它":"听，等它响一声";
            }
        }
    }
    public void Reset(){
        Site=Chapter=-1;Light=Beat=0;
        Active=Reply=Pulse=false;Progress=elapsed=0;
    }
    public bool Step(int site,bool pressed,bool held,bool still,float dt,int island=-1,
        bool other=false,Vector3 relative=default,bool lookingAway=false){
        Pulse=false;
        int scene=site>=0 && site==Heart(island)?island:-1;
        if(site!=Site || scene!=Chapter){Reset();Site=site;Chapter=scene;}
        if(site<0)return false;
        if(Chapter>=0)return Scene(pressed,held,still,dt,other,relative,lookingAway);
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
        if(FlightRules.Free(story))return true;
        if(p.y>FlightRules.CoastLimit)return false;
        if(story.Clear)return true;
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
    public static string Heard(int island,int id,int light=0){
        if(island==0 && id==0 && light==2)return "你把光留在路口了。看，它跑了几步，又回头看了看你。";
        return Witness[island*RainStory.Sites+id];
    }
    public static string Welcome(int island,int light,RainStory.Manner key=RainStory.Manner.Unknown){
        if(island==4 && key!=RainStory.Manner.Unknown)return key==RainStory.Manner.Listen?
            "我在你手心练过一次了。今天，让我先说吧。明天见。":
            "你听。树上第一只铃，是我刚才碰的。像你在海里叫我那样，只碰一下。";
        if(island==1 && light!=0)return light==1?
            "昨晚，那只小兔子把脚边的光推给了另一只。你睡着了，没看见。":
            "昨晚我去看了。沿着你照亮的那条路，有两行小脚印，一行去，一行回。";
        return Arrival[island];
    }
    public static string Wake(int island,int light,RainStory.Manner key=RainStory.Manner.Unknown){
        if(island==3 && key!=RainStory.Manner.Unknown)return key==RainStory.Manner.Listen?
            (light==1?"在你手心等着的时候，我想起了小兔脚边那点光。原来它看见的是这样的。":
                "你摊开手，我才发现，原来我也可以自己选什么时候出发。"):
            (light==2?"你给小兔照的那条路，我刚才也走了一遍。闭着眼，跟着铃声走的。":
                "我把那一声铃带上来了。海水没把它冲走。");
        if(island==3 && light!=0)return light==1?
            "还记得你把光放在小兔脚边吗？我也试着摊开手。你看，花自己就落上来了。":
            "你给小兔照路那天，我就想试试了。这回，我给落花照到海边，不伸手去抓。";
        return Rise[island];
    }
    public static readonly string[] Arrival={
        "我叫风。你听见了吗？雾里有一对耳朵，抖得比树叶还厉害。我陪你去。",
        "纸上的字被雨泡开了。先别替谁写结尾，我们听听还剩下什么。",
        "一到傍晚，它们就往渡口跑。好多年了，连灯都没敢歇一晚。",
        "她在这里种过一棵树。花谢以后，大家就把掉下来的花瓣缝回枝头。",
        "它们把花苞都藏起来了。去年开花的时候，约好来看花的人没有来。",
        "你听，这里连回声都很轻。上一次有人听它们唱歌，是什么时候呢？",
        "这座岛有一件事没告诉我。以前我总想问个明白。今天，听你的。"
    };
    // Indexed by actual witness, never by pickup order. Each group is an
    // animal, a plant and a human trace, from rabbit to empty chair.
    static readonly string[] Witness={
        "你把光放得好低。它终于敢往前走一步了。",
        "我刚想替它拨开花瓣。你看，它自己把头抬起来了。",
        "灯罩上有个小手印。她也踮过脚，想把夜里照亮一点。",
        "这一次，树枝响的时候，它没有飞走。",
        "这些叶子一直抱着自己。它们也在等谁说一句，慢慢来。",
        "铃舌上裹着布。原来有人怕它半夜响起来，吓着孩子。",
        "小鹿刚才躲在你后面。你没回头，它就悄悄站到旁边来了。",
        "摸摸看，花心是暖的。我以为这里什么都冻住了。",
        "这把椅子原先在饭桌旁。她自己把它挪到了门边。",

        "纸上那两个小洞，我以为是雨。是它的牙印呀。",
        "花梗弯下去，刚好在纸上印了个逗号。",
        "信没寄出去，收信的人却把这盏灯留了好久。",
        "小雀学会的第一句话，只有半句。可它每天都在练。",
        "卷起来的叶子里夹着一小片纸。连写坏的那一面也还在。",
        "有人把揉成团的信塞进了铃里。难怪风吹过来，总有翻纸的声音。",
        "那天小鹿在窗外站了多久，她就在桌前坐了多久。",
        "她把写坏的信埋在这里。春天，纸上长出了新叶。",
        "椅背上刻着，要是那天我……你把后面那一小块木头留给她了。",

        "原来它每晚都在这里等。连草都卧成了小小一圈。",
        "花朝渡口那边开。把花捧回去的人，也会看见家的方向。",
        "那个人没回来。别的人却靠着这点光，找到了家。",
        "它带回来一根很远的地方才有的草。我也想起过一个人。",
        "根还在这儿。新叶已经往海的另一边长了。",
        "船一靠岸就碰到它。好多年了，我还会把每一声都听成那艘船。",
        "它每天都来。今天终于肯先回家吃饭了。",
        "两朵花原来挤在一起。隔开一点，才看清它们都开得很好。",
        "椅背上搭着件外套。灯可以淋雨，等船的人得穿暖一点。",

        "那片落花它叼去垫窝了。里面有三只刚出生的小家伙。",
        "花干了，里面的籽还会沙沙地响。",
        "灯罩上贴着去年的花。今天，有一瓣自己松了手。",
        "小雀在空枝上站了一会儿。现在那根枝条轻得能跟着风动了。",
        "落花把新芽盖住了。我吹得太用力，还好，你把叶子扶住了。",
        "风停了，铃还轻轻晃了一会儿。我也想再多待一会儿。",
        "它竟然还认得这条路。哪怕树上的花全都换过了。",
        "手掌摊开以后，花在你手上停了一下，才往水面去。",
        "她走的时候把椅子推回桌下。她知道还会有人坐在这里。",

        "它把两枚松果藏在这里。一枚给今天，一枚呢？",
        "明明还没到春天。它把第一点颜色留给了你。",
        "守灯的人换了根长灯芯。今晚，谁晚一点回家都行。",
        "它悄悄练习了好几遍，才敢把第一声叫出来。",
        "这一片还卷着。明早再来，也许就能看见叶子里面的颜色了。",
        "风铃上写着明天见。你回来的时候，它才把今天的日期翻过去。",
        "它总比约好的时间早到。嗯，我也会。",
        "一朵花只开半天。它旁边的小花，刚好晚半天醒。",
        "椅面擦得干干净净。她这次给来客也备了一把伞。",

        "那团小毛球挪了挪。它把最暖的地方让给你了。",
        "两朵铃花朝着不同的方向。风一吹，它们还是能听到彼此。",
        "我在岛外见过这点光。今天才知道，有人把灯放得这么高。",
        "它唱了两声。第三声是你接上的。这回，我没等它再唱一遍。",
        "你停下以后，这一小片叶子才敢响。",
        "我把铃捂住听过。里面那点小小的嗡声，比我想的久得多。",
        "小鹿朝你看了一眼。只有一眼，就够它决定留在这里了。",
        "最矮的那朵，一直被别的花挡着。从你这边看，正好。",
        "椅子朝着小雀的树枝。这个位置，原来是留给听众的。",

        "它把藏身的地方指给了你。我们不跟过去，好吗？",
        "叶子合起来，给里面的小东西留了一小片夜色。",
        "这盏灯朝外照。屋里的人可以看见来路，路过的人却看不清屋里。",
        "小雀把巢筑得很低。我替它把旁边的草扶回去了。",
        "你没有把每一层叶子都翻开。我也可以不用现在就说，对吗？",
        "有人给铃系了一根能从屋里拉动的线。想说的时候，她会叫我们。",
        "小鹿带着我们绕了个弯。我们就当没看见身后那串更小的脚印吧。",
        "那朵花只肯在背光的地方开。我把光往旁边挪了一点。",
        "你转开视线，里面的人才坐下来。我想好了。有件事，我愿意自己讲给你听。"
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
