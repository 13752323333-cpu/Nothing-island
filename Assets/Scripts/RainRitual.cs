using UnityEngine;

// Two knocks and an unhurried third beat. The red loop hangs above
// the counterweight plate, a short walk from the outer landing.
internal sealed partial class RainRitual {
    internal enum Act { Wander, Letter, Confess, Lift, Listen, Choice, Rain, Home, Wait, Reply, Key, Skyfall, Visit, Window }
    public Act Stage {get;private set;}
    readonly RainStory story;
    int line;
    float elapsed;
    public bool Talking=>Stage!=Act.Wander && Stage!=Act.Lift;
    public bool Raising=>Stage==Act.Lift;
    public bool Holding {get;private set;}
    public Vector3 GripOffset {get;private set;}
    public float PageAge=>elapsed;
    // Page turns can be arbitrarily slow. Keep the camera on one continuous
    // clock through the two knocks and the unhurried choice that follows.
    public float SceneAge {get;private set;}
    public float CloseAge {get;private set;}
    public bool KeyKnocks=>AtKey && line==0;
    public float LightAge=>Stage==Act.Reply && line==0?elapsed:3;
    public bool AtKey=>Stage==Act.Key;
    public bool WaitingForWind=>AtKey && line==3;
    public bool KeyAnswered=>AtKey && line==4;
    public bool AtKeyChoice=>AtKey && line==2;
    public bool BeginKey(TideMoment moment){
        if(Stage!=Act.Wander || moment==null || moment.Id!=TideMoment.Bubbles ||
            !moment.Released || moment.Rise<.28f || story.KeyReply!=RainStory.Manner.Unknown ||
            story.Free(moment.Id) || !story.CanDive(moment.Id))return false;
        Begin(Act.Key);
        return true;
    }
    public int VisitIsland {get;private set;}=-1;
    public bool Visiting=>Stage==Act.Visit;
    public bool AtWindow=>Stage==Act.Window;
    public bool WindowChoice=>AtWindow && line!=1;
    public bool WindowStart=>AtWindow && line==0;
    public bool Outside {get;private set;}
    public bool TurnFromOutside {get;private set;}
    public float TurnAge {get;private set;}
    public bool OpenWindow(int island){
        if(Stage!=Act.Wander || !story.Free(island))return false;
        VisitIsland=island;Outside=TurnFromOutside=false;TurnAge=0;
        Begin(Act.Window);
        return true;
    }
    bool HasWindow=>story.Windows.Last>=0;
    public bool WindowAtBell=>Stage==Act.Confess && HasWindow && line==2;
    int LastConfession=>RainLines.Confession.Length-1+(HasWindow?1:0);
    public bool Visit(int island){
        if(Stage!=Act.Wander || !story.Free(island))return false;
        VisitIsland=island;VisitTime=0;Begin(Act.Visit);return true;
    }
    public bool Homecoming=>Stage==Act.Home || Stage==Act.Wait || Stage==Act.Reply;
    public bool LetterKnocks=>Stage==Act.Letter && line==4;
    public bool AtLetter=>Stage==Act.Letter && line>=3 && line<=6;
    public bool Inscribed=>AtLetter && line>=5;
    public float InkAge=>Writing?brush.Ink:line==5?elapsed:Inscribed?3:0;
    public bool Bloom=>Stage==Act.Letter && line==7;
    public bool WindowAtHome=>Stage==Act.Reply && HasWindow && line==3;
    public bool Threshold=>Stage==Act.Letter || Stage==Act.Home || Stage==Act.Wait || WindowAtHome;
    public bool AtKnocker=>Stage==Act.Wait || (Stage==Act.Home || Stage==Act.Letter) && line==1;
    public float ReadDelay=>Writing?RainBrush.Settle:AtWindow?(line==1?.77f:.41f):LetterKnocks?1.34f:
        Stage==Act.Letter && line==5?1.18f:AtKey?.4f:.33f;
    public bool Open=>Stage==Act.Listen || Stage==Act.Choice || story.Healed;
    public bool Performing=>Stage==Act.Skyfall;
    public bool Encore {get;private set;}
    public float Skip {get;private set;}
    bool skipReady;
    public bool Replay(){
        if(!story.Healed || Stage!=Act.Wander)return false;
        Begin(Act.Skyfall);Encore=true;RainTime=0;Skip=0;Pull=1;
        Toll=GivingVoice=Delivered=false;
        return true;
    }
    public void HoldSkip(bool held,float dt){
        if(!Performing)return;
        // The player may still be holding the lift key when answering.
        if(!held)skipReady=true;
        if(skipReady)Skip=Mathf.MoveTowards(Skip,held?1:0,dt*(held?.85f:3));
    }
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
                case Act.Window:return line!=1?"风":Outside?"窗外":"窗里";
                case Act.Key:return line==0?"落英海":line==3?"我":"风";
                case Act.Visit:return line==1?"风":"我";
                case Act.Home:return "我";
                case Act.Wait:return "门的那一边";
                case Act.Reply:return line==0?"屋里的人":line==1?"我":line==2?"风":"雨后";
                case Act.Letter:return line==3?"信纸":line>=4&&line<=6?"我":"风";
                case Act.Confess:return "风";
                case Act.Rain:return line==0?"我":line==1?"风":"雨后";
                case Act.Choice:return "风";
                default:return "门的那一边";
            }
        }
    }
    public string Words{
        get{
            switch(Stage){
                case Act.Window:
                    var page=RainWindows.At(VisitIsland);
                    if(line==0)return page.question;
                    if(line==1)return Outside?page.outside:page.inside;
                    return Outside?page.outdoorReply:page.indoorReply;
                case Act.Key:
                    if(line==0)return elapsed<.92f?"叩。":story.Lamp==RainStory.Manner.Listen?
                        "叩。　　　叩。\n像灯下那两串脚步，忽然都停了。风也不动了。":
                        story.Lamp==RainStory.Manner.Bell?"叩。　　　叩。\n一道光从钥匙上闪过。风缩起了翅膀，像灯下那两团影子。":
                        "叩。　　　叩。\n钥匙碰了两下。风的翅膀停住了。";
                    if(line==1)return "雾杉岛上住过一个怕雷的孩子。她敲两下门，我就碰一下门环。搬家前那晚，第一下我听成了雨。第二下……我听见了。";
                    if(line==2)return "我想，万一又是雨呢？等她再敲一下，我就回答。\n可她也在等第三声。";
                    if(line==3)return "我摊开手。风落在我掌心，轻轻抬起一只翅膀。";
                    return RainLines.KeyReplyLine(story.KeyReply);
                case Act.Letter:
                    if(line==1 && story.KeyReply!=RainStory.Manner.Unknown)
                        return "车开走的时候，我才发现，门槛上有两道很深的印子。她把椅子拖来，坐在这里等了一夜。";
                    if(Writing && !brush.Done)return brush.Ready?"只剩最后一横了。门里还有人在等。":"墨往笔尖上聚。风替我把纸按住了。";
                    return RainLines.Letter[line];
                case Act.Confess:return line==0?RainLines.AtBell(story.FirstLight):
                    line==1?RainLines.BellPromise(story):WindowAtBell?story.Windows.AtBell():
                    story.HasFootsteps?"我把绳子系得这么紧，想把她留在昨天。你看，绳上全是你走过的路。这一次，让我先走，好吗？":RainLines.Confession[2];
                case Act.Visit:return line==0?RainLines.ReturnSight[VisitIsland]:
                    line==1?RainLines.ReturnVoice(VisitIsland,story):RainLines.ReturnRain[VisitIsland];
                case Act.Home:return line==0?"门环还在。这一次，换我敲门。":"咚。";
                case Act.Wait:return "咚。　　　咚。";
                case Act.Reply:
                    if(line==0)return "咚。　　我在。";
                    if(line==1)return RainLines.OnTheMat(story.FirstLight);
                    if(line==2)return story.Ending==1?
                        "原来有一天，我也可以站在外面，安心等她来开门。":
                        "上一次，是我们两个人回答她。这一次，她一个人，就把我们两个都接住了。";
                    if(line==3 && HasWindow)return RainWindows.At(story.Windows.Last%7).home;
                    return RainLines.After;
                case Act.Listen:return elapsed<.97f?"咚。":"咚。　　　咚。";
                case Act.Choice:return story.Flock==RainStory.Manner.Listen?
                    "小雀唱完的时候，那群乌鸦还给它留了一个空拍。你听，这一拍还在。把铃借给我，好吗？":
                    story.Flock==RainStory.Manner.Bell?"你替小雀拨开鸦群，留出了第三声。现在，能把铃借给我吗？":
                    "她敲了两下。这次，我听见了。你愿意把铃借给我吗？";
                case Act.Rain:
                    if(line==3 && !story.Clear)return "初雨先落在你唤醒的岛上。等七片海都亮起，我们就到旧门那儿见。";
                    return line==3?(story.Keeper==RainStory.Manner.Listen?"刚才捂住钟声的手，正替一扇小窗挡雨。我们回雾杉岛看看吧。":
                    story.Keeper==RainStory.Manner.Bell?"最后一片墨翼落在门前，成了一只湿漉漉的纸船。我们回雾杉岛看看吧。":
                    "风落在门环上。雾杉岛那把椅子，现在还在门边吗？"):(story.Ending==1?RainLines.Alone:RainLines.Together)[line];
                default:return null;
            }
        }
    }
    internal string KeeperReply=>story.HasFootsteps?"把脚步交给风":"陪风解开红绳";
    internal bool AtKeeper=>Stage==Act.Confess && line==LastConfession && !story.CalmBell;
    public string Prompt=>AtKeeper?"E   "+KeeperReply+"        F   挑战缚钟者":AtWindow?(WindowStart?"E   听窗里    F   听窗外":line==1?"E   听听风":"E   收起小窗    F   听另一面"):
        AtKey?
        (line==0 && elapsed<1.65f?"听一听":line==2?"E   轻轻摇一下铃        F   摊开手，等风回应":
        line==3?"等一等":line==4?"E   陪他游一会儿":"E   听风说下去"):
        Visiting?(line==0?"E   听听风":line==1 && story.Healed?"E   听雨":"E   回到风里"):
        Stage==Act.Home?(line==0?"E   敲一下门":"E   再敲一下"):
        Stage==Act.Wait?"听一听":Stage==Act.Reply && line==(HasWindow?4:3)?"E   回到风里":Stage==Act.Choice?"E   把铃交给风         F   陪他一起回答":
        Stage==Act.Listen?"听一听":LetterKnocks && elapsed<ReadDelay?"听一听":
        LetterKnocks?"E   回答门里的孩子    F   亲手写下最后一横":
        Writing && !brush.Done?"E   请风收笔":
        Stage==Act.Confess && line==LastConfession?"E   握住红绳":Stage==Act.Rain && line==3?"E   回到风里":"E   继续";

    void Begin(Act stage){
        if(stage!=Act.Choice){SceneAge=0;CloseAge=0;}
        Stage=stage;line=0;elapsed=0;skipReady=false;
        inkReplay=false;brush=default;
    }
    public bool Enter(bool delivered,bool atDoor,bool atBell){
        if(!story.Awake || Stage!=Act.Wander)return false;
        if(story.Healed){
            if(!story.Clear || !atDoor || story.HomeAnswered)return false;
            Begin(Act.Home);return true;
        }
        if(!delivered && atDoor)Begin(Act.Letter);
        else if(delivered && atBell)Begin(Act.Confess);
        else return false;
        return true;
    }
    public void Cancel(){
        if(Performing || Stage==Act.Rain)RainTime=30;
        Encore=false;Skip=0;
        Begin(Act.Wander);Pull=story.Healed?1:0;Holding=false;GripOffset=Vector3.zero;
    }
    public void Tick(float dt,Vector3 p,bool e,bool f,float inkStep=0){
        Toll=GivingVoice=Delivered=false;
        float previous=elapsed;
        elapsed+=dt;
        if(Talking)SceneAge+=dt;
        if(Visiting && line>0)VisitTime+=dt;
        if(Writing)brush.Clock(dt);
        if(Stage==Act.Confess && line>0)CloseAge+=dt;
        if(story.Healed)RainTime+=dt;
        if(AtWindow){
            TurnAge+=dt;
            if(elapsed<ReadDelay || e==f)return;
            if(line==1){
                if(!e)return;
                story.Windows.Record(VisitIsland,Outside);
                line=2;
            }else if(line==2 && e){
                Begin(Act.Wander);
            }else{
                TurnFromOutside=Outside;
                Outside=line==0?f:!Outside;
                line=1;TurnAge=0;Toll=true;
            }
            elapsed=0;
            return;
        }
        if(Performing){
            if(elapsed>=RainFinale.Duration || Skip>=1){
                RainTime=30;Skip=0;
                Begin(Encore?Act.Wander:Act.Rain);
                Encore=false;
            }
            return;
        }
        if(AtKey){
            if(line==0){
                Toll=elapsed>=.92f && previous<.92f;
                if(elapsed<1.65f)return;
            }
            if(line==3){
                if(elapsed>=2.15f && story.AnswerKey(true)){line=4;elapsed=0;Toll=true;}
                return;
            }
            if(elapsed<ReadDelay || e==f)return;
            if(line==2){
                if(e && !story.AnswerKey(false))return;
                line=f?3:4;Toll=e;
            }else if(e){
                if(line==4)Begin(Act.Wander);
                else line++;
            }else return;
            elapsed=0;
            return;
        }
        if(Stage==Act.Lift){
            // Step onto the inset before raising it. A previous visit to
            // the upper gallery cannot start this sequence in midair.
            Vector3 delta=p-Start(p);
            if(delta.sqrMagnitude>36*36){Cancel();return;}
            var offset=new Vector3(delta.x,0,delta.z);
            bool onPlate=FlightRules.OnPlate(offset);
            if(Holding && (!onPlate || delta.y< -.1f))Holding=false;
            if(!Holding && onPlate && Mathf.Abs(delta.y)<=.14f){
                Holding=true;Toll=true;
            }
            float fraction=Holding?Mathf.InverseLerp(0,10.5f,delta.y):0;
            GripOffset=Vector3.MoveTowards(GripOffset,Holding?offset:Vector3.zero,dt*22);
            Pull=Mathf.MoveTowards(Pull,fraction,dt*2);
            if(Holding && delta.y>=10.489f && Pull>=.998f){
                Pull=1;Begin(Act.Listen);Toll=true;
            }
            return;
        }
        if(Stage==Act.Wait){
            if(elapsed>=1.35f){Begin(Act.Reply);Toll=true;}
            return;
        }
        if(Stage==Act.Listen){
            Toll=elapsed>=.97f && previous<.97f;
            if(elapsed>=2.21f)Begin(Act.Choice);
            return;
        }
        if(LetterKnocks && elapsed>=.84f && previous<.84f){
            Toll=true;return;
        }
        if(elapsed<ReadDelay)return;
        if(LetterKnocks){
            if(e==f)return;
            if(f)brush.Begin();
            e=true;
        }
        if(Writing){
            if(!brush.Done){
                if(brush.Sweep(inkStep,e))Toll=true;
                return;
            }
            if(brush.Dry<.46f)return;
        }
        if(Stage==Act.Choice && e!=f){
            if(story.Answer(f)){
                Begin(Act.Skyfall);RainTime=0;Skip=0;Encore=false;Toll=true;GivingVoice=true;
            }
            return;
        }
        if(AtKeeper){
            if(e==f)return;
            if(e)story.SootheBell(RainStory.Manner.Listen);
            Begin(Act.Lift);
            return;
        }
        if(!e)return;
        elapsed=0;
        if(Visiting){
            if(++line==(story.Healed?3:2))Begin(Act.Wander);
        }else if(Stage==Act.Home){
            Toll=true;
            if(++line==2)Begin(Act.Wait);
        }else if(Stage==Act.Reply){
            if(++line==(HasWindow?5:4)){story.FinishHome();Begin(Act.Wander);}
        }else if(Stage==Act.Letter){
            line++;
            Toll=LetterKnocks || line==5;
            if(line==RainLines.Letter.Length){Delivered=!inkReplay;Begin(Act.Wander);}
        }else if(Stage==Act.Confess){
            if(++line>LastConfession)Begin(Act.Lift);
        }else if(Stage==Act.Rain && ++line>3)Begin(Act.Wander);
    }
}
