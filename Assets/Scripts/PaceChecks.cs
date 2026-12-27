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
    public static void Run(){
        Need(Application.isBatchMode,"use an isolated test scene");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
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
        Need(Abs(TravelPace.Air(3,3,false,0)-9.12f)<.01f &&
             Abs(TravelPace.Air(45,25,false,0)-19.81538f)<.01f,"lower air");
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
                float rate=mode==2?TravelPace.Air(a.y,100,fast,wind?1:0):TravelPace.Ground(false,mode==1,fast);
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
                        flight.Steer(ref speed,input,rate,a.y,ground?29:17,dt);
                        flight.Steer(ref other,-input,rate,b.y,supported?29:17,dt);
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
