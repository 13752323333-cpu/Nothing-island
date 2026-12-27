using System.Collections.Generic;
using UnityEngine;

// Form each bed before uploading the island vertices. The water triangles and
// their depth values come from exactly the same surface as the physics mesh.
public sealed class IslandPools {
    public sealed class Pool {
        public int isle;
        public float x,z,rx,rz,level,depth;
        public bool spring,shallow,stream,mirror;
        public MeshRenderer renderer;
        public Color color;
        // The root bridge crosses the first spring. Swim out from beneath
        // its planks before rising, with direct steering always taking over.
        internal Vector3 SurfaceDrift(Vector3 feet,Vector3 input,bool rising){
            if(!spring || feet.y>=level-.13f || input.sqrMagnitude>.04f)return input;
            float dz=feet.z-z;
            float rim=(1.29f+.014f*feet.x*feet.x)*IslandPaths.SpanScale(feet.x)+2.37f;
            if(Mathf.Abs(feet.x)>6.96f || Mathf.Abs(dz)>=rim)return input;
            var surface=new Vector3(feet.x,level,feet.z);
            // The curved underside and rope handrails extend past the last
            // walkable plank. Check the actual swept space of the head.
            if(!Physics.CheckCapsule(surface+Vector3.up*.61f,surface+Vector3.up*1.74f,.58f,
                1<<IslandContact.Layer,QueryTriggerInteraction.Ignore))return input;
            float gap=rim-Mathf.Abs(dz);
            float speed=rising?5.14f:2.67f;
            // Prefer the near side in the middle of the span. The water
            // garden and the arch stand on the far bank.
            return Vector3.forward*((dz>1.51f?1:-1)*speed*Mathf.SmoothStep(0,1,gap*1.7f));
        }
        public float Radius(float px,float pz){
            float a=(px-x)/rx,b=(pz-z)/rz;
            if(stream)a-=.53f*Mathf.Sin(b*4.8f)+.21f*Mathf.Sin(b*8.4f);
            float r=Mathf.Sqrt(a*a+b*b);
            if(spring || r>1.65f)return r;
            return r*(1+.071f*Mathf.Sin(a*4.3f+b*2)+.049f*Mathf.Sin(b*6.1f-a*3.7f));
        }
        public float Bed(float px,float pz,float prior,float r){
            if(shallow&&isle==3&&mirror){
                // Seven 15 cm risers fit the capsule step height. Flatten the
                // high lip of the bowl along the approach before cooking it.
                float track=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.4f,2.65f,Mathf.Abs(px-x)));
                float toward=Mathf.SmoothStep(0,1,Mathf.InverseLerp(3.9f,4.7f,z-pz));
                if(z-pz<7.7f&&z-pz>3.9f){
                    float ramp=level-.99f+.96f*Mathf.Clamp01((pz-z+7.5f)/3.17f);
                    return Mathf.Lerp(prior,ramp,track*toward);
                }
            }
            if(r>1.53f)return prior;
            float ripple=.086f*Mathf.Sin(px*1.64f)*Mathf.Cos(pz*1.27f);
            if(shallow){
                float bowl=level-Mathf.Lerp(depth,.015f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.68f,1,r)))+ripple*.22f;
                if(r>1)bowl+=Mathf.Min(.26f,(r-1)*(stream?.79f:1.72f));
                return Mathf.Lerp(bowl,prior,Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.12f,1.52f,r)));
            }
            if(spring)return prior-(depth- .64f)*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.24f,.93f,r)));
            float profile=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.20f,1.13f,r));
            float h=level-depth+(depth+.28f)*profile+ripple;
            return Mathf.Lerp(h,prior,Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.12f,1.52f,r)));
        }
        public Vector3 At(float a,float radius)=>new Vector3(x+rx*radius*Mathf.Cos(a),level,z+rz*radius*Mathf.Sin(a));
    }
    public readonly Pool secret=HiddenCove.NewLake();
    public readonly List<Pool> all=new List<Pool>();
    readonly Chart chart;
    readonly Pool birchPool;
    readonly List<Pool> owners=new List<Pool>();
    readonly List<Mesh> water=new List<Mesh>();
    readonly List<Vector3> origins=new List<Vector3>();
    public IslandPools(Chart map){
        chart=map;
        void Add(int i,float x,float z,float rx,float rz,float y,float depth,byte g,byte b){
            var a=map.islands[i];
            all.Add(new Pool{isle=i,x=a.x+x,z=a.z+z,rx=rx,rz=rz,level=a.y+y,depth=depth,
                spring=all.Count==0,color=new Color32(52,g,b,255)});
        }
        Add(0,0,-13,7.55f,9.2f,-.665f,4.9f,177,174);
        Add(0,1,25,8.2f,7.4f,.25f,4.85f,195,168);
        Add(0,17,-19,6.3f,5.5f,-1.15f,3.76f,167,196);
        Add(0,19,-43,8.2f,6.9f,1.12f,4.72f,202,182);
        Add(1,3,-15,7.1f,6.3f,-.48f,4.26f,188,218);
        birchPool=all[all.Count-1];
        Add(2,19,-3,7.78f,6.55f,-.38f,4.03f,202,192);
        Add(3,-3,13,8.3f,6.72f,.49f,4.48f,166,218);
        Add(4,-21,3,8,7.1f,-.38f,4.62f,191,168);
        Add(5,3,-35,6.9f,6.1f,-.52f,4.1f,191,202);
        // The last three waters have a shallow, walkable bed. Puddles and the
        // flooded grove use the same geometry for reflections and contact.
        Add(1,-4.8f,-15.2f,2.15f,12.4f,-.48f,.29f,186,190);
        all[all.Count-1].shallow=all[all.Count-1].stream=true;
        Add(3,0,-16.8f,4.15f,3.94f,-.44f,.135f,171,191);
        all[all.Count-1].shallow=all[all.Count-1].mirror=true;
        Add(3,6.7f,-20.1f,1.67f,1.47f,-.57f,.11f,169,189);
        all[all.Count-1].shallow=true;
        Add(5,0,1.45f,31.3f,16.8f,-.21f,.42f,174,213);
        all[all.Count-1].shallow=all[all.Count-1].mirror=true;
        // Keep the rendering and collider for every bank prop together.
        foreach(var a in map.props){
            if(a.isle<0 || a.n=="Pool" || a.n.StartsWith("Field") || a.n.StartsWith("Grass") ||
                a.n.StartsWith("Rock") || a.n=="Basalt")continue;
            foreach(var lake in all){
                if(lake.isle!=a.isle || lake.spring)continue;
                float r=lake.Radius(a.x,a.z);
                if(r>=1.52f)continue;
                if(lake.shallow&&a.n!="Stone"){
                    a.y=lake.Bed(a.x,a.z,a.y,r);
                    continue;
                }
                if(r<.98f && (a.n=="Mistcap"||a.n=="Honeycap"||a.n=="Fern"||a.n=="Sedge")){
                    var edge=lake.At(a.r*Mathf.Deg2Rad,1.11f+.06f*Mathf.Sin(a.x));
                    a.x=edge.x;a.z=edge.z;r=lake.Radius(a.x,a.z);
                }
                float y=map.islands[a.isle].Floor(a.P);
                a.y=lake.Bed(a.x,a.z,y,r)-(a.n=="Stone"?.17f:0);
            }
        }
    }
    // Share a cell within one world, never across Play sessions or previews.
    readonly Pool[] deepCells=new Pool[DeepSea.Names.Length];
    internal float FlightFloor(Vector3 point){
        var lake=At(point);
        // The original height field still runs across the excavated basins.
        // Over water use the actual surface, except for the first root bridge.
        if(lake!=null)return lake.spring?Mathf.Max(lake.level,Place.Deck(point.x,point.z)):lake.level;
        if(HiddenCove.Above(point))return HiddenCove.Floor(point);
        float y=chart.Floor(point,out _);
        if(y> -90)return y;
        int i=RimSurface.Near(chart,point,0);
        return i>=0?chart.rim[i].Surface(point):y;
    }
    // High gardens and harbour decks can be stacked over a lower island.
    // Sample from the feet down, never from above a roof or a higher ledge.
    internal float AirFloor(Vector3 feet){
        if(feet.y>45 && Physics.Raycast(feet+Vector3.up*.08f,Vector3.down,out var hit,
            feet.y-45+.08f,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore) && hit.normal.y>.45f)
            return hit.point.y;
        // RimSurface.Near has a vertical cull for interaction, not for flight.
        feet.y=Mathf.Min(feet.y,130);
        return FlightFloor(feet);
    }
    internal static float AirHeight(float feet,float ground)=>
        Mathf.Max(0,feet-(ground>-90?ground:0));
    internal float AirHeight(Vector3 feet)=>AirHeight(feet.y,AirFloor(feet));

    // Most probes are clustered around the player (flight, wake and forest
    // lights). Keep the original order of overlapping lakes and use their
    // exact curved boundaries after rejecting distant water.
    const float Span=32;
    readonly List<Pool> candidates=new List<Pool>(8);
    Vector2 centre;
    int sampled=-1;
    void Nearby(float x,float z){
        centre=new Vector2(x,z);sampled=all.Count;candidates.Clear();
        foreach(var lake in all){
            if(Mathf.Abs(x-lake.x)<=Span+1+lake.rx*(lake.stream?2:1.24f) &&
               Mathf.Abs(z-lake.z)<=Span+1+lake.rz*1.24f)candidates.Add(lake);
        }
    }
    public Pool At(Vector3 p){
        if(p.y< -135){
            int i=DeepSea.Region(p);
            if(i<0)return null;
            if(deepCells[i]!=null)return deepCells[i];
            var q=DeepSea.Center(i);
            return deepCells[i]=new Pool{isle=i,x=q.x,z=q.z,rx=DeepSea.Radius,rz=DeepSea.Radius,level=DeepSea.Surface,depth=88};
        }
        if(secret.Radius(p.x,p.z)<=1.01f)return secret;
        if(sampled!=all.Count || Mathf.Abs(p.x-centre.x)>Span || Mathf.Abs(p.z-centre.y)>Span)Nearby(p.x,p.z);
        foreach(var l in candidates){
            if(Mathf.Abs(p.x-l.x)>l.rx*(l.stream?2:1.24f) || Mathf.Abs(p.z-l.z)>l.rz*1.24f)continue;
            if(l.Radius(p.x,p.z)<(l.spring?1.12f:1.01f))return l;
        }
        return null;
    }
    internal Vector2[] Shape(int i,Vector3[] v,Color32[] tint,int[] triangles){
        var island=chart.islands[i];
        var wet=new Vector2[v.Length];
        foreach(var l in all){
            if(l.isle!=i)continue;
            for(int k=0;k<v.Length;k++){
                float x=v[k].x+island.x,z=v[k].z+island.z;
                if(Mathf.Abs(x-l.x)>l.rx*(l.stream?2.6f:1.75f)||Mathf.Abs(z-l.z)>l.rz*2.05f)continue;
                float r=l.Radius(x,z);
                float y=l.Bed(x,z,v[k].y+island.y,r);
                // Where creek and pool meet, preserve the deepest bed.
                if(l.stream && birchPool.Radius(x,z)<1.08f)y=Mathf.Min(y,v[k].y+island.y);
                v[k].y=y-island.y;
                float d=l.level-y;
                if(r<1.14f && d>-.24f){
                    wet[k]=new Vector2(Mathf.Max(0,d+.16f),0);
                    var sand=Color.Lerp(new Color(.71f,.78f,.48f),new Color(.048f,.33f,.37f),Mathf.Clamp01((d+.08f)*.36f));
                    tint[k]=Color.Lerp(tint[k],sand,Mathf.Clamp01((d+.24f)*3.6f));
                }
            }
        }
        // Every surface reads the final bed and both halves of the confluence
        // share a waterline. Do not blend overlapping triangles twice.
        foreach(var l in all)if(l.isle==i)Surface(l,island,v,triangles);
        return wet;
    }
    void Surface(Pool l,Place island,Vector3[] field,int[] tris){
        var points=new List<Vector3>();var faces=new List<int>();
        var uv=new List<Vector2>();var colors=new List<Color>();
        var remap=new Dictionary<int,int>();
        float height=l.level-island.y;
        for(int j=0;j<tris.Length;j+=3){
            var a=field[tris[j]];var b=field[tris[j+1]];var c=field[tris[j+2]];
            if(a.y>=height && b.y>=height && c.y>=height)continue;
            var mid=(a+b+c)/3+island.P;
            if(l.stream && birchPool.Radius(mid.x,mid.z)<=1.15f)continue;
            if(l.Radius(mid.x,mid.z)>(l.spring?1.24f:1.15f))continue;
            for(int k=j;k<j+3;k++){
                int idx=tris[k];
                if(!remap.TryGetValue(idx,out int target)){
                    target=points.Count;remap[idx]=target;
                    var v=field[idx];
                    uv.Add(new Vector2(height-v.y,l.depth));
                    v.y=height;points.Add(v);colors.Add(l.color);
                }
                faces.Add(target);
            }
        }
        var mesh=new Mesh{name="Spring "+water.Count};
        mesh.SetVertices(points);mesh.SetColors(colors);mesh.SetUVs(0,uv);mesh.SetTriangles(faces,0);
        mesh.UploadMeshData(true);water.Add(mesh);origins.Add(island.P);owners.Add(l);
    }
    public void Show(Material material){
        for(int i=0;i<water.Count;i++){
            var g=new GameObject(water[i].name);
            g.transform.position=origins[i];
            g.AddComponent<MeshFilter>().sharedMesh=water[i];
            var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=material;
            g.layer=IslandMirror.WaterLayer;
            owners[i].renderer=r;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
        }
    }
}
