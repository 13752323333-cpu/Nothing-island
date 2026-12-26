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
        int orderings=0;
        void Routes(RainStory progress){
            if(progress.Clear){orderings++;return;}
            Require(!progress.Answer(true) && !progress.Healed,"premature ending");
            for(int i=0;i<7;i++)if(!progress.Free(i))Routes(TryOne(new RainStory(false,progress.Snapshot),i));
        }
        Routes(new RainStory());
        Require(orderings==5040,"permutations");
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
        Debug.Log("Rain passed: 5040 sea orders with reloads, deliberate choices, threshold, two knocks, both endings.");
    }
}
#endif
