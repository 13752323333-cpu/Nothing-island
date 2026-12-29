#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using static InkDuel;

internal static class InkChecks {
    static readonly Vector3 Start=Vector3.up*172,Look=Vector3.forward;
    static void Assert(bool ok,string note){
        if(!ok)throw new System.InvalidOperationException("净墨 · "+note);
    }
    static InkArts Equip(params int[] styles){
        var book=new DewLedger{dew=999};
        foreach(int id in styles)Assert(book.Exchange(VillageMarket.Seller(IslandItems.Wear+id),IslandItems.Wear+id,false)==null && book.Wear(id),"unlock "+id);
        foreach(int teacher in new[]{0,1,2,3,4})Assert(book.Study(teacher,InkManual.Lesson(teacher)),"study");
        Assert(book.BindScroll(3,InkManual.Bloom),"slot finisher");
        return new InkArts(book);
    }
    static void Ledgers(){
        var data=DewLedger.Decode("{\"dew\":31,\"owned\":1,\"worn\":[0,-1,-1,-1]}");
        Assert(data.dew==31 && data.purifications==0 && new InkArts(data).Has(0),"pre-ink save");
        Assert(DewLedger.Decode("{\"purifications\":-43}").purifications==0,"negative count");
        // Seven different animals can be helped in any order. Validate
        // saves between them, including a second animal with the same mood.
        data.inkSeed=101;data.StartInk();
        for(int cycle=0;cycle<9;cycle++){
            for(int j=0;j<7;j++){
                int ticket=data.purifications;
                int key=InkId.Of(InkId.Forest,j,cycle),mood=(j*3+cycle)%7;
                data.inkLives.Add(new DewLedger.InkFate{key=key,mood=mood});
                data=DewLedger.Decode(JsonUtility.ToJson(data));
                Assert(data.ClearInk(ticket,key,(mood+1)%7)==0,"wrong emotion");
                Assert(data.ClearInk(ticket,key,mood)==(j==6?24:6),"clear "+ticket);
                data=DewLedger.Decode(JsonUtility.ToJson(data));
                Assert(data.ClearInk(ticket,key,mood)==0 && data.purifications==ticket+1,"duplicate "+ticket);
                Assert(data.StainOf(key)==-1,"protected after reload");
            }
            Assert(data.inkSet==0 && data.inkRounds==cycle+1 && data.dew==31+(cycle+1)*60,"seven moods");
        }
        int a=InkId.Of(InkId.Buddy,0,1),b=InkId.Of(InkId.Buddy,0,2);
        data.inkLives.Add(new DewLedger.InkFate{key=a,mood=2});
        data.inkLives.Add(new DewLedger.InkFate{key=b,mood=2});
        data=DewLedger.Decode(JsonUtility.ToJson(data));
        Assert(data.ClearInk(data.purifications,a,2)==6 && data.StainOf(b)==2,"separate individuals");
        data.dew=999997;
        Assert(data.ClearInk(data.purifications,b,2)==2 && data.dew==999999 && data.inkSet==4,"repeat and wallet limit");
        for(int light=1;light<=2;light++){
            var rain=new RainStory(false);
            Assert(rain.Help(0,0,light) && rain.FirstLight==light && !rain.Help(0,0,3-light),"rabbit choice");
        }
    }
    internal static void RemedyGifts(){
        var data=new DewLedger{inkSeed=97};
        int[] kinds={0,2,3,1,2,3,0};
        for(int i=0;i<7;i++){
            int key=InkId.Of(InkId.Forest,i,5),kind=kinds[i],count=i%3==2?2:1;
            data.inkLives.Add(new DewLedger.InkFate{key=key,mood=i});
            data=DewLedger.Decode(JsonUtility.ToJson(data));
            var bag=data.OpenBag(false);
            int before=data.herbs[kind];
            Assert(data.InkRemedy(i)==(kind,count) && data.herbs[kind]==before,"preview "+i);
            Assert(data.ClearInk(i,key,(i+1)%7,out var wrong)==0 && wrong.count==0,"wrong target");
            Assert(data.ClearInk(i,key,i,out var drop)==(i==6?24:6) && drop==(kind,count),"bundle "+i);
            Assert(data.ClearInk(i,key,i,out var repeat)==0 && repeat.count==0,"claimed once");
            int slot=bag.Find(IslandItems.Herb+kind);
            Assert(slot>=0 && bag.At(slot).count==before+count && data.herbs[kind]==before+count,"live bag "+i);
        }
        Assert(data.dew==60 && data.herbs[0]==2 && data.herbs[1]==1 && data.herbs[2]==2 &&
            data.herbs[3]==4 && data.UntilDoubleHerb==2,"first seven");
        data=new DewLedger{inkSeed=81,dew=999999,herbs=new[]{98,99,20,99}};
        int a=InkId.Of(InkId.Forest,2,1),b=InkId.Of(InkId.Forest,3,2),c=InkId.Of(InkId.Forest,5,3);
        data.inkLives.Add(new DewLedger.InkFate{key=a,mood=0});
        data.inkLives.Add(new DewLedger.InkFate{key=b,mood=0});
        data.inkLives.Add(new DewLedger.InkFate{key=c,mood=0});
        data.StartInk();
        Assert(data.ClearInk(0,a,0)==0 && data.herbs[0]==99,"full wallet");
        Assert(data.ClearInk(1,b,0)==0 && data.herbs[2]==21,"overflow to lowest stock");
        data=DewLedger.Decode(JsonUtility.ToJson(data));
        Assert(data.ClearInk(2,c,0,out var pair)==0 && pair==(2,2) && data.herbs[2]==23,"same mood double");
        data.herbs[2]=99;data.dew=0;
        data.RefreshInk(1900000000);
        data.RefreshInk(data.nextInkUtc);
        var host=data.inkLives[0];
        Assert(data.ClearInk(3,host.key,host.mood,out var full)==6 && full.count==0 &&
            data.herbs[2]==99 && data.dew==6,"full herbs still grant dew");
        data.purifications=5;
        data.herbs[1]=98;
        host=data.inkLives[0];
        Assert(data.ClearInk(5,host.key,host.mood,out var last)==6 && last==(1,1) && data.herbs[1]==99,
            "last remaining space");
    }
    static void Population(){
        const long start=1900000000,period=10800;
        int first=0;
        DewLedger Reload(DewLedger b)=>DewLedger.Decode(JsonUtility.ToJson(b));
        for(int seed=1;seed<=80;seed++){
            var data=new DewLedger{inkSeed=seed};
            Assert(data.RefreshInk(start) && data.nextInkUtc==start+period,"three hours");
            int seen=0;
            for(int i=0;i<7;i++){
                var mark=data.inkLives[i];
                int index=mark.key&3;
                Assert(mark.Island==i && (mark.key>>24)==InkId.Shore &&
                    ShoreKin.LivingAt(i,index*3),"only living shore slots");
                seen|=1<<mark.mood;
                if(i==0)first|=1<<index;
            }
            Assert(seen==127 && data.inkLives.Count==7,"seven islands, seven moods");
            for(int i=0;i<7;i++){
                var a=data.inkLives[0];
                Assert(data.ClearInk(i,a.key,a.mood)==(i==6?24:6),"one reward");
                data=Reload(data);
                Assert(!data.RefreshInk(start+i+1) && data.inkLives.Count==6-i && data.StainOf(a.key)<0,"no top up");
                Assert(data.ClearInk(i,a.key,a.mood)==0,"no double claim");
            }
            Assert(data.inkRounds==1 && data.purifications==7 && data.dew==60,"collection independent of refresh");
            data=Reload(data);
            Assert(!data.RefreshInk(start-10) && !data.RefreshInk(start+period-1) && data.inkLives.Count==0,"empty until boundary");
            Assert(data.RefreshInk(start+period) && data.inkLives.Count==7,"exact boundary");
            Assert(!data.RefreshInk(start+period) && data.nextInkUtc==start+2*period,"one refresh");
            data=Reload(data);
            Assert(data.RefreshInk(start+12*period+95) && data.inkLives.Count==7 &&
                data.nextInkUtc==start+13*period && data.dew==60,"offline skip, no backlog");
        }
        Assert(first==7,"different starting hosts");
        var partial=new DewLedger{inkSeed=79,inkSet=63,purifications=6};
        partial.nextInkUtc=start;
        partial.RefreshInk(start);
        var last=partial.inkLives.Find(a=>a.mood==6);
        Assert(partial.ClearInk(6,last.key,6)==24 && partial.inkRounds==1 &&
            !partial.RefreshInk(start+1) && partial.inkLives.Count==6,"collection cannot spawn a wave");
        var empty=Reload(new DewLedger{inkSeed=73,inkTime=99,visitedShores=127,purifications=12,inkSet=6});
        Assert(empty.RefreshInk(start) && empty.inkLives.Count==0 && empty.inkSet==6 &&
            !Reload(empty).RefreshInk(start+period-1),"migrate cleared old world");
        int x=InkId.Of(InkId.Forest,2,14),y=x+1;
        var old=new DewLedger{inkSeed=105,visitedShores=4};
        old.inkLives.Add(new DewLedger.InkFate{key=x,mood=3});
        old.inkLives.Add(new DewLedger.InkFate{key=y,mood=4});
        old=Reload(old);
        Assert(old.RefreshInk(start) && old.inkLives.Count==1 && old.StainOf(y)==4,"bound old swarms");
        var book=new DewLedger{inkSeed=105};
        Assert(book.RefreshInk(start,x) && book.StainOf(x)>=0 && book.inkLives.Count==7,"local wildlife uses one place");
        Assert(book.ClearInk(0,x,book.StainOf(x))==6,"clean forest");
        book=Reload(book);
        for(int t=1;t<period;t++)
            Assert(!book.RefreshInk(start+t,y) && book.inkLives.Count==6 && book.StainOf(x)<0 && book.StainOf(y)<0,"no replacement");
        Debug.Log("Ink population passed: 80 seeds, 3-hour waves, empty saves, migration, exact boundary and offline catch-up.");
    }
    internal static void Clearings(Meadow world,DewCraft art){
        const long now=1900000000;
        int min=int.MaxValue,max=0,bodies=0;
        for(int seed=1;seed<=24;seed++){
            var book=new DewLedger{inkSeed=seed};
            Assert(book.RefreshInk(now) && book.SpreadInk(world),"first survey");
            int total=book.inkLives.Count;
            min=Mathf.Min(min,total);max=Mathf.Max(max,total);
            var seen=new System.Collections.Generic.HashSet<int>();
            int[] moods=new int[7];
            foreach(var host in book.inkLives){
                int island=host.Island;
                Assert(seen.Add(host.key) && book.StainOf(host.key)==host.mood,"duplicate host");
                Assert((moods[island]&(1<<host.mood))==0,"duplicate local mood");
                moods[island]|=1<<host.mood;
                if(!WildPasture.Resident(host.key))continue;
                Assert(WildPasture.Locate(world,host.key,out var at),"unreachable clearing");
                Assert((at-WildPasture.Origin(world,island)).sqrMagnitude>=144,"spawn occupied");
            }
            for(int i=0;i<7;i++)Assert(DewLedger.Count(moods[i])>=5,"sparse island "+i+" seed "+seed+" mask "+moods[i]);
            var last=book.inkLives[total-1];
            if(seed==1){
                var life=new AnimalDays(book);
                foreach(var mark in book.inkLives){
                    if(!WildPasture.Resident(mark.key))continue;
                    WildPasture.Locate(world,mark.key,out var at);
                    life.Begin(.05f,at);
                    life.pasture.Step(world,art,book,life,mark.Island,true);
                    Assert(life.nearby.Exists(a=>a.key==mark.key),"missing resident "+mark.key);
                    bodies++;
                }
            }
            Assert(book.ClearInk(0,last.key,last.mood)==6 && book.ClearInk(0,last.key,last.mood)==0,"one reward");
            book=DewLedger.Decode(JsonUtility.ToJson(book));
            Assert(!book.SpreadInk(world) && book.inkLives.Count==total-1 && book.StainOf(last.key)<0,"no top up");
            Assert(book.RefreshInk(now+DewLedger.InkPeriod) && book.SpreadInk(world),"next wave");
            var old=new DewLedger{inkSeed=seed};
            old.RefreshInk(now);
            var a=old.inkLives[0];
            old.ClearInk(0,a.key,a.mood);
            old.lured=last.key;
            old.SpreadInk(world);
            Assert(!old.inkLives.Exists(m=>m.Island==0 || m.key==last.key),"cleared island or tamed animal");
        }
        Debug.Log($"Ink clearings: 24 seeds, {min}–{max} hosts per wave, {bodies} verified bodies.");
    }
    static void Wardrobe(){
        var empty=new InkArts(new DewLedger{worn=new[]{0,3,6,9}});
        Assert(empty.Hearts==3 && empty.Skill==0 && !empty.Has(0),"unowned / preview");
        var fast=Equip(0,3,6,9);
        var twin=Equip(1,4,7,10);
        var star=Equip(2,5,8,11);
        Assert(fast.Delay==.48f && fast.Hearts==5 && fast.Skill==1,"mist");
        Assert(twin.Petals==2 && twin.ParryWindow>.26f && twin.ParryWindow<twin.GuardRecovery && twin.Skill==2,"petals");
        Assert(star.Safety==2.8f && star.Skill==3,"tide");
        foreach(var arts in new[]{fast,twin,star,Equip(0)}){
            var duel=new InkDuel();
            duel.Begin(Roaming,Start+Look*6,Start,Look,arts,InkMood.Blame);
            Assert(duel.Hearts==arts.Hearts && duel.Petals==(arts.Has(3)?3:0),"opening spell");
            var dart=new Spark{At=Start+Vector3.up,Life=1,Owner=1};
            duel.Sparks[0]=dart;
            duel.Step(.02f,Start,Look,false,false,false,sign:InkManual.Bloom);
            Assert(duel.Hearts==arts.Hearts-1 && !duel.Blossomed && duel.Grace==arts.Safety,"early cast");
            bool bonus=false;
            for(int k=0;k<230 && !duel.Ready;k++){
                duel.Step(.02f,Start,Look,true,false,false);
                foreach(var s in duel.Sparks)if(s.Life>0 && s.Friendly && (s.Power==5 || s.Swing))bonus=true;
            }
            Assert(duel.Ready && (!arts.Has(1) && !arts.Has(2) || bonus),"charge and empowered bolts");
            duel.Sparks[24]=new Spark{At=Start+Look*9,Life=1,Owner=1};
            if(arts.Has(5))duel.RestoreHearts(1);
            int hp=duel.Hearts;
            duel.Step(.02f,Start,Look,false,false,false,sign:InkManual.Bloom);
            Assert(duel.Blossomed && duel.Petals==0,"activation");
            int petals=0;
            foreach(var s in duel.Sparks)if(s.Life>0 && s.Lotus)petals++;
            Assert(petals==(arts.Skill==0?1:arts.Skill==1?2:arts.Skill==2?7:4),"volley");
            if(arts.Skill==1)Assert(duel.Guard==2.4f && duel.Sparks[24].Life==0,"mist screen");
            if(arts.Skill==3)Assert(duel.Lull==3.5f && duel.Hearts==hp+2,"tide and healing");
            duel.Step(.02f,Start,Look,false,false,false,sign:InkManual.Bloom);
            Assert(!duel.Blossomed,"no free recast");
        }
    }
    static void Marks(){
        var shader=Resources.Load<Shader>("InkBlot");
        Assert(shader && shader.isSupported && !ShaderUtil.ShaderHasError(shader),"drop shader");
        var model=new Material(shader);
        try{
            int pass=model.FindPass("INK_DEPTH");
            Assert(pass>=0 && string.Equals(shader.FindPassTagValue(pass,new UnityEngine.Rendering.ShaderTagId("LightMode")).name,
                "ShadowCaster",System.StringComparison.OrdinalIgnoreCase),
                "moving ink must occlude the cloud deck");
        }finally{Object.DestroyImmediate(model);}
        var drop=new ForestMesh(421).InkDrop();
        try{
            var n=drop.normals;
            Assert(drop.vertexCount>800 && n.Length==drop.vertexCount && drop.bounds.size.y>1.8f,"drop silhouette");
            foreach(var normal in n)Assert(normal.sqrMagnitude>.9f && normal.sqrMagnitude<1.1f,"finite ink normals");
        }finally{Object.DestroyImmediate(drop);}
        var go=new GameObject("Ink test wildlife");
        go.transform.position=Start+Look*5;
        try{
            var finder=new InkSearch();
            var data=new DewLedger{inkSeed=127};data.StartInk();
            int key=InkId.Of(InkId.Shore,0,2);
            var first=new object();
            for(int press=0;press<40;press++){
                finder.Begin(data,Start,Look,true,default);
                finder.Offer(go.transform,"幼鹿",key,.8f,.74f,first);
                Assert(!finder.Pick.Live && data.inkLives.Count==0,"seeking cannot stain a clean animal");
            }
            data.inkLives.Add(new DewLedger.InkFate{key=key,mood=InkMood.Fear});
            data=DewLedger.Decode(JsonUtility.ToJson(data));
            finder.Begin(data,Start,Look,true,default);
            finder.Offer(go.transform,"幼鹿",key,.8f,.74f,first);
            var deer=finder.Pick;
            Assert(deer.Live && deer.Name=="幼鹿","visible animal");
            var screen=new GameObject("Ink test obstacle"){layer=IslandContact.Layer};
            try{
                screen.transform.position=Start+Look*2.5f+Vector3.up*1.4f;
                screen.AddComponent<BoxCollider>().size=new Vector3(1.5f,3,.3f);
                Physics.SyncTransforms();
                void Sight(Vector3 from,bool visible){
                    finder.Begin(data,from,Look,true,deer);
                    finder.Offer(go.transform,"幼鹿",key,.8f,.74f,first);
                    Assert(finder.Trail.Key==key && finder.Pick.Live==visible && finder.Present==visible,
                        "occluded, out of range and clear sight");
                    Assert(data.inkLives.Count==1 && data.StainOf(key)==deer.Mood && data.purifications==0 && data.dew==0,
                        "direction hints cannot clear ink");
                }
                Sight(Start,false);
                Sight(Start+Vector3.right*4,true);
                Sight(Start+Vector3.right*(InkSearch.Reach+1),false);
            }finally{Object.DestroyImmediate(screen);}
            finder.Begin(data,Start,Look,true,deer);
            finder.Offer(go.transform,"小野兔",InkId.Of(InkId.Shore,0,0),.4f,.38f,new object());
            Assert(!finder.Present && !finder.Pick.Live,"pool identity");
            var wash=new InkWash();
            wash.Invite(deer,12);
            Assert(wash.Ticket==12 && wash.Revealed && wash.Mood==data.StainOf(key),"invite");
            var at=deer.Point;
            wash.Unbind(deer,at);
            go.transform.position+=Look;
            Assert(!wash.Waiting && wash.At==at && wash.Tether && wash.Host.Point!=at,"detached wandering host");
            wash.Release(at);
            Assert(wash.Fade>0 && wash.BloomAt==deer.Point && !wash.Waiting && wash.Ticket<0,"back to the animal");
            wash.Invite(deer,13);wash.Unbind(deer,at);go.SetActive(false);
            wash.Release(at);
            Assert(!deer.Live && wash.BloomAt==at && wash.Ticket<0,"pooled out of sight");
        }finally{Object.DestroyImmediate(go);}
    }
    static void Reactions(){
        var d=new InkDuel();
        var gear=Equip(0,3,6);
        foreach(float dt in new[]{1f/24,1f/60,1f/120,.06f}){
            void Begin(int mood=InkMood.Fear)=>d.Begin(Roaming,Start+Look*6,Start,Look,gear,mood);
            void Tick(int sign=0)=>d.Step(dt,Start,Look,false,false,false,sign:sign);
            void Bolt(int i=0){
                d.Sparks[0]=new Spark{At=d.Foes[i].Position,Life=1,Owner=i,Friendly=true,Power=1};
                Tick();
            }
            d.Begin(Roaming,Start+Look*6,Start,Look,default,InkMood.Fear);
            Bolt();Bolt();Bolt();
            Assert(d.Foes[0].Hearts==3 && d.Reaction==Combo.Chime,"unarmed triple");
            Begin(InkMood.Envy);
            Bolt();Bolt();Bolt(1);
            Assert(d.Reaction==Combo.None,"target change resets chain");
            for(int i=0;i*dt<1.8f;i++)Tick();
            Bolt(1);Bolt(1);
            Assert(d.Reaction==Combo.None,"chain expires");
            Begin();Tick(InkSigns.Frost);Bolt();Bolt();
            Assert(d.Foes[0].Hearts==3 && d.Reaction==Combo.Shatter && !d.FrostReady && d.Frost>0,"one shatter per cast");
            Begin(InkMood.Blame);
            int hp=d.Foes[0].Hearts;
            Tick(InkSigns.Frost);Tick(InkSigns.Return);
            Assert(d.Reaction==Combo.Gale && d.Reacted==6 && d.Foes[0].Hearts==hp &&
                d.Foes[1].Hearts==1 && d.Foes[2].Hearts==1 && d.Guard>0,"gale respects shield");
            Begin();Tick(InkSigns.Return);
            Assert(d.ReactionTime==0 && d.Foes[0].Hearts==7,"no carry to next clash");
        }
    }
    static void Defense(){
        var duel=new InkDuel();
        duel.Begin(Roaming,Start+Look*6,Start,Look,Equip(0),InkMood.Envy);
        var chest=Start+Vector3.up;
        var incoming=new Spark{At=chest+Look*3,Velocity=-Look*9,Life=3,Owner=0};
        duel.Sparks[0]=incoming;
        Assert(duel.InDanger(Start),"incoming dart");
        Assert(!duel.InDanger(Start+Vector3.right*3) && !duel.InDanger(Start+Look*4),"clear of dart");
        incoming.At=chest+Look*1.02f;
        duel.Sparks[0]=incoming;incoming.Owner=1;duel.Sparks[1]=incoming;
        duel.Step(.05f,Start,Look,false,true,false);
        Assert(duel.Petals==1 && duel.Perfect && duel.Sparks[0].Life==0 && duel.Sparks[1].Life==0,"two blocks, one opening");
        Assert(!duel.InDanger(Start) && duel.Hearts==3,"reflected light is safe");
        duel.Begin(Roaming,Start+Look*6,Start,Look);
        for(int i=0;i<3;i++){
            if(i>0)for(int frame=0;frame<23;frame++)duel.Step(.05f,Start,Look,false,false,false);
            incoming.Owner=0;duel.Sparks[0]=incoming;
            duel.Step(.06f,Start,Look,false,false,false);
        }
        Assert(duel.Retry>0 && !duel.InDanger(Start),"recovery protection");
    }
    static void Wild(){
        var d=new InkDuel();
        int trials=0;
        foreach(float dt in new[]{1/120f,1/60f,1/24f,.06f}){
            foreach(var a in new[]{default,Equip(0,3,6,9),Equip(1,4,7,10),Equip(2,5,8,11)}){
                for(int i=-1;i<21;i++){
                    int chapter=i<0?0:Roaming;
                    void Begin()=>d.Begin(chapter,Start+Look*6,Start,Look,a,Mathf.Max(i,0)%7,i/7);
                    Begin();
                    var state=End.Playing;
                    for(int j=0;j*dt<35 && state==End.Playing;j++){
                        int center=d.Foes[0].Hearts;
                        bool shield=d.Protected;
                        state=d.Step(dt,Start,Look,true,false,false,sign:d.Ready?InkManual.Bloom:0);
                        if(shield && d.Protected)Assert(center==d.Foes[0].Hearts,"protected knot");
                        Assert(d.Hearts>=0 && d.Hearts<=a.Hearts,"heart range");
                    }
                    Assert(state==End.Cleared,"ranged clear "+i+" / "+a.Spell+" / "+dt);
                    Begin();
                    state=End.Playing;
                    for(int j=0;j*dt<9 && state==End.Playing;j++)state=d.Step(dt,Start,Look,false,false,true);
                    Assert(state==End.Soothed && d.Foes[0].Hearts==d.Foes[0].MaxHearts,"listen");
                    Begin();
                    Assert(d.Step(dt,Start+Vector3.right*35,Look,true,false,false)==End.Retreat,"retreat");
                    d.Stop();Assert(!d.Active && d.Target==-1 && !d.Wild,"detached");
                    trials++;
                }
            }
        }
        Debug.Log($"Ink trials passed: {trials} fights at four frame steps, clear, listen, retreat, 12 looks and 9 saved circles.");
    }
    [MenuItem("Kongling/Check Ink Purification")]
    internal static void Run(){Ledgers();RemedyGifts();Population();Marks();Wardrobe();Defense();Reactions();Wild();}
}
#endif
