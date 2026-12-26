#if UNITY_EDITOR
using System;
using UnityEngine;
using UnityEditor;

internal static class RainChecks {
    static void Require(bool value,string where){
        if(!value)throw new InvalidOperationException("Rain story: "+where);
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
        ShoreVisit.Check();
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
