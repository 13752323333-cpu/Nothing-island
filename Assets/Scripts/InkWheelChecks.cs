#if UNITY_EDITOR
using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

internal static class InkWheelChecks {
    static void Check(bool pass,string test){
        if(!pass)throw new System.InvalidOperationException("Wheel: "+test);
    }
    internal static void Run(){
        Check(Application.isBatchMode,"batch only");
        Trade();Relics();Wall();IslandGame.CheckWheelRelease();
        foreach(float dt in new[]{.06f,1/24f,1/30f,1/60f,1/120f,1/165f}){
            Input(dt);
            Defense(dt);
            Evade(dt);
            for(int weapon=0;weapon<=InkWeapon.Count;weapon++)Arm(weapon,dt);
        }
        Debug.Log("Wheel passed: paid skills, weapons, relics, saves, 4 directions, dodge, sustained guard and deliberate counter at 6 frame steps.");
    }
    static void Trade(){
        var d=new DewLedger();
        Check(new InkArts(d).Weapon==0 && d.OwnWeapon(0) && !d.BuyWeapon(-1,0),"unarmed");
        for(int i=0;i<7;i++){
            int id=i+1;
            int cost=InkWeapon.Rack[id].Price;
            d.dew=cost-1;
            Check(!d.BuyWeapon(i,id) && d.dew==cost-1 && !d.EquipWeapon(id),"cannot overdraw or equip missing weapon");
            d.dew=cost;
            Check(!d.BuyWeapon((i+1)%7,id) && d.BuyWeapon(i,id) && d.dew==0,"exact payment");
            Check(d.EquipWeapon(id) && new InkArts(d).Weapon==id,"equipped");
            d.dew=cost;
            Check(!d.BuyWeapon(i,id) && d.dew==cost,"no repeat weapon");
            int first=InkManual.Lesson(i);
            int next=InkManual.Sequel(i);
            d.dew=100;
            Check(!d.Study(i,next) && d.dew==100,"prerequisite");
            foreach(int skill in new[]{first,next}){
                int price=InkManual.Price(skill);
                d.dew=price-1;
                Check(price>0 && !d.Study(i,skill) && !d.Studied(skill) && d.dew==price-1,"tuition not met");
                d.dew=2*price;
                Check(!d.Study((i+1)%7,skill) && d.Study(i,skill) && !d.Study(i,skill) && d.dew==price,
                    "one payment per scroll");
            }
            var copy=DewLedger.Decode(JsonUtility.ToJson(d));
            Check(copy.weapon==id && copy.weapons==d.weapons && copy.scrollSlots==d.scrollSlots &&
                copy.learnedScrolls==d.learnedScrolls && copy.dew==d.dew,"reload purchase");
        }
        Check(d.scrollSlots==0x9281 && !new InkArts(d).CanBloom,"full wheel never replaced");
        d.BindScroll(3,InkManual.Bloom);
        var expected=d.scrollSlots;
        d.dew=999;
        for(int i=0;i<12;i++){
            int id=IslandItems.Wear+i;
            Check(d.Exchange(VillageMarket.Seller(id),id,false)==null && d.Wear(i),"relic");
            var art=new InkArts(d);
            Check(art.Has(i) && art.Weapon==7 && art.CanBloom && expected==d.scrollSlots,"gear and wheel independent");
        }
        d.EquipWeapon(0);
        Check(new InkArts(d).Weapon==0 && d.scrollSlots==expected && new InkArts(d).Has(11),"unarm only");
        d.weapons=-1;d.weapon=40;
        d=DewLedger.Decode(JsonUtility.ToJson(d));
        Check(d.weapon==0 && d.weapons==254 && !d.EquipWeapon(-1) && !d.EquipWeapon(8),"corrupt rack");
        d.weapons=2;d.weapon=7;
        Check(new InkArts(d).Weapon==0 && DewLedger.Decode(JsonUtility.ToJson(d)).weapon==0,"unowned weapon fallback");
        var old=DewLedger.Decode("{\"learnedScrolls\":254,\"scrollSlots\":17185}");
        Check(old.Studied(7) && old.BindScroll(1,7) && new InkArts(old).CanBloom && old.weapon==0,"old lotus preserved");
    }
    static void Input(float dt){
        var w=new InkWheel();
        int Press()=>w.Read(true,true,true,false,Vector2.up*98,dt);
        int Steer(Vector2 offset)=>w.Read(true,false,true,false,offset,dt);
        int Release()=>w.Read(true,false,false,true,default,dt);
        Check(Release()==-1 && !w.Open && w.Scale==1,"foreign release");
        Check(Press()==-1 && w.Open && w.Scale==.18f && Release()==-1 && w.Scale==1,"neutral tap");
        for(int i=0;i<4;i++){
            var axis=InkWheel.Axes[i];
            Press();Steer(axis*26);Check(w.Choice==-1,"dead zone");
            Steer(axis*42);Check(w.Choice==i,"correct side");
            Steer(InkWheel.Axes[(i+1)%4]*69);Check(w.Choice==i,"stable at diagonal");
            Check(Release()==i && Release()==-1 && w.Scale==1,"one shot per release");
            Press();Steer(axis*490);Steer(-axis*InkWheel.Reach);
            Check(Release()==-1,"recentre");
            Press();Steer(axis*50);
            Check(w.Read(false,false,false,true,default,dt)==-1 && !w.Open && w.Scale==1,"focus, menu or guard");
            Steer(axis*55);Check(Release()==-1,"must press again");
            Press();Steer(axis*80);
            Check(w.Read(true,false,false,false,default,dt)==-1 && !w.Open,"missing release");
        }
        var sim=new InkDuel();var p=up*172;
        sim.Begin(0,p+forward*6,p,forward);
        Press();
        for(int i=0;i<30;i++)sim.Step(dt*w.Scale,p,forward,false,false,false);
        Check(Abs(sim.Age-dt*30*.18f)<.00001f && Abs(sim.Foes[0].Next-(2.8f-sim.Age))<.001f,"world slowdown");
        Release();
        float before=sim.Age;
        sim.Step(dt*w.Scale,p,forward,false,false,false);
        Check(Abs(sim.Age-before-dt)<.00001f,"clock resumes");
    }
    static void Thorn(InkDuel d,int k=0){
        d.Sparks[k]=new InkDuel.Spark{At=up*173+forward*.84f,Velocity=-forward*5,Life=3,Owner=0};
    }
    static void Defense(float dt){
        var d=new InkDuel();var p=up*172;
        void Start(){
            d.Begin(0,p+forward*7,p,forward);
            d.Foes[0].Hearts=100; d.Foes[0].Next=99;
        }
        Start();Thorn(d);
        d.Step(dt,p,forward,false,true,false);
        Check(d.Perfect && d.Parried && d.Counter>0 && !d.Shot,"opens without automatic attack");
        d.Step(dt,p,forward,true,true,false);
        Check(!d.Countered && !d.Shot && d.Counter>0,"held attack cannot spend");
        d.Step(dt,p,forward,true,true,false,pressed:true);
        Check(d.Countered && d.Shot && d.Counter==0 && d.Sparks[0].Power==6,"full counter");
        d.Step(dt,p,forward,true,true,false,pressed:true);
        Check(!d.Shot && !d.Countered,"single counter");
        for(int i=0;i<3/dt;i++){
            Thorn(d,3);
            d.Step(dt,p,forward,false,true,false);
            Check(d.Blocking && !d.Perfect && d.Parried && d.Counter==0 && d.Hearts==3,"sustain past former cooldown");
        }
        Thorn(d);d.Step(dt,p,forward,false,false,false);
        Check(!d.Parried && d.Hearts==2,"immediate guard release");
        Start();d.Step(dt,p,forward,false,true,false);
        d.Step(dt,p,forward,false,false,false);
        Thorn(d);d.Step(dt,p,forward,false,true,false);
        Check(d.Parried && !d.Perfect && d.Counter==0,"rapid repress");
        Start();Thorn(d);d.Step(dt,p,forward,false,true,false,guardPress:false);
        Check(d.Parried && d.Counter==0,"held across overlay");
        Start();Thorn(d);d.Step(dt,p,forward,false,true,false);
        for(int i=0;i<1.13f/dt;i++)d.Step(dt,p,forward,false,false,false);
        d.Step(dt,p,forward,true,false,false,pressed:true);
        Check(d.Shot && !d.Countered && d.Beat==1,"counter expires");
        var book=new DewLedger{dew=100};
        book.Study(1,InkSigns.Return);
        d.Begin(0,p+forward*7,p,forward,new InkArts(book));
        d.Step(dt,p,forward,false,false,false,sign:InkSigns.Return);
        Thorn(d);d.Step(dt,p,forward,false,false,false);
        Check(d.Parried && d.Sparks[0].Returned && !d.Perfect && d.Counter==0,"scroll never earns counter");
    }
    static void Relics(){
        var d=new InkDuel();
        var book=new DewLedger{dew=999};
        var body=new TravelerVitals{energy=38,mana=55};
        var dash=new InkDodge();
        void Wear(params int[] items){
            foreach(int item in items){
                int id=IslandItems.Wear+item;
                if(!book.Has(item))Check(book.Exchange(VillageMarket.Seller(id),id,false)==null,"relic trade");
                Check(book.Wear(item),"equip accessory");
            }
            d.Begin(0,up*172+forward*7,up*172,forward,new InkArts(book));
        }
        void Act(bool f=false,bool evade=false,bool attack=false){
            d.Step(.02f,up*172,forward,attack,f,false,pressed:attack,evading:evade);
            body.Record(d);
        }
        Wear(0,5,6,9);
        Check(dash.Begin(body,d.Arts,forward) && body.energy==23,"bracelet dodge cost");
        Thorn(d);Act(evade:true);
        Check(d.Evaded && body.mana==59 && d.Petals==1,"dodge resource passives");
        Thorn(d);Act(f:true);
        Check(body.energy==33 && d.Perfect,"precision recovery");
        for(int i=0;i<40;i++)Act(f:true);
        Thorn(d);Act(f:true);
        Check(body.energy==33,"sustain costs no stamina and gives no precision reward");
        Wear(1,4,7,10);
        dash.Clear();dash.Begin(body,d.Arts,forward);
        Check(dash.Cooldown<InkDodge.Delay && d.Arts.ParryWindow>.26f,"faster evade, longer parry");
        Thorn(d);Act(f:true);
        Check(d.Petals==2,"guard and precision petals capped");
        Wear(2,3,8,11);
        Check(d.Arts.EvadeTime==.33f && d.Arts.GuardRecovery==.4f && d.Arts.Riposte==8,"combat stats");
        Thorn(d);Act(f:true);Act(f:true,attack:true);
        Check(d.Countered && d.Lull==1,"counter stun");
    }

    static void Wall(){
        var root=new GameObject("Dodge collision test");
        var wall=new GameObject("Thin wall"){layer=IslandContact.Layer};
        var floor=new GameObject("Footing"){layer=IslandContact.Layer};
        var start=up*163;
        try{
            wall.transform.position=start+up+right*2;
            wall.AddComponent<BoxCollider>().size=new Vector3(.09f,9,40);
            floor.transform.position=start+down*.25f;
            floor.AddComponent<BoxCollider>().size=new Vector3(38,.5f,40);
            var motor=new SpiritMotor(root.transform,EchoReview.Pools());
            Physics.SyncTransforms();
            foreach(int arm in new[]{InkWeapon.Sword,InkWeapon.Twins,InkWeapon.Spear,InkWeapon.Hammer}){
                var from=start+up;
                Check(InkReach.Touches(arm,1,from,right,from+right*1.63f,.31f),"open swing");
                Check(!InkReach.Touches(arm,1,from,right,from+right*2.64f,.31f),"closed swing");
            }
            foreach(float dt in new[]{.06f,1/30f,1/120f}){
                var fight=new InkDuel();
                fight.Begin(0,start+right*4,start,right,InkArts.Replica(InkWeapon.Bow));
                var target=fight.Foes[0];
                target.Position=start+up+right*4;
                target.Next=99;target.Charging=true;
                fight.Sparks[1]=new InkDuel.Spark{At=target.Position,Velocity=left*17,Life=2};
                for(int f=0;f*dt<.5f;f++)fight.Step(dt,start,right,f==0,false,false);
                Check(fight.Hearts==3 && target.Hearts==target.MaxHearts &&
                    fight.Sparks[0].Life<=0 && fight.Sparks[1].Life<=0,"wall stops arrow and dart");
                foreach(int weapon in new[]{InkWeapon.Staff,InkWeapon.Fan}){
                    fight.Begin(0,start+right*4,start,right,InkArts.Replica(weapon));
                    target.Position=start+up+right*4;target.Next=99;target.Charging=true;
                    fight.Sparks[0]=new InkDuel.Spark{At=start+up+right*.55f,Velocity=left*6,Life=2};
                    fight.Step(dt,start,right,false,true,false);
                    fight.Step(dt,start,right,true,true,false,true);
                    Check(fight.Countered,"counter launched");
                    while(fight.Age<.53f)fight.Step(dt,start,right,false,false,false);
                    Check(fight.Grace==0 && fight.Guard==0 && target.Hearts==target.MaxHearts,"no reward through wall");
                }
                for(int mode=0;mode<4;mode++){
                    var place=start+(mode==0?zero:up*1.8f);
                    bool land=mode==0;
                    var p=motor.Reset(place,land);
                    float vertical=0;
                    var dash=new InkDodge();
                    dash.Begin(new TravelerVitals(),default,right,p);
                    while(dash.Active){
                        var speed=dash.Motion(dt);
                        if(mode==0)p=motor.Move(speed,dt,false,false,ref land,ref vertical);
                        if(mode==1)p=motor.Glide(speed,dt,false,false,ref land,ref vertical);
                        if(mode==2)p=motor.Dive(ref speed,dt);
                        if(mode==3)p=motor.Displace(speed*dt);
                        dash.Tick(dt);
                    }
                    Check(p.x>1.28f && p.x<1.55f,"capsule stopped at obstacle "+mode+" step "+dt+" got "+p);
                }
            }
        }finally{
            Object.DestroyImmediate(root);Object.DestroyImmediate(wall);Object.DestroyImmediate(floor);
        }
    }
    static void Evade(float dt){
        var d=new InkDuel();var p=up*172;
        var body=new TravelerVitals{energy=19};
        var dash=new InkDodge();
        Check(!dash.Begin(body,default,right) && body.energy==19 && !dash.Active,"insufficient energy");
        body.energy=40;
        Check(dash.Begin(body,default,right+up) && dash.Invulnerable && body.energy==20,"dodge payment");
        Check(!dash.Begin(body,default,left) && body.energy==20,"no overlap");
        d.Begin(0,p+forward*6,p,forward);
        float t=0;var shift=zero;
        for(int i=0;i<.8f/dt;i++){
            if(Abs(t-.25f)>.0001f)Check(dash.Invulnerable==(t<.25f),"i-frame duration");
            if(t<.19f || t>.28f && d.Hearts==3){
                Thorn(d);
                d.Step(dt,p,forward,false,false,false,evading:dash.Invulnerable);
                if(t<.19f)Check(d.Evaded && d.Hearts==3 && !d.Parried && d.Counter==0,"invulnerable");
            }
            shift+=dash.Motion(dt)*dt;dash.Tick(dt);t+=dt;
        }
        Check(d.Hearts==2 && !dash.Active && dash.Recovery==0 && (shift-right*InkDodge.Range).magnitude<.001f,
            "frame-independent distance and recovery");
        Check(dash.Begin(body,default,zero) && body.energy==0 && dash.Direction==back,"exact energy");
        body.Tick(.1f,false,false);
        Check(body.energy==0,"stamina recovery delay");
        dash.Clear();Check(!dash.Active && !dash.Invulnerable,"reset");
    }
    static void Arm(int weapon,float dt){
        var book=new DewLedger{dew=500};
        if(weapon!=0){
            Check(book.BuyWeapon(weapon-1,weapon) && book.EquipWeapon(weapon),"load weapon");
        }
        var gear=new InkArts(book);
        var d=new InkDuel();var p=up*172;
        void Begin(){
            d.Begin(0,p+forward*8,p,forward,gear);
            d.Foes[0].Hearts=100;d.Foes[0].Next=99;
        }
        Begin();
        int n=0;
        for(int i=0;i<5/dt && n<3;i++){
            d.Step(dt,p,forward,true,false,false);
            if(!d.Shot)continue;
            n++;
            Check(d.Beat==n && Abs(d.Fired-InkRhythm.Delay(gear,n))<.0001f,"weapon cadence");
            int count=0;
            foreach(var dart in d.Sparks){
                if(dart.Life<=0 || !dart.Friendly || dart.Life<4.5f-dt-.001f)continue;
                count++;
                if(!dart.Swing)Check(dart.Power==gear.Arm.Damage(n),"weapon damage");
            }
            Check(count==1+InkWeapon.Extra(weapon,n),"attack shape "+weapon+" / "+n);
        }
        Check(n==3,"completed pattern");
        Begin();
        for(int i=0;i<.8f/dt;i++)d.Step(dt,p,forward,false,true,false);
        Thorn(d);Thorn(d,1);
        d.Sparks[1].At=p+up+forward*2.5f;
        d.Step(dt,p,forward,false,true,false);
        Check(!d.Perfect && d.Hearts==3 && d.Parried && d.Counter==0,"block");
        Check((weapon==InkWeapon.Sword)==d.Sparks[0].Returned,"sword reflection");
        Check((weapon==InkWeapon.Fan)==(d.Sparks[1].Life<=0),"fan sweep");
        Check(d.Petals==(weapon==InkWeapon.Hammer?1:0),"hammer guard");
        Begin();d.RestoreHearts(1);Thorn(d);
        d.Step(dt,p,forward,false,true,false);
        Check(d.Perfect && d.Counter==gear.CounterTime && d.Hearts==(weapon==InkWeapon.Staff?2:1),"precision effect");
        Check((weapon==InkWeapon.Sword || weapon==InkWeapon.Spear)==d.Sparks[0].Returned,"spear return");
        d.Step(dt,p,forward,true,true,false,pressed:true);
        Check(d.Shot && d.Countered && d.Fired==(weapon==InkWeapon.Twins?.25f:.47f),"counter timing");
        bool seen=false;
        foreach(var dart in d.Sparks)seen|=dart.Heavy && dart.Power==gear.Riposte;
        Check(seen,"weapon counter power");
    }
}

public sealed partial class IslandGame {
    // Use the same input, cost and cooldown paths as an interactive duel.
    // Leave the component inactive so no save, camera or cursor is touched.
    internal static void CheckWheelRelease(){
        var host=new GameObject("Wheel release test");
        host.SetActive(false);
        try{host.AddComponent<IslandGame>().ReleaseCases();}
        finally{DestroyImmediate(host);}
    }
    void ReleaseCases(){
        const float step=1f/60;
        void Confirm(bool ok,string name){
            if(!ok)throw new System.InvalidOperationException("Wheel release: "+name);
        }
        dew=new DewLedger{dew=900};
        for(int i=0;i<7;i++){
            dew.Study(i,InkManual.Lesson(i));
            dew.Study(i,InkManual.Sequel(i));
        }
        var at=Vector3.up*210;
        var aim=Vector3.forward;
        void StartRound(){
            signs.ClearField();
            signs.Tick(20);
            signs.Sync(new InkArts(dew));
            duel.Begin(0,at+aim*7,at,aim,signs.Gear);
            duel.Carry(signs);
            duel.Foes[0].Hearts=100;
            vitals.mana=100;
        }
        void Stroke(int position,bool cancel=false){
            primaryPressed=primaryFire=false;pressedSign=0;
            wheel.Read(true,true,true,false,default,step);
            wheel.Read(true,false,true,false,InkWheel.Axes[position]*87,step);
            int selected=wheel.Read(true,false,false,true,
                cancel?-InkWheel.Axes[position]*87:default,step);
            if(selected>=0)PlayHands(selected,false);
            duel.Step(step,at,aim,primaryFire,false,false,primaryPressed,at+Vector3.up,pressedSign);
            CommitGesture();
        }
        for(int position=0;position<4;position++){
            dew.BindScroll(position,0);
            StartRound();
            Stroke(position);
            Confirm(duel.UsedSign==0 && !duel.Shot && vitals.mana==100,"empty");
            for(int id=1;id<=InkSigns.Count;id++){
                dew.BindScroll(position,id);
                StartRound();
                int cost=signs.ManaCost(id);
                Confirm(cost>0 && signs[position]==id,"equipped");
                Stroke(position,true);
                Confirm(duel.UsedSign==0 && !duel.Shot && signs.Remaining(id)==0 && vitals.mana==100,"cancel");
                if(id==InkManual.Bloom){
                    Stroke(position);
                    Confirm(duel.UsedSign==0 && !duel.Blossomed && vitals.mana==100,"petals required");
                    for(int n=0;n<4;n++){
                        duel.Sparks[0]=new InkDuel.Spark{Life=3,At=duel.Foes[0].Position,Owner=0,Friendly=true,Power=1};
                        duel.Step(step,at,aim,false,false,false);
                    }
                    Confirm(duel.Ready,"lotus armed");
                }
                vitals.mana=cost-1;
                Stroke(position);
                Confirm(duel.UsedSign==0 && vitals.mana==cost-1 && signs.Remaining(id)==0,"no overdraft");
                vitals.mana=cost;
                Stroke(position);
                Confirm(duel.UsedSign==id && vitals.mana==0 && signs.Remaining(id)>0 &&
                    duel.Blossomed==(id==InkManual.Bloom),"release once "+id);
                vitals.mana=100;
                Stroke(position);
                Confirm(duel.UsedSign==0 && vitals.mana==100 && !duel.Shot,"cooldown");
            }
        }
        dew.BindScroll(0,InkSigns.Crane);
        StartRound();
        for(int k=0;k<duel.Sparks.Length;k++)
            duel.Sparks[k]=new InkDuel.Spark{At=at+aim*11,Owner=0,Life=3};
        Stroke(0);
        Confirm(duel.UsedSign==0 && vitals.mana==100 && signs.Remaining(InkSigns.Crane)==0,"full volley");
        duel.Stop();
        dew=null;
        Debug.Log("Wheel release passed: 56 spell and sector combinations, empty, cancelled, low mana, lotus, cooldown, saturated projectiles.");
    }
}
#endif
