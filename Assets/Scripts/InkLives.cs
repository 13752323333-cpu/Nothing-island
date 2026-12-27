using System;
using System.Collections.Generic;
using UnityEngine;

// Permanent slots in the island's original populations. A body borrowed
// from a pool can change owner, and several siblings can share one route.
internal static class InkId {
    internal const int Shore=1,Forest=2,Flight=3,Pool=4,Ocean=5,Ray=6,Koi=7,
        Buddy=8,Return=9,Light=10,Event=11,Plot=12;
    internal static int Of(int family,int island,int animal)=>(family<<24)|(island<<20)|animal;
    internal static int Firefly(int island,int x,int z)=>Of(Light,island,((x&1023)<<10)|(z&1023));
}

internal sealed partial class DewLedger {
    internal const int ClearGift=6,CircleGift=18;
    public int purifications,inkSet,inkRounds,inkSeed,visitedShores;
    public double inkTime;
    [Serializable] internal sealed class InkFate {
        public int key,mood;
        public double safeUntil;
    }
    // Only affected and recently cleansed animals need save space. Their
    // individual clocks otherwise follow from a permanent key and save seed.
    public List<InkFate> inkLives=new List<InkFate>();
    [NonSerialized] Dictionary<int,InkFate> byAnimal;
    void ValidateInk(){
        purifications=Mathf.Max(0,purifications);
        inkSet&=127;if(inkSet==127)inkSet=0;
        visitedShores&=127;
        inkRounds=Mathf.Clamp(inkRounds,0,purifications/7);
        if(!(inkTime>=0 && inkTime<1e10))inkTime=0;
        inkLives??=new List<InkFate>();
        byAnimal=new Dictionary<int,InkFate>(inkLives.Count);
        for(int i=inkLives.Count-1;i>=0;i--){
            var a=inkLives[i];
            if(a==null || (a.key>>24)<1 || (a.key>>24)>InkId.Plot ||
                a.mood < -1 || a.mood>=7 || a.mood<0 && !(a.safeUntil>inkTime && a.safeUntil<=inkTime+300) ||
                byAnimal.ContainsKey(a.key)){
                inkLives.RemoveAt(i);continue;
            }
            byAnimal.Add(a.key,a);
        }
    }
    internal void StartInk(){
        if(byAnimal==null)ValidateInk();
        if(inkSeed==0)inkSeed=Guid.NewGuid().GetHashCode()|1;
    }
    uint Roll(int key,int turn=0){
        unchecked{
            uint x=(uint)inkSeed^(uint)key*0x9e3779b9u^(uint)turn*0x85ebca6bu;
            x^=x>>16;x*=0x7feb352du;x^=x>>15;x*=0x846ca68bu;
            return x^(x>>16);
        }
    }
    int Stain(int key,int mood){
        var animal=new InkFate{key=key,mood=mood};
        inkLives.Add(animal);byAnimal.Add(key,animal);
        return mood;
    }
    // Start each shore with one of its real, living residents. Seven
    // different first emotions, in a different order for each save.
    internal void SettleInk(int island,int living){
        if(living==0 || (visitedShores&(1<<island))!=0)return;
        int pick=(int)(Roll(island+1)%Count(living));
        for(int j=0;j<3;j++)if((living&(1<<j))!=0 && pick--==0){
            int key=InkId.Of(InkId.Shore,island,j);
            int mood=(int)((Roll(21)%7+island*(1+Roll(22)%6))%7);
            if(!byAnimal.ContainsKey(key))Stain(key,mood);
            visitedShores|=1<<island;
            break;
        }
    }
    internal int StainOf(int key)=>byAnimal!=null && byAnimal.TryGetValue(key,out var animal)?animal.mood:-1;
    // Called by the world's slow population tick only. Looking, turning
    // and casting cannot start an affliction or reroll an emotion.
    internal int StepAnimal(int key){
        if(byAnimal.TryGetValue(key,out var animal)){
            if(animal.mood>=0 || inkTime<animal.safeUntil)return animal.mood;
            byAnimal.Remove(key);inkLives.Remove(animal);
        }
        int family=key>>24;
        uint roll=Roll(key);
        // Stagger the shoals and swarms over longer intervals. No shared
        // quota or another animal's recovery can hold up this clock.
        int period=family switch {
            InkId.Light=>2300+(int)(roll%1301),
            InkId.Shore=>620+(int)(roll%317),
            InkId.Forest=>368+(int)(roll%193),
            InkId.Ocean or InkId.Pool or InkId.Koi=>431+(int)(roll%219),
            InkId.Buddy=>147+(int)(roll%113),
            _=>164+(int)(roll%111)
        };
        double tick=inkTime+((roll>>9)%(uint)period);
        int turn=(int)(tick/period);
        int window=family switch {
            InkId.Light=>4,InkId.Shore=>8,InkId.Buddy=>36,InkId.Forest or InkId.Ray=>28,_=>18
        };
        if(tick-turn*(double)period>=window)return -1;
        return Stain(key,(int)(Roll(key,turn+1)%7));
    }
    internal int ClearInk(int ticket,int key,int mood){
        if(ticket!=purifications || ticket<0 || ticket>=int.MaxValue || mood<0 || mood>=7 ||
            StainOf(key)!=mood)return 0;
        var animal=byAnimal[key];
        animal.mood=-1;
        animal.safeUntil=inkTime+120+Roll(key,(int)(inkTime/12)+1)%91;
        purifications++;
        inkSet|=1<<mood;
        int reward=ClearGift,before=dew;
        if(inkSet==127){
            inkSet=0;inkRounds++;reward+=CircleGift;
        }
        Grant(reward);
        return dew-before;
    }
}
