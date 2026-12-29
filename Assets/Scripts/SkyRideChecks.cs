#if UNITY_EDITOR
using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
using static CloudSaddle;
using Event=SkyJourney.Event;

public static class SkyRideChecks {
    static void Need(bool pass,string description){
        if(!pass)throw new InvalidOperationException("Sky riding: "+description);
    }
    static void Economy(){
        var legacy=DewLedger.Decode("{\"dew\":381,\"vaultMask\":8}");
        Need(legacy.SkyRaces==0 && legacy.SkyHomes==0 && legacy.harpTimes.Length==3 &&
            legacy.VaultClear(3) && legacy.dew==381,"legacy trip migration");
        var damaged=DewLedger.Decode("{\"aerialVisits\":10240,\"harpTimes\":[-1,360001,7331,2]}");
        Need(damaged.aerialVisits==0 && damaged.harpTimes.Length==3 && damaged.harpTimes[1]==0 && damaged.harpTimes[2]==0,"trip bounds");
        var flight=new SkyJourney();
        var travel=new DewLedger();
        for(int k=0;k<3;k++){
            for(int id=0;id<SkyJourney.Count;id++){
                flight.Start(id);
                int before=travel.dew;
                int n=SkyJourney.Stops(id);
                Event ev=Event.None;
                for(int j=0;j<n;j++){
                    float dt=1f/30;
                    var q=flight.Goal(zero,10);
                    if(flight.Race){
                        var f=flight.Normal;
                        Need(flight.Advance(q+f,q-f,dt,10,false,travel)==Event.WrongWay,"backwards");
                        var aside=q+right*55+forward*56+up*51;
                        Need(flight.Advance(aside,aside+right*.8f,dt,10,false,travel)==Event.None,"wrong gate");
                        Need(flight.Advance(q-f*100,q+f*100,dt,10,false,travel)==Event.None,"teleport");
                        Need(flight.Step==j,"no unearned stop");
                        ev=flight.Advance(q-f,q+f,dt,10,false,travel);
                    }else{
                        Need(flight.Advance(q,q,dt,10,false,travel)==Event.None,"passing the fish uninvited");
                        Need(flight.Advance(q+up*21,q+up*20,dt,10,true,travel)==Event.None,"too far to call");
                        ev=flight.Advance(q,q,dt,10,true,travel);
                    }
                    Need(flight.Step==j+1,"wrong count");
                }
                Need(ev==Event.Finished && !flight.Active && travel.SkyClear(id),"finish");
                int gift=k==0?SkyJourney.Gift(id):0;
                Need(travel.dew==before+gift && flight.Reward==gift,"nonrepeatable earnings");
                Need(flight.Advance(zero,zero,.01f,0,true,travel)==Event.None,"repeated finish");
                travel=DewLedger.Decode(JsonUtility.ToJson(travel));
            }
        }
        Need(travel.SkyHomes==7 && travel.SkyRaces==3 && travel.dew==129,"ten places persisted");
        int high=travel.harpTimes[1];
        Need(!travel.NoteFlight(1,high+100) && travel.harpTimes[1]==high,"slower replay");
        Need(travel.NoteFlight(1,high-1) && travel.harpTimes[1]==high-1 && travel.dew==129,"faster replay");
        var full=new DewLedger{dew=999999};
        flight.Start(5);
        for(int i=0;i<4;i++)flight.Advance(zero,flight.Goal(zero,0),.03f,0,true,full);
        Need(!flight.Active && full.SkyClear(5) && full.dew==999999 && full.SkyOwed(5),"insufficient wallet space");
        full=DewLedger.Decode(JsonUtility.ToJson(full));
        Need(full.CollectFlights()==0 && full.SkyOwed(5),"keep unclaimed");
        full.dew-=12;
        Need(full.CollectFlights()==12 && full.CollectFlights()==0 && full.dew==999999,"wallet retry");
        flight.Start(2);
        var gate=flight.Goal(zero,0);
        flight.Advance(gate-flight.Normal,gate+flight.Normal,.04f,0,false,full);
        flight.Dismount();
        Need(flight.Step==0 && flight.Elapsed==0 && !full.SkyClear(2),"dismount invalidates timed run");
        flight.Start(6);flight.Advance(zero,flight.Goal(zero,0),.03f,0,true,full);flight.Dismount();
        Need(flight.Found==1 && flight.Step==1,"fish still following");
        var c=right*CloudFlight.HalfSpan;
        Need(SkyJourney.Through(c-right,CloudFlight.Nearest(-c+right,c,CloudFlight.HalfSpan*2),c,right,out float frac)==1 && frac==.5f,"boundary");
        Need(SkyJourney.Through(-right+up*13.2f,right+up*13.2f,zero,right,out _)==0,"missed disk");
        foreach(float miss in new[]{0f,4.59f,4.65f,12.99f,13.1f}){
            flight.Start(0);
            var at=flight.Goal(zero,0)+right*miss;
            flight.Advance(at-forward,at+forward,.03f,0,false,travel);
            Need(flight.Centered==(miss<=SkyJourney.Heart) && flight.Step==(miss<=CloudFlight.Radius?1:0),"ring tolerance "+miss);
        }
        Debug.Log("SKY economy 30 runs, old saves, wallet cap, retry, expired and repeated runs verified");
    }
    static void Bounds(){
        for(int id=0;id<CloudSaddle.Count;id++){
            if(Carp(id))Need(Livery(id)>=0 && Livery(id)<6,"skin");
            var rot=Quaternion.Euler(14,id%360,-6.5f);
            foreach(bool rear in new[]{false,true}){
                var point=new Vector3(-2894,205,2778);
                var frame=FromSeat(id,point,rot,rear);
                Need(Vector3.Distance(point,Seat(id,frame,rear))<.001f,"saddle placement");
                Need(frame.scale>.1f && frame.scale<4,"mounted scale");
            }
        }
        var control=new SkyReins();
        var spot=new Vector3(3069,478,226);
        var aim=new SkyReins.Input{direction=right,vertical=1,sprint=true};
        Need(control.Signal() && !control.Signal(),"cooldown");
        control.Refill();Need(control.Signal(),"inner ring replenishes");
        for(int i=0;i<600;i++){
            spot=control.Step(Upper,.03f,spot,aim,0,false);
            Need(Abs(spot.x)<=CloudFlight.HalfSpan && spot.y<=CloudFlight.Ceiling,"world wrap");
        }
        Need(spot.x<0 && control.Signal(),"wrap and recharge");
        aim.vertical=-1;aim.sprint=false;aim.direction=zero;
        for(int i=0;i<900;i++)spot=control.Step(Upper,.03f,spot,aim,0,false);
        Need(Abs(spot.y-SkyReins.Floor)<.05f,"floor");
        var contact=new GameObject("Branch between rider and gate");
        contact.layer=IslandContact.Layer;
        contact.transform.position=new Vector3(1900,273,15);
        contact.AddComponent<BoxCollider>().size=new Vector3(84,64,.044f);
        Physics.SyncTransforms();
        spot=new Vector3(1900,273,-5);
        control.Clear();
        for(int i=0;i<125;i++){
            spot=control.Step(0,.06f,spot,new SkyReins.Input{direction=forward,sprint=true},1);
            Need(spot.z<14.1f,"passed thin wall");
        }
        Need(control.Braking && spot.z>9,"approached wall");
        UnityEngine.Object.DestroyImmediate(contact);Physics.SyncTransforms();
        Debug.Log("SKY bounds all creature IDs, wall sweep at 16.7 Hz, altitude and world wrap passed");
    }
    static void Seats(){
        int boards=0;
        foreach(int hz in new[]{24,60,120}){
            float dt=1f/hz;
            for(int i=0;i<Parade;i++){
                float time=8.12f+i*3,face=0;
                bool rear=i%2!=0;
                var board=new RayVoyage();
                var p=Orbit(i,time,zero).center+up*8;
                board.Board(i,Orbit(i,time,p));
                for(int j=0;j<hz*9 && !board.Seated;j++){
                    time+=dt;
                    Need(board.Step(time,dt,rear,ref p,ref face),"blocked boarding "+i);
                }
                Need(board.Seated,"missed boarding "+i);
                for(int j=0;j<120;j++){
                    time+=dt;
                    board.Step(time,dt,rear,ref p,ref face);
                    Need(Distance(Seat(i,Orbit(i,time,p),rear),p)<.001f,"seat drift "+i);
                }
                board.Lead(rear,p,face);
                for(int j=0;j<72;j++){
                    p=board.reins.Step(i,dt,p,new SkyReins.Input{direction=right,vertical=.45f},0);
                    board.SetSeat(p,rear);
                    Need(Distance(Seat(i,board.Saddle,rear),p)<.001f,"drift under bank");
                }
                board.End();Need(!board.Active && !board.FreeHelm && !board.Seated,"disembark");
                boards++;
            }
        }
        Debug.Log("SKY boarded "+boards+" wild patrols; idle and steering at 24/60/120 Hz passed");
    }
    static void CallAcrossSky(WindGarden wind,Meadow world){
        int total=0,failed=0;
        float longest=0;
        var ride=new RayVoyage();
        foreach(int hz in new[]{24,60}){
            float dt=1f/hz;
            for(int run=0;run<42;run++)for(int k=0;k<2;k++){
                float t=run*8.13f,yaw=0;
                var p=run<18?CloudFlight.Arrival:run<35?CloudFlight.Harps[run-18]:SkyJourney.Home(run-35);
                if(run%5==3)p+=right*CloudFlight.Tile;
                float distance=600;
                int id=Closest(p,t,ref distance,k==1);
                Need(id>=0,"no companion near the harbour");
                ride.Board(id,Orbit(id,t,p));
                bool rear=run%2==1;
                for(int i=0;i<25*hz && !ride.Seated;i++){
                    if(i%(hz/4)==0){world.sky.Follow(p);wind.Step(t,p,yaw,32);}
                    t+=dt;
                    if(!ride.Step(t,dt,rear,ref p,ref yaw))break;
                }
                total++;
                if(!ride.Seated){
                    failed++;
                    if(failed<8)Debug.Log($"SKY stranded {run} partner {id} at {p} time {t} hz {hz}");
                }else longest=Max(ride.WaitTime,longest);
            }
        }
        Debug.Log($"SKY rendezvous {total-failed}/{total}, slowest {longest:F2}s");
        Need(failed==0,"sky rendezvous");
    }
    static void WildFlights(WindGarden wind,Meadow world){
        var ports=world.wild.ports;
        var school=ports.shoal;
        var ride=new RayVoyage();
        var trip=new SkyJourney();
        var ledger=new DewLedger();
        using var caravan=new SkyCaravan(school,wind);
        float t=3,heading=0;
        const float dt=1f/30;
        int visited=0;
        foreach(var r in school.routes){
            var p=r.home;
            var eye=r.home-r.along*8+up*3;
            void Wild(){
                world.wake.Tick(t,dt,p,false,p);
                ports.Step(eye,p,world.wake,t,null);
            }
            void Caravan(){
                caravan.Step(p,t,dt,ride,-1,default,0,-1,trip,ledger,zero,false);
            }
            for(int j=0;j<16;j++){t+=dt;Wild();}
            float reach=32;
            int id=school.OfferRide(p,ref reach,out var pose);
            Need(id>=Shoal && id<CloudSaddle.Count && pose.scale>.1f,"fish in reach at port "+r.number);
            ride.Board(id,pose);
            for(int k=0;k<120 && !ride.Seated;k++){
                t+=dt;
                Need(ride.Step(t,dt,false,ref p,ref heading),"fish approach "+r.number);
                Caravan();Wild();
            }
            Need(ride.Seated && ride.NeedsLift && caravan.Wild(id)==0 && caravan.Local==id &&
                Abs(ride.Saddle.scale-CloudSaddle.Size(id))<.001f,"shoal saddle "+r.number);
            Need(Distance(ride.Saddle.center,caravan.Ridden.position)<.01f,"detached fish");
            reach=32;
            Need(school.OfferRide(p,ref reach,out _)!=id,"double pilot");
            ride.End();
            for(int k=0;k<105;k++){t+=dt;Caravan();}
            Need(caravan.Local==-1 && caravan.Wild(id)==1,"released fish");
            visited++;
        }
        for(int i=Parade;i<Shoal;i++){
            var origin=CloudFlight.Arrival;
            var passing=new RayVoyage.Frame{center=origin+right*4,rotation=Quaternion.identity,scale=.28f};
            ride.Board(i,passing);
            for(int j=0;j<120 && !ride.Seated;j++){
                t+=dt;
                Need(ride.Step(t,dt,false,ref origin,ref heading),"passing ray "+i);
            }
            Need(ride.Seated && ride.NeedsLift && !ride.Fish,"event ray "+i);ride.End();
        }
        Debug.Log($"SKY mounted, released and restored all {visited} koi routes and six parade rays");
    }
    static int RideAll(bool collision,WindGarden wind=null,Meadow meadow=null,bool survey=false){
        int fails=0,success=0,frames=0;
        float length=0;
        var rates=survey?new[]{30}:new[]{24,60,120};
        int mounts=survey?Parade:2;
        foreach(int hz in rates){
            for(int r=0;r<mounts;r++){
                for(int route=0;route<SkyJourney.Count;route++){
                    var data=new DewLedger();
                    float t=41f+route*3.7f+(survey?11.643f*r:0),dt=1f/hz;
                    var guide=new SkyHelm();
                    var trip=new SkyJourney();
                    int id=survey?r:r==0?1:Upper+1;
                    var mount=Orbit(id,t,zero);
                    bool rear=survey && r%2==1;
                    var p=Seat(id,mount,rear);
                    var control=new SkyReins();
                    control.Take(id,mount,p,0,rear);
                    var windState=new CloudFlight();
                    trip.Start(route);
                    int last=-1,stalled=0;
                    bool quick=hz!=24;
                    for(int j=0;j<hz*194 && trip.Active;j++){
                        if(trip.Step==last)stalled++;else stalled=0;
                        if(stalled>=hz*43)break;
                        last=trip.Step;t+=dt;
                        if(collision && j%(hz/4)==0){
                            meadow.sky.Follow(p);wind.Step(t,p,control.Heading,control.Speed);
                        }
                        var input=new SkyReins.Input{guide=true,sprint=quick};
                        guide.Aim(trip,p,t,control,id,dt,ref input);
                        if(survey && trip.Race && control.Cool==0 && control.Speed>34 && j%13==0)control.Signal();
                        var prev=p;
                        p=control.Step(id,dt,p,input,windState.boost,collision);
                        var next=CloudFlight.Nearest(p,prev,2*CloudFlight.HalfSpan);
                        float step=(next-prev).magnitude;
                        Need(step<=75*dt+.004f,"speed limit");
                        length+=step;frames++;
                        windState.Cross(prev,next,dt);
                        var state=trip.Advance(prev,p,dt,t,trip.Responds(prev,t),data);
                        if(state!=Event.None && state!=Event.WrongWay && trip.Centered)control.Refill();
                    }
                    if(!data.SkyClear(route)){
                        fails++;
                        if(fails<12)Debug.Log($"SKY stuck course {route} stage {trip.Step} mount {id} Hz {hz} at {p} v {control.momentum} goal {trip.Goal(p,t)}");
                    }else{
                        if(!survey && trip.Race && hz!=120)Debug.Log($"SKY time {hz}Hz mount {id} route {route}: {SkyJourney.TimeText(trip.Result)}");
                        success++;
                    }
                }
            }
        }
        Debug.Log($"SKY flight routes physical={collision}, complete {success}/{success+fails}, {frames} steps {length:F1} m");
        return fails;
    }
    // Exercise both directions with loopback-only sockets and ephemeral
    // ports. This neither hosts a public room nor touches a running session.
    public static void Peers(){
        using var host=new BreezeRoom();
        using var guest=new BreezeRoom();
        host.TestLocal(781,null);guest.TestLocal(1532,host);
        var ray=new BreezeRoom.Pose{x=84,y=215,z=36,speed=66,steed=1,mode=1,bank=-16,pitch=5,hasDay=true};
        var koi=new BreezeRoom.Pose{x=91,y=290,z=57,speed=40,steed=CloudSaddle.Count,mode=1,bank=19,pitch=-12,male=true,hasDay=true};
        double clock=0;
        void Fly(int steps){
            for(int i=0;i<steps;i++){
                clock+=.08;
                guest.Tick(koi,clock);host.Tick(ray,clock);
            }
        }
        Fly(15);
        Need(host.Paired && guest.Paired && guest.Friend.steed==1 && guest.Friend.bank==-16 &&
            host.Friend.steed==CloudSaddle.Count && host.Friend.pitch==-12 && host.Friend.male,"loopback steed");
        koi.steed=Upper+1;koi.tandem=true;
        ray.tandem=true;
        Fly(8);
        Need(host.Friend.tandem && host.Friend.steed==Upper+1 && guest.Friend.steed==0,"shared tour or bad tandem id");
        for(int i=Upper;i<Parade;i++){
            var body=Orbit(i,41,zero);
            Need(Distance(Seat(i,body,true),Seat(i,body,false))>.8f,"tandem spacing");
        }
        ray.tandem=koi.tandem=false;
        ray.steed=0;ray.mode=RayVoyage.FirstMode+1;
        koi.steed=0;koi.hasDay=false;
        Fly(8);
        Need(host.Friend.steed==0 && !host.Friend.hasDay && guest.Friend.steed==0 &&
            guest.Friend.mode==RayVoyage.FirstMode+1,"loopback legacy and automatic seats");
        ray.mode=1;ray.steed=2;ray.bank=71;
        koi.hasDay=true;koi.steed=CloudSaddle.Count+1;
        Fly(7);
        Need(host.Friend.steed==0 && guest.Friend.steed==0 && host.Paired && guest.Paired,"bad extension falls back to glide");
        host.Tick(ray,clock+8);
        Need(!host.Paired && host.Friend.steed==0,"departure");
        Debug.Log("SKY loopback: drivers, old glider, automatic ray, extension bounds and disconnect passed");
    }
    public static void Rules(){
        EchoReview.Setup();Economy();Bounds();
        Need(RideAll(false)==0,"aerial course guidance");
    }
    public static void Survey(){
        EchoReview.Setup();
        var world=new Meadow();
        using var wind=new WindGarden();
        wind.Step(0,CloudFlight.Arrival,0,0);
        Need(RideAll(true,wind,world,true)==0,"all patrols");
    }
    public static void Run(){
        EchoReview.Setup();
        Economy();Bounds();Peers();
        var world=new Meadow();
        using var wind=new WindGarden();
        wind.Step(0,CloudFlight.Arrival,0,0);
        Seats();CallAcrossSky(wind,world);WildFlights(wind,world);
        Need(RideAll(true,wind,world)==0,"physical courses");
        Debug.Log("SKY PASS");
    }
}

public sealed partial class BreezeRoom {
    internal void TestLocal(int id,BreezeRoom otherRoom){
        socket=new System.Net.Sockets.UdpClient(new System.Net.IPEndPoint(System.Net.IPAddress.Loopback,0));
        socket.Client.Blocking=false;Host=otherRoom==null;own=id;
        if(!Host)partner=(System.Net.IPEndPoint)otherRoom.socket.Client.LocalEndPoint;
    }
}
#endif
