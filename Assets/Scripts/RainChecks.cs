#if UNITY_EDITOR
using System;
using UnityEngine;
using UnityEditor;

internal static class RainChecks {
    static void Require(bool value,string where){
        if(!value)throw new InvalidOperationException("Rain story: "+where);
    }
    static void CheckInk(){
        foreach(float dt in new[]{1f/120,.033f,.06f,.12f}){
            foreach(bool autoFinish in new[]{true,false}){
                var archive=new RainStory(false,127|(2<<7),0,4);
                var a=new RainRitual(archive);
                Require(a.ReadAgain() && !a.ReadAgain(),"single letter replay");
                a.Tick(.6f,default,true,false);
                a.Tick(.89f,default,false,true);
                Require(a.LetterKnocks && a.Toll,"second knock before pickup");
                a.Tick(.62f,default,true,true);
                Require(!a.Inscribed && a.LetterKnocks,"two keys cannot choose the brush");
                a.Tick(dt,default,false,true);
                Require(a.Writing && a.InkAge==0 && !a.BrushDone,"empty page");
                a.Tick(.94f,default,true,false,1);
                Require(a.Writing && a.Sweep==0,"ink not ready");
                a.Tick(4,default,false,false);
                Require(a.Sweep==0 && a.InkAge>.89f && a.InkAge<.911f,"last stroke waits");
                a.Tick(dt,default,false,false,.279f);
                float mark=a.InkAge;
                a.Tick(7,default,false,false,-.4f);
                Require(a.InkAge==mark && !a.BrushDone,"no ink lost on pause or a reverse stroke");
                for(int i=0;i<400&&!a.BrushDone;i++)a.Tick(dt,default,autoFinish,false,dt*.85f);
                Require(a.BrushDone && a.Toll && a.Writing,"finish once");
                a.Tick(.21f,default,true,false);
                Require(!a.Toll && a.Writing,"dry before turning page");
                for(int i=0;i<3;i++)a.Tick(1,default,true,false);
                Require(!a.Talking && !a.Delivered && !a.Writing &&
                    archive.Snapshot==383 && FlightRules.Free(archive),"replay preserves the ending");
                Require(a.ReadAgain(),"can reread");
                a.Cancel();
                Require(!a.Talking && !a.ReadingAgain && archive.Memory==4,"put away without a save");
            }
        }
        var first=new RainRitual(new RainStory(false,127));
        Require(first.Enter(false,true,false),"arrive for first letter");
        for(int i=0;i<4;i++)first.Tick(.51f,default,true,false);
        first.Tick(.91f,default,false,false);
        first.Tick(.56f,default,false,true);
        first.Tick(2f,default,false,false,1f);
        Require(first.BrushDone,"finish the first letter by hand");
        for(int i=0;i<3;i++)first.Tick(1,default,true,false);
        Require(first.Delivered && !first.Talking,"first address delivered");
        float x=0;
        for(int j=0;j<=120;j++){
            var pen=RainPage.AtStroke(j/120f);
            Require(pen.x>x && pen.x<.344f && pen.y<-.1f && pen.y>-.154f,"brush follows the mesh");
            x=pen.x;
        }
        Debug.Log("Rain ink passed. First letter, replay, interrupted stroke, keyboard and assisted finish.");
    }
    static void CheckFlight(){
        var fresh=new RainStory();
        var seven=new RainStory(false,127);
        Require(!FlightRules.Free(fresh) && !FlightRules.BellVisit(fresh,true),"no early clouds");
        for(int mask=0;mask<=127;mask++){
            var beforeHome=new RainStory(false,mask,0,4);
            Require(FlightRules.Free(beforeHome)==((mask&17)==17),"redwood restores flight "+mask);
        }
        Require(FlightRules.Free(seven),"flight independent from the letter");
        Require(!FlightRules.BellVisit(seven,false) && FlightRules.BellVisit(seven,true),"letter before bell");
        var start=RainRitual.Start(CloudFlight.Arrival);
        var p=start;
        for(int k=0;k<100;k++)p=FlightRules.BellStep(p,Vector3.forward,.05f,false,false,true,false);
        Require(p.y==start.y && (p-start).magnitude<=10.01f,"no free flight at the bell");
        for(int k=0;k<100;k++)p=FlightRules.BellStep(p,Vector3.right,.05f,true,true,true,false);
        Require(p.y==start.y,"grounded fight");
        p=FlightRules.BellStep(p,Vector3.zero,.05f,false,true,true,false);
        Require(p.y==start.y,"no lift outside platform");
        p=start;
        for(int k=0;k<100;k++)p=FlightRules.BellStep(p,Vector3.right,.05f,false,true,true,false);
        Require((p-RainRitual.Knot(start)).sqrMagnitude<.001f,"rope reaches knot");
        for(int k=0;k<100;k++)p=FlightRules.BellStep(p,Vector3.zero,.05f,false,true,false,true);
        Require((p-start).sqrMagnitude<.001f,"plate back at foot of bell");
        var blossom=new ShoreVisit();
        var high=Vector3.up*1.3f;
        bool Petal(bool press,float jump)=>blossom.Step(7,press,false,false,.05f,3,false,high+Vector3.up*jump);
        Require(!Petal(true,0) && !Petal(false,0) && Petal(false,.9f),"catch from uneven ground");
        foreach(int ending in new[]{1,2}){
            var home=new RainStory(false,127|(ending<<7));
            Require(FlightRules.Free(home) && !FlightRules.BellVisit(home,true),"flight before coda");
            home.FinishHome();
            var restored=new RainStory(false,home.Snapshot,0,home.Memory);
            Require(FlightRules.Free(restored),"home unlock persists");
        }
    }
    static void CheckVoices(){
        var texts=new System.Collections.Generic.HashSet<string>();
        for(int i=0;i<7;i++)for(int id=0;id<9;id++)
            Require(texts.Add(ShoreVoice.Heard(i,id)),"distinct encounter "+i+" "+id);
        var visit=new ShoreVisit();
        foreach(int light in new[]{1,2}){
            visit.Reset();
            bool Act(bool e=false,bool f=false,bool still=true)=>visit.Step(0,e,e,still,.05f,0,f);
            Act(true);
            for(int j=0;j<60;j++)Require(!Act(still:false),"moving beside rabbit");
            for(int j=0;j<60;j++)Require(!Act(),"no automatic choice");
            Require(visit.Choosing && Act(light==1,light==2) && visit.Light==light,"rabbit choice");
            var story=new RainStory();
            story.Help(0,0,light);
            var saved=new RainStory(false,0,story.Shore(0),story.Memory);
            Require(saved.FirstLight==light && !saved.Help(0,0,3-light),"first choice saved once");
            Require(new RainStory(false,0,0,light).FirstLight==0,"unearned lamp");
            foreach(int ending in new[]{1,2}){
                var home=new RainStory(false,127|(ending<<7),0,saved.Memory);
                var act=new RainRitual(home);
                Require(act.Enter(true,true,false),"optional home");
                void Tick(float dt,bool e)=>act.Tick(dt,Vector3.zero,e,false);
                Tick(.8f,true);Require(act.Toll,"first knock");
                Tick(9,false);Require(!act.Toll,"wait for second");
                Tick(.8f,true);Require(act.Toll,"second knock");
                Tick(.54f,true);Require(!act.Toll,"reply cannot be rushed");
                Tick(.91f,false);Require(act.Toll,"the house answers");
                Tick(.6f,true);Require(act.Words==RainLines.OnTheMat(light),"remembered light");
                for(int j=0;j<3;j++)Tick(.6f,true);
                var restored=new RainStory(false,home.Snapshot,0,home.Memory);
                Require(!act.Talking && restored.HomeAnswered && restored.Ending==ending && restored.FirstLight==light,"coda");
            }
        }
    }
    static void CheckKey(){
        const int shore=RainStory.FullShore;
        var notes=new System.Collections.Generic.HashSet<string>();
        foreach(bool listen in new[]{true,false}){
            var key=new TideMoment(TideMoment.Bubbles);
            var s=new RainStory(false,7,shore);
            var r=new RainRitual(s);
            void Tick(float dt,bool e=false,bool f=false)=>r.Tick(dt,Vector3.zero,e,f);
            key.Advance(.1f,2,0,false);
            Require(key.Touch() && !r.BeginKey(key),"key must rise");
            key.Advance(4.2f,3,0,false);
            Require(r.BeginKey(key) && r.KeyKnocks,"stop at second knock");
            Tick(.45f,true);Require(!r.Toll && r.KeyKnocks,"no skipped beat");
            Tick(.55f,true);Require(r.Toll && r.KeyKnocks,"second knock");
            r.Cancel();
            Require(s.KeyReply==RainStory.Manner.Unknown && r.BeginKey(key),"leave before choosing");
            Tick(2,true);Tick(.65f,true);Tick(12);
            Require(r.AtKeyChoice && !r.Toll && !s.Free(3),"wait for a deliberate answer");
            Tick(.65f,true,true);
            Require(r.AtKeyChoice,"ambiguous input");
            Tick(.6f,!listen,listen);
            Require(r.Toll!=listen && r.WaitingForWind==listen,"who makes the sound");
            if(listen){
                Tick(1.9f,true);
                Require(r.WaitingForWind && !r.Toll && s.KeyReply==RainStory.Manner.Unknown,"listen to the pause");
                Tick(.4f);Require(r.Toll && r.KeyAnswered,"Feng answers");
            }
            Require(r.KeyAnswered && notes.Add(r.Words) && notes.Add(RainLines.BellPromise(s)),"distinct replies");
            var resume=new RainStory(false,s.Snapshot,shore,s.Memory);
            Require(!resume.AnswerKey(!listen) && !new RainRitual(resume).BeginKey(key),"no repeated answer");
            Tick(.55f,true);
            key.Advance(12,12,0,false);
            for(int j=0;j<3;j++)Require(resume.Light(3,j,true),"key pillars");
            Require(!r.Talking && resume.Observe(key,false) && resume.Free(3),"return to the sea");
        }
        for(int route=0;route<16;route++){
            RainStory.Manner Way(int bit)=>(route&(1<<bit))==0?RainStory.Manner.Bell:RainStory.Manner.Listen;
            var s=new RainStory(false,3,0,2);
            Require(!s.AnswerKey(true) && s.Help(2,ShoreVisit.Heart(2),0,Way(0)),"lamp");
            s=new RainStory(false,7,shore,s.Memory);
            Require(s.AnswerKey(Way(1)==RainStory.Manner.Listen),"key");
            s=new RainStory(false,31,0,s.Memory);
            Require(s.Help(5,ShoreVisit.Heart(5),0,Way(2)),"crow");
            s=new RainStory(false,127,0,s.Memory);
            s.SootheBell(Way(3));
            s=new RainStory(false,127,0,s.Memory);
            Require(s.CalmBell && s.Lamp==Way(0) && s.KeyReply==Way(1) && s.Flock==Way(2) &&
                s.Keeper==Way(3) && s.FirstLight==2,"independent memories");
            for(int j=0;j<5;j++)Require(!string.IsNullOrEmpty(RainLines.Keepsake(s,j)),"journal entry");
        }
        var old=new RainStory(false,255,0,14);
        Require(old.Healed && old.HomeAnswered && old.CalmBell && old.FirstLight==2,"low bits survive");
        for(int j=1;j<5;j++)Require(RainLines.Keepsake(old,j)==null,"no invented history");
        Debug.Log("Rain key passed: two replies, interruption, 16 paths and legacy journal.");
    }
    static void CheckWindows(){
        var rows=new System.Collections.Generic.HashSet<string>();
        var p=RainRitual.Start(CloudFlight.Arrival);
        foreach(bool outside in new[]{false,true}){
            var story=new RainStory(false,127,0,2);
            for(int id=0;id<7;id++){
                var r=new RainRitual(story);
                int before=story.Windows.Snapshot;
                Require(!r.OpenWindow(-1) && !r.OpenWindow(7) && r.OpenWindow(id),"window access");
                Require(!r.Visit(id) && !r.Enter(true,false,true) && !r.OpenWindow(id),"one dialogue only");
                r.Tick(.1f,p,true,false);r.Tick(11,p,true,true);
                Require(r.WindowStart && r.Speaker=="风" && !r.Toll,"unhurried choice");
                r.Tick(.6f,p,!outside,outside);
                Require(r.Outside==outside && r.Toll && !r.WindowChoice && rows.Add(r.Words),"distinct witness");
                r.Tick(.34f,p,true,false);r.Cancel();
                Require(!r.Talking && before==story.Windows.Snapshot,"leave before the reply");
                Require(r.OpenWindow(id),"resume");
                r.Tick(.55f,p,!outside,outside);r.Tick(.86f,p,true,false);
                Require(r.WindowChoice && r.Speaker=="风" && rows.Add(r.Words),"distinct reply");
                var memory=story.Windows.AtBell();
                Require(!string.IsNullOrEmpty(memory) && rows.Add(memory) &&
                    new RainStory(false,127,0,2,story.Windows.Snapshot).Windows.AtBell()==memory,
                    "a distinct remembered scene per face");
                Require(story.Windows.Heard(id,outside) && !story.Windows.Heard(id,!outside),"only heard side saved");
                r.Tick(.51f,p,false,true);
                Require(r.Outside!=outside && r.TurnFromOutside==outside && r.Toll,"turn the paper");
                r.Tick(.85f,p,true,false);r.Tick(.61f,p,true,false);
                Require(!r.Talking && story.Snapshot==127 && story.Memory==2,"free to leave");
                story=new RainStory(false,story.Snapshot,0,story.Memory,story.Windows.Snapshot);
                Require(story.Windows.Last==id+(outside?0:7) && story.Windows.Heard(id,true) &&
                    story.Windows.Heard(id,false),"both sides and last witness");
            }
            var bell=new RainRitual(story);
            Require(bell.Enter(true,false,true),"window to bell");
            for(int i=0;i<2;i++)bell.Tick(.5f,p,true,false);
            Require(bell.WindowAtBell && bell.Words==story.Windows.AtBell(),"remember at the bell");
            bell.Tick(.5f,p,true,false);bell.Tick(.5f,p,true,false);
            Require(bell.Raising,"resume lift");
            var home=new RainStory(false,127|((outside?1:2)<<7),0,2,story.Windows.Snapshot);
            var coda=new RainRitual(home);
            Require(coda.Enter(true,true,false),"coda with paper");
            coda.Tick(.5f,p,true,false);coda.Tick(.5f,p,true,false);coda.Tick(2,p,false,false);
            for(int i=0;i<3;i++)coda.Tick(.5f,p,true,false);
            Require(coda.Words==RainWindows.At(6).home && !home.HomeAnswered,"window payoff");
            coda.Tick(.5f,p,true,false);coda.Tick(.5f,p,true,false);
            Require(home.HomeAnswered && !coda.Talking,"no extra gate after coda");
        }
        var fresh=new RainStory(false,0,0,0,32767);
        Require(!new RainRitual(fresh).OpenWindow(0) && fresh.Windows.Snapshot==0 &&
            fresh.Windows.AtBell()==null,"locked spring");
        Require(new RainStory(false,127,0,0,-1).Windows.Last<0,"invalid window save");
        Require(new RainStory(false,127).Windows.Last<0,"legacy window save");
        Debug.Log("Rain windows passed: seven two-sided stories, reversal, interruption, reload and two codas.");
    }
    static void CheckAfterRain(){
        var one=new RainRitual(new RainStory(false,1));
        Require(!one.Replay() && !one.Visit(1) && one.Visit(0),"no previews on locked shores");
        one.Tick(.5f,Vector3.zero,true,false);
        Require(one.Speaker=="风" && !string.IsNullOrEmpty(one.Words),"return voice");
        one.Tick(.5f,Vector3.zero,true,false);
        Require(!one.Talking,"early visit ends without rain");
        for(int ending=1;ending<=2;ending++){
            var hands=RainFinale.Acting(RainFinale.Drop+.38f,ending==2);
            Require(hands.right.lift>65 && (hands.left.lift>50)==(ending==2),"one palm or two");
            var s=new RainStory(false,127|(ending<<7),0,ending);
            int snapshot=s.Snapshot,memory=s.Memory;
            var r=new RainRitual(s);
            for(int j=0;j<7;j++){
                Require(r.Visit(j) && !r.Replay() && !string.IsNullOrEmpty(RainLines.Invite[j]),"local visit");
                for(int l=0;l<3;l++){
                    Require(r.Visiting && !string.IsNullOrEmpty(r.Words),"rain on the shore");
                    r.Tick(.52f,Vector3.zero,true,false);
                }
                Require(!r.Visiting && !r.Talking,"no fourth page");
                Require(RainFinale.Overhead(RainFinale.Beat(j)+1.19f),"wide response");
            }
            foreach(float dt in new[]{1/120f,1/60f,1/24f,.06f}){
                Require(r.Replay() && !r.Replay() && !r.Visit(0),"replay is exclusive");
                float last=-1;
                int answered=0;
                while(r.Performing){
                    float t=r.PageAge;
                    Require(t<=RainFinale.Duration && !r.GivingVoice && !r.Toll,"no duplicate effects");
                    for(int j=0;j<7;j++){
                        float hit=RainFinale.Beat(j)+1.19f;
                        if(last<hit && t>=hit)answered++;
                    }
                    var p=RainRitual.Knot(CloudFlight.Arrival);
                    var eye=p+Vector3.back*8;
                    var target=p+Vector3.up;
                    float lens=62;
                    RainFinale.Frame(t,p,16f/9f,ref eye,ref target,ref lens);
                    Require((target-eye).sqrMagnitude>.01f && lens>25 && lens<92,"camera");
                    float hush=RainFinale.Hush(r);
                    Require(hush>=0 && hush<=1,"mix");
                    last=t;
                    r.Tick(dt,p,true,true);
                }
                Require(!r.Talking && !r.Performing && !r.Encore && answered==7 && RainFinale.Weather(r)==Vector4.zero,"encore releases control");
            }
            Require(r.Replay(),"skip preview");
            r.HoldSkip(true,2);Require(r.Skip==0,"holding lift must not skip");
            r.HoldSkip(false,.05f);
            r.HoldSkip(true,.5f);r.HoldSkip(false,.5f);
            Require(r.Skip==0 && r.Performing,"tap cannot skip");
            r.HoldSkip(true,1.4f);r.Tick(.016f,Vector3.zero,false,false);
            Require(!r.Talking && !r.Performing && !r.Encore,"long press skips preview");
            Require(r.Replay(),"restart replay");r.Cancel();
            Require(!r.Talking && !r.Performing && !r.Encore && s.Snapshot==snapshot && s.Memory==memory && !s.HomeAnswered,"unchanged save");
        }
        Debug.Log("Rain finale passed: seven visits, both answers, replay, four frame steps, skip and cancellation.");
    }
    static void CheckShadows(){
        var fight=new InkDuel();
        var start=Vector3.up*134;
        foreach(float dt in new[]{1/120f,1/60f,1/24f,.06f}){
            foreach(int chapter in new[]{2,5,InkDuel.Bell}){
                void Begin()=>fight.Begin(chapter,start,start,Vector3.forward);
                InkDuel.End Step(bool strike=false,bool shield=false,bool peace=false)=>
                    fight.Step(dt,start,Vector3.forward,strike,shield,peace);
                var jewelry=new DewLedger{dew=12};
                Require(jewelry.Exchange(VillageMarket.Seller(IslandItems.Wear),IslandItems.Wear,false)==null &&
                    jewelry.Wear(0),"equip before parrying");
                fight.Begin(chapter,start,start,Vector3.forward,new InkArts(jewelry));
                bool bounced=false,restored=false;
                for(int j=0;j*dt<9 && !bounced;j++){
                    bool near=false;
                    foreach(var bolt in fight.Sparks)if(bolt.Life>0 && !bolt.Friendly &&
                        Vector3.Distance(start+Vector3.up,bolt.At)<2.15f)near=true;
                    Step(false,near);bounced|=fight.Parried;
                }
                Require(bounced,"return projectile");
                Begin();bool lost=false;
                for(int j=0;j*dt<23;j++){
                    Step();lost|=fight.Retry>0;restored|=lost && fight.Hearts==3;
                }
                Require(lost && restored,"local recovery");
                Begin();
                var result=InkDuel.End.Playing;
                for(int j=0;j*dt<15 && result==InkDuel.End.Playing;j++){
                    bool protectedBefore=fight.Protected;
                    result=Step(true);
                    if(protectedBefore)Require(fight.Foes[0].Hearts==6,"shield first");
                }
                Require(result==InkDuel.End.Cleared,"active resolution");
                Begin();result=InkDuel.End.Playing;
                for(int j=0;j*dt<5 && result==InkDuel.End.Playing;j++)result=Step(peace:true);
                Require(result==InkDuel.End.Soothed && fight.Foes[0].Hearts==fight.Foes[0].MaxHearts,"peaceful resolution");
                Require(fight.Step(dt,start+Vector3.right*34,Vector3.forward,false,false,false)==InkDuel.End.Retreat,"retreat");
                fight.Stop();
            }
        }
        Debug.Log("Rain shadows passed: 3 encounters, 4 frame steps, parry, recovery, barriers, both resolutions and retreat.");
    }
    [MenuItem("Kongling/Check Rain Story")]
    internal static void Run(){
        var sea=new TideMoment[7];
        for(int i=0;i<7;i++)sea[i]=new TideMoment(i);
        RainStory TryOne(RainStory story,int i){
            var m=sea[i]=new TideMoment(i);
            bool Tick(float distance=2,float speed=0){
                m.Advance(.1f,distance,speed,false);return story.Observe(m,false);
            }
            bool Touch(bool echo=false){
                Require(m.Touch(),"out of reach "+i);
                return story.Observe(m,true,echo);
            }
            int original=story.Count;
            Require(!Tick(),"mere proximity "+i);
            Require(!story.Observe(m,true,true),"chain before sea pillars");
            for(int j=2;j>=0;j--)Require(story.Light(i,j,true) && !story.Light(i,j,true),"pillar once");
            bool solved=false;
            switch(i){
                case TideMoment.Shell:
                    for(int n=0;n<66;n++)Require(!Tick() && !m.Revealed,"no wait-to-win");
                    solved=Touch();break;
                case TideMoment.Letter:
                    Require(!Touch() && !Tick(9),"automatic close");
                    Tick();Touch();solved=Touch();break;
                case TideMoment.Ship:
                    solved=Touch();break;
                case TideMoment.Bubbles:
                    Require(!Touch(),"early release");
                    for(int n=0;n<150;n++)Require(!Tick(17),"key needs a reply");
                    Require(story.AnswerKey(false),"reply to Feng");
                    solved=Tick(17);
                    break;
                case TideMoment.Pearl:
                    Require(!Tick(11) && !Tick(),"swimming alone never completes the contract");
                    solved=Touch();break;
                case TideMoment.Whale:
                    Require(!Touch(false),"early echo");solved=Touch(true);break;
                case TideMoment.Door:
                    Touch();
                    for(int n=0;n<19;n++)Tick();
                    Tick(13);for(int n=0;n<19;n++)Tick(13);
                    Require(original==story.Count,"door closed by distance");
                    Tick();Touch();for(int n=0;n<19;n++)Tick();
                    Touch();for(int n=0;n<19;n++)solved|=Tick();
                    break;
            }
            Require(solved && story.Free(i) && !story.Observe(m,true) && story.Count==original+1,"resolution "+i);
            // A current save contains the individual shore bits. Reload those as
            // well, otherwise the legacy fallback would silently complete them.
            var past=new int[7];
            for(int j=0;j<7;j++)past[j]=story.Shore(j);
            return new RainStory(false,story.Snapshot,0,story.Memory,story.Windows.Snapshot,past);
        }
        var path=new RainStory();
        for(int i=0;i<7;i++){
            Require(path.Frontier==i && !path.CanDive(i) && path.Awake==(i>=4),"shore before sea");
            for(int j=0;j<7;j++)Require(path.Open(j)==(j==0 || i>0),"locked island");
            if(i==0)Require(!path.Help(1,0),"tutorial boundary");
            var sample=new TideMoment(i);
            sample.Advance(7,2,0,false);sample.Touch();sample.Advance(21,2,0,false);
            Require(!path.Observe(sample,true,true),"premature dive");
            for(int j=0;j<3;j++)Require(path.Light(i,j),"bell "+j);
            for(int j=8;j>=0;j--){
                Require(path.Help(i,j) && !path.Help(i,j),"one cure per site");
                path=new RainStory(false,path.Snapshot,path.Shore(i),anchors:path.Bells);
                Require(path.Helped(i)==9-j && path.CanDive(i)==
                    (j<=ShoreVisit.Heart(i) && (i!=0 || j<=BreezeTrial.Site(i))),"shore reload");
            }
            path=TryOne(path,i);
        }
        Require(path.Clear && path.Frontier==-1,"open sky");
        var direct=new RainStory();
        for(int i=0;i<7;i++){
            int heart=ShoreVisit.Heart(i),play=BreezeTrial.Site(i);
            Require(direct.Help(i,heart,i==0?2:0) && !direct.CanDive(i),"heart alone "+i);
            for(int k=0;k<3;k++)Require(direct.Light(i,k),"three bells "+i);
            if(i==0)Require(direct.Help(i,play),"forest flight");
            Require(direct.CanDive(i),"optional puzzles "+i);
            direct=TryOne(direct,i);
            for(int j=0;j<=i;j++)Require(direct.Helped(j)==(j==0?2:1) && direct.CanDive(j),"optional stays open "+j);
        }
        Require(direct.FirstLight==2 && direct.KeyReply==RainStory.Manner.Bell && direct.Clear &&
            direct.Answer(true) && direct.Ending==2,"unbroken short path");
        for(int i=6;i>=0;i--){
            for(int j=0;j<RainStory.Sites;j++)if(!direct.Restored(i,j))Require(direct.Help(i,j),"late return "+i);
            Require(direct.Shore(i)==RainStory.FullShore && direct.Ending==2,"all optional "+i);
        }
        Debug.Log("Rain direct route passed: 7 guardians, forest flight, 7 dives and 55 late returns.");
        for(int mask=0;mask<128;mask++){
            var legacy=new RainStory(false,mask);
            for(int i=0;i<7;i++){
                bool complete=(mask&(1<<i))!=0;
                Require(legacy.Open(i)==(complete || i==0 || (mask&1)!=0),"legacy access");
                Require(legacy.CanDive(i)==complete,"legacy sea");
            }
        }
        RelicChecks.Gestures();CheckInk();
        ShoreVisit.Check();BreezeChecks.Run();CheckFlight();CheckVoices();CheckKey();CheckShadows();CheckAfterRain();CheckWindows();
        Require(!new RainStory(false,-1).Clear && !new RainStory(false,128).Healed,"invalid snapshot");
        foreach(bool together in new[]{false,true}){
            var story=new RainStory(false,127);
            var act=new RainRitual(story);
            var letter=new FengLetter();
            Require(!act.Enter(false,false,true) && act.Enter(false,true,false),"door before bell");
            for(int i=0;i<4;i++)act.Tick(.6f,Vector3.zero,true,false);
            Require(act.LetterKnocks && act.Toll && !act.Inscribed,"two missing letters");
            act.Tick(.41f,Vector3.zero,true,false);
            Require(!act.Toll && act.LetterKnocks,"hold for the second sound");
            act.Tick(.5f,Vector3.zero,true,false);
            Require(act.Toll && act.LetterKnocks && !act.Inscribed,"knock before the answer");
            act.Tick(.53f,Vector3.zero,true,false);
            Require(act.Inscribed && act.Toll && act.InkAge==0,"ink starts on the answer");
            act.Tick(.7f,Vector3.zero,true,false);
            Require(act.InkAge<1 && act.Inscribed && !act.Toll,"time to read");
            act.Tick(.6f,Vector3.zero,true,false);
            Require(act.InkAge>2 && act.AtLetter,"handwriting stays until the player turns the page");
            act.Tick(.6f,Vector3.zero,true,false);
            Require(act.Bloom && !act.AtLetter && act.Threshold,"white bells");
            act.Tick(.6f,Vector3.zero,true,false);
            Require(act.Delivered && !act.Talking,"letter");
            letter.FinishAtThreshold();
            Require(letter.CanName && !letter.Named && letter.Count==0,"name remains a choice");
            Require(letter.TakeName(),"take name");letter.FinishAtThreshold();
            Require(new FengLetter(false,letter.Snapshot).Named,"old name");
            Vector3 start=RainRitual.Start(CloudFlight.Arrival);
            for(int pass=0;pass<2;pass++){
                Require(act.Enter(true,false,true),"confession");
                foreach(string line in RainLines.Confession)act.Tick(.55f,start,true,false);
                Require(act.Raising,"lift");
                if(pass==0)act.Tick(.06f,start+Vector3.right*40,false,false);
            }
            act.Tick(.06f,RainRitual.Knot(start),false,false);
            Require(act.Raising && !act.Holding && !act.Toll,"no shortcut from above");
            act.Tick(.06f,start,false,false);
            Require(act.Holding,"catch loop");
            act.Tick(.06f,start+Vector3.right*8,false,false);
            Require(act.Raising && !act.Holding,"release and retry");
            for(int i=0;i<=20;i++)act.Tick(.05f,start+Vector3.up*(.5f*i),false,false);
            Require(act.Raising && act.Holding,"keep rider on ascending dais");
            act.Tick(.05f,RainRitual.Knot(start),false,false);
            int knocks=act.Toll?1:0;
            for(int k=0;k<116;k++){
                act.Tick(.02f,start,false,false);
                if(act.Toll)knocks++;
            }
            Require(knocks==2 && act.Stage==RainRitual.Act.Choice && !story.Healed,"two knocks");
            act.Tick(.56f,start,!together,together);
            Require(act.GivingVoice && act.Toll && !story.Answer(!together),"third beat");
            Require(act.Performing && !act.Encore,"the first rain");
            if(together){act.HoldSkip(false,.05f);act.HoldSkip(true,1.3f);}
            for(int k=0;k<520 && act.Performing;k++)act.Tick(.05f,start,true,false);
            Require(act.Stage==RainRitual.Act.Rain && act.Words==(together?RainLines.Together:RainLines.Alone)[0],"land on first page");
            for(int k=0;k<4;k++)act.Tick(.5f,start,true,false);
            var reload=new RainStory(false,story.Snapshot);
            Require(reload.Ending==(together?2:1) && !act.Talking,"ending");
        }
        Debug.Log("Rain passed: seven ordered shores, 128 legacy masks, reloads, deliberate choices, threshold, two knocks, both endings.");
    }
}
#endif
