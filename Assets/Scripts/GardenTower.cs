using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal sealed partial class WaterGarden {
    void Watchtower(ForestMesh m,ForestMesh fine){
        var foot=V(-1.6f,0,7.64f);
        // A weathered living stump carries a two-tier lookout. The exterior
        // walk winds up its trunk and meets the boarded gallery.
        m.Sweep(new[]{foot-Y*4,foot,foot+Y*2.32f,foot+Y*6.5f,foot+Y*9.8f},
            new[]{3.67f,3.14f,2.34f,2.17f,1.92f},C(0x984427),24,2,true,.105f);
        for(int i=0;i<14;i++){
            var d=Rad(i*2.4f);
            m.StemArc(foot+d*1.7f+Y*5.1f,foot+d*3.1f,foot+d*5.4f-Y*3.2f,.67f,.13f,Bark,9,2,true);
            var q=foot+d*2.3f+Y*2.3f;
            var b=foot+d*3.77f+Y*8.42f;
            m.Tube(q,b,.236f,.21f,Wood,8,5,true);
            Drop(fine,b,fine.Range(.94f,4.11f),leaf);
        }
        for(int i=0;i<47;i++){
            float a=i*Tau/32;
            var d=Rad(a);var e=Rad(a+.19635f);
            var b=foot+Y*(.19f+i*.18f);
            m.Quad(b+d*1.84f,b+e*1.84f,b+e*3.66f,b+d*3.66f,Wood*m.Range(.81f,1.21f),5,true);
            m.Quad(b+d*3.66f,b+e*3.66f,b+e*3.66f-Y*.138f,b+d*3.66f-Y*.138f,Bark,5);
            if(i%3==0){
                var q=b+d*3.58f;
                m.Tube(q-Y*.16f,q+Y*.87f,.064f,.064f,Bark,6,5,false);
                m.Tube(q+Y*.87f,b+Rad(a+.58905f)*3.58f+Y*1.41f,.043f,.043f,Brass,5,6,false);
            }
        }
        var deck=foot+Y*8.47f;
        m.Tube(deck-Y*.3f,deck,4.2f,4.23f,Wood,24,5);
        for(int k=0;k<2;k++){
            var p=deck+Y*(k*4.14f);
            float r=k==0?2.81f:1.58f;
            m.Tube(p,p+Y*3,r*.94f,r*.94f,C(0xfdb261),16,4,true);
            for(int j=0;j<16;j++){
                var d=Rad(j*Tau/16);var e=Rad((j+1)*Tau/16);
                var q=p+d*r;var b=p+e*r;
                m.Tube(q,q+Y*3.1f,.137f,.132f,Wood,7,5);
                for(int n=0;n<4;n++)m.Tube(q+Y*(n*.84f+.22f),b+Y*(n*.84f+.22f),.079f,.079f,Wood,6,5,false);
                var edge=p+Y*3;
                var top=edge+Y*(k==0?1.44f:2.65f);
                var a=edge+d*r*1.53f;var c=edge+e*r*1.53f;
                m.Quad(a,c,top+e*r*.38f,top+d*r*.38f,C(0x425260)*m.Range(.79f,1.24f),5,true);
                m.Tube(a,top+d*r*.38f,.077f,.056f,Brass,5,6,false);
                if(k==0 && j%4==0)Lantern(m,a,.71f,.32f,j==12);
            }
        }
        var cap=foot+Y*18.24f;
        m.Tube(cap,cap+Y*2.6f,.64f,.012f,Brass,11,6);
        for(int k=0;k<24;k++){
            var d=Rad(k*2.4f);
            var p=foot+d*2.41f+Y*fine.Range(.52f,7.47f);
            fine.Tube(p,p+Y*.19f,.47f,.4f,C(0xee9c45),11,5,false);
            fine.Tube(p-Y*.054f,p,.28f,.45f,flower,10,4,false);
        }
    }

    void Moonship(ForestMesh m,ForestMesh fine){
        // Carvel planking follows the raised prow and stern. No flat billboard
        // sails: both camber and twist change between the spar and the foot.
        var keel=V(0,.17f,4.26f);
        Vector3 Hull(float x,float t,int side){
            float u=x*x;
            return keel+V(x*(5.91f+t*.92f),-.81f+t*(1.76f+2.81f*u*u)+u*.52f,side*(1-u)*(.24f+1.06f*t));
        }
        for(int s=-1;s<=1;s+=2){
            for(int j=0;j<28;j++){
                float x=j/14f-1,u=(j+1)/14f-1;
                for(int i=0;i<7;i++){
                    float t=i/7f,w=(i+1)/7f;
                    var ink=i==6?C(0xeac683):Color.Lerp(C(0x2c384e),C(0x60889a),.11f*i);
                    // Both gunwales need outward collision normals. The
                    // inward bank would otherwise eject a passing capsule.
                    float left=s>0?x:u,right=s>0?u:x;
                    m.Quad(Hull(left,t,s),Hull(right,t,s),Hull(right,w,s),Hull(left,w,s),ink,i==6?6:5,true);
                }
                var a=Hull(x,1,s);var b=Hull(u,1,s);
                m.Tube(a,b,.089f,.089f,C(0xc6d5df),6,6,false);
                if(j%2==0)m.Tube(Hull(x,.19f,s),a,.054f,.055f,Wood,6,5,false);
                if(s>0)m.Quad(a,b,Hull(u,1,-1),Hull(x,1,-1),C(0x6f584a),5,true);
            }
        }
        var mast=keel+X*.31f;
        m.Tube(mast,mast+Y*12.7f,.214f,.081f,C(0x45516a),11,5);
        for(int side=-1;side<=1;side+=2){
            float height=side==1?11.9f:10.32f;
            float reach=side==1?4.11f:5.29f;
            var pole=mast+Y*height;
            Cord(m,pole,Hull(side,1,1),.46f,.036f,C(0xbac9cc));
            Vector3 Cloth(float t,float y){
                float w=reach*(.12f+.88f*Pow(y,.74f));
                float bow=Sin(PI*t)*Sin(PI*y);
                return pole+V(side*(.17f+t*w),-y*(height-2.19f)+t*t*y*1.78f,
                    -.22f-bow*1.59f-.37f*Sin(t*5+y*4)*y);
            }
            for(int i=0;i<23;i++){
                float u=i/23f,v=(i+1)/23f;
                for(int j=0;j<16;j++){
                    float a=j/16f,b=(j+1)/16f;
                    var ink=Color.Lerp(C(0x568bb4),C(0xc9ebef),u+.24f*Sin(j*.47f));
                    bool border=i==22||j==15||j==0;
                    m.SailPanel(Cloth(a,u),Cloth(b,u),Cloth(b,v),Cloth(a,v),border?flower:ink,border?6:8);
                    if(i%5==2)fine.Tube(Cloth(a,u),Cloth(b,u),.033f,.033f,C(0x42618a),4,5,false);
                }
            }
            m.Tube(Cloth(0,1),Cloth(1,1),.084f,.071f,Wood,7,5);
            Lantern(m,Hull(side,1,1)-Z*.13f,.47f,.37f);
        }
        var boom=mast+V(0,4.25f,-2.09f);
        m.Tube(boom,boom+Z*2.16f,.085f,.11f,Wood,7,5);
        Lantern(m,boom,.49f,.51f,true);
        for(int k=-6;k<=6;k++){
            float u=k*.149f;
            var q=Hull(u,1,-1);
            fine.Tube(q-Y*.59f,q-Y*.42f,.09f,.099f,flower,8,4,false);
        }
    }
}
