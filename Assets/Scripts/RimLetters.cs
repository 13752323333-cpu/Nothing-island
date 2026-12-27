using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

// This collection can be rediscovered in any order. One local key, with
// no bits borrowed from the rain story, the companion or the light seeds.
internal sealed class RimLetters {
    const string SaveKey="isle.rim.letters.1";
    internal const int Full=(1<<RimSurface.Count)-1;
    internal static readonly string[] Crafts={"守灯","缝帆","织染","观星","烧陶","护巢"};
    internal static readonly string[] Titles={
        "借一盏浪花","多出的一道缝","给白云留白","第九颗星","第一只杯子","空着的木屋",
        "太阳换班","一只手打的结","雨脚的颜色","倒过来的海","火候","队尾的一只",
        "比灯还小的光","靠岸的月亮","拆开的晚霞","瓶里的潮汐","掌纹","明年见"
    };
    internal static readonly string[] Text={
        "守塔的第一夜，我把灯转得太快。一只晚归的燕子绕了三圈才落在窗台上。今晚，我等它落稳再转。",
        "船帆上多出一道歪歪扭扭的线。是妹妹要我替她缝一条回家的航道。船开到哪儿，它就跟到哪儿。",
        "你寄来的木棉花全开了。我织了五匹布，有一匹没染。等下次起雾时，要拿它和云比一比。",
        "我把天上的八颗星都描进了纸里。天亮才发现第九个光点，是白浪灯屿的窗户。",
        "第一只杯子歪向左边。我把它放在树下。每回下过雨，一只小蜗牛就从矮的那边爬进去喝水。",
        "小屋已经钉好，门开得有点高。今天我在下面加了一级木梯，给还不会飞的客人。",
        "每天太阳沉下去的时候，我就把灯点亮。昨天一个孩子问我，太阳下班以后，是不是也能回家吃饭。",
        "父亲教我单手打结。我问另一只手要做什么。他伸过来，紧紧拉住了我。",
        "蓝布晾到一半，落了阵小雨。收起来一看，布上全是浅色的小脚印。我给它起名叫雨走过的路。",
        "船上的孩子说，冬夜最亮的星在海里。我把星盘倒过来，果然看见小船在银河上摇。",
        "那天我添完最后一把柴，听见屋檐下的雨声。等雨停，窑里的碗也凉了。碗底落了一圈青苔色。",
        "雁群飞出好远，队尾那一只又折了回来。它落在小屋顶上，陪那只受伤的雁多过了一个冬天。",
        "灯芯烧尽了。草里的萤火一盏一盏亮起来。那一夜，靠岸的小船比平时还多。",
        "我把最后一条缆绳系好。弯月正落在两根桅杆之间，像一只终于找到泊位的小船。",
        "祖母把旧围巾拆成了线。我在新织的布边看见童年那一小截橘红，还是当年放学时的晚霞。",
        "桌上那瓶海水，每天都在同一时刻泛起涟漪。后来才知道，那是远处归船的汽笛响了。",
        "我忘了给这只碗落款。孩子一眼就认出来了。她说，碗底有我抱她时留在泥上的指纹。",
        "临走前，燕子在信箱里留了一根羽毛。我把它夹进去年的信里。明年，它就知道该翻到哪一页了。"
    };
    readonly bool saved;
    internal int Mask {get;private set;}
    internal int Total {get;private set;}
    internal int Target=-1;
    internal bool ForDeck;
    internal void Clear(){Target=-1;ForDeck=false;}
    internal RimLetters(int mask=0,bool remember=false){
        saved=remember;
        Mask=(saved?PlayerPrefs.GetInt(SaveKey,0):mask)&Full;
        for(int i=0;i<RimSurface.Count;i++)if(Read(i))Total++;
    }
    internal bool Read(int i)=>i>=0 && i<RimSurface.Count && (Mask&(1<<i))!=0;
    internal int Series(int i){
        int sum=0;
        for(int j=i%6;j<RimSurface.Count;j+=6)if(Read(j))sum++;
        return sum;
    }
    internal int Nearest(RimSurface[] islands,Vector3 p,bool unread){
        float best=float.PositiveInfinity;int next=-1;
        foreach(var r in islands){
            if(unread && Read(r.index))continue;
            float d=(r.landing-p).sqrMagnitude;
            if(d<best){best=d;next=r.index;}
        }
        return next;
    }
    internal static int InReach(Chart chart,Vector3 p){
        int i=RimSurface.Near(chart,p,.33f);
        if(i<0)return -1;
        var r=chart.rim[i];
        var gap=p+up-r.Box;
        return gap.sqrMagnitude<3.62f*3.62f && Abs(gap.y)<1.697f && Dot(gap,r.facing)>-.902f?i:-1;
    }
    internal bool Open(int id){
        if(id<0 || id>=RimSurface.Count)return false;
        if(!ForDeck && Target==id)Clear();
        if(Read(id))return false;
        Mask|=1<<id;Total++;
        if(saved){PlayerPrefs.SetInt(SaveKey,Mask);PlayerPrefs.Save();}
        return true;
    }
    internal static float Range(RimSurface r,Vector3 p){
        var q=p-r.landing;
        return Sqrt(q.x*q.x+q.z*q.z);
    }
    // Point to a clear landing and then the face of the mailbox. Otherwise
    // flying at a tower's origin leads into its roof or the solid column.
    internal static Vector3 Aim(RimSurface r,Vector3 p){
        float d=Range(r,p);
        if(d<10 && p.y-r.landing.y<3.151f)return r.Box+r.facing;
        var q=r.landing;
        float high=SmoothStep(0,1,InverseLerp(3,126,d));
        q.y=Lerp(q.y+1.06f,111,high);
        return q;
    }
}

public sealed partial class IslandGame {
    RimLetters rimMail;
    bool rimPage;
    int mailFocus=-1;
    bool RimOpen=>rimMail!=null && FlightRules.Free(rain) && transfer<0 && !ritual.Talking && !ride.Active &&
        !sailing && !swimming && !deep.Active && !duel.Active && trial==null;
    bool ReadingRim=>rimPage && RimOpen;
    bool MailRun=>RimOpen && rimMail.Target>=0 && pinned<0 && optional<0 && !traceReturn && !WildWalk;
    void LoadMail(){
        rimMail=new RimLetters(remember:true);
        foreach(var post in meadow.wild.posts)post.crowned=rimMail.Read(post.post);
    }
    void EndMail(){
        rimMail?.Clear();
        rimPage=false;
    }
    int lastMooring=-1;
    void CheckMooring(){
        var ports=meadow.wild.ports;
        int id=ports.Deck;
        if(id<0 || !grounded || !RimOpen){lastMooring=-1;return;}
        bool reached=MailRun && rimMail.ForDeck && rimMail.Target==id;
        if(reached)rimMail.Clear();
        if(lastMooring==id && !reached)return;
        lastMooring=id;
        Say("候风舟    ·    "+SkyPorts.Name(id)+"    ·    舟灯   "+ports.Total+" / "+SkyPorts.Count);
    }
    string MailTask(){
        if(rimMail.ForDeck){
            int id=rimMail.Target;
            var dock=meadow.wild.ports.docks[id];
            float gap=dock.Range(p),height=p.y-dock.landing.y;
            string tip=gap>32?(p.y<109?"Ctrl 升至云下":p.y>149?"Shift 降至云下":"向舟灯飞行"):
                gap>2.16f?(height<1.57f?"Ctrl 升至甲板上方":"靠近船头花纹"):height>1.32f?"Shift 下降":"在甲板上落脚";
            return "候风舟  ·  "+SkyPorts.Name(id)+"  ·  "+tip;
        }
        var r=meadow.chart.rim[rimMail.Target];
        float d=RimLetters.Range(r,p);
        string how=d>120?p.y<48?"Ctrl 升空":p.y>144?"Shift 降至云下":"向光点飞行":
            d<11 && p.y-r.landing.y<3.151f?"靠近信箱按 E":p.y>r.landing.y+5?"Shift 下降":"落在门前小路上";
        return RimSurface.Names[r.index]+"   ·   "+how+"   ·   Tab 管理航线";
    }
    void FlyToPost(int i,bool deck=false){
        if(!RimOpen || i<0 || i>=RimSurface.Count)return;
        var rim=meadow.chart.rim[i];
        pinned=optional=fieldIsland=-1;traceReturn=false;
        compass=true;rest=false;opening=0;
        meadow.wild.circuit.End();
        rimMail.Target=mailFocus=i;
        rimMail.ForDeck=deck;
        FacePath(deck?meadow.wild.ports.docks[i].Aim(p):RimLetters.Aim(rim,p));
        journalOpen=false;
        Say((deck?"候风舟    ·    "+SkyPorts.Name(i):"远屿来信    ·    "+RimSurface.Names[i])+
            "    ·    Ctrl 升空，Shift 降落");
    }
    bool OpenPost(){
        if(rimMail==null || deep.Active || ride.Active || sailing || aloft || swimming)return false;
        int i=RimLetters.InReach(meadow.chart,p);
        if(i<0)return false;
        var site=meadow.wild.posts[i];
        bool first=rimMail.Open(i);
        mailFocus=i;
        site.crowned=true;site.blessed=clock;
        Ring();unchecked{calls++;}
        sound.Play(IslandSound.Fx.Paper,meadow.chart.rim[i].Box,.294f,12,.42f,1,true);
        self.Cue(SpiritGestures.Gesture.Listen);
        narrator.Listen(RimLetters.Text[i]);
        string award=rimMail.Mask==RimLetters.Full?"十八封信已集齐":
            rimMail.Series(i)==3?RimLetters.Crafts[i%6]+"三封已齐":"远屿来信  "+rimMail.Total+" / "+RimSurface.Count;
        Say((first?award:"重读")+"    ·    「"+RimLetters.Titles[i]+"」");
        return true;
    }
    void FriendPost(){
        int i=RimLetters.InReach(meadow.chart,other);
        if(i<0){Say("旅伴在向你问好");return;}
        meadow.wild.posts[i].blessed=clock;
        Say("旅伴在"+RimSurface.Names[i]+"拆开了一封信");
    }
}
