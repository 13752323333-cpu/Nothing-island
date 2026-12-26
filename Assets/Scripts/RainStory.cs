using UnityEngine;

// The traveller is the only witness. A partner's bell, the cloud clock and
// old light-seed saves cannot solve a scene or choose its ending.
internal sealed class RainStory {
    const string Key="isle.rain.1";
    const int All=127;
    readonly bool remember;
    public int Mask {get;private set;}
    public int Count {get;private set;}
    public int Ending {get;private set;}
    public bool Clear=>Mask==All;
    // Keep the old sea / ending snapshot intact. A finished sea in a legacy
    // non-linear save also restores its shore, even beyond today's frontier.
    public const int Sites=9,FullShore=(1<<Sites)-1;
    // Keep the first light and the optional return separate from the original
    // seven-bit save. A player upgrading mid-story never inherits a choice.
    const string MemoryKey="isle.first-light.1";
    public int FirstLight {get;private set;}
    public bool HomeAnswered {get;private set;}
    public bool CalmBell {get;private set;}
    public int Memory=>FirstLight|(HomeAnswered?4:0)|(CalmBell?8:0);
    public void SootheBell(){
        if(!Clear || CalmBell)return;
        CalmBell=true;
        if(remember){PlayerPrefs.SetInt(MemoryKey,Memory);PlayerPrefs.Save();}
    }
    public void FinishHome(){
        if(!Healed || HomeAnswered)return;
        HomeAnswered=true;
        if(remember){PlayerPrefs.SetInt(MemoryKey,Memory);PlayerPrefs.Save();}
    }
    const string ShoreKey="isle.embers.1.";
    readonly int[] shore=new int[7];
    public int Frontier=>Next(0);
    public bool Open(int i)=>Free(i) || (i>=0 && i==Frontier);
    public int Shore(int i)=>Free(i)?FullShore:shore[i];
    public bool Restored(int i,int id)=>(Shore(i)&(1<<id))!=0;
    public bool CanDive(int i)=>Open(i) && Shore(i)==FullShore;
    public int Helped(int i){
        int count=0;
        for(int bits=Shore(i);bits>0;bits&=bits-1)count++;
        return count;
    }
    public bool Help(int i,int id,int light=0){
        if(i<0 || i!=Frontier || id<0 || id>=Sites || Restored(i,id))return false;
        if(i==0 && id==0 && (light==1 || light==2))FirstLight=light;
        shore[i]|=1<<id;
        if(remember){
            PlayerPrefs.SetInt(ShoreKey+i,shore[i]);
            if(i==0 && id==0)PlayerPrefs.SetInt(MemoryKey,Memory);
            PlayerPrefs.Save();
        }
        return true;
    }
    public bool Healed=>Ending!=0;
    public bool Free(int i)=>i>=0 && i<7 && (Mask&(1<<i))!=0;
    public int Snapshot=>Mask|(Ending<<7);
    public bool Lit {get;private set;}
    public bool Promise {get;private set;}
    public bool Away {get;private set;}
    bool sawInside,closing;
    TideMoment visit;

    public RainStory(bool remember=false,int snapshot=0,int partialShore=0,int memory=0){
        this.remember=remember;
        int data=remember?PlayerPrefs.GetInt(Key,0):snapshot;
        if(data<0 || data>383)return;
        Mask=data&All;
        Ending=Clear?data>>7:0;
        for(int i=0;i<7;i++)if(Free(i))Count++;
        int first=Frontier;
        if(first>=0){
            int bits=remember?PlayerPrefs.GetInt(ShoreKey+first,0):partialShore;
            if(bits>=0 && bits<=FullShore)shore[first]=bits;
        }
        int saved=remember?PlayerPrefs.GetInt(MemoryKey,0):memory;
        if(saved>=0 && saved<=14 && (saved&3)<3){
            if(Restored(0,0))FirstLight=saved&3;
            HomeAnswered=Healed && (saved&4)!=0;
            CalmBell=Clear && (saved&8)!=0;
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
        if(!Clear || Healed)return false;
        Ending=together?2:1;
        Save();
        return true;
    }

    // Observe after TideMoment has advanced and handle a deliberate press
    // immediately after its Touch(). Automatic closure on exit never counts.
    public bool Observe(TideMoment m,bool pressed,bool echo=false){
        if(m!=visit){
            visit=m;
            Lit=Promise=Away=sawInside=closing=false;
        }
        if(m==null || Free(m.Id) || !CanDive(m.Id))return false;
        bool here=m.InReach;
        bool done=false;
        switch(m.Id){
            case TideMoment.Shell:
                done=here && m.Opening>.96f;
                break;
            case TideMoment.Letter:
                done=pressed && here && !m.Reading && m.Revealed;
                break;
            case TideMoment.Ship:
                if(pressed && here)Lit=true;
                done=Lit && m.Distance>=10;
                break;
            case TideMoment.Bubbles:
                done=m.Released && m.Rise>=.98f;
                break;
            case TideMoment.Pearl:
                if(pressed && here)Promise=true;
                if(Promise && m.Distance>=10)Away=true;
                done=Away && here;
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
            case TideMoment.Shell:return "收起铃，停在贝壳身边，等它自己打开";
            case TideMoment.Letter:return m.Reading?"E  在省略号处停笔，把信放回去":"E  读一读瓶中的半封信";
            case TideMoment.Ship:return Lit?"灯已经亮了。背朝它游出十米":"E  为没回来的船摇一次铃";
            case TideMoment.Bubbles:return m.Released?"看着钥匙升起，留在这片海里就好":"E  松手，让旧钥匙浮向光";
            case TideMoment.Pearl:return !Promise?"E  和珍珠约好再见":!Away?"先游出十米，给明天留一点地方":"回到珍珠身边，赴一次约";
            case TideMoment.Whale:return echo?"E  趁回声还在，接上这一拍":"靠近鲸，等它的歌声传回来";
            default:return !m.DoorOpen?(closing?"让门轻轻合上":"E  轻轻推开半掩的门"):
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
        "你也听见那个「别」了吗？刚才它响了好多遍。现在，我听见后半句了。",
        "黑雨碰到的东西，都会一遍遍说最害怕的那句话。连想念也会。",
        "落泉岛有口雨钟。以前七片海把话送上去，钟一响，它们就随雨落回各自的窗前。",
        "那场雷雨以后，钟没再响。话都挤在钟肚里，洇成墨，又沿着七根线渗回水里。",
        "那根红线……是我系的。我漏听了她的敲门声，竟以为让天永远不打雷，就能补上。",
        "后来我找到了她。她说，那晚她最怕的，是雷停下来，门外还是一点声音都没有。",
        "七根线都松了。可我还记得最后那个结，勒在手心里的样子。"
    };
    public static readonly string[] Letter={
        "那年她要搬家。每次打雷，她都会敲两下门。我碰一下门环，告诉她，我在。",
        "最后一晚，她敲了两下。我把它听成了雨。等我回头，屋里只剩下挪到门边的小椅子。",
        "很多年以后，她在信封上画了这扇歪门，请我把信送给那晚的自己。",
        "「小小的我，窗边那个位置可以留着。等你长大，你也会给怕打雷的人开门。还有……」",
        "最后两个字被雨洇掉了。翅膀上的墨有一点烫。门里传来两下轻响。",
        "我在。",
        "信上浮出了那两个字。原来，我就是她等了那么久的那声回答。",
        "门边开了一枝小白花。她说，花响起来，声音和你一样。那花叫铃兰。"
    };
    public static readonly string[] Confession={
        "我曾跟雨钟说，别让她再害怕了。它把这句话带到了每一片海。",
        "后来，我每解开一点线，就听见那两下敲门声。我又把结系了回去。",
        "这一次，你能帮我把红绳从钟钩上提起来吗？我想听完。"
    };
    public static readonly string[] Alone={
        "我把铃递给峰，松开了手。",
        "我在。……对不起，那一晚，我来晚了。",
        "第一滴雨落在门环上。隔了一会儿，屋里有人把椅子拖回了饭桌。"
    };
    public static readonly string[] Together={
        "我没有替峰说话。我把手放在了门环的另一边。",
        "我在。我们都在。",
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
    public const string After="后来，又有一个孩子在雷声里敲了两下。这次，门外很快就响了第三声。";
}
