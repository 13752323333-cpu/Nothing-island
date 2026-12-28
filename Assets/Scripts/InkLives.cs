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
    // The deadline is stored even when inkLives is empty. No per-animal timers.
    internal const long InkPeriod=3*60*60;
    internal static long InkNow=>DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    public long nextInkUtc;
    public double inkTime; // Legacy saves only.
    [Serializable] internal sealed class InkFate {
        public int key,mood;
        internal int Island=>(key>>20)&15;
    }
    // The entire outstanding wave, including islands that aren't currently loaded.
    public List<InkFate> inkLives=new List<InkFate>();
    [NonSerialized] Dictionary<int,InkFate> byAnimal;
    void ValidateInk(){
        purifications=Mathf.Max(0,purifications);
        inkSet&=127;if(inkSet==127)inkSet=0;
        visitedShores&=127;
        inkRounds=Mathf.Clamp(inkRounds,0,purifications/7);
        if(nextInkUtc<0 || nextInkUtc>253402300799L)nextInkUtc=0;
        inkLives??=new List<InkFate>();
        byAnimal=new Dictionary<int,InkFate>(inkLives.Count);
        for(int i=inkLives.Count-1;i>=0;i--){
            var a=inkLives[i];
            if(a==null || (a.key>>24)<1 || (a.key>>24)>InkId.Plot ||
                a.mood<0 || a.mood>=7 ||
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
    void Stain(int key,int mood){
        var animal=new InkFate{key=key,mood=mood};
        inkLives.Add(animal);byAnimal.Add(key,animal);
    }
    internal int StainOf(int key)=>byAnimal!=null && byAnimal.TryGetValue(key,out var animal)?animal.mood:-1;
    internal bool InkDue(long now)=>nextInkUtc==0 || now>=nextInkUtc;
    internal bool LegacyInk=>nextInkUtc==0 && (visitedShores!=0 || inkTime>0 || purifications>0 || inkLives.Count>0);

    // Refresh the whole save at once. Missing a boundary replaces the old
    // wave only once, retaining the original cadence even across long absences.
    internal bool RefreshInk(long now,int localKey=0){
        if(!InkDue(now))return false;
        StartInk();
        if(LegacyInk){
            // Never repopulate a cleared old save. Keep at most one existing,
            // returnable host per island. Old roaming swarms can be unbounded.
            int kept=0;
            for(int i=inkLives.Count-1;i>=0;i--){
                var old=inkLives[i];
                int bit=1<<old.Island;
                if(old.Island<7 && (kept&bit)==0 && PersistentHost(old.key)){
                    kept|=bit;continue;
                }
                byAnimal.Remove(old.key);inkLives.RemoveAt(i);
            }
            nextInkUtc=now+InkPeriod;
            pastureSurveyed=true;
            return true;
        }
        nextInkUtc=nextInkUtc==0?now+InkPeriod:now+InkPeriod-(now-nextInkUtc)%InkPeriod;
        inkLives.Clear();byAnimal.Clear();pastureSurveyed=false;
        int turn=unchecked((int)(nextInkUtc/InkPeriod));
        int offset=(int)(Roll(21,turn)%7),stride=1+(int)(Roll(22,turn)%6);
        for(int isle=0;isle<7;isle++){
            int mask=0;
            for(int j=0;j<3;j++)if(ShoreKin.LivingAt(isle,j*3))mask|=1<<j;
            int pick=(int)(Roll(isle+1,turn)%Count(mask));
            for(int j=0;j<3;j++)if((mask&(1<<j))!=0 && pick--==0){
                int key=PersistentHost(localKey) && localKey!=lured && !Housed(localKey) && ((localKey>>20)&15)==isle?
                    localKey:InkId.Of(InkId.Shore,isle,j);
                Stain(key,(offset+isle*stride)%7);
                break;
            }
        }
        return true;
    }
    internal static bool PersistentHost(int key){
        int family=key>>24,slot=key&0xfffff,isle=(key>>20)&15;
        if(isle>=7)return false;
        if(family==InkId.Shore)return slot<3 && ShoreKin.LivingAt(isle,slot*3);
        return family==InkId.Forest || family==InkId.Ocean && slot<512 || family==InkId.Pool;
    }
    // Count across islands and refreshes, using the existing saved total.
    internal int UntilDoubleHerb=>3-purifications%3;
    internal (int kind,int count) InkRemedy(int mood){
        int wanted=UntilDoubleHerb==1?2:1;
        int kind=mood switch{
            InkMood.Fear or InkMood.Grief=>0,  // 绯露花
            InkMood.Haste=>1,                 // 月白草
            InkMood.Anger or InkMood.Envy=>2, // 星灯穗
            _=>3                              // 碧波叶
        };
        // Keep the bundle together. When it won't fit, favour the lowest stock.
        if(herbs[kind]+wanted>99)
            for(int i=0;i<Varieties;i++)if(herbs[i]<herbs[kind])kind=i;
        return (kind,Mathf.Min(wanted,99-herbs[kind]));
    }
    internal int ClearInk(int ticket,int key,int mood)=>ClearInk(ticket,key,mood,out _);
    internal int ClearInk(int ticket,int key,int mood,out (int kind,int count) remedy){
        remedy=default;
        if(ticket!=purifications || ticket<0 || ticket>=int.MaxValue || mood<0 || mood>=7 ||
            StainOf(key)!=mood)return 0;
        remedy=InkRemedy(mood);
        var animal=byAnimal[key];
        byAnimal.Remove(key);
        inkLives.Remove(animal);
        purifications++;
        inkSet|=1<<mood;
        int reward=ClearGift,before=dew;
        if(inkSet==127){
            inkSet=0;inkRounds++;reward+=CircleGift;
        }
        Grant(reward);
        if(remedy.count>0){
            herbs[remedy.kind]+=remedy.count;
            bag?.Sync(this,false);
        }
        return dew-before;
    }
}
