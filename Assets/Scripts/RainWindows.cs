using UnityEngine;

// Two witnesses to the same moment. Neither answer is final. Keep this
// notebook separate from the original ending, keepsakes and shared seeds.
internal sealed class RainWindows {
    const string Key="isle.rain.windows.1";
    readonly bool save;
    int heard;
    public int Last {get;private set;}=-1;
    public int Snapshot=>heard|((Last+1)<<14);
    public RainWindows(RainStory story,bool remember,int snapshot){
        save=remember;
        int bits=save?PlayerPrefs.GetInt(Key,0):snapshot;
        if(bits<0 || (bits>>14)>14)return;
        heard=bits&(story.Mask|(story.Mask<<7));
        int last=(bits>>14)-1;
        if(last>=0 && (heard&(1<<last))!=0)Last=last;
    }
    public bool Heard(int island,bool outside)=>(heard&(1<<(island+(outside?7:0))))!=0;
    public string Label(int island){
        bool a=Heard(island,false),b=Heard(island,true);
        return a && b?"两面都已听过":a?"还没听过窗外":b?"还没听过窗里":"潭心按 E 听窗声";
    }
    public void Record(int island,bool outside){
        int id=island+(outside?7:0);
        if(id==Last)return;
        heard|=1<<id;
        Last=id;
        if(save){PlayerPrefs.SetInt(Key,Snapshot);PlayerPrefs.Save();}
    }

    internal readonly struct Scene {
        public readonly string title,question,inside,outside,indoorReply,outdoorReply,home;
        public Scene(string title,string question,string inside,string outside,
            string indoorReply,string outdoorReply,string home){
            this.title=title;this.question=question;this.inside=inside;this.outside=outside;
            this.indoorReply=indoorReply;this.outdoorReply=outdoorReply;this.home=home;
        }
    }
    public static Scene At(int island){
        switch(island){
            case 0:return new Scene("半块干布",
                "贝壳里掉出来一扇窗。一面沾着雨，一面还有手心的温度。先贴哪一面听？",
                "她把毛巾叠了两折，塞住窗缝。又抽出来一角，留在外头。",
                "有只小兔子钻到窗底下，浑身湿透了。它拿露在外面的那一角，蹭了蹭脸。",
                "我以为她怕风，往后退了好远。原来她还给窗外留了半块干布。",
                "我那时只顾着替她赶走雷声。你瞧，她自己也在照料谁呢。",
                "窗台上晾着一条小毛巾。最底下的角，绣了一对长耳朵。");
            case 1:return new Scene("纸的背面",
                "信纸透了光。你瞧，同一个字，从窗那头看是反的。",
                "「对」字写到一半，墨洇开了。她翻过纸，在背面画了一只伸出去的手。",
                "送信的人把纸举得很高。手影从纸背透过来，他抬手跟它合了一下。",
                "我也写过好多遍「对不起」。总嫌写得不好，撕掉了。早知道，该把纸翻过来试试。",
                "原来那一掌，隔着一张薄纸也接得到。等会儿，你肯不肯陪我试试？",
                "一张纸贴在窗上。小手印旁边，多了一个大手印。");
            case 2:return new Scene("借火",
                "灯芯短了一截。那天晚上，有人来借过火。你想听哪一头？",
                "「等我一下。」她用两只手拢住灯芯。门开得很慢，生怕风溜进来。",
                "灯下排了好些人。第一个人点着自己的灯，转过身，又替第二个人点上。",
                "那一阵，我就趴在门槛底下，憋着气。她端稳了，我才敢吹一吹。",
                "最后一个人走到拐角，我还跟了一段。你猜怎么着？他把灯挂在了没人的路口。",
                "巷子尽头的灯挪低了。个子最小的人踮起脚，也够得着火。");
            case 3:return new Scene("钥匙背上的月亮",
                "旧钥匙磨出了一小块亮面。我认得。那年它替我们捎过一句话。",
                "她把钥匙搁在月光底下，歪一歪手腕。天花板上游过一尾银鱼。",
                "一尾小小的光斑游过玻璃。风把窗上的水汽吹开，给它让了一条河。",
                "她睡不着，就把那尾鱼放出来。我只要吹动窗帘，它就会在屋顶上摇尾巴。",
                "那条河是我吹的。那时候我们俩说晚安，用不着开口。",
                "灯熄了。天花板上，一尾银鱼轻轻摆了两下尾巴。");
            case 4:return new Scene("第二把伞",
                "一把伞收着，一把伞撑着。伞尖都往下滴水。你想听谁的脚步？",
                "出门前，她又折回来，把小伞也带上了。两把伞在手腕上碰得叮当响。",
                "路口的小孩把干伞推了回去。「你往这边站一点。咱俩撑一把，能说话。」",
                "她在心里把见面的话练了一路。一见面，只说了句，你鞋带散啦。",
                "我替他们把雨吹斜了一点。这样，肩膀就能再挨近一点。",
                "两把伞靠在门边。伞柄之间，系着一根新鞋带。");
            case 5:return new Scene("空座",
                "一把椅子在屋里响了一声。好远的地方，也跟着响了一声。",
                "唱到最后一句，老人把对面的空椅子往前拖了拖。「坐近些，我嗓子不如从前了。」",
                "远处一扇窗忽然开了。有人清了清嗓子，把那句歌接了下去。",
                "我听见椅子腿在地上划。那声音，和她把椅子拖到门边的声音一模一样。",
                "中间隔了那么长一段海，我怕赶不上。早知道有人肯等，我就敢慢慢唱了。",
                "椅子腿裹上了软布。明早有人起得早，也不会吵醒同桌的人。");
            default:return new Scene("门闩",
                "屋里的人说，替我把门带上。门关好以后，窗子还亮着。",
                "「再等一小会儿。」她捂着嘴，试着把这句话说给自己听。第二遍，手放下来了。",
                "门外的人没有再问。他把装着热汤的碗搁在石阶上，又在碗下垫了自己的手套。",
                "关上门也好。我就在台阶上坐坐。等她愿意说，我就在这儿。",
                "过了好久，一只空碗推了出来。手套里多了一颗滚烫的栗子。",
                "石阶上摆着两只碗。一只盛着热汤，一只盛着剥好的栗子。");
        }
    }
    // Recall what the player actually heard, even when the opposite face
    // of that window has never been opened.
    public string AtBell(){
        switch(Last){
            case 0:return "她抽出毛巾一角的时候，我正躲在窗缝里。你说……那一角，会不会也有我的份？";
            case 1:return "我也想在纸背上画只手。就画你握着绳子这只。她一看就知道，有人陪我来了。";
            case 2:return "她护着灯芯，我大气都不敢出。你松绳子的时候，我还想像那晚一样，轻轻吹一口。";
            case 3:return "她把钥匙往右转，银鱼就往左游。你猜我练了多久，才学会追上它的尾巴？";
            case 4:return "两把伞在她腕上撞了两下。我一路跟着响，响到她终于笑出来。今天也让我试试。";
            case 5:return "老人挪椅子的时候，我偷偷坐了一会儿。听不清的那句，他又唱了一遍。";
            case 6:return "她说第二遍「再等一会儿」的时候，手放下来了。这次我听清了。我等得起。";
            case 7:return "那只兔子擦完脸，又把毛巾角推回去一点。你瞧，连它都知道要回个信儿。";
            case 8:return "我把翅膀贴在那张纸上，手影刚好碰到翅尖。等会儿，你也别急着把手收回去。";
            case 9:return "路口那盏灯还亮着。要是有人今夜才想好回家，走到那儿，就知道该往哪边拐了。";
            case 10:return "窗玻璃上的那条河，是我一口气吹出来的。等雨停了，我们去给小鱼续一段吧。";
            case 11:return "他们挤在一把伞下，走得好慢。待会儿回去，咱们也慢一点吧。";
            case 12:return "远处那人清了两回嗓子才接上。我也得先试一试……你听得见我吗？";
            case 13:return "那颗栗子隔着手套还烫呢。门没开，屋里的人已经回过话了。";
            default:return null;
        }
    }
}
