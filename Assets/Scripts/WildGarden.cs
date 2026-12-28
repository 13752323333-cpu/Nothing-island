using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static ForestMesh;

// A rolling 5 x 5 patch of undergrowth. Mesh memory is reused across islands.
// Plants are anchored to the cooked field, not the approximate navigation height.
internal sealed class WildGarden {
    const int Span=5, Width=10;
    readonly Meadow world;
    readonly Material material;
    readonly Tile[] tiles=new Tile[Span*Span];
    readonly ForestMesh brush=new ForestMesh(0);
    readonly Dictionary<MeshCollider,bool> onField=new Dictionary<MeshCollider,bool>();
    readonly Dictionary<Vector3Int,List<Vector3>> colonies=new Dictionary<Vector3Int,List<Vector3>>();
    List<Vector3> planting;
    sealed class Tile {
        public Mesh mesh;
        public MeshRenderer view;
        public int id=-1,x,z;
    }
    int island=-1,cx,cz;
    bool pending;
    int sowX,sowZ,slice;
    // Keep the old radial distribution, but store only planting sites.
    // Fronds and litter now share the near-field budget and player response.
    void Scatter(int id,int count){
        var random=new System.Random(950+id);
        var land=world.chart.islands[id];
        for(int k=0;k<count;k++){
            float d=Mathf.Lerp(1,land.s*.83f,(float)random.NextDouble());
            var q=land.P+new Vector3(Mathf.Sin(2.4f*k),0,Mathf.Cos(2.4f*k))*d;
            q.y=land.Floor(q);
            if(world.pools.At(q)!=null || Mathf.Abs(q.y-land.y)>3.7f)continue;
            var key=new Vector3Int(Mathf.FloorToInt(q.x/Width),id,Mathf.FloorToInt(q.z/Width));
            if(!colonies.TryGetValue(key,out var sites))colonies[key]=sites=new List<Vector3>();
            sites.Add(q);
        }
    }
    public WildGarden(Meadow m){
        world=m;
        brush.ReserveVerge();
        material=new Material(Resources.Load<Shader>("Wilding"));
        Scatter(1,1250);Scatter(2,270);Scatter(4,195);
        for(int k=0;k<tiles.Length;k++){
            var g=new GameObject("Woodland verge");
            var mesh=new Mesh{name="Ground flora"};
            // Under 51k indices including the last tuft. Shared blade vertices fit UInt16.
            mesh.MarkDynamic();
            g.AddComponent<MeshFilter>().sharedMesh=mesh;
            var view=g.AddComponent<MeshRenderer>();
            view.sharedMaterial=material;
            view.shadowCastingMode=ShadowCastingMode.Off;
            view.enabled=false;
            tiles[k]=new Tile{mesh=mesh,view=view};
        }
    }
#if UNITY_EDITOR
    public void Validate(){
        int visible=0;
        foreach(var t in tiles){
            if(!t.view.enabled)continue;
            if(t.id!=island||island<0||Mathf.Abs(t.x-cx)>2||Mathf.Abs(t.z-cz)>2)
                throw new System.InvalidOperationException("Stale vegetation after travel");
            if(!t.mesh.HasVertexAttribute(VertexAttribute.TexCoord1)||t.mesh.vertexCount==0)
                throw new System.InvalidOperationException("Missing vegetation flex data");
            if(t.mesh.vertexCount>=ushort.MaxValue || t.mesh.indexFormat!=IndexFormat.UInt16)
                throw new System.InvalidOperationException("Ground patch exceeds 16 bit index budget");
            visible+=(int)t.mesh.GetIndexCount(0)/3;
        }
        if(visible>425000)throw new System.InvalidOperationException("Understory triangle budget exceeded");
    }
#endif
    static int Wrap(int i)=>(i%Span+Span)%Span;
    public void Tick(Vector3 p,int id){
        if(id<0 && p.y> -10 && p.y<48 && world.wild.atlas.regions[HiddenCove.Index].Edge(p)>-11)id=HiddenCove.Index;
        float baseY=id<0?0:id==HiddenCove.Index?HiddenCove.Floor(p):world.chart.islands[id].Floor(p);
        // Camera altitude must not retire the entire 5 x 5 ring in one frame.
        float cover=VistaFade.Coast(world,id,p)*(1-VistaFade.Rise(10,20,Mathf.Abs(p.y-baseY)));
        if(id==HiddenCove.Index && p.y<0)cover*=VistaFade.Rise(-10,-3,p.y);
        material.SetFloat("_VergeLoss",1-cover);
        if(cover<=0){
            if(island!=-1)foreach(var t in tiles)t.view.enabled=false;
            island=-1;
            return;
        }
        int x=Mathf.FloorToInt(p.x/Width),z=Mathf.FloorToInt(p.z/Width);
        bool landing=island!=id||Mathf.Abs(cx-x)>1||Mathf.Abs(cz-z)>1;
        if(!pending && !landing && cx==x && cz==z)return;
        cx=x;cz=z;island=id;
        if(landing || Mathf.Abs(sowX-x)>2 || Mathf.Abs(sowZ-z)>2)slice=0;
        // Retire every stale tile before spending any time on the new row.
        // Always start at the boots. Even a teleport can interrupt generation
        // between small batches, without publishing a half-finished mesh.
        double until=Time.realtimeSinceStartupAsDouble+.0019;
#if UNITY_EDITOR
        if(!Application.isPlaying)until=double.PositiveInfinity;
#endif
        do {
            float best=float.PositiveInfinity;
            pending=false;
            for(int i=x-2;i<=x+2;i++)
            for(int j=z-2;j<=z+2;j++){
                var t=tiles[Wrap(i)*Span+Wrap(j)];
                if(t.id==id && t.x==i && t.z==j){
                    t.view.enabled=t.mesh.vertexCount!=0;
                    continue;
                }
                t.view.enabled=false;pending=true;
                if(slice!=0)continue;
                float dx=(i+.5f)*Width-p.x,dz=(j+.5f)*Width-p.z;
                float distance=dx*dx+dz*dz;
                if(distance>=best)continue;
                best=distance;sowX=i;sowZ=j;
            }
            if(!pending)return;
            var next=tiles[Wrap(sowX)*Span+Wrap(sowZ)];
            if(slice==0)colonies.TryGetValue(new Vector3Int(sowX,id,sowZ),out planting);
            do {
                if(brush.Sow(world,id,sowX*Width,sowZ*Width,next.mesh,onField,planting,slice++)){
                    next.id=id;next.x=sowX;next.z=sowZ;
                    next.view.enabled=next.mesh.vertexCount!=0;
                    slice=0;break;
                }
            }while(Time.realtimeSinceStartupAsDouble<until);
        }while(Time.realtimeSinceStartupAsDouble<until);
    }
}

internal sealed partial class ForestMesh {
    static readonly int[] Green={0x65b978,0xe8aa36,0x39a86f,0xb29da8,0xd28130,0x679ac5,0x49b4a0};
    static readonly int[] Bloom={0xcceaff,0xffe597,0xff6945,0xff94c6,0xffab4d,0xa8fffe,0xff8747};
    public void ReserveVerge(){
        // Only the shared builder needs scratch space, not all 25 tiles.
        p.Capacity=normals.Capacity=colors.Capacity=grain.Capacity=uv.Capacity=24576;
        ids.Capacity=50112;
    }
    // Independent patch seeds keep plants in the same place after returning.
    uint state;
    float Rand(){
        state=state*1664525u+1013904223u;
        return (state>>8)*(1f/16777216f);
    }
    void LeafPoint(Vector3 q,Vector3 n,Color c,float x,float y,float height,float flex){
        p.Add(q);normals.Add(n);colors.Add(c);
        uv.Add(new Vector2(x,y));grain.Add(new Vector2(height,flex));
    }
    // The spine and two folded halves share a pinned root and a tapered tip.
    void Lance(Vector3 root,Vector3 length,Vector3 half,Color color,float curve,float lift=0,float flex=1){
        var up=Vector3.up;
        var n=Vector3.Cross(length,half).normalized;
        if(n.y<0)n=-n;
        var centre=root+length*.44f+up*curve;
        var tip=root+length;
        var rib=centre+n*(half.magnitude*.39f);
        int i=p.Count;
        // Same contact and wind coordinates, including on the smallest fern.
        var light=Color.Lerp(color,C(0xffefbf),.126f);
        var shade=Color.Lerp(color,C(0x162d24),.29f);
        var tilt=length.normalized*Mathf.Clamp(curve/Mathf.Max(.018f,length.magnitude),-.26f,.26f);
        LeafPoint(root,(n-tilt).normalized,shade,.5f,0,lift,flex);
        if(flex==-1 || (half.sqrMagnitude>.00014f && length.sqrMagnitude>.032f)){
            float width=half.magnitude;
            var axis=half.normalized;
            for(int j=1;j<=2;j++){
                float t=j==1?.34f:.71f;
                var point=root+length*t+up*(curve*(4*t*(1-t)));
                var span=half*(j==1?1:.69f);
                var facing=(n+tilt*(2*t-1)).normalized;
                var spine=point+n*(width*.28f);
                var c=Color.Lerp(shade,light,t);
                LeafPoint(point-span,facing-axis*.41f,c*.91f,0,t,lift+point.y-root.y,flex);
                LeafPoint(spine,facing,c*1.22f,.5f,t,lift+spine.y-root.y,flex);
                LeafPoint(point+span,facing+axis*.41f,c,1,t,lift+point.y-root.y,flex);
            }
            LeafPoint(tip,(n+tilt).normalized,light,.5f,1,lift+length.y,flex);
            RibFaces(i);
            return;
        }
        LeafPoint(centre-half,(n-half.normalized*.52f).normalized,color,0,.44f,lift+centre.y-root.y,flex);
        LeafPoint(rib,n,light,.5f,.44f,lift+rib.y-root.y,flex);
        LeafPoint(centre+half,(n+half.normalized*.52f).normalized,color,1,.44f,lift+centre.y-root.y,flex);
        LeafPoint(tip,(n+tilt).normalized,light,.5f,1,lift+length.y,flex);
        Face(i,i+1,i+2,false);Face(i,i+2,i+3,false);
        Face(i+1,i+4,i+2,false);Face(i+2,i+4,i+3,false);
    }
    void Rosette(Vector3 q,int id,float size,Color c,bool water){
        var up=Vector3.up;
        float a=Rand()*6.28f;
        float stem=size*(water?.067f:.32f);
        if(!water)Lance(q,up*stem,Rad(a)*.009f,c,.015f);
        int count=water?13:5;
        Color flower=C(Bloom[id]);
        for(int f=0;f<count;f++){
            var d=Rad(a+f*(water?2.4f:1.25664f));
            float t=water?f/13f:Rand()*.23f;
            var b=q+stem*up;
            var len=(d*(1-.63f*t)+up*(.32f+1.06f*t))*size*(water?.167f:.078f);
            Lance(b,len,Vector3.Cross(up,d)*size*(water?.051f:.036f),Color.Lerp(flower,C(0xfffbde),t),-.011f,stem,water?-3:1);
        }
        Lance(q+stem*up,up*(.04f*size),Rad(a)*.029f*size,C(0xffb546),0,stem,water?-3:1);
    }
    // Ground accents share the existing streamed mesh, wind and foot contact.
    // Each plant stays rooted at the same terrain hit as the surrounding turf.
    void IslandSprig(Vector3 q,int id,float size,float angle,Color leaf){
        var up=Vector3.up;
        var d=Rad(angle);
        var side=Vector3.Cross(up,d);
        if(id==1){
            // A pair of awned heads bending downwind on slender straw.
            for(int j=0;j<2;j++){
                float h=size*(j==0?.56f:.415f);
                var stem=(up+new Vector3(.22f,0,.13f)+d*(j==0?.13f:-.26f))*h;
                Lance(q,stem,side*.009f,C(0xd69935),0);
                var ear=(up+stem.normalized+Vector3.right*.61f).normalized;
                for(int k=0;k<7;k++){
                    float t=k*.025f*size;
                    var spike=ear*(.097f-k*.006f)+side*(k%2==0?.036f:-.036f);
                    Lance(q+stem+ear*t,spike*size,Vector3.Cross(up,side)*.021f*size,
                        Color.Lerp(C(0xe59428),C(0xffed96),k/6f),.007f,h+ear.y*t);
                }
            }
            return;
        }
        if(id==2 || id==4){
            // Wide waxy leaves below red heliconia, narrow fans on the
            // dry forest floor. The small comb of bracts catches the sun.
            for(int k=0;k<6;k++){
                var ray=Rad(angle+k*2.4f);
                float width=id==2?.127f:.038f;
                Lance(q,(ray*.39f+up*(.21f+.045f*k))*size,Vector3.Cross(up,ray)*width*size,
                    Color.Lerp(leaf,C(id==2?0x26af8e:0xee6821),.67f),.14f*size);
            }
            var stem=up*size*(id==2?.63f:.36f);
            Lance(q,stem,side*.012f,leaf,0);
            for(int k=0;k<5;k++){
                var ray=Rad(angle+3.05f*k);
                Lance(q+stem+up*(k*.048f*size),(ray*(.167f-.02f*k)+up*.128f)*size,
                    Vector3.Cross(up,ray)*.055f*size,Color.Lerp(C(id==2?0xfa272d:0xe86119),C(0xffcb44),k*.2f),
                    -.02f,stem.y+k*.048f*size);
            }
            return;
        }
        if(id==5){
            float h=size*.52f;
            var stem=(up+d*.23f)*h;
            Lance(q,stem,side*.012f,leaf,0);
            // A drooping, six-pointed lantern with a cold luminous centre.
            for(int k=0;k<6;k++){
                var ray=Rad(angle+k*1.0472f);
                Lance(q+stem,(ray*.11f+up*.101f)*size,Vector3.Cross(up,ray)*size*.037f,
                    C(k%2==0?0x5ff7ff:0xc6a7ff),-.024f,h,1.13f);
            }
            Lance(q+stem,up*.153f*size,side*.04f,C(0xc0fffa),0,h,1.13f);
            return;
        }
        if(id==6){
            for(int k=0;k<8;k++){
                var ray=Rad(angle+k*2.4f);
                Lance(q,(ray*.41f+up*(.11f+.035f*k))*size,Vector3.Cross(up,ray)*.087f*size,
                    Color.Lerp(C(0x127278),C(0x7be1a1),k*.115f),.09f*size);
            }
        }
        Rosette(q,id,size,leaf,false);
    }
    void Frond(Vector3 q,float size,float angle,Color c){
        var d=Rad(angle);var side=Vector3.Cross(Vector3.up,d);
        Vector3 At(float u)=>q+size*(d*u+Vector3.up*(u*(1.43f-.95f*u)));
        int prev=-1;
        for(int j=-1;j<=8;j++){
            float t=j<0?0:j==8?1:.21f+.093f*j;
            var node=At(t);
            float w=.012f*size*(1-.79f*t);
            int start=p.Count;
            var n=(Vector3.up-d*(1.43f-1.9f*t)).normalized;
            LeafPoint(node-side*w,n,c*.83f,0,t,node.y-q.y,1);
            LeafPoint(node+side*w,n,c,1,t,node.y-q.y,1);
            if(prev>=0){Face(prev,prev+1,start,false);Face(start,prev+1,start+1,false);}
            prev=start;
            if(j<0 || j==8)continue;
            float f=size*(1-.66f*t*t);
            for(int k=-1;k<=1;k+=2){
                Lance(node,(d*.102f+side*(.17f*k)+Vector3.up*.044f)*f,d*(.038f*f),c*(.71f+.38f*t),.024f*f,node.y-q.y);
            }
        }
    }
    void Understory(RaycastHit hit,int id,float wear){
        var n=hit.normal;
        var p=hit.point;
        float phase=p.x*1.68f+p.z*2.4f;
        if(id==4){
            // Keep a low fringe on the shoulder of a path. The fronds have a
            // common pinned base, arched stems and individual pairs of pinnae.
            if(wear>.62f)return;
            float scale=(.69f+.22f*Mathf.Sin(phase*3.1f))*(1-wear*.76f);
            var c=Color.Lerp(C(0x527638),C(0x8cb743),.54f+.38f*Mathf.Sin(phase));
            for(int j=0;j<7;j++){
                float size=scale*(.88f+.22f*Mathf.Cos(phase+j*1.7f));
                Frond(p-n*.018f,size,phase+j*2.4f,c*(.85f+.06f*j));
            }
        }else{
            var d=Vector3.ProjectOnPlane(Rad(phase),n).normalized;
            var c=Color.Lerp(C(0x916138),C(0xeabe68),.5f+.5f*Mathf.Cos(phase));
            float size=.17f+.062f*Mathf.Sin(phase*2.3f);
            Lance(p+n*.007f-d*(size*.45f),d*size+n*.009f,
                  Vector3.Cross(n,d)*(size*.27f),c,.014f,0,-1);
        }
    }
    public bool Sow(Meadow world,int id,int x,int z,Mesh mesh,Dictionary<MeshCollider,bool> onField,List<Vector3> sites,int slice){
        if(slice==0){
            p.Clear();normals.Clear();colors.Clear();grain.Clear();uv.Clear();ids.Clear();
            state=unchecked((uint)(91627+x*918731+z*39619+id*157));
        }
        bool cove=id==HiddenCove.Index;
        var land=cove?null:world.chart.islands[id];
        var center=cove?HiddenCove.Center:land.P;
        var paths=world.trees.paths;
        var trail=paths.Route(id);
        float Floor(Vector3 at)=>cove?HiddenCove.Floor(at):land.Floor(at);
        Vector3 up=Vector3.up;
        bool Trace(Vector3 at,out RaycastHit hit){
            if(!Physics.Raycast(at+up*1.5f,Vector3.down,out hit,7,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore))return false;
            if(hit.normal.y<.74f || !(hit.collider is MeshCollider mc))return false;
            if(!onField.TryGetValue(mc,out var canPlant)){
                canPlant=mc.sharedMesh.name.StartsWith("Field",System.StringComparison.Ordinal) || mc.name==HiddenCove.Name;
                onField.Add(mc,canPlant);
            }
            return canPlant;
        }
        // The same permutation and random stream run to completion however
        // many frames we spread a tile across. Slice boundaries do not reseed.
        const int clumpSlices=11,clumps=132/clumpSlices,rows=22;
        for(int k=slice*clumps;k<Mathf.Min(132,(slice+1)*clumps) && ids.Count<23500;k++){
            int cell=k*53%132;
            var q=new Vector3(x+(cell%12+Rand())*(10f/12),0,z+(cell/12+Rand())*(10f/11));
            var local=q-center;
            if(cove && !HiddenCove.Above(q))continue;
            float drift=Mathf.PerlinNoise(83+q.x*.18f,46+q.z*.18f);
            float cluster=Mathf.PerlinNoise(75+q.x*.52f,35+q.z*.52f);
            if(drift*.69f+cluster*.31f<.385f+.154f*Rand())continue;
            if(trail.Wear(q)>.57f)continue;
            bool path=(!cove && paths.LowCover(id,q)) || trail.Contains(q,1);
            if(path && Rand()>.47f)continue;
            if(id==4 && new Vector2(local.x,local.z+9.78f).sqrMagnitude<12.8f)continue;
            if(id==3 && Mathf.Abs(local.x)<1.34f && local.z< -20 && local.z> -25)continue;
            var lake=world.pools.At(q);
            q.y=lake!=null?lake.level:Floor(q);
            if(q.y< -90 || !Trace(q,out var hit))continue;
            q.y=hit.point.y;
            float a=Rand()*6.283f;
            if(lake!=null && q.y<lake.level-.02f){
                if(lake.Radius(q.x,q.z)<(id==5?.24f:.59f)||Rand()>(id==5?.36f:.57f))continue;
                q.y=lake.level+.017f;
                if(id==3 || id==1){
                    for(int j=0;j<5;j++){
                        var d=Rad(a+j*2.4f);
                        Lance(q+d*Rand()*.5f,d*.12f,Vector3.Cross(up,d)*.04f,C(Bloom[id]),.014f,0,-3);
                    }
                }else{
                    LilyPad(q,.19f+.18f*Rand(),C(id==5?0x467d83:0x73a74a),a,true);
                    if(Rand()<.48f)Rosette(q,id,.72f+Rand()*.71f,C(Green[id]),true);
                }
                continue;
            }
            var color=Color.Lerp(C(Green[id]),C(id==1?0xf59c24:0x346444),Rand()*.46f)*(.83f+.38f*Rand());
            float size=Mathf.Lerp(.22f,1.26f,Mathf.Clamp01((drift-.23f)*1.87f))*(.59f+.58f*Rand());
            if(path)size*=.57f;
            q.y-=.027f;
            if(!cove && OpenCountry.Glade(land,q)>.45f){
                float density=id==1?.37f:id==3?.394f:id==5?.48f:.54f;
                if(!path && cluster>density && Rand()<(id==0?.55f:.82f))
                    IslandSprig(q,id,.84f+Rand()*.69f,a,color);
                continue;
            }
            if(!path && (id==2 || id==4 || cove) && cluster>.52f && drift>.47f){
                IslandSprig(q,id,.7f+size*.53f,a,color);
                continue;
            }
            bool fern=(id==2||id==4||id==0)&&Rand()<(id==4?.18f:.085f);
            if(fern){
                for(int j=0;j<4;j++)Frond(q,size*(.71f+Rand()*.52f),a+j*1.571f,color);
            }else{
                for(int j=0;j<13;j++){
                    var d=Rad(a+j*2.4f);var side=Vector3.Cross(up,d);
                    var stem=q+d*size*Rand()*.23f;
                    stem.y-=Vector3.Dot(stem-q,hit.normal)/hit.normal.y;
                    float f=size*(.54f+.67f*Rand());
                    float broad=id==2?.092f:id==0?.048f:.026f;
                    Lance(stem,(d*(.1f+.24f*Rand())+up*(id==5?.62f:.22f+Rand()*.22f))*f,
                        side*f*broad,color*(.8f+.35f*Rand()),.094f*f);
                }
                if(cluster>.49f && Rand()<.41f && size>.48f)Rosette(q,id,size*1.44f,color,false);
            }
        }
        // Fine ground cover shares the existing rolling tiles. Use a separate
        // seed so neither a new pebble nor a failed ray relocates the ferns.
        int row=slice-clumpSlices;
        if(row<0)return false;
        if(row==0)state=unchecked((uint)(75217+x*31249+z*176629+id*3011));
        // Seven full fronds need up to 3,066 indices. Leave space for a whole
        // rosette so a tile never cuts the last one in half.
        if(sites!=null){
            for(int i=row;i<sites.Count && ids.Count<46600;i+=rows)
                if(OpenCountry.Glade(land,sites[i])<.47f && Trace(sites[i],out var hit))Understory(hit,id,trail.Wear(hit.point));
        }
        for(int k=row*rows;k<(row+1)*rows && ids.Count<49950;k++){
            // A modular permutation distributes a full tile's budget evenly.
            int j=(k*167)%484;
            var q=new Vector3(x+(j%22+Rand())*(10f/22),0,z+(j/22+Rand())*(10f/22));
            q.y=Floor(q);
            if(q.y< -90 || (cove && !HiddenCove.Above(q)))continue;
            float tuft=Mathf.PerlinNoise(28+q.x*.94f,17+q.z*.94f);
            float wear=trail.Wear(q);
            float roll=Rand();
            float field=cove?0:OpenCountry.Glade(land,q);
            if(field>.42f && wear<.65f){
                if(!Trace(q,out var turf))continue;
                var water=world.pools.At(q);
                if(water!=null && turf.point.y<water.level+.04f)continue;
                Sward(turf.point,turf.normal,id,tuft,wear,field);
                continue;
            }
            bool loose=roll<.13f+.26f*wear;
            if(!loose && tuft+.26f*Rand()<.43f+.41f*wear)continue;
            if(!Trace(q,out var hit))continue;
            var lake=world.pools.At(q);
            if(lake!=null && hit.point.y<lake.level+.014f)continue;
            if(loose)Debris(hit.point,hit.normal,id,wear);
            else Tuft(hit.point,hit.normal,id,tuft,wear);
        }
        if(row<rows-1 && ids.Count<49950)return false;
        mesh.Clear();
        if(p.Count==0)return true;
        mesh.SetVertices(p);mesh.SetNormals(normals);mesh.SetColors(colors);mesh.SetUVs(0,uv);mesh.SetUVs(1,grain);
        mesh.SetTriangles(ids,0);
        var bounds=mesh.bounds;bounds.Expand(2.3f);mesh.bounds=bounds;
        return true;
    }

    static readonly int[] Fallen={0xb99c46,0xea9d27,0x9c8031,0xe59c99,0xb65325,0x8f928a,0xc89743};
    void Debris(Vector3 q,Vector3 n,int id,float wear){
        var dir=Vector3.ProjectOnPlane(Rad(Rand()*6.283f),n).normalized;
        var side=Vector3.Cross(n,dir);
        if(Rand()>.23f+.48f*wear){
            float size=.062f+.116f*Rand();
            var ochre=Color.Lerp(C(Fallen[id]),C(0x65462a),Rand()*.53f);
            // A folded midrib and raised tip catch the light as the leaf lifts.
            Lance(q+n*.006f,dir*size+n*(size*.076f),side*size*(.13f+.13f*Rand()),ochre,size*.068f,0,-1);
            return;
        }
        float radius=.014f+.048f*Rand()*Rand();
        var stone=Color.Lerp(C(0x817766),C(0xd3c6a8),Rand());
        int first=p.Count;
        LeafPoint(q+n*radius*.59f,n,stone,.5f,1,0,-2);
        for(int j=0;j<6;j++){
            float angle=1.047198f*j;
            var v=dir*(1.21f*Mathf.Cos(angle))+side*(.86f*Mathf.Sin(angle));
            LeafPoint(q+radius*(v*(.81f+.33f*Rand())-n*.055f),
                (v+n*.66f).normalized,stone*.51f,0,.2f,0,-2);
            Face(first,first+j+1,first+(j+1)%6+1,false);
        }
    }
    // Five vertices per blade leave room for a whole sward in a 16-bit tile.
    // All heights are measured from the tangent plane of the cooked soil.
    void Sward(Vector3 q,Vector3 normal,int id,float patch,float wear,float field){
        var up=Vector3.up;
        float turn=Rand()*6.283f;
        float dry=Mathf.Clamp01(.41f+.38f*Mathf.Sin(q.x*.103f+Mathf.Sin(q.z*.079f)*1.37f)+.24f*patch);
        Color color=Color.Lerp(C(0x258858),C(0x93cc55),dry);
        if(id==1)color=Color.Lerp(C(0xc26c1a),C(0xf2ce53),dry);
        if(id==3){
            float row=Mathf.Sin(q.z*.24f+q.x*.11f+1.39f*Mathf.Sin(q.x*.13f));
            color=Color.Lerp(C(0x83b791),C(0xf09ab4),Mathf.SmoothStep(0,1,(dry+.27f*row-.58f)*3.6f));
        }
        if(id==5)color=Color.Lerp(C(0x38498c),C(0x46bebd),dry);
        float height=(.24f+.26f*patch)*(.58f+.5f*field)*(.79f+.47f*Rand())*(1-.82f*wear);
        for(int j=0;j<11;j++){
            var d=Rad(turn+j*2.4f);
            var side=Vector3.Cross(up,d);
            var foot=q+d*(.26f*Rand());
            foot.y-=Vector3.Dot(foot-q,normal)/normal.y+.019f;
            float h=height*(.58f+.65f*Rand());
            var broad=side*(.015f+.026f*Rand());
            var reach=(d*(.23f+.45f*Rand())+new Vector3(.19f,0,.08f))*h;
            var bend=foot+up*(h*.61f)+reach*.31f;
            var tip=foot+up*h+reach;
            var n=(up+d*.67f).normalized;
            Color c=color*(.81f+.26f*Rand());
            Color top=Color.Lerp(c,C(id==5?0x92edff:id==3?0xffdee5:id==1?0xffe68e:0xddf8ae),.27f+Rand()*.31f);
            int i=p.Count;
            const float flex=1.27f;
            LeafPoint(foot-broad,n,c*.54f,0,0,0,flex);
            LeafPoint(foot+broad,n,c*.61f,1,0,0,flex);
            LeafPoint(bend-broad*.65f,n,c,0,.61f,h*.61f,flex);
            LeafPoint(bend+broad*.65f,n,c*1.06f,1,.61f,h*.61f,flex);
            LeafPoint(tip,n,top,.5f,1,h,flex);
            Face(i,i+1,i+2,false);Face(i+2,i+1,i+3,false);Face(i+2,i+3,i+4,false);
        }
    }
    void Tuft(Vector3 q,Vector3 normal,int id,float patch,float wear){
        float vigor=Mathf.Clamp01((patch-.28f)*1.83f);
        float height=(.063f+.19f*vigor)*(.74f+Rand()*.73f)*(1-.75f*wear);
        var green=Color.Lerp(C(0x4d7839),C(Green[id]),.29f+.67f*Rand())*(.88f+.33f*Rand());
        float turn=Rand()*6.28f;
        int blades=5+(int)(5*vigor);
        var up=Vector3.up;
        for(int j=0;j<blades;j++){
            var d=Rad(turn+j*2.4f);
            var side=Vector3.Cross(up,d);
            var foot=q+d*(Rand()*.132f);
            foot.y-=Vector3.Dot(foot-q,normal)/normal.y+.012f;
            float scale=height*(.57f+.66f*Rand());
            float lean=.21f+.82f*Rand();
            var reach=d*scale*lean;
            var wide=side*(.0028f+scale*(.016f+Rand()*.032f));
            var color=green*(.77f+.41f*Rand());
            int i=p.Count;
            for(int row=0;row<3;row++){
                float t=row/3f;
                var centre=foot+up*scale*t*(1.31f-.55f*lean*t*t)+reach*t*t;
                var n=(up*(.71f+t)-d*(1-t)).normalized;
                var width=wide*(1-t*t);
                var tint=color*(.67f+.65f*t);
                LeafPoint(centre-width,n-side*.37f,tint,0,t,scale*t*t,1);
                LeafPoint(centre+width,n+side*.37f,tint*1.09f,1,t,scale*t*t,1);
                if(row==0)continue;
                int a=i+row*2;
                Face(a-2,a-1,a,false);Face(a,a-1,a+1,false);
            }
            var tip=foot+up*scale*(1.31f-.55f*lean)+reach;
            LeafPoint(tip,up,Color.Lerp(color,C(0xe3d788),.31f),.5f,1,scale,1);
            Face(i+4,i+5,i+6,false);
        }
    }
}
