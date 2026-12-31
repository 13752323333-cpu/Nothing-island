using UnityEngine;
using Move=BreezeTrial.Move;
using Cue=BreezeTrial.Cue;

public sealed partial class IslandGame {
    BreezeTrial trial;
    BreezeStage trialStage;
    Move trialButton;
    bool trialBack;
    int optional=-1;
    bool OnTrialShore=>!sailing && current>=0 && kin.Island==current && rain.Open(current) && !deep.Active &&
        !aloft && !ride.Active && transfer<0 && !ritual.Talking && !duel.Active && !visitShore.Active && trial==null;
    bool CanReplayTrial=>OnTrialShore && rain.Restored(current,BreezeTrial.Site(current));
    bool CanGuideSide=>OnTrialShore && rain.Extras(current)<(current==0?7:8);
    bool GuidedSide=>optional>=0 && OnTrialShore && !rain.Restored(current,optional);
    void GuideSide(){
        if(!CanGuideSide)return;
        EndMail();
        // Cycle optional encounters and off-route games, then return to the main route.
        for(int k=optional+1;k<9;k++){
            if(current==0 && k==BreezeTrial.Site(current) || k==ShoreVisit.Heart(current) || rain.Restored(current,k))continue;
            optional=k;traceReturn=false;compass=true;pinned=-1;
            journalOpen=false;Say("支线    ·    "+BreezeTrial.Target(current,k));return;
        }
        optional=-1;PickLight(current);journalOpen=false;Say("已回到主线指引");
    }
    void StartTrial(int island,bool replay){
        if(sailing || island<0 || island!=current || kin.Island!=island || trial!=null)return;
        if(island==0 && !replay && rain.Chord(0)!=7){
            compass=true;Say("垂铃风车还没起风    ·    "+WindQuest(0,false));return;
        }
        EndMail();
        trial=new BreezeTrial(island,replay,kin.Sites);
        trial.FitToGround(meadow);
        trialStage=new BreezeStage(trial,meadow,kin,p);
        if(!trial.ForestRun)kin.OnStage(island,true);
        witnessLens.Clear();
        uiClickE=uiClickF=uiWantCross=trialBack=false;
        trialButton=Move.None;
        pinned=optional=-1;traceReturn=journalOpen=hidden=rest=false;
        visitShore.Reset();opening=travelSpeed=up=0;velocity=Vector3.zero;
        invitation=answerIn=-1;
        self.Cue(SpiritGestures.Gesture.CatchLight);
        if(trial.ForestRun)FaceGate();
        bell.PlayOneShot(chime,.32f);
    }
    void FaceGate()=>FacePath(trial.Gates[trial.Gate]);
    void FacePath(Vector3 dest){
        Vector3 to=(footpath.For(dest)?footpath.Aim:dest)-p-Vector3.up;
        yaw=face=Mathf.Atan2(to.x,to.z)*Mathf.Rad2Deg;
        pitch=Mathf.Clamp(5-Mathf.Asin(Mathf.Clamp(to.normalized.y,-1,1))*Mathf.Rad2Deg,-14,33);
    }
    void StopTrial(){
        if(trial!=null && !trial.ForestRun)kin?.OnStage(trial.Island,false);
        trialStage?.Dispose();
        trialStage=null;trial=null;trialButton=Move.None;trialBack=false;
    }
    void LeaveTrial(bool complete){
        var game=trial;
        StopTrial();velocity=Vector3.zero;travelSpeed=up=0;
        if(complete && !game.Replay){
            GrantShore(game.Island,BreezeTrial.Site(game.Island),0,false);
            compass=true;
        }else{
            if(complete)Say(game.Title+"    ·    重游完成");
            else Say(game.Title+"    ·    已离开，可以再来");
            PickLight(current);
        }
    }
    static bool Press(KeyCode key,KeyCode arrow)=>Input.GetKeyDown(key)||Input.GetKeyDown(arrow);
    bool PlayTrial(float dt){
        if(Input.GetKeyDown(KeyCode.R) || uiWantReturn){
            uiWantReturn=false;
            if(trial.Done)LeaveTrial(true);
            Return(home);return true;
        }
        if(trialBack || Input.GetKeyDown(KeyCode.B)){
            LeaveTrial(trial.Done);return true;
        }
        if(trial.ForestRun && (current>=0 && current!=trial.Island ||
            !trial.Done && (p-trial.Gates[trial.Gate]).sqrMagnitude>190*190)){
            LeaveTrial(trial.Done);return true;
        }
        Move move=trialButton;trialButton=Move.None;
        if(Press(KeyCode.A,KeyCode.LeftArrow))move=Move.Left;
        if(Press(KeyCode.D,KeyCode.RightArrow))move=Move.Right;
        if(Press(KeyCode.W,KeyCode.UpArrow))move=Move.Up;
        if(Press(KeyCode.S,KeyCode.DownArrow))move=trial.Island==4?Move.Middle:Move.Down;
        if(Input.GetKeyDown(KeyCode.E))move=Move.Use;
        if(Input.GetKeyDown(KeyCode.G) && trial.CanAsk)move=Move.Hint;
        if(Input.GetKeyDown(KeyCode.Space) && !trial.ForestRun)move=Move.Undo;
        if(trial.ForestRun && move==Move.Use && !trial.Done)FaceGate();
        int pick=Input.GetMouseButtonDown(0) && !trial.ForestRun?trialStage.Pick(view,Input.mousePosition):-1;
        float steer=Mathf.Clamp(Axis(KeyCode.D,KeyCode.A)+Axis(KeyCode.RightArrow,KeyCode.LeftArrow),-1,1);
        if(trial.Island==2 || trial.Island==3){
            if(Input.GetMouseButton(0) && trialStage.Cursor(view,Input.mousePosition,out float aim))
                steer=Mathf.Clamp((aim-trial.X)*7,-1,1);
            if(Input.GetMouseButtonDown(1))move=Move.Use;
        }
        trial.Tick(dt,move,steer,Input.GetKey(KeyCode.F),p,pick);
        if(trial.Sound!=Cue.None && trial.Sound!=Cue.Call && trial.Sound!=Cue.Answer){
            var action=trial.Island switch {
                0=>IslandSound.Fx.Leaves,1=>IslandSound.Fx.Ceramic,
                2=>trial.Sound==Cue.Throw?IslandSound.Fx.Swoop:IslandSound.Fx.Ripple,
                3=>IslandSound.Fx.Cloth,4=>IslandSound.Fx.Bark,
                5=>trial.Sound==Cue.Finish?IslandSound.Fx.Whales:IslandSound.Fx.String,
                _=>IslandSound.Fx.Clock
            };
            CloseSound(action,trial.Sound==Cue.Finish?.27f:.17f);
        }
        switch(trial.Sound){
            case Cue.Miss:bell.PlayOneShot(meadow.stories.DoorKnock,.28f);break;
            case Cue.Turn:PlayUiTone(.11f,1.12f);break;
            case Cue.Throw:bell.PlayOneShot(chime,.18f);break;
            case Cue.Answer:case Cue.Call:
                // Object sounds, each with a different source and silhouette.
                bell.PlayOneShot(trial.Lit==0?meadow.stories.DoorKnock:trial.Lit==1?chime:meadow.stories.BronzeVoice,.48f);
                break;
            case Cue.Spark:bell.PlayOneShot(chime,.38f);break;
            case Cue.Finish:bell.PlayOneShot(meadow.stories.BronzeVoice,.64f);break;
        }
        if(trial.Done && trial.FinishAge>1.24f){LeaveTrial(true);return true;}
        return !trial.ForestRun || trial.Done;
    }
}
