using System;
using UnityEngine;
using static UnityEngine.Mathf;

// A route names existing places in the repeating world. Its progress belongs to
// this flight only. Completions and lap times live in the ordinary island save.
internal sealed partial class SkyJourney {
    internal const int Races=3, Gardens=7, Count=Races+Gardens;
    internal const int GiftRace=15, GiftHome=12;
    internal const float CallRange=17;
    static readonly int[][] courses={
        new[]{0,1,2,3},
        new[]{0,1,2,3,4,5,6,7,8,9,0},
        new[]{10,11,12,13,14,15,16,10}
    };
    static readonly string[] names={"第一阵风","环海长翼","云巅七弦"};
    // Times are stored in hundredths and quantized once at the finish line.
    internal static readonly int[] gold={1180,5260,3610};
    internal static string Name(int n)=>n<Races?names[n]:SkyIslands.Name(SkyIslands.HighGardens+n-Races);
    internal static int Gift(int n)=>n<Races?GiftRace:GiftHome;
    internal static string TimeText(int n)=>n<=0?"暂无记录":(n/6000).ToString("00")+"′"+(n/100%60).ToString("00")+"″"+(n%100).ToString("00");
    internal static int Stops(int id)=>id<Races?courses[id].Length:4;
    internal static int Gate(int n,int i)=>courses[n][i];
    internal enum Event { None, Start, Gate, WrongWay, Stray, Finished }
    internal int Id {get;private set;}=-1;
    internal int Step {get;private set;}
    internal int Reward {get;private set;}
    internal bool Record {get;private set;}
    internal const float Heart=4.6f;
    internal bool Centered {get;private set;}
    internal int Result {get;private set;}
    internal bool Active=>Id>=0 && Step<Stops(Id);
    internal bool Race=>Id>=0 && Id<Races;
    internal int Garden=>Id-Races;
    internal bool AtHome=>Active && !Race && Step==3;
    internal int Found=>!Active || Race?0:Step;
    internal float Elapsed {get;private set;}
    internal float Since {get;private set;}
    internal int TargetGate=>Active && Race?Gate(Id,Step):-1;
    internal Vector3 Normal=>CloudFlight.Normal(TargetGate);
    internal int Hundredths=>RoundToInt(Elapsed*100);
    internal void End(){
        Id=-1;Step=Reward=Result=0;Elapsed=Since=0;Record=Centered=false;
        DropWind();Ghost=null;PriorBest=0;Trim=Sail.Gale;
    }
    internal void Start(int id){
        if((uint)id>=Count)throw new ArgumentOutOfRangeException(nameof(id));
        End();Id=id;
    }
    // No clock until the first harp. The initial approach can be leisurely.
    internal void Dismount(){
        if(!Active || !Race)return;
        Elapsed=Since=0;Step=0;Centered=false;DropWind();
    }
    internal static Vector3 Home(int garden){
        int index=garden+SkyIslands.HighGardens;
        // Clear the tallest wind spire and leave space for the rider to turn.
        return SkyIslands.Ledges[index]+Vector3.up*Min(42,1.54f*SkyIslands.Radii[index]+9);
    }
    // Strays shelter on the inner side of the upper current, rising one
    // layer at a time. Author them in the frame of each garden's own gate.
    internal static Vector3 Stray(int garden,int i,float time){
        int gate=CloudFlight.UpperStart+garden;
        Vector3 here=CloudFlight.Harps[gate];
        var f=Vector3.ProjectOnPlane(CloudFlight.Normal(gate),Vector3.up).normalized;
        var side=Vector3.Cross(Vector3.up,f);
        var begin=Vector3.Lerp(new Vector3(0,230,0),here,.28f);
        begin+=f*((garden%2==0?-1:1)*34);
        Vector3 q=i==0?begin:i==1?Vector3.Lerp(begin,here,.44f)-side*26:
            here-f*48-side*30+Vector3.up*6;
        float a=time*.76f+i*1.9f+garden;
        return q+side*(4.1f*Sin(a))+f*(2.68f*Cos(a))+Vector3.up*(1.42f*Sin(a*1.83f));
    }
    internal static Vector3 Point(int id,int step,float t,Vector3 near){
        var site=id<Races?CloudFlight.Harps[Gate(id,step)]:
            step==3?Home(id-Races):Stray(id-Races,step,t);
        return CloudFlight.Nearest(site,near);
    }
    internal Vector3 Goal(Vector3 p,float t)=>Point(Id,Step,t,p);
    internal bool Responds(Vector3 p,float t)=>Active && !Race && (Goal(p,t)-p).sqrMagnitude<=CallRange*CallRange;
    // The race uses the same physical disk as a wind boost. Timing, direction
    // and order are independent of the normal boost's cooldown.
    internal static int Through(Vector3 from,Vector3 to,Vector3 centre,Vector3 normal,out float fraction){
        float a=Vector3.Dot(from-centre,normal),b=Vector3.Dot(to-centre,normal);
        fraction=0;
        if((a<0)==(b<0) || Abs(b-a)<.00001f)return 0;
        fraction=Clamp01(a/(a-b));
        return (Vector3.LerpUnclamped(from,to,fraction)-centre).sqrMagnitude<=CloudFlight.Radius*CloudFlight.Radius?
            (a<0?1:-1):0;
    }
    Event Finish(DewLedger book){
        Reward=book.SkyClear(Id)?0:Gift(Id);
        Record=book.NoteFlight(Id,Result);
        if(book.SkyOwed(Id))Reward=0;
        Step=Stops(Id);Since=0;
        return Event.Finished;
    }
    internal Event Advance(Vector3 before,Vector3 after,float dt,float clock,bool call,DewLedger book,
        Quaternion? beforeTurn=null,Quaternion? afterTurn=null,bool fish=false){
        if(!Active || book==null || dt<=0)return Event.None;
        Since+=dt;
        if(!Race){
            if(!call || !Responds(after,clock) && !Responds(before,clock))return Event.None;
            if(AtHome)return Finish(book);
            Step++;Since=0;return Event.Stray;
        }
        Rush=Max(0,Rush-dt);
        float previous=Elapsed;
        if(Step!=0)Elapsed=Min(Elapsed+dt,3599.98f);
        var to=CloudFlight.Nearest(after,before,2*CloudFlight.HalfSpan);
        if((to-before).sqrMagnitude>Pow(dt*84+1.4f,2)){
            Trace=null;return Event.None;
        }
        var centre=Goal(before,clock);
        int cross=Through(before,to,centre,Normal,out float f);
        var r0=beforeTurn??Quaternion.identity;
        var r1=afterTurn??r0;
        if(cross<=0){
            Trace?.Add(before,to,r0,r1,previous,Elapsed);
            if(Step>0)Pace(to);
            return cross==0?Event.None:Event.WrongWay;
        }
        var contact=Vector3.Lerp(before,to,f);
        var turn=Quaternion.Slerp(r0,r1,f);
        Centered=(contact-centre).sqrMagnitude<=Heart*Heart;
        WindContact(contact-centre);
        Since=0;
        if(Step==0){
            Elapsed=(1-f)*dt;Step=1;
            if(beforeTurn.HasValue){
                Trace=new SkyTrace(Id,fish);
                Trace.Launch(contact,turn);
                Trace.Add(contact,to,turn,r1,0,Elapsed);
            }
            return Event.Start;
        }
        float at=Min(3599.98f,previous+dt*f);
        Split(at);
        Trace?.Add(before,contact,r0,turn,previous,at,Step);
        if(Step+1<Stops(Id)){
            Trace?.Add(contact,to,turn,r1,at,Elapsed);
            Step++;return Event.Gate;
        }
        Elapsed=Max(.01f,at);
        Result=Hundredths;
        return Finish(book);
    }
}

internal sealed partial class DewLedger {
    public int aerialVisits,unclaimedFlights;
    public int skySail;
    public bool hideSkyTrace;
    internal bool SkyOwed(int id)=>SkyClear(id) && (unclaimedFlights&(1<<id))!=0;
    // A full purse must never keep the player in a completed route. Preserve
    // each whole receipt and settle it next time the journal is opened.
    internal int CollectFlights(){
        int before=dew;
        if(unclaimedFlights!=0)for(int i=0;i<SkyJourney.Count;i++){
            if(!SkyOwed(i) || dew>999999-SkyJourney.Gift(i))continue;
            unclaimedFlights&=~(1<<i);
            Grant(SkyJourney.Gift(i));
        }
        return dew-before;
    }
    public int[] harpTimes=new int[SkyJourney.Races];
    internal bool SkyClear(int id)=>(uint)id<SkyJourney.Count && (aerialVisits&(1<<id))!=0;
    internal int SkyHomes=>Count(aerialVisits>>SkyJourney.Races);
    internal int SkyRaces=>Count(aerialVisits&7);
    internal int SkyGold {
        get{
            int n=0;
            for(int i=0;i<SkyJourney.Races;i++)if(harpTimes[i]>0 && harpTimes[i]<=SkyJourney.gold[i])n++;
            return n;
        }
    }
    internal void ValidateFlights(){
        if((uint)skySail>2)skySail=0;
        aerialVisits&=(1<<SkyJourney.Count)-1;
        unclaimedFlights&=aerialVisits;
        if(harpTimes==null || harpTimes.Length!=SkyJourney.Races)Array.Resize(ref harpTimes,SkyJourney.Races);
        for(int i=0;i<SkyJourney.Races;i++)
            if(!SkyClear(i) || harpTimes[i]<1 || harpTimes[i]>=360000)harpTimes[i]=0;
    }
    internal bool NoteFlight(int id,int time){
        if((uint)id>=SkyJourney.Count || id<SkyJourney.Races && (time<1 || time>=360000))return false;
        if(!SkyClear(id)){
            aerialVisits|=1<<id;
            Adventure();
            if(dew>999999-SkyJourney.Gift(id))unclaimedFlights|=1<<id;
            else Grant(SkyJourney.Gift(id));
        }
        if(id>=SkyJourney.Races || harpTimes[id]!=0 && harpTimes[id]<=time)return false;
        harpTimes[id]=time;
        return true;
    }
}
