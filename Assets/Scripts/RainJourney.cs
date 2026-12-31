using UnityEngine;

public sealed partial class IslandGame {
    RainStory rain;
    RainRitual ritual;
    RainBell rainBell;
    RainSound rainSound;
    int pinned=-1,lastSea=-1;
    float rainAge,traceTime,foundTime;
    // A garden detour has its own J toggle. Cancelling it or surfacing
    // restores the previous story guide, including the player's off state.
    bool storyCompass,gardenCompass,offered;
    bool compass {
        get=>deep.Charting?gardenCompass:storyCompass;
        set{if(deep.Charting)gardenCompass=value;else storyCompass=value;}
    }
    int reread=-1;
    void BeginRain(){
        rain=new RainStory(true);
        ritual=new RainRitual(rain);
        rainBell=new RainBell();
        lastSea=PlayerPrefs.GetInt("isle.rain.last",-1);
        if(!rain.Free(lastSea))lastSea=-1;
    }
    bool traceReturn;
    float invitation=-1,answerIn=-1,answerAge=10;
    void ListenForFeng(float dt){
        if(dt<=0 || !OnHealedShore || ritual.Talking || duel.Active)return;
        answerAge+=dt;
        if(answerIn>0 && (answerIn-=dt)<=0){
            answerAge=0;
            bell.PlayOneShot(chime,.16f);
            self.Cue(SpiritGestures.Gesture.Listen);
        }
        if(invitation<=0 || Surfacing || traceReturn || HomePending || hidden ||
            narrator.Caption!=null || !NearGround || travelSpeed>.52f || AtOldDoor)return;
        invitation-=dt;
        if(invitation>0)return;
        // Once per arrival. Never turn on navigation or auto-start a visit.
        if(rest){
            self.Cue(SpiritGestures.Gesture.Listen);
            narrator.Listen(rain.KeyReply==RainStory.Manner.Unknown?
                WindLines.AskToSit:WindLines.SitTogether);
        }else{
            narrator.Listen(RainLines.Invite[current]);
            Say("按 Tab 打开手记   ·   K 开启"+RainLines.ReturnTitles[current]);
        }
    }
    bool OnHealedShore=>!aloft && !deep.Active && kin!=null && current>=0 &&
        current==kin.Island && rain.Free(current) && transfer<0;
    bool NearReturn=>OnHealedShore && !Surfacing && !(AtOldDoor && (HomePending || !narrator.LetterComplete)) &&
        !CanAnswerDoor && !CanTakeName() && (kin.Heart-p).sqrMagnitude<20.25f;
    bool NearWindow=>OnHealedShore && !rest && !AtOldDoor && !NearReturn && !CanCallWind &&
        !CanAnswerDoor && !CanTakeName() && !ride.Active && !duel.Active && passage.Cover<.01f &&
        (!Surfacing || flareAge>=2.4f) && (Spring(current)-p).sqrMagnitude<64 &&
        kin.Nearest(rain,p,4.25f)<0;
    bool HomePending=>rain.FullRain && !rain.HomeAnswered;
    bool WantsFinale=>rain.Awake && !rain.Healed && (aloft || !rain.LocalGoal(current));
    bool HeadingToBell=>WantsFinale && narrator.LetterComplete;
    bool AtOldDoor=>OnFirstShore && (p-meadow.stories.spots[0]).sqrMagnitude<64;
    bool ApproachDoor=>current==0 && !deep.Active && swimming && rain.Awake &&
        (HomePending || !narrator.LetterComplete) && (p-meadow.stories.spots[0]).sqrMagnitude<64;
    bool ByRainBell=>aloft && !InStorm && !ride.Active && RainRitual.AtBell(p);
    int Selected()=>rain.Aim(current);
    Vector3 Spring(int index,bool inlet=false){
        if(index==HiddenCove.Index)return HiddenCove.Center;
        float best=float.MaxValue;
        Vector3 spot=default;
        foreach(var lake in meadow.pools.all){
            if(lake.shallow || lake.isle!=index)continue;
            // Select the same basin for the ribbons, window and dive guide.
            // Only after choosing it, offset the entry to avoid the bridge.
            var q=lake.At(0,0);
            float d=(q-p).sqrMagnitude;
            if(d>=best)continue;
            best=d;
            spot=inlet?DeepSea.Inlet(lake):q;
        }
        return spot;
    }
    string Objective(){
        if(InStorm)return "墨风暴  "+stormStep+"/3    ·    空格升高，Shift 降低，Q 冲刺";
        if(FindingResident)return ResidentHint();
        if(MailRun)return MailTask();
        if(WildWalk){
            var walk=meadow.wild.circuit;
            if(walk.Single)return "林间指引    ·    "+walk.Next.Name+"    ·    Tab 管理路线";
            return "漫游  "+(walk.Stage+1)+" / "+WildCircuit.Legs+"    ·    "+
                (walk.Stage==WildCircuit.Legs-1?"回到":"前往")+walk.Next.Name+"    ·    Tab 管理路线";
        }
        if(GuidedSide)return "支线    ·    寻找"+BreezeTrial.Target(current,optional)+"    ·    Tab + L 换一处";
        if(traceReturn && OnHealedShore)return "雨后回访    ·    "+RainLines.ReturnTitles[current]+"    ·    Tab + K 取消";
        if(ritual.AtKey)return "落英海    ·    "+ritual.Prompt;
        if(ritual.Raising && !duel.Active)return "走上中央的升降台，按住空格提绳";
        if(duel.Active)return duel.Title+"    ·    "+(duel.Guardian?"净化守护者":"净化附身的墨");
        if(deep.Charting && !PauseWay){
            var course=deep.Course;
            string name=deep.GardenName(deep.ChartTarget);
            if(!course.Ready)return name+"    ·    先游到开阔水域";
            if(course.Distance<5.2f)return "已到"+name+"    ·    按 E 摇铃";
            return "海庭    ·    "+name+"    ·    到达后按 E 摇铃";
        }
        if(deep.Active && rain.Free(deep.Isle))return "按 R 浮出水面，看看岸上";
        if(aloft && HomePending)return "尾声   ·   按 R 回雾杉岛，再敲一次门";
        if(!deep.Active && !aloft && pinned>=0 && pinned!=current && rain.Open(pinned))
            return "按 C 随风去"+NameOf(pinned)+"，取消选岛可恢复主线指引";
        if(HomePending)return current==0?"尾声   ·   沿光路走近雾杉旧门":"尾声   ·   回雾杉旧门，试着敲两下";
        if(Seeking)return CacheTask();
        if(rain.FullRain)return RainLines.After;
        if(WantsFinale && !deep.Active){
            if(!narrator.LetterComplete)return aloft?"按 R 下云，去雾杉岛的旧门":current!=0?"按 C 随风回到雾杉旧门":"跟着金光，回应旧门里的孩子";
            return aloft?"按 E 靠近红绳":"按 C 随风前往雨钟";
        }
        if(deep.Active && rain.Chord(deep.Isle,true)!=7)return WindQuest(deep.Isle,true);
        if(deep.Active)return rain.Free(deep.Isle)?"按 R 浮出水面，看看岸上":"找到"+TideMoment.Titles[deep.Isle]+"，听听黑雨留住了什么";
        if(aloft)return "按 R 回岛，沿逆雨寻找深潭";
        if(!rain.LocalGoal(current) && rain.Wander)return "Tab 任选下一座岛    ·    C 随风去"+NameOf(Selected())+(rain.Healed?"    ·    七海全净后回旧门":"");
        return ShoreObjective();
    }
    bool Destination(out Vector3 q,out string name)=>Destination(out q,out name,out _);
    bool Destination(out Vector3 q,out string name,out bool witness){
        witness=false;
        q=default;name=null;
        if(ritual.AtKey || duel.Active || ritual.Performing)return false;
        if(InStorm){q=BellStorm.Gate(p,stormStep);name="风弦 "+(stormStep+1);return true;}
        if(FindingResident){
            q=villagers.GuidePoint+Vector3.up;
            name=IslandFolk.Roles[current]+" · "+IslandFolk.Names[current];
            return true;
        }
        if(MailRun){
            if(rimMail.ForDeck){
                q=meadow.wild.ports.docks[rimMail.Target].Aim(p);
                name="候风舟 · "+SkyPorts.Name(rimMail.Target);
                return true;
            }
            var rim=meadow.chart.rim[rimMail.Target];
            q=RimLetters.Aim(rim,p);
            name=RimSurface.Names[rim.index];
            return true;
        }
        if(deep.Charting && !PauseWay){
            q=deep.GardenPin(deep.ChartTarget);name=deep.GardenName(deep.ChartTarget);
            return true;
        }
        if(WildWalk){
            var walk=meadow.wild.circuit;
            q=walk.Goal;name=walk.Next.Name;return true;
        }
        if(GuidedSide){witness=true;q=kin.Sites[optional]+Vector3.up*1.16f;name=BreezeTrial.Target(current,optional);return true;}
        if(traceReturn && OnHealedShore){
            q=kin.Heart+Vector3.up;name=RainLines.ReturnTitles[current];return true;
        }
        if(ritual.Raising){
            q=ritual.Holding?RainRitual.Knot(p)+ritual.GripOffset:FlightRules.Boarding(p);
            name=ritual.Holding?"提起红绳":"左手结";return true;
        }
        if(!deep.Active && !aloft && pinned>=0 && pinned!=current && rain.Open(pinned)){
            q=pinned==HiddenCove.Index?HiddenCove.Spawn:meadow.chart.Home(pinned);
            name=NameOf(pinned);return true;
        }
        if(HomePending && !deep.Active && !aloft){
            q=meadow.stories.spots[0]+Vector3.up;name="门外的我";return true;
        }
        if(rain.FullRain)return false;
        if(deep.Active){
            if(rain.Free(deep.Isle))return false;
            if(WindAim(deep.Isle,true,out q,out name))return true;
            q=deep.Encounter;name=TideMoment.Titles[deep.Isle];
            return true;
        }
        if(aloft){
            if(!HeadingToBell)return false;
            q=RainRitual.Start(p);name="雨钟";return true;
        }
        if(WantsFinale){
            if(narrator.LetterComplete)return false;
            q=meadow.stories.spots[0]+Vector3.up;name="雾杉旧门";return true;
        }
        int id=Selected();
        if(id==current && WindAim(id,false,out q,out name)){
            witness=id==0 && route.Target(rain,chosenNote)==0;
            return true;
        }
        if(LandAim(out q,out name)){witness=true;return true;}
        if(!rain.CanDive(id)){
            q=id==HiddenCove.Index?HiddenCove.Spawn:meadow.chart.Home(id);
            name=NameOf(id);return true;
        }
        q=Spring(id,inlet:true);name=NameOf(id)+" · 深潭";return true;
    }
    float secondKnock;
    void TideChanged(bool press){
        if(!deep.Active || ritual.AtKey || passage.Returning)return;
        if(deep.Isle==TideMoment.Whale && rain.Free(deep.Isle))deep.WelcomeAnswer();
        if(!press && rain.Chord(deep.Isle,true)==7 && ritual.BeginKey(deep.Story)){
            velocity=Vector3.zero;up=travelSpeed=0;
            bell.PlayOneShot(meadow.stories.DoorKnock,.54f);pulseTime=Time.time;
            self.Cue(SpiritGestures.Gesture.Listen);
            return;
        }
        if(!rain.Observe(deep.Story,press,deep.EchoWindow))return;
        if(deep.Isle==TideMoment.Whale){
            bell.PlayOneShot(meadow.stories.DoorKnock,.37f);
            tideResponse.Duet(deep.Story);
            secondKnock=.65f;
        }
        lastSea=returningLight=deep.Isle;
        AwardTide(lastSea);
        deep.ClearSight(FlightRules.Deep(rain));
        PlayerPrefs.SetInt("isle.rain.last",lastSea);
        PlayerPrefs.Save();
        pinned=-1;
        reread=-1;foundTime=8;rainBell.Release();
        if(!press)Ring();
        narrator.Listen(RainLines.Thread[rain.Count]);
    }
    bool JournalRoute(out int port){
        port=WindPort();
        return !duel.Active && !ritual.Talking && !ritual.Raising && !deep.Active && !aloft &&
            (port>=0 || FlightRules.Free(rain) || FlightRules.BellVisit(rain,narrator.LetterComplete));
    }
    // The journal is a calm notebook toggled with Tab. Reading a page does not
    // teleport the character, collect a souvenir, ring a bell, or advance the narrative.
    bool RainInput(float dt){
        if(journalOpen){
            if(DayKeys())return true;
            if(Input.GetKeyDown(KeyCode.F) && CanLocateResident && !ReadingRim && !ReadingField){
                SeekResident();return true;
            }
            if(Input.GetKeyDown(KeyCode.X) && CanReplayTrial){StartTrial(current,true);return true;}
            if(Input.GetKeyDown(KeyCode.L) && CanGuideSide){GuideSide();return true;}
            if(visitShore.Chapter<0)visitShore.Reset();
            if(Input.GetKeyDown(KeyCode.E)){
                journalKeepsakes=!journalKeepsakes;
                PlayUiTone(.11f,1.2f);
            }
            if(Input.GetKeyDown(KeyCode.J)){
                compass=!compass;
                PlayUiTone(.11f,1.15f);
            }
            if(Input.GetKeyDown(KeyCode.K) && OnHealedShore && !ritual.Talking){
                traceReturn=!traceReturn;
                if(traceReturn){EndMail();compass=true;pinned=optional=-1;}
                PlayUiTone(.12f,1.18f);
            }
            if(Input.GetKeyDown(KeyCode.LeftArrow)){if(ReadingRim)TurnPost(-1);else StepLetterPage(-1);}
            if(Input.GetKeyDown(KeyCode.RightArrow)){if(ReadingRim)TurnPost(1);else StepLetterPage(1);}
            if(RimOpen && Input.GetKeyDown(KeyCode.G)){ChangeMailChart();PlayUiTone(.11f,1.18f);}
            if(ReadingRim && Input.GetKeyDown(KeyCode.Return)){
                FlyToPost(mailFocus,Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift));
                return true;
            }
            if(Input.GetKeyDown(KeyCode.UpArrow))StepShoreTarget(-1);
            if(Input.GetKeyDown(KeyCode.DownArrow))StepShoreTarget(1);
            if(deep.Active && Input.GetKeyDown(KeyCode.G))ChangeSeaChart();
            for(int i=0;i<7;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i))){
                if(!deep.Active || !deep.GardenChart)SelectJournalIsland(i);
                else if(i<DeepSea.GardenCount)TrackGarden(i);
            }
            if(Input.GetKeyDown(KeyCode.C) && JournalRoute(out _)){
                journalOpen=false;uiWantCross=true;
            }
            if(Input.GetKeyDown(KeyCode.R)){
                journalOpen=false;uiWantReturn=true;
            }
            if(ride.Active)FollowRay(dt);
            return true;
        }
        if(Input.GetKeyDown(KeyCode.J))compass=!compass;
        bool e=Input.GetKeyDown(KeyCode.E) || uiClickE;
        bool f=Input.GetKeyDown(KeyCode.F) || uiClickF;
        uiClickE=uiClickF=false;
        // R returns to the surface through the normal passage. A choice
        // already made is retained, an interrupted question will be asked again.
        if(ritual.AtKey && (Input.GetKeyDown(KeyCode.B) || Input.GetKeyDown(KeyCode.R))){
            ritual.Cancel();return false;
        }
        if(ritual.AtWindow && (Input.GetKeyDown(KeyCode.B) || Input.GetKeyDown(KeyCode.R))){
            ritual.Cancel();return !Input.GetKeyDown(KeyCode.R);
        }
        if((ritual.ReadingAgain || ritual.Visiting) && (Input.GetKeyDown(KeyCode.B)||Input.GetKeyDown(KeyCode.R))){
            ritual.Cancel();return !Input.GetKeyDown(KeyCode.R);
        }
        bool talking=ritual.Talking;
        bool wasKeyChoice=ritual.AtKeyChoice;
        bool recalling=ritual.WindowAtBell;
        if(ritual.Raising && (Input.GetKeyDown(KeyCode.R) || !aloft))ritual.Cancel();
        if(ritual.Performing)ritual.HoldSkip(Input.GetKey(KeyCode.Space),dt);
        bool lastReply=ritual.Homecoming;
        ritual.Tick(dt,p,e,f,BrushInput(dt));
        if(!recalling && ritual.WindowAtBell)bell.PlayOneShot(chime,.31f);
        if(lastReply && rain.HomeAnswered){
            Say("风托住了你    ·    M 再按 T 看藏宝图    ·    C 飞往云海");
        }
        if(wasKeyChoice && ritual.WaitingForWind)self.Cue(SpiritGestures.Gesture.CatchLight);
        if(ritual.LetterKnocks && ritual.Toll){
            bell.PlayOneShot(meadow.stories.DoorKnock,.72f);
        }else if(ritual.AtWindow && ritual.Toll){
            bell.PlayOneShot(ritual.Outside?meadow.stories.BronzeVoice:meadow.stories.DoorKnock,.43f);
        }else if(ritual.AtKey && ritual.Toll){
            pulseTime=Time.time;
            if(!ritual.KeyAnswered)bell.PlayOneShot(meadow.stories.DoorKnock,.54f);
            else{
                if(rain.KeyReply==RainStory.Manner.Listen)bell.PlayOneShot(meadow.stories.BronzeVoice,.47f);
                else Ring();
                self.Cue(SpiritGestures.Gesture.Wonder);
            }
        }else if(ritual.Toll){
            rainBell.Pulse();
            if(ritual.Raising){velocity=Vector3.zero;up=travelSpeed=0;}
            if(ritual.GivingVoice)reread=-1;
            if(ritual.Homecoming){
                bool answer=ritual.Stage==RainRitual.Act.Reply;
                bell.PlayOneShot(answer?meadow.stories.BronzeVoice:meadow.stories.DoorKnock,answer?.64f:.88f);
                pulseTime=Time.time;
                if(answer){
                    flareAt=meadow.stories.spots[0]+Vector3.up;
                    flareAge=0;sunrise=false;flareIsle=0;
                    self.Cue(SpiritGestures.Gesture.Wonder);
                }
            }else if(ritual.Stage==RainRitual.Act.Listen){
                bell.PlayOneShot(meadow.stories.DoorKnock,.86f);
                pulseTime=Time.time;
            }else if(ritual.GivingVoice){
                pulseTime=Time.time;
                unchecked{calls++;}
            }else Ring();
        }
        if(ritual.Delivered){
            narrator.FinishAtThreshold();compass=true;Ring();
        }
        if(talking || ritual.Talking){
            if(talking && ritual.Raising && !rain.CalmBell)
                BeginClash(InkDuel.Bell,RainRitual.Start(p));
            if(ritual.Stage==RainRitual.Act.Listen)FaceBell();
            velocity=Vector3.zero;up=travelSpeed=0;
            return true;
        }
        if(ritual.Raising)return Input.GetKeyDown(KeyCode.G);
        if(f && ByRainBell && ritual.Replay()){
            FaceBell();velocity=Vector3.zero;travelSpeed=up=0;
            return true;
        }
        if(WindInput(e) || ShoreInput(dt,e,f))return true;
        if(!e || ride.Active || passage.Cover>.01f)return false;
        if(OpenPost())return true;
        if(ByRainBell && !bellLanding && HeadingToBell && !rain.CalmBell){StartStorm();return true;}
        if(ritual.Enter(narrator.LetterComplete,AtOldDoor,ByRainBell)){
            pinned=-1;
            rest=false;velocity=Vector3.zero;up=travelSpeed=0;
            if(aloft){
                bellLanding=true;
                p=motor.Reset(RainRitual.Start(p)+Vector3.back*4,false);
                grounded=true;FaceBell();
            }
            return true;
        }
        if(NearReturn && !rest && ritual.Visit(current)){
            traceReturn=false;invitation=answerIn=-1;
            up=travelSpeed=0;velocity=Vector3.zero;
            self.Cue(SpiritGestures.Gesture.Listen);
            return true;
        }
        if(NearWindow && ritual.OpenWindow(current)){
            invitation=answerIn=-1;
            up=travelSpeed=0;velocity=Vector3.zero;
            bell.PlayOneShot(chime,.33f);
            self.Cue(SpiritGestures.Gesture.Listen);
            return true;
        }
        if(OnHealedShore && !AtOldDoor && !CanCallWind && !CanTakeName() && answerIn<=0)
            answerIn=rest?1.82f:1.24f;
        if(ByRainBell){
            Ring();rainBell.Pulse();
            if(rain.Healed)narrator.Listen(RainLines.After);
            else if(!rain.Awake)narrator.Listen("红绳上还有没松开的结。看，那一滴滴黑雨，正往海里倒流。");
            else narrator.Listen("等一等。我还欠门里的孩子一声回答。");
            return true;
        }
        return false;
    }
    void FaceBell(){
        var to=RainRitual.Bell(p)+Vector3.up*4-p;
        yaw=face=Mathf.Atan2(to.x,to.z)*Mathf.Rad2Deg;
        pitch=ritual.Stage==RainRitual.Act.Listen?17:-11;
    }
    void RainStep(float dt,int shore){
        if(menu || journalOpen)dt=0;
        if(dt>0){
            rainAge+=dt;foundTime-=dt;traceTime-=dt;
            if(!offered && !visitShore.Active && !duel.Active && rainAge>19 && !rain.Healed && !ritual.Talking &&
                    narrator.Caption==null && !narrator.CanCall && !deep.Active && !aloft){
                offered=true;traceTime=9;
                if(rain.Count==0 && shore==0 && rain.Helped(0)==0)narrator.Listen(RainLines.Thread[0]);
            }
            if(secondKnock>0){
                if(!deep.Active || deep.Isle!=TideMoment.Whale)secondKnock=0;
                else if((secondKnock-=dt)<=0)bell.PlayOneShot(meadow.stories.DoorKnock,.277f);
            }
            if(deep.Active && passage.Cover<.05f)TideChanged(false);
        }
        if(ritual.Performing){
            if(rainSound==null)rainSound=new RainSound(gameObject);
            float t=ritual.PageAge;
            if(dt>0 && rainSound.Cross(RainFinale.Bronze,t))rainBell.Pulse();
        }
        rainSound?.Step(ritual,dt==0,meadow.stories.DoorKnock,meadow.stories.BronzeVoice,chime,rain.Ending,ambientVolume);
        ShoreStep(dt,shore);
        ShowCurrents(dt);
        int bank=ritual.AtWindow?ritual.VisitIsland:shore;
        if(trialStage!=null && trialStage.WaterSet)bank=-1;
        rainBell.Step(p,deep,bank,bank>=0?Spring(bank):default,rain,ritual,dt,meadow.stories.spots[0],study.Showing,
            paired && friend.root.gameObject.activeInHierarchy?(Vector3?)other:null);
    }
    string RainVoice=>!ritual.Talking?null:ritual.Speaker=="风"?ritual.Words:"";
    string RainPrompt(){
        if(!deep.Active && !aloft && !swimming && !sailing && rimMail!=null){
            int post=RimLetters.InReach(meadow.chart,p);
            if(post>=0)return "E   "+(rimMail.Read(post)?"重读":"拆信")+"   ·   "+RimLetters.Titles[post];
        }
        if(ritual.Raising)return ritual.Holding?"按住空格    升台提绳     Shift    降台":"绕到绳结前，踏上七瓣升台";
        if(ride.Active)return null;
        if(HomePending && aloft)return "R   回雾杉岛，去旧门前敲两下";
        if(FindingResident)return NearWindow?"E   听小窗 · "+RainWindows.At(current).title:null;
        if(ApproachDoor)return HomePending?"飞到旧门前    ·    E 试着敲门":"飞到旧门前    ·    E 展开信件";
        if(HomePending && AtOldDoor)return "E   试着敲门";
        if(!rest && NearReturn)return "E   "+RainLines.ReturnTitles[current];
        if(ResonancePrompt(out string nearby))return nearby;
        if(visitShore.Site>=0){
            if(current==0 && visitShore.Site==BreezeTrial.Site(0) && rain.Chord(0)!=7)
                return "垂铃风车    ·    先点亮三铃  "+rain.Notes(0)+" / 3";
            if(visitShore.Site==BreezeTrial.Site(current))return "E   "+BreezeTrial.Name(current);
            return visitShore.Site==ShoreVisit.Heart(current)?visitShore.Prompt:"支线  ·  "+visitShore.Prompt;
        }
        if(NearWindow){
            int port=WindPort();
            return "E   听小窗 · "+RainWindows.At(current).title+
                (port>=0?"     C   去"+NameOf(port):FlightRules.BellVisit(rain,narrator.LetterComplete)?"     C   前往雨钟":"");
        }
        if(!deep.Active && !aloft && WindPort()>=0 && (rain.Count>0 || pinned>=0) && !Surfacing)
            return "C    随风去"+NameOf(WindPort());
        if(!deep.Active && !aloft && HeadingToBell)
            return "C   随风前往雨钟";
        if(rain.Awake && !narrator.LetterComplete && AtOldDoor)return "E   在旧门前展开信";
        if(ByRainBell)return rain.Healed?"E   听雨     F   重看第一场雨":HeadingToBell?"E   接近红绳":"E   听一听雨钟";
        return null;
    }
}
