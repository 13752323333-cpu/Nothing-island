#if UNITY_EDITOR
using UnityEngine;
using static InkDuel;
using static InkSigns;
using static UnityEngine.Vector3;
using static UnityEngine.Mathf;

// Exercise invariants that an image cannot show: spending a charge once,
// old loadouts, the sky shield, recovery, flight and same-frame hit bursts.
internal static class InkSequelChecks {
    public static void Run(){
        int total=0;
        void Test(bool ok,string label){
            total++;
            if(!ok)throw new System.InvalidOperationException("Second scroll: "+label);
        }
        var old=DewLedger.Decode("{\"learnedScrolls\":254,\"scrollSlots\":17185}");
        Test(old.scrollSlots==0x4321 && old.learnedScrolls==254,"keep old book");
        old.dew=999;
        for(int i=0;i<7;i++)Test(old.Study(i,InkManual.Sequel(i)),"new visit");
        var all=DewLedger.Decode(JsonUtility.ToJson(old));
        Test(DewLedger.Count(all.learnedScrolls)==14 && all.scrollSlots==0x4321,"all scrolls saved");
        var invalid=new DewLedger{learnedScrolls=(1<<14)|(1<<7),scrollSlots=0xe77e};
        invalid.ValidateScrolls();
        Test(invalid.scrollSlots==0x70 && !invalid.Studied(14) && invalid.Studied(7),"orphan sequel, finisher and duplicates");
        for(int raw=0;raw<65536;raw++){
            int expected=0,mask=0;
            for(int slot=0;slot<4;slot++){
                int id=(raw>>(4*slot))&15;
                if(id>0 && id!=15 && (mask&(1<<id))==0){
                    mask|=1<<id;expected|=id<<(4*slot);
                }
            }
            all.scrollSlots=raw;
            all.ValidateScrolls();
            Test(all.scrollSlots==expected,"slot integrity");
        }
        var hero=up*173;
        var chest=hero+up;
        var field=new InkSigns();
        var d=new InkDuel();
        InkArts Gear(int id){
            all.BindScroll(0,id);
            return new InkArts(all);
        }
        void Begin(int id,int mood=InkMood.Fear){
            field=new InkSigns();var arts=Gear(id);field.Sync(arts);
            d.Begin(Roaming,hero+forward*7,hero,forward,arts,mood);
            d.Carry(field);
        }
        void Thorn(int index=0){
            d.Sparks[index]=new Spark{At=chest+forward*.67f,Owner=0,Velocity=-forward*4,Life=3};
        }
        foreach(float dt in new[]{1f/24,1f/60,1f/120,.06f}){
            End Tick(int sign=0,bool guard=false,bool attack=false){
                field.Tick(dt);
                return d.Step(dt,hero,forward,attack,guard,false,palm:chest,sign:sign);
            }
            Begin(Thunder);
            for(int i=0;i<1.12f/dt;i++)Tick();
            Test(d.Foes[0].Charging,"telegraph");
            Tick(Thunder);
            for(int i=0;i<.37f/dt;i++)Tick();
            Test(!d.Foes[0].Charging && d.Foes[0].Hearts==4 && d.Foes[0].Next>1,"interrupt");
            Begin(Dream);
            d.Sparks[0]=new Spark{At=chest+forward*3,Owner=0,Velocity=-forward*2,Life=4};
            Tick(Dream);
            float wait=d.Foes[0].Next;
            Tick();
            Test(d.Lull>2.8f && d.Foes[0].Next==wait && d.Sparks[0].At.z<3,"dream preserves incoming missiles");
            Begin(Tide,InkMood.Blame);Thorn();Thorn(1);
            int shield=d.Foes[0].Hearts;
            Tick(Tide);
            Test(d.Hearts==3 && d.Foes[0].Hearts==shield && d.Foes[1].Hearts==d.Foes[1].MaxHearts-1 &&
                d.Foes[2].Hearts==d.Foes[2].MaxHearts-1 && d.Sparks[0].Life<=0 && d.Sparks[1].Life<=0,"wave and protected target");
            Begin(Bamboo);
            Tick(Bamboo);
            Thorn();Tick(guard:true);
            Test(d.Parried && d.blessings.leaves==2,"prefer manual guard");
            Begin(Bamboo);
            Tick(Bamboo);
            Thorn();Thorn(1);Thorn(2);Tick();
            Test(d.Hearts==2 && d.blessings.leaves==0 && d.blessings.screen==0,"absorb two, not three");
            Begin(Ember);
            Tick(Ember);
            for(int i=0;i<.35f/dt;i++)Tick();
            Tick(attack:true);
            Test(d.LitStrike && d.Shot && d.blessings.fire==0,"one flame spent");
            for(int i=0;i<.42f/dt;i++)Tick();
            Test(d.Foes[0].Hearts==3,"flame breaks four layers");
            foreach(int id in new[]{Crane,Comet}){
                Begin(id);
                for(int k=0;k<24;k++)d.Sparks[k]=new Spark{Life=1,At=chest+right*4};
                Tick(id);
                Test(d.UsedSign==0 && field.echoes.Count==0,"volley capacity");
                Begin(id);
                Tick(id);
                for(int i=0;i<1.18f/dt;i++)Tick();
                Test(d.Foes[0].Hearts==(id==Crane?4:2),"all airborne darts");
            }
            foreach(int id in new[]{Ember,Bamboo,Dream}){
                field=new InkSigns();var arts=Gear(id);
                field.FreeCast(id,chest,forward,arts);field.Tick(1);
                d.Begin(Roaming,hero+forward*7,hero,forward,arts,InkMood.Fear);d.Carry(field);
                Test(field.blessings.leaves==0 && field.blessings.fire==0 && field.blessings.dream==0,"transfer once");
                Test(id==Ember?d.blessings.fire==5:id==Bamboo?d.blessings.screen==7:d.Lull==2,"carry remaining time");
                field.Tick(3);field.ClearField();
                Test(field.echoes.Count==0,"clear visuals");
            }
            Begin(Thunder);
            d.Foes[0].Hearts=1;
            End end=Tick(Thunder);
            for(int i=0;i<50 && end==End.Playing;i++)end=Tick();
            Test(end==End.Cleared,"final strike");
            d.Stop();
            bool last=false;
            for(int i=0;i<field.echoes.Count;i++)last|=field.echoes.items[i].kind==InkEchoes.Kind.Strike;
            Test(last,"final impact survives stop");
            field.Tick(3);Test(field.echoes.Count==0,"impact expires");
            // Links can start in the field and cross the discovery frame.
            InkArts Duet(int starter,int finish,int mood=InkMood.Fear){
                all.scrollSlots=0;
                all.BindScroll(1,finish);all.BindScroll(2,Stars);
                Begin(starter,mood);
                return new InkArts(all);
            }
            Duet(Tide,Thunder,InkMood.Blame);
            Tick(Tide);
            Test(d.blessings.pair.Next==Thunder && d.blessings.pair.time==InkPairs.Window,"wave opens link");
            Tick(Thunder);
            Test(d.blessings.pair.Joined==Thunder && d.Foes[1].Hearts==2 && d.Foes[2].Hearts==2,"wait for impact");
            for(int i=0;i<.41f/dt;i++)Tick();
            Test(d.Foes[0].Hearts==d.Foes[0].MaxHearts && d.Foes[1].Hearts+d.Foes[2].Hearts==1,"fork respects seal");
            Duet(Return,Crane);
            Thorn();Tick();
            Test(d.Hearts==2,"injury");
            Tick(Return);Tick(Crane);
            Test(d.Hearts==3 && d.blessings.pair.Joined==Crane,"returning birds");
            Duet(Dream,Comet);
            Tick(Dream);
            for(int i=0;i<21;i++)d.Sparks[i]=new Spark{Life=1,At=chest+right*4};
            Tick(Comet);
            Test(d.UsedSign==0 && d.blessings.pair.Next==Comet && d.Petals==0,"full volley does not consume link");
            d.Sparks[0]=default;Tick(Comet);
            Test(d.UsedSign==Comet && d.Petals==2 && d.blessings.pair.Joined==Comet,"star petals");
            Duet(Rain,Ember);
            Tick(Rain);Thorn(8);Thorn(9);Tick(Ember);
            Test(d.Sparks[8].Life<=0 && d.Sparks[9].Life<=0 && d.Sparks[0].Life>0 &&
                d.Sparks[0].Friendly && d.Hearts==3 && d.blessings.fire>0,"burn only incoming thorns");
            var duo=Duet(Dew,Bamboo);
            field.FreeCast(Dew,chest,forward,duo);field.Tick(1);
            d.Carry(field);
            Tick(Bamboo);
            Test(d.blessings.leaves==3 && d.blessings.pair.Next==0 && field.blessings.pair.Next==0,"cross encounter once");
            Duet(Dew,Bamboo);Tick(Dew);Tick(Stars);Tick(Bamboo);
            Test(d.blessings.leaves==2 && d.blessings.pair.Joined==0,"wrong sequence");
            Duet(Dew,Bamboo);Tick(Dew);
            for(int k=0;k<3.1f/dt;k++)Tick();
            Tick(Bamboo);
            Test(d.blessings.leaves==2 && d.blessings.pair.Joined==0,"late screen");
            duo=Duet(Dream,Comet);
            field.FreeCast(Dream,chest,forward,duo);field.Tick(.48f);
            field.FreeCast(Comet,chest,forward,duo);field.Tick(1.62f);
            d.Carry(field);
            Test(d.Petals==2 && d.blessings.starlight==0,"carry two field petals");
            duo=Duet(Dew,Bamboo);
            field.FreeCast(Dew,chest,forward,duo);
            all.BindScroll(1,0);
            field.Sync(new InkArts(all));
            Test(field.blessings.pair.Next==0,"discard link when unequipped");
        }
        var partner=new InkCompanion();
        var local=new InkSigns();
        var wire=new byte[20];
        uint frame=10;
        for(int form=1;form<=22;form++){
            var point=(forward+right*Sin(form)+up*Cos(form)).normalized;
            int sign=form<=14?form:0;
            local.echoes.Clear();
            if(form==22)local.echoes.Start(InkEchoes.Kind.Guard,chest,point);
            else local.echoes.Cast(chest,point,sign,form>14?form-14:1);
            local.Tick(.117f);
            uint glyph=InkCompanion.Pack(local);
            Test(InkCompanion.Valid(glyph) && (glyph&31)==form,"cast forms");
            BreezeRoom.PutCast(wire,88,91,frame,glyph);
            Test(BreezeRoom.TryCast(wire,88,91,frame-1,frame-2,out uint packet,out uint stamp) &&
                stamp==glyph && packet==frame,"optional visual");
            Test(!BreezeRoom.TryCast(wire,88,91,frame,frame,out _,out _) &&
                !BreezeRoom.TryCast(wire,88,91,frame-3,0,out _,out _) &&
                !BreezeRoom.TryCast(wire,88,91,frame+7,0,out _,out _) &&
                !BreezeRoom.TryCast(wire,88,99,frame,0,out _,out _) &&
                !BreezeRoom.TryCast(wire,99,91,frame,0,out _,out _),"sequence and peer identity");
            partner.Read(1,packet,stamp,chest,.012f);
            partner.Read(1,packet+1,stamp,chest,.012f);
            var stream=partner.Hands.echoes;
            Test(stream.Count==1 && stream.items[0].sign==sign && Dot(stream.items[0].axis,point)>.997f &&
                (form==22?stream.items[0].kind==InkEchoes.Kind.Guard:
                 stream.items[0].power==(form>14?form-14:1)),"one directed effect per cast");
            Test(partner.Hands.shots[0].time==0 && partner.Hands.Interval==0 &&
                partner.Hands.blessings.leaves==0 && partner.Hands.blessings.fire==0,"visual only");
            partner.Hide(1,packet+1);
            partner.Read(1,packet+1,stamp,chest,.016f);
            Test(stream.Count==0,"no delayed cast on return");
            frame+=2;
        }
        // Weapon motions are presentation only, including new packets
        // repeated by the transport or received before a pose update.
        for(int model=1;model<=InkWeapon.Count;model++){
            local.Sync(InkArts.Replica(model));
            foreach(int strength in new[]{1,2,3,6,7}){
                local.echoes.Clear();
                var swing=(forward+right*.79f+up*.16f).normalized;
                local.echoes.Cast(chest,swing,0,strength);
                local.Tick(.13f);
                var code=InkCompanion.Pack(local);
                BreezeRoom.PutCast(wire,88,91,frame,code);
                Test(BreezeRoom.TryCast(wire,88,91,frame,frame-1,out var n,out var act),"weapon packet");
                partner.Read(4,n,act,chest,.031f);
                partner.Read(4,n+1,act,chest,.031f);
                var replica=partner.Hands;
                Test(replica.Gear.Weapon==model && replica.echoes.Count==1 &&
                    replica.echoes.items[0].power==strength && Dot(replica.echoes.items[0].axis,swing)>.98f &&
                    replica.riposte==(strength==7),"replicated swing");
                Test(replica.Gear.At(0)==0 && replica.shots[0].time==0 && replica.Interval==0,"no remote grants");
                partner.Hide(4,n+1);frame+=2;
            }
            // Switching after release cannot turn a flying counter into the
            // next weapon. An older sender can omit the captured weapon.
            local.echoes.Clear();
            local.echoes.Cast(chest,forward,0,7,model);
            local.Sync(InkArts.Replica(model==InkWeapon.Count?1:model+1));
            partner.Read(4,frame++,InkCompanion.Pack(local),chest,.016f);
            var reply=partner.Hands.echoes;
            Test(reply.Count==1 && reply.items[0].weapon==model && partner.Hands.Gear.Weapon==model &&
                partner.Hands.riposte && partner.Hands.shots[0].time==0,"remote counter keeps release weapon");
            local.echoes.Clear();partner.Hide(4,frame++);
            local.Sync(InkArts.Replica(model));
            local.defense.Step(.04f,local.Gear,true,true);
            var block=InkCompanion.Pack(local,null,zero,forward);
            partner.Read(4,frame++,block,chest,.04f);
            partner.Read(4,frame++,block,chest,.04f);
            Test(partner.Hands.Gear.Weapon==model && partner.Hands.defense.Held &&
                !partner.Hands.defense.Precise && partner.Hands.echoes.Count==1,"continuous remote guard");
            partner.Read(4,frame-1,block,chest,.31f);
            Test(!partner.Hands.defense.Held,"lost guard release");
            local.defense=default;
            var point=chest-up;
            local.dodge.Begin(new TravelerVitals(),local.Gear,right,point);
            local.dodge.Tick(.15f);
            var slide=InkCompanion.Pack(local,null,point+right*.67f);
            partner.Read(4,frame++,slide,chest+right*.67f,.01f);
            Test(partner.Hands.dodge.Active && !partner.Hands.dodge.Invulnerable &&
                Distance(point,partner.Hands.dodge.Origin)<.04f &&
                Dot(partner.Hands.dodge.Direction,right)>.99f,"clipped remote dodge is visual only");
            partner.Read(4,frame-1,slide,chest,.8f);
            Test(partner.Hands.dodge.Recovery==0,"expired remote step");
            partner.Hide(4,frame++);
            local.ClearField();
        }
        local.Sync(default);
        local.hold.Read(true,true,true,.75f);
        var charging=InkCompanion.Pack(local);
        partner.Read(2,1,charging,chest,.01f);
        Test(partner.Hands.hold.Held && Abs(partner.Hands.hold.Fill-local.hold.Fill)<.005f,"peer charge");
        partner.Read(2,1,charging,chest,.31f);
        Test(!partner.Hands.hold.Held,"lost release");
        partner.Read(3,1,charging,chest,.01f);
        Test(partner.Hands.hold.Held,"new session");
        partner.Read(3,2,0,chest,.01f);
        Test(!partner.Hands.hold.Held,"charge cancelled");
        foreach(uint bad in new uint[]{31,24,24|(1u<<11),31|(1u<<11)|(1u<<30),31|(1u<<11)|(1u<<29)|(33u<<5),23|(1u<<15),14|(43u<<5),32,0xffffffff}){
            BreezeRoom.PutCast(wire,88,91,10,bad);
            Test(!BreezeRoom.TryCast(wire,88,91,10,0,out _,out _),"invalid form");
        }
        foreach(int bytes in new[]{0,1,19,20,21,42,43,46,50,54})
            Test(!BreezeRoom.TryCast(new byte[bytes],88,91,1,0,out _,out _),"other data");
        Debug.Log("INK FX skills passed "+total+" checks, 65536 slot patterns, four frame steps.");
    }
}
#endif
