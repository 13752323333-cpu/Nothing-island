using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Rendering;

// One instanced bark material, three meshes per family. All shape choices
// are baked offline. Switching detail levels never generates a tree.
internal sealed class OldElder {
    const string Dir="OldElder/";
    readonly Mesh[,] trees;
    readonly Vector3[][] hulls;
    readonly int[][] faces;
    readonly Texture2D terrain;
    internal readonly Texture2D rootContact;
    readonly Dictionary<Place,Profile> profiles=new Dictionary<Place,Profile>();
    readonly MaterialPropertyBlock props=new MaterialPropertyBlock();
    static readonly int Form=Shader.PropertyToID("_Form"), Seed=Shader.PropertyToID("_Seed");
    public readonly Material bark,ground;
    public readonly Place reference;
    readonly Material[] surfaces=new Material[6];
    public static int Kind(string name){
        if(name.StartsWith("Grass"))return 14;
        switch(name){
            case "Banks":case "Stone":return 15;
            case "Sedge":case "Pads":return 16;
            case "Fern":return 19;
            case "RootSpan":return 17;
            case "Mistcap":case "Honeycap":return 18;
            default:return -1;
        }
    }
    // Share three rosettes across all individual ferns on the island.
    // Encode flex along the stem rather than using height — the tips droop.
    readonly Mesh[] ferns={Fern(0),Fern(1),Fern(2)};
    public Mesh Fronds(Place place)=>ferns[Mathf.Abs(Mathf.RoundToInt(31*place.x+place.z*13))%ferns.Length];
    static Mesh Fern(int seed){
        var v=new List<Vector3>();
        var tint=new List<Color32>();
        var flex=new List<Vector2>();
        var leaf=new List<Vector2>();
        var f=new List<int>();
        var rng=new System.Random(112+seed);
        float R()=>(float)rng.NextDouble();
        int Point(Vector3 p,float t,float value,float u=.5f,float vLeaf=0){
            int idx=v.Count;v.Add(p);
            leaf.Add(new Vector2(u,vLeaf));
            tint.Add(new Color(value*.51f,value,value*.276f));
            flex.Add(new Vector2(Mathf.SmoothStep(0,1,t),.34f));
            return idx;
        }
        void Tri(int a,int b,int c){f.Add(a);f.Add(b);f.Add(c);}
        int count=8+seed;
        for(int j=0;j<count;j++){
            float a=2.39996f*j+R()*.31f;
            var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            var side=Vector3.Cross(dir,Vector3.up);
            float taller=(float)j/count;
            float reach=.72f-.41f*taller+.21f*R();
            float height=.17f+.43f*taller+.21f*R();
            float bend=(R()-.5f)*.25f;
            float hue=.56f+.21f*R();
            Vector3 Stem(float t)=>dir*(reach*t)+side*(bend*t*t)
                +Vector3.up*(-.028f+height*t+.251f*Mathf.Sin(t*2.9f));
            float Light(float t)=>hue*(.41f+.79f*t);
            for(int i=0;i<=13;i++){
                float t=i/13f,w=.009f*(1-.81f*t);
                var p=Stem(t);
                int k=Point(p-side*w,t,Light(t));
                Point(p+side*w,t,Light(t)*1.11f);
                if(i>0){Tri(k-2,k-1,k);Tri(k,k-1,k+1);}
                if(i<3||i==13)continue;
                for(int sign=-1;sign<=1;sign+=2){
                    float s=t+sign*.011f;
                    float len=(.049f+.139f*Mathf.Sin(Mathf.PI*Mathf.Pow(s,.68f)))*(1.03f-.27f*taller);
                    Vector3 root=Stem(s);
                    Vector3 centre=Stem(s+.041f)+side*(sign*.51f*len);
                    Vector3 wing=dir*(.019f+.029f*len)*(1.1f-.51f*s);
                    float value=Light(t)*(.8f+.23f*R());
                    int first=Point(root,s,value*.82f);
                    Point(centre-wing,s+.041f,value*.86f,0,.51f);
                    Point(centre+Vector3.up*.012f,s+.041f,value*1.24f,.5f,.51f);
                    Point(centre+wing,s+.041f,value,1,.51f);
                    Point(Stem(s+.09f)+side*(sign*len)-Vector3.up*(.22f*len),s+.09f,value*1.28f,.5f,1);
                    Tri(first,first+1,first+2);Tri(first,first+2,first+3);
                    Tri(first+1,first+4,first+2);Tri(first+2,first+4,first+3);
                }
            }
        }
        var mesh=new Mesh{name="Lady fern "+seed};
        mesh.SetVertices(v);mesh.SetColors(tint);mesh.SetUVs(0,flex);mesh.SetUVs(1,leaf);mesh.SetTriangles(f,0);
        var bounds=mesh.bounds;bounds.Expand(1.1f);mesh.bounds=bounds;
        mesh.UploadMeshData(true);
        return mesh;
    }

    public Material Surface(int kind)=>surfaces[kind-14];
    struct Profile {
        public int family;
        public Vector4 form,seed;
    }
    public bool Owns(Place a)=>profiles.ContainsKey(a);
    readonly IslandRelief grove;
    public OldElder(Chart chart,Material field,IslandPools pools){
        ground=new Material(field){name="Grove | fern floor"};
        ground.EnableKeyword("GROVE_STUDY");
        bark=new Material(Resources.Load<Material>(Dir+"Trunk")){name="Grove | bark and understory",enableInstancing=true};
        Texture2D Texture(string key)=>Resources.Load<Texture2D>(Dir+key);
        bark.SetTexture("_BarkColor",Texture("BarkColor"));
        bark.SetTexture("_BarkNormal",Texture("BarkNormal"));
        bark.SetTexture("_BarkMask",Texture("BarkMask"));
        bark.SetTexture("_Canopy",Texture("Canopy"));
        var sprigs=Texture("Sprigs");
        if(!sprigs)throw new InvalidDataException("Missing OldElder/Sprigs");
        bark.SetTexture("_Sprigs",sprigs);
        ground.SetTexture("_BarkMask",Texture("BarkMask"));
        ground.SetTexture("_Litter",Texture("Litter"));
        grove=chart.islands[0].relief;
        Shader.SetGlobalVector("_GroveSpread",grove.GroveSpread);
        var locations=new Dictionary<Vector2Int,Place>();
        foreach(var a in chart.props)if(a.isle==0&&a.n=="Elder")locations.Add(Key(a.x,a.z),a);
        var packed=Resources.Load<TextAsset>(Dir+"Grove");
        using(var zip=new GZipStream(new MemoryStream(packed.bytes),CompressionMode.Decompress))
        using(var r=new BinaryReader(new BufferedStream(zip,65536))){
            if(r.ReadUInt32()!=0x33565247)throw new InvalidDataException("Unexpected grove header");
            int count=r.ReadInt32(),n=r.ReadInt32(),heightSize=r.ReadInt32(),aoSize=r.ReadInt32();
            if(count!=9||heightSize!=1024||aoSize!=2048)throw new InvalidDataException("Invalid grove package");
            trees=new Mesh[count,3];hulls=new Vector3[count][];faces=new int[count][];
            using(var src=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>(Dir+"Elder").bytes))){
                if(src.ReadUInt32()!=0x32444c45)throw new InvalidDataException("Unexpected path elder header");
                trees[0,0]=ReadTree(src,0,0);
            }
            for(int j=0;j<count;j++)for(int k=j==0?1:0;k<3;k++)trees[j,k]=ReadTree(r,j,k);
            for(int i=0;i<n;i++){
                var local=grove.Warp(new Vector3(r.ReadSingle(),0,r.ReadSingle()));
                var position=Key(local.x,local.z);
                var record=new Profile{family=r.ReadInt32(),form=Vector(r),seed=Vector(r)};
                if(locations.TryGetValue(position,out var a)){
                    profiles.Add(a,record);
                    if(record.family==0)reference=a;
                }
            }
            if(profiles.Count!=locations.Count)Debug.LogWarning("New tree locations require a fresh Blender/grove.py bake.");
            terrain=Grid(r,heightSize,TextureFormat.RHalf,2);
            // The lake pass reshapes the original field at runtime. Update just
            // the affected texels before cooking the roots and their colliders.
            var heights=terrain.GetPixelData<ushort>(0);
            float pitch=160f/heightSize;
            // The grove's root shader and its cooked hulls read this same map.
            var relief=chart.islands[0].relief;
            if(relief!=null)for(int z=0;z<heightSize;z++)for(int x=0;x<heightSize;x++){
                float dy=relief.Rise((x+.5f)*pitch-80,(z+.5f)*pitch-80);
                if(dy==0)continue;
                int at=z*heightSize+x;
                heights[at]=Mathf.FloatToHalf(Mathf.HalfToFloat(heights[at])+dy);
            }
            foreach(var lake in pools.all){
                if(lake.isle!=0)continue;
                int cx=Mathf.FloorToInt(lake.x/pitch)+heightSize/2,cz=Mathf.FloorToInt(lake.z/pitch)+heightSize/2;
                int span=Mathf.CeilToInt(1.75f*Mathf.Max(lake.rx,lake.rz)/pitch)+1;
                for(int z=Mathf.Max(0,cz-span);z<=Mathf.Min(heightSize-1,cz+span);z++)
                for(int x=Mathf.Max(0,cx-span);x<=Mathf.Min(heightSize-1,cx+span);x++){
                    float px=(x+.5f)*pitch-80,pz=(z+.5f)*pitch-80;
                    int at=z*heightSize+x;
                    float floor=Mathf.HalfToFloat(heights[at]);
                    heights[at]=Mathf.FloatToHalf(lake.Bed(px,pz,floor,lake.Radius(px,pz)));
                }
            }
            terrain.Apply(false,false);
            bark.SetTexture("_Terrain",terrain);
            rootContact=Grid(r,aoSize,TextureFormat.R8,1);
            ground.SetTexture("_RootContact",rootContact);
            ground.SetTexture("_BarkColor",Texture("BarkColor"));
            for(int k=0;k<surfaces.Length;k++){
                var surface=new Material(Resources.Load<Material>(Dir+"Flora")){name="Grove | surface "+(14+k),enableInstancing=true};
                surface.EnableKeyword("GROVE_STUDY");
                surface.SetFloat("_Kind",14+k);
                surface.SetTexture("_Litter",Texture("Litter"));
                surface.SetFloat("_Finish",k==1?2:0);
                surface.SetTexture("_BarkColor",Texture("BarkColor"));
                surface.SetTexture("_BarkMask",Texture("BarkMask"));
                surfaces[k]=surface;
            }
        }
    }
    static Vector4 Vector(BinaryReader r)=>new Vector4(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    static Vector2Int Key(float x,float z)=>new Vector2Int(Mathf.RoundToInt(x*100),Mathf.RoundToInt(z*100));
    static Texture2D Grid(BinaryReader r,int size,TextureFormat format,int bytes){
        var tex=new Texture2D(size,size,format,bytes==1,true){name=bytes==1?"Grove | root contact":"Grove | ground elevation",
            wrapMode=TextureWrapMode.Clamp,filterMode=bytes==1?FilterMode.Trilinear:FilterMode.Bilinear};
        tex.SetPixelData(r.ReadBytes(size*size*bytes),0);
        return tex;
    }
    // Distant crowns are seen in silhouette during flight. Pick actual outer
    // vertices and grow a fringe of clustered, cut-out sprays without adding
    // a renderer or a draw call. The collision mesh only uses the lower bole.
    static void FeatherDistantCrown(Mesh mesh,int family){
        var p=new List<Vector3>(mesh.vertices);
        var n=new List<Vector3>(mesh.normals);
        var uv=new List<Vector2>(mesh.uv);
        var chart=new List<Vector2>(mesh.uv2);
        var colors=new List<Color32>(mesh.colors32);
        var triangles=new List<int>(mesh.triangles);
        var rng=new System.Random(9038+family);
        int count=p.Count;
        for(int j=0;j<114;j++){
            int k=rng.Next(count);
            for(int t=0;t<count && (colors[k].a!=1||p[k].y<4);t++)k=(k+1)%count;
            if(colors[k].a!=1||p[k].y<4)continue;
            var dir=ForestMesh.Rad(j*2.39996f);
            float size=.72f+(float)rng.NextDouble()*.84f;
            var axis=(dir+Vector3.up*((float)rng.NextDouble()-.38f)).normalized;
            var side=Vector3.Cross(Vector3.up,dir);
            var normal=(Vector3.up*.81f+dir*.43f).normalized;
            int tile=j%4;
            var basePoint=p[k]-dir*(size*.21f);
            int first=p.Count;
            for(int a=0;a<4;a++){
                float across=(a%2)*2-1,t=a/2;
                p.Add(basePoint+(axis*t+side*(across*.61f))*size);
                n.Add(normal);colors.Add(colors[k]);
                uv.Add(new Vector2(2+.5f*(tile%2+a%2),.5f*(tile/2+1-t)));
                chart.Add(Vector2.zero);
            }
            triangles.Add(first);triangles.Add(first+2);triangles.Add(first+1);
            triangles.Add(first+2);triangles.Add(first+3);triangles.Add(first+1);
        }
        mesh.Clear(false);
        mesh.SetVertices(p);mesh.SetNormals(n);mesh.SetColors(colors);
        mesh.SetUVs(0,uv);mesh.SetUVs(1,chart);mesh.SetTriangles(triangles,0);
    }
    Mesh ReadTree(BinaryReader r,int family,int lod){
        int n=r.ReadInt32(),m=r.ReadInt32();
        if(family==0&&lod==0)r.ReadInt32(); // legacy footprint dimension
        if(n<=0||n>=65536||m<=0||m>45000||m%3!=0)throw new InvalidDataException("Invalid elder mesh or triangle budget");
        var mesh=new Mesh{name="Grove elder "+family+" L"+lod};
        mesh.SetVertexBufferParams(n,
            new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3,0),
            new VertexAttributeDescriptor(VertexAttribute.Normal,VertexAttributeFormat.Float32,3,0),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2,0),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1,VertexAttributeFormat.Float32,2,0),
            new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4,1));
        var raw=r.ReadBytes(n*44);
        var vertex=new byte[n*40];var tint=new byte[n*4];
        for(int i=0;i<n;i++){
            System.Buffer.BlockCopy(raw,i*44,vertex,i*40,40);
            System.Buffer.BlockCopy(raw,i*44+40,tint,i*4,4);
        }
        mesh.SetVertexBufferData(vertex,0,0,vertex.Length,0);
        mesh.SetVertexBufferData(tint,0,0,tint.Length,1);
        var idx=new ushort[m];
        System.Buffer.BlockCopy(r.ReadBytes(m*2),0,idx,0,m*2);
        mesh.SetIndices(idx,MeshTopology.Triangles,0,true);
        if(lod==(family==0?0:1)){
            // Compact the trunk, roots and supporting limbs. Ignore undergrowth
            // and overhanging leaves, which should never become invisible walls.
            var pos=mesh.vertices;var normals=mesh.normals;
            var keep=new List<Vector3>();var solid=new List<int>();var map=new int[n];
            int Map(int i){
                if(map[i]==0){keep.Add(pos[i]);map[i]=keep.Count;}
                return map[i]-1;
            }
            for(int k=0;k<m;k+=3){
                int a=idx[k],b=idx[k+1],c=idx[k+2];
                if(tint[4*a+3]!=0)continue;
                var normal=Vector3.Cross(pos[b]-pos[a],pos[c]-pos[a]);
                if(Vector3.Dot(normal,normals[a]+normals[b]+normals[c])<0){int tmp=b;b=c;c=tmp;}
                solid.Add(Map(a));solid.Add(Map(b));solid.Add(Map(c));
            }
            hulls[family]=keep.ToArray();faces[family]=solid.ToArray();
        }
        if(lod==2)FeatherDistantCrown(mesh,family);
        mesh.RecalculateTangents();
        // Include the animated tips, per-instance lean and terrain drape in culling.
        var bounds=mesh.bounds;bounds.Expand(new Vector3(5.4f,4.4f,5.4f));mesh.bounds=bounds;
        mesh.UploadMeshData(true);
        return mesh;
    }
    // The exported grass batch contains blades, narrow stems and separate
    // flower fans. Move a whole plant by its foot so the coast warp cannot
    // stretch a blade or detach its flower on a steep bank.
    public static Mesh SoftenGrass(Vector3[] points,Color32[] colors,int[] ids,
        Place land,MeshCollider field,IslandPools pools){
        var v=new List<Vector3>(points.Length*2);
        var col=new List<Color32>(points.Length*2);
        var flex=new List<Vector2>(points.Length*2);
        var uv=new List<Vector2>(points.Length*2);
        var faces=new List<int>(ids.Length*3);
        float length=0;
        void Point(Vector3 q,Color tint,float t,float u){
            v.Add(q);col.Add(tint);flex.Add(new Vector2(t*t,length));uv.Add(new Vector2(u,t));
        }
        void Tri(int a,int b,int c){faces.Add(a);faces.Add(b);faces.Add(c);}
        for(int k=0;k<ids.Length;k+=3){
            int i=ids[k];
            Vector3 a=points[i],b=points[ids[k+1]],tip=points[ids[k+2]];
            if(Mathf.Abs(a.y-b.y)>.0001f || Mathf.Abs(a.z-b.z)>.0001f || tip.y<=a.y)continue;
            bool flower=Mathf.Abs(a.x-b.x)<.05f;
            var foot=land.relief.Warp((a+b)*.5f);
            var ray=new Ray(land.P+foot+Vector3.up*8,Vector3.down);
            if(!field.Raycast(ray,out var hit,26) || hit.normal.y<.53f)continue;
            var lake=pools.At(hit.point);
            if(lake!=null && hit.point.y<lake.level-.05f)continue;
            foot=hit.point-land.P-Vector3.up*.026f;
            float theta=2.39996f*(k/3);
            var f=ForestMesh.Rad(theta);
            var side=Vector3.Cross(Vector3.up,f);
            length=(tip.y-a.y)*(flower?.93f:.86f);
            var right=side*(flower?.006f:.006f+.038f*length);
            Color hue=colors[i];
            int first=v.Count;
            for(int j=0;j<=3;j++){
                float t=j/3f;
                var q=foot+length*(Vector3.up*(t-(flower?0:.23f*t*t*t))+f*(flower?.08f:.52f)*t*t);
                float width=flower?1:j==0?.73f:j==1?1:j==2?.67f:0;
                Point(q-right*width,hue*(.42f+.72f*t),t,width==0?.5f:0);
                if(j==3 && !flower){
                    Tri(first+4,first+5,first+6);break;
                }
                Point(q+right*width,hue*(.51f+.77f*t),t,1);
                if(j==0)continue;
                int m=first+j*2;
                Tri(m-2,m-1,m);Tri(m,m-1,m+1);
            }
            if(!flower || k+3>=ids.Length)continue;
            var core=foot+length*(Vector3.up+f*.08f);
            Color bloom=colors[ids[k+3]];
            for(int j=0;j<5;j++){
                var axis=ForestMesh.Rad(theta+j*1.256637f);
                var span=Vector3.Cross(axis,Vector3.up)*.027f;
                var end=core+axis*.075f+Vector3.up*(.023f+axis.z*.018f);
                var mid=(core+end)*.5f+Vector3.up*.014f;
                int m=v.Count;
                Point(core,new Color(1,.65f,.16f),1,.5f);
                Point(mid-span,bloom,1,0);Point(mid+span,bloom*.89f,1,1);Point(end,bloom*1.21f,1,.5f);
                Tri(m,m+1,m+2);Tri(m+1,m+3,m+2);
            }
        }
        var mesh=new Mesh{indexFormat=v.Count>65534?IndexFormat.UInt32:IndexFormat.UInt16};
        mesh.SetVertices(v);mesh.SetColors(col);mesh.SetUVs(0,flex);mesh.SetUVs(1,uv);mesh.SetTriangles(faces,0);
        mesh.RecalculateNormals();
        var bounds=mesh.bounds;bounds.Expand(1.35f);mesh.bounds=bounds;
        mesh.UploadMeshData(true);return mesh;
    }
    // Same equations as GrovePosition in the vertex shader. Cook once at
    // scene load: no collider replacement on a distance or island change.
    public Mesh Solid(Place a){
        if(!profiles.TryGetValue(a,out var data))return null;
        Vector4 seed=data.seed,form=data.form;
        var pts=(Vector3[])hulls[data.family].Clone();
        var yaw=Quaternion.Euler(0,a.r,0);
        float Ramp(float x,float low,float high)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(low,high,x));
        if(seed.w>0)for(int i=0;i<pts.Length;i++){
            var q=pts[i];float h=q.y;
            float angle=Mathf.Atan2(q.z,q.x+.000001f);
            float radial=1+seed.z*Mathf.Sin(angle*3+seed.x)*(1-Ramp(h,.5f,2.45f));
            float lean=.97f*Ramp(h,1.27f,7.7f)+.216f*Mathf.Sin(h*1.45f+seed.x)*Ramp(h,.86f,3.4f);
            q.x=q.x*form.x*radial+form.z*lean;
            q.z=q.z*form.y*radial+form.w*lean;
            if(h<2.42f){
                var p=a.P+yaw*(q*a.s);
                var sample=grove.GrovePoint(p.x,p.z);
                float delta=terrain.GetPixelBilinear(sample.x/160+.5f,sample.y/160+.5f).r-a.y;
                q.y+=delta*(1-Ramp(h,.72f,2.42f))/a.h;
            }
            pts[i]=q;
        }
        return new Mesh{name="Grove solid",vertices=pts,triangles=faces[data.family]};
    }
    // Grove.bytes stores a combined shadow mask. Feather out the old root
    // print before the first upload, keeping neighbouring contacts intact.
    public void ClearRoots(Place tree){
        profiles.Remove(tree);
        int n=rootContact.width;
        var pixels=rootContact.GetPixelData<byte>(0);
        var sample=grove.GrovePoint(tree.x,tree.z);
        float cx=(.5f+sample.x/160)*n-.5f,cz=(.5f+sample.y/160)*n-.5f;
        float radius=Mathf.Min(5.1f,4.1f*tree.s)*n/160;
        int span=Mathf.CeilToInt(radius);
        for(int z=Mathf.Max(0,(int)cz-span);z<=Mathf.Min(n-1,(int)cz+span);z++)
        for(int x=Mathf.Max(0,(int)cx-span);x<=Mathf.Min(n-1,(int)cx+span);x++){
            float d=((x-cx)*(x-cx)+(z-cz)*(z-cz))/(radius*radius);
            if(d<1)pixels[z*n+x]=(byte)(pixels[z*n+x]*Mathf.SmoothStep(0,1,(d-.58f)/.42f));
        }
    }
    public void FinishBake(){
        rootContact.Apply(true,false);
        terrain.Apply(false,true);
        System.Array.Clear(hulls,0,hulls.Length);System.Array.Clear(faces,0,faces.Length);
    }
    public void Bind(Transform o,Place a,int level){
        var shape=profiles[a];
        var renderer=o.GetComponent<MeshRenderer>();
        o.GetComponent<MeshFilter>().sharedMesh=trees[shape.family,level];
        renderer.sharedMaterial=bark;
        props.SetVector(Form,shape.form);props.SetVector(Seed,shape.seed);
        renderer.SetPropertyBlock(props);
        renderer.receiveShadows=level<2;
        renderer.shadowCastingMode=level<2?ShadowCastingMode.TwoSided:ShadowCastingMode.Off;
    }
    public void Detail(Transform o,Place a,float distanceSq){
        var data=profiles[a];var mf=o.GetComponent<MeshFilter>();
        var high=trees[data.family,0];
        float r=Mathf.Clamp(13.6f*a.s,12,18)+(mf.sharedMesh==high?2.4f:0);
        var target=distanceSq<r*r?high:trees[data.family,1];
        if(mf.sharedMesh!=target)mf.sharedMesh=target;
        var renderer=o.GetComponent<MeshRenderer>();
        // Keep the baked contact layer at every distance. Avoid rendering a
        // second pass for branches beyond the active clearing.
        float range=renderer.shadowCastingMode==ShadowCastingMode.Off?23f:25f;
        var cast=distanceSq<range*range?ShadowCastingMode.TwoSided:ShadowCastingMode.Off;
        if(renderer.shadowCastingMode!=cast)renderer.shadowCastingMode=cast;
    }
#if UNITY_EDITOR
    internal bool Matches(Place p,Mesh mesh,int level){
        return profiles.TryGetValue(p,out var shape) && mesh==trees[shape.family,level];
    }
#endif
}
