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
        if(!rain.Clear)return rain.Frontier==current?-1:rain.Frontier;
        return current!=0 && (HomePending || (!rain.Healed && !narrator.LetterComplete))?0:-1;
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
        if(rain.Clear){Say("先沿光路回到雾杉岛的旧门");return true;}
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
    bool ShoreInput(float dt,bool pressed){
        if(kin.Island<0 || kin.Island!=current || deep.Active || aloft || ride.Active ||
            passage.Cover>.01f || ritual.Talking){visitShore.Reset();return false;}
        var v=visitShore;
        int id=kin.Nearest(rain,p,4.25f);
        if(!v.Active && (NearWindow || NearReturn || AtOldDoor && (HomePending ||
            rain.Clear && !narrator.LetterComplete || CanAnswerDoor) || CanTakeName()))id=-1;
        if(v.Active && v.Site>=0){
            // The player has to leave the normal pickup radius to light the
            // way home or make good on a promise. Keep the same witness.
            float leash=v.SteppingOut?19:v.Chapter==3?7:4.6f;
            if((p-kin.Sites[v.Site]).sqrMagnitude<=leash*leash)id=v.Site;
        }
        if(id<0){v.Reset();return false;}
        if(id==BreezeTrial.Site(current)){
            v.Reset();
            v.Step(id,false,false,false,0,current);
            if(pressed)StartTrial(current,false);
            return pressed;
        }
        var offset=p-kin.Sites[id];
        bool wasReply=v.Site==id && v.Reply;
        bool choosing=v.Choosing;
        bool still=travelSpeed<.51f && Abs(up)<2;
        var look=Quaternion.Euler(0,yaw,0)*Vector3.forward;
        bool turned=Vector3.Dot(look,offset)>.02f;
        bool other=choosing?Input.GetKeyDown(KeyCode.F):Input.GetKey(KeyCode.F);
        bool done=v.Step(id,pressed,Input.GetKey(KeyCode.E),still,dt,current,other,offset,turned);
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
            if(v.Chapter==TideMoment.Shell || v.Chapter==TideMoment.Ship || v.Chapter==TideMoment.Whale){
                BeginClash(current,kin.Sites[id],v.Light);
                return true;
            }
            GrantShore(current,id,v.Light,false);
            return true;
        }
        return pressed || (v.Active && v.Chapter==6 && Input.GetKeyDown(KeyCode.F));
    }
    void GrantShore(int island,int id,int light,bool quietVictory){
        var manner=quietVictory?RainStory.Manner.Listen:RainStory.Manner.Bell;
        bool battle=(island==TideMoment.Ship || island==TideMoment.Whale) && id==ShoreVisit.Heart(island);
        if(!rain.Help(island,id,light,battle?manner:RainStory.Manner.Unknown))return;
        if(id!=BreezeTrial.Site(island))AnswerWitness(id);
        flareAt=kin.Sites[id];flareAge=0;flareIsle=island;sunrise=false;
        Ring();unchecked{calls++;}
        self.Cue(SpiritGestures.Gesture.Wonder);
        bool required=id==BreezeTrial.Site(island) || id==ShoreVisit.Heart(island);
        bool purified=battle || island==0 && id==ShoreVisit.Heart(0);
        Say((purified?"已净化    ·    ":"")+BreezeTrial.Target(island,id)+"    ·    "+(required?
            rain.CanDive(island)?"潭口已开，沿光路下潜":"岸上主线  1 / 2":"支线相遇  "+(rain.Helped(island)-rain.MainSteps(island))+" / 7"));
        string line=quietVictory?(island==2?"你听，墨影里有脚步声。它不过也想借一点灯光回家。":
            "它一直在学小雀唱歌。你听完了，它就肯把声音还回来。"):
            id==BreezeTrial.Site(island)?BreezeTrial.ReplyFor(island):ShoreVoice.Heard(island,id,light);
        narrator.Listen(line);
        firstWords=-1;reminder=rain.CanDive(island)?6.7f:24;
        visitShore.Reset();landTarget=optional=-1;
    }
    void PickLight(int i){
        landTarget=i==rain.Frontier?rain.NextMain(i):-1;
    }
    // C takes the player across open water. Never draw a walkable-looking
    // trail out into the sea, or past a witness waiting for a response.
    bool LocalTrail=>transfer<0 && (FindingResident || visitShore.Site<0 ||
        !visitShore.Active && visitShore.Site!=landTarget && visitShore.Site!=optional) &&
        (aloft || deep.Active || FindingResident || WildWalk || GuidedSide || (traceReturn && OnHealedShore) || WindPort()<0);
    bool LandAim(out Vector3 point,out string name){
        point=default;name=null;
        if(landTarget<0 || kin.Island!=rain.Frontier || kin.Island<0)return false;
        point=kin.Sites[landTarget]+Vector3.up*1.18f;
        name=BreezeTrial.Target(kin.Island,landTarget);
        return true;
    }
    string ShoreObjective(){
        int i=rain.Frontier;
        if(i<0)return null;
        if(current!=i)return rain.Count>0?"按 C 随风去"+NameOf(i):"沿着金光，回到雾杉岛";
        if(rain.CanDive(i))return NameOf(i)+"  ·  到潭心长按 Shift 下潜";
        if(visitShore.Chapter>=0)return "风   ·   "+visitShore.Title;
        return "主线  "+rain.MainSteps(i)+" / 2    ·    "+(landTarget==BreezeTrial.Site(i)?
            BreezeTrial.Name(i)+"  ·  "+ShoreVoice.Name(landTarget):
            "寻找"+(landTarget>=0?ShoreVoice.Name(landTarget):"墨雾里的微光"));
    }
    void LiftWeather(float fog){
        // Meadow resets the local palette every frame, before this override.
        float presence=Shader.GetGlobalFloat("_IslandPresence");
        if(presence<=0)return;
        float dark=presence*fog,warm=presence*Breath;
        void Mix(string key,int bruise,int clear){
            var normal=Shader.GetGlobalColor(key);
            var dim=Color.Lerp(normal,ForestMesh.C(bruise),dark);
            Shader.SetGlobalColor(key,Color.Lerp(dim,ForestMesh.C(clear)*1.34f,warm*.55f));
        }
        Mix("_IslandMist",0x30253f,0xaadfd4);
        Mix("_IslandSky",0x191629,0x64baca);
        Mix("_IslandLight",0x847898,0xffe6a2);
        float normal=Shader.GetGlobalFloat("_MistDistance");
        Shader.SetGlobalFloat("_MistDistance",Lerp(normal,16,dark)+warm*24);
    }
    void Dawn(int island){
        returningLight=-1;flareAge=0;sunrise=true;flareIsle=island;
        // A fast ascent can cut off Feng's line. Carry the disclosure across
        // the dissolve in print, independently of speech availability.
        flareAt=p;foundTime=Max(foundTime,6.2f);traceTime=0;
        narrator.Listen(ShoreVoice.Wake(island,rain.FirstLight,rain.KeyReply));
        self.Cue(SpiritGestures.Gesture.Stretch);
        bell.PlayOneShot(meadow.stories.BronzeVoice,.63f);
        Say(NameOf(island)+"    ·    雨停了");
    }
    void ShoreStep(float dt,int shore){
        windClock+=dt;borderDelay-=dt;
        if(flareAge>=0){
            float old=flareAge;flareAge+=dt;
            if(sunrise && old<2.35f && flareAge>=2.35f){
                Ring();
                if(!rain.Clear)Say("风已通往"+NameOf(rain.Frontier)+"    ·    C 随风去");
            }
            if(flareAge>=(sunrise?6:2.6f)){flareAge=-1;sunrise=false;}
        }
        int island=deep.Active || aloft?-1:current;
        if(kin.Island!=island){
            invitation=rain.Free(island)?5.7f:-1;answerIn=-1;answerAge=10;
            traceReturn=false;optional=-1;kin.Bind(meadow,island,rain);visitShore.Reset();PickLight(island);
        }
        if(island>=0 && returningLight==island && passage.Cover<.17f && dt>0)Dawn(island);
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
                    else if(landTarget>=0)narrator.Listen("看，"+ShoreVoice.Name(landTarget)+"那边还有一点光。我在你身边。");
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
            if(!rain.Free(island))fog=1-.235f*rain.MainSteps(island)-.012f*(rain.Helped(island)-rain.MainSteps(island));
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
        if(deep.Active && !deep.Charting && path && !deep.Story.InReach &&
            (p-deep.Encounter).sqrMagnitude>11*11)dest+=Vector3.back*7+Vector3.up*4;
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
    bool PauseWay=>deep.Active && !rain.Free(deep.Isle) &&
        ((deep.Isle==TideMoment.Pearl && rain.Promise && !rain.Away) ||
        deep.Isle==TideMoment.Ship && rain.Lit || deep.Story.Released);
    void DrawShore(float w,float h){
        if(deep.Active || aloft || ritual.Talking)return;
        if(visitShore.ClosingEyes && Input.GetKey(KeyCode.F))
            GUI.DrawTexture(new Rect(0,0,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,
                new Color(.028f,.061f,.105f,visitShore.Progress*.78f),0,0);
        if(visitShore.Site>=0 && visitShore.Active){
            ProgressBar(new Rect(w*.5f-116,h-84,232,7),visitShore.Progress,UiGold,1);
        }
    }
}
