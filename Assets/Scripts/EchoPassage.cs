using System;
using UnityEngine;
using static UnityEngine.Mathf;

// Each of the seven shores has two permanent mouths. The identity, bends,
// light wells and puzzles survive a calendar change and a trip to another shore.
internal sealed class EchoPassage {
    internal const int Count=14, Chambers=3, Heart=9;
    internal const int FirstGift=18, WeeklyGift=9;
    internal const float Reach=3.9f, Start=-14, End=178;
    internal const long Week=7*86400L;
    internal static long Cycle(long utc)=>Math.Max(1,(Math.Max(0,utc)+3*86400)/Week);
    internal static long NextMonday(long cycle)=>(cycle+1)*Week-3*86400;
    internal static long Now=>Cycle(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
    // Seven islands and two rooms are coprime. See every island once
    // in the first seven weeks and its other room on the next circuit.
    internal static int Featured(long cycle)=>(int)(cycle%7)*2+(int)(cycle%2);
    internal static int Id(int bank,int slot)=>bank*2+slot-3;
    internal static string Title(int id)=>id%2==0?"灯菌长廊":"星砂晶窟";
    internal static string Stars(int count)=>count switch{1=>"一星",2=>"二星",_=>"三星"};
    internal static string Hall(int step)=>step switch {0=>"初泉",1=>"流萤",2=>"回澜",_=>"花心"};
    internal readonly int id;
    internal readonly long cycle;
    internal readonly Vector3[] stones=new Vector3[Heart+1];
    internal bool Amethyst=>id%2!=0;
    internal int Bank=>id/2;
    internal readonly int seed;
    internal int Stage {get;private set;}
    internal bool Done=>Stage>Chambers;
    internal int Award {get;private set;}
    // A ternary digit rotates the three physical lamps in each hall.
    // Separate the call from the stones so revisits never move scenery.
    readonly int refrain;
    internal int Wanted(int hall)=>1+(id*2+hall*(id%2+1)+Bank+refrain)%3;
    internal int Mark(int stone){
        int arrangement=(12+2*id)%27;
        int turn=arrangement/(stone<3?1:stone<6?3:9);
        return 1+(stone%3+turn)%3;
    }
    internal int Answer(int stage){
        if(stage>=Chambers)return Heart;
        int i=3*stage;
        return i+(Wanted(stage)-Mark(i)+3)%3;
    }
    internal Vector3 Goal=>Stage<Chambers?Ground(0,Depth(Stage)):stones[Heart];
    internal static float Depth(int chamber)=>chamber switch{0=>27,1=>69,2=>111,_=>151};
    // The wind always ends before the next puzzle. Completion of any
    // cave or race opens the shorter entrance glide on every shore.
    readonly bool entryWind;
    internal const float WindRadius=1.86f;
    internal bool HasWind=>!Done && (Stage>0 || entryWind);
    internal float WindDoor=>Stage==0?6:Depth(Stage-1)+13;
    internal float WindEnd=>Depth(Stage)-10;
    internal Vector3 WindEye=>Ground(0,WindDoor)+Vector3.up*3.55f;
    internal bool InWind(Vector3 local){
        if(!HasWind || Abs(local.z-WindDoor)>1.05f)return false;
        var delta=local+Vector3.up-WindEye;
        return delta.x*delta.x+delta.y*delta.y<=WindRadius*WindRadius;
    }
    internal EchoPassage(int id,long cycle,bool cleared=false,bool openWind=false){
        if(id<0 || id>=Count || cycle<1)throw new ArgumentOutOfRangeException();
        this.id=id;this.cycle=cycle;
        entryWind=cleared || openWind;
        refrain=cleared && Featured(cycle)==id?1+(int)(cycle/Count%2):0;
        seed=1949+4813*id;
        for(int i=0;i<Heart;i++){
            int side=i%3-1;
            stones[i]=Ground(side*(6.9f+Bank%3*.55f),Depth(i/3)+(side==0?6:-3));
        }
        stones[Heart]=Ground(0,Depth(Chambers));
    }

    internal float Spine(float z){
        float phase=Bank*.86f;
        return (Amethyst?-1:1)*(6.5f*Sin(.049f*z+phase)+2.75f*Sin(.098f*z-phase));
    }
    static float Bell(float dz,float spread)=>.5f+.5f*Cos(PI*Clamp(dz/spread,-1,1));
    internal float Radius(float z){
        float w=6.35f+.54f*Sin(.24f*z+Bank);
        for(int i=0;i<=Chambers;i++)
            w+=Bell(z-Depth(i),i==Chambers?25:21)*(i==Chambers?22:14+(Bank+i*3)%7);
        return w;
    }
    internal float Rise(float z)=>1.85f*Sin(z*.049f+.78f*Bank)+.68f*Cos(z*.087f)+z*.021f;
    internal float Height(float z)=>3.6f+Radius(z)*(Amethyst?1.11f:1.02f);
    internal Vector3 Ground(float side,float z){
        float v=side/Radius(z);
        float relief=.11f*Sin(side*.77f+z*.41f)+.087f*Sin(side*.43f-z*.85f);
        float bed=VistaFade.Rise(.45f,.68f,Abs(v));
        return new Vector3(Spine(z)+side,Rise(z)+relief-bed*.85f,z);
    }
    internal int Nearest(Vector3 local){
        if(Done)return -1;
        int best=-1;
        float distance=Reach*Reach;
        for(int i=Stage*3;i<=Min(Stage*3+2,Heart);i++){
            // The lamp is suspended above its plinth. Touch from low hover
            // or at the top of the glide, with the same horizontal reach.
            var gap=local-stones[i];
            gap.y-=Clamp(gap.y,.45f,3.65f);
            float d=gap.sqrMagnitude;
            if(d<distance){distance=d;best=i;}
        }
        return best;
    }
    internal enum Result { Distant, Listen, Lit, Full, Bloom }
    internal Result Attune(Vector3 local,DewLedger book){
        int picked=Nearest(local);
        if(picked<0)return Result.Distant;
        if(picked!=Answer(Stage))return Result.Listen;
        if(picked==Heart){
            int gift=book.VaultValue(id,cycle);
            if(gift>999999-book.dew)return Result.Full;
            Award=book.CompleteVault(id,cycle);
            Stage++;
            return Result.Bloom;
        }
        Stage++;
        return Result.Lit;
    }
}

internal sealed partial class DewLedger {
    // Version zero is a valid legacy save. No reset of individual finds,
    // daily streak, expiring entrance, catch-up queue or network dependency.
    public int vaultMask;
    public long vaultWeek;
    internal int VaultCount {
        get{
            int count=0;
            for(int i=0;i<EchoPassage.Count;i++)if(VaultClear(i))count++;
            return count;
        }
    }
    internal bool VaultClear(int id)=>(vaultMask&(1<<id))!=0;
    internal int VaultValue(int id,long cycle)=>(VaultClear(id)?0:EchoPassage.FirstGift)+
        (cycle>vaultWeek && EchoPassage.Featured(cycle)==id?EchoPassage.WeeklyGift:0);
    internal int CompleteVault(int id,long cycle){
        if((uint)id>=EchoPassage.Count || cycle<1)return 0;
        int gift=VaultValue(id,cycle);
        if(gift>999999-dew)return 0;
        vaultMask|=1<<id;
        if(EchoPassage.Featured(cycle)==id)vaultWeek=Math.Max(vaultWeek,cycle);
        if(gift>0){Adventure();Grant(gift);}
        return gift;
    }
    internal void ValidateVaults(){
        vaultMask&=(1<<EchoPassage.Count)-1;
        if(vaultWeek<0 || vaultWeek>420000) vaultWeek=0;
    }
}
