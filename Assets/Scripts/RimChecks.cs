#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor.SceneManagement;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

// Use the game capsule, its real obstacle layers, acceleration, altitude and
// rescue policy for a complete round trip. This never touches PlayerPrefs.
public static class RimChecks {
    static void Need(bool ok,string reason){
        if(!ok)throw new InvalidOperationException("Outer islands: "+reason);
    }
    public static void Run(){
        Need(Application.isBatchMode,"run in a fresh batch scene");
        var material=Resources.Load<Material>("BriarSeason");
        Need(material && material.shader.name=="Kongling/Briar" && material.enableInstancing,
            "instanced material required to keep foliage in the standalone build");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var world=new Meadow();
        using var cove=new HiddenCove(world.pools,world.canopy);
        var motor=new SpiritMotor(new GameObject("Mail courier").transform,world.pools){branches=world.canopy};
        var chart=world.chart;
        Physics.SyncTransforms();
        Need(chart.rim.Length==RimSurface.Count && chart.outliers.Count==RimSurface.Count,"land count");
        Need(RimLetters.Titles.Length==RimSurface.Count && RimLetters.Text.Length==RimSurface.Count,"missing letters");
        CheckSpacing(chart);
        CheckClouds(chart);
        var names=new HashSet<string>();
        var hulls=new HashSet<Mesh>();var roofs=new HashSet<Mesh>();
        foreach(var area in world.wild.areas)foreach(var site in area){
            hulls.Add(site.solid.sharedMesh);roofs.Add(site.filter.sharedMesh);
        }
        int patches=0,stops=0,woods=0,probes=0;
        foreach(var r in chart.rim){
            var q=r.landing;int id=r.index;
            Need(names.Add(RimSurface.Names[id]) && names.Add(RimLetters.Text[id]) && names.Add(RimLetters.Titles[id]),"duplicate "+id);
            Need(r.sites.Count>=2 && r.grove.Count>=2,"empty "+id);
            Need(r.grove.TrueForAll(g=>g.view && world.trees.Collision(g.prop)),"missing tree "+id);
            Need(r.sites.TrueForAll(s=>r.Contains(s.point,-2.62f)),"shore support "+id);
            var post=world.wild.posts[id];
            Need(hulls.Add(post.solid.sharedMesh) && roofs.Add(post.filter.sharedMesh),
                "reused a wayside or another post's mesh at "+id);
            Need(post.solid.sharedMesh.GetIndexCount(0)>30,"empty post "+id);
            Need(world.wild.posts[id].where==r.lodge,"mailbox position "+id);
            Need(RimSurface.Near(chart,q,0)==id && !chart.NeedsRescue(q),"excluded from chart "+id);
            Need(Abs(world.pools.FlightFloor(q)-q.y)<.16f,"flight support "+id);
            Need(!chart.NeedsRescue(r.Box) && RimLetters.InReach(chart,r.Box-up)==id,"mailbox "+id);
            Need(RimLetters.InReach(chart,r.Box+up*3)<0,"opened from roof "+id);
            foreach(var cell in r.cells)patches+=cell.plants.Count;
            stops+=r.sites.Count;woods+=r.grove.Count;
            for(int j=-4;j<=4;j++){
                var spot=q+r.east*(j*.421f);
                float surface=IslandContact.Surface(spot,2.01f);
                Need(Abs(surface-r.Surface(spot))<.136f,"landing skin "+id+" "+j+" y "+surface+" vs "+r.Surface(spot));
                Need(!Physics.CheckCapsule(spot+up*.578f,spot+up*5.34f,.499f,IslandContact.Obstacles,QueryTriggerInteraction.Ignore),
                    "blocked lawn "+id+" "+j);
                probes++;
            }
        }
        Need(chart.NeedsRescue(new Vector3(1379,-4,1437)) && chart.NeedsRescue(new Vector3(156,-26,177)),"lost rescue boundary");
        Debug.Log($"MAIL habitat {stops} sites, {woods} trees, {patches} clumps and {probes} landing samples");
        foreach(int hz in new[]{30,60,120})Fly(chart,motor,hz);
        Paths(world,motor);
        Response(world);
    }
    // Walk both directions with the normal capsule and the actual speeds.
    // A ray down the centre alone misses trunks leaning in from a curve.
    static void Paths(Meadow world,SpiritMotor motor){
        int frames=0,markers=0;
        float metres=0;
        for(int side=-1;side<=1;side+=2){
            float dt=side<0?1f/30:1f/60;
            float pace=FootTravel.Speed(side>0);
            foreach(var r in world.chart.rim){
                var last=r.OnGround(r.Center+r.PathBend(0));
                var p=motor.Reset(last);
                bool grounded=true;float climb=0;
                var v=zero;
                for(int k=1;k<=288;k++){
                    var goal=r.OnGround(r.Center+r.PathBend(side*k/288f));
                    if(side<0){
                        Need(r.Contains(goal,-1.9f) && Abs(IslandContact.Surface(goal,1.14f)-goal.y)<.18f,
                            $"unsupported path {r.index} at {k}");
                        Need(!Physics.CheckCapsule(goal+up*.83f,goal+up*1.52f,.512f,IslandContact.Obstacles,
                            QueryTriggerInteraction.Ignore),$"obstructed path {r.index} at {k}");
                    }
                    metres+=Distance(last,goal);
                    last=goal;
                    var next=r.Center+r.PathBend(side*(k+1)/288f);
                    for(int j=0;j<64;j++){
                        var diff=ProjectOnPlane(goal-p,up);
                        if(diff.sqrMagnitude<.161f*.161f)break;
                        var line=ProjectOnPlane(next-goal,up).normalized;
                        var direction=(diff+.237f*line).normalized;
                        v=FootTravel.Accelerate(v,direction,pace,dt);
                        motor.pilot=v;
                        p=motor.Move(v,dt,false,false,ref grounded,ref climb);
                        Need(grounded && !world.chart.NeedsRescue(p),$"left ground {r.index} at {k}");
                        frames++;
                    }
                    Need(ProjectOnPlane(goal-p,up).sqrMagnitude<.163f*.163f,$"stuck {r.index} at {k}");
                    markers++;
                }
            }
        }
        Debug.Log($"MAIL {markers} trail points on foot in both directions, {frames} frames and {metres:F1} m");
    }
    static void CheckClouds(Chart chart){
        Mesh shared=null;
        int count=0,expected=0;
        var shader=Resources.Load<Shader>("LowCloud");
        Need(shader && !UnityEditor.ShaderUtil.ShaderHasError(shader),"low cloud shader");
        foreach(var a in chart.props)if(a.n=="Cloud")expected++;
        foreach(var v in UnityEngine.Object.FindObjectsByType<MeshRenderer>()){
            if(v.name!="Cloud")continue;
            var mesh=v.GetComponent<MeshFilter>().sharedMesh;
            if(!shared)shared=mesh;
            Need(mesh && mesh==shared && mesh.GetIndexCount(0)<=3*1300 &&
                 v.sharedMaterial.shader==shader,"cloud mesh and material "+count);
            var bounds=v.bounds;
            // Account for lateral drift, not only the first rendered frame.
            float radius=new Vector2(bounds.extents.x+5,bounds.extents.z).magnitude;
            foreach(var r in chart.rim){
                var gap=bounds.center-r.Center;
                if(new Vector2(gap.x,gap.z).magnitude<=radius+r.radius*1.22f)
                    Need(bounds.max.y<r.Center.y-5,"cloud on landing "+r.index);
            }
            count++;
        }
        Need(count>0 && count==expected,"missing cloud banks");
        Debug.Log($"MAIL {count} clouds clear of all landings, {shared.GetIndexCount(0)/3} triangles per bank");
    }
    static void CheckSpacing(Chart chart){
        var source=JsonUtility.FromJson<Chart>(Resources.Load<TextAsset>("Isles").text);
        IslandRelief.SpaceIslands(source);
        var banks=RimSurface.Banks(chart,512);
        float Gap(RimSurface rim,Vector3 center){
            float gap=float.PositiveInfinity;
            foreach(var bank in banks){
                var d=ProjectOnPlane(bank-center,up);
                gap=Min(gap,d.magnitude-rim.Coast(Atan2(d.z,d.x)));
            }
            return gap;
        }
        float before=0,after=0,closest=float.PositiveInfinity;
        int n=0;
        foreach(var field in source.props){
            if(field.isle>=0 || field.n!="Field1")continue;
            var rim=chart.rim[n++];
            float oldGap=Gap(rim,field.P),newGap=Gap(rim,rim.Center);
            Need(newGap>=42 && newGap<=65 && newGap<oldGap,"sea crossing "+rim.index+" "+oldGap+" -> "+newGap);
            Need(Angle(ProjectOnPlane(field.P,up),ProjectOnPlane(rim.Center,up))<.1f,"bearing "+rim.index);
            before+=oldGap;after+=newGap;closest=Min(closest,newGap);
        }
        Need(n==chart.rim.Length,"source shelves");
        Debug.Log($"MAIL shore gaps {before/n:F1} -> {after/n:F1} m average, narrowest {closest:F1} m");
    }
    static void Fly(Chart chart,SpiritMotor motor,int hz){
        var letters=new RimLetters();
        var route=new CloudFlight();
        int n=chart.rim.Length,visits=0;
        var origin=chart.rim[0].landing;
        var q=motor.Reset(origin+up*(111-origin.y),false);
        var velocity=zero;
        bool ground=false;
        float climb=0,metres=0,dt=1f/hz;
        void Step(Vector3 heading,bool rise,bool drop,float speed){
            var start=q;
            route.Steer(ref velocity,heading,speed,motor.AirHeight(q),ground?29:17,dt);
            motor.pilot=heading;
            q=motor.Move(velocity,dt,rise,drop,ref ground,ref climb);
            Need(!chart.NeedsRescue(q),"rescued in flight");
            metres+=Distance(start,q);
        }
        for(int leg=0;leg<=n;leg++){
            int i=hz==60?(n-leg)%n:leg%n;
            var r=chart.rim[i];
            var land=r.landing;
            if(leg!=0){
                for(int k=0;k<hz*30;k++){
                    var delta=ProjectOnPlane(land-q,up);
                    float d=delta.magnitude;
                    if(d<.38f && velocity.magnitude<.16f)break;
                    float speed=TravelPace.Approach(TravelPace.Air(motor.AirHeight(q),false,route.boost),d);
                    var heading=delta.normalized*Clamp01(d*.76f);
                    Step(heading,false,false,speed);
                }
                Need(RimLetters.Range(r,q)<.45f,"missed "+i+" from "+q+" at "+hz);
            }
            letters.Target=i;
            for(int k=0;k<hz*22 && !ground;k++)Step(zero,false,true,TravelPace.Walk);
            Need(ground && Distance(q,land)<.795f,"landing "+i+" from "+q+" expected "+land+" at "+hz);
            Need(Distance(RimLetters.Aim(r,q),r.Box)<1.04f,"lamp approach "+i);
            for(int k=0;k<hz*3 && Dot(q-r.Box,r.facing)>1.29f;k++)Step(-r.facing,false,false,TravelPace.Walk);
            int box=RimLetters.InReach(chart,q);
            Need(box==i && ground && Dot(q-r.Box,r.facing)<1.42f,"approach "+i+" "+q);
            Need(letters.Open(box)==(leg<n) && letters.Target==-1 && !letters.Open(box),"duplicate reward "+i);
            Need(new RimLetters(letters.Mask).Read(i),"reload "+i);
            visits++;
            for(int k=0;k<hz*3;k++){
                var d=ProjectOnPlane(land-q,up);
                if(d.magnitude<.45f && velocity.magnitude<.12f)break;
                Step(d.normalized*Clamp01(d.magnitude*.74f),false,false,TravelPace.Walk);
            }
            for(int k=0;k<hz*20 && q.y<104f;k++)Step(zero,true,false,0);
            float hold=q.y;
            for(int k=0;k<hz;k++)Step(zero,false,false,0);
            Need(Abs(q.y-hold)<.02f,"hover after departure "+i);
            Need(q.y>103 && !ground,"depart "+i);
        }
        Need(letters.Mask==RimLetters.Full && letters.Total==n && letters.Nearest(chart.rim,q,true)<0,"full mailbag");
        for(int i=0;i<6;i++)Need(letters.Series(i)==3,"missing series "+i);
        Need(new RimLetters(int.MaxValue).Total==n && new RimLetters(1<<24).Total==0,"mask sanitation");
        Debug.Log($"MAIL flight {hz} Hz, {visits} landings and departures, {metres:F0} metres, 18 letters and one revisit");
    }
    static void Response(Meadow world){
        var camera=new GameObject("Observer").AddComponent<Camera>();
        camera.enabled=false;
        float t=0;
        int peak=0;
        var signal=new MaterialPropertyBlock();
        var letters=new RimLetters();
        var roofs=new HashSet<Mesh>();
        long peakTris=0;
        foreach(var r in world.chart.rim){
            var site=world.wild.posts[r.index];
            var at=r.Box+r.facing*1.3f-up;
            camera.transform.SetPositionAndRotation(r.landing+up*3,Quaternion.LookRotation(-r.facing));
            site.crowned=false;
            for(int j=0;j<106;j++){
                if(j==4){
                    Need(letters.Open(r.index),"already open "+r.index);
                    site.blessed=t;site.crowned=letters.Read(r.index);
                }
                var q=at+up*21;
                t+=.05f;
                world.wake.Tick(t,.05f,q,j<44,at);
                world.wild.Step(camera.transform,q,world.wake,t);
                if(j==3 || j==4 || j==105){
                    site.view.GetPropertyBlock(signal);
                    Need(signal.GetFloat("_LetterLit")== (j<4?0f:1f),"letter wax "+r.index+" frame "+j);
                }
                if(j==38){
                    var roof=site.filter.sharedMesh;
                    Need(roofs.Add(roof),"shared workshop "+r.index);
                    long tris=roof.GetIndexCount(0)/3;
                    Need(tris>0 && tris<=42000,"workshop budget "+r.index);
                    peakTris=System.Math.Max(peakTris,tris);
                    Need(site.response>.693f && site.inside && site.seen,"guest "+r.index);
                    site.view.GetPropertyBlock(signal);
                    var source=signal.GetVector("_MailLight");
                    Need(site.close && source.w==r.index+1 && Distance((Vector3)source,r.Lantern)<.001f,
                        "workshop light "+r.index);
                }
                Need(world.wild.RimDrops==0,"effect capacity "+r.index);
                peak=Max(peak,world.wild.RimMarks);
            }
            Need(!site.inside && site.response<.001f,"failed to settle "+r.index);
        }
        var restored=new RimLetters(letters.Mask);
        foreach(var r in world.chart.rim){
            var site=world.wild.posts[r.index];
            site.crowned=restored.Read(r.index);
            camera.transform.SetPositionAndRotation(r.landing+up*2,Quaternion.LookRotation(-r.facing));
            t+=.05f;
            world.wake.Tick(t,.05f,r.Box-up,false,default);
            world.wild.Step(camera.transform,r.Box-up,world.wake,t);
            site.view.GetPropertyBlock(signal);
            Need(signal.GetFloat("_LetterLit")==1 && signal.GetVector("_MailLight").w==r.index+1,
                "return to workshop "+r.index);
            Need(world.wild.RimDrops==0,"return capacity "+r.index);
        }
        Debug.Log($"MAIL {roofs.Count} seals, near meshes and revisits, peak {peakTris} triangles");
        Debug.Log($"MAIL companion and post effects {106*RimSurface.Count} frames, peak {peak}, zero drops");
    }
}
internal sealed partial class WildPlaces {
    internal int RimDrops=>wind.Dropped;
    internal int RimMarks=>wind.Count;
}
#endif
