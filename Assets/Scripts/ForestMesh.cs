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
    public ForestMesh(int seed){rng=new System.Random(seed);}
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
        Vector3 axis=(b-a).normalized;
        Vector3 x=Vector3.Cross(axis,Mathf.Abs(axis.y)>.94f?Vector3.right:Vector3.up).normalized;
        Vector3 z=Vector3.Cross(axis,x);
        int start=p.Count;
        for(int i=0;i<sides;i++){
            float u=i*Mathf.PI*2/sides;
            Vector3 n=x*Mathf.Cos(u)+z*Mathf.Sin(u);
            Vector3 slope=(n+axis*((r-s)/(b-a).magnitude)).normalized;
            float groove=type==0?1+.052f*Mathf.Cos(5*u+.47f):1;
            Point(a+n*(r*groove),slope,tint,type);Point(b+n*(s*groove),slope,tint,type);
        }
        for(int i=0;i<sides;i++){
            int k=start+i*2,l=start+(i+1)%sides*2;
            Face(k,l,l+1,solid);Face(k,l+1,k+1,solid);
            if(i>0&&i<sides-1){
                Face(start,l,k,solid);Face(start+1,k+1,l+1,solid);
            }
        }
    }
    public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint,int type,bool solid=false){
        var n=Vector3.Cross(b-a,c-a).normalized;
        int i=Point(a,n,tint,type);Point(b,n,tint,type);Point(c,n,tint,type);Point(d,n,tint,type);
        Face(i,i+1,i+2,solid);Face(i,i+2,i+3,solid);
    }
    public void Box(Vector3 center,Vector3 size,Color tint,int type=0,bool solid=true){
        for(int i=0;i<3;i++){
            var x=Vector3.zero;var y=Vector3.zero;var z=Vector3.zero;
            x[i]=size[i]*.5f;y[(i+1)%3]=size[(i+1)%3]*.5f;z[(i+2)%3]=size[(i+2)%3]*.5f;
            for(int j=-1;j<=1;j+=2){
                var a=center+x*j;Quad(a-y*j-z,a+y*j-z,a+y*j+z,a-y*j+z,tint,type,solid);
            }
        }
    }
    public void Crown(Vector3 at,Vector3 size,Color c,int sides=9){
        int start=p.Count;
        for(int j=0;j<3;j++)for(int k=0;k<sides;k++){
            var v=Rad((k+j*.24f)*Mathf.PI*2/sides);
            var n=((j==1?1:.58f)*v+Vector3.up*(j-1)*.88f).normalized;
            var q=Vector3.Scale(size,n)*Range(.84f,1.17f);
            Point(at+q,n,c*Range(.79f,1.12f),1);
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
