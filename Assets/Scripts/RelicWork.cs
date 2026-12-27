using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// Surface tags are shared by ShoreKin and Undersea (Kiln.cginc). Thin wire,
// fired glaze and silk keep their own response above and below the surface.
internal static partial class RelicWork {
    internal const int Copper=26,Gilt=27,Glaze=28,Lining=29,Braid=30,Timber=31,Paper=32,
        Moon=33,Flame=34,Rock=35,Plume=36,Petal=37,Tomorrow=39;
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    const float Tau=2*PI;
    static readonly Color Gold=IslandPigments.Gilt,Aged=IslandPigments.Patina,Brass=IslandPigments.Brass,Teal=IslandPigments.Pine,
        Jade=IslandPigments.Jade,Dark=IslandPigments.Sea,Black=IslandPigments.Ink,Red=IslandPigments.Cinnabar,Silk=IslandPigments.Braid,
        Heart=IslandPigments.Wick,Ivory=IslandPigments.Rice,Pink=IslandPigments.Blush,Peach=C(0xe39562),Azure=IslandPigments.Blue,
        Wood=IslandPigments.Heartwood,Bark=IslandPigments.Bark,Maple=C(0x995437),Ink=C(0x413035),Ash=C(0x687873);
    static void Rail(ForestMesh m,Vector3 a,Vector3 b,float r,Color c,int k=Gilt,int n=9)=>
        m.Tube(a,b,r,r,c,n,k,false);
    static void Band(ForestMesh m,Vector3 o,float radius,float wire,Color c,int k=Gilt,int n=40)=>
        m.SeaRing(o,X,Z,radius,wire,c,k,n,7);
    static void Line(ForestMesh m,Func<float,Vector3> f,float r,float tip,Color c,int k=Gilt,int steps=16,int sides=6){
        var pts=new Vector3[steps+1];var thickness=new float[steps+1];
        for(int i=0;i<=steps;i++){
            float t=(float)i/steps;
            pts[i]=f(t);thickness[i]=Lerp(r,tip,t);
        }
        // Sweep sets the bark UV to 1 for tree materials. ShoreKin reads
        // that value as a lantern pivot, so keep unbound wire stationary.
        int start=m.Mark;
        m.Sweep(pts,thickness,c,sides,k,false,0);
        m.Weight(start,0);
    }
    static void Cord(ForestMesh m,Vector3 a,Vector3 b,float sag,float r,Color c,int k=Braid){
        Vector3 P(float t)=>Vector3.Lerp(a,b,t)-Y*(4*t*(1-t)*sag);
        var axis=(b-a).normalized;var w=Vector3.Cross(axis,Y);
        if(w.sqrMagnitude<.01f)w=Z;
        w.Normalize();var n=Vector3.Cross(axis,w);
        Line(m,P,r,r,c,k,17);
        Line(m,u=>P(u)+r*(w*Sin(Tau*8*u)+n*Cos(Tau*8*u)),r*.17f,r*.17f,Gold,Gilt,76,4);
    }
    // A folded sheet with a convex middle rib. The edge and centre can bend
    // independently, useful for porcelain corollas, feathers and fins.
    static void Leaf(ForestMesh m,Vector3 root,Vector3 shoulder,Vector3 tip,Vector3 span,
        Vector3 crown,Color from,Color to,int k,bool vein=false,int count=11){
        Vector3 At(float u,float v){
            var arc=Vector3.Lerp(Vector3.Lerp(root,shoulder,u),Vector3.Lerp(shoulder,tip,u),u);
            float f=Pow(Max(.0001f,Sin(PI*u)),.72f);
            return arc+(span*v+crown*(1-v*v))*f;
        }
        m.Enamel(count,6,(u,v)=>At(u,2*v-1),(u,v)=>Color.Lerp(from,to,SmoothStep(0,1,u+.12f*Abs(2*v-1))),k);
        if(vein)Line(m,t=>At(.04f+.89f*t,0),span.magnitude*.063f,.0018f,Color.Lerp(to,Gold,.52f),Gilt,count,5);
    }
    // Seven-petal family mark. The same mould is in the chair, the stopper,
    // the clapper and the escutcheon on the far side of the tide.
    static void Seal(ForestMesh m,Vector3 p,Vector3 right,Vector3 up,float r,Color c,bool jewel=true){
        m.SeaRing(p,right,up,r,r*.063f,Aged,Copper,42,6);
        m.SeaRing(p,right,up,r*.895f,r*.023f,Gold,Gilt,42,5);
        for(int j=0;j<7;j++){
            float a=Tau*j/7;
            var v=(right*Sin(a)+up*Cos(a))*r;
            var h=(right*Cos(a)-up*Sin(a))*r;
            Line(m,t=>p+v*(.17f+.64f*Sin(t*PI))+h*(.14f*Sin(t*Tau)),.032f*r,.032f*r,c,Gilt,13,5);
        }
        if(jewel)m.Oval(p,Vector3.one*(.196f*r),Jade,Glaze,11,7);
    }
    // Twisted strips of ink fray into two strands at the tip. On the
    // animals they circle below the face, leaving the gaze readable.
    internal static void InkSilk(ForestMesh m,int id){
        bool animal=id%3==0;
        float h=animal?id==6?.89f:.56f:id==5?.61f:id==8?1.04f:.907f;
        float radius=id==8?.961f:animal?.679f:.742f;
        for(int i=0;i<3;i++){
            float phase=i*Tau/3;
            Vector3 Fold(float u,float v){
                float a=phase+u*3.61f;
                float edge=v*2-1;
                float w=Pow(Max(.0001f,Sin(PI*u)),.81f)*(.053f+.013f*Sin(13*u+phase));
                float tilt=1.03f*Sin(7*u+phase+.1f);
                float r=radius*(.83f+.278f*Sin(PI*u)+.126f*Sin(7*u+phase))+.149f*u*u*u;
                float y=h*(.064f+u*.983f+.071f*Sin(a*3.2f));
                return Rad(a)*(r+w*(Sin(tilt)*edge+.267f*(1-edge*edge)))+Y*(y+edge*w*Cos(tilt));
            }
            m.Enamel(39,6,Fold,(u,v)=>new Color(u,v,1),4);
            for(int j=0;j<2;j++){
                float edge=j==0?-.14f:1.127f;
                Line(m,t=>Fold(t,edge),.008f,.001f,new Color(.53f,j,.14f),4,29,4);
            }
            for(int j=0;j<7;j++){
                float u=.136f+.116f*j;
                var p=Fold(u,j%2==0?1.56f:-.56f);
                m.Oval(p,Vector3.one*(.012f+.009f*Abs(Sin(9*u))),new Color(u,.6f,0),4,5,3);
            }
        }
    }
    static void Turning(ForestMesh m,Vector3 p,float scale,Color tint,int kind,int sides,
        params (float y,float r)[] profile){
        // Keep neighbouring rings welded so the reflected sky rolls over
        // the foot, shoulder and lip in one highlight.
        m.Enamel(profile.Length-1,sides,(u,v)=>{
            var row=profile[RoundToInt(u*(profile.Length-1))];
            return p+scale*(Y*row.y+Rad(Tau*v)*Max(.0001f,row.r));
        },(u,v)=>tint,kind,true);
    }
    static void Tassel(ForestMesh m,Vector3 start,float h,float bend){
        var end=start+X*(h*bend)-Y*h;
        Cord(m,start,end,.016f,h*.027f,Red);
        m.Oval(end,new Vector3(.089f,.127f,.089f)*h,Teal,Glaze,12,8);
        Band(m,end-Y*(h*.09f),h*.077f,h*.023f,Gold,Gilt,18);
        for(int j=0;j<13;j++){
            var d=Rad(Tau*j/13);
            float l=h*(.64f+.06f*Sin(j*2.1f));
            Line(m,t=>end-Y*(l*t)+h*(d*(.038f+.077f*t)+X*(t*t*bend*.67f)+Z*(.093f*Sin(t*3))),
                h*.027f,h*.009f,j%3==0?Silk:Red,Braid,8,5);
        }
    }
}

internal sealed partial class ForestMesh {
    // Bind a group of newly built vertices to a single sway or wing hinge.
    // Keep the shade tag and the glyph UVs independent of that motion.
    internal int Mark=>p.Count;
    internal void Weight(int start,float motion){
        for(int k=start;k<p.Count;k++)uv[k]=new Vector2(uv[k].x,motion);
    }
    internal void InkMark(CharacterInfo ch,Func<float,float,Vector3> point,Color paper){
        int start=p.Count;
        Enamel(2,2,point,(s,t)=>paper,38);
        for(int i=0;i<9;i++){
            float x=(i/3)*.5f;
            var bottom=Vector2.Lerp(ch.uvBottomLeft,ch.uvBottomRight,x);
            var top=Vector2.Lerp(ch.uvTopLeft,ch.uvTopRight,x);
            grain[start+i]=Vector2.Lerp(bottom,top,(i%3)*.5f);
        }
    }
    // Smooth parametric patches share vertices. A turned piece has a wrapped
    // seam. Open sheets use one-sided tangents at the physical edges.
    public void Enamel(int rows,int columns,Func<float,float,Vector3> shape,
        Func<float,float,Color> dye,int k,bool wrap=false){
        int start=p.Count,w=wrap?columns:columns+1;
        for(int r=0;r<=rows;r++)for(int j=0;j<w;j++){
            float u=(float)r/rows,v=(float)j/columns;
            Point(shape(u,v),Vector3.up,dye(u,v),k);
        }
        for(int r=0;r<=rows;r++)for(int j=0;j<w;j++){
            int i=start+r*w+j;
            int a=j==0?(wrap?i+w-1:i):i-1,b=j==w-1?(wrap?i-w+1:i):i+1;
            var x=p[b]-p[a];
            var y=p[r==rows?i:i+w]-p[r==0?i:i-w];
            var n=Vector3.Cross(y,x);
            normals[i]=n.sqrMagnitude>1e-18f?n/Sqrt(n.sqrMagnitude):Vector3.up;
            if(r>=rows || j>=columns)continue;
            Face(i,i+w,b+w,false);Face(i,b+w,b,false);
        }
    }
}
