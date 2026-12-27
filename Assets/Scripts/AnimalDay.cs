using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

internal enum AnimalKind {
    Hare,Deer,Fox,Finch,Owl,Whale,Jelly,Frog,Hedgehog,Snail,Swift,Chick,Fish,Ray,Koi,Crab,Firefly,
    SeaAngel,Moray,FlyingFish,Puffer,Octopus,SeaDragon,Seahorse,Turtle
}
internal enum Habit { Roam, Forage, Rest, Play }

// The slot belongs to the animal, not to the renderer it borrows. Only the
// small, public part of its day goes in the save. In particular there is no
// reference to a mesh, a Unity instance ID or a position in a streamed scene.
[Serializable]
internal sealed partial class AnimalDay {
    public int key,turn;
    public double seen;
    public Habit task;
    public float hunger,sleep,interest,age,duration,meal,travel;
    internal AnimalKind kind;
    internal float appetite,endurance,curiosity,phase,beat;
    internal int trait;
    internal bool nocturnal;
    internal double solarOffset=DayPlan.First;
    uint seed;
    internal static uint Mix(uint v){
        unchecked{
            v^=v>>16;v*=0x7feb352d;v^=v>>15;v*=0x846ca68b;return v^(v>>16);
        }
    }
    float Draw(int n)=>(Mix(unchecked(seed+0x9e3779b9u*(uint)n))>>8)*(1f/16777216);
    internal void Identify(int id,AnimalKind species,int world){
        key=id;kind=species;
        seed=Mix(unchecked((uint)id^(uint)world*0x9e3779b9u));
        trait=(int)(seed%4);
        nocturnal=species==AnimalKind.Owl || species==AnimalKind.Fox || species==AnimalKind.Hedgehog ||
            species==AnimalKind.Firefly || species==AnimalKind.Frog || species==AnimalKind.Moray ||
            species==AnimalKind.Crab;
        appetite=(.72f+Draw(1)*.52f)*(trait==0?1.43f:species==AnimalKind.Chick?1.24f:1);
        endurance=(.77f+Draw(2)*.45f)*(trait==1?.73f:1);
        curiosity=(.71f+Draw(3)*.48f)*(trait==2?1.49f:trait==3?.81f:1);
        phase=Draw(4)*PI*2;
        beat=.83f+Draw(5)*.37f;
    }
    internal bool Valid(double now)=>(key>>24)>0 && (key>>24)<=InkId.Plot && turn>0 && turn<100000000 &&
        (uint)task<=3 && seen>=0 && seen<=now && duration>0 && duration<=45 && age>=0 && age<=duration &&
        meal>=0 && meal<=45 && hunger>=0 && hunger<=1 && sleep>=0 && sleep<=1 &&
        interest>=0 && interest<=1 && travel>=0 && travel<1e10f;
    internal bool Hungry=>task==Habit.Forage;
    internal float SeekTime=>.88f+Draw(turn*7+9)*1.54f;
    internal float Heading=>phase+(float)(turn*2.399963229728653%(2*System.Math.PI));
    // The dusk feeders rise when the other animals wind down. Individuals
    // keep slightly different waking hours even on the same branch.
    internal float Bedtime(double time){
        float minutes=(float)((time*DayPlan.Rate+solarOffset)%DayPlan.Day);
        float sun=Cos((minutes-DayPlan.Day*.5f)*(PI*2/DayPlan.Day)+(Draw(6)-.5f)*.84f);
        return Clamp01(.5f+(nocturnal?sun:-sun)*.86f);
    }
    void Choose(double time,int mood){
        int i=++turn*7+10;
        float bedtime=Bedtime(time);
        float eat=hunger+.117f*Draw(i)+(trait==0?.083f:0);
        float nap=sleep+.117f*Draw(i+1)+.17f*bedtime;
        float fun=interest+.13f*Draw(i+2)+(trait==2?.078f:0);
        if(mood==InkMood.Grief || mood==InkMood.Blame){nap+=.24f;fun-=.21f;}
        if(mood==InkMood.Anger || mood==InkMood.Alone || mood==InkMood.Envy)fun+=.19f;
        if(mood==InkMood.Haste || mood==InkMood.Fear)nap-=.18f;
        float watch=.39f+.17f*Draw(i+3)+(trait==3?.097f:0);
        if(task==Habit.Roam)watch-=.24f;
        // Even a frightened animal eventually needs to eat or sleep.
        if(hunger>.95f)eat+=.73f;
        if(sleep>.97f)nap+=.51f;
        var choice=Max(Max(eat,nap),Max(fun,watch));
        task=choice==eat?Habit.Forage:choice==nap?Habit.Rest:choice==fun?Habit.Play:Habit.Roam;
        float u=Draw(i+4);
        duration=task switch{
            Habit.Forage=>6.1f+3.78f*u,
            Habit.Rest=>(6.8f+5.36f*u)*(1+.52f*bedtime)*(mood==InkMood.Grief?1.4f:1),
            Habit.Play=>5.2f+5.18f*u,
            _=>2.7f+3.6f*u
        };
        age=meal=0;
    }
    // Catch up whole activities rather than replaying every missed frame.
    // A long absence starts in a keyed part of the current day.
    internal void Advance(double now,int mood,bool atFood){
        if(turn==0 || now-seen>480 || now<seen){
            int epoch=(int)(now/480);
            turn=epoch*96;
            int i=turn+1001;
            hunger=.19f+.63f*Draw(i);sleep=.16f+.63f*Draw(i+1);interest=.18f+.67f*Draw(i+2);
            seen=now;
            travel=(float)(now%1800)+phase*1.7f;
            Choose(seen,mood);
            age=Draw(i+3)*Min(3.8f,duration*.6f);
        }
        double gap=now-seen;
        bool away=gap>.55;
        while(gap>1e-7){
            float delta=Min((float)gap,duration-age);
            bool rest=task==Habit.Rest;
            bool play=task==Habit.Play;
            bool tense=mood==InkMood.Fear || mood==InkMood.Haste || mood==InkMood.Anger;
            float recovery=tense?.048f:mood==InkMood.Grief?.079f:.106f;
            float dining=Hungry && (atFood || away)?Clamp(age+delta-SeekTime,0,delta):0;
            if(mood==InkMood.Fear || mood==InkMood.Haste)dining*=.68f;
            meal+=dining;
            hunger=Clamp01(hunger+delta*(rest?.011f:play?.033f:.022f)*appetite-.19f*dining);
            sleep=Clamp01(sleep+delta*(rest?-recovery:play?.039f:tense?.031f:.018f)/endurance);
            interest=Clamp01(interest+delta*(play?(mood<0?-.164f:-.075f):rest?.013f:.026f*curiosity));
            travel+=delta*Pace(mood)*beat;
            age+=delta;
            gap-=delta;
            if(age>=duration-.00001f)Choose(now-gap,mood);
        }
        seen=now;
    }
    internal float Pace(int mood)=>mood switch{
        InkMood.Fear=>1.22f,InkMood.Anger=>1.44f,InkMood.Alone=>.78f,InkMood.Haste=>1.76f,
        InkMood.Envy=>1.32f,InkMood.Blame=>.24f,InkMood.Grief=>.13f,
        _=>task==Habit.Rest?.075f:task==Habit.Play?1.52f:Hungry && meal>0?.21f:.86f
    };
}

internal sealed partial class DewLedger {
    public double animalTime;
    public List<AnimalDay> days=new List<AnimalDay>();
    void ValidateDays(){
        if(!(animalTime>=0 && animalTime<1e8))animalTime=0;
        days??=new List<AnimalDay>();
        var seen=new HashSet<int>();
        for(int j=days.Count-1;j>=0;j--){
            var a=days[j];
            if(a==null || !a.Valid(animalTime) || !seen.Add(a.key))days.RemoveAt(j);
        }
        ValidatePens();
    }
}
