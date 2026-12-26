using UnityEngine;
using static UnityEngine.Mathf;

// The sky chart and the swimmer use exactly the same vertices, markings
// and strokes of the tail. +Z faces the nose, +Y is the dorsal side.
internal sealed partial class ForestMesh {
    static readonly Vector3[] whaleShape={
        // radius, depth, height of the spine
        new Vector3(.012f,.014f,.014f),new Vector3(.58f,.391f,.055f),
        new Vector3(.865f,.69f,.058f),new Vector3(1.017f,.882f,.028f),
        new Vector3(1.087f,.97f,.012f),new Vector3(1.072f,1.017f,.004f),
        new Vector3(1.009f,.986f,0),new Vector3(.918f,.879f,.017f),
        new Vector3(.827f,.79f,.041f),new Vector3(.722f,.69f,.053f),
        new Vector3(.604f,.582f,.046f),new Vector3(.496f,.479f,.007f),
        new Vector3(.369f,.382f,-.053f),new Vector3(.271f,.306f,-.071f),
        new Vector3(.188f,.241f,-.023f),new Vector3(.168f,.185f,.08f),
        new Vector3(.21f,.106f,.192f)
    };
    static Vector3 Flank(float t,float a){
        t=Clamp01(t)*16;
        int k=Min(15,(int)t);
        float f=t-k;
        var v0=whaleShape[Max(k-1,0)];
        var v1=whaleShape[k];var v2=whaleShape[k+1];
        var v3=whaleShape[Min(16,k+2)];
        var v=v1+.5f*f*((v2-v0)+f*((2*v0-5*v1+4*v2-v3)+f*(-v0+3*v1-3*v2+v3)));
        float h=Sin(a),w=Cos(a);
        float crease=h<0 && t<9?.016f*Pow(Abs(Cos(w*33)),6)*InverseLerp(0,-.46f,h)*InverseLerp(9,6,t):0;
        return new Vector3(w*(v.x-crease),v.z+h*(v.y-crease),2.72f-.362f*t);
    }
    internal static Vector3 WhaleSection(int i,out float radius){
        var s=whaleShape[i];
        radius=Max(s.x,s.y);
        return new Vector3(0,s.z,2.72f-.362f*i);
    }
    internal static Vector3 Flipper(int side,float u,float r){
        var across=side*Vector3.right;var y=Vector3.up;var z=Vector3.forward;
        float width=Pow(Max(0,1-u),.55f)*(.667f+.469f*Sin(PI*u));
        return across*(.79f+1.67f*u)+y*(-.237f-.68f*u-.58f*Sin(PI*u)+.143f*r)+
            z*(.99f-2.24f*u-width*r+.141f*Sin(u*PI));
    }
    internal static Vector3 Fluke(int side,float u,float v){
        var across=side*Vector3.right;var y=Vector3.up;var z=Vector3.forward;
        float w=Pow(Max(0,1-u),.48f)*(.69f+.42f*Sin(4*u));
        return across*(1.77f*u)+y*(.121f+.37f*u*u+.141f*Sin(PI*v)-.076f*v)+
            z*(-2.86f-.87f*u*u-v*w-.24f*Sin(PI*u));
    }
    public void SongWhale(){
        const int hide=24,star=25;
        const int slices=65,ribs=96;
        const float tau=2*PI;
        var x=Vector3.right;var y=Vector3.up;var z=Vector3.forward;
        Color deep=C(0x112442),blue=C(0x264c70),foam=C(0x86aec0),pearl=C(0xdbe9ce),sky=C(0x61e6ed);
        int first=p.Count;
        for(int j=0;j<=slices;j++)for(int i=0;i<ribs;i++){
            float t=j/(float)slices,a=tau*i/ribs;
            var q=Flank(t,a);
            var lateral=Flank(t+.002f,a)-Flank(t-.002f,a);
            var girth=Flank(t,a+.013f)-Flank(t,a-.013f);
            var normal=Vector3.Cross(lateral,girth).normalized;
            var color=Color.Lerp(deep,blue,Clamp01(.87f-Sin(a)*.86f));
            float lip=-.171f+.071f*Sin(10*t)-.13f*Sin(3.9f*t)+.069f*Cos(t*27)*Clamp01(t*2);
            float rise=Sin(a)-lip;
            float ventral=InverseLerp(.018f,-.094f,rise)*InverseLerp(.77f,.47f,t);
            color=Color.Lerp(color,Color.Lerp(foam,pearl,-Sin(a)),ventral);
            if(Abs(rise)<.042f && t<.296f)color=deep;
            int at=Point(q,normal,color,hide);
            if(j==0)continue;
            int next=first+j*ribs+(i+1)%ribs;
            Face(at-ribs,at,next,false);Face(at-ribs,next,next-ribs,false);
        }
        foreach(int side in new[]{-1,1}){
            var across=side*x;
            Vector3 At(float t,float angle)=>Flank(t,side>0?angle:PI-angle);
            var eye=At(.263f,-.135f);
            Oval(eye, new Vector3(.047f,.135f,.164f),deep,hide,16,10);
            Oval(eye+across*.045f,new Vector3(.033f,.087f,.099f),C(0xb99352),hide,15,8);
            Oval(eye+across*.068f,new Vector3(.029f,.058f,.067f),C(0x080e26),hide,14,8);
            Oval(eye+across*.094f+y*.03f+z*.023f,Vector3.one*.017f,pearl,star,10,6);
            StemArc(eye-z*.189f+y*.051f,eye+across*.068f+y*.191f,eye+z*.17f+y*.061f,
                .014f,.006f,foam,7,hide);
            // Mouth line and the pale edge of the pleated chin.
            Vector3 Lip(float t)=>At(t,-.174f+.071f*Sin(10*t)-.13f*Sin(3.9f*t));
            for(int j=0;j<24;j++){
                var a=Lip(j*.0113f);var b=Lip((j+1)*.0113f);
                Tube(a,b,.02f,.019f,deep,6,hide,false);
                Tube(a-y*.037f,b-y*.037f,.007f,.008f,pearl,6,hide,false);
            }
            Vector3 Fin(float u,float r)=>Flipper(side,u,r);
            Vector3 Tail(float u,float v)=>Fluke(side,u,v);
            for(int j=0;j<24;j++){
                float a=j/24f,b=(j+1)/24f;
                for(int k=0;k<7;k++){
                    float u=k/7f,v=(k+1)/7f;
                    var c=k==6?foam:Color.Lerp(blue,deep,u*.71f);
                    Quad(Fin(a,u),Fin(b,u),Fin(b,v),Fin(a,v),k<2?foam:c,hide);
                    Quad(Tail(a,u),Tail(b,u),Tail(b,v),Tail(a,v),c,hide);
                }
                Tube(Fin(a,0),Fin(b,0),.052f*(1-a),.052f*(1-b),pearl,8,hide,false);
                Tube(Tail(a,0),Tail(b,0),.079f*(1-a),.079f*(1-b),blue,8,hide,false);
                if(j%2==0)Oval(Fin(a,.165f),Vector3.one*(.051f-.031f*a),sky,star,9,6);
            }
            // Seven larger points identify this whale in both sky and sea.
            for(int k=0;k<7;k++){
                float t=.18f+k*.089f;
                var q=At(t,.279f+.121f*Sin(1.56f*k));
                float s=k==0?.081f:.049f;
                Oval(q,Vector3.one*s,sky,star,12,8);
                for(int j=0;j<4;j++){
                    var dir=j<2?y*(j==0?1:-1):z*(j==2?1:-1);
                    Vane(q+across*.047f,dir*s*2.18f,Vector3.Cross(dir,x)*s*.27f,across*.012f,sky,pearl,star);
                }
            }
            for(int k=0;k<132;k++){
                float u=Range(.087f,.826f),a=Range(.141f,1.31f);
                Oval(At(u,a),Vector3.one*Range(.005f,.03f),k%5==0?pearl:foam,hide,6,4);
            }
        }
        Vane(Flank(.554f,PI*.5f),y*.329f-z*.59f,z*.286f,x*.095f,blue,deep,hide);
    }
}
