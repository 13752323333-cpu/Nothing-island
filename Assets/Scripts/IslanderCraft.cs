using UnityEngine;
using static UnityEngine.Mathf;
using static VillageMesh;

internal sealed partial class Islander {
    static readonly Vector3 scrollAxis=V(-.786f,.611f,.089f).normalized;
    static readonly Vector3 lanternAxis=V(.652f,.017f,.758f).normalized;
    static readonly Vector3 lanternOffset=lanternAxis*.197f-Y*.392f;
    static readonly Vector3 hammerAxis=V(.109f,-.44f,.892f).normalized;
    static readonly Color iron=Dye(0x544d46);
    Vector3 ToolOrigin=>id switch{1=>V(0,1.221f,.347f),3=>V(0,1.334f,.421f),
        5=>V(0,1.368f,.398f),_=>Grip(ToolSide)};

    // Rounded ends and corners follow the local grain of each fitting.
    static void Block(VillageMesh m,Vector3 center,Vector3 size,Quaternion turn,Color dye,int kind,float round=.24f){
        float Soft(float v)=>Sign(v)*Pow(Abs(v)<.00001f?0:Abs(v),round);
        m.Surface(10,20,(u,t)=>{
            float phi=PI*(t-.5f),r=Soft(Cos(phi));
            return center+turn*V(size.x*Soft(Sin(Tau*u))*r,size.y*Soft(Sin(phi)),size.z*Soft(Cos(Tau*u))*r);
        },dye,kind,(u,t)=>dye*(.86f+.14f*t+.033f*Sin(13*Tau*u)));
    }

    void Craft(VillageMesh m){
        var p=ToolOrigin;
        switch(id){
            case 0:Lantern(m,p);break;
            case 1:Scroll(m,p);break;
            case 2:Paddle(m,p);break;
            case 3:Basket(m,p);break;
            case 4:Mallet(m,p);break;
            case 5:Armillary(m,p);break;
            default:BrassKey(m,p);break;
        }
    }

    static void Lantern(VillageMesh m,Vector3 p){
        var cap=p+lanternAxis*.197f;
        var c=p+lanternOffset;
        var frame=Dye(0x724829);
        var cord=Dye(0xc1924e);
        var side=Vector3.Cross(lanternAxis,Y);
        m.Rod(p-lanternAxis*.13f,cap+lanternAxis*.028f,.015f,frame,Wood,14);
        foreach(float v in new[]{-.133f,.197f,.228f})
            m.Ring(p+lanternAxis*v,Y*.017f,side*.017f,.004f,gold);
        m.Egg(cap+lanternAxis*.028f,Vector3.one*.019f,cord,Gold);
        for(int s=-1;s<=1;s+=2)
            m.Rod(cap,c+Y*.179f+X*(s*.054f),.0036f,cord,Linen);
        Vector3 Shade(float u,float t){
            float width=.069f+.044f*Pow(Max(0,Sin(t*PI)),.49f);
            return c+Y*(.308f*(t-.5f))+Rad(Tau*u)*(width+.0015f*Sin(t*PI*28));
        }
        m.Surface(36,48,Shade,pearl,Wick,(u,t)=>{
            var amber=Color.Lerp(Dye(0xf69b31),Dye(0xffe48a),Pow(Sin(PI*Clamp(t,0,.9999f)),.68f));
            return Color.Lerp(amber,pearl,.32f*Sin(PI*t)*(.64f+.36f*Sin(u*8*Tau)));
        });
        // Translucent paper is tensioned between thin horizontal bamboo ribs.
        for(int j=1;j<13;j++){
            float h=j/13f;
            m.Line(u=>Shade(u,h)+Rad(u*Tau)*.0014f,.00142f,.00142f,Dye(0xd69c4c),Silk,36,5);
        }
        for(int j=0;j<8;j++){
            float u=j/8f;
            m.Line(t=>Shade(u,t)+Rad(u*Tau)*.0021f,.0021f,.0021f,cord,Silk,25,6);
        }
        for(int s=-1;s<=1;s+=2){
            var q=c+Y*(s*.156f);
            m.Egg(q,V(.086f,.019f,.086f),frame,Wood,24,10);
            m.Ring(q,X*.085f,Z*.085f,.005f,gold);
            m.Rod(q,q+Y*(s*.029f),.053f,frame,Wood,19);
            m.Egg(q+Y*(s*.029f),V(.055f,.008f,.055f),cord,Gold,21,8);
        }
        var knot=c-Y*.182f;
        m.Rod(knot,knot-Y*.069f,.0043f,gold,Silk);
        m.Egg(knot-Y*.076f,V(.014f,.024f,.014f),gold,Gold);
        for(int j=0;j<9;j++)m.Curve(knot-Y*.085f,knot-Y*.127f,knot-Y*.193f+Rad(j*Tau/9)*.017f,
            .0041f,.0014f,ochre,Silk,7);
    }

    static void Scroll(VillageMesh m,Vector3 c){
        var d=scrollAxis;
        var a=Vector3.Cross(d,Z).normalized;
        var b=Vector3.Cross(d,a);
        var parchment=Dye(0xf9deb5);
        var tie=Dye(0x8b402c);
        m.Rod(c-d*.327f,c+d*.327f,.043f,parchment,Linen,30);
        for(int s=-1;s<=1;s+=2){
            var cap=c+d*(s*.327f);
            m.Egg(cap,V(.043f,.043f,.004f),pearl,Linen,23,9,Quaternion.LookRotation(d));
            for(int j=1;j<=4;j++)
                m.Ring(cap+d*(s*.0031f),a*(.01f*j),b*(.01f*j),.0015f,Dye(0xc79459),Linen,23);
            m.Rod(cap,cap+d*(.022f*s),.016f,wood,Wood,14);
            m.Egg(cap+d*(s*.021f),Vector3.one*.016f,gold,Gold,12,8);
            m.Ring(c+d*(s*.273f),a*.043f,b*.043f,.002f,ochre,Linen,28);
            m.Ring(c+d*(s*.291f),a*.043f,b*.043f,.003f,gold,Gold,28);
            m.Ring(c+d*(s*.012f),a*.044f,b*.044f,.006f,tie,Silk);
        }
        var seal=c+Z*.046f;
        m.Egg(seal,V(.023f,.023f,.009f),tie,Silk);
        m.Ring(seal+Z*.009f,X*.014f,Y*.014f,.002f,gold);
        m.Curve(seal,seal-Y*.072f+X*.03f,seal-Y*.125f-X*.024f,.0042f,.0032f,tie,Silk);
    }

    static void Paddle(VillageMesh m,Vector3 p){
        var ash=Dye(0x91603c);
        m.Rod(p-Y*.809f,p+Y*.638f,.021f,ash,Wood,16);
        var end=p+Y*.642f;
        Block(m,end,V(.084f,.021f,.026f),Quaternion.identity,Dye(0xb08254),Wood,.48f);
        m.Egg(end-Y*.022f,V(.031f,.028f,.029f),ash,Wood);
        for(int j=0;j<6;j++){
            var q=p-Y*(.266f+.037f*j+(j>=3?.07f:0));
            m.Ring(q,X*.021f+Y*.004f,Z*.021f,.0029f,hide,Wood,15);
        }
        Vector3 Blade(float u,float t){
            float a=Tau*u;
            float r=.021f+.062f*SmoothStep(0,1,InverseLerp(0,.58f,t))-.022f*Pow(t,12);
            return p+V(r*Sin(a),-.688f-.583f*t,Cos(a)*(.025f-.009f*t));
        }
        m.Surface(31,29,Blade,ash,Wood,(u,t)=>ash*(.92f+.12f*Sin(Tau*9*u)-.18f*t));
        m.Line(u=>Blade(u,1),.004f,.004f,hide,Wood,28);
        m.Egg(p-Y*1.271f,V(.069f,.007f,.016f),hide,Wood,17,7);
        for(int i=0;i<2;i++)m.Line(t=>Blade(i*.5f,t),.008f,.001f,Dye(0xb28458),Wood,22,6);
        for(int j=0;j<4;j++)m.Ring(p-Y*(.689f+j*.012f),X*.024f,Z*.025f,.0068f,ochre,Linen,15);
    }

    static void Mallet(VillageMesh m,Vector3 p){
        var d=hammerAxis;
        var q=p+d*.314f;
        var rot=Quaternion.LookRotation(d);
        var across=rot*Y;
        m.Rod(p-d*.202f,q+d*.078f,.028f,wood,Wood,15);
        m.Egg(p-d*.202f,Vector3.one*.032f,hide,Wood);
        for(int i=0;i<7;i++)
            m.Ring(p+d*(.076f+i*.013f),rot*X*.028f,across*.028f,.0059f,hide,Linen,18);
        var timber=Dye(0x926444);
        m.Sweep(t=>q+across*(.342f*t-.171f),t=>new Vector2(.079f,.078f)*(.967f+.042f*Sin(PI*t)),
            d,timber,Wood,15,24,(u,t)=>timber*(.959f+.112f*Sin(Tau*17*u+t*2)));
        for(int s=-1;s<=1;s+=2){
            var cap=q+across*(.17f*s);
            m.Egg(cap,V(.077f,.012f,.076f),Dye(0xb38155),Wood,24,8,rot);
            m.Ring(cap,d*.073f,rot*X*.073f,.0052f,ochre,Wood);
        }
        for(int i=-1;i<=1;i+=2)for(int j=0;j<3;j++){
            var center=q+across*(.016f*(j-1));
            m.Ring(center,rot*V(.084f,i*.052f,0),d*.083f,.0094f,
                i==1?Dye(0xbc9a75):Dye(0x9e815f),Linen,31);
        }
        m.Egg(q+d*.083f,V(.033f,.032f,.015f),hide,Wood,16,9,rot);
    }

    // The fingers close over the top of the bow. Keep the negative
    // spaces in the bit open even at the conversation camera's distance.
    static void BrassKey(VillageMesh m,Vector3 p){
        var bronze=Dye(0xb87c43);
        var shaded=Dye(0x77442a);
        var bevel=Dye(0xe4b572);
        var bow=p-Y*.055f;
        m.Ring(bow,X*.043f,Y*.055f,.0129f,bronze,Gold,41);
        m.Ring(bow+Z*.0117f,X*.043f,Y*.055f,.0021f,bevel,Gold,41);
        m.Rod(p-Y*.107f,p-Y*.346f,.0152f,bronze,Gold,18);
        foreach(float y in new[]{.109f,.124f,.145f,.254f,.339f}){
            m.Ring(p-Y*y,X*.0153f,Z*.0153f,y==.124f?.0061f:.0043f,
                y==.145f?shaded:bevel,Gold,18);
        }
        m.Egg(p-Y*.344f,V(.017f,.009f,.017f),bronze,Gold);
        Block(m,p-Y*.296f+X*.018f,V(.018f,.036f,.01f),Quaternion.identity,bronze,Gold);
        foreach(float y in new[]{.269f,.314f})
            Block(m,p-Y*y+X*.041f,V(.016f,.011f,.011f),Quaternion.identity,bronze,Gold);
    }

    static void Basket(VillageMesh m,Vector3 p){
        var cane=Dye(0xc48c56);
        var rattan=Dye(0x916238);
        Vector3 Bowl(float u,float t){
            var r=.151f+.116f*Sin(1.36f*t);
            return p+V(r*Sin(u*Tau),-.111f+.189f*t,.831f*r*Cos(u*Tau));
        }
        m.Surface(17,72,Bowl,rattan,Linen,(u,t)=>rattan*(.835f+.145f*Sin(u*18*Tau)+.16f*t));
        for(int j=0;j<24;j++){
            float u=j/24f;
            m.Line(t=>Bowl(u,t),.007f,.006f,cane,Linen,9,5);
        }
        for(int i=0;i<9;i++){
            float v=(i+.5f)/9;
            m.Line(u=>Bowl(u,v)+Rad(u*Tau)*(.003f+.005f*Sin(12*Tau*u+i*PI)),
                .0095f,.0095f,Color.Lerp(cane,rattan,i%3*.17f),Wood,83,6);
        }
        m.Egg(p-Y*.112f,V(.157f,.015f,.128f),rattan,Wood,21,9);
        foreach(int k in new[]{0,1})
            m.Line(u=>Bowl(u,1)+Y*(.006f*Sin(22*u*Tau+PI*k)),.009f,.009f,k==0?cane:ochre,Linen,121,6);
        m.Egg(p+Y*.079f,V(.261f,.057f,.217f),Dye(0x53673b),Linen,26,11);
        for(int j=0;j<22;j++){
            float a=j*2.4f;
            var d=Rad(a);
            var start=p+Y*.085f+d*.127f;
            var tip=p+d*(.334f+.073f*Cos(j*13)) + Y*(.15f+.096f*Sin(7*j));
            var green=j%2==0?Dye(0x81a058):Dye(0x556e3d);
            m.Sweep(t=>Arc(start,start+Y*.125f+d*.09f,tip,t),
                t=>new Vector2(.034f*(.019f+Sin(PI*t)),.0045f),Vector3.Cross(Y,d),green,Linen,10,6);
            if(j%3==0){
                m.Curve(start,start+Y*.145f,tip+Y*.031f,.0037f,.0022f,green,Linen);
                m.Egg(tip+Y*.031f,V(.018f,.022f,.018f),pearl,Silk,9,7);
            }
        }
        var tones=new[]{Dye(0xffb4a7),Dye(0xffecd0),Dye(0xe9837e),Dye(0xf5c584)};
        for(int i=0;i<18;i++){
            float width=Sqrt(i/17f);
            var d=Rad(i*2.4f+.797f);
            var at=p+Y*(.264f-.109f*width*width+.026f*Sin(i*7))+
                Vector3.Scale(d,V(1,1,.849f))*(width*.257f);
            float r=.073f+.022f*Cos(i*8);
            var normal=(d*width+Y*(1.08f-width)+Z*.239f).normalized;
            m.Rod(p+Y*.058f+d*(width*.126f),at,.008f,jade,Linen,7);
            Blossom(m,at,Quaternion.LookRotation(normal,X),tones[i%tones.Length],r);
        }
    }

    static void Armillary(VillageMesh m,Vector3 p){
        var warm=Dye(0xe0b360);
        var bronze=Dye(0x805231);
        var baseAt=p-Y*.145f;
        m.Egg(baseAt,V(.113f,.028f,.099f),bronze,Wood);
        for(int j=0;j<3;j++)
            m.Ring(baseAt+Y*(.012f*j-.009f),X*(.115f-.008f*j),Z*(.099f-.006f*j),.0061f,gold);
        m.Ring(p,X*.154f,Y*.154f,.0083f,warm,Gold,42);
        m.Ring(p,Z*.15f,Y*.15f,.0061f,gold,Gold,40);
        var axis=V(.056f,.137f,.064f);
        var tilt=Quaternion.FromToRotation(Y,axis);
        var east=tilt*X;
        var north=tilt*Z;
        m.Rod(p-axis,p+axis,.0053f,bronze,Gold);
        m.Ring(p,east*.133f,north*.133f,.008f,warm,Gold,38);
        m.Ring(p,east*.126f,axis.normalized*.126f,.0046f,warm,Gold,34);
        m.Ring(p,(east+north)*.076f,axis.normalized*.108f,.0033f,gold,Gold,30);
        for(int j=0;j<24;j++){
            float a=j*Tau/24;
            var ray=V(Sin(a),Cos(a));
            m.Rod(p+ray*(j%3==0?.126f:.141f),p+ray*.161f,.0028f,warm,Gold,7);
            if(j%3==0)m.Egg(p+ray*.154f,Vector3.one*.011f,pearl,Gold,10,6);
            if(j%5==0)m.Egg(p+tilt*Rad(a)*.133f,Vector3.one*.012f,pearl,Wick,9,7);
        }
        m.Egg(p,Vector3.one*.048f,Dye(0xffcd65),Wick,18,13);
        for(int s=-1;s<=1;s+=2)m.Egg(p+axis*s,Vector3.one*.016f,warm,Gold);
        m.Ring(p+axis,X*.023f,Y*.023f,.0042f,gold);
    }
}
