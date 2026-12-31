using UnityEngine;

internal sealed partial class IslandFolk {
    internal static readonly string[] Names={"苔青","沈简","陶伯","阿棠","洪九","陆婆婆","闻榫"};
    internal static readonly string[] Roles={"守苔人","装帧师","老船夫","花匠","铸铃匠","观星人","木匠"};
    static readonly string[] questions={
        "灯怎么提得这么低？","信边为什么是毛的？","桨上刻了些什么？","这束花送给谁？",
        "这柄锤怎么没声？","能教我认星吗？","钥匙配哪一扇门？"
    };
    static readonly string[] arrival={
        "慢一点，小客人。你脚边那一星绿，昨夜才从石缝里冒头。",
        "替我压一下纸角可好？这风一来，半个屋子的信都要飞走。",
        "往里站点，岸边的青苔滑。头一回坐船？我替你把桨扶稳。",
        "头发上落了花。别动……好啦，给你簪在耳后了。",
        "小心烫。今早开炉，第一枚小铃铛就裂了条缝。",
        "来得巧。西边那颗星刚露头，我正缺个人帮我认认。",
        "你听，榫头还差半分。木头也跟人一样，着急了就合不上。"
    };
    static readonly string[] after={
        "灯芯刚换过，路上就留下了两行小脚印。一行歪歪的，像在学着走。",
        "椅子上那张纸发了芽。我把书架最亮的那格空出来，给它晒太阳。",
        "摸摸锅沿，还是热的。那两碗饭我多蒸了一勺，路上饿了就来。",
        "花篮里有三个小东西，听了半宿，才听明白它们在打呼噜。",
        "你回来啦。树下那两把伞，左边那把是我补的。针脚丑，倒也不漏。",
        "今天头一回，鲸唱到一半，岸上有三只小雀接了下去。",
        "椅子边的竹帘装好了。来，坐在这一边，也能看见另一边的灯。"
    };
    static readonly string[] reply={
        "有年大雾，我提着灯找了一夜。天快亮才看见，兔子就缩在我鞋边。",
        "信是两个人分着写的。一半寄走，一半留在这儿。撕口对上，就知道是故人。",
        "一道刻痕是一次送行。看，这里挤了三道。一个孩子上了船，回头三次。",
        "先给风。风把香气送到树上，树上的小家伙就知道，晚饭在我这儿。",
        "我在锤头上包过布。女儿小时候怕响，偏偏每天都要坐在炉边看我干活。",
        "先别看最亮的那颗。把手举起来，用两根手指，夹住那道弯弯的尾巴。",
        "原来配我家的后门。妹妹嫌门轴响，半夜回家，宁愿翻墙。"
    };
    static readonly string[] second={
        "现在我照着脚边走。那盏高高的大灯啊，留给赶远路的人。",
        "我从来不把它们粘回去。万一下回，还得带着半封信，去认一个人呢。",
        "后来我把桨交给了他。今天有风，他知道该从哪一面靠岸。",
        "你若也饿了，就来。我摆两双筷子，省得每次都说是顺手。",
        "现在轮到她掌锤了。我坐在旁边，把漏出来的那一声，装进小铃铛。",
        "对，就这样。等它游过手指，那边便是回家的方向。沿途，别忘了抬头。",
        "门轴我早就上过油了。这把钥匙还在，怕她哪天回来，伸手摸不着。"
    };
    static readonly string[] toyHint={
        "去转转垂铃风车。跟着亮起的花环跑，拐弯时按 E 就能找回方向。",
        "去四镜信架那儿。转左下那枚金镜时，记得看一眼右上角。",
        "掌中渡船走得慢，火种飞过去也要一会儿。朝船头前边瞄一点。",
        "去找小兔的花篓。花快落地时唤一阵风，能多接几朵。",
        "三音架的钟声会重复。第一声在左边，记不清就按空格重听。",
        "找找鲸星仪。尾巴上的星可以多走一遍，连过的线可不能重描。",
        "双扇棋匣里，两人左右相反。让墙挡住其中一个，另一个就能多走一步。"
    };
    internal enum Page { Closed, Welcome, Craft, Memory, Directions }
    internal enum Choice { None, Next, Guide, Leave }
    internal Page Showing {get;private set;}
    internal bool Speaking=>Showing!=Page.Closed;
    internal string Line {get;private set;}
    internal string Ask=>Showing==Page.Welcome?Curiosity:Showing==Page.Craft?"再说一点吧":
        Showing==Page.Directions?Curiosity:"下回再聊";
    internal float Age {get;private set;}
    // The same visit can have a different meaning after a choice on shore.
    // Read only the existing story flags, including saves made before this cast.
    string Greeting(RainStory story){
        if(celebrating && story.Free(Index))
            return after[Index]+"  "+(story.Extras(Index)>0?"我给你留了一份回晴礼，到小铺来看看。":"再听一桩岛上的小事吧，我给你备一份回晴礼。");
        if(AtResidence){
            var visit=visits[Index];
            return (Index==6?story.HomeAnswered:story.Free(Index))?visit.again:visit.hello;
        }
        if(story.Free(Index)){
            const RainStory.Manner hear=RainStory.Manner.Listen;
            const RainStory.Manner bell=RainStory.Manner.Bell;
            return Index switch{
                0 when story.FirstLight==2=>"你留在路口的那点光，今早挪到了苔藓边上。兔子领着谁回过家啦？",
                0 when story.FirstLight==1=>"小兔子昨晚睡着了，脚边的光还亮着。今天我也想试试，把灯放下来。",
                2 when story.Lamp==hear=>"你听见的那两串脚步，我都认得。今晚多摆了两双筷子，咱们等一等。",
                2 when story.Lamp==bell=>"你那声铃一响，我才瞧见灯下的鞋。大的还没干，小的已经穿着跑远喽。",
                3 when story.KeyReply==hear=>"风学会自己敲第三声了。今早我还没起床，它就拿一粒花苞来敲窗。",
                3 when story.KeyReply==bell=>"小家伙们听了你的铃，天天拿花骨朵当铃铛摇。喏，摇了我一身花粉。",
                5 when story.Flock==hear=>"接上第三声的那只乌鸦，今天来找我了。怎么，还会害臊呢？",
                5 when story.Flock==bell=>"昨晚鸦群给你让开的那片天，正好够我给小雀画一幅星图。",
                6 when story.HomeAnswered=>"昨晚，门外也响了两下。我就知道，修这扇门的工夫没白费。",
                _=>after[Index]
            };
        }
        if(story.CanDive(Index))return Index switch{
            0=>"苔藓往水下长了一寸。你看，潭底那只贝壳是不是动了一下？",
            1=>"那半封信，我没能给它装订。还有几页，恐怕得去水底找。",
            2=>"这一桨划过去，水里多了一道船影。等你回来的时候，替我数一数。",
            3=>"有片花瓣沉下去了。真怪，水底下倒一直在冒泡泡。",
            4=>"把耳朵贴在锤柄上试试。听到没？底下有颗珠子也在响。",
            5=>"星图我认得，可那道尾巴怎么游进水里去了？",
            _=>"连水底下的门轴都响了。钥匙你不用带，这回试试用手敲。"
        };
        if(story.Restored(Index,ShoreVisit.Heart(Index)))return Index switch{
            0=>"小兔子肯把耳朵竖起来了。你跑得快，替它去试试那阵风吧。",
            1=>"那封信读过了？趁天还亮，咱们借几面镜子把它送远点。",
            2=>"灯亮了，船还差一点火。来，借你一只我刻的小船。",
            3=>"那朵花选了你。剩下的花瓣，咱们帮小兔装进篓里，好不好？",
            4=>"旧风铃肯说话了。林子里还有三声，你能替我听听吗？",
            5=>"小雀刚学会一句新调子。待会儿给鲸认路的时候，就哼这句吧。",
            _=>"坐过那把椅子，就知道两边隔得多远了。来，咱们摆一盘棋。"
        };
        if(story.Restored(Index,BreezeTrial.Site(Index)))return Index switch{
            0=>"那阵风也没追上你。慢慢走一会儿吧，小兔子还在等你。",
            1=>"好光。方才从镜子里折出来，正正落在椅背上。你去看看。",
            2=>"小船靠上岸了。去看看归途灯吧，别叫晚归的人摸黑。",
            3=>"我数过花篓了。还差一瓣？哦，你看那边的星瓣花。",
            4=>"前两声都不差。最后那一声，听着倒像树上那只旧风铃。",
            5=>"你把尾巴画得真像。天上那条鱼有了伴，地上的小雀可还孤单。",
            _=>"一盘棋下完，你坐这把空椅子歇会儿。等你坐稳，我再关门。"
        };
        return arrival[Index];
    }
    string Directions(RainStory story,bool letterComplete,int marked){
        bool goHome=story.Healed?story.Clear && !story.HomeAnswered:!letterComplete;
        int nextPort=story.Awake && !story.LocalGoal(Index) && !story.Healed?(goHome?0:-1):story.Frontier;
        if(marked>=0 && marked!=Index && story.Open(marked) && marked!=nextPort){
            string goal=marked==6?HiddenCove.Name:IslandWoods.Names[marked];
            return "风看着你盖的印呢。按 C 去"+goal+"，要接着赶路，就在手记里再点一次那座岛。";
        }
        if(story.FullRain && !story.HomeAnswered)return Index==0?
            "沿光路回那扇旧门去。敲两下，让里面的人知道，你回家了。":
            "风还给你留了一条路。按 C 回雾杉岛，去那扇旧门前敲两下。";
        if(story.FullRain)return "岛上的路都开了。到云海去吧，从高处望一眼你一路走过的地方。";
        if(story.Awake && !story.Healed && !story.LocalGoal(Index) && !letterComplete)return Index==0?
            "雨钟已经醒了。旧门里还有个孩子，去门前按 E，听听他的声音。":
            "信还没念完呢。按 C 回雾杉岛，到旧门前，听听那孩子最后一句话。";
        if(story.Awake && !story.Healed && !story.LocalGoal(Index))return "听，钟声是从云上来的。按 C 到雨钟那儿，找一根旧红绳。";
        if(story.Free(Index) || !story.Open(Index)){
            int next=story.Frontier;
            var name=next==6?HiddenCove.Name:IslandWoods.Names[next];
            return "风正往"+name+"吹。回到路上按 C，跟着风过去，就能接着走了。";
        }
        if(story.Chord(Index)!=7){
            int k=0;
            while((story.Chord(Index)&(1<<k))!=0)k++;
            return RainRoute.Title(Index,false)+"。"+RainRoute.Help(RainRoute.TaskAt(Index,false,k),true)+"，三处都亮了再去找守护者。";
        }
        int site=story.NextMain(Index);
        if(site<0)return "岸上的事都办妥了。到深水处长按 Shift 潜下去，找一找「"+TideMoment.Titles[Index]+"」。";
        return site==BreezeTrial.Site(Index)?toyHint[Index]:"去墨笼前找「"+RainGuard.Name(Index)+"」。"+RainGuard.Tip(Index);
    }
    internal void Close(){
        Showing=Page.Closed;Line=null;Age=0;listener=null;
    }
    internal bool Choose(Choice choice,RainStory story,bool letterComplete=false,int marked=-1){
        if(choice==Choice.None || Index<0)return false;
        if(choice==Choice.Leave){
            Close();return true;
        }
        if(!Speaking){
            if(!CanSpeak || choice!=Choice.Next)return false;
            Showing=Page.Welcome;Line=Greeting(story);
        }else if(choice==Choice.Guide){
            Showing=Page.Directions;Line=Directions(story,letterComplete,marked);
        }else if(Showing==Page.Welcome || Showing==Page.Directions){
            Showing=Page.Craft;Line=AtResidence?visits[Index].reply:reply[Index];
        }else if(Showing==Page.Craft){
            Showing=Page.Memory;Line=AtResidence?visits[Index].last:second[Index];
        }else Close();
        Age=0;
        return true;
    }
}
