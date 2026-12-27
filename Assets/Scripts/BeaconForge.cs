using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// Local surfaces shared by all seven islands. UV0 holds the finish, surface
// coordinates and cavity shade. UV1 holds the physical hinge for a moving leaf.
internal sealed partial class BeaconForge {
    const int Cast=0,Gold=1,Jade=2,Stone=3,Wood=4,Porcelain=5,Glass=6,Silk=7,Enamel=8;
    const float Tau=PI*2;
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward,O=Vector3.zero;
    static readonly Color Brass=C(0xb97938),Gilt=C(0xeab65e),Deep=C(0x53342b),Ink=C(0x253435),
        Teal=C(0x267768),Green=C(0x559886),Ivory=C(0xffefc7),StoneGrey=C(0x827c72),
        Cedar=C(0x855039),Honey=C(0xffb74e),Wax=C(0xffdfa1);
    readonly bool fine;
    readonly List<Vector3> points=new List<Vector3>(),normals=new List<Vector3>();
    readonly List<Color32> colors=new List<Color32>();
    readonly List<Vector4> surface=new List<Vector4>(),hinges=new List<Vector4>();
    readonly List<int> index=new List<int>();
    Vector4 hinge;
    BeaconForge(bool detailed){fine=detailed;}
    static Vector3 Clock(float a)=>X*Cos(a)+Y*Sin(a);
    static Vector3 Curve(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float t){
        float s=1-t;
        return a*(s*s*s)+b*(3*s*s*t)+c*(3*s*t*t)+d*(t*t*t);
    }
    void Pivot(Vector3 p,float strength)=>hinge=new Vector4(p.x,p.y,p.z,strength);
    Mesh Finish(string name){
        var mesh=new Mesh{name=name};
        if(points.Count>=65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(points);mesh.SetNormals(normals);mesh.SetColors(colors);
        mesh.SetUVs(0,surface);mesh.SetUVs(1,hinges);mesh.SetTriangles(index,0);
        var bounds=mesh.bounds;bounds.Expand(1.25f);mesh.bounds=bounds;
        return mesh;
    }
    // Duplicate the seam for uninterrupted machining lines. Smooth the normals
    // across curved sections but keep the shoulders of turned parts distinct.
    void Grid(int cols,int rows,int metal,Color tint,Func<float,float,Vector3> at,
              bool round=false,float shade=1,bool ring=false){
        int start=points.Count;
        for(int j=0;j<=rows;j++)for(int i=0;i<=cols;i++){
            float u=i/(float)cols,v=j/(float)rows;
            points.Add(at(u,v));normals.Add(O);colors.Add(tint);
            surface.Add(new Vector4(metal,u,v,shade));hinges.Add(hinge);
            if(i*j==0)continue;
            int d=points.Count-1,b=d-cols-1;
            index.Add(b-1);index.Add(b);index.Add(d);
            index.Add(b-1);index.Add(d);index.Add(d-1);
        }
        for(int j=0;j<=rows;j++)for(int i=0;i<=cols;i++){
            int k=start+j*(cols+1)+i;
            var du=points[k+(i<cols?1:round?1-cols:0)]-points[k-(i>0?1:round?1-cols:0)];
            int wrap=ring?1-rows:0;
            var dv=points[k+(j<rows?1:wrap)*(cols+1)]-points[k-(j>0?1:wrap)*(cols+1)];
            var n=Vector3.Cross(du,dv);
            normals[k]=n/Max(1e-12f,n.magnitude);
        }
    }
    // Radius and height are given as a sequence of points on a lathe.
    void Turn(Vector3 o,Color tint,int kind,int count,params (float y,float r)[] profile){
        int cols=fine?count:Max(6,count/3);
        for(int i=1;i<profile.Length;i++){
            var a=profile[i-1];var b=profile[i];
            float ao=b.r>a.r+.005f?.64f:1;
            Grid(cols,1,kind,tint,(u,v)=>o+Y*Lerp(a.y,b.y,v)+Rad(u*Tau)*Lerp(a.r,b.r,v),true,ao);
        }
    }
    void Loop(Vector3 o,Vector3 x,Vector3 y,float radius,float wire,Color tint,int kind,int count=48){
        var axis=Vector3.Cross(x,y).normalized;
        Grid(fine?count:Max(12,count/3),fine?8:4,kind,tint,(u,v)=>{
            var radial=x*Cos(Tau*u)+y*Sin(Tau*u);
            return o+radial*(radius+wire*Cos(v*Tau))+axis*(wire*Sin(v*Tau));
        },true,1,true);
    }
    void Ball(Vector3 o,float r,Color tint,int kind,float stretch=1,int sides=12){
        Grid(fine?sides:Max(6,sides/2),fine?Max(6,sides/2):4,kind,tint,(u,v)=>{
            float a=(v-.5f)*(PI-.003f);
            return o+(Y*(Sin(a)*stretch)+Rad(u*Tau)*Cos(a))*r;
        },true);
    }
    void Rod(Vector3 a,Vector3 b,float width,Color tint,int kind,float end=-1,int sides=10){
        var axis=(b-a).normalized;
        var x=Vector3.Cross(axis,Abs(axis.y)>.91f?Z:Y).normalized;
        var z=Vector3.Cross(axis,x);
        if(end<0)end=width;
        Grid(fine?sides:Max(4,sides/2),1,kind,tint,(u,v)=>
            Vector3.Lerp(a,b,v)+(x*Cos(Tau*u)+z*Sin(Tau*u))*Lerp(width,end,v),true);
    }
    // Sweep a circular section round a curve with the given plane normal.
    void Fillet(Func<float,Vector3> path,Vector3 normal,float width,float end,
                Color tint,int kind,int length=16,int sides=7){
        int rows=fine?length:Max(3,length/3);
        Vector3 center=default,x=default,z=default;
        Grid(fine?sides:4,rows,kind,tint,(u,v)=>{
            if(u==0){
                center=path(v);
                var axis=(path(Min(1,v+.002f))-path(Max(0,v-.002f))).normalized;
                x=Vector3.Cross(axis,normal).normalized;z=Vector3.Cross(axis,x);
            }
            return center+(x*Cos(u*Tau)+z*Sin(u*Tau))*Lerp(width,end,v);
        },true);
    }
    void Foot(int type){
        Turn(O,StoneGrey,Stone,56,(-1.5f,1.09f),(.055f,1.04f),(.096f,1.025f),(.135f,.975f),(.14f,.88f));
        Turn(O,Ink,Stone,48,(.135f,.944f),(.18f,.936f),(.201f,.91f),(.21f,.86f));
        Turn(O,C(0xb4a999),Stone,56,(.189f,.968f),(.218f,1.01f),(.26f,1.01f),(.292f,.95f),(.30f,.82f));
        Turn(O,Teal,Jade,56,(.293f,.85f),(.312f,.882f),(.446f,.882f),(.473f,.84f));
        Turn(O,Brass,Cast,56,(.458f,.86f),(.48f,.917f),(.515f,.913f),(.54f,.875f),(.56f,.69f));
        Turn(O,Ink,Stone,48,(.532f,.825f),(.574f,.796f),(.6f,.63f),(.6f,.006f));
        Loop(Y*.309f,X,Z,.871f,.019f,Gilt,Gold);
        Loop(Y*.455f,X,Z,.877f,.015f,Gilt,Gold);
        if(fine){
            Loop(Y*.181f,X,Z,.931f,.009f,Brass,Cast,72);
            Loop(Y*.522f,X,Z,.895f,.012f,Gilt,Gold,72);
            for(int j=0;j<24;j++){
                var dir=Rad(j*Tau/24);var cross=Vector3.Cross(dir,Y);
                var p=dir*.883f+Y*.38f;
                Ball(p,.027f,Brass,Gold,1.35f,8);
                for(int s=-1;s<=1;s+=2){
                    var tip=p+cross*(s*.082f)-dir*.004f;
                    Rod(p+Y*.055f,tip,.007f,Gilt,Gold,.006f,5);
                    Rod(p-Y*.055f,tip,.007f,Gilt,Gold,.006f,5);
                }
            }
        }
        if(type!=1){
            Turn(O,Brass,Cast,44,(.59f,.54f),(.64f,.548f),(.684f,.496f),(.73f,.41f),(.89f,.315f),(.963f,.283f),(1.01f,.29f));
            Turn(O,Teal,Jade,40,(1,.29f),(1.085f,.31f),(1.175f,.25f),(1.32f,.221f),(1.344f,.004f));
            Loop(Y*.684f,X,Z,.482f,.02f,Gilt,Gold);
            Loop(Y*1.009f,X,Z,.3f,.034f,Gilt,Gold);
            Loop(Y*1.30f,X,Z,.226f,.026f,Brass,Gold);
            if(fine)for(int k=0;k<16;k++){
                var d=Rad(k*Tau/16);
                Fillet(t=>d*(.31f+.123f*(1-t)*(1-t)+.019f*(1-t))+Y*(.70f+.22f*t),
                    Vector3.Cross(Y,d),.018f,.009f,Gilt,Gold,6,5);
            }
        }
    }
    internal static void Create(int type,bool fine,out Mesh baseMesh,out Mesh moving){
        var stand=new BeaconForge(fine);var dial=new BeaconForge(fine);
        stand.Foot(type);
        switch(type){
            case 0:stand.Sails(dial);break;
            case 1:stand.Moon(dial);break;
            case 2:stand.Flower(dial);break;
            default:stand.Orrery(dial);break;
        }
        var label="Trail "+type+(fine?" chased":" distant");
        baseMesh=stand.Finish(label);moving=dial.Finish(label+" moving");
    }
}
