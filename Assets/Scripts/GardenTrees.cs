using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal sealed partial class WaterGarden {
    // A branch ends in layers of broad folded sprays. The lower fringe is
    // separate, so the silhouette still reads when the thin leaves disappear.
    void Tuft(ForestMesh m,ForestMesh fine,Vector3 at,float r,bool blossom){
        Color c=leaf*m.Range(.8f,1.15f);
        float h=blossom?.55f:.34f;
        for(int i=0;i<17;i++){
            var d=Rad(2.4f*i);var side=Vector3.Cross(Y,d);
            var a=at+Y*(r*h*(i%4)*.19f);
            float w=r*m.Range(.6f,1.24f);
            Leaf(m,a,(d+Y*m.Range(-.14f,.46f))*w,side*w*.53f,c*m.Range(.68f,1.23f));
            var end=a+d*w*.73f;
            for(int k=0;k<5;k++){
                var dir=Rad(2.4f*k+end.x);
                var p=end+side*fine.Range(-.28f,.28f)*w;
                var color=blossom?Color.Lerp(c,flower,fine.Range(.19f,.95f)):c*fine.Range(.76f,1.26f);
                Leaf(fine,p,(dir+Y*fine.Range(-.47f,.62f))*r*.37f,Vector3.Cross(dir,Y)*r*.14f,color);
            }
            if(i%5==0)Drop(fine,end,m.Range(.93f,blossom?2.42f:3.65f),c,blossom?.093f:.17f);
        }
    }
    void Banyan(ForestMesh m,ForestMesh fine){
        for(int s=-1;s<=1;s+=2){
            var basePoint=V(s*6.61f,0,4.36f);
            for(int k=0;k<7;k++){
                var d=Rad(k*2.4f);
                var a=basePoint+d*2.21f-Y*2.5f;
                var b=basePoint+d*.9f+Y*2.6f;
                var c=V(s*(4.9f+.78f*d.z),6.1f+.53f*d.x,4.32f+d.x);
                var e=V(s*.46f,7.3f+s*.63f,4.56f+d.z);
                var end=e-X*(s*3.1f)+Y*.83f;
                m.Bough(new[]{a,basePoint+d*1.44f+Y*.37f,b,c,e,end},
                    new[]{.52f,.63f,.55f,.41f,.36f,.05f},Bark*m.Range(.76f,1.18f),9,2,k%2==0);
                var tip=c+V(s*m.Range(1.1f,4.61f),m.Range(2.65f,6.77f),m.Range(-3.76f,3.89f));
                var lift=c+Y*2.87f;
                m.Bough(new[]{c,c*.25f+lift*.68f+tip*.07f,lift*.44f+tip*.56f,tip},
                    new[]{.49f,.41476f,.26032f,.094f},Bark,8,2);
                Tuft(m,fine,tip,m.Range(1.73f,3.13f),false);
                if(k%2==0){
                    var q=Vector3.Lerp(c,e,.14f*k);
                    m.StemArc(q,q+V(.3f,-2.1f,.13f),q-Y*m.Range(2.76f,5.74f),.074f,.016f,Bark,5,2);
                    Drop(fine,q,m.Range(2.8f,5.2f),leaf);
                }
            }
        }
        for(int k=-2;k<=2;k++){
            var b=V(k*1.89f,7.35f-.18f*k*k,4.28f);
            var end=b+V(.37f,1.95f,.29f);
            m.StemArc(b,b+Y,end,.38f,.05f,Bark,8,2);
            Tuft(m,fine,end,2.73f,false);
            var peg=b-Z*1.4f;
            m.Tube(b,peg,.17f,.11f,Bark,7,2,false);
            Lantern(m,peg,k==0?1.4f:k<0?.92f:1.12f,k==0?.53f:.31f,k==0);
        }
        Cord(m,V(-4,6.52f,2.91f),V(4,6.52f,2.91f),1.21f,.036f,Brass);
        for(int i=0;i<29;i++){
            float t=i/28f;
            var p=V(8*t-4,6.52f-4.84f*t*(1-t),2.91f);
            fine.Tube(p,p-Y*fine.Range(.21f,.54f),.018f,.064f,Brass,6,6,false);
        }
    }
    void WeepingCherry(ForestMesh m,ForestMesh fine){
        var root=V(5.8f,0,4.72f);
        var fork=V(3.1f,4.72f,4.14f);
        m.Sweep(new[]{root-Y*3,root,root+V(-.21f,2,.12f),fork,V(2.51f,6.32f,4.3f),V(3.2f,8.59f,4.07f)},
            new[]{1.63f,1.51f,.94f,.81f,.62f,.16f},C(0x503846),14,2,true);
        for(int j=0;j<10;j++){
            var d=Rad(2.4f*j);
            m.StemArc(root+Y*2,root+d*1.34f,root+d*m.Range(2.39f,4.27f)-Y*2.1f,.43f,.046f,Bark,8,2,true);
        }
        for(int j=0;j<9;j++){
            var d=Rad(j*2.4f);
            var start=fork+Y*(j%3*.89f);
            var end=start+d*m.Range(3.3f,6.9f)-X*2.9f+Y*m.Range(1.71f,4.69f);
            var elbow=Vector3.Lerp(start,end,.44f)+V(-.83f,.86f,.16f);
            m.Bough(new[]{start,elbow,Vector3.Lerp(elbow,end,.74f)-Y*.64f,end},
                new[]{.41f,.31f,.18f,.063f},Bark,9,2,true);
            for(int k=0;k<3;k++){
                var tip=end+Rad(k*2.4f+j)*m.Range(.75f,2.42f)+Y*m.Range(.27f,1.69f);
                m.StemArc(end,end+Y*.83f,tip,.14f,.026f,Bark,6,2);
                Tuft(m,fine,tip,m.Range(1.43f,2.43f),true);
            }
            if(j%2==0)Lantern(m,elbow,m.Range(.61f,1.82f),.31f,j==0);
        }
        // Pagoda lanterns, exposed posts and lifted roof corners.
        for(int i=0;i<3;i++){
            var basePoint=V(-6.69f+i*2.31f,0,2.6f+i*2.15f);
            var p=basePoint+Y*(2.1f+i*.61f);
            m.Tube(basePoint-Y*2,p,.39f,.28f,Stone,8,1);
            m.Tube(p-Y*.16f,p,.42f,.86f,Stone,8,1);
            m.Tube(p,p+Y*.88f,.49f,.43f,flower,8,4);
            for(int s=0;s<4;s++){
                var d=Rad(s*PI*.5f+.7854f);
                var a=p+d*.63f;
                m.Tube(a,a+Y,.069f,.07f,Bark,5,5);
                var b=p+Y*.85f;
                var next=Rad((s+1)*PI*.5f+.7854f);
                m.Quad(b+d*1.25f,b+d*.21f+Y*.58f,b+next*.21f+Y*.58f,b+next*1.25f,Stone,1,true);
            }
            m.Tube(p+Y*1.39f,p+Y*1.92f,.26f,.028f,Brass,8,6,false);
        }
    }
}
