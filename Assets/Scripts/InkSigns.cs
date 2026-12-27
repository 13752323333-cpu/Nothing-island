using UnityEngine;
using static UnityEngine.Mathf;

// Keys are positions in a loadout. Timers belong to their respective
// gestures so moving a sign or reopening the journal cannot reset it.
internal sealed partial class InkSigns {
    internal const int Stars=1,Return=2,Frost=3,Rain=4,Dew=5,Lotus=6,Count=6;

    internal static readonly string[] Names={"空位","双星","回风","凝霜","花雨","凝露","点莲"};
    internal static readonly string[] Motions={"","并指","拂掌","展指","结印","掬水","捻花"};
    internal static readonly int[] Tints={0xbbc9c1,0xffd891,0x81f7d4,0x92cdff,0xffadbc,0xa3edb0,0xe0b1ff};
    internal static bool Offensive(int id)=>id==Stars || id==Rain;
    readonly int[] slots=new int[4];
    InkArts equipped;
    // Keep the original duration for the HUD, even after changing jewelry.
    readonly float[] duration=new float[Count+1];
    internal float CooldownLength(int id)=>duration[id];
    internal int ManaCost(int id)=>equipped.ManaCost(id);
    internal float WardLength {get;private set;}
    internal int SeedPetals {get;private set;}
    readonly float[] left=new float[Count+1];
    internal float Interval {get;private set;}
    internal float Show {get;private set;}
    internal float Pulse {get;private set;}
    internal float Warding,Cold,Protection,Seed;
    internal int Last {get;private set;}
    internal int Miss {get;private set;}=-1;
    internal float Note {get;private set;}
    internal int this[int index]=>index>=0 && index<4?slots[index]:0;
    internal float Remaining(int id)=>id>0 && id<=Count?left[id]:0;
    internal void Sync(InkArts arts){
        equipped=arts;
        for(int i=0;i<4;i++)slots[i]=arts.At(i);
        if(slots[1]!=Return)Warding=0;
        if(slots[2]!=Frost)Cold=0;
        if(slots[0]!=Dew)Protection=0;
        if(slots[3]!=Lotus)Seed=0;
    }
    internal int Request(int index){
        if(index<0 || index>=4)return 0;
        int id=slots[index];
        if(id>0 && left[id]<=0)return id;
        Miss=index;Note=1.65f;Show=Max(Show,2);
        return 0;
    }
    static float PulseLength(int id)=>id==0?.48f:.79f;
    internal void BeginMotion(int id){
        Last=id;Pulse=PulseLength(id);
    }
    internal void Performed(int id,float delay){
        BeginMotion(id);
        Interval=Max(Interval,delay);
        if(id>0)left[id]=duration[id]=equipped.Equipped(id).Seconds;
        Note=0;Miss=-1;
        Show=3.1f;
    }
    internal void ClearField(){
        System.Array.Clear(shots,0,shots.Length);
        Warding=Cold=Protection=Seed=Pulse=Note=Show=0;
    }
    internal void Tick(float dt){
        if(dt<=0)return;
        for(int i=1;i<=Count;i++)left[i]=Max(0,left[i]-dt);
        Interval=Max(0,Interval-dt);Show=Max(0,Show-dt);Note=Max(0,Note-dt);
        Pulse=Max(0,Pulse-dt);
        Warding=Max(0,Warding-dt);Cold=Max(0,Cold-dt);
        Protection=Max(0,Protection-dt);Seed=Max(0,Seed-dt);
        for(int i=0;i<shots.Length;i++){
            ref var shot=ref shots[i];
            if(shot.time<=0)continue;
            shot.time=Max(0,shot.time-dt);
            if(shot.time<.17f)continue;
            shot.at=Vector3.MoveTowards(shot.at,shot.end,dt*29);
            if((shot.end-shot.at).sqrMagnitude<.001f)shot.time=.169f;
        }
    }
    // Free flight uses the same palm speed and attack beat as an encounter.
    // No health, animal, seed or story state is touched by a missed shot.
    internal struct Light {
        internal Vector3 at,aim,end;
        internal float time;
        internal int sign;
    }
    internal readonly Light[] shots=new Light[14];
    internal void FreeCast(int id,Vector3 hand,Vector3 aim,InkArts arts){
        var jewel=arts.Equipped(id);
        if(id!=0 && jewel==null)return;
        Sync(arts);
        Performed(id,id==0?arts.Delay:.24f);
        if(id==Return){Warding=WardLength=jewel.Power;return;}
        if(id==Frost){Cold=jewel.Power;return;}
        if(id==Dew){Protection=jewel.Power;return;}
        if(id==Lotus){Seed=8;SeedPetals=(int)jewel.Power;return;}
        int n=id==0?1:(int)jewel.Power;
        var right=Vector3.Cross(Vector3.up,aim);
        if(right.sqrMagnitude<.01f)right=Vector3.right;
        right.Normalize();
        var up=Vector3.Cross(aim,right);
        for(int i=0,j=0;i<shots.Length && j<n;i++){
            if(shots[i].time>0)continue;
            float a=n==1?0:j-(n-1)*.5f;
            var dir=(aim+right*(a*.097f)+up*(a*a*.016f)).normalized;
            float reach=InkSearch.Reach;
            if(Physics.SphereCast(hand,.064f,dir,out var hit,reach,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore))
                reach=Max(0,hit.distance-.025f);
            shots[i]=new Light{at=hand,aim=dir,end=hand+dir*reach,time=1.22f,sign=id};
            j++;
        }
    }
}
