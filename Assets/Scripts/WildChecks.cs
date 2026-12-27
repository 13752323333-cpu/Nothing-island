#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor.SceneManagement;
using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

// Full regression in a fresh batch scene. No keyboard simulation and no
// changes to game saves. Check distances separately from physical routes.
public static class WildChecks {
    static void Need(bool ok,string reason){
        if(!ok)throw new InvalidOperationException("Wilderness: "+reason);
    }
    public static void Run(){
        Need(Application.isBatchMode,"run in batch mode");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var world=new Meadow();
        using var cove=new HiddenCove(world.pools,world.canopy);
        var motor=new SpiritMotor(new GameObject("Survey").transform,world.pools);
        Physics.SyncTransforms();
        Coverage(world.wild);
        Bells(world,motor);
        Tower(world,motor);
        Routes(world,motor);
        Visits(world,motor);
    }
    static void Bells(Meadow world,SpiritMotor motor){
        var frame=System.Array.Find(world.wild.areas[2],s=>s.stop.feature==WildAtlas.Feature.Chimes);
        Need(frame!=null,"missing banyan chimes");
        var turn=frame.stop.rotation;
        var lens=new GameObject("Bell view").AddComponent<Camera>();
        lens.enabled=false;lens.transform.position=frame.where+turn*new Vector3(0,2,7);
        int peak=0;
        const float dt=1/60f;
        float t=4;
        for(int side=-1;side<=1;side+=2){
            Vector3 At(float x,float z)=>frame.where+turn*new Vector3(x,0,z);
            var p=motor.Reset(At(-3.46f*side,side*1.976f)+up*.831f,false);
            bool floor=false;float lift=0;
            for(int k=0;k<91;k++){
                t+=dt;
                p=motor.Glide(turn*right*(side*TravelPace.Walk),dt,false,false,ref floor,ref lift);
                var other=At(side*(3.46f-k*dt*TravelPace.Walk),-side*1.924f)+up;
                world.wake.Tick(t,dt,p,true,other);
                world.wild.Step(lens.transform,p,world.wake,t);
                peak=Max(peak,world.wild.RimMarks);
                Need(world.wild.RimDrops==0,"chime particles");
            }
            var end=Quaternion.Inverse(turn)*(p-frame.where);
            Need(end.x*side>2.53f,"blocked chime approach "+side+" at "+end);
        }
        Need(world.wild.chimes.Struck==127,"skipped a bell");
        world.wake.Clear();
        Debug.Log($"Wilderness: visitors passed both sides of all seven bells. Peak {peak} marks.");
    }
    static void Coverage(WildPlaces land){
        int sites=0,tufts=0,rigid=0;
        var all=new List<float>();
        var before=new List<float>();
        var types=new int[(int)WildAtlas.Feature.Count];
        foreach(var region in land.atlas.regions){
            var area=land.areas[region.id];
            Need(area.Length>=28 && area[0].Large,"missing refuge "+region.id);
            int unique=0;
            foreach(var scene in area){
                var s=scene.stop;
                types[(int)s.feature]++;
                Need(scene.solid.enabled && scene.solid.sharedMesh.GetIndexCount(0)>0,"empty hull "+scene.Name);
                Need(scene.solid.sharedMesh.isReadable && scene.solid.sharedMesh!=scene.filter.sharedMesh &&
                    scene.solid.bounds.size.sqrMagnitude>.01f,"invalid collision mesh "+scene.Name);
                Need(region.Edge(s.point)>2 && !region.Wet(s.point),"on water "+scene.Name);
                if(s.feature!=WildAtlas.Feature.Refuge)
                    unique|=1<<(int)s.feature;
            }
            int kinds=0;
            while(unique!=0){unique&=unique-1;kinds++;}
            Need(kinds>=3,"insufficient variety "+region.id);
            sites+=area.Length;tufts+=region.count;
            foreach(var cell in region.cells)foreach(var plant in cell.plants)
                if(plant.kind==WildAtlas.Cover.Deadwood || plant.kind==WildAtlas.Cover.Sapling ||
                   plant.kind==WildAtlas.Cover.Stones)rigid++;
            int extent=CeilToInt(region.radius*1.42f/3);
            for(int j=-extent;j<=extent;j++)for(int k=-extent;k<=extent;k++){
                var q=region.origin+new Vector3(j*3,0,k*3);
                float edge=region.Edge(q);
                if(edge<1.45f || edge>(q-region.origin).magnitude || region.Wet(q))continue;
                before.Add(region.Nearest(q,false));all.Add(region.Nearest(q));
            }
        }
        foreach(int n in types)Need(n>0,"absent habitat");
        Need(rigid>0 && rigid==land.field.Obstacles,"missing rocks or trunks");
        before.Sort();all.Sort();
        int n95=FloorToInt(all.Count*.95f),end=all.Count-1;
        Debug.Log($"Wilderness: {sites} sites, {tufts} understory clumps, {land.residents} neighbours, "+
            $"{all.Count} samples. 95th percentile {before[n95]:F2} to {all[n95]:F2} m, max {before[end]:F2} to {all[end]:F2} m.");
        Need(all.Count>45000 && all[end]<30,"unserved cape");
    }
    static void Routes(Meadow world,SpiritMotor motor){
        var path=new WalkRoute();
        int legs=0,alternate=0;
        var land=world.wild;
        var walk=land.circuit;
        float distance=0;
        foreach(var area in land.areas){
            int id=area[0].stop.island;
            var p=motor.Reset(id==HiddenCove.Index?HiddenCove.Spawn:world.chart.Home(id));
            float rise=0;bool grounded=true;
            for(int tour=0;tour<12;tour++){
                walk.Begin(land,id);
                for(int k=0;k<WildCircuit.Legs;k++){
                    bool reached=false;
                    for(int i=0;i<2300;i++){
                        int side=walk.Approach;
                        if(walk.Visit(land,p,0)){
                            if(side>0)alternate++;
                            reached=true;break;
                        }
                        path.Guide(world,id,p,walk.Goal);
                        walk.CheckPath(land,path);
                        if(!path.Ready)continue;
                        var last=p;
                        var dir=ProjectOnPlane(path.Aim-p,up).normalized;
                        p=motor.Glide(dir*TravelPace.Walk,.033f,false,false,ref grounded,ref rise);
                        distance+=Distance(p,last);
                    }
                    Need(reached,$"island {id} walk {tour} leg {k} at {p}, goal {walk.Goal}");
                    legs++;
                }
                Need(area[0].crowned && walk.completed[id]==tour+1 && !walk.Active(id),"unfinished return");
            }
        }
        Debug.Log($"Wilderness: {legs} legs including {alternate} alternate approaches, {distance:F0} m.");
    }
    static void Visits(Meadow world,SpiritMotor motor){
        var land=world.wild;
        var walk=land.circuit;
        var path=new WalkRoute();
        int total=0,alternate=0,bells=0;
        float metres=0,minGap=float.PositiveInfinity;
        foreach(var area in land.areas){
            int id=area[0].stop.island;
            var map=new WildChart(world,id);
            int tours=walk.completed[id];
            var spawn=id==HiddenCove.Index?HiddenCove.Spawn:world.chart.Home(id);
            for(int k=0;k<map.places.Length;k++){
                var place=map.places[k];
                var dot=map.dots[k];
                Need(dot.x>=18 && dot.x<=482 && dot.y>=50 && dot.y<=371,"off chart "+place.Name);
                Need(map.Nearest(dot,false,10.57f)==k,"unpickable "+place.Name);
                for(int j=0;j<k;j++)minGap=Min(minGap,Vector2.Distance(map.dots[j],dot));
                if(!place.Seen)Need(map.Nearest(dot,true)==k,"hidden unvisited "+place.Name);
                float rise=0;
                bool grounded=true,arrived=false;
                var p=motor.Reset(spawn);
                path.Hide();
                walk.Direct(land,place);
                Need(walk.Single && walk.Next.Same(place) && walk.Active(id),"incorrect selection");
                for(int i=0;i<3400;i++){
                    if(walk.Visit(land,p,1)){arrived=true;break;}
                    path.Guide(world,id,p,walk.Goal);
                    walk.CheckPath(land,path);
                    if(!path.Ready)continue;
                    var dir=ProjectOnPlane(path.Aim-p,up).normalized;
                    var last=p;
                    p=motor.Glide(dir*TravelPace.Walk,.033f,false,false,ref grounded,ref rise);
                    metres+=Distance(last,p);
                }
                Need(arrived,$"{id} {k} {place.Name} at {place.Point}, stuck at {p}, target {walk.Goal} side {walk.Approach}");
                Need(!walk.Active(id) && walk.completed[id]==tours && place.Seen,"wrong arrival");
                Need(map.Nearest(dot,true)!=k,"filter failed "+place.Name);
                total++;if(place.Instrument)bells++;if(walk.Approach>0)alternate++;
            }
            Need(map.Visited()==map.places.Length && map.Nearest(map.center,true)<0,"visit count");
        }
        Need(bells==28 && minGap>5,"overlapping marks");
        Debug.Log($"Wilderness: {total} routes from island spawns ({bells} instruments), {alternate} around obstacles, {metres:F0} m. Closest pins {minGap:F1} px.");
    }
    static void Tower(Meadow w,SpiritMotor motor){
        var site=w.wild.areas[4][0];
        var bounds=w.wild.atlas.regions[4];
        var yaw=site.stop.rotation;
        var tr=site.solid.transform;
        foreach(float dt in new float[]{.033f,.0167f,.05f}){
            var from=site.where+yaw*new Vector3(3.46f,0,4.91f);
            from.y=bounds.Surface(from);
            var p=motor.Reset(from);
            float rise=0;bool grounded=true;
            void Go(float x,float z,float y,bool lift=false){
                var goal=site.where+yaw*new Vector3(x,y,z);
                int i=0;
                for(;i*dt<5;i++){
                    var v=ProjectOnPlane(goal-p,up);
                    bool close=v.sqrMagnitude<.073f;
                    if(close&&p.y>goal.y-.079f&&p.y<goal.y+1.64f)break;
                    bool hold=lift && p.y<goal.y+.161f;
                    var dir=lift&&p.y<goal.y&&!close?zero:v.normalized*Min(5.671f,v.magnitude/dt);
                    p=motor.Glide(dir,dt,hold,false,ref grounded,ref rise);
                }
                Need(i*dt<5,$"tower at {dt:F3}s, stuck {tr.InverseTransformPoint(p):F2} going to {x}/{z}/{y}");
            }
            Go(3.46f,.24f,3.92f,true);
            Go(4.045f,-3.391f,3.92f);
            Go(-4.045f,-3.417f,7.6f);
            Go(-3.934f,.626f,7.6f);
            Go(-1.341f,.613f,7.6f);
            Go(-3.934f,.626f,7.6f);
            Go(-4.045f,-3.417f,7.6f);
            Go(4.045f,-3.391f,3.92f);
            Go(3.46f,.24f,3.92f);
        }
        site=w.wild.areas[1][0];bounds=w.wild.atlas.regions[1];tr=site.solid.transform;
        var a=site.where+site.stop.rotation*forward*8;
        a.y=bounds.Surface(a);
        var current=motor.Reset(a);float lift=0;bool floor=true;
        for(int j=0;j<63;j++)current=motor.Glide(site.stop.rotation*back*4.71f,.033f,false,false,ref floor,ref lift);
        Need(tr.InverseTransformPoint(current).z<-.51f,"mill doorway");
        Debug.Log("Wilderness: mill and telescope reached at chapter flight height.");
    }
}
#endif
