using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class IslandGame {
    readonly ShoreVisit visitShore=new ShoreVisit();
    readonly WalkRoute footpath=new WalkRoute();
    ShoreKin kin;
    WindMotes motes;
    int landTarget=-1,arrival=-1,returningLight=-1,flareIsle=-1,transfer=-1;
    float firstWords,reminder,borderDelay,flareAge=-1,crossingAge,windClock;
    Vector3 flareAt;
    bool sunrise;
    bool Surfacing=>sunrise && flareAge>=0 && flareAge<5.9f;
    float Breath=>Surfacing?Sin(PI*flareAge/5.9f):0;
    // A brief local break in the clouds, even if the village is asleep.
    // Neither the world clock nor the day of a visiting friend changes.
    float Sunbreak=>!Surfacing || deep.Active || aloft || current!=flareIsle?0:
        SmoothStep(0,1,InverseLerp(.18f,1.56f,flareAge))*SmoothStep(0,1,InverseLerp(5.84f,3.5f,flareAge));
    float dawnAngle,dawnPitch,dawnView;
    bool dawnReleased;
    float DawnView(float dt){
        if(!Surfacing || deep.Active || aloft || current!=flareIsle || transfer>=0 || duel.Active ||
            trial!=null || study.Showing || Visiting || ritual.Talking || landscaping)return dawnView=0;
        dawnReleased|=travelSpeed>1.35f || Abs(up)>1 || Abs(DeltaAngle(dawnAngle,yaw))>5 ||
            Abs(pitch-dawnPitch)>5 || Abs(Input.mouseScrollDelta.y)>.001f || (flareAt-p).sqrMagnitude>9;
        dawnView=MoveTowards(dawnView,dawnReleased?0:Sunbreak,dt*(dawnReleased?2.2f:1));
        return dawnView;
    }

    void StartShores(){
        kin=new ShoreKin();motes=new WindMotes();
        compass=!rain.HomeAnswered;
    }
    void ShellOfMist(){
        if(borderDelay>0)return;
        borderDelay=3;
        string message=rain.Count==0?"先留在雾杉岛吧。还有声音没被听见。":
            "风还过不去。先把"+NameOf(rain.Frontier)+"的雨送回去。";
        Say("风    "+message);narrator.Listen(message);
    }
    void RespectCoast(Vector3 prior){
        if(ShoreVisit.Allowed(rain,meadow.chart,p))return;
        // Keep falling or landing possible even at the edge of a sealed shore.
        var next=p;
        if(next.y>FlightRules.CoastLimit){next.y=FlightRules.CoastLimit;up=Min(up,0);}
        if(!ShoreVisit.Allowed(rain,meadow.chart,next)){
            next.x=prior.x;next.z=prior.z;velocity=Vector3.zero;
        }
        p=motor.Reset(next,false);
        ShellOfMist();
    }
    int WindPort(){
        if(aloft || deep.Active)return -1;
        if(pinned>=0 && pinned!=current && rain.Open(pinned))return pinned;
        if(HomePending || WantsFinale)return current!=0 && !HeadingToBell?0:-1;
        return rain.LocalGoal(current) || rain.Clear?-1:rain.Frontier;
    }
    bool CrossInput(float dt,bool forced=false){
        if(transfer>=0){
            float before=crossingAge;
            crossingAge+=dt;
            if(before<.89f && crossingAge>=.89f){
                int to=transfer;
                Return(to);transfer=to;
                pinned=-1;foundTime=0;compass=true;opening=0;
                Ring();
            }
            if(crossingAge>=1.88f){transfer=-1;crossingAge=0;}
            return true;
        }
        bool pressC=Input.GetKeyDown(KeyCode.C) || forced;
        if(!pressC || ritual.Talking || ritual.Raising || aloft)return false;
        if(deep.Active){
            Say("按 R 回到潭口，风在岸上等你");return true;
        }
        int target=WindPort();
        if(target>=0 && rain.Open(target)){
            if(Surfacing && flareAge<2.4f){Say("听，整座岛都醒了");return true;}
            transfer=target;crossingAge=0;visitShore.Reset();
            velocity=Vector3.zero;up=travelSpeed=0;
            self.Cue(SpiritGestures.Gesture.DriftLeaf);
            Ring();return true;
        }
        if(FlightRules.Free(rain) || FlightRules.BellVisit(rain,narrator.LetterComplete))return false;
        if(WantsFinale){Say("先沿光路回到雾杉岛的旧门");return true;}
        if(rain.Wander){Say("Tab 选择海岛    ·    C 随风出发");return true;}
        ShellOfMist();
        return true;
    }
    void DrawCross(float w,float h){
        float a=SmoothStep(0,1,Min(crossingAge/.78f,(1.88f-crossingAge)/.84f));
        GUI.DrawTexture(new Rect(0,0,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,
            new Color(.052f,.176f,.228f,a),0,0);
        if(a<.2f)return;
        for(int i=0;i<94;i++){
            float f=Repeat(crossingAge*.73f+i*.618f,1);
            float y=h*.5f+Sin(f*8-crossingAge)*h*.098f+Cos(i*5)*h*.031f;
            GlowDot(f*w,y,1.2f+1.1f*Sin(i*4),new Color(.97f,.89f,.58f,a*Sin(f*PI)));
        }
        Label(new Rect(w*.5f-284,h*.5f-132,568,49),NameOf(transfer)+"    ·    "+DeepSea.Themes[transfer],24,a);
    }
    bool ShoreInput(float dt,bool pressed,bool alternate){
        if(kin.Island<0 || kin.Island!=current || deep.Active || aloft || ride.Active ||
            passage.Cover>.01f || ritual.Talking){visitShore.Reset();return false;}
        var v=visitShore;
        int id=kin.Nearest(rain,p,4.25f);
        if(!v.Active && !rest && !swimming && NearReturn && alternate && !pressed){
            id=ShoreVisit.Heart(current);
            traceReturn=false;
            v.Step(id,true,false,false,0,current,p-kin.Heart);
            AnswerWitness(id);
            return true;
        }
        if(!v.Active && (NearWindow || NearReturn || AtOldDoor && (HomePending ||
            rain.Awake && !narrator.LetterComplete || CanAnswerDoor) || CanTakeName()))id=-1;
        if(v.Active && v.Site>=0){
            if(v.Drawing){
                if((p-kin.Sites[v.Site]).sqrMagnitude>16*16){
                    v.Reset();Say("风留在原地了    ·    回去按 E 再试");return pressed;
                }
                id=v.Site;
            }else if((p-kin.Sites[v.Site]).sqrMagnitude<=4.6f*4.6f)id=v.Site;
        }
        if(id<0){v.Reset();return false;}
        if(id==ShoreVisit.Heart(current) && !rain.StageReady(current)){
            v.Reset();
            if(pressed){compass=true;Say(ShoreObjective());}
            return pressed;
        }
        if(id==BreezeTrial.Site(current)){
            v.Reset();
            v.Step(id,false,false,false,0,current);
            if(pressed)StartTrial(current,false);
            return pressed;
        }
        var offset=p-kin.Sites[id];
        bool wasReply=v.Site==id && v.Reply;
        if(v.Choosing && id==v.Site){
            if(pressed!=alternate)BeginClash(current,kin.Sites[id],alternate?2:1);
            return pressed || alternate;
        }
        if(!v.Active && id==ShoreVisit.Heart(current) && alternate && !pressed){
            if(current==0)v.OfferLight();
            else BeginClash(current,kin.Sites[id]);
            return true;
        }
        bool still=travelSpeed<.51f && Abs(up)<2;
        var look=Quaternion.Euler(0,yaw,0)*Vector3.forward;
        bool turned=Vector3.Dot(look,new Vector3(offset.x,0,offset.z).normalized)>.35f;
        bool done=v.Step(id,pressed,Input.GetKey(KeyCode.E),still,dt,current,offset,turned);
        if(v.Active && v.Chapter>=0)landTarget=id;
        if(v.Pulse || (!wasReply && v.Reply && v.Chapter<0)){
            AnswerWitness(id);
            bell.PlayOneShot(meadow.stories.DoorKnock,.64f);pulseTime=Time.time;
        }
        if(pressed && !done && v.Active){
            self.Cue(id%3==0?SpiritGestures.Gesture.Listen:id%3==1?SpiritGestures.Gesture.CatchLight:SpiritGestures.Gesture.Bow);
            if(id%3==2 && v.Chapter<0 && !wasReply)Ring();
        }
        if(done){
            if(v.Drawing && rain.Free(current)){
                bool added=rain.RecordReturn(current,v.Trace);
                AnswerWitness(id);Ring();
                Say(added?"风把这段脚步留在了手记里":"风又陪你走了一遍");
                v.Reset();landTarget=-1;
            }else GrantShore(current,id,v.Light,v.Drawing,v.Drawing?v.Trace:null);
            return true;
        }
        return pressed;
    }
    void GrantShore(int island,int id,int light,bool quietVictory,WindTrace stroke=null){
        var manner=quietVictory?RainStory.Manner.Listen:RainStory.Manner.Bell;
        bool main=id==ShoreVisit.Heart(island);
        if(!rain.Help(island,id,light,main?manner:RainStory.Manner.Unknown,stroke))return;
        if(id!=BreezeTrial.Site(island))AnswerWitness(id);
        flareAt=kin.Sites[id];flareAge=0;flareIsle=island;sunrise=false;
        Ring();unchecked{calls++;}
        self.Cue(SpiritGestures.Gesture.Wonder);
        string label=BreezeTrial.Target(island,id);
        Say(label+"    ·    "+(main?"潭口已开，沿光路下潜":"支线相遇  "+rain.Extras(island)+" / 8"));
        string line=stroke!=null && !stroke.Assisted?WindTrace.Reply(island,light):quietVictory?RainGuard.Soothed(island):
            id==BreezeTrial.Site(island)?BreezeTrial.ReplyFor(island):ShoreVoice.Heard(island,id,light);
        if(main)AwardShore(island);
        else if(rain.Free(island) && rain.Extras(island)==1)Say(IslandFolk.Names[island]+"的回晴礼    ·    到村民小铺按 J 兑换");
        narrator.Listen(line);
        firstWords=-1;reminder=rain.CanDive(island)?6.7f:24;
        visitShore.Reset();landTarget=optional=-1;
    }
    void PickLight(int i){
        landTarget=rain.LocalGoal(i)?rain.NextMain(i):-1;
    }
    // C takes the player across open water. Never draw a walkable-looking
    // trail out into the sea, or past a witness waiting for a response.
    bool LocalTrail=>transfer<0 && (FindingResident || visitShore.Site<0 ||
        !visitShore.Active && visitShore.Site!=landTarget && visitShore.Site!=optional) &&
        (aloft || deep.Active || FindingResident || WildWalk || GuidedSide || (traceReturn && OnHealedShore) || WindPort()<0);
    bool LandAim(out Vector3 point,out string name){
        point=default;name=null;
        if(landTarget<0 || !rain.LocalGoal(kin.Island) || kin.Island<0)return false;
        point=kin.Sites[landTarget]+Vector3.up*1.18f;
        name=BreezeTrial.Target(kin.Island,landTarget);
        return true;
    }
    string ShoreObjective(){
        int i=Selected();
        if(i<0)return null;
        if(current!=i)return rain.Count>0?"按 C 随风去"+NameOf(i):"沿着金光，回到雾杉岛";
        if(rain.CanDive(i))return NameOf(i)+"  ·  在深潭按住 Shift 下潜";
        if(visitShore.Chapter>=0)return "风   ·   "+visitShore.Title;
        if(!rain.StageReady(i))return WindQuest(i,false);
        return "去"+ShoreVoice.Name(ShoreVisit.Heart(i))+"身边按 E    ·    "+WindTrace.Title(i);
    }
    void LiftWeather(float fog)=>CloudCover(fog,Breath);
    internal static void CloudCover(float fog,float breath){
        // Meadow resets the local palette every frame, before this override.
        float presence=Shader.GetGlobalFloat("_IslandPresence");
        if(presence<=0)return;
        float storm=Clamp01(presence*fog),warm=Clamp01(presence*breath);
        float dusk=Shader.GetGlobalVector("_VillageLight").y;
        float open=Shader.GetGlobalFloat("_OpenSky");
        // Preserve the island's daylight. Rain cools the bounce and softens
        // distant silhouettes while the local ink stays at the ritual site.
        Shader.SetGlobalFloat("_RainOvercast",storm);
        void Mix(string key,int rain,int evening,int dawn,float amount){
            var normal=Shader.GetGlobalColor(key);
            var wet=Color.Lerp(ForestMesh.C(rain),ForestMesh.C(evening),dusk);
            var air=Color.Lerp(normal,wet,amount*storm);
            Shader.SetGlobalColor(key,Color.Lerp(air,ForestMesh.C(dawn)*1.19f,warm*.52f));
        }
        Mix("_IslandMist",0x879fa8,0xb39d8f,0xaadfd4,.87f);
        Mix("_IslandSky",0x386783,0x485c76,0x64baca,.81f);
        Mix("_IslandLight",0xb9c7c9,0xe8bc90,0xffe6a2,.84f);
        float normal=Shader.GetGlobalFloat("_MistDistance");
        float range=Lerp(70,105,open);
        Shader.SetGlobalFloat("_MistDistance",Lerp(normal,range,storm)+warm*24);
    }
    int wakeLine=-1;
    void Dawn(int island){
        returningLight=-1;flareAge=0;sunrise=true;flareIsle=island;
        welcomeIsland=island;
        dawnAngle=yaw;dawnPitch=pitch;dawnReleased=false;dawnView=0;
        rainVista?.RestoreAt(island,Spring(island));
        // Leave the recovered sentence alone with the relic. Feng's letter
        // and the one-time receipt arrive in the daylight, even after a fast R.
        flareAt=p;foundTime=6.2f;traceTime=0;
        narrator.Listen(RainLines.Thread[rain.Count]);
        wakeLine=island;
        self.Cue(SpiritGestures.Gesture.Stretch);
        bell.PlayOneShot(meadow.stories.BronzeVoice,.63f);
        Say(NameOf(island)+"    ·    "+RainGifts.Power(island));
    }
    void ShoreStep(float dt,int shore){
        windClock+=dt;borderDelay-=dt;
        if(flareAge>=0){
            float old=flareAge;flareAge+=dt;
            if(sunrise && old<2.35f && flareAge>=2.35f){
                Ring();
                Say(rain.FullRain?"七海皆明    ·    回到雾杉旧门":rain.Awake && !rain.Healed?
                    "雨钟已醒    ·    回旧门读信，或 Tab 继续净化":"Tab 自选海岛    ·    C 随风出发");
            }
            if(flareAge>=(sunrise?6:2.6f)){flareAge=-1;sunrise=false;}
        }
        int island=deep.Active || aloft?-1:current;
        if(kin.Island!=island){
            invitation=rain.Free(island)?5.7f:-1;answerIn=-1;answerAge=10;
            traceReturn=false;optional=-1;kin.Bind(meadow,island,rain);visitShore.Reset();PickLight(island);
        }
        if(wakeLine!=island || transfer>=0)wakeLine=-1;
        if(island>=0 && returningLight==island && passage.Cover<.17f && dt>0)Dawn(island);
        if(wakeLine>=0 && !Surfacing && dt>0 && narrator.Caption==null && !ritual.Talking && !visitShore.Active){
            narrator.Listen(ShoreVoice.Wake(island,rain.FirstLight,rain.KeyReply));
            wakeLine=-1;
        }
        if(island>=0 && !rain.Free(island) && !duel.Active && trial==null){
            if(landTarget<0 && !rain.CanDive(island))PickLight(island);
            if(island!=arrival){
                arrival=island;firstWords=island==0?6.3f:2.3f;
                reminder=26;
            }
            if(dt>0 && transfer<0 && shore==island && !study.Showing && !ritual.Talking && !visitShore.Active){
                reminder-=dt;
                if(firstWords>0 && (firstWords-=dt)<=0)
                    narrator.Listen(rain.CanDive(island)?ShoreVoice.Below[island]:ShoreVoice.Welcome(island,rain.FirstLight,rain.KeyReply));
                if(reminder<=0 && narrator.Caption==null && !visitShore.Active){
                    reminder=48;
                    if(rain.CanDive(island))narrator.Listen(ShoreVoice.Below[island]);
                    else if(rain.StageReady(island) && landTarget>=0)narrator.Listen("看，"+ShoreVoice.Name(landTarget)+"那边还有一点光。我在你身边。");
                }
            }
        }
        if(trial==null && !study.Showing)ListenForFeng(dt);
        kin.Inspect(study.Showing && study.Close,study.Site);
        kin.Animate(windClock,dt,rain,visitShore,p,self,
            room.Paired && friend.root.gameObject.activeInHierarchy?(Vector3?)other:null);
        if(ritual.Visiting)kin.PoseFamily();
        if(island>=0){
            var apron=meadow.wild.atlas.regions[island];
            float cover=VistaFade.Station(apron.Edge(p),p.y);
            kin.CoastLight(cover);
            villagers?.CoastLight(cover);
        }
        float fog=0;
        if(island>=0){
            if(!rain.Free(island))fog=Max(.23f,1-.32f*rain.MainSteps(island)-.012f*rain.Extras(island));
            else if(returningLight==island)fog=.45f;
            else if(Surfacing && flareIsle==island)fog=.45f*(1-SmoothStep(0,1,flareAge/2.58f));
            LiftWeather(fog);
        }
        StepWalk(dt,island);
        Vector3 dest=default;
        bool trail=trial==null && compass && !ritual.Talking && !ride.Active && !Surfacing && !hidden &&
            !PauseWay && !duel.Active && LocalTrail;
        bool witness=false;
        bool path=trail && Destination(out dest,out _,out witness);
        bool treasure=trail && !path && CacheTrail(out dest);
        path|=treasure;
        if(trial!=null && trial.ForestRun && !trial.Done){path=true;dest=trial.Gates[trial.Gate];}
        bool walking=witness && grounded && !swimming;
        if(path && island>=0 && (walking || !FlightRules.Free(rain) || WildWalk || treasure || FindingResident)){
            footpath.Guide(meadow,island,p,dest,walking:walking);
            if(treasure && !footpath.Ready)path=false;
            if(WildWalk){
                meadow.wild.circuit.CheckPath(meadow.wild,footpath);
                if(!footpath.Ready)path=false;
            }
        }else footpath.Hide();
        if(deep.Charting && (path || journalOpen)){
            deep.GuideGarden(p);
            path&=deep.Course.Ready;
        }
        if(deep.Active && !deep.Charting && path && !rain.Free(deep.Isle)){
            int k=route.Sea && route.Island==deep.Isle?route.Target(rain,chosenNote):-1;
            deep.GuideMemory(p,dest,k<0?null:route.Task(k));
        }else deep.HideMemory();
        shadows?.Show(duel,p,view.transform.position);
        motes.Wash=wash;
        bool insert=TalkingToLocal || study.Showing || ritual.Visiting || ritual.AtLetter || ritual.AtKnocker || ritual.Bloom;
        motes.Show(!insert);
        if(insert)return;
        // Keep the route calculated while speaking distance is framed.
        // Only its glowing ribbon would cross the resident's face.
        motes.Draw(meadow,kin,rain,p,view.transform,windClock,dt,fog,path && !witnessLens.BesideResident,dest,
            !deep.Active && !aloft,narrator.Caption!=null,flareAt,flareIsle,flareAge,sunrise,visitShore,duel,ritual,rest,answerAge,self,footpath,deep,
            TownSquare && villagers!=null && villagers.Distance<7.6f?villagers.Actor:null,friend);
    }
    bool PauseWay=>deep.Active && !rain.Free(deep.Isle) && deep.Story.Released;
    void DrawShore(float w,float h){
        if(deep.Active || aloft || ritual.Talking)return;
        if(visitShore.Site>=0 && visitShore.Active && visitShore.Chapter<0){
            ProgressBar(new Rect(w*.5f-116,h-84,232,7),visitShore.Progress,UiGold,1);
        }
    }
}
