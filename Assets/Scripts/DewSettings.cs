using System;
using UnityEngine;
using static UnityEngine.Mathf;

// Local measurements are in metres. A whole piece, including its chains,
// enamel and settings, shares a single mesh and one material. UV0.x selects
// the finish. Only the fitting mirror needs the finest curves.
internal sealed partial class ForestMesh {
    internal const int Alloy=1, Pearl=2, Crystal=3, BlossomGlaze=4, Silk=5, Butterfly=6, Ember=7;
    internal bool Loupe;
    internal void Bead(Vector3 q,float r,Color tint,int finish=Pearl){
        bool fine=Loupe && r>=.0025f;
        Oval(q,Vector3.one*r,tint,finish,fine?16:Loupe?10:8,fine?10:Loupe?6:5);
    }
    internal void Wire(Func<float,Vector3> path,float radius,Color tint,int steps=16,bool closed=false,float taper=1){
        int sides=Loupe?8:5;
        if(!Loupe)steps=Max(5,(steps+1)/2);
        int first=p.Count;
        var x=Vector3.up;
        float du=.5f/steps;
        for(int i=0;i<=(closed?steps-1:steps);i++){
            float t=(float)i/steps;
            var q=path(t);
            var tangent=(path(closed?t+du:Min(1,t+du))-path(closed?t-du:Max(0,t-du))).normalized;
            if(Abs(Vector3.Dot(x,tangent))>.999f)x=Abs(tangent.x)>.8f?Vector3.forward:Vector3.right;
            x=Vector3.ProjectOnPlane(x,tangent).normalized;
            var y=Vector3.Cross(tangent,x);
            for(int j=0;j<sides;j++){
                float a=j*2*PI/sides;
                var n=x*Cos(a)+y*Sin(a);
                int k=Point(q+n*(radius*Lerp(1,taper,t)),n,tint,Alloy);
                if(i==steps)continue;
                int next=closed && i+1==steps?first:first+(i+1)*sides;
                int h=(j+1)%sides;
                Face(k,first+i*sides+h,next+j,false);
                Face(first+i*sides+h,next+h,next+j,false);
            }
        }
        if(!closed){
            Cap(first,1,sides,(path(0)-path(du)).normalized,tint,Alloy,true,Loupe);
            Cap(first+steps*sides,1,sides,(path(1)-path(1-du)).normalized,tint,Alloy,false,Loupe);
        }
    }
    internal void Arc(Vector3 a,Vector3 control,Vector3 b,float r,Color tint,float taper=1,int steps=12){
        Wire(t=>a*((1-t)*(1-t))+control*(2*t*(1-t))+b*(t*t),r,tint,steps,false,taper);
    }
    internal void Link(Vector3 q,Vector3 x,Vector3 y,float r,Color metal,int steps=20){
        Wire(t=>q+x*Cos(t*2*PI)+y*Sin(t*2*PI),r,metal,steps,true);
    }
    // A folded petal with a rounded cleft, or a pointed leaf with a vein.
    internal void PetalBlade(Vector3 start,Vector3 axis,Vector3 side,Vector3 facing,Color root,Color edge,bool leaf=false,int finish=BlossomGlaze){
        int rows=Loupe?8:5, cols=Loupe?6:4;
        int first=p.Count;
        float w=side.magnitude;
        var right=side.normalized;
        var up=axis.normalized;
        for(int i=0;i<=rows;i++){
            float t=(float)i/rows;
            float width=leaf?.025f+Pow(Max(0,Sin(t*PI)),.87f):
                .115f+.95f*Sqrt(Max(0,1-Pow((t-.65f)/.65f,2)))*(1-.46f*Pow(t,8));
            for(int j=0;j<=cols;j++){
                float s=2f*j/cols-1;
                float round=leaf?0:Pow(t,5)*(.12f*s*s+.119f*Exp(-s*s*13));
                float fold=leaf?.27f*Sin(PI*t)*(1-Abs(s)):.36f*t*t+.17f*s*s;
                var q=start+axis*(t-round)+side*(width*s)+facing*(w*fold);
                var n=(facing+right*(leaf?.38f*Sign(s):-.47f*s)-up*(leaf?.32f*Cos(PI*t):.34f*t)).normalized;
                var color=Color.Lerp(root,edge,Clamp01(t*.94f+.22f*s*s));
                int k=Point(q,n,color,finish);
                grain[k]=new Vector2(s,t);
                if(i==rows || j==cols)continue;
                Face(k,k+1,k+cols+1,false);Face(k+1,k+cols+2,k+cols+1,false);
            }
        }
    }
    // A closed cut stone with table, crown, girdle and pavilion. Colour
    // varies by facet so it still reads as cut glass at island distance.
    internal void Brilliant(Vector3 q,Vector3 x,Vector3 y,Vector3 z,Color dye,bool drop=false){
        int steps=Loupe?12:8;
        float unit=2*PI/steps;
        Vector3 Rim(float a){
            float v=Cos(a);
            return y*v+x*Sin(a)*(drop?1-.57f*v:1);
        }
        var center=q+z*.94f;
        for(int i=0;i<steps;i++){
            float a=i*unit;
            var l=Rim(a);
            var r=Rim(a+unit);
            var u=Rim(a+unit*.5f);
            var v=Rim(a+unit*1.5f);
            var c=Color.Lerp(dye,Color.white,.07f+.24f*(i%3));
            var cut=q+z*.76f;
            Facet(q+l,q+r,cut+u*.52f,i%2==0?dye:c,Crystal);
            Facet(q+r,cut+v*.52f,cut+u*.52f,i%2==0?c:dye*.81f,Crystal);
            Facet(cut+u*.52f,cut+v*.52f,center,i%3==0?dye:c,Crystal);
            Facet(q+r,q+l,q-z*.84f,i%2==0?c:dye,Crystal);
        }
    }
    internal void StarCut(Vector3 q,Vector3 x,Vector3 y,Vector3 z,Color tint){
        Vector3 Tip(int i)=>q+(x*Sin(i*PI*.25f)+y*Cos(i*PI*.25f))*(i%2==0?1:.32f);
        for(int i=0;i<8;i++){
            Facet(q+z,Tip(i),Tip(i+1),tint,Alloy);
            Facet(q-z,Tip(i+1),Tip(i),tint,Alloy);
        }
    }
    internal void Crescent(Vector3 q,Vector3 x,Vector3 y,Vector3 face,Color alloy){
        // A curved, bevelled crescent with two fine tips.
        int first=p.Count,steps=Loupe?36:18;
        for(int i=0;i<=steps;i++){
            float a=PI*Lerp(-.742f,.742f,(float)i/steps);
            var radial=-x*Cos(a)+y*Sin(a);
            float fullness=Cos(a/.742f*.5f);
            var outer=q+radial;
            if(i==0 || i==steps){
                int tip=Point(outer,radial.normalized,alloy,Alloy);
                int ring=i==0?tip+1:tip-4;
                for(int j=0;j<4;j++)Face(tip,ring+j,ring+(j+1)%4,false);
                continue;
            }
            var inner=outer+(x*.51f-y*(.26f*Sin(a)))*fullness;
            var ridge=(outer+inner)*.5f;
            for(int j=0;j<4;j++){
                var v=j==0?outer:j==2?inner:ridge+face*((j==1?.15f:-.15f)*x.magnitude*fullness);
                var n=j==0?radial.normalized:j==2?(x-y*Sin(a)).normalized:j==1?face:-face;
                int k=Point(v,n,alloy,Alloy);
                if(i==steps-1)continue;
                int h=first+1+4*(i-1)+(j+1)%4;
                Face(k,k+4,h,false);Face(h,k+4,h+4,false);
            }
        }
    }
    // Shoulder drape with a soft gradient at the facing and rolled hem.
    internal void Drape(Func<float,float,Vector3> fold,Color tint){
        int steps=Loupe?144:84,rows=Loupe?15:9;
        int first=p.Count;
        for(int j=0;j<=rows;j++)for(int i=0;i<steps;i++){
            float a=i*2*PI/steps,t=(float)j/rows;
            var q=fold(a,t);
            var n=FacetNormal(fold(a+.008f,t)-fold(a-.008f,t),fold(a,Min(1,t+.02f))-fold(a,Max(0,t-.02f)));
            float light=.77f+.25f*t+.085f*Cos(a*12);
            int k=Point(q,n,tint*light,Silk);
            grain[k]=new Vector2(a,t);
            if(j==rows)continue;
            int b=first+j*steps+(i+1)%steps;
            Face(k,b,k+steps,false);Face(b,b+steps,k+steps,false);
        }
    }
}
