using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Local-space meshes. Flexible tips extend past their structural cores.
// All instances of one species and silhouette share their render meshes.
internal sealed partial class ForestMesh {
    readonly List<Vector3> p=new List<Vector3>(),normals=new List<Vector3>();
    readonly List<Color32> colors=new List<Color32>();
    readonly List<Vector2> grain=new List<Vector2>();
    readonly List<Vector2> uv=new List<Vector2>();
    readonly List<int> ids=new List<int>(),hard=new List<int>();
    Dictionary<int,Vector3> crownCore;
    List<Vector3> leafBases;

    // UV2 keeps an entire broad leaf turning about one attachment. Reserve
    // this stream only for meshes that need it. UV1 remains the leaf atlas.
    void AttachLeaf(int first,Vector3 at){
        leafBases??=new List<Vector3>();
        while(leafBases.Count<first)leafBases.Add(default);
        var root=new Vector3(at.x,at.z,1);
        while(leafBases.Count<p.Count)leafBases.Add(root);
    }
    readonly System.Random rng;
    public enum Detail { World, Close, Distant }
    readonly Detail detail;
    public ForestMesh(int seed,Detail detail=Detail.World){
        rng=new System.Random(seed);this.detail=detail;
    }
    public float Range(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
    public static Vector3 Rad(float a)=>new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
    public static Color C(int hex)=>new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,255);
    int Point(Vector3 q,Vector3 n,Color tint,int type){
        int i=p.Count;p.Add(q);normals.Add(n);colors.Add(tint);grain.Add(Vector2.zero);uv.Add(new Vector2(type,0));return i;
    }
    void Face(int a,int b,int c,bool solid){
        ids.Add(a);ids.Add(b);ids.Add(c);
        if(solid){hard.Add(a);hard.Add(b);hard.Add(c);}
    }
    public void Tube(Vector3 a,Vector3 b,float r,float s,Color tint,int sides=9,int type=0,bool solid=true){
        float length=(b-a).magnitude;
        if(length<.00001f || (r==0 && s==0))return;
        Vector3 axis=(b-a)/length;
        Vector3 x=Vector3.Cross(axis,Mathf.Abs(axis.y)>.94f?Vector3.right:Vector3.up).normalized;
        Vector3 z=Vector3.Cross(axis,x);
        float radius=Mathf.Max(r,s);
        int original=sides;
        // Keep authored facets on polygonal fittings. Collision uses the
        // original ring samples, even on a finely turned column.
        if(sides>=7 && detail!=Detail.Distant){
            if(detail==Detail.Close && sides<24)sides*=2;
            else if(radius>=.16f && sides<16)sides*=2;
        }
        int start=p.Count;
        float taper=(r-s)/length;
        for(int i=0;i<sides;i++){
            float u=i*Mathf.PI*2/sides;
            Vector3 n=x*Mathf.Cos(u)+z*Mathf.Sin(u);
            float groove=type==0?1+.052f*Mathf.Cos(5*u+.47f):1;
            Vector3 slope=(n+axis*(taper*groove)).normalized;
            Point(a+n*(r*groove),slope,tint,type);Point(b+n*(s*groove),slope,tint,type);
        }
        for(int i=0;i<sides;i++){
            int k=start+i*2,l=start+(i+1)%sides*2;
            if(r!=0)Face(k,l,l+1,false);
            if(s!=0)Face(k,l+1,k+1,false);
        }
        bool split=detail!=Detail.Distant && (detail==Detail.Close || radius>=.032f);
        if(r!=0)Cap(start,2,sides,-axis,tint,type,true,split);
        if(s!=0)Cap(start+1,2,sides,axis,tint,type,false,split);
        if(!solid)return;
        Covered(start);
        int stride=2*(sides/original);
        for(int i=0;i<original;i++){
            int k=start+i*stride,l=start+(i+1)%original*stride;
            if(r!=0)Hull(k,l,l+1);
            if(s!=0)Hull(k,l+1,k+1);
            if(i==0 || i==original-1)continue;
            if(r!=0)Hull(start,l,k);
            if(s!=0)Hull(start+1,k+1,l+1);
        }
    }
    void Hull(int a,int b,int c){hard.Add(a);hard.Add(b);hard.Add(c);}
    void Cap(int first,int stride,int count,Vector3 axis,Color tint,int kind,bool flip,bool split){
        if(split){
            int rim=p.Count;
            for(int i=0;i<count;i++)Point(p[first+i*stride],axis,tint,kind);
            first=rim;stride=1;
        }
        for(int i=1;i<count-1;i++){
            int k=first+i*stride;
            if(flip)Face(first,k+stride,k,false);else Face(first,k,k+stride,false);
        }
    }
    // Millimetre-wide gold leaf can fall below Vector3.normalized's cutoff.
    static Vector3 FacetNormal(Vector3 a,Vector3 b){
        var v=Vector3.Cross(a,b);
        float m=v.sqrMagnitude;
        return m>1e-20f?v/Mathf.Sqrt(m):Vector3.up;
    }
    public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint,int type,bool solid=false){
        var n=FacetNormal(c-a,d-b);
        int i=Point(a,n,tint,type);Point(b,n,tint,type);Point(c,n,tint,type);Point(d,n,tint,type);
        Face(i,i+1,i+2,solid);Face(i,i+2,i+3,solid);
    }
    // Thin cloth is drawn two-sided. Give the camera and capsule the same
    // surface from both directions without doubling the visible geometry.
    internal void SailPanel(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint,int type){
        int i=p.Count;
        Quad(a,b,c,d,tint,type,true);
        Hull(i,i+2,i+1);Hull(i,i+3,i+2);
    }
    // Bind a stem, its blooms and its leaves to the same bending profile.
    // A negative tag selects the leaf shader. Zero remains untagged geometry.
    internal int VertexCount=>p.Count;
    internal void RootFrom(int start,Vector3 foot,float height){
        float inverse=1/Mathf.Max(.04f,height);
        for(int i=start;i<p.Count;i++){
            float t=Mathf.Clamp01((p[i].y-foot.y)*inverse);
            uv[i]=new Vector2(uv[i].x,(uv[i].y<0?-1:1)*(1+t*t));
        }
    }
    // Curved leaf with a raised midrib. UV0.y tags the leaf and its mobility.
    // Hanging leaves follow the vine, rooted ones keep their base fixed.
    internal void BankLeaf(Vector3 root,Vector3 length,Vector3 side,Color tint,int kind,bool rooted=false){
        var n=FacetNormal(length,side);
        if(n.y<0)n=-n;
        float width=side.magnitude;
        var curl=(Vector3.up*.52f+n*.24f)*width;
        int first=p.Count;
        void Node(Vector3 q,Vector3 normal,float u,float t,float tone){
            int k=Point(q,normal,tint*tone,kind);
            grain[k]=new Vector2(u,t);
            uv[k]=new Vector2(kind,-1-(rooted?t*t:1));
            if(kind==3 && width>.13f)AttachLeaf(first,root);
        }
        var axis=side.normalized;
        if(rooted){
            // A basal blade rises upright and opens out at its tip. Preserve
            // a narrow foot below the soil instead of a floating diamond.
            var flat=new Vector3(length.x,0,length.z);
            float arch=Mathf.Min(flat.magnitude*.41f,length.y*.37f);
            for(int row=0;row<3;row++){
                float t=row/3f;
                var mid=root+length*t+(Vector3.up*arch-flat*.36f)*(4*t*(1-t));
                var tangent=length+(Vector3.up*arch-flat*.36f)*(4-8*t);
                var face=FacetNormal(tangent,side);
                if(Vector3.Dot(face,n)<0)face=-face;
                var span=side*(row==0?.29f:row==1?.84f:.63f);
                Node(mid-span,(face-axis*.33f).normalized,0,t,.56f+.53f*t);
                Node(mid+span,(face+axis*.33f).normalized,1,t,.69f+.57f*t);
                if(row==0)continue;
                int k=first+row*2;
                Face(k-2,k-1,k,false);Face(k,k-1,k+1,false);
            }
            Node(root+length,(n+Vector3.up*.46f).normalized,.5f,1,1.23f);
            Face(first+4,first+5,first+6,false);
            return;
        }
        Node(root,n,.5f,0,.61f);
        // Small petals and narrow blades only need one folded cross section.
        if(width<.095f){
            var mid=root+length*.46f+curl;
            Node(mid-side,(n-axis*.41f).normalized,0,.46f,.82f);
            Node(mid+n*(width*.23f),n,.5f,.46f,1.05f);
            Node(mid+side,(n+axis*.41f).normalized,1,.46f,.92f);
            Node(root+length,n,.5f,1,1.22f);
            for(int j=0;j<2;j++){
                int k=first+1+j;
                Face(first,k,k+1,false);
                Face(k,first+4,k+1,false);
            }
            return;
        }
        for(int j=1;j<3;j++){
            float t=j/3f;
            var mid=root+length*t+curl*(4*t*(1-t));
            var facing=n+length.normalized*((t-.5f)*.64f);
            var span=side*(j==1?1:.78f);
            Node(mid-span,(facing-axis*.41f).normalized,0,t,.68f+.31f*t);
            Node(mid+n*(width*.23f),facing.normalized,.5f,t,.91f+.31f*t);
            Node(mid+span,(facing+axis*.41f).normalized,1,t,.80f+.27f*t);
        }
        Node(root+length,n,.5f,1,1.22f);
        RibFaces(first);
    }
    // Root, two three-point cross sections and one tip.
    void RibFaces(int first){
        for(int j=0;j<2;j++){
            int k=first+1+j;
            Face(first,k,k+1,false);
            Face(k,k+3,k+1,false);Face(k+1,k+3,k+4,false);
            Face(k+3,first+7,k+4,false);
        }
    }
    // A cupped lily with a single open sinus. Store radial coordinates for
    // the veins independently of the water shader's world-space motion.
    internal void LilyPad(Vector3 center,float radius,Color tint,float yaw,bool wild=false){
        const int sectors=16;
        var up=Vector3.up;
        int Add(Vector3 q,Vector3 n,float u,float r,float value){
            int k=Point(q,n,tint*value,9);
            if(wild){
                uv[k]=new Vector2(u,r);
                grain[k]=new Vector2(0,-4);
            }else grain[k]=new Vector2(u,r);
            return k;
        }
        for(int j=0;j<=sectors;j++){
            float u=(float)j/sectors;
            float angle=yaw+u*5.85f;
            var d=Rad(angle);
            float size=1+.06f*Mathf.Cos(3*angle)+.026f*Mathf.Sin(7*angle);
            float curl=.081f+.043f*Mathf.Cos(4*angle)+.023f*Mathf.Sin(6*angle);
            int k=Add(center,up,u,0,.69f);
            Add(center+radius*(d*.57f+up*.014f),up,u,.57f,.88f+.044f*Mathf.Sin(angle*3));
            Add(center+radius*(d*size+up*curl),(up-d*(curl*.87f)).normalized,u,1,1.05f);
            if(j==0)continue;
            Face(k,k+1,k-2,false);Face(k-2,k+1,k-1,false);Face(k-1,k+1,k+2,false);
        }
    }
    public void Box(Vector3 center,Vector3 size,Color tint,int type=0,bool solid=true){
        float width=Mathf.Min(size.x,Mathf.Min(size.y,size.z));
        if(detail!=Detail.Distant && width>=(detail==Detail.Close?.009f:.073f)){
            Chamfer(center,size*.5f,Mathf.Min(width*.14f,.036f),tint,type,solid);
            return;
        }
        for(int i=0;i<3;i++){
            var x=Vector3.zero;var y=Vector3.zero;var z=Vector3.zero;
            x[i]=size[i]*.5f;y[(i+1)%3]=size[(i+1)%3]*.5f;z[(i+2)%3]=size[(i+2)%3]*.5f;
            for(int j=-1;j<=1;j+=2){
                var a=center+x*j;Quad(a-y*j-z,a+y*j-z,a+y*j+z,a-y*j+z,tint,type,solid);
            }
        }
    }
    // Six flats, twelve narrow edges and eight mitres. Only the original
    // eight corners enter physics, so a board still has a flat walkable top.
    void Chamfer(Vector3 center,Vector3 half,float cut,Color color,int kind,bool solid){
        int start=p.Count;
        Vector3 Corner(int bits)=>center+new Vector3(
            (bits&1)==0?-half.x:half.x,(bits&2)==0?-half.y:half.y,(bits&4)==0?-half.z:half.z);
        Vector3 Inset(int bits,int axis){
            var v=Corner(bits);
            for(int i=0;i<3;i++)if(i!=axis)v[i]+=(bits&(1<<i))==0?cut:-cut;
            return v;
        }
        if(solid)for(int i=0;i<8;i++)Point(Corner(i),Vector3.up,color,kind);
        Color trim=Color.Lerp(color,new Color(1,.89f,.68f,color.a),.095f);
        for(int i=0;i<3;i++){
            int j=(i+1)%3,k=(i+2)%3;
            for(int side=0;side<2;side++){
                int a=side<<i,b=a|(1<<j),d=a|(1<<k),c=b|d;
                if(side==0){int tmp=b;b=d;d=tmp;}
                Quad(Inset(a,i),Inset(b,i),Inset(c,i),Inset(d,i),color,kind);
                if(solid){Hull(start+a,start+b,start+c);Hull(start+a,start+c,start+d);}
            }
            for(int u=0;u<2;u++)for(int v=0;v<2;v++){
                int a=(u<<j)|(v<<k),b=a|(1<<i);
                if(u==v){int tmp=a;a=b;b=tmp;}
                Quad(Inset(a,j),Inset(b,j),Inset(b,k),Inset(a,k),trim,kind);
            }
        }
        for(int a=0;a<8;a++){
            bool forward=((a^(a>>1)^(a>>2))&1)!=0;
            Facet(Inset(a,0),Inset(a,forward?1:2),Inset(a,forward?2:1),trim,kind);
            if(a==7 && solid)Covered(start);
        }
    }
    public void Crown(Vector3 at,Vector3 size,Color c,int sides=9,int kind=1){
        bool dense=detail!=Detail.Distant && size.y>=.38f && Mathf.Min(size.x,size.z)>=.55f;
        // Leaves bend at the edge. The woody centre shares the exact ring
        // topology and asymmetry of the painted crown. It is baked once,
        // independently of which level of detail the camera can see.
        if(dense){
            crownCore??=new Dictionary<int,Vector3>();
            var span=Vector3.right*(size.x*.64f);
            limbs.Add(new BranchFlight.Limb(at-span,at+span,.057f));
        }
        int start=p.Count;
        for(int j=0;j<3;j++)for(int k=0;k<sides;k++){
            var v=Rad((k+j*.24f)*Mathf.PI*2/sides);
            var n=((j==1?1:.58f)*v+Vector3.up*(j-1)*.88f).normalized;
            var q=Vector3.Scale(size,n)*Range(.84f,1.17f);
            var normal=new Vector3(n.x/Mathf.Max(.001f,size.x),n.y/Mathf.Max(.001f,size.y),n.z/Mathf.Max(.001f,size.z));
            int index=Point(at+q,normal.normalized,c*Range(.79f,1.12f),kind);
            if(dense){
                crownCore.Add(index,at+q*.867f);
                if(index==start+3*sides-1)AttachLeaf(start,at);
            }
        }
        for(int k=0;k<sides;k++){
            int i=start+k,l=start+(k+1)%sides;
            for(int j=0;j<2;j++,i+=sides,l+=sides){
                Face(i,i+sides,l,dense);Face(l,i+sides,l+sides,dense);
            }
            if(k>0&&k<sides-1){
                Face(start,start+k,start+k+1,dense);
                Face(start+2*sides,l,i,dense);
            }
        }
    }
    public Mesh Bake(string label,bool collision=false){
        var m=new Mesh{name=label,indexFormat=p.Count>=65535?IndexFormat.UInt32:IndexFormat.UInt16};
        if(collision){
            // Dense shells already use bounded vertex indices. Index+1
            // reserves zero for unseen vertices. Sparse canopy hulls retain
            // the smaller dictionary without allocating for every leaf.
            var dense=p.Count<=hard.Count*3?new int[p.Count]:null;
            var remap=dense==null?new Dictionary<int,int>():null;
            var verts=new List<Vector3>(Mathf.Min(p.Count,hard.Count/3));
            var tris=new List<int>(hard.Count);
            foreach(int i in hard){
                int n;
                if(dense!=null)n=dense[i]-1;
                else if(!remap.TryGetValue(i,out n))n=-1;
                if(n<0){
                    n=verts.Count;
                    verts.Add(crownCore!=null && crownCore.TryGetValue(i,out var inner)?inner:p[i]);
                    if(dense!=null)dense[i]=n+1;
                    else remap.Add(i,n);
                }
                tris.Add(n);
            }
            m.SetVertices(verts);m.SetTriangles(tris,0);
        }else{
            m.SetVertices(p);m.SetNormals(normals);m.SetColors(colors);m.SetUVs(0,uv);m.SetUVs(1,grain);m.SetTriangles(ids,0);
            if(leafBases!=null){
                while(leafBases.Count<p.Count)leafBases.Add(default);
                m.SetUVs(2,leafBases);
            }
            var b=m.bounds;b.Expand(leafBases==null?.3f:2.4f);m.bounds=b;
        }
        return m;
    }
    public Transform Place(string name,Material mat,Vector3 at,bool collide=true){
        var o=new GameObject(name);o.transform.position=at;
        // Install the collision shell before the filter. Otherwise Unity
        // cooks the full render mesh before it receives the simpler hull.
        if(collide&&hard.Count>0){o.layer=IslandContact.Layer;o.AddComponent<MeshCollider>().sharedMesh=Bake(name+" solid",true);}
        o.AddComponent<MeshFilter>().sharedMesh=Bake(name);
        var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.TwoSided;
        return o.transform;
    }
}
