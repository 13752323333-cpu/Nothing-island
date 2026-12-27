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
        foreach(int id in styles)Assert(book.Purchase(id) && book.Wear(id),"unlock "+id);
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
                Assert(data.StepAnimal(key)==-1,"protected after reload");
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
    static void Population(){
        int first=0;
        for(int seed=1;seed<=80;seed++){
            var data=new DewLedger{inkSeed=seed};data.StartInk();
            int seen=0;
            for(int i=0;i<7;i++){
                int eligible=i==3?5:7;
                data.SettleInk(i,eligible);data.SettleInk(i,eligible);
                var mark=data.inkLives[i];
                int index=mark.key&3;
                Assert((eligible&(1<<index))!=0,"living slot");
                seen|=1<<mark.mood;
                if(i==0)first|=1<<index;
            }
            Assert(seen==127 && data.inkLives.Count==7,"individual island rolls");
        }
        Assert(first==7,"different starting hosts");
        int x=InkId.Of(InkId.Koi,0,384),y=x+1,z=x+2;
        var book=new DewLedger{inkSeed=105};book.StartInk();
        int ta=-1,tb=-1;
        for(int t=0;t<=660;t++){
            book.inkTime=t;
            if(book.StepAnimal(x)>=0 && ta<0)ta=t;
            if(book.StepAnimal(y)>=0 && tb<0)tb=t;
            book.StepAnimal(z);
        }
        Assert(ta>=0 && tb>=0 && ta!=tb && book.StainOf(z)>=0,"siblings have separate clocks");
        int left=book.StainOf(x),right=book.StainOf(y);
        Assert(book.ClearInk(0,x,left)==6 && book.StainOf(y)==right,"only the selected fish");
        book=DewLedger.Decode(JsonUtility.ToJson(book));
        for(int t=661;t<780;t++){
            book.inkTime=t;
            Assert(book.StepAnimal(x)<0 && book.StepAnimal(y)==right,"cooldown and persistent neighbour");
        }
        bool returned=false;
        for(int t=780;t<=1530;t++){
            book.inkTime=t;
            if(book.StepAnimal(x)>=0)returned=true;
        }
        Assert(returned && book.StainOf(y)==right && book.dew==6,"can return without duplication");
        Debug.Log("Ink population passed: 80 seeds, individual timers, unaffected siblings and reload.");
    }
    static void Wardrobe(){
        var empty=new InkArts(new DewLedger{worn=new[]{0,3,6,9}});
        Assert(empty.Hearts==3 && empty.Skill==0 && !empty.Has(0),"unowned / preview");
        var fast=Equip(0,3,6,9);
        var twin=Equip(1,4,7,10);
        var star=Equip(2,5,8,11);
        Assert(fast.Delay==.6f && fast.Hearts==4 && fast.Skill==1,"mist");
        Assert(twin.Petals==3 && twin.Guard>GuardTime+.24f && twin.Skill==2,"petals");
        Assert(star.Safety>1.97f && star.Skill==3,"tide");
        foreach(var arts in new[]{fast,twin,star,empty}){
            var duel=new InkDuel();
            duel.Begin(Roaming,Start+Look*6,Start,Look,arts,InkMood.Blame);
            Assert(duel.Hearts==arts.Hearts && duel.Petals==(arts.Has(3)?2:0),"opening spell");
            var dart=new Spark{At=Start+Vector3.up,Life=1,Owner=1};
            duel.Sparks[0]=dart;
            duel.Step(.02f,Start,Look,false,false,false,true);
            Assert(duel.Hearts==arts.Hearts-1 && !duel.Blossomed && duel.Grace==arts.Safety,"early cast");
            bool bonus=false;
            for(int k=0;k<230 && !duel.Ready;k++){
                duel.Step(.02f,Start,Look,true,false,false);
                foreach(var s in duel.Sparks)if(s.Life>0 && s.Friendly && (s.Power==3 || s.Swing))bonus=true;
            }
            Assert(duel.Ready && (!arts.Has(1) && !arts.Has(2) || bonus),"charge and empowered bolts");
            duel.Sparks[24]=new Spark{At=Start+Look*9,Life=1,Owner=1};
            int hp=duel.Hearts;
            duel.Step(.02f,Start,Look,false,false,false,true);
            Assert(duel.Blossomed && duel.Petals==0,"activation");
            int petals=0;
            foreach(var s in duel.Sparks)if(s.Life>0 && s.Lotus)petals++;
            Assert(petals==(arts.Skill==0?1:arts.Skill==2?5:3),"volley");
            if(arts.Skill==1)Assert(duel.Guard>0 && duel.Sparks[24].Life==0,"mist screen");
            if(arts.Skill==3)Assert(duel.Lull==2 && duel.Hearts==hp+1,"tide and healing");
            duel.Step(.02f,Start,Look,false,false,false,true);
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
                finder.Shore(0,4);
                finder.Offer(go.transform,"幼鹿",key,.8f,.74f,first);
                Assert(!finder.Pick.Live && data.inkLives.Count==0,"seeking cannot stain a clean animal");
            }
            data.SettleInk(0,4);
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
    static void Defense(){
        var duel=new InkDuel();
        duel.Begin(Roaming,Start+Look*6,Start,Look,default,InkMood.Envy);
        var chest=Start+Vector3.up;
        var incoming=new Spark{At=chest+Look*3,Velocity=-Look*9,Life=3,Owner=0};
        duel.Sparks[0]=incoming;
        Assert(duel.InDanger(Start),"incoming dart");
        Assert(!duel.InDanger(Start+Vector3.right*3) && !duel.InDanger(Start+Look*4),"clear of dart");
        incoming.At=chest+Look*1.02f;
        duel.Sparks[0]=incoming;incoming.Owner=1;duel.Sparks[1]=incoming;
        duel.Step(.05f,Start,Look,false,true,false);
        Assert(duel.Petals==2 && duel.Parried && duel.Sparks[0].Friendly && duel.Sparks[1].Power==3,"two timed returns");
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
                        state=d.Step(dt,Start,Look,true,false,false,true);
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
    internal static void Run(){Ledgers();Population();Marks();Wardrobe();Defense();Wild();}
}
#endif
