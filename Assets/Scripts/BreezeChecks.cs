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
                if(!open)Check(!s.Restored(i,s.NextMain(i)) &&
                    ((1<<s.NextMain(i))&required)!=0,"guide selects a missing main scene");
            }
            foreach(int first in new[]{heart,game}){
                var s=new RainStory(false,mask);
                Check(s.Help(i,first) && !s.CanDive(i),"one encounter is not enough");
                Check(s.Help(i,s.NextMain(i)) && s.CanDive(i) && s.Helped(i)==2,"two in either order");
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
            for(int i=0;i<4;i++){
                if(i>0)Step(Move.Right);
                Step(Move.Use);Check(trial.Score==i+1,"reflected beam "+i);
            }
            Passed(1);
            trial=new BreezeTrial(1);
            for(int i=3;i>=0;i--)Step(pick:i);
            Passed(1);

            trial=new BreezeTrial(2);
            Step(Move.Use);
            for(int i=0;i<50/dt && !trial.Done;i++){
                float delta=trial.Boat(trial.Age+BreezeTrial.FlightTime)-trial.X;
                Step(trial.Aligned?Move.Use:Move.None,Mathf.Clamp(delta*6,-1,1));
            }
            Passed(2);

            trial=new BreezeTrial(3);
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
            Listen();Step(Move.Left);Step(Move.Right);Step(Move.Middle);
            Listen();Step(Move.Undo);Listen();
            foreach(int k in new[]{1,0,2,1})Step(pick:k);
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
            Step(Move.Up);Check(trial.Left==0 && trial.Right==7,"wall separates pair");
            Step(Move.Undo);Check(trial.Right==3 && trial.Moves==0,"paired undo");
            foreach(char c in "WDDWDWWWD")Step(c=='W'?Move.Up:Move.Right);
            Passed(6);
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
}
#endif
