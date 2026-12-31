#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

internal static class FreeSeasChecks {
    static void Need(bool pass,string message){
        if(!pass)throw new InvalidOperationException("Free seas: "+message);
    }
    static RainStory Reload(RainStory s){
        var shore=new int[7];
        for(int i=0;i<7;i++)shore[i]=s.Shore(i);
        return new RainStory(false,s.Snapshot,0,s.Memory,s.Windows.Snapshot,shore,s.Bells,s.Pillars);
    }
    static void Powers(RainStory s){
        Need(s.Count==DewLedger.Count(s.Mask),"count");
        Need(s.Awake==(s.Count>=4),"bell");
        Need(FlightRules.Shatter(s)==s.Free(1) && FlightRules.Rider(s)==s.Free(2) &&
             FlightRules.Deep(s)==s.Free(3) && FlightRules.Free(s)==s.Free(4) &&
             FlightRules.Star(s)==s.Free(5) && FlightRules.Height(s)==(s.Free(0)?15:5),"island powers");
        for(int i=0;i<7;i++)Need(s.Open(i)==(s.Free(0)||i==0),"independent travel");
    }
    static void Finish(RainStory s,int i){
        Need(s.LocalGoal(i) && !s.Light(i,0,true),"unopened sea "+i);
        for(int k=2;k>=0;k--)Need(s.Light(i,k),"bell");
        if(i==0)Need(s.Help(i,BreezeTrial.Site(i)),"flight");
        Need(!s.CanDive(i) && s.StageReady(i),"guardian seal");
        Need(s.Help(i,ShoreVisit.Heart(i),i==0?1:0,RainStory.Manner.Listen),"guardian "+i);
        Need(s.CanDive(i),"open pool "+i);
        var m=new TideMoment(i);
        m.Advance(.05f,1,.4f,false);
        Need(!s.Observe(m,true,true),"missing pillars");
        for(int j=0;j<3;j++)Need(s.Light(i,j,true),"dive");
        bool Use(){
            Need(m.Touch(),"in reach");
            return s.Observe(m,true,true);
        }
        bool done=Use();
        if(i==TideMoment.Letter)done=Use();
        if(i==TideMoment.Door){
            m.Advance(2,2,0,false);s.Observe(m,false);
            Need(!Use(),"close intentionally");
            m.Advance(2,2,0,false);done=s.Observe(m,false);
        }
        if(i==TideMoment.Bubbles){
            Need(!done && s.AnswerKey(true),"a choice");
            m.Advance(5,2,0,false);done=s.Observe(m,false);
        }
        Need(done && !s.Observe(m,true,true) && s.Free(i),"release "+i);
    }
    static int Permute(RainStory source){
        if(source.Clear){
            Need(source.FullRain && !source.HomeAnswered,"whole story");
            source.FinishHome();
            Need(Reload(source).HomeAnswered,"coda");
            return 1;
        }
        int count=0;
        for(int i=0;i<7;i++){
            if(!source.LocalGoal(i))continue;
            var s=Reload(source);
            Finish(s,i);s=Reload(s);Powers(s);
            if(s.Count<4)Need(!s.Answer(false) && !FlightRules.BellVisit(s,true),"premature rain");
            if(s.Awake){
                float tail=-1;
                for(int j=0;j<7;j++){
                    float beat=RainFinale.Beat(s,j);
                    if(!s.Free(j)){Need(beat<0,"no unvisited memory "+j);continue;}
                    Need(beat>tail && RainFinale.Overhead(beat+1.19f),"live island shot "+j);
                    tail=beat;
                }
                Need(Mathf.Abs(tail-RainFinale.Beat(6))<.01f,"wide shot timing");
            }
            if(s.Count==4){
                Need(!FlightRules.BellVisit(s,false) && FlightRules.BellVisit(s,true),"old letter gate");
                s.SootheBell(RainStory.Manner.Listen);
                Need(s.Answer((i&1)==1),"early ending");
                s=Reload(s);s.FinishHome();
                Need(s.Healed && s.CalmBell && !s.HomeAnswered,"keep exploring");
            }
            count+=Permute(s);
        }
        return count;
    }
    static void Records(){
        var s=new RainStory();
        Powers(s);
        Need(!s.Open(-1) && !s.Open(7) && !s.Light(1,0),"bounds");
        Need(Permute(s)==720,"six factorial");
        var hoop=new RainRoute.Hoops();
        var n=Vector3.forward;
        Need(!hoop.Pass(n*2,0,false,false) && !hoop.Pass(n,.1f,false,false) &&
            !hoop.Pass(n,.2f,false,false),"approach or idle cannot cross");
        Need(!hoop.Pass(-n+Vector3.left*5,.3f,false,false),"outside ring");
        Need(!hoop.Pass(n*2,1,false,false) && hoop.Pass(-n*2,1.1f,false,false),"fast swept gate");
        Need(!hoop.Pass(-Vector3.up,2,true,false) && !hoop.Pass(Vector3.up,2.1f,true,true) &&
            hoop.Pass(-Vector3.up,2.2f,true,true),"rise only");
        Need(!hoop.Pass(Vector3.up*20,2.3f,true,true) && !hoop.Pass(-Vector3.up*20,2.4f,true,true),"no jump credit");
        var d=new DewLedger();
        int plans=0;
        foreach(int i in new[]{0,5,2,6,1,4,3}){
            int plan=RainGifts.Plan(i),bit=1<<(plan-41);
            Need(VillageMarket.Plan(plan) && (plans&bit)==0,"unique island plan "+i);
            plans|=bit;
            Finish(s,i);s=Reload(s);
            int before=d.dew;
            Need(d.Claim(s,i) && !d.Claim(s,i) && d.dew==before+RainGifts.Win+RainGifts.Return,"one payout "+i);
            d=DewLedger.Decode(JsonUtility.ToJson(d));
            Need(!d.Claim(s,i) && d.Owns(RainGifts.Jewel(i)) && d.Owns(RainGifts.Plan(i)) &&
                d.Owns(IslandItems.Home+RainGifts.Furniture(i)-1),"pack "+i);
            int spell=InkManual.Lesson(i),cost=d.Tuition(spell);
            Need(d.scrollLeaves==2 && cost<InkManual.Price(spell),"half price");
            Need(!d.Study((i+1)%7,spell) && d.scrollLeaves==2,"no false debit");
            before=d.dew;
            Need(d.Study(i,spell) && d.dew==before-cost && d.scrollLeaves==0,"study "+i);
        }
        for(int i=0;i<7;i++){
            int k=i%DewLedger.Varieties;
            Need(d.Unwrap(s,i)!=null,"side quest required");
            for(int site=0;site<9 && s.Extras(i)==0;site++)s.Help(i,site);
            int budget=d.dew,plants=d.herbs[k];
            Need(d.Unwrap(s,i)==null && d.dew==budget-3 && d.herbs[k]==plants+2,"local gift "+i);
            d=DewLedger.Decode(JsonUtility.ToJson(d));
            Need(d.Unwrap(s,i)!=null && d.dew==budget-3 && d.scrollLeaves==2*(i+1),"one gift per coast");
            Need(d.BreakReef(i) && !d.BreakReef(i),"open reef");
            d=DewLedger.Decode(JsonUtility.ToJson(d));
            Need(d.LiftReef(i) && !d.LiftReef(i) && d.dew==budget+7,"one reef per coast");
        }
        // Existing stock converts to its exact exchange value, even after a reload.
        Need(d.Arrange(2,1,3)>=0 && d.Tend(2,out _) && !d.Tend(2,out _),"sow, no instant harvest");
        Need(!d.GrowAtHome(21) && d.Arrange(2,4,1)>=0 && !d.GrowAtHome(120),"lifted pot suspends crop");
        d=DewLedger.Decode(JsonUtility.ToJson(d));
        Need(d.Arrange(2,1,1)>=0 && d.GrowAtHome(39) && d.seedlings[2]==4,"replant retains variety");
        d.herbs[3]=99;
        Need(!d.Tend(2,out _) && d.seedlings[2]==4,"full bag keeps plant");
        d.herbs[3]=98;
        int unripe=d.herbs[1];
        Need(d.Tend(2,out _) && d.herbs[3]==99 && d.Tend(2,out _) && d.seedlings[2]==2 &&
            d.herbs[1]==unripe,"harvest once then sow next");
        int old=d.dew;
        d.shorePrizes&=~(1<<1);d.tidePrizes&=~(1<<1);
        int resale=VillageMarket.Price(RainGifts.Plan(1))+VillageMarket.Price(RainGifts.Jewel(1))+
            VillageMarket.Price(IslandItems.Home+RainGifts.Furniture(1)-1);
        Need(d.Claim(s,1) && d.dew==old+RainGifts.Win+RainGifts.Return+resale,"duplicate compensation");
        Need(s.Clear && !s.Healed && s.Answer(false),"full ending without early rain");
        var p=new RainStory(false,1);
        Need(p.Light(5,2) && p.Light(6,0) && p.Help(3,BreezeTrial.Site(3)) && p.Help(4,6),"split progress");
        p=Reload(p);
        Need(p.Chord(5)==4 && p.Chord(6)==1 && p.Restored(3,BreezeTrial.Site(3)) && p.Restored(4,6),"all shores restored");
        for(int k=0;k<3;k++)p.Light(4,k);
        Need(p.Help(4,ShoreVisit.Heart(4)) && p.Light(4,2,true),"water progress");
        p=Reload(p);
        Need(p.CanDive(4) && p.Chord(4,true)==4 && !p.Free(4),"incomplete dive");
        Debug.Log("Free seas: 720 routes, four-sea answer, full coda, mixed saves and rewards passed");
    }
    static void Battles(){
        const float dt=1f/60;
        var battle=new InkDuel();
        var start=Vector3.up*162;
        for(int i=0;i<=7;i++){
            void Begin(){
                battle.Begin(i,start+Vector3.forward*3,start,Vector3.forward);
                battle.AwakenGuard(start);
            }
            Begin();
            Need(battle.Guardian && !battle.Wild && !string.IsNullOrEmpty(battle.Warning),"encounter "+i);
            var result=InkDuel.End.Playing;
            for(int n=0;n<300 && result==InkDuel.End.Playing;n++)
                result=battle.Step(dt,start,Vector3.forward,false,false,true);
            Need(result==InkDuel.End.Soothed,"listen "+i);
            Begin();
            result=InkDuel.End.Playing;
            int frames=0;
            while(result==InkDuel.End.Playing && frames++<60*150)
                result=battle.Step(dt,start,Vector3.forward,true,false,false);
            Debug.Log("Free seas: "+battle.Title+" "+result+" base attack seconds "+(frames*dt).ToString("F2"));
            Need(result==InkDuel.End.Cleared,"attack "+i);
        }
    }
    // Batch checks touch independent authored worlds, so keep a failure in
    // one from concealing the name of any other affected subsystem.
    internal static void Regression(){
        int failures=0;
        void Verify(string label,Action check){
            try{check();Debug.Log("Free seas suite passed "+label);}
            catch(Exception ex){failures++;Debug.Log("Free seas suite failed "+label+" "+ex);}
        }
        Verify("story",Run);
        Verify("wind",WindChecks.Check);
        Verify("relics",RelicChecks.Gestures);
        Verify("cadence",InkCadenceChecks.Run);
        Verify("combat",IslandGame.CheckScrollCombat);
        Verify("sky",SkyTraceChecks.Run);
        Verify("ranch and purse",IslandGame.CheckRanch);
        Verify("plots",IslandGame.CheckParcels);
        Verify("days",IslandGame.CheckVillageDays);
        Need(failures==0,"regressions "+failures);
    }
    [MenuItem("Kongling/Check Free Seas")]
    internal static void Run(){
        Records();Battles();RainChecks.Run();
        Debug.Log("Free seas: verified");
    }
}
#endif
