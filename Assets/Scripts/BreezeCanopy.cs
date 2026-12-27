using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal sealed partial class BreezeStage {
    static void Arch(ForestMesh m){
        // A high curved lintel and three bronze hangers. Nothing opaque
        // behind the instruments. The grove fills the gaps in the joinery.
        Color teak=IslandPigments.Heartwood,lacquer=IslandPigments.Cinnabar,green=IslandPigments.Pine;
        for(int s=-1;s<=1;s+=2){
            var left=P(4.27f*s,-3.4f);
            var right=P(4.27f*s,2.11f);
            m.Tube(left,right,.172f,.146f,teak,18,0,false);
            for(int k=0;k<4;k++){
                var pt=right-Y*(k<2?.79f+k*.09f:3.33f+k*.16f);
                m.Hoop(pt,X,Z,.168f,.03f,Gold,1,24);
            }
            m.StemArc(P(s*4.23f,.73f),P(s*4.23f,1.85f),P(s*3.23f,1.85f),.109f,.055f,lacquer,9,0);
            m.StemArc(P(s*4.16f,.73f,.092f),P(s*4.16f,1.768f,.092f),P(s*3.23f,1.765f,.092f),.023f,.017f,Gold,8,1);
            for(int k=0;k<6;k++){
                var pt=P((4.29f-.064f*k)*s,1.59f+.075f*k,.074f);
                m.Box(pt,new Vector3(.648f+.12f*k,.091f,.431f),k%2==0?green:teak,k%2==0?4:0,false);
                Dot(m,pt-Z*.22f,.036f,Gold,1);
            }
            for(int k=0;k<5;k++){
                float x=(3.43f+.134f*k)*s;
                float end=1.065f-.244f*Sin(k*PI*.25f);
                Rod(m,P(x,1.73f,.28f),P(x,end,.28f),.011f,Gold);
                var at=P(x,end,.28f);
                Dot(m,at,.045f,Ice,4);
                m.Vane(at,P(-.025f*s,-.242f),X*.044f,Z*.024f,lacquer,Gold,2);
            }
        }
        Rod(m,P(-4.3f,1.92f),P(4.3f,1.92f),.151f,lacquer,0);
        for(int k=0;k<3;k++)Rod(m,P(-4.25f,1.778f+k*.092f,.14f),P(4.25f,1.778f+k*.092f,.14f),
            k==1?.053f:.023f,k==1?green:Gold,k==1?4:1);
        for(int i=-1;i<=1;i++){
            var q=P(i*2.35f,1.82f,.18f);
            Band(m,q,.147f,.039f,Gold,1,22);
            Dot(m,q-Z*.035f,.107f,Jade,4);
            for(int k=-1;k<=1;k+=2){
                var dir=X*k;
                for(int j=0;j<3;j++){
                    var point=q+dir*(.184f+.093f*j);
                    m.Vane(point,dir*.207f+Y*(.07f-.07f*j),Y*.04f,Z*.018f,Gold,Milk,1);
                }
            }
        }
        // Blue-green curved roof tiles with a double row of gold end caps.
        Vector3 Tile(float a,float v)=>P(5.31f*a,2.097f+.47f*Pow(Abs(a),6)+.49f*v*v,.39f-.85f*v);
        for(int i=0;i<58;i++){
            float a=i/29f-1,b=(i+1)/29f-1;
            for(int j=0;j<4;j++){
                float v=j*.25f,w=v+.25f;
                m.Quad(Tile(a,v),Tile(a,w),Tile(b,w),Tile(b,v),green,4);
                Rod(m,Tile(a,v),Tile(a,w),.029f,Blue,4);
            }
            Dot(m,Tile(a,0),.059f,Gold,1);
            Dot(m,Tile(a,0)-Z*.035f,.039f,Jade,4);
        }
    }
    static void Fireflies(ForestMesh m){
        for(int j=0;j<284;j++){
            float x=m.Range(-6.71f,6.71f),y=m.Range(-2.31f,3.28f);
            if(x*x*.0625f+y*y*.4f<.85f && j%5!=0)continue;
            var q=P(x,y,-m.Range(.68f,2.41f));
            float r=m.Range(.005f,.019f);
            Color c=j%4==1?Milk:j%4==3?Ice:Sky;
            m.Oval(q,new Vector3(r,r,r),c,3,6,4);
            if(j%9!=0)continue;
            for(int k=0;k<4;k++){
                var d=Ray(k*PI*.5f);
                m.Vane(q,d*r*(k%2==0?3:5),Vector3.Cross(d,Z)*r*.38f,Vector3.zero,Milk,c,3);
            }
        }
    }
}
