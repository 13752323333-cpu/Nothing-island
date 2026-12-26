using System;
using UnityEngine;

// Interaction time is local. Network clock corrections must never count as
// days elapsed, motion, or time spent waiting beside the shell.
public sealed class TideMoment {
    public const int Shell=0, Letter=1, Ship=2, Bubbles=3, Pearl=4, Whale=5, Door=6;
    public static readonly string[] Titles={"胆小的贝","半封信","未熄的灯","旧钥匙","明日之珠","独唱的鲸","半掩的门"};
    public static readonly string[] Thoughts={
        "想靠近，又不敢。","有句话没来得及说。","在等一个没回来的人。",
        "终于放下了。","有件事快要发生。","想被看见。","不想让人知道。"
    };
    public const string LetterText="那天你转身的时候，我其实想说，\n要是我们还能再见一面，我就……";
    const string FirstDay="isle.pearl.first.1",LastDay="isle.pearl.latest.1";
    public readonly int Id;
    public float Distance {get;private set;}=float.MaxValue;
    public float Opening {get;private set;}
    public float Rise {get;private set;}
    public bool Released {get;private set;}
    public bool Reading {get;private set;}
    internal bool Answered {get;private set;}
    public bool Echoing=>Id==Whale && Distance<13;
    public int Days {get;private set;}
    public bool Revealed {get;private set;}
    public float Radiance=>.19f+.81f*(1-4f/(4+Days));
    float still,clockCheck,afterglow;
    const float ShellWait=3.4f;
    internal float Listening=>Mathf.Clamp01(still/ShellWait);
    bool door,withdrawn=true;
    internal bool DoorOpen=>door;
    public TideMoment(int id){Id=id;}
    public bool InReach=>Distance<=(Id==Whale?13:Id==Ship?6:Id==Door?4.7f:5.2f);
    public static int Age(int first,int last,int now)=>Mathf.Max(0,Mathf.Max(now,last)-first);
    void Calendar(bool allowFirstVisit){
        if(!allowFirstVisit && !PlayerPrefs.HasKey(FirstDay))return;
        int now=(int)(DateTime.Today.Ticks/TimeSpan.TicksPerDay);
        int first=PlayerPrefs.GetInt(FirstDay,now);
        int last=PlayerPrefs.GetInt(LastDay,first);
        Days=Age(first,last,now);
        if(!PlayerPrefs.HasKey(FirstDay)||now>last){
            PlayerPrefs.SetInt(FirstDay,first);PlayerPrefs.SetInt(LastDay,Mathf.Max(now,last));
            PlayerPrefs.Save();
        }
    }
    internal bool Held {get;private set;}
    void Swing(float target,float step,System.Func<float,bool> clear){
        float next=Mathf.MoveTowards(Opening,target,step);
        Held=next!=Opening && clear!=null && !clear(next);
        if(!Held)Opening=next;
    }
    public void Advance(float dt,float distance,float speed,bool saveCalendar,System.Func<float,bool> clear=null){
        Distance=distance;
        if(Id==Pearl && saveCalendar){
            clockCheck-=dt;
            if(clockCheck<=0 || (InReach&&!Revealed)){Calendar(InReach);clockCheck=1;}
        }
        if(Id==Shell){
            if(distance>7 || speed>.52f){still=0;withdrawn=true;}
            else if(distance<=5.2f && speed<.16f)still+=dt;
            if(still>=ShellWait)withdrawn=false;
            Swing(withdrawn?0:1,dt*(withdrawn?3.6f:.54f),clear);
            if(Opening>.96f)Revealed=true;
        }else if(Id==Door){
            if(distance>10)door=false;
            Swing(door?1:0,dt*.6f,clear);
            if(Opening>.85f)Revealed=true;
        }else if(Id==Bubbles){
            if(Released)Rise=Mathf.Min(1,Rise+dt/14f);
            if(Rise>.98f)Revealed=true;
            if(Rise>=1)afterglow+=dt;
        }else if(Id==Letter){
            if(distance>7)Reading=false;
        }else if(InReach)Revealed=true;
    }
    public bool Touch(){
        if(!InReach)return false;
        switch(Id){
            case Shell:still=0;withdrawn=true;break;
            case Letter:Reading=!Reading;Revealed=true;break;
            case Door:door=!door;break;
            case Bubbles:Released=true;break;
            case Ship:case Pearl:Answered=true;break;
        }
        return true;
    }
    public string Hint{
        get{
            if(Id==Bubbles && Released){
                if(Rise<1)return "跟着旧钥匙，向光游去。";
                return afterglow<3?"水面只剩下一圈涟漪。":null;
            }
            if(!InReach)return null;
            if(Held)return Id==Shell?"退到沙窝边，给贝壳留点地方。":"让开门扇，等它转过去。";
            switch(Id){
                case Shell:return Opening>.9f?"它终于愿意靠近了。":"别惊动它，安静地陪它一会儿。";
                case Letter:return Reading?"E  收好这封信":"E  借着瓶光读信";
                case Ship:return "海水漫过了船舱，灯却还亮着。";
                case Bubbles:return "E  松开旧钥匙";
                case Pearl:return "第 "+(Days+1)+" 天    ·    明天，它会再亮一点。";
                case Whale:return "它听见你了。";
                default:return door?"E  把秘密留在门后":"E  轻轻推门";
            }
        }
    }
}
