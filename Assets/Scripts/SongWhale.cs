using UnityEngine;
using static UnityEngine.Mathf;

// The sky chart and the swimmer use exactly the same vertices, markings
// and strokes of the tail. +Z faces the nose, +Y is the dorsal side.
internal sealed partial class ForestMesh {
    static readonly Vector3[] whaleShape={
        // radius, depth, height of the spine
        new Vector3(0,0,-.058f),new Vector3(.391f,.218f,-.028f),
        new Vector3(.534f,.351f,-.006f),new Vector3(.636f,.466f,.006f),
        new Vector3(.712f,.562f,.033f),new Vector3(.738f,.673f,.041f),
        new Vector3(.726f,.726f,.043f),new Vector3(.684f,.708f,.051f),
        new Vector3(.649f,.659f,.049f),new Vector3(.571f,.587f,.038f),
        new Vector3(.479f,.501f,.013f),new Vector3(.36f,.398f,-.028f),
        new Vector3(.263f,.322f,-.061f),new Vector3(.178f,.258f,-.053f),
        new Vector3(.136f,.197f,-.017f),new Vector3(.114f,.142f,.064f),
        new Vector3(.19f,.089f,.139f)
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
        float crease=h<0 && t<10?.014f*Pow(Abs(Cos(32*a+.83f*Sin(t*.875f))),5)*InverseLerp(0,-.46f,h)*InverseLerp(10,7,t)*InverseLerp(0,1,t):0;
        return new Vector3(w*(v.x-crease),v.z+h*(v.y-crease),2.72f-.362f*t);
    }
    internal static Vector3 WhaleSection(int i,out float radius){
        var s=whaleShape[i];
        radius=Max(s.x,s.y);
        return new Vector3(0,s.z,2.72f-.362f*i);
    }
    internal static Vector3 Flipper(int side,float u,float r){
        float bow=Sin(u*PI);
        float width=(.644f+.186f*bow)*Pow(Max(0,1-u),.56f);
        float scallop=.041f*Pow(Max(0,Cos(17.3f*PI*u)),2)*bow*(1-r);
        return new Vector3(side*(.57f+1.764f*u+.13f*bow),
            -.236f-.58f*u-.196f*bow+.091f*r,
            .963f-1.62f*u-width*r+.217f*bow+scallop);
    }
    internal static Vector3 Fluke(int side,float u,float v){
        float w=Pow(Max(0,1-u),.51f)*(.542f+.478f*Sin(3.84f*u));
        float notch=.108f*Exp(-u*24);
        return new Vector3(side*(1.379f*u),.139f+.303f*u*u+.074f*Sin(PI*v)-.059f*v,
            -2.862f-.887f*u*u-v*w-.298f*Sin(PI*u)+notch*v);
    }
    internal static Vector3 WhaleEye(int side)=>Flank(.301f,side>0?-.116f:PI+.116f);
    internal static Vector3 WhaleFinBase=>Flank(.627f,PI*.5f);
    public void SongWhale(){
        const int hide=24,star=25;
        const int ribs=96;
        var x=Vector3.right;var y=Vector3.up;var z=Vector3.forward;
        Color deep=C(0x112442),blue=C(0x264c70),foam=C(0x86aec0),pearl=C(0xdbe9ce),sky=C(0x61e6ed);
        // The pleats continue from the chin to the belly. A line of
        // tubercles crowns the flattened upper jaw, beside paired nares.
        Coat(hide,85,ribs,(t,a)=>Flank(1-t,a),(f,a)=>{
            float t=1-f;
            var color=Color.Lerp(deep,blue,Clamp01(.78f-Sin(a)*.84f));
            float lip=-.174f+.071f*Sin(10*t)-.13f*Sin(3.9f*t);
            float rise=Sin(a)-lip;
            float pleat=Pow(Abs(Cos(32*a+.83f*Sin(t*14))),5);
            float ventral=InverseLerp(.018f,-.096f,rise)*InverseLerp(.78f,.54f,t);
            return Color.Lerp(color,Color.Lerp(foam,pearl,.83f-.49f*pleat),ventral);
        });
        foreach(int side in new[]{-1,1}){
            var across=side*x;
            Vector3 At(float t,float angle)=>Flank(t,side>0?angle:PI-angle);
            var eye=WhaleEye(side);
            Oval(eye,new Vector3(.036f,.074f,.108f),deep,hide,16,10);
            Oval(eye+across*.027f,new Vector3(.018f,.046f,.057f),C(0x9d7957),hide,15,8);
            Oval(eye+across*.043f,new Vector3(.013f,.033f,.041f),C(0x080e26),hide,14,8);
            Oval(eye+across*.056f+y*.013f+z*.01f,Vector3.one*.009f,pearl,star,8,6);
            var vent=At(.284f,1.445f);
            int first=VertexCount;
            Oval(vent,new Vector3(.061f,.027f,.117f),blue,hide,13,9);
            Oval(vent+y*.017f,new Vector3(.024f,.018f,.093f),deep,hide,12,8);
            RotateFrom(first,vent,Quaternion.Euler(9,side*17,-9*side));
            for(int j=0;j<12;j++){
                float t=.021f+j*.0181f;
                var knob=At(t,.323f+.181f*Sin(t*16)+.068f*Cos(j*1.246f));
                float h=.024f+.007f*Cos(2.83f*j);
                Oval(knob,new Vector3(h*.98f,h,h*1.22f),j%4==1?foam:blue,hide,9,7);
                if(j<9)Oval(At(t,1.121f),Vector3.one*(h*.83f),blue,hide,8,6);
            }
            // The mouth line narrows at the tip. Each ring shares its
            // normal with the next one, even in a close profile.
            Coat(hide,39,7,(u,a)=>{
                float t=.002f+.288f*u;
                float d=.016f*Sqrt(4*u*(1-u));
                var lip=At(t,-.174f+.071f*Sin(10*t)-.13f*Sin(3.9f*t));
                return lip+across*(Cos(a)*d)+y*(Sin(a)*d);
            },(t,a)=>deep);
            // Closed hydrofoils have thickness at the root and a fine
            // trailing edge. Their center surfaces also drive contact.
            void Blade(bool tail){
                Coat(hide,tail?37:51,16,(u,a)=>{
                    float r=.5f-.5f*Cos(a);
                    var q=tail?Fluke(side,u,r):Flipper(side,u,r);
                    float depth=(tail?.059f:.081f)*Sqrt(4*u*(1-u))*(1.42f-u);
                    return q+y*(side*depth*Sin(a));
                },(u,a)=>{
                    float leading=InverseLerp(.64f,.99f,Cos(a));
                    float under=InverseLerp(.14f,-.42f,side*Sin(a));
                    var back=Color.Lerp(blue,deep,u);
                    return Color.Lerp(back,pearl,Max(leading*(tail?.27f:.79f),under*(tail?.71f:.93f)));
                });
            }
            Blade(false);Blade(true);
            for(int j=0;j<9;j++){
                float u=(j+.37f)/9;
                Oval(Flipper(side,u,0),Vector3.one*(.042f-.021f*u),j%3==0?sky:pearl,j%3==0?star:hide,8,6);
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
        var crest=WhaleFinBase;
        Coat(hide,21,12,(u,a)=>{
            float w=Pow(Max(0,4*u*(1-u)),.53f)*(1.5f-u);
            return crest+x*(Cos(a)*.069f*w)+y*(-.095f+.339f*u)
                -z*(Sin(a)*.24f*w+.349f*u*u-.031f);
        },(u,a)=>Color.Lerp(blue,deep,u));
    }
}
