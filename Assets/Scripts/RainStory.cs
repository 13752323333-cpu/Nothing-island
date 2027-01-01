using UnityEngine;

// The traveller is the only witness. A partner's bell, the cloud clock and
// old light-seed saves cannot solve a scene or choose its ending.
internal sealed partial class RainStory {
    const string Key="isle.rain.1";
    const int All=127;
    readonly bool remember;
    public int Mask {get;private set;}
    public int Count {get;private set;}
    public int Ending {get;private set;}
    public RainWindows Windows {get;}
    public bool Clear=>Mask==All;
    // The mist shore is the tutorial. The other six seals award powers by
    // identity, not in discovery order. This also upgrades old seven-bit saves.
    public bool Wander=>Free(0);
    public bool Awake=>Wander && Count>=4;
    public bool FullRain=>Clear && Healed;
    public bool LocalGoal(int i)=>Open(i) && !Free(i);
    public int Aim(int current)=>LocalGoal(current)?current:Frontier;
    public const int Sites=9,FullShore=(1<<Sites)-1;
    // Keep the first light and the optional return separate from the original
    // seven-bit save. A player upgrading mid-story never inherits a choice.
    const string MemoryKey="isle.first-light.1";
    public int FirstLight {get;private set;}
    public bool HomeAnswered {get;private set;}
    public bool CalmBell {get;private set;}
    // Keep the original low four bits. Unknown means there is no record,
    // never infer how a returning player handled an encounter.
    internal enum Manner { Unknown, Bell, Listen }
    public Manner KeyReply {get;private set;}
    public Manner Lamp {get;private set;}
    public Manner Flock {get;private set;}
    public Manner Keeper {get;private set;}
    public int Memory=>FirstLight|(HomeAnswered?4:0)|(CalmBell?8:0)|
        ((int)KeyReply<<4)|((int)Lamp<<6)|((int)Flock<<8)|((int)Keeper<<10);
    public bool AnswerKey(bool listen){
        if(KeyReply!=Manner.Unknown || Free(TideMoment.Bubbles) || !CanDive(TideMoment.Bubbles))return false;
        KeyReply=listen?Manner.Listen:Manner.Bell;
        if(remember){PlayerPrefs.SetInt(MemoryKey,Memory);PlayerPrefs.Save();}
        return true;
    }
    public void SootheBell(Manner manner=Manner.Unknown){
        if(!Awake || CalmBell)return;
        CalmBell=true;Keeper=manner;
        if(remember){PlayerPrefs.SetInt(MemoryKey,Memory);PlayerPrefs.Save();}
    }
    public void FinishHome(){
        if(!FullRain || HomeAnswered)return;
        HomeAnswered=true;
        if(remember){PlayerPrefs.SetInt(MemoryKey,Memory);PlayerPrefs.Save();}
    }
    const string ShoreKey="isle.embers.1.";
    readonly int[] shore=new int[7];
    public int Frontier=>Next(0);
    public bool Open(int i)=>(uint)i<7 && (i==0 || Wander || Free(i));
    public int Shore(int i)=>i>=0 && i<7?shore[i]:0;
    public bool Restored(int i,int id)=>(Shore(i)&(1<<id))!=0;
    public int MainSteps(int i)=>!Open(i)?0:(Restored(i,ShoreVisit.Heart(i))?1:0)+(StageReady(i)?1:0);
    internal int Extras(int i)=>Helped(i)-(Restored(i,ShoreVisit.Heart(i))?1:0);
    public bool CanDive(int i)=>Open(i) && (Free(i) || MainSteps(i)==2);
    public int NextMain(int i){
        if(!LocalGoal(i))return -1;
        return CanDive(i)?-1:ShoreVisit.Heart(i);
    }
    public int Helped(int i){
        int count=0;
        for(int bits=Shore(i);bits>0;bits&=bits-1)count++;
        return count;
    }
    public bool Help(int i,int id,int light=0,Manner manner=Manner.Unknown,WindTrace trace=null){
        if(!Open(i) || id<0 || id>=Sites || Restored(i,id))return false;
        if(i==0 && id==0 && (light==1 || light==2))FirstLight=light;
        if(id==ShoreVisit.Heart(i)){
            RememberStroke(i,trace);
            if(i==TideMoment.Ship)Lamp=manner;
            if(i==TideMoment.Whale)Flock=manner;
        }
        shore[i]|=1<<id;
        if(remember){
            PlayerPrefs.SetInt(ShoreKey+i,shore[i]);
            if(id==ShoreVisit.Heart(i))PlayerPrefs.SetInt(MemoryKey,Memory);
            PlayerPrefs.Save();
        }
        return true;
    }
    public bool Healed=>Ending!=0;
    public bool Free(int i)=>i>=0 && i<7 && (Mask&(1<<i))!=0;
    public int Snapshot=>Mask|(Ending<<7);
    bool sawInside,closing;
    TideMoment visit;

    public RainStory(bool remember=false,int snapshot=0,int partialShore=0,int memory=0,int windows=0,int[] pastShores=null,int anchors=-1,int underwater=0){
        this.remember=remember;
        int data=remember?PlayerPrefs.GetInt(Key,0):snapshot;
        if(data<0 || data>383){Windows=new RainWindows(this,false,0);return;}
        Mask=data&All;
        Windows=new RainWindows(this,remember,windows);
        Ending=0;
        for(int i=0;i<7;i++)if(Free(i)){
            Count++;
            // Old free-order saves have no record of the individual sites.
            // A new save keeps all eight optional visits open after diving.
            int savedShore=remember?PlayerPrefs.GetInt(ShoreKey+i,FullShore):
                pastShores!=null && i<pastShores.Length?pastShores[i]:FullShore;
            shore[i]=savedShore;
            if(savedShore<0 || savedShore>FullShore || !Restored(i,ShoreVisit.Heart(i)))shore[i]=FullShore;
        }
        Ending=Awake?data>>7:0;
        int first=Frontier;
        for(int i=0;i<7;i++){
            if(!LocalGoal(i))continue;
            int bits=remember?PlayerPrefs.GetInt(ShoreKey+i,0):
                pastShores!=null && i<pastShores.Length?pastShores[i]:i==first?partialShore:0;
            if(bits>=0 && bits<=FullShore)shore[i]=bits;
        }
        ReadChords(anchors,underwater);
        if(remember)for(int i=0;i<7;i++)
            if(Restored(i,ShoreVisit.Heart(i)))imprints[i]=WindTrace.Decode(PlayerPrefs.GetString(TraceKey+i,""));
        int saved=remember?PlayerPrefs.GetInt(MemoryKey,0):memory;
        if(saved>=0 && saved<=4095 && (saved&3)<3){
            Manner Read(int shift){
                int bits=(saved>>shift)&3;
                return bits<3?(Manner)bits:Manner.Unknown;
            }
            if(CanDive(TideMoment.Bubbles))KeyReply=Read(4);
            if(Restored(TideMoment.Ship,ShoreVisit.Heart(TideMoment.Ship)))Lamp=Read(6);
            if(Restored(TideMoment.Whale,ShoreVisit.Heart(TideMoment.Whale)))Flock=Read(8);
            if(Restored(0,0))FirstLight=saved&3;
            HomeAnswered=FullRain && (saved&4)!=0;
            CalmBell=Awake && (saved&8)!=0;
            if(CalmBell)Keeper=Read(10);
        }
    }
    void Save(){
        if(!remember)return;
        PlayerPrefs.SetInt(Key,Snapshot);
        PlayerPrefs.Save();
    }
    public int Next(int start){
        for(int n=0;n<7;n++){
            int i=(start+n)%7;
            if(!Free(i))return i;
        }
        return -1;
    }
    public bool Answer(bool together){
        if(!Awake || Healed)return false;
        Ending=together?2:1;
        Save();
        return true;
    }

    // Observe after TideMoment has advanced and handle a deliberate press
    // immediately after its Touch(). Automatic closure on exit never counts.
    public bool Observe(TideMoment m,bool pressed,bool echo=false){
        if(m!=visit){
            visit=m;
            sawInside=closing=false;
        }
        if(m==null || Free(m.Id) || !CanDive(m.Id))return false;
        bool here=m.InReach;
        bool done=false;
        switch(m.Id){
            case TideMoment.Shell:
                done=pressed && here && m.Answered;
                break;
            case TideMoment.Letter:
                done=pressed && here && !m.Reading && m.Revealed;
                break;
            case TideMoment.Ship:
                done=pressed && here && m.Answered;
                break;
            case TideMoment.Bubbles:
                done=m.Released && m.Rise>=.98f && KeyReply!=Manner.Unknown;
                break;
            case TideMoment.Pearl:
                done=pressed && here && m.Answered;
                break;
            case TideMoment.Whale:
                done=pressed && here && echo;
                break;
            case TideMoment.Door:
                if(here && m.Opening>.85f)sawInside=true;
                if(pressed && here)closing=sawInside && !m.DoorOpen;
                if(m.Distance>10)sawInside=closing=false;
                done=here && closing && m.Opening<=.03f;
                break;
        }
        if(!done)return false;
        Mask|=1<<m.Id;Count++;Save();
        return true;
    }
    public string Hint(TideMoment m,bool echo){
        if(m==null||Free(m.Id))return null;
        switch(m.Id){
            case TideMoment.Shell:return Imprint(0)!=null?"E  轻敲贝壳，把岸上的脚步还给它":"E  敲敲贝壳，等它回应";
            case TideMoment.Letter:return m.Reading?"E  在省略号处停笔，把信放回去":"E  展开半封信";
            case TideMoment.Ship:return "E  点亮归航灯";
            case TideMoment.Bubbles:return m.Released?"看着钥匙升起，留在这片海里就好":"E  松手，让旧钥匙浮向光";
            case TideMoment.Pearl:return "E  和珍珠约个明天";
            case TideMoment.Whale:return echo?"E  七颗星转金了，接上这一拍":"等鲸背的星从蓝转金，接住回声";
            default:return !m.DoorOpen?(closing?"让门轻轻合上":"E  推开半掩的门"):
                !sawInside?"等门打开，留在门外":"E  替它把门掩好";
        }
    }
}

#if UNITY_6000_7_OR_NEWER
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
internal static class RainLines {
    public const string Title="第三声 · 把雨还给海";
    public static readonly string[] Stuck={
        "别出来。外面会疼。","别写了。已经太迟了。","别离开。万一他回来呢？",
        "别松手。忘了就再也找不回了。","别期待。又要失望的。","别出声。没有人听。",
        "别让人知道。他们会走的。"
    };
    public static readonly string[] Whole={
        "我有点怕。你等一等，我想自己出来。",
        "那句话没说完。前面的每一个字，我都是真心的。",
        "我想他。也想回家吃一顿热饭。灯就留在这儿吧。",
        "我还记得那扇门的颜色。钥匙可以松开了。",
        "也许明天会下雨。那我就带两把伞来。",
        "第二个声音晚了一拍。原来有人从很远的地方赶来。",
        "有件事我还不想说。你能替我把门带上吗？"
    };
    // Evidence belongs to a place. Feng's disclosures use the total number
    // of recovered seas, including saves from the previous free-order journey.
    public static readonly string[] Evidence={
        "贝壳里嵌着一小截红线。线头打了个左手结。",
        "纸背印着一枚铜锈色的圆痕。墨水沿着它往上爬。",
        "灯芯烧过的地方，露出一根和门环上一样的红线。",
        "钥匙从你手里升起来，一滴黑雨却追着它，往云上去了。",
        "珍珠里倒映着一口钟。奇怪，海底哪来的天空？",
        "把鲸的歌放慢听，底下还藏着两声很轻的敲门声。",
        "门后没有人。门闩上缠着七根线，其中一根刚刚松了。"
    };
    public static readonly string[] Thread={
        "桥下的雨在往天上落。别急着下水，先跟着我的光。岸上还有人在等。",
        "这截红线……先收着吧。刚才它一直喊「别」。你留在这里，才听见了后半句。",
        "我也写过一封信。写了十几遍，开头都是「那晚雨太大」。后面一个字也没写。",
        "落泉岛有口雨钟。以前七片海把话送上去，钟一响，它们就随雨落回各自的窗前。",
        "那场雷雨以后，钟没再响。话都挤在钟肚里，洇成墨，又沿着七根线渗回水里。",
        "那条红绳是我系的。我求雨钟，别再让她怕雷了。后来连「明天见」也被我锁在了钟里。",
        "后来我找到了她。她说，那晚她最怕的，是雷停下来，门外还是一点声音都没有。",
        "我求过雨钟两件事。还有一句，我没告诉你。我说，别让明天来。明天她就要搬走了。"
    };
    public static readonly string[] Letter={
        "那年她要搬家。每次打雷，她都会敲两下门。我碰一下门环，告诉她，我在。",
        "第一下，我听成了雨。第二下我听见了。我等她再敲一下。她也在等。天亮以后，车开走了。",
        "很多年以后，她在信封上画了这扇歪门，请我把信送给那晚的自己。",
        "「小小的我，窗边那个位置可以留着。等你长大，你也会给怕打雷的人开门。还有……」",
        "最后两个字被雨洇掉了。翅膀上的墨有一点烫。门里传来两下轻响。",
        "我在。",
        "信上浮出了那两个字。原来，我就是她等了那么久的那声回答。",
        "门边开了一枝小白花。她说，花响起来，声音和你一样。那花叫铃兰。"
    };
    public static readonly string[] Confession={
        "我曾跟雨钟说，别让她再害怕了。它把这句话带到了每一片海。",
        "每次我碰到这个结，钟里就响起那两下。我又把它系紧了。今天，听到第二下就够了。",
        "我把红绳系在这里，想把她留在昨天。可她今天过得怎么样，我还想听她讲。陪我把结提起来，好吗？"
    };
    public static readonly string[] Alone={
        "我把铃递给风，松开了手。",
        "我在。那晚，第二下我听见了。对不起，让你等了那么久。",
        "第一滴雨落在门环上。隔了一会儿，屋里有人把椅子拖回了饭桌。"
    };
    public static readonly string[] Together={
        "风的手有点抖。我扶住门环的另一边。我们只敲了一下。",
        "我在。我们都在。你可以把椅子搬回去啦。",
        "两滴雨一前一后落进同一片水洼。涟漪碰到一起，又各自走远了。"
    };
    public static string First(int light)=>light==1?"你把光放在小兔脚边，等它自己走近。":
        light==2?"你照亮了回家的路，留给小兔自己走。":"我们在雾杉岛等过一只怕雷的小兔。";
    public static string AtBell(int light)=>light==1?
        "你把光放在它脚边，自己退了半步。那天，我第一次想，也许我也能把手松开。":
        light==2?"你给它照出了回家的路，却没替它选方向。我那晚，怎么就忘了问一问她呢？":Confession[0];
    public static string OnTheMat(int light)=>light==1?
        "门缝底下亮起一点光。它挨着我的脚，耐心地等。跟那天我放在小兔脚边的一模一样。":
        light==2?"门缝里滚出一颗光点。又一颗。它们沿着回家的小路，像我那天给小兔留下的光一样。":
        "门缝里滚出一颗小小的光。它一直亮到我走上树根桥。";
    // This page stays available even with narration disabled. A missing
    // encounter on an old save leaves the corresponding margin blank.
    public static string Keepsake(RainStory s,int page){
        switch(page){
            case 0:return s.FirstLight==0?null:First(s.FirstLight);
            case 1:return s.Imprint(2)!=null && s.Lamp==RainStory.Manner.Listen?"我留下灯，原路走回。回头时，那盏灯还在替我照路。":s.Lamp==RainStory.Manner.Unknown?null:s.Lamp==RainStory.Manner.Listen?
                "我们听完两串脚步。一串往海边去，一串回了家。":
                "铃光拨开灯下的影子。里面藏着两双湿鞋，一大一小。";
            case 2:return s.KeyReply==RainStory.Manner.Unknown?null:s.KeyReply==RainStory.Manner.Listen?
                "我摊开手，风停了好久，自己敲响了第三声。":"我把铃递到风耳边。那晚，门的两边都在等第三声。";
            case 3:return s.Imprint(5)!=null && s.Flock==RainStory.Manner.Listen?"我走出第一声，风追上来，带着第二声。我把空着的一拍接上了。":s.Flock==RainStory.Manner.Unknown?null:s.Flock==RainStory.Manner.Listen?
                "鸦群一只接一只地静下来。最后一只，把小雀的第三声唱完了。":
                "铃光穿过鸦群，空出一小片天。小雀终于听见自己的回声。";
            case 4:return s.Keeper==RainStory.Manner.Unknown?null:s.Keeper==RainStory.Manner.Listen?
                "最后松开绳子的，是一双和风一模一样的手。":
                "墨翼散开。我看清了，缚钟者手心也有那道勒痕。";
            default:return null;
        }
    }
    public static string KeyReplyLine(RainStory.Manner answer)=>answer==RainStory.Manner.Listen?
        "刚才那一声，是我碰的。手抖得厉害。……原来这么轻，你也听得见。":
        "你只摇了一下。我听清了。那年，我要是也肯信这一声就好了。";
    public static string BellPromise(RainStory s){
        if(s.KeyReply==RainStory.Manner.Listen)return "在落英海，你等了我那么久。那一声，我想再试一次。这回，让她也听见。";
        if(s.KeyReply==RainStory.Manner.Bell)return "在落英海，你只摇了一下铃，我就听懂了。这回，换我来。我不等她再敲了。";
        return Confession[1];
    }
    public static readonly string[] ReturnTitles={
        "第二双小脚印","纸上春天","两碗热饭","落花做的窝","两把伞","第一排听众","椅边的帘子"
    };
    public static readonly string[] Invite={
        "你还记得那对怕雷的耳朵吗？我刚才数了一下，怎么有四只了？",
        "你愿意再去看看那把椅子吗？纸上多了一点绿色。",
        "风从渡口吹过来，带着米饭的香味。我想过去瞧瞧。",
        "嘘。花瓣底下有什么东西，在轻轻挠我的脚。",
        "上次我们约好明天见。你看，树下有人把伞撑好了。",
        "我刚才跟小雀说，今天想唱一小段。你会来听吗？",
        "我在柳树那边找到了个安静的地方。想去坐坐吗？"
    };
    public static readonly string[] ReturnSight={
        "草里又探出一对耳朵。小的那只，正把一颗光推到我们脚边。",
        "压在椅子上的信还留着省略号。最后一点，长出了两片叶子。",
        "灯还照着渡口。灯下一碗汤，一碗饭。米饭堆得尖尖的，像座小岛。",
        "花落光的那根枝条下，有三个小脑袋。它们把花瓣踩得好软。",
        "树下撑着两把伞。中间故意留了条小缝，刚够一只手伸出去。",
        "灯下的树枝上挤着三只小鸟。中间那只往旁边挪了挪。",
        "空椅旁新编了一面帘子。帘子只挡住了路人的视线，风还进得去。"
    };
    public static string ReturnVoice(int i,RainStory s){
        switch(i){
            case 0:return s.FirstLight==2?"它沿着你照过的路，带了个小家伙回来。今天换它走在前面。":
                "我刚才差点吹走它。后来才看清，它给我们也留了一盏小灯。";
            case 1:return "我也把那封写坏的信找出来了。第一行留着。第二行，我写了「对不起」。";
            case 2:return s.Lamp==RainStory.Manner.Listen?"还记得那两串脚步吗？今晚它们在这儿停下了。":
                "守灯人让我尝一口。我一吹就凉了。你快吃。";
            case 3:return s.KeyReply==RainStory.Manner.Listen?"要不要再把手摊开一次？这回我想靠着你睡一会儿。":
                "轻点儿。它们刚睡着。等醒了，我再教它们学你那声铃。";
            case 4:return "以前我听见明天见，就想把今天拖长一点。现在我想，明天要早点来。";
            case 5:return "今天轮到我唱了。你能坐在第一排吗？我想一抬头就看见你。";
            default:return "我也想在这儿坐坐。今天什么都不说。你愿意的话，就留一会儿。";
        }
    }
    public static readonly string[] ReturnRain={
        "雷响了。两对耳朵一起抖了一下。谁也没跑。",
        "纸边湿了一块。新叶子接住了下一滴雨。",
        "一滴雨落进汤里。等船的人正在低头吃饭。",
        "我把一片大叶子撑在窝上。风在旁边，替我扶着叶柄。",
        "我从伞缝里伸出手。这一回，我们都赴约了。",
        "雨点落上树枝。小雀等它敲了两下，才唱出第一声。",
        "雨打在帘子上。我们隔着一层绿，坐到雨停。"
    };
    public const string After="许多年后，另一个孩子在雷声里敲了两下。搬走的那个姑娘放下手里的碗，伸手，轻轻敲了一下。";
}
