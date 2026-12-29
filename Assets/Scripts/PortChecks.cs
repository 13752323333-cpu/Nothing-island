#if UNITY_EDITOR
using System;
using UnityEngine;
using UnityEditor.SceneManagement;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

// Exercises both approached decks and the original clear through-lanes
// without a save, input injection or an artificial landing plane.
public static class PortChecks {
    static void Need(bool ok,string message){
        if(!ok)throw new InvalidOperationException("候风舟 "+message);
    }
    public static void Run(){
        Need(Application.isBatchMode,"run in a fresh batch scene");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var world=new Meadow();
        var ports=world.wild.ports;
        var motor=new SpiritMotor(new GameObject("Landing").transform,world.pools){branches=world.canopy};
        Physics.SyncTransforms();
        int samples=0,gates=0;
        var wide=new Mesh[SailBarge.Styles];var fine=new Mesh[SailBarge.Styles];
        var shine=new MaterialPropertyBlock();
        var banks=RimSurface.Banks(world.chart,512);
        float closest=float.PositiveInfinity,farthest=0;
        float clearance=10000;
        for(int i=0;i<SkyPorts.Count;i++){
            var m=ports.docks[i];var end=m.landing;
            float gap=float.PositiveInfinity;
            foreach(var bank in banks)gap=Min(gap,ProjectOnPlane(m.origin-bank,up).magnitude);
            Need(gap>18 && gap<100,"mooring too close to shore or offshore "+i+" gap "+gap);
            closest=Min(closest,gap);farthest=Max(farthest,gap);
            var r=world.chart.rim[i].landing;
            var next=world.chart.rim[(i+1)%SkyPorts.Count].landing;
            var front=ProjectOnPlane(next-r,up).normalized;
            var col=m.view.GetComponent<MeshCollider>();
            Need(col && col.sharedMesh,"no hull");
            int key=i%SailBarge.Styles;
            if(i==key)wide[key]=m.filter.sharedMesh;
            Need(m.filter.sharedMesh==wide[key],"no shared silhouette "+i);
            Need(m.view.sharedMaterial.shader.isSupported,"light shader "+i);
            var shell=col.sharedMesh;
            foreach(var v in shell.vertices){
                var away=ProjectOnPlane(m.origin+m.yaw*v-r,up);
                clearance=Min(clearance,(away-Dot(away,front)*front).magnitude);
            }
            for(int k=-2;k<=2;k++)for(int j=-2;j<=2;j++){
                var q=end+m.yaw*new Vector3(k*.39f,0,j*.39f);
                float y=IslandContact.Surface(q,1.62f);
                Need(Abs(y-q.y)<.094f,"floor "+i+" "+q+" y="+y);
                Need(!Physics.CheckCapsule(q+up*.578f,q+up*47,.508f,IslandContact.Obstacles),
                    "obstructed approach "+i+" "+q);
                samples++;
            }
            // Fly in through both rail gaps. The doorway must remain
            // clear at both walking and low hover heights.
            for(int s=-1;s<=1;s+=2)for(int j=-2;j<=2;j++){
                float z=SailBarge.Mooring+j*.47f;
                foreach(float y in new[]{.649f,1.567f,2.12f}){
                    Need(!Physics.CheckCapsule(m.At(6*s,y,z),m.At(0,y,z),.544f,IslandContact.Obstacles),
                        $"blocked rail {i} at {s} {y} {z}");
                    gates++;
                }
            }
            foreach(float u in new[]{-.6f,0,.6f}){
                Need(!Physics.CheckCapsule(m.At(u,1.732f,3),m.At(u,1.732f,-6.72f),.503f,
                    IslandContact.Obstacles),"lintel on approach "+i);
            }
            Need(!world.chart.NeedsRescue(end) && !m.OnDeck(end+up*4),"false alarm "+i);
        }
        Need(clearance>12f,"direct crossing "+clearance);
        Debug.Log($"PORT shore distances {closest:F1} to {farthest:F1} m");
        Debug.Log($"PORT {samples} open approaches, {gates} side entries; narrowest clear margin {clearance:F2} m");
        foreach(int hz in new[]{30,60,120})Trip(world,motor,hz);
        float t=0;int peak=0;
        for(int i=0;i<SkyPorts.Count;i++){
            var m=ports.docks[i];
            for(int j=0;j<138;j++){
                var local=j<58?m.origin+up*1.64f:j<95?m.landing:m.origin+right*79;
                var guest=j<70?m.At(0,0,-3.51f):m.origin+up*59;
                t+=.05f;
                world.wake.Tick(t,.05f,local,true,guest);
                ports.Step(m.origin+up*3,local,world.wake,t,null);
                if(j==43){
                    int key=i%SailBarge.Styles;
                    if(i==key){
                        fine[key]=m.filter.sharedMesh;
                        Debug.Log($"PORT mesh {key} near {fine[key].GetIndexCount(0)/3}, distant {wide[key].GetIndexCount(0)/3}");
                    }
                    Need(m.filter.sharedMesh==fine[key] && fine[key]!=wide[key] &&
                        wide[key].vertexCount<fine[key].vertexCount,"near detail "+i);
                    m.view.GetPropertyBlock(shine);
                    Need(shine.GetVector("_Glaze")==SailBarge.LampColour(i) &&
                        shine.GetVector("_Voyage").z>.95f,"lamp colour "+i);
                }
                if(j==43)Need(ports.Total==i+1 && m.lit && ports.Deck==-1 && m.fire>.95f,"guest "+i);
                if(j==92)Need(ports.Total==i+1 && ports.Deck==i,"shared light "+i);
                ports.wakeArt.Check();
                peak=Max(peak,ports.wakeArt.Count);
            }
            Need(m.attention==0 && m.lit,"unsustained lamp "+i);
        }
        Debug.Log($"PORT both visitors, {ports.Total} shared lights, {138*ports.Total} effect frames, peak {peak}");
    }
    static void Trip(Meadow world,SpiritMotor motor,int hz){
        var ports=world.wild.ports;
        var flight=new CloudFlight();
        int visits=0;
        float dt=1f/hz,metres=0;
        for(int i=0;i<SkyPorts.Count;i++){
            var m=ports.docks[i];
            var a=world.chart.rim[hz==60?(i+1)%SkyPorts.Count:i].landing;
            var p=motor.Reset(a+up*(112-a.y),false);
            var velocity=zero;
            bool ground=false;
            float climb=0;
            void Step(Vector3 dir,bool rise,bool drop,float speed){
                flight.Steer(ref velocity,dir,speed,motor.AirHeight(p),ground?29:17,dt);
                motor.pilot=dir;
                var old=p;
                p=motor.Move(velocity,dt,rise,drop,ref ground,ref climb);
                metres+=Distance(old,p);
                Need(!world.chart.NeedsRescue(p),"lost over cloud "+i);
            }
            void Seek(Vector3 goal,bool fly){
                for(int j=0;j<hz*19;j++){
                    var d=ProjectOnPlane(goal-p,up);
                    if(d.magnitude<.38f && velocity.magnitude<.14f)break;
                    float limit=fly?TravelPace.Approach(TravelPace.Air(motor.AirHeight(p),false,flight.boost),d.magnitude):TravelPace.Walk;
                    Step(d.normalized*Clamp01(d.magnitude*.747f),false,false,limit);
                }
                Need(ProjectOnPlane(goal-p,up).magnitude<.48f,
                    "aim "+i+" "+hz+" Hz goal "+m.Local(goal)+" from "+m.Local(p));
            }
            Seek(m.landing,true);
            for(int j=0;j<20*hz && !ground;j++)Step(zero,false,true,TravelPace.Walk);
            Need(m.OnDeck(p) && ground,"failed descent "+i+" "+m.Local(p));
            Seek(m.At(0,0,-6.72f),false);
            Need(m.OnDeck(p) && ground,"failed aft "+i);
            Seek(m.landing,false);
            Need(m.OnDeck(p) && ground,"failed return "+i);
            for(int j=0;j<18*hz && p.y<111;j++)Step(zero,true,false,0);
            Need(!ground && p.y>110.5f,"takeoff "+i+" "+m.Local(p));
            visits++;
        }
        Debug.Log($"PORT {hz} Hz, {visits} approaches, landings, cabin returns and departures; {metres:F0} m");
    }
}
#endif
