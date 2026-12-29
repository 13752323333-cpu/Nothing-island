using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// All parts are cut in the same upright pose (+Z is forward). A pivot can
// therefore carry the cloth, hand and its tool without a skinning seam.
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
internal sealed class VillageMesh {
    internal const int Linen=0,Hair=1,Skin=2,Gold=3,Glaze=4,Wick=5,Eye=6,Wood=7,Silk=8,Felt=9,Complexion=10;
    internal const float Tau=2*PI;
    internal static Vector3 V(float x,float y,float z=0)=>new Vector3(x,y,z);
    internal static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    internal static Vector3 Rad(float a)=>V(Sin(a),0,Cos(a));
    internal static Color Dye(int c)=>new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
    internal static Vector3 Arc(Vector3 a,Vector3 b,Vector3 c,float u){
        float t=1-u;
        return t*t*a+2*t*u*b+u*u*c;
    }
    readonly List<Vector3> vertices=new List<Vector3>(2048),normals=new List<Vector3>(2048),uv=new List<Vector3>(2048);
    readonly List<Color32> colors=new List<Color32>(2048);
    readonly List<int> indices=new List<int>(4096);

    internal void Surface(int rows,int cols,Func<float,float,Vector3> point,Color pigment,int kind,
                          Func<float,float,Color> tint=null,bool wrap=true){
#if UNITY_EDITOR
        if((uint)kind>Complexion)throw new ArgumentOutOfRangeException(nameof(kind),kind,"Unknown villager material");
#endif
        int start=vertices.Count,stride=cols+1;
        for(int i=0;i<=rows;i++)for(int j=0;j<=cols;j++){
            float u=j/(float)cols,t=i/(float)rows;
            vertices.Add(point(u,t));
            colors.Add(tint==null?pigment:tint(u,t));
            uv.Add(V(kind==Complexion?PortraitU(u):u,t,kind));
            if(i==0 || j==0)continue;
            int a=start+(i-1)*stride+j-1,b=a+stride;
            indices.Add(a);indices.Add(a+1);indices.Add(b);
            indices.Add(b);indices.Add(a+1);indices.Add(b+1);
        }
        for(int i=0;i<=rows;i++)for(int j=0;j<=cols;j++){
            int index=start+i*stride+j;
            var dx=vertices[index+(j==cols?(wrap?1-cols:0):1)]-vertices[index-(j==0?(wrap?1-cols:0):1)];
            var dy=vertices[index+(i==rows?0:stride)]-vertices[index-(i==0?0:stride)];
            var n=Vector3.Cross(dx,dy);
            float m=n.sqrMagnitude;
            normals.Add(m<1e-18f?Y:n/Sqrt(m));
        }
    }

    internal void Egg(Vector3 p,Vector3 r,Color c,int kind,int sides=18,int rings=12,Quaternion turn=default){
        if(turn.Equals(default(Quaternion)))turn=Quaternion.identity;
        Surface(rings,sides,(u,t)=>{
            float angle=(t-.5f)*(PI-.003f);
            var q=Y*Sin(angle)+Rad(Tau*u)*Cos(angle);
            return p+turn*Vector3.Scale(q,r);
        },c,kind);
    }

    // An elliptical sweep with a parallel-transported frame. The cross
    // section can flatten at either end to make a fold or a tapered lock.
    internal void Sweep(Func<float,Vector3> path,Func<float,Vector2> width,Vector3 axis,Color c,int kind,
                        int rows=12,int sides=9,Func<float,float,Color> tint=null){
        var p=new Vector3[rows+1];
        var a=new Vector3[rows+1];
        var b=new Vector3[rows+1];
        for(int i=0;i<=rows;i++)p[i]=path(i/(float)rows);
        for(int i=0;i<=rows;i++){
            var along=(p[Min(i+1,rows)]-p[Max(i-1,0)]).normalized;
            axis=Vector3.ProjectOnPlane(axis,along);
            if(axis.sqrMagnitude<.00001f)axis=Vector3.Cross(along,Abs(along.y)>.91f?Z:Y);
            axis.Normalize();
            var r=width(i/(float)rows);
            a[i]=axis*r.x;b[i]=Vector3.Cross(along,axis)*r.y;
        }
        Surface(rows,sides,(u,t)=>{
            int i=RoundToInt(t*rows);
            return p[i]+a[i]*Cos(Tau*u)+b[i]*Sin(Tau*u);
        },c,kind,tint);
    }
    internal void Line(Func<float,Vector3> path,float r,float end,Color c,int kind=Gold,int rows=12,int sides=8)=>
        Sweep(path,t=>Vector2.one*Lerp(r,end,t),X,c,kind,rows,sides);
    internal void Rod(Vector3 a,Vector3 b,float r,Color c,int kind=Gold,int sides=10)=>
        Line(t=>Vector3.Lerp(a,b,t),r,r,c,kind,1,sides);
    internal void Curve(Vector3 a,Vector3 b,Vector3 d,float r,float end,Color c,int kind=Gold,int rows=12)=>
        Line(t=>Arc(a,b,d,t),r,end,c,kind,rows);
    internal void Ring(Vector3 at,Vector3 a,Vector3 b,float radius,Color c,int kind=Gold,int steps=28)=>
        Line(t=>at+a*Cos(Tau*t)+b*Sin(Tau*t),radius,radius,c,kind,steps,7);

    // Both states are generated with identical topology, including the
    // lashes. Keep the baked normals so the crease moves with the eyelid.
    internal void AddShape(Mesh mesh,Vector3 pivot,string label){
        if(mesh.vertexCount!=vertices.Count)throw new InvalidOperationException("Mismatched facial topology");
        var delta=mesh.vertices;
        var tilt=mesh.normals;
        for(int i=0;i<vertices.Count;i++){
            delta[i]=vertices[i]-pivot-delta[i];
            tilt[i]=normals[i]-tilt[i];
        }
        mesh.AddBlendShapeFrame(label,100,delta,tilt,null);
    }

    // Reserve a strip on each side for the nape. A clamped projection
    // would pull the last line of stubble all the way across the skull.
    internal const float PortraitSpan=.8125f;
    static float PortraitU(float u){
        float s=u-.5f;
        return Abs(s)<=.25f?.5f+2*s*PortraitSpan:
            .5f+Sign(s)*(.5f*PortraitSpan+2*(Abs(s)-.25f)*(1-PortraitSpan));
    }

    internal int Count=>vertices.Count;
#if UNITY_EDITOR
    // A batch export reads the finished weights and expression deltas once.
    // Normal editor sessions and players discard the CPU copy as before.
    internal static bool exporting;
    internal static bool Discard=>!exporting;
#else
    internal const bool Discard=true;
#endif
    internal Transform Place(Transform parent,Vector3 pivot,string name,Material mat,
            Action<Transform,Mesh,Material> rig=null){
        var t=new GameObject(name).transform;
        t.position=pivot;
        t.SetParent(parent,true);
        for(int i=0;i<vertices.Count;i++)vertices[i]-=pivot;
        var mesh=new Mesh{name=name};
        if(vertices.Count>65534)mesh.indexFormat=IndexFormat.UInt32;
        mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetUVs(0,uv);mesh.SetNormals(normals);
        mesh.SetTriangles(indices,0);
        if(rig!=null){
            rig(t,mesh,mat);
            mesh.UploadMeshData(Discard);
            return t;
        }
        mesh.UploadMeshData(Discard);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=t.gameObject.AddComponent<MeshRenderer>();
        r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.TwoSided;
        return t;
    }
}
