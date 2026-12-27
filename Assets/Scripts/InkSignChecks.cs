#if UNITY_EDITOR
using UnityEngine;
using static InkDuel;

public sealed partial class IslandGame {
    // Run in isolation. No PlayerPrefs, save files, camera or live animals
    // are read or changed by this fixture.
    public static void CheckHands(){
        if(!Application.isBatchMode)throw new System.InvalidOperationException("Use batch mode.");
        int checks=0,fights=0;
        void Expect(bool value,string name){
            checks++;
            if(!value)throw new System.InvalidOperationException("Hand test: "+name);
        }
        var p=Vector3.up*172;
        var gaze=Vector3.forward;
        var chest=p+Vector3.up;
        var s=new InkSigns();
        var input=new InkTrigger();
        InkArts Wear(params int[] styles){
            var d=new DewLedger{dew=999};
            foreach(int style in styles){
                int id=IslandItems.Wear+style;
                Expect(d.Exchange(VillageMarket.Seller(id),id,false)==null && d.Wear(style),"trade and wear");
            }
            return new InkArts(DewLedger.Decode(JsonUtility.ToJson(d)));
        }
        for(int slot=0;slot<4;slot++)Expect(s.Request(slot)==0 && s.Miss==slot,"no starter skills");
        var prices=new System.Collections.Generic.HashSet<int>();
        var cooldowns=new System.Collections.Generic.HashSet<int>();
        var costs=new System.Collections.Generic.HashSet<int>();
        int total=0;
        for(int style=0;style<12;style++){
            var single=Wear(style);
            s.Sync(single);
            int sign=s[style/3],price=VillageMarket.Price(IslandItems.Wear+style);
            var jewel=single.Equipped(sign);
            Expect(price>0 && price==jewel.Price && prices.Add(price),"unique price");
            Expect(jewel.Seconds>0 && cooldowns.Add(jewel.Seconds),"unique cooldown");
            var meter=new TravelerVitals{mana=jewel.Mana-1};
            Expect(jewel.Mana>0 && costs.Add(jewel.Mana) && !meter.Pay(s.ManaCost(sign)),"unique mana and no overdraft");
            meter.mana++;
            Expect(meter.Pay(single.ManaCost(sign)) && meter.mana==0,"exact payment");
            total+=price;
            var cast=new InkSigns();
            cast.FreeCast(sign,chest,gaze,single);
            Expect(cast.Remaining(sign)==jewel.Seconds && cast.CooldownLength(sign)==jewel.Seconds,"cast timer");
            var encounter=new InkDuel();
            encounter.Begin(Roaming,p+gaze*6,p,gaze,single);
            encounter.Step(.02f,p,gaze,false,false,false,false,chest,sign,false);
            Expect(encounter.UsedSign==sign,"equipped gesture");
            if(sign==InkSigns.Return)Expect(cast.Warding==jewel.Power && encounter.Guard==jewel.Power,"ward power");
            if(sign==InkSigns.Frost)Expect(cast.Cold==jewel.Power && encounter.Frost==jewel.Power,"freeze power");
            if(sign==InkSigns.Lotus)Expect(cast.SeedPetals==jewel.Power && encounter.Petals==jewel.Power,"petal power");
            if(style>=3){
                int slot=style/3;
                var other=Wear(slot*3+(style+1)%3);
                cast.Sync(other);cast.Tick(.5f);
                Expect(cast.Request(slot)==0 && cast.CooldownLength(sign)==jewel.Seconds &&
                    cast.Remaining(sign)==jewel.Seconds-.5f,"swap preserves cast timer");
                encounter.Begin(Roaming,p+gaze*6,p,gaze,other);
                encounter.Carry(cast);
                if(sign==InkSigns.Lotus)Expect(encounter.Petals==jewel.Power,"precast uses original petals");
                cast.Tick(jewel.Seconds-.5f);
                Expect(cast.Request(slot)==sign && cast.ManaCost(sign)==other.ManaCost(sign),"swap after timer");
            }
            for(int j=0;j<4;j++)Expect(s[j]==(style/3==j?InkArts.Sign(style):0),"one jewel per key");
            s.Sync(default);
            Expect(s.Request(style/3)==0,"removed on unequip");
        }
        Expect(total==396,"complete set price");
        var stars=Wear(0,5,8,9);
        var rainGear=Wear(1,5,8,9);
        var support=Wear(2,5,8,9);
        s.Sync(stars);
        Expect(s.Request(0)==InkSigns.Stars,"stars ready");
        s.Performed(InkSigns.Stars,.24f);
        s.Sync(rainGear);
        Expect(s.Request(0)==InkSigns.Rain,"swap");
        s.Sync(default);s.Tick(0);s.Sync(stars);
        Expect(s.Request(0)==0 && s.Remaining(1)==3,"no time elapsed");
        s.Tick(3);Expect(s.Request(0)==1,"ready");
        Expect(FocusClick(EventType.MouseDown,0,0,false),"world click");
        Expect(!FocusClick(EventType.MouseUp,0,0,false) && !FocusClick(EventType.MouseDown,1,0,false),"only primary down");
        Expect(!FocusClick(EventType.MouseDown,0,1,false) && !FocusClick(EventType.Used,0,0,false),"UI takes priority");
        Expect(!FocusClick(EventType.MouseDown,0,0,true),"modal or Alt");
        var look=new LookCapture();
        Expect(!look.Step(true,false,false,false,false),"start unlocked");
        Expect(!look.Step(true,false,false,false,true),"leave down for IMGUI");
        look.CancelClick();
        Expect(!look.Step(true,false,false,false,false),"no lock after HUD click");
        Expect(!look.Step(true,true,false,false,true) && !look.Step(true,false,true,false,false),"unlocked after menu");
        look.Request();
        Expect(look.Step(true,false,false,true,false),"one click locks");
        Expect(!look.Step(true,true,false,true,false) && look.Step(true,false,true,false,false),"restore after Alt");
        Expect(look.Step(true,false,false,true,false),"restored lock");
        Expect(!look.Step(true,false,false,false,false),"do not fight an external unlock");
        look.Request();
        Expect(look.Step(true,false,false,true,false),"reenter with a click");
        Expect(!look.Step(false,false,false,true,true) && !look.Step(true,false,false,false,false),"window switch releases");
        Expect(!look.Step(true,false,false,false,true) && look.Step(true,false,false,false,false),"window ate MouseDown");
        for(int i=0;i<8;i++)look.Step(true,false,false,false,false);
        Expect(!look.Wanted,"failed lock does not trap pointer");
        look.Step(true,false,false,false,true);
        look.Suspend();
        Expect(!look.Step(true,false,true,false,false),"discard press when a panel opens");
        Expect(!input.Read(true,true,false,.02f) && !input.Read(false,true,true,.02f),"capture press cannot fire");
        Expect(!input.Read(false,false,true,.02f),"release after capture");
        Expect(input.Read(true,false,true,.02f),"quick click");
        input.Fired();Expect(!input.Read(false,false,true,.02f),"tap fired once");
        Expect(input.Read(true,true,true,.02f),"locked pointer");
        input.Fired();Expect(input.Read(false,true,true,.02f),"hold");
        input.Cancel();Expect(!input.Read(false,true,true,.02f),"no click through");
        var data=new DewLedger{inkSeed=13};
        int near=InkId.Of(InkId.Shore,0,0),far=InkId.Of(InkId.Shore,0,1);
        data.inkLives.Add(new DewLedger.InkFate{key=near,mood=InkMood.Anger});
        data.inkLives.Add(new DewLedger.InkFate{key=far,mood=InkMood.Fear});
        // Construct the ledger exactly as a reloaded pair of stains.
        data=DewLedger.Decode(JsonUtility.ToJson(data));data.StartInk();
        var close=new GameObject("Near");
        var distant=new GameObject("Far");
        var wall=new GameObject("Screen"){layer=IslandContact.Layer};
        try{
            var finder=new InkSearch();
            void Survey(float metres,bool back=false){
                close.transform.position=chest+gaze*(back?-metres:metres);
                distant.transform.position=chest+gaze*17;
                finder.Begin(data,p,gaze,true,default);
                finder.Offer(distant.transform,"far",far);
                finder.Offer(close.transform,"near",near);
            }
            Survey(7,true);
            Expect(finder.Threat.Key==near && finder.Aim.Key==far,"rear proximity independent of aim");
            Survey(8.08f);Expect(!finder.Threat.Live && finder.Aim.Key==near,"outside alarm");
            Survey(8);Expect(finder.Threat.Key==near,"alarm edge");
            finder.Begin(data,p,gaze,true,default,true);
            finder.Offer(distant.transform,"far",far);
            Expect(!finder.Threat.Live && !finder.Pick.Live && finder.Count==0,"nearby only");
            finder.Offer(close.transform,"near",near);
            Expect(finder.Threat.Key==near && data.inkLives.Count==2,"read-only proximity check");
            wall.transform.position=chest+gaze*3;
            wall.AddComponent<BoxCollider>().size=new Vector3(3,4,.32f);
            Physics.SyncTransforms();
            Survey(7);Expect(!finder.Threat.Live && !finder.Aim.Live && finder.Trail.Live,"cover");
            s.FreeCast(0,chest,gaze,default);
            Expect(s.shots[0].time>0 && Vector3.Distance(chest,s.shots[0].end)<3,"shot blocked by wall");
            for(int i=0;i<50;i++)s.Tick(.04f);
            Expect(s.shots[0].time==0,"free shot expires");
            wall.SetActive(false);Physics.SyncTransforms();
            close.SetActive(false);Survey(4);Expect(!finder.Threat.Live && finder.Aim.Key==far,"disabled");
            close.SetActive(true);
            Expect(data.ClearInk(0,near,data.StainOf(near))==6,"first clear");
            Survey(4);Expect(!finder.Threat.Live && finder.Aim.Key==far,"protected host");
            Expect(data.ClearInk(0,near,0)==0 && data.purifications==1,"no duplicate");
        }finally{
            Object.DestroyImmediate(wall);Object.DestroyImmediate(close);Object.DestroyImmediate(distant);
        }
        foreach(float dt in new[]{1f/24,1f/60,1f/120,.06f}){
            var d=new InkDuel();
            void Begin(int mood=InkMood.Fear)=>d.Begin(Roaming,p+gaze*6,p,gaze,support,mood);
            int CountBolts(bool friendly){
                int sum=0;
                foreach(var spark in d.Sparks)if(spark.Life>0 && spark.Friendly==friendly)sum++;
                return sum;
            }
            End Tick(int skill=0,bool fire=false)=>d.Step(dt,p,gaze,false,false,false,false,chest,skill,fire);
            d.Begin(Roaming,p+gaze*6,p,gaze,default,InkMood.Fear);
            d.Step(dt,p,gaze,false,true,false,true,chest,InkSigns.Rain,false);
            Expect(!d.Ready && d.Guard==0 && d.UsedSign==0 && !d.Blossomed,"no jewelry, no casts");
            Begin();Tick(0,true);
            Expect(d.Shot && CountBolts(true)==1,"first press during emergence");
            for(int i=0;i<1.33f/dt;i++)Tick();
            Expect(d.Foes[0].Hearts==d.Foes[0].MaxHearts-1 && d.Petals==1,"one attack, one hit");
            d.Begin(Roaming,p+gaze*6,p,gaze,stars,InkMood.Fear);Tick(InkSigns.Stars);
            Expect(CountBolts(true)==2 && d.UsedSign==1,"stars");
            d.Begin(Roaming,p+gaze*6,p,gaze,rainGear,InkMood.Fear);Tick(InkSigns.Rain);
            Expect(CountBolts(true)==5 && d.UsedSign==4,"rain");
            for(int i=0;i<1.5f/dt;i++)Tick();
            Expect(d.Foes[0].Hearts==d.Foes[0].MaxHearts-5,"rain damage");
            d.Begin(Roaming,p+gaze*6,p,gaze,rainGear,InkMood.Fear);
            for(int i=0;i<d.Sparks.Length-2;i++)d.Sparks[i]=new Spark{Life=2,At=chest+gaze*19};
            Tick(InkSigns.Rain);Expect(d.UsedSign==0 && CountBolts(true)==0,"atomic volley");
            Begin();
            var thorn=new Spark{At=chest+gaze*3,Velocity=-gaze*11,Owner=0,Life=4};
            d.Sparks[0]=thorn;Tick(InkSigns.Return);
            Expect(d.Guard>1 && CountBolts(false)==0 && CountBolts(true)==1 && d.Sparks[0].Returned,"reflected");
            Begin();d.Sparks[0]=thorn;Tick(InkSigns.Frost);
            var fixedAt=d.Foes[0].Position;
            for(int i=0;i<2/dt;i++)Tick();
            Expect(!d.InDanger(p) && d.Frost>0 && d.Sparks[0].At==thorn.At && d.Foes[0].Position==fixedAt,"freeze");
            for(int i=0;i<2.75f/dt;i++)Tick();
            Expect(d.Frost==0 && d.Hearts==2,"thaw");
            Tick(InkSigns.Dew);Expect(d.Hearts==3 && d.Grace>1.9f,"restore");
            Tick(InkSigns.Lotus);Expect(d.Petals==1,"gather");
            Begin();s=new InkSigns();
            s.FreeCast(InkSigns.Dew,chest,gaze,support);s.FreeCast(InkSigns.Return,chest,gaze,support);
            s.FreeCast(InkSigns.Lotus,chest,gaze,support);s.FreeCast(InkSigns.Frost,chest,gaze,support);
            s.Tick(.5f);d.Carry(s);
            Expect(d.Guard==2.5f && d.GuardLength==3 && !d.PreciseGuard && d.Frost>3.6f && d.Grace==1.5f && d.Petals==1,"carry between areas");
            d.Step(dt,p,gaze,false,true,false);
            Expect(Mathf.Abs(d.Guard-(2.5f-dt))<.0001f && d.Rest>0,"guard preserves longer pre-cast ward");
            Begin();d.Carry(s);
            Expect(d.Guard==0 && d.Frost==0 && d.Petals==0,"single carry");
            for(int mood=0;mood<7;mood++){
                Begin(mood);
                bool warned=false,hurt=false;
                for(int i=0;i<6/dt && !hurt;i++){
                    Tick();warned|=d.InDanger(p);hurt=d.Hearts<d.Arts.Hearts;
                    if(hurt)Expect(warned,"telegraph before impact");
                }
                Expect(hurt,"idle player attacked "+mood);
                for(int round=0;round<3;round++){
                    var gear=round==0?stars:round==1?rainGear:support;
                    d.Begin(Roaming,p+gaze*6,p,gaze,gear,mood,round);
                    var hands=new InkSigns();hands.Sync(gear);
                    var end=End.Playing;
                    for(int i=0;i<32/dt && end==End.Playing;i++){
                        hands.Tick(dt);
                        int sign=i%17==0?hands.Request(i/17%4):0;
                        int hp=d.Foes[0].Hearts;
                        bool shield=d.Protected;
                        end=Tick(sign,true);
                        if(d.UsedSign>0)hands.Performed(d.UsedSign,.24f);
                        if(shield && d.Protected)Expect(hp==d.Foes[0].Hearts,"protected");
                        Expect(d.Hearts>=0 && d.Hearts<=d.Arts.Hearts && d.Petals<=d.Arts.Petals,"limits");
                    }
                    Expect(end==End.Cleared,"clear "+mood+" "+round+" "+dt);
                    fights++;
                }
                Begin(mood);
                Expect(d.Step(dt,p+gaze*43,gaze,false,false,false,false,null,4,true)==End.Retreat &&
                    d.UsedSign==0 && !d.Shot,"out of range");
            }
        }
        Debug.Log("Hands passed: "+checks+" checks, "+fights+" clears, 7 moods, 4 time steps, 6 signs.");
    }
}
#endif
