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
    readonly System.Collections.Generic.Dictionary<MeshCollider,bool> onField=
        new System.Collections.Generic.Dictionary<MeshCollider,bool>();
    sealed class Tile {
        public Mesh mesh;
        public MeshRenderer view;
        public int id=-1,x,z;
    }
    int island=-1,cx,cz;
    bool pending;
    public WildGarden(Meadow m){
        world=m;
        material=new Material(Resources.Load<Shader>("Wilding"));
        for(int k=0;k<tiles.Length;k++){
            var g=new GameObject("Woodland verge");
            var mesh=new Mesh{name="Ground flora"};
            mesh.indexFormat=IndexFormat.UInt32;mesh.MarkDynamic();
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
            visible+=(int)t.mesh.GetIndexCount(0)/3;
        }
        if(visible>425000)throw new System.InvalidOperationException("Understory triangle budget exceeded");
    }
#endif
    static int Wrap(int i)=>(i%Span+Span)%Span;
    public void Tick(Vector3 p,int id){
        if(id<0||p.y-world.chart.islands[id].y>13){
            if(island!=-1)foreach(var t in tiles)t.view.enabled=false;
            island=-1;
            return;
        }
        int x=Mathf.FloorToInt(p.x/Width),z=Mathf.FloorToInt(p.z/Width);
        bool landing=island!=id||Mathf.Abs(cx-x)>1||Mathf.Abs(cz-z)>1;
        if(!pending && !landing && cx==x && cz==z)return;
        cx=x;cz=z;island=id;pending=false;
        int budget=landing?5:2;
#if UNITY_EDITOR
        if(!Application.isPlaying)budget=tiles.Length;
#endif
        // Fill the inner ring first. Only the outermost row changes on a walk.
        for(int r=0;r<=2;r++)
        for(int i=x-r;i<=x+r;i++)
        for(int j=z-r;j<=z+r;j++){
            if(Mathf.Max(Mathf.Abs(i-x),Mathf.Abs(j-z))!=r)continue;
            var t=tiles[Wrap(i)*Span+Wrap(j)];
            if(t.id!=id||t.x!=i||t.z!=j){
                if(budget<=0){pending=true;t.view.enabled=false;continue;}
                budget--;
                t.id=id;t.x=i;t.z=j;
                brush.Sow(world,id,i*Width,j*Width,t.mesh,onField);
            }
            t.view.enabled=t.mesh.vertexCount!=0;
        }
    }
}

internal sealed partial class ForestMesh {
    static readonly int[] Green={0x7da840,0xdbac49,0x5aaa51,0xa29a77,0x94b949,0x7396a4};
    static readonly int[] Bloom={0xfff5d2,0xffed9c,0xffbd6f,0xffc8db,0xffac6a,0xc0edff};
    // Independent patch seeds keep plants in the same place after returning.
    uint state;
    float Rand(){
        state=state*1664525u+1013904223u;
        return (state>>8)*(1f/16777216f);
    }
    void LeafPoint(Vector3 q,Vector3 n,Color c,float x,float y,float height,float flex){
        int k=Point(q,n,c,0);
        uv[k]=new Vector2(x,y);
        grain[k]=new Vector2(height,flex);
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
            Lance(b,len,Vector3.Cross(up,d)*size*(water?.051f:.036f),Color.Lerp(flower,C(0xfffbde),t),-.011f,stem,water?.23f:1);
        }
        Lance(q+stem*up,up*(.04f*size),Rad(a)*.029f*size,C(0xffb546),0,stem,water?.23f:1);
    }
    void Frond(Vector3 q,float size,float angle,Color c){
        var d=Rad(angle);var side=Vector3.Cross(Vector3.up,d);
        Vector3 At(float u)=>q+size*(d*u+Vector3.up*(u*(1.43f-.95f*u)));
        Lance(q,At(1)-q,side*.016f*size,c,.236f*size);
        for(int j=0;j<8;j++){
            float t=.21f+.093f*j;
            var node=At(t);
            float f=size*(1-.66f*t*t);
            for(int k=-1;k<=1;k+=2){
                var b=node+d*(k*.009f);
                Lance(b,(d*.102f+side*(.17f*k)+Vector3.up*.044f)*f,d*(.038f*f),c*(.71f+.38f*t),.024f*f,b.y-q.y);
            }
        }
    }
    public void Sow(Meadow world,int id,int x,int z,Mesh mesh,System.Collections.Generic.Dictionary<MeshCollider,bool> onField){
        p.Clear();normals.Clear();colors.Clear();grain.Clear();uv.Clear();ids.Clear();
        state=unchecked((uint)(91627+x*918731+z*39619+id*157));
        var land=world.chart.islands[id];
        Vector3 up=Vector3.up;
        for(int k=0;k<132;k++){
            var q=new Vector3(x+(k%12+Rand())*(10f/12),0,z+(k/12+Rand())*(10f/11));
            var local=q-land.P;
            if(local.x*local.x+local.z*local.z>(land.s-1)*(land.s-1))continue;
            float drift=Mathf.PerlinNoise(83+q.x*.18f,46+q.z*.18f);
            float cluster=Mathf.PerlinNoise(75+q.x*.52f,35+q.z*.52f);
            if(drift*.69f+cluster*.31f<.385f+.154f*Rand())continue;
            var paths=world.trees.paths;
            var trail=paths.Route(id);
            if(trail.Contains(q,-.55f))continue;
            bool path=paths.LowCover(id,q) || trail.Contains(q,1);
            if(path && Rand()>.09f)continue;
            if(id==4 && new Vector2(local.x,local.z+9.78f).sqrMagnitude<12.8f)continue;
            if(id==3 && Mathf.Abs(local.x)<1.34f && local.z< -20 && local.z> -25)continue;
            var lake=world.pools.At(q);
            q.y=lake!=null?lake.level:land.Floor(q);
            if(!Physics.Raycast(q+up*1.5f,Vector3.down,out var hit,7,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore))continue;
            if(hit.normal.y<.78f || !(hit.collider is MeshCollider mc))continue;
            if(!onField.TryGetValue(mc,out var canPlant)){
                canPlant=mc.sharedMesh.name.StartsWith("Field",System.StringComparison.Ordinal);
                onField.Add(mc,canPlant);
            }
            if(!canPlant)continue;
            q.y=hit.point.y;
            float a=Rand()*6.283f;
            if(lake!=null && q.y<lake.level-.02f){
                if(lake.Radius(q.x,q.z)<(id==5?.24f:.59f)||Rand()>(id==5?.36f:.57f))continue;
                q.y=lake.level+.017f;
                if(id==3 || id==1){
                    for(int j=0;j<5;j++){
                        var d=Rad(a+j*2.4f);
                        Lance(q+d*Rand()*.5f,d*.12f,Vector3.Cross(up,d)*.04f,C(Bloom[id]),.014f,0,0);
                    }
                }else{
                    for(int j=0;j<4;j++){
                        var d=Rad(a+j*2.4f);
                        Lance(q+d*.107f,d*(.21f+Rand()*.18f),Vector3.Cross(up,d)*.13f,C(id==5?0x467d83:0x73a74a),.023f,0,0);
                    }
                    if(Rand()<.48f)Rosette(q,id,.72f+Rand()*.71f,C(Green[id]),true);
                }
                continue;
            }
            var color=Color.Lerp(C(Green[id]),C(id==1?0xf59c24:0x346444),Rand()*.46f)*(.83f+.38f*Rand());
            float size=Mathf.Lerp(.22f,1.26f,Mathf.Clamp01((drift-.23f)*1.87f))*(.59f+.58f*Rand());
            if(path)size*=.46f;
            q.y-=.027f;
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
        mesh.Clear(false);
        if(p.Count==0)return;
        mesh.SetVertices(p);mesh.SetNormals(normals);mesh.SetColors(colors);mesh.SetUVs(0,uv);mesh.SetUVs(1,grain);
        mesh.SetTriangles(ids,0);
        var bounds=mesh.bounds;bounds.Expand(1.1f);mesh.bounds=bounds;
    }
}
