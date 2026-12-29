using System.Collections.Generic;
using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;

// A deterministic field survey. Scenery, wildlife, local stories, the map
// and the camera all use these same coordinates. All distances are metres.
internal sealed partial class WildAtlas {
    internal enum Feature { Refuge, Nursery, MossLog, Birdhouse, StoneGate, Tea, Kites, Cairn, Apiary, Tidal,
        Dial, MoonBloom, Pipes, Geode, Conch, Chimes, Ledge, Scree, FernBed, Meadow, Arch, Count }
    internal enum Cover { Hazel, Fern, Grass, Blossom, Sapling, Reeds, Berries, Stones, Mushroom, Deadwood, Count }
    internal readonly struct Stop {
        internal readonly Vector3 point;
        internal readonly Quaternion rotation;
        internal readonly Feature feature;
        internal readonly int island,seed;
        internal readonly float size;
        internal Stop(Vector3 p,Quaternion q,Feature what,int id,int roll,float scale,bool surveyed=false){
            point=p;rotation=q;island=id;seed=roll;size=scale;
            // Exposed ridges and capes favour lower, wind-tolerant habitats.
            // Use separate seed bits for the family and the local variations.
            if(surveyed){feature=what;return;}
            int patch=(roll>>5)%10;
            if(what==Feature.Cairn){
                if(patch<3)what=id==0 || id==2 || id==3?Feature.MoonBloom:Feature.Geode;
                else if(patch<5)what=id==5 || id==6?Feature.Conch:Feature.Pipes;
                else if(patch<7)what=Feature.Dial;
            // Keep the strand's boats on the three new sunny plains. The
            // moonlit shore already has two dedicated tidal habitat slots.
            }else if(what==Feature.Tidal && (id==5 || !OpenCountry.HasDowns(id))){
                if(patch<3)what=Feature.Conch;
                else if(patch<5)what=id==5?Feature.Geode:Feature.Pipes;
            }else if(what==Feature.Kites && patch<3)what=Feature.Pipes;
            else if(what==Feature.MossLog && patch<3 && id!=5)what=Feature.MoonBloom;
            feature=what;
        }
        internal Vector3 Door=>point+rotation*Vector3.forward*(feature==Feature.Refuge?4.15f:2.43f*size);
    }
    internal readonly struct Plant {
        internal readonly Matrix4x4 pose;
        internal readonly Vector3 foot;
        internal readonly Cover kind;
        internal Plant(Vector3 p,Quaternion q,Vector3 scale,Cover k){
            foot=p;pose=Matrix4x4.TRS(p,q,scale);kind=k;
        }
    }
    internal sealed class Patch {
        internal readonly List<Plant> plants=new List<Plant>(56);
        internal Bounds bounds;
        internal void Add(Plant plant){
            if(plants.Count==0)bounds=new Bounds(plant.foot,Vector3.zero);
            else bounds.Encapsulate(plant.foot);
            plants.Add(plant);
        }
    }
    internal sealed partial class Region {
        internal readonly List<Stop> sites=new List<Stop>();
        internal readonly List<Patch> cells=new List<Patch>();
        internal readonly List<Vector3> existing=new List<Vector3>();
        internal readonly int id;
        internal readonly Vector3 origin;
        internal readonly float radius;
        internal readonly Place land;
        internal readonly IslandPaths.Trail route;
        internal readonly IslandPaths paths;
        readonly Dictionary<Vector2Int,Patch> patches=new Dictionary<Vector2Int,Patch>();
        readonly Dictionary<Vector2Int,List<Vector3>> trunks=new Dictionary<Vector2Int,List<Vector3>>();
        readonly IslandPools water;
        readonly System.Random rng;
        internal int count;
        float Roll()=> (float)rng.NextDouble();
        static Vector2Int Cell(Vector3 q,float pitch)=>new Vector2Int(FloorToInt(q.x/pitch),FloorToInt(q.z/pitch));
        internal float Surface(Vector3 p)=>land==null?HiddenCove.Floor(p):land.Floor(p);
        internal float Edge(Vector3 p){
            var q=p-origin;
            return (land==null?HiddenCove.Coast(Atan2(q.z,q.x)):land.relief.Coast(q.x,q.z))-Sqrt(q.x*q.x+q.z*q.z);
        }
        internal float Trail(Vector3 p)=>FarTrails.Distance(id,radius,p.x-origin.x,p.z-origin.z);
        bool Blocked(Vector3 p,float r)=>land==null?route.Contains(p,r):paths.Blocked(id,p,r);
        internal bool Wet(Vector3 p)=>water.At(p)!=null;
        internal bool Tree(Vector3 q,float limit){
            var c=Cell(q,10);
            int span=limit>6.65f?2:1;
            for(int j=-span;j<=span;j++)for(int k=-span;k<=span;k++){
                if(!trunks.TryGetValue(new Vector2Int(c.x+j,c.y+k),out var stems))continue;
                foreach(var v in stems){
                    float x=q.x-v.x,z=q.z-v.z;
                    if(x*x+z*z<(v.y+limit)*(v.y+limit))return true;
                }
            }
            return false;
        }
        internal Region(Meadow world,int region){
            id=region;
            land=id==HiddenCove.Index?null:world.chart.islands[id];
            origin=land==null?HiddenCove.Center:land.P;
            radius=land==null?HiddenCove.Size:land.s;
            water=world.pools;
            paths=world.trees.paths;
            route=paths.Route(id);
            rng=new System.Random(0x54b77+377*id);
            foreach(var prop in world.chart.props){
                if(prop.isle!=id)continue;
                if(!world.trees.Owns(prop) && prop.n!="Elder" && prop.n!="Stone" && prop.n!="Basalt")continue;
                float r=prop.n=="Stone"?.62f:prop.n=="Basalt"?1.6f:.94f;
                var c=Cell(prop.P,10);
                if(!trunks.TryGetValue(c,out var stems))trunks[c]=stems=new List<Vector3>();
                stems.Add(new Vector3(prop.x,Clamp(r*prop.s,.39f,3.29f),prop.z));
            }
            for(int j=0;j<4;j++){
                var p=origin+FarTrails.Instrument(id,radius,j);
                p.y=Surface(p);existing.Add(p);
            }
            for(int j=0;j<9;j++)existing.Add(route[j]);
            if(land!=null){
                existing.Add(world.stories.spots[id]);
                existing.Add(TrailShelters.Site(world.chart,id));
            }
            Shelters();
            Colonies();
            CoastalGaps();
            if(id==2){
                // The open bank between the old banyan and the garden.
                // The beam runs along a contour, with both faces accessible.
                var bank=origin+new Vector3(-10.95f,0,7.85f);
                bank.y=Surface(bank);
                var facing=Quaternion.LookRotation(new Vector3(1,0,.38f));
                sites.Add(new Stop(bank,facing,Feature.Chimes,id,5337,1));
            }
            DressClearings();
            Understory();
            foreach(var cell in cells)cell.bounds.Expand(new Vector3(12,19,12));
            patches.Clear(); // Keep the trunk index for herb habitat and clearance checks.
        }
        internal static float Distance2(Vector3 a,Vector3 b){
            float x=a.x-b.x,z=a.z-b.z;
            return x*x+z*z;
        }
        internal float Nearest(Vector3 p,bool includeSites=true){
            float d=1e7f;
            foreach(var q in existing)d=Min(d,Distance2(q,p));
            if(includeSites)foreach(var stop in sites)d=Min(d,Distance2(stop.point,p));
            return Sqrt(d);
        }
        internal Vector3 Normal(Vector3 p,float r){
            float x=Surface(p-Vector3.right*r)-Surface(p+Vector3.right*r);
            float z=Surface(p-Vector3.forward*r)-Surface(p+Vector3.forward*r);
            return new Vector3(x,2*r,z).normalized;
        }
        float Rise(Vector3 q,float r){
            float diff=0;
            for(int j=0;j<6;j++){
                var a=q+Rad(j*PI/3)*r;
                if(Wet(a))return 100;
                diff=Max(diff,Abs(q.y-Surface(a)));
            }
            return diff;
        }
        void Shelters(){
            float best=float.NegativeInfinity;
            var home=origin;
            var front=Vector3.forward;
            // Prefer a view immediately above one of the long bends, with
            // enough firm soil to support a deck and an open front.
            for(int j=0;j<480;j++){
                float a=2.399963f*j+id;
                var way=Rad(a);
                float ring=FarTrails.Ring(id,a)*radius;
                float d=8+15*Roll();
                var q=origin+way*(ring+(j%4==0?-1:1)*d);
                q.y=Surface(q);
                if(Edge(q)<8 || Blocked(q,3.44f) || Tree(q,4.47f) || Wet(q) || Nearest(q)<12)continue;
                float rise=Rise(q,4.38f);
                float score=q.y*.23f-rise*3.8f-.081f*d+.52f*Sin(a*3+id);
                if(rise>1.7f || score<=best)continue;
                Vector3 facing=j%4==0?way:-way;
                var door=q+facing*5;
                if(Tree(door,1.86f) || Wet(door) || Abs(Surface(door)-q.y)>1.23f)continue;
                if(Tree(q,id==2?12.74f:id==4?9:7.56f))score-=id==2?4:1.85f;
                if(Tree(q,id==2?9.92f:5.69f))score-=2.71f;
                if(Tree(q+facing*7.5f,5.74f))score-=3.71f;
                if(Tree(q+facing*12,5.16f))score-=2.71f;
                if(score<=best)continue;
                best=score;home=q;front=facing;
            }
            if(best==float.NegativeInfinity)throw new System.InvalidOperationException("No rim shelter on island "+id);
            sites.Add(new Stop(home,Quaternion.LookRotation(front),Feature.Refuge,id,rng.Next(),1));
        }
        static readonly Feature[][] Habitat={
            new[]{Feature.MossLog,Feature.Nursery,Feature.MossLog,Feature.Birdhouse,Feature.Apiary,Feature.StoneGate,Feature.Tea},
            new[]{Feature.Apiary,Feature.Kites,Feature.Birdhouse,Feature.Cairn,Feature.MossLog,Feature.Apiary,Feature.Tea},
            new[]{Feature.Nursery,Feature.MossLog,Feature.StoneGate,Feature.Nursery,Feature.Tea,Feature.Birdhouse},
            new[]{Feature.Tea,Feature.Nursery,Feature.Kites,Feature.Birdhouse,Feature.Apiary,Feature.StoneGate},
            new[]{Feature.MossLog,Feature.Cairn,Feature.Cairn,Feature.Birdhouse,Feature.MossLog,Feature.Tea,Feature.Kites},
            new[]{Feature.Cairn,Feature.Tidal,Feature.StoneGate,Feature.MossLog,Feature.Tidal,Feature.Kites},
            new[]{Feature.Tidal,Feature.StoneGate,Feature.Nursery,Feature.MossLog,Feature.Kites,Feature.Cairn}
        };
        Quaternion Facing(Vector3 p,Quaternion desired){
            float best=float.NegativeInfinity;
            var facing=desired;
            // Leave the foreground clear from the path and, on a cape,
            // keep the entrance facing land, including its animal nest.
            for(int i=0;i<8;i++){
                float angle=Ceil(i*.5f)*(i%2==1?1:-1)*45;
                var q=Quaternion.Euler(0,angle,0)*desired;
                var f=q*Vector3.forward;
                var approach=p+f*6.68f;
                float score=-.24f*i;
                if(Edge(approach)<1.92f || Wet(approach))score-=5.74f;
                if(Tree(approach,1.41f))score-=2.85f;
                if(Tree(p+f*3.46f,1.36f))score-=4.65f;
                score-=.47f*Abs(Surface(approach)-p.y);
                if(score>best){best=score;facing=q;}
            }
            return facing;
        }
        void Colonies(){
            // Progressively fill the largest remaining gaps first. A random
            // grid alone leaves long empty crescents along irregular rims.
            const float pitch=11.8f;
            int n=CeilToInt(radius*1.35f/pitch);
            var choices=new List<Vector3>();
            var separation=new List<float>();
            for(int j=-n;j<=n;j++)for(int k=-n;k<=n;k++){
                var q=origin+new Vector3(j+Roll()*.8f,0,k+Roll()*.8f)*pitch;
                if(Distance2(q,origin)<Max(26*26,radius*radius*.064f) || Edge(q)<3.9f || Blocked(q,1.07f))continue;
                q.y=Surface(q);
                if(Wet(q) || Tree(q,1.56f) || q.y< -75 || Rise(q,1.49f)>.872f)continue;
                choices.Add(q);separation.Add(Nearest(q));
            }
            float spacing=id==5?26.4f:24.1f;
            for(;;){
                int at=-1;
                float max=spacing;
                for(int i=0;i<choices.Count;i++)if(separation[i]>max){at=i;max=separation[i];}
                if(at<0)break;
                var q=choices[at];
                float edge=Edge(q);
                var options=Habitat[id];
                Feature what=options[rng.Next(options.Length)];
                if(edge<14 && Roll()<.58f)what=id==5 || id==6 || Roll()<.48f?Feature.Tidal:Feature.Cairn;
                else if(q.y>origin.y+9 && id!=3 && Roll()>.35f)what=Roll()<.45f?Feature.Kites:Feature.Cairn;
                else if(id!=5 && q.y<origin.y-1 && Roll()<.58f)what=Feature.Nursery;
                var look=(origin-q).normalized;
                look.y=0;
                if((what==Feature.Birdhouse || what==Feature.Kites) && edge<24)look=-look;
                var rot=Quaternion.Euler(0,Roll()*130-65,0)*Quaternion.LookRotation(look);
                if(what==Feature.Tea && Rise(q,2.14f)>1.04f)what=Feature.MossLog;
                sites.Add(new Stop(q,Facing(q,rot),what,id,rng.Next(),.86f+Roll()*.31f));
                for(int k=0;k<choices.Count;k++){
                    float d=Distance2(q,choices[k]);
                    if(d<separation[k]*separation[k])separation[k]=Sqrt(d);
                }
            }
        }
        void CoastalGaps(){
            // Revisit narrow capes between the first pass's samples. A small
            // stone stack or driftwood seat needs less flat soil than a tent.
            int arcs=CeilToInt(2*PI*radius/4.8f);
            for(int j=0;j<arcs;j++){
                float a=2*PI*j/arcs;
                var d=Rad(a);
                float edge=land==null?HiddenCove.Coast(a):land.relief.Coast(d.x,d.z);
                for(float r=edge-1.7f;r>edge*.49f;r-=5.8f){
                    var probe=origin+d*r;
                    if(Nearest(probe)<27.4f)continue;
                    for(int k=0;k<22;k++){
                        var q=probe+Rad(k*2.399963f)*(.77f*k);
                        q.y=Surface(q);
                        if(q.y< -75 || Edge(q)<2.54f || Nearest(q)<17.3f || Blocked(q,.29f)
                            || Tree(q,.813f) || Wet(q) || Rise(q,.78f)>.53f)continue;
                        var kind=(sites.Count+id)%3==0?Feature.MossLog:Feature.Cairn;
                        sites.Add(new Stop(q,Facing(q,Quaternion.LookRotation(-d)),kind,id,rng.Next(),.75f));
                        break;
                    }
                }
            }
        }
        static readonly Cover[][] Colony={
            new[]{Cover.Fern,Cover.Hazel,Cover.Grass,Cover.Fern,Cover.Berries,Cover.Sapling,Cover.Mushroom,Cover.Blossom},
            new[]{Cover.Blossom,Cover.Grass,Cover.Hazel,Cover.Grass,Cover.Berries,Cover.Sapling,Cover.Blossom},
            new[]{Cover.Fern,Cover.Hazel,Cover.Sapling,Cover.Fern,Cover.Blossom,Cover.Reeds,Cover.Berries},
            new[]{Cover.Hazel,Cover.Blossom,Cover.Grass,Cover.Sapling,Cover.Blossom,Cover.Berries,Cover.Fern},
            new[]{Cover.Stones,Cover.Fern,Cover.Deadwood,Cover.Grass,Cover.Hazel,Cover.Sapling,Cover.Berries,Cover.Mushroom},
            new[]{Cover.Stones,Cover.Reeds,Cover.Deadwood,Cover.Grass,Cover.Stones,Cover.Mushroom,Cover.Reeds,Cover.Blossom},
            new[]{Cover.Stones,Cover.Fern,Cover.Blossom,Cover.Berries,Cover.Grass,Cover.Reeds,Cover.Hazel,Cover.Sapling}
        };
        void PlantAt(Vector3 q,Cover kind,float size){
            if(Edge(q)<1.24f || Wet(q))return;
            if((kind==Cover.Sapling || kind==Cover.Hazel || kind==Cover.Fern || kind==Cover.Deadwood) &&
               OpenCountry.Glade(id,radius,q.x-origin.x,q.z-origin.z)>.42f){
                kind=kind==Cover.Hazel?Cover.Blossom:Cover.Grass;
                size=Min(1.15f,size);
            }
            bool tall=kind==Cover.Sapling || kind==Cover.Hazel || kind==Cover.Deadwood || kind==Cover.Reeds;
            if(Blocked(q,tall?-.83f:-2.18f))return;
            if(tall && Tree(q,.36f))return;
            q.y=Surface(q);
            if(q.y< -75)return;
            for(int j=0;j<4;j++)if(Distance2(q,existing[j])<(tall?10.24f:3.61f))return;
            foreach(var site in sites){
                bool large=site.feature==Feature.Refuge;
                float d2=Distance2(q,site.point);
                if(d2>(large?17*17:9*9))continue;
                float clear=large?5.37f:site.size*(site.feature switch{
                    Feature.Chimes=>3.12f,
                    Feature.Arch or Feature.Ledge=>2.09f,
                    Feature.Tea or Feature.Tidal or Feature.StoneGate=>2.09f,
                    Feature.Birdhouse or Feature.Cairn or Feature.Kites=>.762f,
                    _=>1.36f
                });
                float buffer=tall?1.21f:kind==Cover.Fern?.471f:.218f;
                if(d2<(clear+buffer)*(clear+buffer))return;
                var delta=Quaternion.Inverse(site.rotation)*(q-site.point);
                if(tall && delta.z>0 && Abs(delta.x)<(large?5.48f:1.99f+.428f*delta.z))return;
                if(delta.z>0 && delta.z<(large?8.2f:3.72f) && Abs(delta.x)<(large?1.48f:.962f))return;
            }
            var n=Normal(q,.53f);
            if(n.y<.41f)return;
            var tilt=Quaternion.FromToRotation(Vector3.up,Vector3.Lerp(n,Vector3.up,kind==Cover.Sapling?.85f:.17f).normalized);
            float h=size*(.8f+.42f*Roll());
            // Consume the same seed even if a cottage replaces this plant,
            // so the next patch and its collision shells stay in place.
            var scale=new Vector3(size,h,size*(.71f+.52f*Roll()));
            var rotation=tilt*Quaternion.Euler(0,360*Roll(),0);
            if(OpenCountry.HasDowns(id) && HearthMap.LotDistance(id,q.x,q.z)<6.7f)return;
            // Reserve the four surveyed herb stops even if a neighbouring
            // clearing changes the forest. Do this after consuming the rolls.
            if((tall || kind==Cover.Stones) && HerbGarden.OnTrail(id,q-origin))return;
            if(CacheField.InEntrance(id,q-origin,tall || kind==Cover.Fern || kind==Cover.Stones))return;
            var key=Cell(q,27);
            if(!patches.TryGetValue(key,out var cell)){
                patches.Add(key,cell=new Patch());cells.Add(cell);
            }
            cell.Add(new Plant(q,rotation,scale,kind));
            count++;
        }
        void Understory(){
            var picks=Colony[id];
            float pitch=id==2?5.01f:id==5?6.43f:5.53f;
            int n=CeilToInt(radius*1.35f/pitch);
            for(int j=-n;j<=n;j++)for(int k=-n;k<=n;k++){
                var p=origin+new Vector3(j+Roll()*.94f,0,k+Roll()*.94f)*pitch;
                float r2=Distance2(p,origin),edge=Edge(p);
                if(edge<.72f || r2<23*23)continue;
                // Group growth into coherent stands rather than a scatter
                // of equally likely species. Keep damp swales distinctly lush.
                float patch=PerlinNoise(72+p.x*.038f,92+p.z*.038f);
                float glade=PerlinNoise(82+p.x*.021f,82+p.z*.026f);
                float size=(.74f+Roll()*.562f)*(.793f+.54f*glade);
                if(r2<radius*radius*.138f)size*=.69f;
                var kind=picks[(int)(picks.Length*Repeat(patch*1.94f+.26f*Roll(),1))];
                if(edge<9)kind=Roll()<.52f?Cover.Reeds:Roll()<.56f?Cover.Stones:Cover.Grass;
                else if(glade<.315f)kind=patch>.462f?Cover.Grass:Cover.Blossom;
                else if(glade>.568f && id!=5 && Roll()<.376f)kind=Cover.Sapling;
                if(kind==Cover.Sapling && r2<radius*radius*.16f)kind=Cover.Berries;
                PlantAt(p,kind,size);
                float angle=Roll()*PI*2;
                int count=glade>.572f?4:glade<.34f?1:2;
                for(int i=0;i<count;i++){
                    var basePoint=p+Rad(angle+i*2.39f)*(.84f+Roll()*2.38f);
                    var companion=kind switch {
                        Cover.Sapling=>i%2==0?Cover.Hazel:Cover.Fern,
                        Cover.Stones=>edge<13 || id==5?Cover.Reeds:Cover.Fern,
                        Cover.Hazel=>Roll()<.49f?Cover.Hazel:Cover.Blossom,
                        Cover.Mushroom or Cover.Deadwood=>Roll()<.37f?Cover.Mushroom:id==5?Cover.Reeds:Cover.Fern,
                        _=>Roll()<.49f?kind:Cover.Grass
                    };
                    PlantAt(basePoint,companion,size*(.61f+.41f*Roll()));
                }
            }
            // Each stop has a halo of local vegetation leaving the view
            // through the middle and both road approaches clear.
            for(int k=0;k<sites.Count+4;k++){
                var site=k<4?default:sites[k-4];
                bool major=k==4;
                Vector3 q=k<4?existing[k]:site.point;
                var look=k<4?Quaternion.LookRotation(origin-q):site.rotation;
                int ring=major?38:k<4?24:13;
                for(int j=0;j<ring;j++){
                    float a=(j+Roll()*.51f)*2*PI/ring;
                    if(Sin(a)>.814f)continue;
                    var p=q+look*Rad(a)*((major?5.6f:2.38f)+Roll()*(major?3.5f:2.58f));
                    var kind=site.feature switch{
                        Feature.Scree or Feature.Arch=>j%3==0?Cover.Stones:Cover.Grass,
                        Feature.FernBed=>j%3==0?Cover.Mushroom:Cover.Fern,
                        Feature.Meadow=>j%3==0?Cover.Blossom:Cover.Grass,
                        Feature.Ledge=>j%4==0?Cover.Fern:Cover.Grass,
                        Feature.Nursery=>j%2==0?Cover.Reeds:Cover.Fern,
                        Feature.MossLog=>j%2==0?Cover.Mushroom:id==5?Cover.Reeds:Cover.Fern,
                        Feature.Chimes=>j%3==0?Cover.Fern:Cover.Blossom,
                        Feature.MoonBloom or Feature.Apiary or Feature.Tea=>j%2==0?Cover.Blossom:Cover.Berries,
                        Feature.Cairn or Feature.Geode or Feature.Conch or Feature.Tidal=>j%2==0?Cover.Stones:Cover.Reeds,
                        _=>picks[rng.Next(picks.Length)]
                    };
                    if(k<4 && j%3==1)kind=id==5?Cover.Stones:Cover.Blossom;
                    PlantAt(p,kind,.781f+.467f*Roll());
                }
            }
        }
    }
    internal static void CloudShelf(Chart chart,Place cloud,Transform tr){
        // The old high bank starts 340 m from the origin, inside several
        // expanded shores. Include the entire five-metre drift in the bound.
        var bounds=tr.GetComponent<Renderer>().bounds;
        float span=new Vector2(bounds.extents.x+5,bounds.extents.z).magnitude;
        float top=bounds.max.y;
        for(int i=0;i<=HiddenCove.Index;i++){
            bool west=i==HiddenCove.Index;
            var origin=west?HiddenCove.Center:chart.islands[i].P;
            float reach=span+1.43f*(west?HiddenCove.Size:chart.islands[i].s);
            if(Region.Distance2(origin,bounds.center)<reach*reach)top=Min(top,origin.y-15);
        }
        cloud.y+=top-bounds.max.y;
        tr.position=cloud.P;
    }
    internal readonly Region[] regions=new Region[HiddenCove.Index+1];
    internal readonly RimSurface[] rims;
    internal WildAtlas(Meadow world){
        for(int id=0;id<regions.Length;id++)regions[id]=new Region(world,id);
        rims=world.chart.rim;
    }
}
