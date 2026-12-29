#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using static UnityEngine.Vector3;
using static UnityEngine.Mathf;

// The normal camera, spirit, mesh effects and IMGUI. No simulated input is
// sent to the OS, no player profile is opened and no transactions are saved.
public sealed partial class IslandGame {
    public static void CaptureWheel(System.Func<Transform,(System.IDisposable lifetime,System.Action bake)> preview,bool reel=false,bool bestiary=false){
        EchoReview.Setup();
        string path=bestiary && !reel?"Build/InkReview":reel?"Build/Photos/Wheel-"+System.DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff"):"Build/WheelReview";
        if(reel)Debug.Log("Wheel folder "+System.IO.Path.GetFullPath(path));
        var panel=EchoPanels.Open(path);
        bool asyncShaders=ShaderUtil.allowAsyncCompilation;
        try{
            ShaderUtil.allowAsyncCompilation=false;
            var owner=new GameObject("Combat inspection");
            owner.SetActive(false);
            var game=owner.AddComponent<IslandGame>();
            game.WheelShots(panel,preview,reel,bestiary);
        }finally{
            ShaderUtil.allowAsyncCompilation=asyncShaders;
            panel.Finish();
        }
    }
    void WheelShots(EchoPanels panel,System.Func<Transform,(System.IDisposable lifetime,System.Action bake)> preview,bool reel,bool bestiary){
        meadow=new Meadow();
        view=new GameObject("Lens").AddComponent<Camera>();view.enabled=false;
        view.aspect=1280f/720;view.fieldOfView=47;view.nearClipPlane=.066f;view.farClipPlane=1160;
        view.clearFlags=CameraClearFlags.Skybox;
        rain=new RainStory(false,127);
        ritual=new RainRitual(rain);
        using var art=new DewCraft();craft=art;dress=new DewDress();
        using var family=new ShoreKin();kin=family;kin.Bind(meadow,-1,rain);
        using var fx=new WindMotes();
        using var masks=new InkMasks();
        self=new Spirit(meadow);self.Casting=duel;
        var skin=preview(self.root);
        using var lifetime=skin.lifetime;
        var tr=view.transform;
        dew=new DewLedger{dew=600};
        for(int i=0;i<7;i++){
            dew.Study(i,InkManual.Lesson(i));
            if(i!=6)dew.Study(i,InkManual.Sequel(i));
            if(i!=3)dew.BuyWeapon(i,i+1);
        }
        dew.EquipWeapon(InkWeapon.Sword);
        dew.BindScroll(0,InkSigns.Thunder);dew.BindScroll(1,InkSigns.Crane);
        dew.BindScroll(2,InkManual.Bloom);dew.BindScroll(3,InkSigns.Frost);
        PrepareHands();
        clock=11;current=0;home=0;
        p=meadow.chart.Home(0)+right*3.41f;
        p.y=Max(meadow.chart.Floor(p,out _),meadow.pools.FlightFloor(p));
        float dt=1f/60;
        var anchor=p;
        var origin=anchor+forward*6.78f;
        void Begin(int mood=InkMood.Envy){
            p=anchor;
            signs.ClearField();signs.Sync(new InkArts(dew));
            duel.Begin(InkDuel.Roaming,origin,p,forward,signs.Gear,mood);
            duel.Carry(signs);
        }
        void Pose(){
            self.Put(p,0,0,0,clock,p.y);
            tr.position=anchor+new Vector3(-2.1f,2.41f,-4.95f);
            if(reel)tr.position+=(p-anchor)*.64f;
            tr.LookAt(anchor+Vector3.up*1.41f+forward*2.51f+(reel?(p-anchor)*.43f:Vector3.zero));
        }
        void Frame(bool guard=false,bool strike=false,int id=0){
            clock+=dt;signs.Tick(dt);
            if(signs.dodge.Active)p+=signs.dodge.Motion(dt)*dt;
            duel.Step(dt,p,forward,strike,guard,false,strike,self.Palm(0),id,signs.dodge.Invulnerable);
            if(duel.Shot){
                signs.rhythm.Land(duel.Beat);signs.Performed(0,duel.Fired);signs.riposte=duel.Countered;
            }
            CommitGesture();
            Pose();
            signs.dodge.Tick(dt);
        }
        void Picture(string label,System.Action ui=null){
            meadow.wake.Tick(clock,dt,p,false,zero);
            meadow.Step(clock,tr,p,262143,0);
            masks.Show(duel,p,tr.position);
            fx.Draw(meadow,kin,rain,p,tr,clock,dt,0,false,zero,true,false,zero,-1,-1,false,
                fight:duel,player:self);
            fx.Validate();skin.bake();
            panel.Capture(label,view,()=>{
                if(text==null)Styles();
                if(ui!=null){ui();return;}
                DrawVitals();DrawClash(1280,720);HandBar(1280,720,true);
                if(wheel.Open)DrawWheel(1280,720);
            },reel);
        }
        try{
            Physics.SyncTransforms();
            if(bestiary){
                BeastShots(anchor,tr,Pose,Frame,Picture,reel);
                return;
            }
            if(reel){
                // Fixed-step capture using the actual camera, time scale, hand
                // controls and combat simulation. No windows receive key events.
                int index=0;
                void Expose()=>Picture((index++).ToString("D5"));
                void ResetScene(){
                    Begin();dt=1/30f;
                    for(int i=0;i<duel.Count;i++)duel.Foes[i].Next=5;
                    for(int i=0;i<12;i++)Frame();
                }
                void Incoming(){
                    duel.Sparks[0]=new InkDuel.Spark{At=p+Vector3.up+forward*5,Owner=0,Velocity=-forward*6,Life=3};
                }
                ResetScene();
                for(int i=0;i<90;i++){
                    int slot=wheel.Read(true,i==12,i>=12 && i<51,i==51,i>=19 && i<35?Vector2.up*7:default,1/30f);
                    dt=wheel.Scale/30;
                    signs.hold.Read(i==12,wheel.Open,true,1/30f);
                    if(slot>=0)PlayHands(slot,false);
                    Frame(id:slot>=0?pressedSign:0);
                    if(i==51 && (duel.UsedSign!=InkSigns.Thunder || vitals.mana!=80))
                        throw new System.InvalidOperationException("Recorded release");
                    Expose();
                }
                ResetScene();Incoming();
                for(int i=0;i<75;i++){
                    Frame(i>=16 && i<=38,i==38);
                    if(i==24 && duel.Counter<=0 || i==38 && !duel.Countered)
                        throw new System.InvalidOperationException("Recorded counter");
                    Expose();
                }
                ResetScene();Incoming();
                for(int i=0;i<45;i++){
                    if(i==19)signs.dodge.Begin(vitals,signs.Gear,right,p);
                    Frame();
                    if(i==24 && (duel.Hearts!=3 || vitals.energy!=80))
                        throw new System.InvalidOperationException("Recorded evade");
                    Expose();
                }
                for(int id=1;id<=InkWeapon.Count;id++){
                    dew.BuyWeapon(id-1,id);dew.EquipWeapon(id);
                    ResetScene();
                    for(int i=0;i<36;i++){Frame(strike:i==3);Expose();}
                }
                Debug.Log("Wheel film passed "+index+" frames");
                return;
            }
            Begin();for(int i=0;i<64;i++)Frame();
            Picture("Field");
            signs.hold.Read(true,true,true,.28f);
            wheel.Read(true,true,true,false,default,dt);
            Picture("Center");
            wheel.Read(true,false,true,false,Vector2.up*90,dt);
            Picture("Ready");
            wheel.Read(true,false,true,false,Vector2.down*200,dt);
            Picture("Petals");
            signs.Performed(InkSigns.Crane,.24f);
            wheel.Read(true,false,true,false,new Vector2(138,110),dt);
            Picture("Cooldown");
            wheel.Read(true,false,true,false,new Vector2(-242,0),dt);
            vitals.mana=10;
            Picture("LowMana");
            wheel.Cancel();signs.hold.Cancel();
            wheel.Read(true,true,true,false,default,dt);
            wheel.Read(true,false,true,false,Vector2.up*98,dt);
            int release=wheel.Read(true,false,false,true,default,dt);
            vitals.mana=100;
            PlayHands(release,false);
            Frame(id:pressedSign);
            if(duel.UsedSign!=InkSigns.Thunder || vitals.mana!=80)throw new System.InvalidOperationException("Thunder release");
            for(int i=0;i<18;i++)Frame();
            Picture("Thunder");
            vitals.mana=100;
            bookPage=BookPage.Signs;
            Picture("Paused",Book);
            bookPage=BookPage.Closed;
            Begin();
            for(int i=0;i<56;i++)Frame(true);
            Picture("Guard");
            for(int i=0;i<8;i++)Frame();
            duel.Sparks[0]=new InkDuel.Spark{At=p+Vector3.up+forward*.8f,Owner=0,Velocity=-forward*6,Life=3};
            for(int i=0;i<7;i++)Frame(true);
            if(duel.Counter<=0)throw new System.InvalidOperationException("Counter unavailable");
            Picture("Perfect");
            Frame(true,true);
            if(!duel.Countered)throw new System.InvalidOperationException("Counter missed");
            for(int i=0;i<8;i++)Frame();
            Picture("Riposte");
            Begin();
            for(int i=0;i<46;i++)Frame();
            signs.dodge.Begin(vitals,signs.Gear,right,p);
            for(int i=0;i<8;i++)Frame();
            Picture("Dodge");
            for(int i=1;i<=InkWeapon.Count;i++){
                dew.BuyWeapon(i-1,i);dew.EquipWeapon(i);
                Begin();for(int j=0;j<33;j++)Frame();
                Frame(strike:true);for(int j=0;j<7;j++)Frame();
                Picture("Strike"+i);
            }
            duel.Stop();p=anchor;Pose();
            dew.weapons&=~(1<<InkWeapon.Twins);
            dew.EquipWeapon(InkWeapon.Sword);
            bookPage=BookPage.Signs;FocusSign(2);
            void Book(){DrawBookBar(BookBar(1280,720),1);SignPage(30,116,1);}
            Picture("Book",Book);
            TurnVolume(true);Picture("Next",Book);
            OpenWeapons();weaponChoice=InkWeapon.Hammer;
            Picture("Gear",Book);
            bookPage=BookPage.Closed;
            dew=new DewLedger{dew=15};
            signs.ClearField();signs.Sync(new InkArts(dew));
            wheel.Read(true,true,true,false,default,dt);
            Picture("Empty",()=>{DrawVitals();DrawWheel(1280,720);});
            wheel.Cancel();
            villagers=new IslandFolk();lessonHost=4;villagers.ShowBench(lessonHost);
            void Shop(){DrawLesson(1280,720);}
            lessonTab=0;Picture("Offer",Shop);
            lessonTab=1;Picture("Locked",Shop);
            dew.dew=120;
            lessonTab=2;Picture("Forge",Shop);
            Debug.Log("Wheel review passed, combat, four sectors, seven weapons, shop and loadout");
        }finally{
            IslandResources.Free(wheelInlay);
            DestroyImmediate(view.gameObject);
        }
    }
}
internal sealed partial class IslandFolk {
    internal void ShowBench(int who){Index=who;Showing=Page.Welcome;}
}
#endif
