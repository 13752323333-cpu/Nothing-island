#if UNITY_EDITOR
using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
using static InkSigns;
using System;

// Exercise a reused duel, the real save fields, costs and the same simulation
// that runs under the wheel. No persistent player is loaded or saved.
internal static class InkHuntChecks {
    static readonly Vector3 p=up*186;
    static void Check(bool pass,string name){
        if(!pass)throw new InvalidOperationException("Ink hunting: "+name);
    }
    internal static void Verify(){
        Waves();
        Coverage();
        Schools();
        foreach(float dt in new[]{.06f,1/24f,1/30f,1/60f,1/120f,1/165f}){
            Links(dt);
            Procs(dt);
            for(int i=1;i<=3;i++)Fight((InkForm)i,dt);
            for(int i=0;i<=InkWeapon.Count;i++){
                Attack(i,dt);
                Route(i,dt);
                if(i>0)Reply(i,dt);
            }
        }
        Debug.Log("Ink hunt passed: 128 waves, 5 forecasts, 18 giant encounters, 48 arm patterns, 864 routes, 3 relic schools, chained hits and 42 replies.");
    }
    static void Waves(){
        for(int s=1;s<=128;s++){
            long now=1911324732L+s*77367;
            var save=new DewLedger{inkSeed=s%2==1?7919*s:-s*4999};
            int key=InkId.Of(InkId.Forest,s%7,s+901);
            Check(save.RefreshInk(now,key) && save.inkLives.Count==7,"seven shores");
            var records=save.inkLives.ToArray();
            var winners=new bool[4];
            int great=0,deep=0;
            foreach(var a in records){
                var threat=save.ThreatFor(a.key,a.mood);
                if(threat.Giant){
                    great++;
                    Check(!winners[(int)threat.Form],"two different giants");
                    winners[(int)threat.Form]=true;
                }
                if(threat.Deep)deep++;
                for(int next=1;next<7;next++){
                    int extra=InkId.Of(InkId.Forest,a.Island,s*16+next);
                    Check(!save.ThreatFor(extra,(a.mood+next)%7).Giant,"no secondary giant");
                }
            }
            Check(great==2 && deep==2,"strength bag");
            int coin=0;
            foreach(var a in records){
                int ticket=save.purifications;
                var tier=save.ThreatFor(a.key,a.mood);
                Check(tier.Weight==InkThreat.Of(save.inkSeed,save.nextInkUtc,a.mood).Weight,"no promotions");
                int gift=save.PurgeWild(ticket,a.key,a.mood,out var herbs);
                Check(gift==DewLedger.ClearGift+tier.Bonus+(ticket==6?DewLedger.CircleGift:0) && herbs.count>0,"bounty");
                coin+=gift;
                Check(save.PurgeWild(ticket,a.key,a.mood,out _)==0 && save.dew==coin,"no duplicate reward");
            }
            Check(!save.RefreshInk(save.nextInkUtc-1) && save.inkLives.Count==0,"still clear");
            Check(save.RefreshInk(save.nextInkUtc) && save.inkLives.Count==7,"one fresh wave");
        }
    }
    static void Coverage(){
        var b=new InkForecast{From=p,To=p,Width=4,Direction=forward,Move=InkBlow.Sweep};
        Check(b.Covers(p+forward*4) && !b.Covers(p+back) && !b.Covers(p+right*3),"sweep cone");
        b.Move=InkBlow.Crush;
        Check(b.Covers(p+left*4) && !b.Covers(p+left*4.01f) && !b.Covers(p+up*3),"crush radius and altitude");
        b.Move=InkBlow.Undertow;
        Check(!b.Covers(p+right*1.9f) && b.Covers(p+right*2.1f) && !b.Covers(p+forward*4.02f),"undertow safe eye");
        b.Move=InkBlow.Rush;b.Width=1.61f;b.To=p+forward*8+up*3;
        Check(b.Covers(p+forward*4+up*1.5f+left*1.6f) && !b.Covers(p+forward*4+right*1.7f) &&
            !b.Covers(p+back*2) && !b.Covers(b.To+up*2.4f),"sloped rush corridor");
        b.Move=InkBlow.Spines;
        Check(!b.Covers(p) && !b.Covers(b.To),"only actual thorns deal damage");
        bool Meet(int weapon,Vector3 gap,int beat=1)=>InkReach.Touches(weapon,beat,p,forward,p+gap,.3f);
        Check(Meet(InkWeapon.Sword,forward+right*2) && !Meet(InkWeapon.Sword,back*2),"sword arc");
        Check(Meet(InkWeapon.Spear,forward*5) && !Meet(InkWeapon.Spear,forward*3+left*1.15f),"piercing column");
        Check(Meet(InkWeapon.Hammer,forward*1.8f+right*2.5f,3) && !Meet(InkWeapon.Hammer,back*1.5f),"hammer disk");
        Check(!Meet(InkWeapon.Twins,up*4+forward) && !Meet(InkWeapon.Twins,forward*4),"short blades");
    }
    static InkArts Gear(int weapon,int school=-1,int pieces=0){
        var save=new DewLedger{dew=1800};
        if(weapon!=0)Check(save.BuyWeapon(weapon-1,weapon) && save.EquipWeapon(weapon),"buy and equip");
        foreach(int id in new[]{Stars,Thunder,Frost,Lotus}){
            Check(save.Study(InkManual.Instructor(id),id),"study");
        }
        for(int i=0;i<pieces;i++){
            int relic=school+3*i;
            save.owned|=1<<relic;
            Check(save.Wear(relic),"wear");
        }
        return new InkArts(save);
    }
    static void Schools(){
        for(int k=0;k<3;k++)for(int n=0;n<=4;n++){
            var gear=Gear(InkWeapon.Sword,k,n);
            Check(gear.Pieces(k)==n && gear.Pieces((k+1)%3)==0,"count owned slots");
            Check(!gear.Grants(Dream) && gear.Key(Thunder)==2 && gear.Weapon==InkWeapon.Sword,"separate equipment");
            var cost=gear.Stats(Thunder);
            Check(cost.Mana==(k==2 && n>=2?18:20) && cost.Seconds==(k==2 && n==4?7:8),"spell efficiency");
            var hands=new InkSigns();hands.Sync(gear);hands.Performed(Thunder,.24f);
            Check(hands.Remaining(Thunder)==cost.Seconds && hands.ManaCost(Thunder)==cost.Mana,"cast and UI agree");
        }
        var mix=new DewLedger{owned=4095,worn=new[]{0,4,6,10}};
        var arts=new InkArts(mix);
        Check(arts.Pieces(0)==2 && arts.Pieces(1)==2 && arts.Pieces(2)==0 && !arts.CanBloom,"two mixed pairs");
        mix.owned=1;
        Check(new InkArts(mix).Pieces(0)==1 && new InkArts(mix).Pieces(1)==0,"no phantom bonus");
    }
    static void Links(float dt){
        var book=new DewLedger{dew=999};
        foreach(int id in new[]{Lotus,Stars,InkManual.Bloom,Frost,Rain})
            Check(book.Study(InkManual.Instructor(id),id),"learn link");
        var d=new InkDuel();
        var mark=new InkThreat(InkWeight.Great,InkForm.Crag);
        void Start(){
            d.Begin(InkDuel.Roaming,p+forward*6,p,forward,new InkArts(book),InkMood.Fear,0,mark);
            d.Foes[0].Next=30;
        }
        void Use(int id,float wait){
            d.Step(dt,p,forward,false,false,false,sign:id);
            Check(d.UsedSign==id,"used "+id);
            for(int j=0;j*dt<wait;j++)d.Step(dt,p,forward,false,false,false);
        }
        Start();
        Use(Lotus,.36f);
        Check(d.Petals==1 && d.blessings.pair.Next==Stars,"prime stars");
        Use(Stars,.65f);
        Check(d.blessings.pair.Joined==Stars && d.Ready && d.Foes[0].Hearts==mark.Life-2,"lead star pays once");
        Check(d.blessings.pair.Next==InkManual.Bloom,"chain into finisher");
        Use(InkManual.Bloom,.56f);
        Check(d.blessings.pair.Joined==InkManual.Bloom && d.Petals==0 &&
            d.Shell==mark.Hide-10 && d.Foes[0].Hearts==mark.Life-7,"charged blossom");
        Start();
        Use(Lotus,3.1f);Use(Stars,.6f);
        Check(!d.Ready && d.Petals==3 && d.blessings.pair.Joined==0,"expired link");
        Check(book.BindScroll(2,Rain),"equip rain");
        Start();
        Use(Frost,.45f);Use(Rain,.84f);
        Check(d.Snared>=d.Lull+2.1f && d.blessings.pair.Joined==Rain && d.Shell==mark.Hide-13,"ice petals once");
        Check(book.Study(3,Dream) && book.BindScroll(0,Dream),"bind second control");
        Start();
        Use(Frost,0);
        Check(d.Resisting && d.Lull==2.4f && d.Frost==d.Lull,"first bind lasts in full");
        while(d.Lull>0 && d.Age<3)d.Step(dt,p,forward,false,false,false);
        Use(Dream,0);
        Check(d.Lull>0 && d.Lull<.45f,"shorter second bind");
        while(d.Resisting && d.Age<11)d.Step(dt,p,forward,false,false,false);
        Check(!d.Resisting,"will recovers");
        d.Begin(0,p+forward*6,p,forward,new InkArts(book));
        Use(Frost,0);Use(Dream,0);
        Check(!d.Resisting && d.Lull==3,"ordinary ink keeps full control");
        Check(d.ImpactForce(new InkDuel.Spark{Lotus=true,Power=1})==0 &&
            d.ImpactForce(new InkDuel.Spark{Lotus=true,Power=3})==4,"one flower, one armor hit");
    }
    static void Procs(float dt){
        var d=new InkDuel();
        var mark=new InkThreat(InkWeight.Great,InkForm.Crag);
        foreach(int n in new[]{0,2,4}){
            var gear=Gear(InkWeapon.Hammer,0,n);
            d.Begin(InkDuel.Roaming,p+forward*6,p,forward,gear,InkMood.Fear,0,mark);
            d.Foes[0].Next=30;
            var place=d.RestingCore-up-forward*2;
            while(d.Age<7 && d.Reaction!=InkDuel.Combo.Chime)
                d.Step(dt,place,forward,d.Age>=1.8f,false,false);
            Check(d.Reaction==InkDuel.Combo.Chime && d.Shell==mark.Hide-(n>=2?17:15),"chime pressure "+n);
            Check(d.Foes[0].Hearts==mark.Life-(n==4?10:9),"chime strength "+n);
            gear=Gear(InkWeapon.Spear,1,n);
            d.Begin(InkDuel.Roaming,p+forward*6,p,forward,gear,InkMood.Fear,0,mark);
            d.RestoreHearts(1);
            d.Sparks[0]=new InkDuel.Spark{At=p+up+forward*.52f,Velocity=back*5,Life=1};
            d.Step(dt,p,forward,false,true,false);
            Check(d.Perfect && d.Hearts==1 && (d.Snared>2)==(n>=2),"ward precision");
            d.Step(dt,p,forward,true,true,false,true);
            Check(d.Countered,"counter emitted");
            while(!d.Crushed && d.Age<1)d.Step(dt,p,forward,false,false,false);
            Check(d.Crushed && d.RiposteHit && d.Hearts==(n==4?2:1),"ward mend on impact");
            float pause=0;
            for(int j=0;j*dt<.2f;j++)pause+=dt-d.ContactTime(dt,true);
            Check(Abs(pause-.066f*.82f)<.00001f && d.ContactTime(dt,false)==dt,"hit pause budget");
        }
    }
    static void Fight(InkForm form,float dt){
        var d=new InkDuel();
        var gear=Gear(InkWeapon.Hammer);
        var mark=new InkThreat(InkWeight.Great,form);
        void Start(){
            d.Begin(InkDuel.Roaming,p+forward*6,p,forward,gear,InkMood.Blame,0,mark);
            Check(d.Giant && d.Count==1 && !d.Protected && !d.Raging && d.Shell==mark.Hide,"clean giant entry");
        }
        d.Begin(InkDuel.Roaming,p+forward*6,p,forward,gear,InkMood.Blame);
        Check(d.Protected && d.Count==3,"normal core shield");
        Start();
        var visitor=new InkSigns();visitor.Sync(gear);d.Carry(visitor);
        void Frame(bool guard=false,bool dodge=false,int id=0,bool press=false){
            d.Step(dt,p,forward,press,guard,false,press,sign:id,evading:dodge);
        }
        float deadline=6;
        while(!d.Roared && d.Age<deadline)Frame();
        Check(d.Morph==1 && d.Age<deadline && d.InDanger(p),"morph and tell");
        var move=form==InkForm.Gale?InkBlow.Spines:form==InkForm.Crag?InkBlow.Rush:InkBlow.Crush;
        Check(d.Forecast.Move==move && d.Foes[0].Charging,"signature telegraph");
        var site=d.Forecast.To;
        Frame(id:Frost);
        Check(d.Lull>0,"freeze");
        float left=d.Foes[0].Next;
        for(int j=0;j<.52f/dt;j++)Frame();
        Check(d.Foes[0].Next==left && d.Forecast.To==site,"freeze holds warning");
        while(!d.Struck && d.Age<10)Frame(true);
        Check(d.Struck && d.Hearts==gear.Hearts && !d.Perfect,"sustained block is safe");
        int impacts=0;
        for(int k=0;k<visitor.echoes.Count;k++){
            var echo=visitor.echoes.items[k];
            if(echo.kind!=InkEchoes.Kind.Quake)continue;
            Check(echo.form==form && echo.power==(int)move,"landing keeps beast and move");
            impacts++;
        }
        Check(impacts==(move==InkBlow.Spines?0:1),"one physical landing only");
        for(int j=0;j<1/dt;j++)Frame(true);
        Check(d.Hearts==gear.Hearts,"stopped volley");
        Start();
        while(d.Age<2)Frame();
        d.Foes[0].Hearts=d.Foes[0].MaxHearts/2;
        Frame();
        Check(d.Raging,"enrage");
        var before=d.Shell;
        Frame(id:Thunder);
        while(!d.Hit && d.Age<3.2f)Frame();
        Check(d.Hit && d.Shell==before-6,"thunder cracks armor");
        // Force the remaining hits here to isolate the break threshold from
        // cooldowns, which are owned by the wheel rather than the duel.
        for(int i=1;i<(mark.Hide+5)/6 && d.Broken==0;i++){
            Frame(id:Thunder);
            float limit=d.Age+.54f;
            while(!d.Hit && d.Age<limit)Frame();
        }
        Check(d.Shattered && d.Broken>0 && !d.Foes[0].Charging && d.Shell==0,"armor break and interruption");
        var exposed=d.Foes[0].Hearts;
        Frame(id:Stars);
        while(d.Broken>1.44f && d.Age<6)Frame();
        Check(d.Foes[0].Hearts<=exposed-4,"exposure bonus");
        while(d.Broken>0 && d.Age<9)Frame();
        Check(d.Shell==mark.Hide,"recovered armor");
        if(form==InkForm.Gale)return;
        foreach(int defence in new[]{0,1,2}){
            Start();
            while(!d.Struck && d.Age<7){
                bool impact=d.Foes[0].Charging && d.Foes[0].Next<=dt*1.1f;
                Frame(impact && defence==1,impact && defence==2);
            }
            Check(d.Struck && d.Hearts==gear.Hearts-(defence==0?1:0),"landing damage");
            if(defence==1){
                Check(d.Perfect && d.Counter>0,"perfect giant guard");
                Frame(true,press:true);
                Check(d.Countered && d.Counter==0,"deliberate riposte");
            }
            if(defence==2)Check(d.Evaded && d.Counter==0,"roll is safe without riposte");
        }
    }
    static void Reply(int weapon,float dt){
        var d=new InkDuel();
        var gear=Gear(weapon);
        var hand=p+up;
        const int hp=64;
        void Trigger(){
            var hands=new InkSigns();hands.Sync(gear);d.Carry(hands);
            d.Sparks[0]=new InkDuel.Spark{At=hand+forward*.67f,Velocity=back*4,Life=1,Owner=d.Giant?0:1};
            d.Sparks[1]=new InkDuel.Spark{At=hand+right*7,Velocity=right,Life=3};
            d.Step(dt,p,forward,false,true,false);
            Check(d.Perfect && d.Counter>0 && !d.RiposteHit,"reply earned");
            d.Step(dt,p,forward,true,true,false,true);
            Check(d.Countered,"reply cast");
            while(!d.RiposteHit && d.Age<.7f)d.Step(dt,p,forward,false,false,false);
            Check(d.RiposteHit,"reply reached "+weapon);
            bool start=false,contact=false,reply=false;
            for(int i=0;i<hands.echoes.Count;i++){
                var e=hands.echoes.items[i];
                start|=e.kind==InkEchoes.Kind.Cast && e.weapon==weapon && e.power==7;
                contact|=e.kind==InkEchoes.Kind.Strike && e.weapon==weapon && e.life<.3f;
                reply|=e.kind==InkEchoes.Kind.Reply && e.power==weapon;
            }
            Check(start && contact && reply,"distinct swing, contact and response "+weapon);
        }
        d.Begin(InkDuel.Roaming,p+forward*5,p,forward,gear,InkMood.Blame);
        for(int i=0;i<3;i++){
            var foe=d.Foes[i];
            foe.Hearts=foe.MaxHearts=hp;foe.Charging=true;foe.Next=30;
            foe.Position=hand+forward*2.83f+right*(i-1)*1.86f;
        }
        Trigger();
        if(weapon==InkWeapon.Fan)Check(d.Guard==1 && d.Sparks[1].Life<=0,"clear thorns");
        if(weapon==InkWeapon.Staff)Check(d.Grace==1.5f,"staff protection");
        if(weapon==InkWeapon.Hammer)Check(!d.Foes[2].Charging,"interrupt neighbours");
        if(weapon==InkWeapon.Twins)Check(d.Foes[1].Hearts==hp-gear.Riposte-2,"crossed cuts");
        while(d.Age<.94f)d.Step(dt,p,forward,false,false,false);
        Check(d.Foes[0].Hearts==hp,"respect shield");
        Check(d.Foes[2].Hearts==hp-(weapon==InkWeapon.Sword?2:weapon==InkWeapon.Bow?1:0),"reply splash "+weapon);
        if(weapon!=InkWeapon.Spear && weapon!=InkWeapon.Hammer)return;
        var mark=new InkThreat(InkWeight.Great,InkForm.Crag);
        d.Begin(InkDuel.Roaming,p+forward*6,p,forward,gear,InkMood.Fear,0,mark);
        Trigger();
        while(d.Age<.67f)d.Step(dt,p,forward,false,false,false);
        int pressure=weapon==InkWeapon.Spear?6+4+3:6+2;
        Check(d.Shell==mark.Hide-pressure,"counter pressure "+weapon);
    }
    // A fresh traveller can finish every path with primary attacks alone.
    // Stay on the ground to catch regressions in the high bird/bell perches.
    static void Route(int weapon,float dt){
        var battle=new InkDuel();
        var gear=InkArts.Replica(weapon);
        for(int path=0;path<18;path++){
            int chapter=path switch{0=>0,1=>2,2=>5,3=>InkDuel.Bell,_=>InkDuel.Roaming};
            var weight=path>=11?InkWeight.Deep:InkWeight.Thin;
            var feet=p;
            battle.Begin(chapter,p+forward*6,feet,forward,gear,Max(0,path-4)%7,2,new InkThreat(weight));
            var result=InkDuel.End.Playing;
            for(float t=0;t<45 && result==InkDuel.End.Playing;t+=dt){
                int target=-1;
                float nearest=float.MaxValue;
                for(int i=battle.Protected?1:0;i<battle.Count;i++){
                    var foe=battle.Foes[i];
                    if(foe.Hearts<=0)continue;
                    float range=(foe.Position-feet-up).sqrMagnitude;
                    if(range>=nearest)continue;
                    nearest=range;target=i;
                }
                Check(target>=0,"reachable target");
                var gap=battle.Foes[target].Position-feet-up;
                var aim=gap.normalized;
                gap.y=0;
                float tick=battle.ContactTime(dt,true);
                if(battle.Retry<=0 && t>.3f && battle.CloseArm && gap.magnitude>1.83f)
                    feet+=gap.normalized*Min(gap.magnitude-1.83f,4.7f*tick);
                result=battle.Step(tick,feet,aim,t>.4f,false,false);
            }
            Check(result==InkDuel.End.Cleared,"path "+path+" weapon "+weapon+" dt "+dt);
        }
    }
    static void Attack(int weapon,float dt){
        var d=new InkDuel();var gear=Gear(weapon);
        const int hp=100;
        int Strike(float distance,Vector3 aim,bool guard=false){
            d.Begin(InkDuel.Roaming,p+forward*distance,p,forward,gear);
            var foe=d.Foes[0];
            foe.Position=p+up+forward*distance;
            foe.Hearts=foe.MaxHearts=hp;foe.Next=30;foe.Charging=true;
            d.Step(dt,p,aim,true,false,false,true);
            Check(d.Shot && (d.FollowStep.sqrMagnitude==0 || InkReach.Close(weapon)),"commit");
            if(InkReach.Close(weapon))Check(foe.Hearts==hp,"no contact before animation");
            int contacts=d.ArmContact.HasValue?1:0;
            float travelled=d.FollowStep.magnitude;
            while(d.Age<1.2f){
                d.Step(dt,p,aim,false,guard,false);
                if(d.ArmContact.HasValue)contacts++;
                travelled+=d.FollowStep.magnitude;
            }
            Check(travelled<1.6f,"bounded step");
            Check(contacts==(weapon>0 && foe.Hearts<hp?1:0) && !d.ArmContact.HasValue,"one weapon contact per hit");
            return hp-foe.Hearts;
        }
        int near=Strike(2.13f,forward);
        Check(near==gear.Arm.Damage(1),"near hit "+weapon);
        if(weapon==InkWeapon.Staff)Check(d.Snared>0,"staff slow");
        if(InkReach.Close(weapon)){
            Check(Strike(9,forward)==0 && Strike(2.13f,back)==0,"no ranged or rear melee");
            Check(Strike(2.13f,forward,true)==0,"guard cancels wind-up");
        }else Check(Strike(10,forward)==near+(weapon==InkWeapon.Bow?1:0),"ranged benefit");
    }
}
#endif
