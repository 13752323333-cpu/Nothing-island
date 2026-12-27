using UnityEngine;
using static UnityEngine.Mathf;
using static VillageMesh;

// Props use the same small palette and turned fittings as the island rites.
internal sealed partial class Islander {
    void Craft(VillageMesh m){
        var p=Grip(1);
        void Handle(float top,float bottom){
            m.Rod(p-Y*bottom,p+Y*top,.027f,wood,Wood,16);
            foreach(float d in new[]{.081f,-.086f,-bottom+.007f,top-.009f})
                m.Ring(p+Y*d,X*.029f,Z*.029f,.0068f,gold,Gold,17);
            m.Egg(p-Y*bottom,V(.032f,.019f,.032f),jade,Glaze);
        }
        void Thread(Vector3 at,float h){
            m.Rod(at,at-Y*h,.005f,red,Silk);
            at-=Y*h;
            m.Egg(at,V(.025f,.034f,.025f),jade,Glaze);
            for(int j=0;j<11;j++)
                m.Curve(at,at-Y*.072f,at-Y*.133f+Rad(j*Tau/11)*.034f,.007f,.003f,red,Silk,9);
        }
        switch(id){
            case 0:{
                // Wick filters through a six-ribbed frame and pierced cap.
                Handle(.095f,.112f);
                var c=p-Y*.371f;
                m.Ring(p-Y*.149f,X*.062f,Y*.073f,.008f,gold);
                m.Surface(18,28,(u,t)=>c+Y*((t-.5f)*.284f)+Rad(Tau*u)*(.083f+.047f*Sin(t*PI)),
                    pearl,Wick,(u,t)=>Color.Lerp(Dye(0xf09935),Dye(0xffea95),Sin(t*PI)));
                for(int j=0;j<6;j++){
                    var d=Rad(Tau*j/6);
                    m.Line(t=>c+Y*((t-.5f)*.303f)+d*(.089f+.047f*Sin(PI*t)),.009f,.008f,lining,Wood,16);
                    var side=Vector3.Cross(Y,d);
                    m.Ring(c+d*.137f,side*.039f,Y*.056f,.004f,gold);
                    m.Egg(c+d*.139f,V(.012f,.021f,.012f),red,Silk,11,7);
                }
                for(int s=-1;s<=1;s+=2){
                    var cap=c+Y*(s*.154f);
                    m.Egg(cap,V(.141f,.038f,.141f),lining,Glaze,24,10);
                    m.Ring(cap,X*.139f,Z*.139f,.008f,gold);
                }
                Thread(c-Y*.181f,.059f);break;
            }
            case 1:{
                Handle(.29f,.199f);
                m.Rod(p+Y*.116f,p+Y*.283f,.058f,pearl,Linen,24);
                for(int i=0;i<3;i++)m.Ring(p+Y*(.147f+.049f*i),X*.06f,Z*.06f,.005f,red,Silk);
                Vector3 Page(float u,float v)=>p+V(.293f*u,.121f+.153f*v,.057f+.041f*Sin(u*Tau));
                m.Surface(9,28,Page,pearl,Linen,null,false);
                for(int i=0;i<5;i++)m.Line(u=>Page(.271f+u*(.47f+.097f*Sin(22*i)),.819f-i*.097f)+Z*.002f,
                    .002f,.0014f,indigo,Felt,19,5);
                m.Egg(Page(.881f,.201f)+Z*.003f,V(.018f,.019f,.004f),red,Felt,16,8);
                Thread(p-Y*.19f,.061f);break;
            }
            case 2:{
                Handle(.686f,.968f);
                m.Egg(p+Y*.684f,V(.055f,.066f,.056f),wood,Wood);
                m.Surface(19,21,(u,t)=>p+V((.048f+.076f*Sin(PI*t))*Sin(Tau*u),-.624f-.509f*t,
                    .032f*Cos(Tau*u)+.049f*t*t),ochre,Wood);
                m.Ring(p-Y*1.132f+Z*.049f,X*.049f,Z*.032f,.007f,gold);
                for(int k=0;k<9;k++){
                    var a=p+Y*(-.428f+.028f*k+(k>=5?.019f:0));
                    m.Ring(a,X*.028f+Y*.005f,Z*.029f,.0031f,k>=5 && k<=7?pearl:hide,Linen,16);
                }
                for(int i=0;i<8;i++)m.Ring(p+Y*(.383f+.016f*i),X*.032f,Z*.032f,.009f,i==2?gold:lining,Linen);
                Thread(p+Y*.403f+X*.028f,.091f);break;
            }
            case 3:{
                for(int i=0;i<7;i++){
                    var d=Rad(i*2.4f);
                    var c=p+d*(i==0?0:.146f)+Y*(i==0?.431f:.291f+.083f*Sin(17*i));
                    m.Curve(p-Y*.198f+d*.021f,p+Y*.138f-d*.057f,c,.008f,.006f,jade,Linen);
                    var a=p+Y*.131f;
                    m.Sweep(t=>Arc(a,a+d*.176f+Y*.141f,a+d*.263f+Y*.066f,t),
                        t=>new Vector2(.054f*(.021f+Sin(PI*t)),.005f),Vector3.Cross(d,Y),Dye(0x52835a),Silk,16,8);
                    Bloom(m,c,i%3==0?Dye(0xe18582):i%3==1?red:pearl,.098f);
                }
                for(int j=0;j<5;j++)m.Ring(p-Y*(.09f+.009f*j),X*.026f,Z*.03f,.008f,red,Silk);
                Thread(p-Y*.101f,.081f);break;
            }
            case 4:{
                Handle(.451f,.144f);
                var c=p+Y*.39f;
                m.Rod(c-X*.151f,c+X*.181f,.086f,wood,Wood,16);
                // He muffled the mallet so his daughter could sleep.
                for(int k=0;k<7;k++)
                    m.Ring(c-X*(.09f-k*.029f),Y*.086f+X*.027f,Z*.086f,.0166f,k%3==0?Dye(0xd0b285):straw,Linen,18);
                for(int s=-1;s<=1;s+=2){
                    var tip=c+X*(.153f*s+.013f);
                    m.Rod(tip-X*.035f,tip+X*.035f,.097f,indigo,Glaze,18);
                    m.Egg(tip+X*.034f*s,V(.014f,.097f,.097f),dark,Glaze);
                    m.Ring(tip,Y*.097f,Z*.097f,.012f,gold);
                }
                break;
            }
            case 5:{
                Handle(.173f,.139f);
                var c=p+Y*.369f;
                m.Ring(c,X*.205f,Y*.205f,.017f,gold,Gold,42);
                m.Ring(c,X*.156f-Z*.087f,Y*.172f,.009f,jade,Glaze,34);
                m.Ring(c,Z*.139f+Y*.051f,X*.123f-Y*.056f,.01f,gold);
                m.Egg(c,Vector3.one*.048f,Dye(0x8ed5d6),Wick);
                for(int i=0;i<12;i++){
                    var d=V(Sin(i*PI/6),Cos(i*PI/6));
                    m.Rod(c+d*.167f,c+d*.217f,.005f,gold);
                    m.Egg(c+d*.199f,Vector3.one*.021f,i%3==0?pearl:jade,Glaze,12,8);
                }
                Thread(p-Y*.14f,.112f);break;
            }
            default:{
                Handle(.279f,.253f);
                var c=p+Y*.363f;
                m.Ring(c,X*.091f,Y*.091f,.021f,gold);
                m.Ring(c,X*.052f,Y*.052f,.009f,jade,Glaze);
                for(int j=0;j<3;j++){
                    var a=p-Y*(.122f+j*.051f);
                    m.Rod(a,a+X*(j==1?.061f:.113f),.019f,gold);
                }
                Thread(c+X*.091f,.135f);break;
            }
        }
    }
}
