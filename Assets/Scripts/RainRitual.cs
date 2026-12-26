using UnityEngine;

// Two knocks and an unhurried third beat. The red loop is at the side
// of the bell so the player can actually fly up through the knot.
internal sealed class RainRitual {
    internal enum Act { Wander, Letter, Confess, Lift, Listen, Choice, Rain, Home, Wait, Reply }
    public Act Stage {get;private set;}
    readonly RainStory story;
    int line;
    float elapsed;
    public bool Talking=>Stage!=Act.Wander && Stage!=Act.Lift;
    public bool Raising=>Stage==Act.Lift;
    public bool Holding {get;private set;}
    public Vector3 GripOffset {get;private set;}
    public bool Homecoming=>Stage==Act.Home || Stage==Act.Wait || Stage==Act.Reply;
    public bool Open=>Stage==Act.Listen || Stage==Act.Choice || story.Healed;
    public bool GivingVoice {get;private set;}
    public bool Delivered {get;private set;}
    public bool Toll {get;private set;}
    public float RainTime {get;private set;}
    public float Pull {get;private set;}
    public RainRitual(RainStory story){
        this.story=story;
        RainTime=story.Healed?30:0;
        Pull=story.Healed?1:0;
    }
    public static Vector3 Bell(Vector3 p)=>CloudHavens.Center(2,p)+new Vector3(0,8,-51);
    public static Vector3 Knot(Vector3 p)=>Bell(p)+new Vector3(0,10.5f,-8.8f);
    public static Vector3 Start(Vector3 p)=>Knot(p)-Vector3.up*10.5f;
    public static bool AtBell(Vector3 p)=>(p-Start(p)).sqrMagnitude<=14*14;
    public string Speaker{
        get{
            switch(Stage){
                case Act.Home:return "我";
                case Act.Wait:return "门的那一边";
                case Act.Reply:return line==0?"屋里的人":line==1?"我":line==2?"峰":"雨后";
                case Act.Letter:return line==3?"信纸":line>=4&&line<=6?"我":"峰";
                case Act.Confess:return "峰";
                case Act.Rain:return line==0?"我":line==1?"峰":"雨后";
                case Act.Choice:return "峰";
                default:return "门的那一边";
            }
        }
    }
    public string Words{
        get{
            switch(Stage){
                case Act.Letter:return RainLines.Letter[line];
                case Act.Confess:return line==0?RainLines.AtBell(story.FirstLight):RainLines.Confession[line];
                case Act.Home:return line==0?"门环还在。这一次，换我敲门。":"咚。";
                case Act.Wait:return "咚。　　　咚。";
                case Act.Reply:
                    if(line==0)return "咚。　　我在。";
                    if(line==1)return RainLines.OnTheMat(story.FirstLight);
                    if(line==2)return story.Ending==1?
                        "原来有一天，我也可以站在外面，安心等她来开门。":
                        "上一次，是我们两个人回答她。这一次，她一个人，就把我们两个都接住了。";
                    return RainLines.After;
                case Act.Listen:return elapsed<.97f?"咚。":"咚。　　　咚。";
                case Act.Choice:return "她敲了两下。这次，我听见了。你愿意把铃借给我吗？";
                case Act.Rain:return line==3?"风落在门环上。雾杉岛那把椅子，现在还在门边吗？":(story.Ending==1?RainLines.Alone:RainLines.Together)[line];
                default:return null;
            }
        }
    }
    public string Prompt=>Stage==Act.Home?(line==0?"E   敲一下门":"E   再敲一下"):
        Stage==Act.Wait?"听一听":Stage==Act.Reply && line==3?"E   回到风里":Stage==Act.Choice?"E   把铃交给峰         F   陪他一起回答":
        Stage==Act.Listen?"听一听":Stage==Act.Letter && line==4?"E   回答门里的孩子":
        Stage==Act.Confess && line==2?"E   握住红绳":Stage==Act.Rain && line==3?"E   回到风里":"E   继续";

    void Begin(Act stage){
        Stage=stage;line=0;elapsed=0;
    }
    public bool Enter(bool delivered,bool atDoor,bool atBell){
        if(!story.Clear || Stage!=Act.Wander)return false;
        if(story.Healed){
            if(!atDoor || story.HomeAnswered)return false;
            Begin(Act.Home);return true;
        }
        if(!delivered && atDoor)Begin(Act.Letter);
        else if(delivered && atBell)Begin(Act.Confess);
        else return false;
        return true;
    }
    public void Cancel(){
        if(Stage==Act.Rain)return;
        Begin(Act.Wander);Pull=0;Holding=false;GripOffset=Vector3.zero;
    }
    public void Tick(float dt,Vector3 p,bool e,bool f){
        Toll=GivingVoice=Delivered=false;
        elapsed+=dt;
        if(story.Healed)RainTime+=dt;
        if(Stage==Act.Lift){
            // The lower loop must actually catch the traveller. Flying across
            // the top of the bell, or reading the dialogue there, isn't a lift.
            Vector3 delta=p-Start(p);
            if(delta.sqrMagnitude>36*36){Cancel();return;}
            var offset=new Vector3(delta.x,0,delta.z);
            if(Holding && (offset.sqrMagnitude>7*7 || delta.y< -6))Holding=false;
            if(!Holding && offset.sqrMagnitude<=3.4f*3.4f && Mathf.Abs(delta.y)<=3.2f){
                Holding=true;Toll=true;
            }
            float fraction=Holding?Mathf.InverseLerp(0,10.5f,delta.y):0;
            GripOffset=Vector3.MoveTowards(GripOffset,Holding?offset:Vector3.zero,dt*22);
            Pull=Mathf.MoveTowards(Pull,fraction,dt*2);
            if(Holding && delta.y>=9.95f && Pull>=.94f){
                Pull=1;Begin(Act.Listen);Toll=true;
            }
            return;
        }
        if(Stage==Act.Wait){
            if(elapsed>=1.35f){Begin(Act.Reply);Toll=true;}
            return;
        }
        if(Stage==Act.Listen){
            Toll=elapsed>=.97f && elapsed-dt<.97f;
            if(elapsed>=2.21f)Begin(Act.Choice);
            return;
        }
        if(elapsed<.33f)return;
        if(Stage==Act.Choice && (e||f)){
            if(story.Answer(f)){
                Begin(Act.Rain);Toll=true;GivingVoice=true;
            }
            return;
        }
        if(!e)return;
        elapsed=0;
        if(Stage==Act.Home){
            Toll=true;
            if(++line==2)Begin(Act.Wait);
        }else if(Stage==Act.Reply){
            if(++line==4){story.FinishHome();Begin(Act.Wander);}
        }else if(Stage==Act.Letter){
            if(++line==5)Toll=true;
            if(line==RainLines.Letter.Length){Delivered=true;Begin(Act.Wander);}
        }else if(Stage==Act.Confess){
            if(++line==RainLines.Confession.Length)Begin(Act.Lift);
        }else if(Stage==Act.Rain && ++line>3)Begin(Act.Wander);
    }
}
