using System;
using UnityEngine;
using static UnityEngine.Mathf;

// Closed sections with a single vertex at each pole. Ring ordering is
// across x up = along. The seam wraps by index so the normals stay continuous.
// These routines only run while constructing a shared species mesh.
internal sealed partial class ForestMesh {
    internal void Coat(int surface,int rows,int sides,Func<float,float,Vector3> sample,
        Func<float,float,Color> pigment,int joint=0,bool caps=true){
        int first=p.Count;
        int start=caps?1:0,end=caps?rows-1:rows;
        int Node(int j,int i){
            float t=(float)j/rows,a=i*(2*PI/sides);
            int k=Point(sample(t,a),Vector3.zero,pigment(t,a),surface);
            uv[k]=new Vector2(surface,joint);
            grain[k]=new Vector2(t,a/(2*PI));
            return k;
        }
        for(int j=start;j<=end;j++)for(int i=0;i<sides;i++)Node(j,i);
        int lo=caps?Node(0,0):-1,hi=caps?Node(rows,0):-1;
        int last=first+(end-start)*sides;
        Vector3 meanA=Vector3.zero,meanB=Vector3.zero;
        for(int j=start;j<=end;j++){
            int row=first+(j-start)*sides;
            for(int i=0;i<sides;i++){
                int k=row+i,next=row+(i+1)%sides,prev=row+(i+sides-1)%sides;
                var a=p[next]-p[prev];
                int from=j==start?(caps?lo:k):k-sides;
                int to=j==end?(caps?hi:k):k+sides;
                var b=p[to]-p[from];
                var n=Vector3.Cross(a.normalized,b.normalized);
                normals[k]=n.sqrMagnitude>1e-9f?n.normalized:Vector3.up;
                if(j<end){
                    Face(k,next,k+sides,false);
                    Face(k+sides,next,next+sides,false);
                }
                if(!caps)continue;
                if(j==start){
                    Face(k,lo,next,false);
                    meanA+=Vector3.Cross(p[k]-p[lo],p[prev]-p[lo]);
                }
                if(j==end){
                    Face(k,next,hi,false);
                    meanB+=Vector3.Cross(p[k]-p[hi],p[next]-p[hi]);
                }
            }
        }
        if(caps){
            // A thin fin ray can have a valid cap area below the cutoff
            // of Vector3.normalized. Normalize the accumulated area directly.
            Vector3 CapNormal(Vector3 mean,Vector3 fallback){
                float area=mean.sqrMagnitude;
                return area>1e-20f?mean/Sqrt(area):fallback.normalized;
            }
            normals[lo]=CapNormal(meanA,p[lo]-p[last]);
            normals[hi]=CapNormal(meanB,p[hi]-p[first]);
        }
    }
    internal void BindJoint(int start,int joint,float pivot=0){
        for(int k=start;k<p.Count;k++){
            uv[k]=new Vector2(uv[k].x,joint);
            if(uv[k].x!=7 && uv[k].x!=-2)grain[k]=new Vector2(grain[k].x,pivot);
        }
    }
    internal void Cornea(int start,Vector3 center,float width,float height){
        for(int k=start;k<p.Count;k++){
            var local=p[k]-center;
            grain[k]=new Vector2(local.x/width,local.y/height);
        }
    }
    internal void RotateFrom(int first,Vector3 center,Quaternion rotation){
        for(int k=first;k<p.Count;k++){
            p[k]=center+rotation*(p[k]-center);
            normals[k]=rotation*normals[k];
        }
    }
}

// Size means semiaxes, in the local frame of the animal. The inexpensive
// silhouette uses the same curves and pivots with fewer intermediate rings.
internal abstract partial class CreatureArt {
    protected readonly ForestMesh m;
    protected readonly bool close;
    protected static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    protected static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    protected const float Tau=PI*2;
    protected static readonly Color Bone=ForestMesh.C(0xffedc9),Snow=ForestMesh.C(0xfffcef),
        Dark=ForestMesh.C(0x201526),Gold=ForestMesh.C(0xf5ad4b),Pink=ForestMesh.C(0xea8d77);
    protected CreatureArt(ForestMesh mesh,bool fine){m=mesh;close=fine;}
    protected void Ellipse(Vector3 center,Vector3 axes,Color tone,int skin,int count=12,Quaternion? turn=null){
        int start=m.VertexCount;
        int n=close?count:Max(5,count/2);
        m.Oval(center,axes,tone,skin,n,Max(4,n*2/3));
        if(turn.HasValue)m.RotateFrom(start,center,turn.Value);
    }
    protected void Pearl(Vector3 center,float radius,Color tone,int skin,int count=9)=>
        Ellipse(center,Vector3.one*radius,tone,skin,count);
    protected void Stem(Vector3 a,Vector3 b,Vector3 c,float r,float end,Color tint,int skin,int sides=7){
        int first=m.VertexCount;
        m.StemArc(a,b,c,r,end,tint,close?sides:5,skin);
        m.BindJoint(first,0);
    }
    // A variable elliptical profile along a quadratic centreline, with
    // parallel-transported cross sections and independently coloured flanks.
    protected void Limb(int skin,Vector3 a,Vector3 b,Vector3 c,Vector3 axis,
        Func<float,Vector2> shape,Func<float,float,Color> tint,int rows=12,int sides=12,int joint=0){
        Vector3 At(float t,float angle){
            var forward=Vector3.Lerp(b-a,c-b,t).normalized;
            var v=Vector3.Cross(forward,axis).normalized;
            var u=Vector3.Cross(v,forward);
            var w=shape(t);
            float r=t<=0 || t>=1?0:1;
            return (1-t)*(1-t)*a+2*t*(1-t)*b+t*t*c+r*(u*(Cos(angle)*w.x)+v*(Sin(angle)*w.y));
        }
        m.Coat(skin,close?rows:Max(4,rows/2),close?sides:Max(6,sides/2),At,tint,joint);
    }
    protected void Bud(int skin,Vector3 a,Vector3 b,Vector3 c,Vector3 axis,float width,float depth,
        Color root,Color tip,int rows=9,int sides=9,int joint=0){
        Limb(skin,a,b,c,axis,t=>new Vector2(width,depth)*(Sqrt(4*t*(1-t))*(1.27f-.61f*t)),
            (t,r)=>Color.Lerp(root,tip,t),rows,sides,joint);
    }
    // One continuous dome. The iris, corneal reflection and both catchlights
    // are evaluated on that surface, including edge-on and during a blink.
    protected void Eye(Vector3 center,Vector3 normal,float w,float h,float depth,Color outline,Color iris,
        int skin,int joint){
        int first=m.VertexCount;
        var rot=Quaternion.LookRotation(normal);
        Ellipse(center-Z*(depth*.29f),V(w*1.087f,h*1.074f,depth*.88f),outline,skin,15);
        int eye=m.VertexCount;
        Ellipse(center,V(w,h,depth),iris,skin<0?-2:7,20);
        m.Cornea(eye,center,w,h);
        m.RotateFrom(first,center,rot);
        m.BindJoint(first,joint,center.y);
    }
}
