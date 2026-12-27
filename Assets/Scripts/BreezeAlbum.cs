using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// A cloth-bound fold-out map. The southern edge holds the envelope.
// Its metal pieces sit above the binding and the pressed birch leaves.
internal sealed partial class BreezeStage {
    static void Album(ForestMesh m){
        var bark=IslandPigments.Heartwood;
        var gilt=IslandPigments.Brass;
        var paper=Color.Lerp(IslandPigments.Gilt,IslandPigments.Paper,.46f);
        for(int s=-1;s<=1;s+=2){
            Bar(m,4.11f*s,0,0,.22f,4.21f,bark,0);
            Bar(m,0,s*2.044f,0,8.51f,.141f,bark,0);
            for(int j=0;j<7;j++){
                float x=4.012f+j*.023f;
                Rod(m,P(x*s,-1.97f,.038f),P(x*s,1.96f,.038f),.0116f,j%3==0?gilt:paper,0);
                float h=1.91f+.018f*j;
                Rod(m,P(-x,s*h,.036f),P(x,s*h,.036f),.01f,j%2==0?gilt:paper,0);
            }
            for(int j=-1;j<=1;j+=2){
                var pivot=P(4.181f*s,2.035f*j,.061f);
                var a=pivot-X*(s*.31f);
                var b=pivot-Y*(j*.31f);
                m.Facet(a,pivot,b,gilt,1);
                m.StemArc(a,pivot,b,.024f,.024f,Gold,5,1);
                Dot(m,pivot-P(.063f*s,.063f*j),.046f,Blue,4);
            }
            // A herbarium silhouette printed below the turning mirrors.
            for(int j=0;j<3;j++){
                Vector3 Branch(float u)=>P(s*(4.01f-.57f*u-1.09f*u*u),
                    1.66f-j*.484f+u*(.088f+j*.16f)+.146f*Sin(u*4+j),.019f);
                float scale=j==2?.67f:1;
                for(int k=0;k<14;k++){
                    float u=k*scale/14f;
                    var q=Branch(u);
                    Rod(m,q,Branch(u+.062f*scale),.014f-.008f*u,C(0x946944),0);
                    var d=Ray((s<0?-.67f:3.81f)+(k%2==0?.71f:-.24f)+.29f*Sin(k*53+j));
                    float height=m.Range(.163f,.318f);
                    var side=Vector3.Cross(d,Z);
                    var v=Color.Lerp(C(0x597652),C(0xca9655),m.Range(.16f,.87f));
                    m.Vane(q,d*height,side*(height*.284f),-Z*.008f,v,gilt,2);
                    Rod(m,q-Z*.016f,q+d*(height*.702f)-Z*.016f,.004f,gilt,1);
                }
            }
            for(int j=0;j<7;j++){
                float x=(.596f+j*.428f)*s;
                float h=1.68f+.058f*Sin(j*4.7f);
                var point=P(x,-h,.025f);
                m.StemArc(point,point+P(.107f,.115f),point+P(.24f,.034f),.011f,.009f,C(0x527780),5,1);
            }
        }
        Bar(m,0,0,.015f,.174f,4.14f,C(0x173743),0);
        for(int i=0;i<18;i++){
            var p=P(0,-1.886f+i*.222f,.051f);
            Rod(m,p-P(.053f,.052f),p+P(.054f,.014f),.009f,gilt,1);
            Rod(m,p-P(.053f,.042f),p+P(.054f,.024f),.006f,Milk,1);
        }
    }
}
