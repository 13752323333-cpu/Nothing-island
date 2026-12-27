#if UNITY_EDITOR
using System;
using UnityEngine;
using UnityEditor.SceneManagement;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

// Measure actual capsule movement after acceleration, then let go. A second
// visitor passes the same course in reverse using the normal wake samples.
public static class PaceChecks {
    static void Need(bool ok,string label){
        if(!ok)throw new InvalidOperationException("Travel pace "+label);
    }
    // Fly the same undulating strip at two elevations. Use actual capsule
    // moves, including a return pass, a landing approach and the island edge.
    static void RelativeHover(){
        var chart=new Chart{islands=new Place[6],props=Array.Empty<Place>()};
        for(int i=0;i<chart.islands.Length;i++)
            chart.islands[i]=new Place{x=1675+150*i,z=1531,s=36};
        var isle=chart.islands[2];
        var pilot=new GameObject("Relative flight");
        try{
            foreach(float datum in new[]{2f,33f}){
                isle.y=datum;
                var pools=chart.pools=new IslandPools(chart);
                var motor=new SpiritMotor(pilot.transform,pools);
                foreach(int hz in new[]{24,60,144})foreach(bool free in new[]{false,true}){
                    float dt=1f/hz,climb=0;
                    bool landed=false;
                    var q=isle.P+left*21+forward*9;
                    q.y=pools.FlightFloor(q)+.7f;
                    var foot=motor.Reset(q,false);
                    void Step(Vector3 velocity,bool rise=false,bool sink=false){
                        foot=free?motor.Move(velocity,dt,rise,sink,ref landed,ref climb):
                            motor.Glide(velocity,dt,rise,sink,ref landed,ref climb);
                    }
                    for(int j=0;j<hz*.6f;j++)Step(zero,true);
                    float held=foot.y-pools.FlightFloor(foot);
                    Need(held>1 && held<4.9f,"partial ascent");
                    float lo=foot.y,hi=lo,error=0;
                    for(int i=0;i<14*hz;i++){
                        Step((i<7*hz?right:left)*6);
                        lo=Min(lo,foot.y);hi=Max(hi,foot.y);
                        error=Max(error,Abs(foot.y-pools.FlightFloor(foot)-held));
                    }
                    Need(hi-lo>1.3f && error<.075f,$"terrain {hz} {free} {datum} delta {hi-lo} error {error}");
                    for(int j=0;j<hz/5;j++)Step(zero,false,true);
                    float lower=foot.y-pools.FlightFloor(foot);
                    Need(lower<held-.04f,"lowered");
                    for(int i=0;i<4*hz;i++)Step(left*6);
                    Need(pools.FlightFloor(foot)<-90,"passed the edge");
                    float y=foot.y;
                    for(int i=0;i<hz;i++)Step(left*6);
                    Need(Abs(y-foot.y)<.025f,"level flight over gap");
                    var pond=pools.all.Find(lake=>lake.isle==2);
                    foot=motor.Reset(pond.At(0,0)+up*.7f,false);
                    landed=false;climb=0;
                    for(int i=0;i<hz*(free?1:3);i++)Step(zero,true);
                    float overWater=foot.y-pond.level;
                    if(!free)Need(Abs(overWater-LowFlight.Height)<.03f,"relative ceiling on water");
                    for(int i=0;i<hz;i++)Step(left*3);
                    Need(Abs(motor.AirHeight(foot)-overWater)<.03f && Abs(foot.y-pond.level-overWater)<.03f,"water clearance");
                    if(free){
                        foot=motor.Reset(q,false);
                        landed=false;climb=0;
                        for(int i=0;i<4*hz && motor.AirHeight(foot)<10.25f;i++)Step(zero,true);
                        float level=foot.y,minGap=motor.AirHeight(foot),drift=0;
                        Need(minGap>=10,"rise into level flight");
                        for(int i=0;i<14*hz;i++){
                            Step((i<7*hz?right:left)*6);
                            minGap=Min(minGap,motor.AirHeight(foot));
                            drift=Max(drift,Abs(foot.y-level));
                        }
                        Need(minGap>8 && minGap<10 && drift<.015f,$"level over ridge {hz} gap {minGap} drift {drift}");
                        for(int i=0;i<2*hz && motor.AirHeight(foot)>7.8f;i++)Step(zero,false,true);
                        float resume=motor.AirHeight(foot);
                        Need(resume>7 && resume<=8,"descend into terrain following");
                        for(int i=0;i<7*hz;i++){
                            Step(right*6);
                            Need(Abs(motor.AirHeight(foot)-resume)<.075f,"resume at current clearance");
                        }
                        Debug.Log($"LEVEL {hz} Hz datum={datum} drift={drift:F4} minimum={minGap:F2} resume={resume:F2}");
                    }
                    Debug.Log($"HOVER {hz} Hz free={free} datum={datum} relief={hi-lo:F3} error={error:F4}");
                }
            }
        }finally{UnityEngine.Object.DestroyImmediate(pilot);}
    }
    public static void Run(){
        Need(Application.isBatchMode,"use an isolated test scene");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        RelativeHover();
        var map=new Meadow();
        var first=new SpiritMotor(new GameObject("East").transform,map.pools);
        var second=new SpiritMotor(new GameObject("West").transform,map.pools);
        var level=new GameObject("Flat landing"){layer=IslandContact.Layer};
        var start=new Vector3(141,38,1437);
        level.transform.position=start+down*.5f;
        level.AddComponent<BoxCollider>().size=new Vector3(80,1,21);
        Physics.SyncTransforms();
        Need(TravelPace.Ground(true,true,true)==4.2f && TravelPace.Ground(false,true,false)==4.8f &&
             TravelPace.Ground(false,true,true)==7.1f,"ground and surface");
        Need(Abs(TravelPace.Air(3,false,0)-9.12f)<.01f &&
             Abs(TravelPace.Air(25,false,0)-17.6f)<.01f,"lower air");
        Need(TravelPace.Approach(27,0)==4.8f && TravelPace.Approach(27,99)==27,"landing");
        foreach(int hz in new[]{30,60,120}){
            float dt=1f/hz;
            float t=0;
            float Measured(int mode,bool fast=false,bool wind=false){
                var flight=new CloudFlight();
                bool ground=mode==0;
                var origin=start+up*(mode==0?0:mode==1?2:mode==2?172:54);
                var a=first.Reset(origin,ground);
                var b=second.Reset(origin-forward*6,ground);
                float rate=mode==2?TravelPace.Air(first.AirHeight(a),fast,wind?1:0):TravelPace.Ground(false,mode==1,fast);
                var speed=zero;var other=zero;
                var begin=a;var end=a;var otherBegin=b;
                float climb=0,dy=0;bool supported=ground;
                for(int k=0;k<hz*6;k++){
                    var input=k<hz*4?right:zero;
                    if(mode==3){
                        a=DeepSea.Swim(first,input,false,false,fast,dt,ref speed);
                        b=DeepSea.Swim(second,-input,false,false,fast,dt,ref other);
                    }else if(mode==1){
                        speed=MoveTowards(speed,input*rate,41*dt);
                        other=MoveTowards(other,-input*rate,41*dt);
                        a=first.Glide(speed,dt,false,false,ref ground,ref climb);
                        b=second.Glide(other,dt,false,false,ref supported,ref dy);
                    }else{
                        flight.Steer(ref speed,input,rate,first.AirHeight(a),ground?29:17,dt);
                        flight.Steer(ref other,-input,rate,second.AirHeight(b),supported?29:17,dt);
                        a=first.Move(speed,dt,false,false,ref ground,ref climb);
                        b=second.Move(other,dt,false,false,ref supported,ref dy);
                    }
                    t+=dt;
                    map.wake.Tick(t,dt,a,true,b);
                    if(k==hz*3-1){begin=a;otherBegin=b;}
                    if(k==hz*4-1){
                        end=a;
                        Need(Abs(end.x-begin.x+ b.x-otherBegin.x)<.063f,"different rates at "+hz);
                        Need(map.wake.Guest(out var seen) && seen==b && map.wake.Nearest(a,a,out _)==a &&
                            map.wake.Nearest(b,a,out _)==b,"two trails at "+hz);
                    }
                }
                Need(speed.sqrMagnitude<1e-6f && other.sqrMagnitude<1e-6f,"failure to stop");
                float braking=a.x-end.x;
                Need(braking>=0 && braking<(mode==2?(wind?40:fast?24:7):mode==3?(fast?3.2f:1.05f):fast?.65f:.42f),
                    "coasting "+mode+" "+braking);
                float expected=mode switch {0=>4.8f,1=>fast?7.1f:4.8f,2=>wind?65:fast?50:27,_=>fast?13.2f:6.55f};
                Need(Abs(end.x-begin.x-expected)<.057f,"measured "+(end.x-begin.x)+" vs "+expected);
                Debug.Log($"PACE {hz} Hz mode {mode} Q={fast} wind={wind} actual {end.x-begin.x:F3} stop {braking:F3}");
                return end.x-begin.x;
            }
            Measured(0);Measured(1);Measured(1,true);Measured(2);Measured(2,true);
            Measured(2,true,true);Measured(3);Measured(3,true);
            var p=first.Reset(start+up*151,false);
            float rise=0;bool landed=false;
            var mark=p;
            for(int i=0;i<hz*3;i++){
                p=first.Move(zero,dt,true,false,ref landed,ref rise);
                if(i==hz*2-1)mark=p;
            }
            Need(Abs(p.y-mark.y-21.6f)<.059f,"vertical flight "+(p.y-mark.y));
            var drift=zero;
            var deck=zero;
            for(int i=0;i<hz;i++)deck=DewSkiff.Slide(deck,right,ref drift,dt);
            Need(Abs(drift.x-2.65f)<.01f && deck.x>1.9f,"rowing");
        }
        Debug.Log("PACE both directions, 3 clock rates, manual movement and stopping passed");
    }
}
#endif
