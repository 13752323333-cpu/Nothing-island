#if UNITY_EDITOR
using UnityEngine;
using Move=BreezeTrial.Move;

internal static class BreezeChecks {
    static void Check(bool value,string message){
        if(!value)throw new System.InvalidOperationException("Breeze trial: "+message);
    }
    static void Routes(){
        for(int i=0;i<7;i++){
            int heart=ShoreVisit.Heart(i),game=BreezeTrial.Site(i);
            Check(game!=heart && game>=0 && game<9,"unique anchors");
            int mask=(1<<i)-1,required=(1<<heart)|(1<<game);
            for(int v=0;v<=RainStory.FullShore;v++){
                var s=new RainStory(false,mask,v);
                bool open=(v&required)==required;
                Check(s.CanDive(i)==open && (s.NextMain(i)<0)==open,"partial shore "+i+" bits "+v);
                if(!open)Check(s.NextMain(i)==heart,"old partial save returns to wind route");
            }
            foreach(int first in new[]{heart,game}){
                var s=new RainStory(false,mask);
                Check(s.Help(i,first) && !s.CanDive(i),"one encounter is not enough");
                for(int k=0;k<3;k++)Check(s.Light(i,k),"light shore bell");
                Check(s.CanDive(i)==(i!=0 && first==heart),"only the forest game is required");
                Check(s.Help(i,first==game?heart:game) && s.CanDive(i) && s.Helped(i)==2,"game and encounter in either order");
                var past=new int[7];past[i]=s.Shore(i);
                var after=new RainStory(false,mask|(1<<i),0,0,0,past);
                Check(after.Free(i) && after.CanDive(i) && after.Helped(i)==2,"optional visits survive resurfacing");
                int saved=after.Snapshot;
                for(int k=0;k<9;k++)if(k!=heart && k!=game)Check(after.Help(i,k),"optional revisit");
                Check(after.Helped(i)==9 && after.Snapshot==saved,"no change to sea");
            }
        }
    }
    public static void Run(){
        Routes();
        var sites=new Vector3[9];
        for(int i=0;i<sites.Length;i++)sites[i]=Vector3.right*(44*i);
        foreach(float dt in new[]{1/144f,1/60f,1/24f,.06f}){
            CheckLens(dt);
            BreezeTrial trial=null;
            void Step(Move move=Move.None,float steer=0,int pick=-1)=>trial.Tick(dt,move,steer,false,default,pick);
            void Passed(int id){
                Check(trial.Done && trial.Island==id && !trial.Assisted && trial.Score==trial.Goal,"normal clear "+id);
                Step(Move.Undo);Check(trial.FinishAge>0 && trial.Done && trial.Sound==BreezeTrial.Cue.None,"one finish");
            }
            trial=new BreezeTrial(0,false,sites);
            trial.Tick(dt,Move.None,0,false,sites[5]);Check(trial.Score==0,"gate order");
            for(int i=0;i<4;i++)trial.Tick(dt,Move.None,0,false,trial.Gates[i]-Vector3.up);
            Passed(0);

            trial=new BreezeTrial(1);
            Step(Move.Hint);Check(trial.PointAt==0 && trial.Score==0,"brass suggestion");
            Step(Move.Use);Check(trial.Score==1 && !trial.Slash(2),"one drive chain");
            Step(Move.Right);Step(Move.Use);Check(trial.Score==3,"light reaches final mirror");
            Step(Move.Right);Step(Move.Right);Step(Move.Use);
            Passed(1);
            trial=new BreezeTrial(1);
            Step(pick:3);Step(pick:2);Step(pick:1);
            Passed(1);

            trial=new BreezeTrial(2);
            Step(Move.Use);
            float launched=trial.Age;
            for(int k=0;k<1/dt;k++)trial.Tick(dt,Move.None,0,true);
            Check(trial.Age==launched && trial.ThrowAge==0 && !trial.Done,"hold the boat and flame together");
            for(int i=0;i<50/dt && !trial.Done;i++){
                bool airborne=trial.ThrowAge>=0,expected=trial.Aligned;
                int before=trial.Score;
                float delta=trial.Boat(trial.Age+BreezeTrial.FlightTime)-trial.X;
                Step(trial.Aligned?Move.Use:Move.None,Mathf.Clamp(delta*6,-1,1));
                if(airborne && trial.ThrowAge>=0)Check(expected==trial.Aligned,"stable in-flight aim");
                if(airborne && trial.ThrowAge<0)Check((trial.Score>before)==expected,"prediction matches impact");
            }
            Passed(2);

            trial=new BreezeTrial(3);
            Step(Move.Undo);
            for(int i=0;i<.29f/dt;i++)Step();
            Check(trial.Jump>.74f,"jump clears the low ink");
            for(int i=0;i<.6f/dt;i++)Step(Move.None);
            Check(trial.Jump==0,"rabbit lands");
            for(int i=0;i<32/dt && !trial.Done;i++){
                var best=new Vector2(0,4);
                for(int j=0;j<BreezeTrial.Petals;j++){
                    if(trial.Ink(j) || !trial.Falling(j,out var p,out _) || p.y< -1.3f)continue;
                    if(p.y<best.y)best=p;
                }
                Step(best.y<.12f?Move.Use:Move.None,Mathf.Clamp((best.x-trial.X)*4,-1,1));
            }
            Passed(3);

            trial=new BreezeTrial(4);
            void Listen(){
                for(int k=0;k<6/dt && trial.Hearing;k++)Step();
                Check(!trial.Hearing,"finite pattern");
            }
            Listen();Step(Move.Right);Check(trial.Hearing && trial.Score==0,"gentle retry");
            Listen();Step(Move.Left);
            Check(trial.Marks==3 && trial.Marked(0) && !trial.Marked(1),"first reply mark");
            Step(Move.Right);Step(Move.Middle);
            Check(trial.Marks==4 && !trial.Marked(0),"new phrase");
            Check(trial.Lit==1 && trial.Hearing && trial.Sound==BreezeTrial.Cue.Answer,"last response before pattern");
            Step();
            Check(trial.Sound==BreezeTrial.Cue.None && trial.LastCue==BreezeTrial.Cue.Answer &&
                trial.Pulse>0,"visible pulse, no duplicate sound");
            Listen();Step(Move.Undo);Listen();
            foreach(int k in new[]{1,0,2,1})Step(pick:k);
            Check(trial.Lit==1 && trial.Sound==BreezeTrial.Cue.Answer,"final response");
            Passed(4);

            trial=new BreezeTrial(5);
            Step(pick:0);Check(trial.Score==0 && trial.Miss>0,"no disconnected jump");
            Step(pick:3);Step(pick:2);Check(trial.Score==1,"no backtracking on a used edge");
            Step(Move.Undo);Check(trial.Star==2 && trial.Score==0,"undo line");
            foreach(int target in new[]{3,4,5,6,1,0,7,1,2,5}){
                for(int n=0;n<8 && trial.Focus!=target;n++)Step(Move.Right);
                Check(trial.Focus==target,"keyboard-only chart");Step(Move.Use);
            }
            Passed(5);

            trial=new BreezeTrial(6);
            foreach(char key in "WDDWWD")Step(key=='W'?Move.Up:Move.Right);
            Check(trial.Score==1 && !trial.Marked(0) && trial.Marked(1),"right-hand door first");
            Step(Move.Undo);Check(!trial.Marked(1),"door undone");
            trial=new BreezeTrial(6);
            Step(Move.Up);Check(trial.Left==0 && trial.Right==7,"wall separates pair");
            Step(Move.Undo);Check(trial.Right==3 && trial.Moves==0,"paired undo");
            foreach(char c in "WDDWDWWWD")Step(c=='W'?Move.Up:Move.Right);
            Passed(6);
            foreach(int id in new[]{1,5,6}){
                trial=new BreezeTrial(id);
                if(id==5)foreach(int n in new[]{3,4,5,2,1,6,5})Step(pick:n);
                if(id==6){Step(Move.Right);Step(Move.Up);Step(Move.Right);}
                for(int i=0;i<36 && !trial.Done;i++){
                    int before=trial.Score;
                    Step(Move.Hint);
                    Check(trial.Suggestion!=null && trial.Score==before && !trial.Done,"the hint is not an action");
                    if(id==6)Step(trial.Direction);
                    else if(trial.PointAt<0)Step(Move.Undo);
                    else Step(pick:trial.PointAt);
                }
                Passed(id);
            }
            for(int i=0;i<7;i++){
                trial=new BreezeTrial(i,true,sites);
                for(int n=0;n<3/dt;n++)trial.Tick(dt,Move.None,0,true);
                Check(!trial.Done,"held F does not skip on entry");
                Step();trial.Tick(0,Move.Use,0,true);
                Check(trial.Help==0,"pause holds help");
                for(int n=0;n<3/dt;n++)trial.Tick(dt,Move.None,0,true);
                Check(trial.Assisted && trial.Done && trial.Replay,"deliberate assistance");
            }
        }
        Debug.Log("Seven shore games passed at 4 timesteps, 3584 partial shores, both orders, assistance, optional revisits.");
    }
    static void CheckLens(float dt){
        var lens=new WitnessLens();
        var pivot=Vector3.up*500;
        var target=pivot+Vector3.forward*1.85f-Vector3.up*.54f;
        Vector3 back=Vector3.zero,look=Vector3.zero;
        float field=0;
        void Tick(float step,int id,bool manual=false,float speed=0){
            look=lens.Sample(pivot,Vector3.back,target,3.4f,step,id,speed,manual,out back,out field);
        }
        for(int i=0;i<1/dt;i++)Tick(dt,0);
        var eye=pivot+back*3.4f;
        Check(Mathf.Abs(back.sqrMagnitude-1)<.0001f && Vector3.Angle(target-eye,pivot-eye)>15 &&
            look.z>.71f && field<55,"line of sight over shoulder");
        var pose=back;
        Tick(0,-1,true);
        Check(back==pose,"paused camera");
        for(int i=0;i<.4f/dt;i++)Tick(dt,0,true);
        Check(Vector3.Angle(back,Vector3.back)<.2f && field>61.9f,"give up orbit on manual input");
        lens.Clear();Tick(dt,0,false,4);
        Check(look==Vector3.zero && back==Vector3.back,"no orbit while travelling");
    }
}
#endif
