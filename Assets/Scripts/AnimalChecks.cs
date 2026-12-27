#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;

// Pure simulation with a private ledger. This never reads or changes the
// player's save or instantiates a second population.
internal static class AnimalChecks {
    static void Require(bool ok,string test){
        if(!ok)throw new InvalidOperationException("动物日常 · "+test);
    }
    static DewLedger Copy(DewLedger d)=>DewLedger.Decode(JsonUtility.ToJson(d));
    static int Hare(int n=0)=>InkId.Of(InkId.Shore,0,n);
    static void FeedingOnRoute(){
        var days=new AnimalDays(DewLedger.Decode("{\"inkSeed\":517}"));
        AnimalDay fish=null;
        for(int i=0;i<30;i++){
            days.Begin(.05f,Vector3.zero);
            fish=days.Get(Hare(3),AnimalKind.Fish);
            if(i==0){
                fish.task=Habit.Forage;fish.age=3;fish.duration=9;
                fish.meal=0;fish.hunger=.97f;
            }
            var shoal=Vector3.left*i*.11f;
            var point=fish.Drift(shoal,days.Player,.56f);
            fish.FeedOnRoute(point,.168f);
            if(i<8)Require(!fish.InReach && fish.meal==0,"moving food out of reach");
        }
        Require(fish.Dining && fish.meal>.28f && fish.hunger<.95f,"caught up with food");
    }
    static void Needs(){
        var data=DewLedger.Decode("{\"dew\":63,\"inkSeed\":317}");
        var days=new AnimalDays(data);
        Require(data.days.Count==0 && data.animalTime==0,"old ledger");
        days.Begin(.05f,Vector3.zero,720);
        var a=days.Get(Hare(),AnimalKind.Hare);
        var b=days.Get(Hare(1),AnimalKind.Hare);
        var owl=days.Get(Hare(2),AnimalKind.Owl);
        Require(a!=b && Abs(a.phase-b.phase)>.001f && a.appetite!=b.appetite,"individuals");
        Require(a.Bedtime(days.Time)<.1f && owl.Bedtime(days.Time)>.9f,"midday");
        Require(a.Bedtime(days.Time+480)>.9f && owl.Bedtime(days.Time+480)<.1f,"midnight");
        a.hunger=1;a.sleep=a.interest=0;
        b.hunger=b.interest=0;b.sleep=1;
        owl.interest=1;owl.sleep=owl.hunger=0;
        foreach(var d in data.days)d.age=d.duration;
        days.Begin(.05f,Vector3.zero);
        var eater=days.Get(Hare(),AnimalKind.Hare);
        Require(eater==a && a.Hungry,"seek at high hunger");
        Require(days.Get(Hare(1),AnimalKind.Hare).task==Habit.Rest,"rest at high fatigue");
        Require(days.Get(Hare(2),AnimalKind.Owl).task==Habit.Play,"play at high curiosity");
        for(int i=0;i<100;i++){
            days.Begin(.05f,Vector3.zero);
            days.Get(Hare(),a.kind);
            days.Get(Hare(1),b.kind);
            days.Get(Hare(2),owl.kind);
            if(i==59)Require(a.meal==0 && a.hunger==1 && !a.Dining,"no food at a distance");
            a.Reach(Vector3.right,i<59?2:0);
        }
        Require(a.Dining && a.Bite>.3f && a.hunger<.86f && a.meal>1.8f,"find food and eat");
        Require(b.Tuck>.95f && b.sleep<.7f && owl.play>.95f && owl.interest<.36f,"recovery");
        var saved=Copy(data);
        var again=new AnimalDays(saved);
        again.Begin(0,Vector3.zero);
        var back=again.Get(a.key,a.kind);
        Require(saved.days.Count==3 && back.trait==a.trait && back.turn==a.turn &&
            back.task==a.task && back.hunger==a.hunger && back.meal==a.meal && back.age==a.age,"saved meal");
        int turn=back.turn;
        again.Begin(121,Vector3.zero);
        Require(again.Get(back.key,back.kind)==back && back.turn>=turn+6,"away");
        again.Begin(47000,Vector3.zero);
        Require(again.Get(back.key,back.kind).Valid(again.Time),"long absence");
        Require(saved.dew==63 && saved.inkLives.Count==0 && saved.purifications==0,"no gifts");
        saved.days.Add(new AnimalDay{key=155});
        saved.days.Add(back);
        Require(Copy(saved).days.Count==3,"bad or repeated data");
    }
    static void Responses(){
        var data=new DewLedger{inkSeed=529};
        var days=new AnimalDays(data);
        var visitor=Vector3.forward*3;
        var motions=new HashSet<Vector3>();
        for(int i=0;i<7;i++){
            int id=InkId.Of(InkId.Forest,i,94);
            var d=new AnimalDay();
            d.Identify(id,AnimalKind.Hedgehog,529);
            var other=new AnimalDay{name="刺猬",point=Vector3.right*2,kind=d.kind};
            for(int j=0;j<24;j++){
                days.Begin(.05f,visitor);
                other.shown=days.Frame;
                d.other=other;
                d.Think(days,i);
            }
            d.other=other;
            var goal=d.Aim(Vector3.zero,visitor,1);
            Require(goal.sqrMagnitude<=1.01f && motions.Add(goal),"distinct motion "+i);
            bool reaction=i switch{
                InkMood.Fear=>goal.z<-.49f && d.Fright>.05f,
                InkMood.Anger=>d.Excited>=.99f && d.Tempo>1,
                InkMood.Alone=>goal.x>.59f && d.Tempo<1,
                InkMood.Haste=>d.Tempo>1.4f,
                InkMood.Envy=>goal.x>.06f && d.Excited>.5f,
                InkMood.Blame=>goal.z<0 && d.Tuck>.7f,
                _=>d.Tuck>.89f && d.Tempo<.16f
            };
            Require(reaction,"response "+i);
            var phase=d.phase;
            days.Begin(.05f,visitor);d.Think(days,-1);
            Require(d.mood==-1 && d.relief>.9f && d.phase==phase && d.key==id,"cleansed "+i);
        }
        AnimalDay light=null;
        int first=InkId.Firefly(2,0,-1);
        days.Light(ref light,first);
        float glimmer=light.phase;
        days.Light(ref light,InkId.Firefly(1,-16,4));
        Require(light.phase!=glimmer && data.days.Count==0,"borrowed light");
        days.Light(ref light,first);
        Require(light.phase==glimmer,"same cell");
        Require(data.dew==0 && data.purifications==0,"mood grants no reward");
    }
    static void Nests(){
        var data=new DewLedger{inkSeed=211};
        var cell=new Vector3Int(27,94,-12);
        int id=data.Pen(cell,Piece.Hare),sibling=data.Pen(cell+Vector3Int.right,Piece.Hare);
        data.inkLives.Add(new DewLedger.InkFate{key=id,mood=InkMood.Anger});
        var days=new AnimalDays(data);
        days.Begin(.08f,Vector3.zero);
        days.Get(id,AnimalKind.Hare);days.Get(sibling,AnimalKind.Hare);
        data=Copy(data);
        days=new AnimalDays(data);
        Require(id!=sibling && id==days.Pen(cell,Piece.Hare) && data.StainOf(id)==1,"nest across saves");
        days.Forget(id);
        Require(data.days.Count==1 && data.days[0].key==sibling && data.StainOf(id)<0,"retire one");
        Require(days.Pen(cell,Piece.Hare)!=id && data.purifications==0,"fresh occupant");
        data.nests.Clear();
        Require(Copy(data).days.Count==0,"deleted nests");
    }
    static void Company(){
        var life=new AnimalDays(new DewLedger{inkSeed=1171});
        life.Begin(.05f,Vector3.zero);
        var first=life.Get(Hare(),AnimalKind.Hare);
        var second=life.Get(Hare(1),AnimalKind.Hare);
        var bird=life.Get(Hare(2),AnimalKind.Owl);
        first.task=Habit.Play;first.age=0;
        life.See(first,Vector3.zero,.21f);
        life.See(second,Vector3.right*2,.21f);
        life.See(bird,Vector3.right,.12f);
        life.Begin(.05f,Vector3.zero);
        life.Get(first.key,first.kind);
        Require(first.other==second,"prefer familiar company");
        for(int tick=0;tick<32;tick++){
            life.See(first,Vector3.zero,.21f);
            life.See(bird,Vector3.right,.12f);
            life.Begin(.05f,Vector3.zero);
            life.Get(first.key,first.kind);
        }
        Require(first.other==bird,"find new company when a neighbour leaves");
        first.task=Habit.Rest;
        life.Begin(.05f,Vector3.zero);life.Get(first.key,first.kind);
        Require(first.other==null,"stop following to sleep");
    }
    static void Population(){
        var book=new DewLedger{inkSeed=1181};
        var life=new AnimalDays(book);
        const int species=1+(int)AnimalKind.Turtle,n=species*12;
        int[] habits=new int[n];
        bool independent=false;
        for(int tick=0;tick<2400;tick++){
            life.Begin(.1f,Vector3.zero);
            for(int j=0;j<n;j++){
                var d=life.Get(InkId.Of(InkId.Forest,3,j),(AnimalKind)(j%species));
                habits[j]|=1<<(int)d.task;
                if(d.Hungry && d.age>=1)d.Reach(Vector3.zero);
                if(j>=species && d.task!=book.days[j-species].task)independent=true;
                if(!d.Valid(life.Time))throw new InvalidOperationException("invalid individual "+j);
            }
        }
        for(int j=0;j<n;j++)Require((habits[j]&14)==14,"all three activities "+j);
        Require(independent && book.days.Count==n && Copy(book).days.Count==n && book.dew==0,"fixed population");
        Debug.Log($"动物日常 · {n} 个体，各 240 秒，逐只完成觅食、休息、玩耍");
    }
    // A fixed camera neighbourhood with a mix of visible and distant
    // residents. Measure the simulation separately from the renderer.
    [MenuItem("Kongling/Measure Animal Routines")]
    public static void Measure(){
        const int slots=140,lights=160,ticks=1800,warm=120;
        const float step=1/60f;
        var life=new AnimalDays(new DewLedger{inkSeed=1181});
        var bugs=new AnimalDay[lights];
        var locations=new Vector3[slots+lights];
        for(int i=0;i<locations.Length;i++)
            locations[i]=ForestMesh.Rad(i*2.39996f)*(i>=96 && i<slots?65:2+i%36);
        var timer=new System.Diagnostics.Stopwatch();
        long before=0,contacts=0;
        for(int frame=-warm;frame<ticks;frame++){
            if(frame==0){
                before=GC.GetAllocatedBytesForCurrentThread();
                timer.Start();
            }
            life.Begin(step,Vector3.zero);
            for(int j=0;j<locations.Length;j++){
                var d=j<slots?life.Get(InkId.Of(InkId.Forest,3,j),(AnimalKind)(j%16)):
                    life.Light(ref bugs[j-slots],InkId.Firefly(3,j-slots,0));
                var at=d.Aim(locations[j],life.Player,.76f);
                life.See(d,at,.17f);
                if(d.Hungry)d.Reach(at);
                if(d.other!=null)contacts++;
            }
        }
        timer.Stop();
        long bytes=GC.GetAllocatedBytesForCurrentThread()-before;
        Require(contacts>0 && life.nearby.Count==96+lights,"benchmark coverage");
        Debug.Log($"动物日常 · {slots+lights} 个体，{ticks} 次更新，每帧 {timer.Elapsed.TotalMilliseconds/ticks:F4} ms，预热后共分配 {bytes} B，结伴 {contacts} 次");
    }
    [MenuItem("Kongling/Check Animal Routines")]
    internal static void Run(){
        Needs();FeedingOnRoute();Responses();Nests();Company();Population();
        Debug.Log("动物日常 · 需求、日夜、七种情绪、离岛、读档、家园身份、种群检查通过");
    }
}
#endif
