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
    public string AtBell(){
        return (Last>=7?"你让我听了窗外的声音。":"你让我听了屋里的声音。")+
            "我一直记着那扇窗。"+FollowThrough(Last%7);
    }
    static string FollowThrough(int island){
        switch(island){
            case 0:return "我想把绳子松开一点。好让那一角毛巾，明天能晒到太阳。";
            case 1:return "我想把手伸过去。她要是也伸手，我就接住。";
            case 2:return "我也想给迟归的人，留一点火。";
            case 3:return "今晚月亮出来的时候，我想再替那条小鱼吹一条河。";
            case 4:return "回去的路上，咱们也合撑一把伞吧。";
            case 5:return "待会儿我若是慢一拍，你替我留个空，好吗？";
            default:return "这一次，就算门不开，我也会在台阶上等一等。";
        }
    }
}
