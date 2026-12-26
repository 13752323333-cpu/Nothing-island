#if UNITY_EDITOR
using System;
using UnityEngine;
using UnityEditor;

internal static class RainChecks {
    static void Require(bool value,string where){
        if(!value)throw new InvalidOperationException("Rain story: "+where);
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
    static void CheckShadows(){
        var fight=new InkDuel();
        var start=Vector3.up*134;
        foreach(float dt in new[]{1/120f,1/60f,1/24f,.06f}){
            foreach(int chapter in new[]{2,5,InkDuel.Bell}){
                void Begin()=>fight.Begin(chapter,start,start,Vector3.forward);
                InkDuel.End Step(bool strike=false,bool shield=false,bool peace=false)=>
                    fight.Step(dt,start,Vector3.forward,strike,shield,peace);
                Begin();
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
            bool solved=false;
            switch(i){
                case TideMoment.Shell:
                    for(int n=0;n<28;n++)Require(!Tick(),"early trust");
                    Touch();
                    for(int n=0;n<64;n++)solved|=Tick();
                    break;
                case TideMoment.Letter:
                    Require(!Touch() && !Tick(9),"automatic close");
                    Tick();Touch();solved=Touch();break;
                case TideMoment.Ship:
                    Require(!Touch() && !Tick(8),"lamp");solved=Tick(11);break;
                case TideMoment.Bubbles:
                    Require(!Touch(),"early release");
                    for(int n=0;n<150;n++)solved|=Tick(17);
                    break;
                case TideMoment.Pearl:
                    Tick(11);Tick();
                    Require(!Touch() && !Tick(11),"one-way promise");
                    solved=Tick();break;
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
            return new RainStory(false,story.Snapshot);
        }
        var path=new RainStory();
        for(int i=0;i<7;i++){
            Require(path.Frontier==i && !path.CanDive(i) && !path.Answer(true),"shore before sea");
            for(int j=0;j<7;j++)Require(path.Open(j)==(j<=i),"locked island");
            Require(!path.Help((i+1)%7,0),"foreign cure");
            var sample=new TideMoment(i);
            sample.Advance(7,2,0,false);sample.Touch();sample.Advance(21,2,0,false);
            Require(!path.Observe(sample,true,true),"premature dive");
            for(int j=8;j>=0;j--){
                Require(path.Help(i,j) && !path.Help(i,j),"one cure per site");
                path=new RainStory(false,path.Snapshot,path.Shore(i));
                Require(path.Helped(i)==9-j && path.CanDive(i)==(j==0),"shore reload");
            }
            path=TryOne(path,i);
        }
        Require(path.Clear && path.Frontier==-1,"open sky");
        for(int mask=0;mask<128;mask++){
            var legacy=new RainStory(false,mask);
            for(int i=0;i<7;i++){
                bool complete=(mask&(1<<i))!=0;
                Require(legacy.Open(i)==(complete || i==legacy.Frontier),"legacy access");
                Require(legacy.CanDive(i)==complete,"legacy sea");
            }
        }
        ShoreVisit.Check();CheckVoices();CheckShadows();
        Require(!new RainStory(false,-1).Clear && !new RainStory(false,128).Healed,"invalid snapshot");
        foreach(bool together in new[]{false,true}){
            var story=new RainStory(false,127);
            var act=new RainRitual(story);
            var letter=new FengLetter();
            Require(!act.Enter(false,false,true) && act.Enter(false,true,false),"door before bell");
            for(int i=0;i<RainLines.Letter.Length;i++)act.Tick(.6f,Vector3.zero,true,false);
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
            for(int i=0;i<=21 && act.Raising;i++)act.Tick(.05f,start+Vector3.up*(.5f*i),false,false);
            int knocks=act.Toll?1:0;
            for(int k=0;k<116;k++){
                act.Tick(.02f,start,false,false);
                if(act.Toll)knocks++;
            }
            Require(knocks==2 && act.Stage==RainRitual.Act.Choice && !story.Healed,"two knocks");
            act.Tick(.56f,start,!together,together);
            Require(act.GivingVoice && act.Toll && !story.Answer(!together),"third beat");
            for(int k=0;k<4;k++)act.Tick(.5f,start,true,false);
            var reload=new RainStory(false,story.Snapshot);
            Require(reload.Ending==(together?2:1) && !act.Talking,"ending");
        }
        Debug.Log("Rain passed: seven ordered shores, 128 legacy masks, reloads, deliberate choices, threshold, two knocks, both endings.");
    }
}
#endif
