using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Local-space meshes. Only wood and masonry enter the collision mesh.
// All instances of one species and silhouette share their render meshes.
internal sealed partial class ForestMesh {
    readonly List<Vector3> p=new List<Vector3>(),normals=new List<Vector3>();
    readonly List<Color32> colors=new List<Color32>();
    readonly List<Vector2> grain=new List<Vector2>();
    readonly List<Vector2> uv=new List<Vector2>();
    readonly List<int> ids=new List<int>(),hard=new List<int>();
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
        }
    }
    public void Crown(Vector3 at,Vector3 size,Color c,int sides=9){
        int start=p.Count;
        for(int j=0;j<3;j++)for(int k=0;k<sides;k++){
            var v=Rad((k+j*.24f)*Mathf.PI*2/sides);
            var n=((j==1?1:.58f)*v+Vector3.up*(j-1)*.88f).normalized;
            var q=Vector3.Scale(size,n)*Range(.84f,1.17f);
            var normal=new Vector3(n.x/Mathf.Max(.001f,size.x),n.y/Mathf.Max(.001f,size.y),n.z/Mathf.Max(.001f,size.z));
            Point(at+q,normal.normalized,c*Range(.79f,1.12f),1);
        }
        for(int k=0;k<sides;k++){
            int i=start+k,l=start+(k+1)%sides;
            for(int j=0;j<2;j++,i+=sides,l+=sides){
                Face(i,i+sides,l,false);Face(l,i+sides,l+sides,false);
            }
            if(k>0&&k<sides-1){
                Face(start,start+k,start+k+1,false);
                Face(start+2*sides,l,i,false);
            }
        }
    }
    public Mesh Bake(string label,bool collision=false){
        var m=new Mesh{name=label,indexFormat=p.Count>=65535?IndexFormat.UInt32:IndexFormat.UInt16};
        if(collision){
            var remap=new Dictionary<int,int>();var verts=new List<Vector3>();var tris=new List<int>(hard.Count);
            foreach(int i in hard){
                if(!remap.TryGetValue(i,out int n)){n=verts.Count;verts.Add(p[i]);remap.Add(i,n);}
                tris.Add(n);
            }
            m.SetVertices(verts);m.SetTriangles(tris,0);
        }else{
            m.SetVertices(p);m.SetNormals(normals);m.SetColors(colors);m.SetUVs(0,uv);m.SetUVs(1,grain);m.SetTriangles(ids,0);
            var b=m.bounds;b.Expand(.3f);m.bounds=b;
        }
        return m;
    }
    public Transform Place(string name,Material mat,Vector3 at,bool collide=true){
        var o=new GameObject(name);o.transform.position=at;
        o.AddComponent<MeshFilter>().sharedMesh=Bake(name);
        var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.TwoSided;
        if(collide&&hard.Count>0){o.layer=IslandContact.Layer;o.AddComponent<MeshCollider>().sharedMesh=Bake(name+" solid",true);}
        return o.transform;
    }
}
