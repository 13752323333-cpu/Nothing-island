using UnityEngine;
using static UnityEngine.Mathf;

// A press that captured the pointer or crossed an overlay is never a shot.
// The next distinct press can fire immediately, including a very short tap.
internal sealed class InkTrigger {
    bool held;
    float tap;
    internal void Cancel(){held=false;tap=0;}
    internal bool Read(bool down,bool pressed,bool locked,float dt){
        if(!locked){Cancel();return false;}
        held=(held || down) && pressed;
        tap=down?.21f:Max(0,tap-dt);
        return held || tap>0;
    }
    internal void Fired(){tap=0;}
}

public sealed partial class IslandGame {
    readonly InkSigns signs=new InkSigns();
    readonly InkTrigger trigger=new InkTrigger();
    int pressedSign;
    bool primaryFire;
    float heavyFire=-1;
    float shoulder;
    // Ease the lens across the firing shoulder, without changing the
    // direction used for aiming. Never pan through a wall or past the
    // existing obstruction-limited camera boom.
    void HandView(ref Vector3 eye,ref Vector3 focus,float dt){
        if(inkSide!=0 || !HandsFree || sailing || ride.Active){
            shoulder=0;return;
        }
        bool aimed=signs.hold.Held || duel.Active && duel.Wild || signs.Show>1.78f &&
            (signs.Last==0 || InkSigns.Offensive(signs.Last));
        var to=focus-eye;
        float width=aimed?1.12f*InverseLerp(.98f,3.14f,to.magnitude):0;
        shoulder=MoveTowards(shoulder,width,dt*(width>shoulder?6.4f:2.6f));
        if(shoulder<.002f)return;
        var left=Vector3.Cross(to,Vector3.up).normalized;
        if(left.sqrMagnitude<.01f)return;
        shoulder=Min(shoulder,IslandContact.CameraReach(eye,left,shoulder));
        var offset=left*shoulder;
        if(Physics.Linecast(focus,eye+offset,IslandContact.Obstacles,QueryTriggerInteraction.Ignore) ||
           Physics.Linecast(eye+offset,focus,IslandContact.Obstacles,QueryTriggerInteraction.Ignore)){
            shoulder=0;return;
        }
        eye+=offset;focus+=offset;
    }
    void FaceCast(float dt){
        if(!HandsFree || sailing || ride.Active || travelSpeed>1)return;
        if(!signs.hold.Held && (signs.Pulse<=.08f || signs.Last!=0 && !InkSigns.Offensive(signs.Last)))return;
        float goal=yaw;
        if(duel.Active && duel.Target>=0){
            var d=duel.Foes[duel.Target].Position-p;
            if(d.x*d.x+d.z*d.z>.02f)goal=Atan2(d.x,d.z)*Rad2Deg;
        }
        face=MoveTowardsAngle(face,goal,dt*570);
    }
    bool HandsFree=>!PackBlocking && !menu && !journalOpen && !dewOpen && !landscaping && !Visiting && !TalkingToLocal &&
        !study.Showing && !ritual.Talking && !ritual.Performing && !ritual.Raising && !visitShore.Active &&
        trial==null && transfer<0 && !takingPhoto && !passage.Returning && passage.Cover<.01f &&
        !Surfacing && (!deep.Active || !deep.Story.Reading);
    bool CanFaceInk=>HandsFree && !Input.GetKey(KeyCode.LeftAlt) && !Input.GetKey(KeyCode.RightAlt) &&
        !Input.GetKey(KeyCode.O) && !uiWantReturn && !uiWantCross;
    void PrepareHands(){
        signs.Sync(new InkArts(dew));
        self.Signs=signs;
    }
    void ResetHands(){
        trigger.Cancel();signs.ClearField();shoulder=0;primaryFire=false;pressedSign=0;
    }
    void HandClock(float dt){
        signs.Sync(duel.Active?duel.Arts:new InkArts(dew));
        primaryFire=false;heavyFire=-1;pressedSign=0;
        if(!CanFaceInk || !Application.isFocused){trigger.Cancel();signs.hold.Cancel();}
        if(HandsFree){
            signs.echoes.Bind(meadow,clock,this);
            signs.Tick(dt);
        }
    }
    void CheckHudClick(){
        var ev=Event.current;
        if(ev.rawType==EventType.MouseDown && ev.button==0 && (ev.type==EventType.Used || GUIUtility.hotControl!=0))
            trigger.Cancel();
    }
    static int NumberKey(){
        for(int i=0;i<4;i++)
            if(Input.GetKeyDown(KeyCode.Alpha1+i) || Input.GetKeyDown(KeyCode.Keypad1+i))return i;
        return -1;
    }
    void ReadHands(float dt){
        if(dt<=0 || !CanFaceInk || !Application.isFocused || Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Tab) ||
           Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.C) ||
           duel.Active && (duel.Retry>0 || Input.GetKey(KeyCode.B))){
            trigger.Cancel();signs.hold.Cancel();return;
        }
        int slot=NumberKey();
        bool shot=trigger.Read(Input.GetMouseButtonDown(0),Input.GetMouseButton(0),
            MouseLookCaptured && mouseLockGrace<2,dt);
        bool canCharge=MouseLookCaptured && mouseLockGrace<2 && slot<0 &&
            !(duel.Active && (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.G)));
        signs.hold.Read(Input.GetMouseButtonDown(1),Input.GetMouseButton(1),canCharge,dt);
        if(signs.hold.Held || signs.hold.Ready){trigger.Cancel();shot=false;}
        if(signs.hold.Ready && (signs.Interval<=0 || duel.Active && duel.Counter>0))heavyFire=signs.hold.Fill;
        PlayHands(slot,shot);
    }
    void PlayHands(int slot,bool shot){
        pressedSign=slot<0?0:signs.Request(slot);
        if(pressedSign>0 && vitals.mana<signs.ManaCost(pressedSign)){
            Say("法力不足    ·    F3 服药，或使用普通攻击");
            pressedSign=0;
        }
        primaryFire=(shot && signs.Interval<=0 || heavyFire>=0) && pressedSign==0;
        if(!primaryFire && pressedSign==0)return;
        if(duel.Active)return;
        if(CanSeekInk && (primaryFire || InkSigns.Offensive(pressedSign))){
            CheckInkWave();
            FindInk(true);
            if(inkSearch.Aim.Live && CallInk(inkSearch.Aim,true))return;
        }
        var chest=p+Vector3.up;
        var hand=self.Palm(heavyFire<0 && primaryFire?signs.Palm:0);
        if((hand-chest).sqrMagnitude>4)hand=chest;
        var ray=view.transform;
        var aim=(ray.position+ray.forward*(InkSearch.Reach+Vector3.Distance(hand,ray.position))-hand).normalized;
        var arts=new InkArts(dew);
        if(!sailing && !ride.Active){rest=false;opening=0;}
        if(pressedSign>0 && (!arts.Grants(pressedSign) || !vitals.Pay(arts.ManaCost(pressedSign))))return;
        signs.FreeCast(pressedSign,hand,aim,arts,heavyFire);
        if(pressedSign==InkSigns.Dew || pressedSign==InkSigns.Crane &&
            signs.blessings.pair.Joined==InkSigns.Crane)vitals.Mend();
        if(primaryFire){
            trigger.Fired();signs.hold.Cancel();
            StrikeSound(signs.Beat);
        }else SignSound(pressedSign);
    }
    void StrikeSound(int beat){
        bell.PlayOneShot(chime,beat==4?.32f:.205f);
        CloseSound(IslandSound.Fx.Swoop,beat>=3?.24f:.13f,beat switch{1=>1.37f,2=>1.18f,3=>.98f,_=>.71f});
    }
    void PrimaryBeat(){
        trigger.Fired();signs.hold.Cancel();
        signs.rhythm.Land(duel.Beat);
        signs.Performed(0,duel.Fired);
        signs.riposte=duel.Countered;
        StrikeSound(duel.Beat);pulseTime=Time.time;
    }
    void GestureBeat(int id){
        signs.Performed(id,.24f);
        SignSound(id);
    }
    void SignSound(int id){
        if((duel.Active?duel.blessings:signs.blessings).pair.Joined==id)
            CloseSound(IslandSound.Fx.Chimes,.26f,1.39f);
        if(id>InkManual.Bloom){
            var effect=id switch{
                InkSigns.Thunder=>IslandSound.Fx.Thunder,InkSigns.Crane=>IslandSound.Fx.Paper,
                InkSigns.Tide=>IslandSound.Fx.Whales,InkSigns.Dream=>IslandSound.Fx.Wings,
                InkSigns.Ember=>IslandSound.Fx.Fire,InkSigns.Comet=>IslandSound.Fx.Chimes,_=>IslandSound.Fx.Bamboo};
            CloseSound(effect,id==InkSigns.Thunder?.25f:.36f,id==InkSigns.Ember?1.28f:1);
            CloseSound(id==InkSigns.Tide?IslandSound.Fx.Splash:IslandSound.Fx.Swoop,.16f,id==InkSigns.Crane?1.46f:.82f);
            return;
        }
        CloseSound(id==InkSigns.Dew?IslandSound.Fx.Drops:IslandSound.Fx.String,
            .25f,id switch{InkSigns.Stars=>1.37f,InkSigns.Frost=>.78f,InkSigns.Rain=>1.53f,
                InkSigns.Return=>.94f,InkSigns.Dew=>1.14f,_=>1.22f});
        if(InkSigns.Offensive(id) || id==InkSigns.Return)CloseSound(IslandSound.Fx.Swoop,.17f,.97f);
    }
}
