using UnityEngine;
using static UnityEngine.Mathf;

// Wheel sectors are positions in a loadout. Timers belong to their respective
// gestures so moving a sign or reopening the journal cannot reset it.
internal sealed partial class InkSigns {
    internal const int Stars=1,Return=2,Frost=3,Rain=4,Dew=5,Lotus=6;
    // Keep the old finisher ID 7. Each wheel sector has four save bits.
    internal const int Thunder=8,Crane=9,Tide=10,Dream=11,Ember=12,Comet=13,Bamboo=14,Count=Bamboo;
    internal static bool Slottable(int id)=>id>=1 && id<=Count;

    internal static readonly string[] Names={"空位","双星","回风","凝霜","花雨","凝露","点莲","净莲",
        "引雷","纸鹤","鲸潮","蝶眠","烛羽","星瀑","竹屏"};
    internal static readonly string[] Motions={"","并指","拂掌","展指","结印","掬水","捻花","合莲",
        "指天","舒翼","推浪","引蝶","托焰","揽星","立屏"};
    internal static readonly int[] Tints={0xbbc9c1,0xffd891,0x81f7d4,0x92cdff,0xffadbc,0xa3edb0,0xe0b1ff,0xffdd74,
        0xb9a6ff,0xffeacb,0x4be5ff,0xfe99e1,0xff9956,0x8db0ff,0x92ed79};
    internal static bool Offensive(int id)=>id is Stars or Rain or Thunder or Crane or Tide or Comet;
    readonly int[] slots=new int[4];
    InkArts equipped;
    // Keep the original duration for the HUD, even after changing jewelry.
    readonly float[] duration=new float[Count+1];
    internal float CooldownLength(int id)=>duration[id];
    internal int ManaCost(int id)=>equipped.ManaCost(id);
    internal InkArts Gear=>equipped;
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
        equipped=arts;blessings.Sync(arts);
        for(int i=0;i<4;i++)slots[i]=arts.At(i);
        if(!arts.Grants(Return))Warding=0;
        if(!arts.Grants(Frost))Cold=0;
        if(!arts.Grants(Dew))Protection=0;
        if(!arts.Grants(Lotus))Seed=0;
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
        Last=id;Pulse=PulseLength(id);riposte=false;
    }
    internal void Performed(int id,float delay){
        var action=equipped.Equipped(id);
        if(id>0 && action==null)return;
        BeginMotion(id);
        Interval=Max(Interval,delay);
        if(id>0)left[id]=duration[id]=action.Seconds;
        Note=0;Miss=-1;
        Show=3.1f;
    }
    internal void ClearField(){
        System.Array.Clear(shots,0,shots.Length);
        hold.Cancel();dodge.Clear();defense=default;rhythm=default;blessings=default;echoes.Clear();
        Warding=Cold=Protection=Seed=Pulse=Note=Show=0;
    }
    internal void Tick(float dt){
        if(dt<=0)return;
        rhythm.Tick(dt);blessings.Tick(dt);echoes.Tick(dt);
        for(int i=1;i<=Count;i++)left[i]=Max(0,left[i]-dt);
        Interval=Max(0,Interval-dt);Show=Max(0,Show-dt);Note=Max(0,Note-dt);
        Pulse=Max(0,Pulse-dt);
        Warding=Max(0,Warding-dt);Cold=Max(0,Cold-dt);
        Protection=Max(0,Protection-dt);Seed=Max(0,Seed-dt);
        for(int i=0;i<shots.Length;i++){
            ref var shot=ref shots[i];
            if(shot.time<=0)continue;
            shot.time=Max(0,shot.time-dt);
            if(shot.time<.17f && !shot.edge)continue;
            if(shot.edge){
                if(shot.time>.171f)continue;
                shot.time=0;
                echoes.Skim(shot.at,shot.end,shot.force>=3);
                echoes.Surface(shot);
                if(shot.arm==InkWeapon.Hammer && shot.normal.y>.46f)
                    echoes.Start(InkEchoes.Kind.Quake,shot.end,shot.aim,0,shot.force>=3?6:0,.65f);
                if(shot.normal.sqrMagnitude>.25f)
                    echoes.Start(InkEchoes.Kind.Strike,shot.end,shot.aim,0,shot.force,.39f);
                continue;
            }
            var before=shot.at;
            shot.at=Vector3.MoveTowards(shot.at,shot.end,dt*(shot.speed>0?shot.speed:29));
            if(!shot.wet)shot.wet=echoes.Skim(before,shot.at,shot.force>=4 || shot.sign==Thunder);
            if((shot.end-shot.at).sqrMagnitude<.001f){
                shot.time=.169f;
                echoes.Surface(shot);
                echoes.Start(InkEchoes.Kind.Strike,shot.end,shot.aim,shot.sign,shot.force,.56f);
            }
        }
    }
    // Free flight uses the same palm speed and attack beat as an encounter.
    // No health, animal, seed or story state is touched by a missed shot.
    internal const float FlightTime=1.42f;
    internal struct Light {
        internal Vector3 at,aim,end,normal;
        internal IslandSound.Fx material;
        internal bool wet,edge;
        internal float time,speed;
        internal int sign,beat,force,arm;
    }
    internal readonly Light[] shots=new Light[28];
    void TryEdge(int weapon,Vector3 hand,Vector3 aim){
        float reach=InkReach.Reach(weapon);
        if(weapon==InkWeapon.Hammer)aim=(InkReach.Facing(aim)-Vector3.up*.72f).normalized;
        for(int i=0;i<shots.Length;i++){
            if(shots[i].time>0)continue;
            ref var contact=ref shots[i];
            contact=new Light{at=hand,aim=aim,end=hand+aim*reach,time=.17f+InkReach.Contact(weapon,Beat),edge=true,arm=weapon,force=Beat};
            if(Physics.SphereCast(hand,.12f,aim,out var hit,reach,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore)){
                contact.normal=hit.normal;contact.end=hit.point;contact.material=echoes.Material(hit);
            }
            return;
        }
    }
    internal void FreeCast(int id,Vector3 hand,Vector3 aim,InkArts arts){
        var technique=arts.Equipped(id);
        if(id==InkManual.Bloom || id!=0 && technique==null)return;
        Sync(arts);
        bool fire=id==0 && blessings.fire>0;
        if(id==0)rhythm.Land(fire?4:rhythm.Next);
        Performed(id,id==0?InkRhythm.Delay(arts,Beat):.24f);
        int power=id>0?1:fire?6:Beat;
        echoes.Cast(hand,aim,id,power);
        bool joined=blessings.pair.Record(id,arts,echoes,hand,aim);
        if(joined && id==Comet)blessings.starlight=8;
        if(fire)blessings.fire=0;
        if(id==Thunder){SkyStrike(hand,aim);return;}
        if(id==Tide)return;
        if(id is Dream or Ember or Bamboo){
            blessings.Apply(id,technique.Power);
            if(joined && id==Bamboo)blessings.leaves=3;
            return;
        }
        if(id==Return){Warding=WardLength=technique.Power;return;}
        if(id==Frost){Cold=technique.Power;return;}
        if(id==Dew){Protection=technique.Power;return;}
        if(id==Lotus){Seed=8;SeedPetals=(int)technique.Power;return;}
        if(id==0 && !fire && InkReach.Close(arts.Weapon)){
            TryEdge(arts.Weapon,hand,aim);
            return;
        }
        int n=id==0?1+InkWeapon.Extra(arts.Weapon,Beat):(int)technique.Power;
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
            shots[i]=new Light{at=hand,aim=dir,end=hand+dir*reach,time=FlightTime,speed=id==0?arts.Arm.Speed:29,sign=fire?Ember:id,beat=id==0?Beat:0,force=power,arm=id==0?arts.Weapon:0};
            if(hit.collider){
                shots[i].normal=hit.normal;
                shots[i].material=echoes.Material(hit);
            }
            j++;
        }
    }
}
