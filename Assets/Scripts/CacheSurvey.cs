#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor.SceneManagement;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

// Re-run after moving a trail, a story instrument or a stretch of coast.
// The layout is kept as local authoring coordinates, never resampled during play.
public static class CacheSurvey {
    // Place each ingredient along the approach to an earlier chest. Each
    // pair supplies a flower lock, even on a first arrival with empty bags.
    public static void Herbs(){
        if(!Application.isBatchMode)throw new InvalidOperationException("Run the flower survey in batch mode.");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var world=new Meadow();
        using var cove=new HiddenCove(world.pools,world.canopy);
        using var shore=new ShoreKin();
        using var art=new DewCraft();
        using var field=new CacheField();
        var garden=new HerbGarden();
        var ledger=new DewLedger();
        var result=new StringBuilder();
        const int mask=1<<IslandContact.Layer;
        for(int i=0;i<7;i++){
            shore.Bind(world,i,new RainStory(false,255,memory:4));
            Physics.SyncTransforms();
            garden.Step(art,ledger,world,shore,i);
            field.Bind(world,art,ledger,i);
            Physics.SyncTransforms();
            var coast=world.wild.atlas.regions[i];
            var soil=GameObject.Find(i==HiddenCove.Index?HiddenCove.Name:"Field"+i).GetComponent<Collider>();
            var used=new List<Vector3>(shore.Sites){i==HiddenCove.Index?HiddenCove.Spawn:world.chart.Home(i)};
            used.AddRange(coast.existing);
            for(int h=0;h<DewLedger.Patches;h++)used.Add(garden.At(h));
            foreach(var stop in coast.sites){used.Add(stop.point);used.Add(stop.Door);}
            foreach(var seed in world.chart.seeds)used.Add(seed.P);
            var plants=new Vector3[DewLedger.Varieties];
            bool Ground(Vector3 p,out RaycastHit hit,bool passage=false){
                // Walkable shoulders can be steeper than the ground the
                // roots need. Keep the full clearance at the plant itself.
                return soil.Raycast(new Ray(p+up*28,down),out hit,56) && hit.normal.y>(passage?.76f:.91f) &&
                    !coast.Wet(hit.point) && world.pools.At(hit.point)==null && coast.Edge(hit.point)>2.65f &&
                    Abs(coast.Surface(hit.point)-hit.point.y)<.55f &&
                    !Physics.CheckCapsule(hit.point+up*.86f,hit.point+up*1.97f,passage?.53f:.68f,mask,QueryTriggerInteraction.Ignore);
            }
            for(int path=0;path<plants.Length;path++){
                int type=DewLedger.CacheHerb(i,path<2?2:4,path%2);
                var box=field.boxes[path];
                var from=box.Mouth+box.root.forward*(box.Cave?.46f:2.45f);
                Vector3 best=default;
                float top=float.NegativeInfinity;
                int ground=0,space=0,sight=0;
                for(int n=0;n<1580;n++){
                    if(n==520 && !float.IsNegativeInfinity(top))break;
                    float yaw=Sin(n*2.399963f)*(n<350?52:n<520?83:116);
                    float radius=n<520?(box.Cave?3.6f:6.2f)+n%19*.24f:(box.Cave?2.42f:6.1f)+n%35*.24f;
                    var v=box.Mouth+Quaternion.Euler(0,yaw,0)*box.root.forward*radius;
                    if(!Ground(v,out var dirt))continue;
                    ground++;
                    var q=dirt.point;
                    if(used.Exists(x=>WildAtlas.Region.Distance2(q,x)<14) ||
                        Array.Exists(field.boxes,b=>WildAtlas.Region.Distance2(q,b.Foot)<34))continue;
                    space++;
                    if(Physics.Linecast(q+up*.69f,from+up*1.24f,IslandContact.Obstacles,QueryTriggerInteraction.Ignore))continue;
                    sight++;
                    bool clear=true;
                    for(int t=1;t<10;t++)if(!Ground(Vector3.Lerp(from,q,t*.1f),out _,true)){clear=false;break;}
                    if(!clear)continue;
                    float score=5*dirt.normal.y-Abs(Abs(yaw)-24)*.018f-Abs(Distance(from,q)-5.35f)*.18f;
                    foreach(var cell in coast.cells){
                        if(cell.bounds.SqrDistance(q)>36)continue;
                        foreach(var bush in cell.plants){
                            float gap=Distance(q,bush.foot);
                            if(bush.kind==WildAtlas.Cover.Sapling)score-=Max(0,3.24f-gap);
                            else score-=Max(0,1.08f-gap)*(bush.kind==WildAtlas.Cover.Grass?.19f:.87f);
                        }
                    }
                    if(score>top){top=score;best=q;}
                }
                if(float.IsNegativeInfinity(top))throw new InvalidOperationException(
                    $"No ground for plant {i}/{path} near {from}, ground {ground}, space {space}, sight {sight}");
                plants[type]=best-coast.origin;
                used.Add(best);
                Debug.Log($"BLOOM {i}/{path} {type} score={top:F2} approach={Distance(from,best):F2} at {best:F2}");
            }
            foreach(var p in plants)result.AppendLine(FormattableString.Invariant($"        new Vector2({p.x:F3}f,{p.z:F3}f),"));
        }
        Directory.CreateDirectory("Build");
        File.WriteAllText("Build/trail-plants.txt",result.ToString());
        Debug.Log("BLOOM DONE");
    }

    public static void Run(){
        if(!Application.isBatchMode)throw new InvalidOperationException("Run the terrain survey in batch mode.");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var world=new Meadow();
        using var cove=new HiddenCove(world.pools,world.canopy);
        using var shore=new ShoreKin();
        using var art=new DewCraft();
        var garden=new HerbGarden();
        var ledger=new DewLedger();
        var result=new StringBuilder();
        for(int i=0;i<7;i++){
            shore.Bind(world,i,new RainStory(false,255,memory:4));
            Physics.SyncTransforms();
            garden.Step(art,ledger,world,shore,i);
            var coast=world.wild.atlas.regions[i];
            var center=coast.origin;
            var home=i==HiddenCove.Index?HiddenCove.Spawn:world.chart.Home(i);
            float radius=coast.radius;
            var sites=new List<Vector3>();
            var occupied=new List<Vector3>(shore.Sites);
            occupied.AddRange(coast.existing);
            for(int h=0;h<DewLedger.Patches;h++)occupied.Add(garden.At(h));
            foreach(var stop in coast.sites){occupied.Add(stop.point);occupied.Add(stop.Door);}
            foreach(var seed in world.chart.seeds)occupied.Add(seed.P);
            var trunks=Array.FindAll(world.chart.props,x=>x.isle==i && (world.trees.Owns(x)||x.n=="Elder"));
            var terrain=GameObject.Find(i==HiddenCove.Index?HiddenCove.Name:"Field"+i).GetComponent<Collider>();
            if(terrain==null)throw new Exception("Missing soil for "+i);
            const int mask=1<<IslandContact.Layer;
            float Sq(Vector3 a,Vector3 b)=>WildAtlas.Region.Distance2(a,b);
            bool Dirt(Vector3 v,out RaycastHit hit){
                if(!terrain.Raycast(new Ray(v+up*38,down),out hit,80) || hit.normal.y<.79f)return false;
                return true;
            }
            var rand=new System.Random(110119+456*i);
            float R()=> (float)rand.NextDouble();
            // First is a short trip from home. The next two are off a path.
            // The last two require rising ground behind a clear, downhill mouth.
            for(int id=0;id<5;id++){
                bool cave=id>=3;
                var best=float.NegativeInfinity;
                Vector3 foot=default,front=default;
                int kept=0;
                float grade=0;
                for(int j=0;j<(i==6?(cave?40000:4200):(cave?5800:1700));j++){
                    float a=R()*2*PI;
                    float r=id==0?Lerp(13.5f,32,R()):radius*(id==1?Lerp(.36f,.65f,R()):id==2?Lerp(.61f,.85f,R()):Lerp(.48f,.91f,R()));
                    var v=(id==0?home:center)+ForestMesh.Rad(a)*r;
                    if(coast.Edge(v)<(cave?11:5) || coast.Wet(v) || !Dirt(v,out var sample) || sample.normal.y<.92f)continue;
                    var q=sample.point;
                    float guard=cave?6.9f:3.4f;
                    if(coast.route.Contains(q,guard-.9f) || i!=HiddenCove.Index && coast.paths.Contains(i,q,guard-.9f))continue;
                    if(occupied.Exists(x=>Sq(q,x)<guard*guard) || sites.Exists(x=>Sq(q,x)<22*22))continue;
                    var direction=(id==0?home-q:sample.normal);
                    direction.y=0;
                    if(direction.sqrMagnitude<.0001f)direction=ForestMesh.Rad(a);
                    direction=direction.normalized;
                    var side=Cross(up,direction);
                    if(!Dirt(q-direction*(cave?4.2f:1.13f),out var back))continue;
                    float rise=back.point.y-q.y;
                    if(cave && rise<.28f)continue;
                    if(cave && coast.Trail(q)<6.9f)continue;
                    if(!Dirt(q+direction*(cave?7.8f:4),out var end))continue;
                    var ahead=end.point;
                    if(coast.Edge(ahead)<4.5f || coast.Wet(ahead) || Abs(ahead.y-q.y)> (cave?2.42f:1.85f))continue;
                    if(cave && (occupied.Exists(x=>Sq(ahead,x)<25) || sites.Exists(x=>Sq(ahead,x)<225)))continue;
                    if(Physics.CheckCapsule(q+up*1.38f,q+up*3.25f,1.08f,mask,QueryTriggerInteraction.Ignore))continue;
                    bool ok=true;
                    float uneven=0;
                    for(int z=-1;z<=(cave?8:4) && ok;z++){
                        float width=z<=0?.91f:cave?1.35f:.87f;
                        for(int x=-1;x<=1;x++){
                            var here=q+direction*z+side*(x*width);
                            if(!Dirt(here,out var dirt) || coast.Wet(dirt.point)){ok=false;break;}
                            var b=dirt.point;
                            if(Abs(b.y-q.y)>(z<=0?(cave?.54f:.42f):.42f+z*.37f) ||
                               Physics.CheckCapsule(b+up*.84f,b+up*(cave?3.92f:2.92f),.59f,mask,QueryTriggerInteraction.Ignore)){
                                ok=false;break;
                            }
                            uneven=Max(uneven,Abs(b.y-Mathf.Lerp(q.y,ahead.y,z/(cave?8f:4f))));
                        }
                    }
                    if(!ok)continue;
                    kept++;
                    float trail=coast.Trail(q);
                    float score=cave?Min(3.4f,rise)*2.45f-uneven-Abs(trail-13)*.029f:
                            -4.8f*uneven-Abs((id==0?r:trail)-(id==0?17:5))*.11f;
                    if(id==4)score+=Min(2.9f,Distance(q,sites[3])*.022f);
                    if(score<best)continue;
                    // Leaves and canopies may have no body. Penalize their visual
                    // footprint separately, including the sightline past the mouth.
                    float limit=80;
                    foreach(var tree in trunks){
                        float x=Dot(tree.P-q,side),z=Dot(tree.P-q,direction);
                        float dist=Sqrt(x*x+Pow(z-Clamp(z,-.95f,cave?7:2.5f),2));
                        limit=Min(limit,dist-Clamp(tree.s*.66f,.25f,1.92f));
                    }
                    score-=Max(0,(cave?4.6f:1.8f)-limit)*1.67f;
                    foreach(var patch in coast.cells){
                        if(patch.bounds.SqrDistance(q)>144)continue;
                        foreach(var bush in patch.plants){
                            var delta=bush.foot-q;
                            if(delta.sqrMagnitude>(cave?100:16))continue;
                            float s=Dot(delta,side),l=Dot(delta,direction);
                            float dist=Sqrt(s*s+Pow(l-Clamp(l,-.59f,cave?5.55f:1.7f),2));
                            if(bush.kind==WildAtlas.Cover.Sapling)score-=Max(0,(cave?4.58f:2.87f)-dist)*2;
                            else if(dist<1.44f)score-=(bush.kind==WildAtlas.Cover.Grass?.09f:.46f)*(1.44f-dist);
                        }
                    }
                    if(score>best){best=score;foot=q;front=direction;grade=rise;}
                }
                if(float.IsNegativeInfinity(best))throw new InvalidOperationException($"No clear site for {i}/{id}");
                sites.Add(foot);
                Vector3 local=foot-center;
                Debug.Log($"PICK {i}/{id} viable={kept} score={best:F3} rise={grade:F2} at {local:F2} yaw={Atan2(front.x,front.z)*Rad2Deg:F2} radius={radius:F1} soil={terrain.name}");
                result.AppendLine(FormattableString.Invariant($"        new Vector3({local.x:F3}f,{Atan2(front.x,front.z)*Rad2Deg:F3}f,{local.z:F3}f),"));
            }
        }
        Directory.CreateDirectory("Build");
        File.WriteAllText("Build/chest-sites.txt",result.ToString());
        Debug.Log("PICK DONE");
    }
}
#endif
