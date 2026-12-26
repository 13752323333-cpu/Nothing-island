using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// Signed tags are private to the free-swimming shoal. Leave the light pool
// coordinates of the ruins, witnesses and the whale's song untouched.
internal sealed partial class ForestMesh {
    internal void ReefBand(int first,int zone){
        for(int i=first;i<p.Count;i++)uv[i]=new Vector2(uv[i].x,-32-zone);
    }
    internal void ReefSpecies(int species){
        for(int i=0;i<p.Count;i++)
            uv[i]=new Vector2(uv[i].x,Min(-32,uv[i].y)-species*8);
    }
    // A sheet of rays with shared edge normals. Its root is a true curve,
    // rather than a fan of triangles meeting at a single point.
    internal void Web(int kind,int spokes,int bands,Func<float,float,Vector3> shape,
        Func<float,float,Color> dye){
        int first=p.Count,n=spokes+1;
        for(int j=0;j<=bands;j++)for(int i=0;i<n;i++){
            float u=i/(float)spokes,v=j/(float)bands;
            int at=Point(shape(u,v),Vector3.zero,dye(u,v),kind);
            grain[at]=new Vector2(u,v);
        }
        for(int j=0;j<=bands;j++)for(int i=0;i<n;i++){
            int k=first+i+n*j;
            var u=p[k+(i<spokes?1:0)]-p[k-(i>0?1:0)];
            var v=p[k+(j<bands?n:0)]-p[k-(j>0?n:0)];
            normals[k]=FacetNormal(u,v);
            if(i==spokes || j==bands)continue;
            Face(k,k+1,k+n,false);
            Face(k+n,k+1,k+n+1,false);
        }
    }
}

internal sealed partial class ReefAnimal:CreatureArt {
    const int Body=6,Bell=11,Wing=12;
    const int Webbing=1,Iris=2,Glow=3,Armor=4,Fin=5;
    static readonly Color Ink=C(0x14192d),Teal=C(0x166473),Mint=C(0x83f3d9),Honey=C(0xe49a26);
    readonly Color accent,glow,weed;
    ReefAnimal(ForestMesh mesh,bool detail,Color bud,Color light,Color leaf):base(mesh,detail){
        accent=bud;glow=light;weed=leaf;
    }
    internal static ForestMesh Make(int species,bool detail,Color bud,Color light,Color leaf){
        var model=new ForestMesh(species+451,Detail.Distant);
        var art=new ReefAnimal(model,detail,bud,light,leaf);
        switch(species){
            case 0:art.Moon();break;
            case 1:art.Fish(false,false);break;
            case 2:art.Pony();break;
            case 3:art.Ray();break;
            case 4:art.Turtle();break;
            case 5:art.Fish(false,true);break;
            case 6:art.Fish(true,false);break;
            default:throw new ArgumentOutOfRangeException(nameof(species));
        }
        model.ReefSpecies(species);
        return model;
    }
    static float BellCurve(float t)=>Sqrt(Max(0,4*t*(1-t)));
    static float Ease(float t)=>.5f-.5f*Cos(t*PI);
    static float Blend(float lo,float hi,float value)=>SmoothStep(0,1,InverseLerp(lo,hi,value));
    static Color Mix(Color a,Color b,float t)=>Color.Lerp(a,b,t);
    void Lens(Vector3 center,Vector3 normal,float w,Color pigment,int skin=Body,float aspect=1){
        normal.Normalize();
        int start=m.VertexCount;
        var size=V(w,w*aspect,w*.68f);
        Ellipse(center-Z*w*.21f,size*1.17f,Ink,skin,14);
        int pupil=m.VertexCount;
        Ellipse(center,size,pigment,skin,18);
        m.Cornea(pupil,center,w,size.y);m.ReefBand(pupil,Iris);
        m.RotateFrom(start,center,Quaternion.LookRotation(normal));
    }
    // Parallel transport of the frame keeps the seam of a coiling tail or
    // tentacle continuous through the reversal of its tangent.
    void Cord(int skin,Func<float,Vector3> path,Vector3 axis,Func<float,float> width,
        Func<float,float,Color> pigment,int steps,int sides=7,float depth=1,int zone=0){
        int count=close?steps:Max(5,steps/2),round=close?sides:Max(4,sides/2);
        var u=new Vector3[count+1];var v=new Vector3[count+1];
        for(int j=0;j<=count;j++){
            float t=j/(float)count;
            var dir=(path(Min(1,t+.002f))-path(Max(0,t-.002f))).normalized;
            var right=j>0?u[j-1]:axis;
            v[j]=Vector3.Cross(dir,right).normalized;
            u[j]=Vector3.Cross(v[j],dir);
        }
        Vector3 At(float t,float a){
            int j=RoundToInt(t*count);
            float r=j==0||j==count?0:width(t);
            return path(t)+(u[j]*Cos(a)+v[j]*(depth*Sin(a)))*r;
        }
        m.Coat(skin,count,round,At,pigment,zone>0?-32-zone:0);
    }
    void Fan(int skin,int rays,Func<float,float,Vector3> shape,Color root,Color tip,Color line,
        int levels=9,bool ribbed=true){
        int first=m.VertexCount;
        Color Tint(float u,float f){
            float edge=Min(Min(u,1-u),1-f);
            var c=Mix(root,tip,f);
            return Mix(c,line,edge<.015f?.81f:.13f+.15f*Cos(Tau*rays*u));
        }
        m.Web(skin,close?rays*3:rays,close?levels:Max(2,levels/3),shape,Tint);
        m.ReefBand(first,Webbing);
        if(!close || !ribbed)return;
        for(int i=0;i<=rays;i++){
            float u=i/(float)rays;
            float w=Min(.009f,(shape(u,1)-shape(u,0)).magnitude*.016f);
            Cord(skin,t=>shape(u,t),X,t=>w*(1.23f-.71f*t),(t,a)=>Mix(line,tip,t*.41f),8,5,1,Fin);
        }
    }
}
