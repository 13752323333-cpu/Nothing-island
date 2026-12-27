using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using static IslandPigments;

internal sealed partial class SailBarge {
    void Lamp(Vector3 center,float height){
        m.Brocade(Lantern,10,14,(t,a)=>{
            float r=.751f*height*Pow(Max(.0001f,Sin(PI*t)),.316f);
            return center+Y*((2*t-1)*height)+Rad(-a)*r;
        },(t,a)=>Color.Lerp(C(0xb14c2f),C(0xf8cd85),.23f+.75f*Sin(PI*t)));
        for(int s=-1;s<=1;s+=2){
            var q=center+Y*s*height;
            Rod(q-Y*.052f,q+Y*.052f,height*.48f,Brass);
        }
    }
    const float Aft=-3.96f;
    static Vector3 Roof(float x,float z){
        float a=Abs(x),b=Abs(z);
        // Curved rafters and a lifted eave at all four hips.
        return V(4.77f*x,3.89f+1.635f*(1-a)*(1-a)+.81f*Pow(a*b,3)+.241f*b*b,Aft+4.18f*z);
    }
    void Cabin(){
        for(int s=-1;s<=1;s+=2){
            for(int j=-1;j<=1;j+=2){
                var p=V(2.495f*s,0,Aft+j*2.71f);
                Rod(p,p+Y*4.47f,.155f,Cinnabar,Hull,true);
                if(!rich)continue;
                Rod(p,p+Y*.311f,.251f,Bark,Hull,true);
                Rod(p+Y*.28f,p+Y*.38f,.206f,Brass);
                Rod(p+Y*3.38f,p+Y*3.54f,.202f,Gilt);
                for(int k=0;k<3;k++){
                    var size=.625f+.382f*k;
                    m.Box(p+Y*(3.641f+k*.192f),V(size,.196f,size*.531f),k==1?Brass:Heartwood,Hull,false);
                }
                for(int k=0;k<3;k++){
                    var d=V(-s,0,0);
                    var offset=p+Y*(2.917f+k*.236f);
                    Rod(offset,offset+d*(.712f-k*.108f)+Y*(.65f-k*.203f),.067f,
                        k==1?Gilt:Heartwood,Hull);
                }
                var q=Roof(s*.827f,j*.76f);
                Rod(q,q-Y*.817f,.026f,Gilt);
                Lamp(q-Y*1.275f,.467f);
                Rod(q-Y*1.715f,q-Y*2.24f,.057f,Cinnabar,Cord);
            }
            if(rich){
                // A truss joins each lifted roof wing back to the ridge.
                for(int j=-1;j<=1;j+=2){
                    var r=V(0,3.913f,Aft+s*2.71f);
                    var e=Roof(.711f*j,.6483f*s);
                    Rod(r+X*j*.51f,e,.111f,Heartwood,Hull);
                    Rod(r+X*j*2.481f,r+Y*1.676f,.108f,Patina,Hull);
                    Rod(r+X*j*.716f,r+X*j*.716f+Y*1.148f,.082f,Brass);
                }
                Rod(V(0,3.905f,Aft+s*2.71f),Roof(0,s*.6483f),.14f,Heartwood,Hull);
            }
            Rod(V(s*2.495f,3.821f,Aft-3.811f),V(s*2.495f,3.821f,Aft+3.811f),.17f,Heartwood,Hull);
            m.Box(V(0,3.819f,Aft+s*2.71f),V(6.83f,.343f,.341f),Heartwood,Hull,false);
            if(rich){
                m.Box(V(0,3.73f,Aft+s*2.89f),V(4.59f,.049f,.046f),Gilt,Metal,false);
                var center=V(2.513f*s,0,Aft);
                // Lattice sides with a circular borrowed view.
                var eye=center+Y*2.134f;
                m.Hoop(eye,Z,Y,1.196f,.092f,Brass,Metal,36);
                for(int k=-9;k<=9;k++){
                    float z=k*.241f,h=Sqrt(Max(0,1.46f-z*z));
                    var q=center+Z*z;
                    float a=h==0?3.695f:2.134f-h;
                    m.Box(q+Y*(a*.5f+.323f),V(.114f,a-.646f,.056f),Heartwood,Hull,false);
                    if(h>0)m.Box(q+Y*(2.915f+h*.5f),V(.114f,1.562f-h,.056f),Heartwood,Hull,false);
                }
                m.SailPanel(center-Z*2.71f,center-Z*2.71f+Y*.77f,center+Z*2.71f+Y*.77f,center+Z*2.71f,Pine,Hull);
                m.Box(center+Y*.75f,V(.235f,.154f,5.43f),Patina,Hull,true);
                // Tea benches clear the passage down the centre.
                m.Box(center-X*s*.41f+Y*.46f,V(.746f,.114f,4.232f),Patina,Plank,true);
                for(int j=-1;j<=1;j+=2)
                    m.Box(center-X*s*.41f+Z*j*1.783f+Y*.231f,V(.527f,.46f,.177f),Heartwood,Hull,true);
                var table=center-X*s*.54f;
                m.Box(table+Y*.701f,V(.921f,.098f,1.36f),Bark,Hull,true);
                for(int j=-1;j<=1;j+=2){
                    m.Box(table+Z*j*.57f+Y*.59f,V(.811f,.16f,.078f),Heartwood,Hull,false);
                    var q=table+Z*j*.47f-X*s*.223f+Y*.747f;
                    m.Tube(q,q+Y*.121f,.086f,.115f,Mist,11,Metal,false);
                    Rod(q+Y*.12f,q+Y*.123f,.096f,Patina);
                }
                var pot=table+Y*.916f;
                m.Oval(pot,V(.218f,.19f,.22f),Enamel,Metal,16,9);
                m.Hoop(pot+Z*.206f,Z,Y,.124f,.025f,Pine,Metal,18);
                Rod(pot-Z*.184f,pot-Z*.346f+Y*.106f,.058f,Enamel);
                Rod(pot+Y*.149f,pot+Y*.192f,.143f,Gilt);
                Rod(pot+Y*.19f,pot+Y*.235f,.049f,Pine);
            }
        }
        int divisions=rich?12:4,rows=rich?18:6;
        for(int s=-1;s<=1;s+=2)for(int i=0;i<divisions;i++){
            float u=s*i/(float)divisions,v=s*(i+1)/(float)divisions;
            for(int k=0;k<rows;k++){
                float z=2f*k/rows-1,t=2f*(k+1)/rows-1;
                var a=Roof(u,z);var b=Roof(u,t);var c=Roof(v,t);var d=Roof(v,z);
                if(rich)m.SailPanel(a,b,c,d,Sea,Tile);
                else m.Quad(a,b,c,d,Sea,Tile);
            }
        }
        for(int s=-1;s<=1;s+=2){
            Chain(f=>Roof(s,f*2-1),rows,.163f,Patina,Hull);
            Chain(f=>Roof(2*f-1,s),2*divisions,.144f,Brass,Metal);
            if(!rich)continue;
            for(int j=-16;j<=16;j++)
                Chain(t=>Roof(t*s,j/16f)+Y*.042f,divisions,.077f,j%2==0?Pine:C(0x426a62),Tile);
            for(int j=-1;j<=1;j+=2){
                var q=Roof(s,j);
                m.Oval(q,V(.148f,.267f,.158f),Brass,Metal,9,6);
                Chain(t=>q+V(.72f*s*t,.913f*t*t,.32f*j*t),8,.091f,Gilt,Metal);
            }
        }
        Chain(f=>Roof(0,2*f-1),rows,.224f,Pine,Tile);
        Chain(f=>Roof(0,2*f-1)+Y*.221f,rows,.054f,Brass,Metal);
    }
}
