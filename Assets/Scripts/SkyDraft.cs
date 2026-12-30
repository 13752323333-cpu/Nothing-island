using UnityEngine;
using static UnityEngine.Mathf;

// Each race has a safe outer arch, a mint centre for the regular skill
// and a smaller golden eddy on the inside of the upcoming bend.
internal sealed partial class SkyJourney {
    internal const int MaxFeathers=4;
    // Tighten only the optional target. Keep both regular crossings unchanged.
    internal float EddyRadius=>2.6f-.25f*Min(Streak,3);
    internal enum Sail { Gale,Turn,Climb }
    internal Sail Trim {get;private set;}
    internal int Feathers {get;private set;}
    internal int Streak {get;private set;}
    internal int Longest {get;private set;}
    internal bool Eddy {get;private set;}
    internal bool Dropped {get;private set;}
    internal float Rush {get;private set;}
    internal float Span {get;private set;}
    internal float Power=>Min(1,Min(Rush*3,(Span-Rush)*6));
    internal int PriorBest {get;private set;}
    internal SkyTrace Ghost {get;private set;}
    internal SkyTrace Trace {get;private set;}
    internal int Diff {get;private set;}
    internal bool LiveDiff {get;private set;}
    int gateDiff;
    internal bool HasSplit=>Ghost!=null && Step>1;
    internal bool ShowEddy=>Race && Active && Step+1<Stops(Id);
    float nextCheck;

    internal static Vector3 Approach(int route,Vector3 near,out float yaw){
        int gate=Gate(route,0);
        var aim=Vector3.ProjectOnPlane(CloudFlight.Normal(gate),Vector3.up).normalized;
        yaw=Atan2(aim.x,aim.z)*Rad2Deg;
        return CloudFlight.Fold(CloudFlight.Nearest(CloudFlight.Harps[gate]-aim*72,near));
    }
    internal void Prepare(Sail sail,int best,SkyTrace ghost){
        Trim=sail;PriorBest=best;Ghost=ghost;
    }
    void DropWind(){
        Feathers=Streak=Longest=Diff=gateDiff=0;
        Eddy=Dropped=LiveDiff=false;
        Rush=Span=nextCheck=0;Trace=null;
    }
    internal Vector3 EddyOffset(){
        int gate=TargetGate;
        var normal=CloudFlight.Normal(gate);
        var side=Vector3.Cross(Vector3.up,normal).normalized;
        var turn=CloudFlight.Harps[Gate(Id,Step+1)]-CloudFlight.Harps[gate];
        return side*(Vector3.Dot(turn,side)>=0?8.2f:-8.2f);
    }
    internal float Potential=>Feathers==0?0:Feathers==1?1.15f:Feathers==2?2.8f:Feathers==3?5.1f:8;
    internal bool ReleaseWind(){
        if(!Active || !Race || Feathers==0 || Rush>0)return false;
        Span=Rush=Potential;
        Feathers=0;
        return true;
    }
    void WindContact(Vector3 gap){
        Eddy=ShowEddy && (gap-EddyOffset()).sqrMagnitude<=EddyRadius*EddyRadius;
        Dropped=false;
        if(!ShowEddy){Feathers=0;Rush=Span=0;return;}
        if(Centered || Eddy){
            Streak++;Longest=Max(Longest,Streak);
            Feathers=Min(MaxFeathers,Feathers+(Eddy?2:1));
        }else{
            Dropped=Feathers>0;
            Streak=Feathers=0;
        }
    }
    void Pace(Vector3 p){
        if(Ghost==null || Elapsed<nextCheck)return;
        nextCheck=Elapsed+.08f;
        LiveDiff=Ghost.Compare(p,Step,Elapsed,out float delta);
        Diff=LiveDiff?RoundToInt(100*delta):gateDiff;
    }
    void Split(float at){
        LiveDiff=false;
        if(Ghost!=null)gateDiff=Diff=RoundToInt(at*100)-RoundToInt(Ghost.AtGate(Step)*100);
        nextCheck=at+1.18f;
    }
}
