#if VALE_REVIEW
using System.Collections;
using System.IO;
using UnityEngine;

// Only the isolated Windows inspection player can replace these five inputs.
// A held button keeps its history, just as it does in the normal Update loop.
internal static class ReviewControls {
    static KeyCode key,lastKey,other,lastOther;
    static int held,previous;
    static Vector2 movement;
    internal static bool Active {get;private set;}
    internal static bool Focused {get;private set;}
    internal static void Frame(KeyCode next=KeyCode.None,bool left=false,bool right=false,Vector2 delta=default,bool focus=true,KeyCode modifier=KeyCode.None){
        Active=true;Focused=focus;
        previous=held;held=(left?1:0)|(right?2:0);
        lastKey=key;key=next;movement=delta;
        lastOther=other;other=modifier;
    }
    internal static void Stop(){
        Frame();Frame();Active=false;
    }
    internal static bool GetMouseButton(int i)=>Active?(held&(1<<i))!=0:Input.GetMouseButton(i);
    internal static bool GetMouseButtonDown(int i)=>Active?(held&~previous&(1<<i))!=0:Input.GetMouseButtonDown(i);
    internal static bool GetMouseButtonUp(int i)=>Active?(~held&previous&(1<<i))!=0:Input.GetMouseButtonUp(i);
    internal static float GetAxisRaw(string axis)=>Active?(axis=="Mouse X"?movement.x:movement.y):Input.GetAxisRaw(axis);
    internal static bool GetKey(KeyCode k)=>Active?key==k || other==k:Input.GetKey(k);
    internal static bool GetKeyDown(KeyCode k)=>Active?GetKey(k) && lastKey!=k && lastOther!=k:Input.GetKeyDown(k);
}

// Exercise input dispatch, the live controller, rewards and the actual
// preference store in the isolated review player (-windplay).
public sealed partial class IslandGame {
    IEnumerator WindVisit(){
        IEnumerator Tap(KeyCode key){
            ReviewControls.Frame(key);yield return null;
            ReviewControls.Frame();yield return null;
        }
        void Chord(bool guard){
            duel.cadence.Touch(InkCadence.Perfect,false);
            duel.cadence.Touch(InkCadence.Perfect,false);
            ReviewControls.Frame();
            ReviewControls.Frame(KeyCode.Z,modifier:guard?KeyCode.F:KeyCode.None);
            ReadHands(1f/30);ChordKeys();
            ReviewControls.Frame();
        }
        checkingSteps=true;
        try{
            ReviewControls.Frame();
            FieldNeed(CanFight && !duel.Active,"island ready");
            duel.Begin(InkDuel.Roaming,p+Vector3.forward*6,p,Vector3.forward);
            duel.RestoreHearts(1);
            Chord(true);
            FieldNeed(duel.Hearts==2 && !duel.cadence.Full && duel.cadence.Surge==0,"F + Z recovers one heart");
            Chord(false);
            FieldNeed(duel.cadence.Surge>0 && duel.Hearts==2,"Z spends on surge");
            duel.Stop();ResetHands();

            int before=dew.dew;
            EnterSky();
            for(int i=0;i<12;i++)yield return null;
            FieldNeed(aloft && AirBook && caravan!=null,"sky ready");
            yield return Tap(KeyCode.K);
            FieldNeed(skyPanel && skyTab==0,"K opens companion page");
            yield return Tap(KeyCode.RightArrow);
            yield return Tap(KeyCode.Alpha2);
            yield return Tap(KeyCode.G);
            FieldNeed(skyPanel && skyTab==1 && dew.hideSkyTrace && dew.skySail==1 && !ride.Active,"trim and replay controls");
            yield return Tap(KeyCode.G);
            yield return Tap(KeyCode.Return);
            for(int i=0;i<760 && ride.Active && !ride.Seated;i++)yield return null;
            FieldNeed(!skyPanel && ride.Seated && skyTrip.Active && skyTrip.Id==0,"boarded for first wind");
            yield return Tap(KeyCode.Backspace);
            var start=SkyJourney.Approach(0,p,out _);
            FieldNeed((p-start).magnitude<1 && skyTrip.Step==0 && skyTrip.Trim==SkyJourney.Sail.Turn,"restart before first gate");
            for(int lap=0;lap<2;lap++){
                bool spent=false;
                for(int tick=0;tick<1200 && skyTrip.Active;tick++){
                    bool release=!spent && skyTrip.Feathers>0;
                    ReviewControls.Frame(KeyCode.F,modifier:release?KeyCode.Z:KeyCode.None);
                    yield return null;
                    if(release)spent=skyTrip.Rush>0;
                }
                ReviewControls.Frame();
                FieldNeed(spent && !skyTrip.Active && skyTrip.Result>0,"guided race with gust "+lap);
                var saved=DewLedger.Load();
                FieldNeed(saved.dew==before+SkyJourney.GiftRace && saved.harpTimes[0]>0 && saved.skySail==1,"race paid once "+lap);
                yield return Tap(KeyCode.Backspace);
                FieldNeed(skyTrip.Active && skyTrip.Step==0 && skyTrip.Rush==0 && skyTrip.Ghost!=null &&
                    skyTrip.PriorBest==saved.harpTimes[0],"personal flight restored on retry "+lap);
            }
            yield return Tap(KeyCode.G);
            FieldNeed(!ride.Active && skyTrip.Trace==null && skyTrip.Step==0,"leave saddle");
        }finally{
            checkingSteps=false;ReviewControls.Stop();
        }
    }
}

#if WHEEL_REVIEW
public sealed partial class IslandGame {
    IEnumerator BattleCheck(string root){
        void Thorn(){
            duel.Sparks[24]=new InkDuel.Spark{
                At=p+Vector3.up+Vector3.forward*.81f,Velocity=Vector3.back*5,Life=3,Owner=0
            };
        }
        void Face(Vector3 target){
            var d=target-p;
            face=yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;
            up=travelSpeed=0;velocity=Vector3.zero;pitch=11;
        }
        void Proof(string name)=>RenderProof(Path.Combine(root,name+".png"));
        checkingSteps=true;
        try{
            ReviewControls.Frame();
            FieldNeed(!duel.Active && current==0 && villagers?.Actor!=null,"first island and merchant ready");
            var start=p;var ahead=Quaternion.Euler(0,yaw,0)*Vector3.forward;
            // Approach the moving resident from an unobstructed patch of ground.
            for(int i=0;i<16 && !LocalPrompt;i++){
                var at=villagers.Actor.Foot;
                p=motor.Reset(at+Quaternion.Euler(0,45*(i%8),0)*villagers.Actor.Forward*(i<8?1.95f:1.1f));
                Face(at);
                for(int wait=0;wait<3;wait++)yield return null;
            }
            FieldNeed(LocalPrompt,"in speaking range of the first teacher");
            villageClick=IslandFolk.Choice.Next;
            yield return null;
            FieldNeed(TalkingToLocal,"opened resident conversation");
            ReviewControls.Frame(KeyCode.K);yield return null;
            FieldNeed(CanStudy && LessonPage==1 && dew.Bound(0)==0,"K opens the first scroll with an empty wheel");
            dew.dew=InkManual.Price(1)-1;
            ReviewControls.Frame(KeyCode.Return);yield return null;
            FieldNeed(!dew.Studied(1) && dew.dew==InkManual.Price(1)-1,"refused an underfunded purchase");
            ReviewControls.Frame();yield return null;
            int price=InkManual.Price(1)+InkWeapon.Rack[1].Price;
            dew.dew=price;
            ReviewControls.Frame(KeyCode.Return);yield return null;
            FieldNeed(dew.Studied(1) && dew.Bound(0)==1 && signs[0]==1 && dew.dew==InkWeapon.Rack[1].Price,"first scroll bought and bound");
            ReviewControls.Frame();yield return null;
            ReviewControls.Frame(KeyCode.Return);yield return null;
            FieldNeed(dew.dew==InkWeapon.Rack[1].Price,"no repeat charge");
            ReviewControls.Frame(KeyCode.LeftArrow);yield return null;
            ReviewControls.Frame(KeyCode.Return);yield return null;
            var saved=DewLedger.Load();
            FieldNeed(saved.weapon==1 && saved.OwnWeapon(1) && saved.Bound(0)==1 && saved.dew==0,"sword and scroll survived save / load");
            ReviewControls.Frame(KeyCode.B);yield return null;
            villageClick=IslandFolk.Choice.Leave;
            ReviewControls.Frame();yield return null;
            FieldNeed(!TalkingToLocal && !CanStudy,"left teacher");
            p=motor.Reset(start);
            Face(start+ahead);
            for(int i=0;i<15;i++)yield return null;
            FieldNeed(CanFight && MouseLookCaptured && grounded,"returned to world controls");
            ReviewControls.Frame(left:true);yield return null;
            FieldNeed(primaryFire && signs.Show>0 && signs.Gear.Weapon==1,"left mouse swings the sword outside a duel");
            ReviewControls.Frame();
            for(int i=0;i<26;i++)yield return null;
            BeginClash(0,p+ahead*6);
            duel.Foes[0].Hearts=duel.Foes[0].MaxHearts=100;
            duel.Foes[0].Next=99;
            FieldNeed(duel.Arts.Weapon==1 && duel.Arts.At(0)==1,"loadout carried into duel");
            float age=duel.Age;
            ReviewControls.Frame(right:true);yield return null;
            ReviewControls.Frame(right:true,delta:Vector2.up*7);yield return null;
            FieldNeed(wheel.Open && wheel.Choice==0 && Mathf.Abs(duel.Age-age-2*InkWheel.Rate/30)<.001f &&
                duel.UsedSign==0 && vitals.mana==100,"aim held at 18 percent world speed");
            ReviewControls.Frame(right:true,delta:Vector2.down*7);yield return null;
            ReviewControls.Frame();yield return null;
            FieldNeed(!wheel.Open && vitals.mana==100 && duel.UsedSign==0,"release at center cancels");
            ReviewControls.Frame(right:true);yield return null;
            ReviewControls.Frame(right:true,delta:Vector2.up*6);yield return null;
            ReviewControls.Frame(focus:false);yield return null;
            FieldNeed(!wheel.Open && vitals.mana==100 && duel.UsedSign==0,"loss of focus cancels");
            ReviewControls.Frame(right:true);yield return null;
            ReviewControls.Frame(right:true,delta:Vector2.up*6);yield return null;
            age=duel.Age;
            ReviewControls.Frame();yield return null;
            FieldNeed(duel.UsedSign==1 && signs.Remaining(1)>0 && vitals.mana==100-signs.ManaCost(1) &&
                Mathf.Abs(duel.Age-age-1f/30)<.001f,"up release casts once, pays once, resumes real speed");
            int repeated=0;
            for(int i=0;i<22;i++){
                yield return null;
                if(duel.UsedSign>0)repeated++;
                if(i==4)Proof("Stars");
            }
            FieldNeed(repeated==0 && duel.Foes[0].Hearts<100,"one release landed on the shadow");
            int hp=duel.Hearts;
            float stamina=vitals.energy;
            Thorn();
            ReviewControls.Frame(KeyCode.F);yield return null;
            FieldNeed(duel.Perfect && duel.Parried && duel.Counter>0 && !duel.Shot && duel.Hearts==hp,"fresh F precisely blocked a live projectile");
            ReviewControls.Frame(KeyCode.F,left:true);yield return null;
            FieldNeed(duel.Countered && duel.Shot && duel.Counter==0,"left press spent the precision window");
            for(int i=0;i<26;i++){
                ReviewControls.Frame(KeyCode.F);yield return null;
                if(i==3)Proof("Counter");
            }
            Thorn();yield return null;
            FieldNeed(duel.Blocking && duel.Parried && !duel.Perfect && duel.Counter==0 && duel.Hearts==hp &&
                vitals.energy==stamina,"holding F blocks without energy or another counter");
            ReviewControls.Frame();yield return null;
            var before=p;
            stepKey=KeyCode.D;
            Thorn();
            ReviewControls.Frame(KeyCode.V);yield return null;
            FieldNeed(duel.Evaded && signs.dodge.Invulnerable && duel.Hearts==hp && vitals.energy==stamina-20,
                "V spent 20 and evaded the incoming thorn");
            stepKey=KeyCode.None;
            ReviewControls.Frame();
            for(int i=0;i<12;i++){
                yield return null;
                if(i==3)Proof("Step");
            }
            FieldNeed(!signs.dodge.Invulnerable && Vector3.Distance(p,before)>.35f,"dodge moved then lost immunity");
            Thorn();yield return null;
            FieldNeed(duel.Hearts==hp-1,"damage resumed outside immunity");
            ReviewControls.Frame(left:true);yield return null;
            FieldNeed(duel.Shot && !duel.Countered && duel.UsedSign==0,"normal click in combat");
        }finally{
            checkingSteps=false;stepKey=stepModifier=KeyCode.None;
            ReviewControls.Stop();
        }
    }
}
#endif
#endif
