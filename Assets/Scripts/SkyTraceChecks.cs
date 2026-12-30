#if UNITY_EDITOR
using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
using Race=SkyJourney;

public static class SkyTraceChecks {
    static void Need(bool ok,string what){
        if(!ok)throw new InvalidOperationException("Wind race: "+what);
    }
    static void Gates(){
        var trip=new Race();
        var book=new DewLedger();
        var bad=DewLedger.Decode("{\"skySail\":7,\"hideSkyTrace\":true,\"dew\":13}");
        Need(bad.skySail==0 && bad.hideSkyTrace && bad.dew==13,"legacy preferences");
        Race.Event Pass(Vector3 offset,bool reverse=false){
            var q=trip.Goal(zero,0)+offset;
            var d=trip.Normal*(reverse?-1:1);
            return trip.Advance(q-d,q+d,.042f,0,false,book);
        }
        trip.Start(1);
        Need(!trip.ReleaseWind() && !trip.Centered,"unearned power");
        Need(Pass(zero)==Race.Event.Start && trip.Centered && !trip.Eddy && trip.Feathers==1,"heart");
        float one=trip.Potential,radius=trip.EddyRadius;
        Need(Pass(trip.EddyOffset(),true)==Race.Event.WrongWay && trip.Feathers==1,"reverse gain");
        Need(Pass(trip.EddyOffset())==Race.Event.Gate && !trip.Centered && trip.Eddy &&
            trip.Feathers==3 && trip.Potential>one*3 && trip.Streak==2,"inside line");
        Pass(trip.EddyOffset());
        Need(trip.Feathers==4 && trip.Longest==3 && trip.EddyRadius<radius,"cap and narrow");
        Pass(trip.EddyOffset()+up*(trip.EddyRadius+.05f));
        Need(trip.EddyRadius>radius,"reset target");
        Need(trip.Dropped && !trip.Centered && !trip.Eddy && !trip.ReleaseWind() && trip.Longest==3,"outer pass");
        Pass(trip.EddyOffset());
        Need(trip.ReleaseWind() && trip.Feathers==0 && trip.Rush>0 && !trip.ReleaseWind(),"spend once");
        Pass(up*10);
        Need(trip.Rush>0 && !trip.Dropped,"secured wind survives an outer pass");
        trip.Dismount();
        Need(trip.Active && trip.Step==0 && trip.Feathers==0 && trip.Rush==0 && trip.Longest==0 && trip.Trace==null,"retry");
        trip.Start(Race.Races);
        Need(!trip.ShowEddy && !trip.ReleaseWind(),"escort untouched");
    }
    static void Trim(){
        foreach(int id in new[]{1,CloudSaddle.Upper+1}){
            (float speed,float angle,float rise) Test(Race.Sail trim){
                var drive=new SkyReins();
                drive.Restart(0);
                var start=CloudFlight.Arrival;
                var hand=new SkyReins.Input{sail=trim,rush=1};
                var pos=start;
                for(int i=0;i<100;i++)pos=drive.Step(id,1f/60,pos,hand,0,false);
                float speed=drive.Speed;
                Need(pos.z>start.z+45 && speed<=74.01f,"gust from rest");
                hand.vertical=1;hand.direction=right;
                for(int i=0;i<15;i++)pos=drive.Step(id,1f/60,pos,hand,0,false);
                return (speed,drive.Heading,pos.y-start.y);
            }
            var line=Test(Race.Sail.Gale);
            var bank=Test(Race.Sail.Turn);
            var climb=Test(Race.Sail.Climb);
            Need(line.speed>bank.speed && bank.angle>line.angle && climb.rise>bank.rise,"distinct sails");
        }
    }
    static void Tape(){
        var q=CloudFlight.Harps[0];
        var trace=new SkyTrace(0,false);
        var turn=Quaternion.Euler(3,359,12);
        trace.Launch(q,turn);
        var rightTurn=Quaternion.Euler(3,1,11);
        trace.Add(q,q+forward,turn,rightTurn,0,.05f,1);
        trace.Add(q+forward,q+forward*2,rightTurn,turn,.05f,.10f,2);
        trace.Add(q+forward*2,q+forward*3,turn,turn,.10f,.15f,3);
        string raw=trace.Encode();
        var copy=SkyTrace.Decode(0,15,raw);
        Need(copy!=null && copy.Count==4 && !copy.fish,$"boundary frame: {trace.Count} samples, {raw.Length} chars, {trace.End:F7}s, decoded {copy?.Count}");
        Need(Quaternion.Angle(copy.Sample(.025f).rotation,Quaternion.Euler(3,0,11.5f))<.1f,"yaw seam");
        Need(SkyTrace.Decode(0,18,raw)==null && SkyTrace.Decode(1,15,raw)==null,"wrong time or course");
        foreach(string malformed in new[]{"",null,"??","AQAB",raw.Substring(0,raw.Length-8),new string('a',45001)})
            Need(SkyTrace.Decode(0,15,malformed)==null,"bad log");
        Need(copy.Compare(q+forward*1.5f,2,.175f,out float diff) && Abs(diff-.1f)<.001f,"signed leg gap");
        Need(!copy.Compare(q+right*100,2,.1f,out _),"off line");
        var detour=new SkyTrace(0,false);
        detour.Launch(q,turn);
        detour.Add(q,q+right*450,turn,turn,0,9,1);
        Need(detour.Compare(q+right*440,1,9,out float late) && Abs(late-.2f)<.001f,"long leg past half-tile");
        var longRun=new SkyTrace(0,true);
        longRun.Launch(q,turn);
        for(int i=0;i<35990;i++){
            float t=i*.1f;
            longRun.Add(q,q,turn,turn,t,(i+1)*.1f,i==12?1:i==24500?2:i==35989?3:-1);
        }
        string data=longRun.Encode();
        Need(longRun.Count<=2049 && data.Length<45000 && SkyTrace.Decode(0,359900,data)!=null,"adaptive storage");
        var seam=new SkyTrace(0,true);
        seam.Launch(q,turn);
        var from=new Vector3(3071,211,53);
        seam.Add(from,from+right*2,turn,turn,0,.05f,1);
        seam.Add(from+right*(2-6144),from+right*(4-6144),turn,turn,.05f,.10f,2);
        seam.Add(from+right*(4-6144),from+right*(6-6144),turn,turn,.10f,.15f,3);
        Need(Distance(seam.Sample(.05f).point,seam.Sample(.1f).point)<2.01f,"tile wrap");
    }

    static Race Lap(int route,int id,int hz,int sail,DewLedger data,SkyTrace trace,bool physical,Meadow world,WindGarden wind){
        var trip=new Race();
        trip.Start(route);trip.Prepare((Race.Sail)sail,data.harpTimes[route],trace);
        var guide=new SkyHelm();
        var boost=new CloudFlight();
        var drive=new SkyReins();
        Vector3 p=Race.Approach(route,CloudFlight.Arrival,out float yaw);
        drive.Restart(yaw);
        float dt=1f/hz;
        bool spent=false;
        for(int i=0;trip.Active && i<120*hz;i++){
            float t=i*dt;
            if(physical && i%(hz/4)==0){
                world.sky.Follow(p);wind.Step(t,p,drive.Heading,drive.Speed);
                if(i==0)Need(!Physics.CheckCapsule(p+up*.2f,p-up*2.3f,1.88f,IslandContact.Obstacles,
                    QueryTriggerInteraction.Ignore),"retry site "+route);
            }
            if(trip.Feathers>=2 || trip.Step+1==Race.Stops(route))spent|=trip.ReleaseWind();
            var hand=new SkyReins.Input{sprint=true,guide=true,rush=trip.Power,sail=trip.Trim};
            guide.Aim(trip,p,t,drive,id,dt,ref hand);
            Vector3 from=p;
            Quaternion prior=drive.Rotation;
            p=drive.Step(id,dt,p,hand,boost.boost,physical);
            var moved=CloudFlight.Nearest(p,from,2*CloudFlight.HalfSpan);
            Need(Distance(moved,from)<=75*dt+.004f,"speed cap");
            boost.Cross(from,moved,dt);
            var result=trip.Advance(from,p,dt,t,false,data,prior,drive.Rotation,CloudSaddle.Carp(id));
            if(result!=Race.Event.None && result!=Race.Event.WrongWay && trip.Centered)drive.Refill();
        }
        Need(!trip.Active && spent && trip.Trace!=null && Abs(trip.Elapsed-trip.Trace.End)<.0001f,
            $"course {route} mount {id} {hz}Hz {trip.Trim} gate {trip.Step} used={spent}");
        return trip;
    }
    static void RunLaps(bool physical){
        EchoReview.Setup();
        var world=physical?new Meadow():null;
        using var wind=physical?new WindGarden():null;
        int runs=0;float error=0;
        foreach(int id in new[]{1,CloudSaddle.Upper+1})
        for(int route=0;route<Race.Races;route++)
        for(int sail=0;sail<3;sail++)
        foreach(int hz in new[]{24,60,120}){
            var data=new DewLedger();
            var first=Lap(route,id,hz,sail,data,null,physical,world,wind);
            var ghost=SkyTrace.Decode(route,first.Result,first.Trace.Encode());
            Need(ghost!=null && ghost.fish==CloudSaddle.Carp(id),"track reload");
            for(int i=0;i<Race.Stops(route);i++){
                var sample=ghost.Sample(ghost.AtGate(i));
                Vector3 gate=Race.Point(route,i,0,sample.point);
                float gap=Abs(Dot(sample.point-gate,CloudFlight.Normal(Race.Gate(route,i))));
                error=Max(error,gap);
                Need(gap<.32f && Distance(sample.point,gate)<CloudFlight.Radius+.31f,"sampled gate");
            }
            var echo=Lap(route,id,hz,sail,data,ghost,physical,world,wind);
            Need(!echo.Record && echo.Reward==0 && data.dew==15 && echo.Result==first.Result && echo.Diff==0,"equal run");
            runs+=2;
        }
        Debug.Log($"HARP {runs} laps passed. Collision={physical}, worst crossing offset {error:0.000} m");
    }
    public static void Run(){Gates();Trim();Tape();RunLaps(false);}
    public static void Physical(){RunLaps(true);}
}
#endif
