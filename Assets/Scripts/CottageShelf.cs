using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;

internal sealed partial class HearthMap {
    sealed partial class Cottage {
        // Spines, page edges and thread ties use the colours of the
        // bookbinder's outdoor stall. Heights are relative to the shelf.
        void Books(Vector3 shelf,int count){
            for(int n=0;n<count;n++){
                var at=shelf+V(.009f*Sin(n*3),.071f*n,0);
                var cover=n%3==0?Blue:n%3==1?Red:dye;
                Slat(at+Y*.032f,.465f,.058f,.201f,Silk);
                for(int k=0;k<2;k++)
                    Slat(at+Y*(.006f+.054f*k),.486f,.014f,.227f,cover);
                Slat(at+V(.178f,.034f,-.106f),.027f,.068f,.017f,Edge);
                Slat(at+V(-.178f,.034f,-.106f),.019f,.068f,.017f,cover);
            }
        }

        // A profile of thrown clay, including the foot, lip and dark hollow.
        void Pot(Vector3 p,float r,Color body){
            void Band(float y,float h,float a,float b,Color c)=>
                m.Tube(p+Y*(r*y),p+Y*(r*h),r*a,r*b,c,11,8,true);
            Band(0,.21f,.55f,.66f,Beam);
            Band(.2f,1.17f,.63f,1,body);
            Band(1.17f,1.57f,1,.87f,body);
            Band(1.57f,1.93f,.87f,.43f,body);
            Band(1.93f,2.4f,.43f,.47f,body);
            Band(2.4f,2.51f,.54f,.51f,Edge);
            Band(2.51f,2.52f,.362f,.366f,Dark);
            m.Hoop(p+Y*(1.26f*r),X,Z,r*.973f,.01f,Silk,8,14);
        }
        void Posy(Vector3 stem,int count,bool blooms){
            for(int n=0;n<count;n++){
                float f=(n-(count-1)*.5f)/count;
                var tip=stem+V(f*.619f,.323f+.162f*Cos(3*n)-Abs(f)*.18f,-.029f-.036f*Sin(n));
                Link(stem,tip,.009f,C(0x546435));
                for(int j=-1;j<=1;j+=2){
                    Vector3 s=Vector3.Lerp(stem,tip,j>0?.66f:.435f);
                    var t=s+V(j*.079f,.044f,-.033f);
                    m.Tube(s,t,.006f,.029f,C(0x72a05b),5,8,false);
                    m.Tube(t,t+(t-s)*.75f,.029f,.003f,C(0x84a668),5,8,false);
                }
                if(!blooms)continue;
                var petal=n%3==0?Silk:n%3==1?C(0xe26a6b):C(0xf0a493);
                for(int j=0;j<5;j++){
                    float a=j*Tau/5f+n;
                    m.Oval(tip+V(Cos(a),Sin(a),0)*.044f,V(.041f,.04f,.022f),petal,8,6,4);
                }
                m.Oval(tip-Z*.021f,Vector3.one*.027f,Edge,7,6,4);
            }
        }
        void ReadingDesk(){
            // Keep the actual book at the existing hand and reading target.
            var page=V(1.788f,.982f,1.46f);
            Slat(page,.023f,.008f,.378f,Tea);
            for(int s=-1;s<=1;s+=2){
                for(int j=0;j<4;j++){
                    var at=page+X*(s*(.067f+j*.048f));
                    for(int k=0;k<3;k++){
                        float h=.031f+.039f*Abs(Cos(4*j+k*2));
                        Slat(at+Z*(.127f-k*.099f),.012f,.005f,h,Blue);
                    }
                }
            }
            Slat(page+V(.222f,.002f,-.124f),.049f,.005f,.049f,Red);
            Slat(V(2.415f,.893f,1.436f),.418f,.045f,.354f,Dark);
            var cup=V(2.417f,.917f,1.436f);
            m.Tube(cup,cup+Y*.141f,.062f,.11f,Celadon,12,8,false);
            m.Tube(cup+Y*.141f,cup+Y*.145f,.094f,.099f,C(0x973f19),12,8,false);
            m.Hoop(cup+Y*.143f,X,Z,.108f,.008f,Silk,8,12);
            for(int k=0;k<2;k++){
                var p=V(1.233f,.894f,1.294f+k*.226f);
                Link(p,p+X*.164f,.021f,Brass);
            }
            var brush=V(1.321f,.921f,1.219f);
            Link(brush,brush+Z*.389f,.019f,Oak);
            m.Tube(brush+Z*.389f,brush+Z*.496f,.026f,.003f,Ink,7,8,false);
        }
        void WorkShelf(){
            var c=V(1.807f,1.887f,2.116f);
            var p=c+V(0,-.589f,-.061f);
            Slat(c+Z*.063f,1.667f,1.31f,.114f,Color.Lerp(Ink,dye,.454f),8,true);
            for(int s=-1;s<=1;s+=2){
                Slat(c+X*(.816f*s),.065f,1.478f,.141f,Oak);
                Slat(c+X*(.767f*s),.011f,1.271f,.032f,Tea);
                Slat(c+V(s*.637f,-.796f,.023f),.106f,.267f,.149f,Dark);
                Link(c+V(s*.637f,-.894f,.026f),c+V(s*.637f,-.642f,-.173f),.032f,Oak);
            }
            Slat(c+Y*.658f,1.816f,.081f,.209f,Oak,0,true);
            Slat(c+V(0,.61f,-.083f),1.757f,.044f,.029f,Edge);
            Slat(p-Y*.041f,1.896f,.082f,.381f,Oak,0,true);
            Slat(p+V(0,-.031f,-.195f),1.839f,.021f,.027f,Brass,7);
            switch(id){
                case 0:
                    Pot(p-X*.379f,.151f,Celadon);
                    Posy(p+V(-.38f,.358f,0),5,false);
                    for(int j=0;j<3;j++){
                        var root=p+V(.323f+(j-1)*.219f,1.173f,0);
                        float len=.39f+(j%2)*.271f;
                        Link(root,root-Y*len,.009f,Edge);
                        var pod=root-Y*len;
                        m.Oval(pod,V(.087f,.147f,.085f),C(0xcc853b),10,9,6);
                        m.Hoop(pod,X,Z,.089f,.011f,Oak,8,11);
                        Link(pod-Y*.149f,pod-Y*.275f,.014f,Red);
                    }
                    break;
                case 1: Letters(c,p);break;
                case 2: Oars(c,p);break;
                case 3:
                    Pot(p,.209f,C(0x73b1ae));Posy(p+Y*.52f,7,true);
                    for(int j=-1;j<=1;j+=2)Pot(p+X*(j*.54f),j>0?.097f:.123f,j>0?Red:Silk);
                    break;
                case 4:
                    for(int j=-1;j<=1;j++)Bell(p+V(j*.458f,1.18f,0),j+1);
                    break;
                case 5: StarMap(c,p);break;
                case 6: DoorKeys(c,p);break;
            }
        }

        void Letters(Vector3 c,Vector3 p){
            Books(p-X*.422f,4);
            for(int k=0;k<5;k++){
                float h=.441f+.118f*Cos(k*3.02f);
                var foot=p+X*(.096f+k*.132f);
                Slat(foot+Y*(.5f*h),.117f,h,.232f,k%2==0?Blue:Red);
                Slat(foot+V(0,h-.137f,-.121f),.078f,.176f,.012f,Silk);
                for(int j=0;j<3;j++)Slat(foot+V(0,h-.096f-.041f*j,-.135f),.039f,.014f,.014f,Ink);
            }
            var paper=c+V(-.254f,.179f,-.092f);
            Link(paper+V(-.428f,.367f,0),paper+V(.476f,.367f,0),.018f,Edge);
            Link(paper+V(-.42f,.37f,0),paper+V(-.42f,.37f,.124f),.017f,Edge);
            Link(paper+V(.47f,.37f,0),paper+V(.47f,.37f,.124f),.017f,Edge);
            for(int j=-1;j<=1;j+=2){
                var half=paper+V(j*.193f,-j*.026f,0);
                Slat(half,.326f,.511f,.018f,Silk);
                Slat(half+V(0,.29f+.026f*j,0),.064f,.186f,.065f,Red);
                for(int n=0;n<9;n++)
                    Slat(half+V(-j*.169f,.219f-.055f*n,0),.027f+.023f*Sin(n*5),.055f,.015f,Silk);
                for(int n=0;n<3;n++)for(int l=0;l<4;l++)
                    Slat(half+V(.081f*n-.08f,.151f-.083f*l,-.013f),.016f,.043f+.019f*Cos(n*3+l),.008f,Ink);
                Slat(half+V(-.096f,-.164f,-.014f),.054f,.056f,.011f,Red);
            }
        }
        void Oars(Vector3 c,Vector3 p){
            // Crossed paddles rest on the two pegs, at different depths.
            for(int j=-1;j<=1;j+=2){
                var axis=V(.765f*j,.644f,0);
                var normal=V(-.644f,.765f*j,0);
                var origin=c+V(0,.038f,j>0?-.07f:-.165f);
                m.Tube(origin-axis*.673f,origin+axis*.337f,.021f,.034f,Board,8,8,true);
                var blade=origin+axis*.327f;
                Vector3 Point(float f,float a){
                    float w=.028f+.094f*Sin(PI*f);
                    return blade+axis*(.431f*f)+normal*(w*Cos(a))+Z*(.026f*Sin(a)-.03f*f*f);
                }
                for(int k=0;k<9;k++)for(int l=0;l<8;l++){
                    float f=k/9f,g=(k+1)/9f;
                    float a=Tau*l/8f,b=Tau*(l+1)/8f;
                    var tone=k==6?Silk:l%4==0?Tea:Board;
                    m.Quad(Point(f,a),Point(f,b),Point(g,b),Point(g,a),tone,8,true);
                }
                m.Oval(blade+axis*.431f-Z*.03f,Vector3.one*.029f,Brass,7,7,4);
                Link(origin-axis*.668f+normal*.068f,origin-axis*.668f-normal*.068f,.03f,Oak);
                // Silk and cinnabar grips distinguish port and starboard.

                for(int n=0;n<3;n++){
                    var band=origin-axis*(.444f-.044f*n);
                    Link(band,band+axis*.026f,.043f,j==1?Edge:Red);
                }

            }
            for(int j=-1;j<=1;j+=2){
                var at=c+V(.231f*j,.23f,-.243f);
                Link(at,at+Z*.29f,.021f,Tea);
            }
            for(int k=0;k<3;k++)
                m.Hoop(p+Y*(.035f+.059f*k),X,Z,.131f,.03f,Cord,8,14);
        }
        void Bell(Vector3 hook,int index){
            float f=index==1?1.17f:.871f;
            var c=hook-Y*(index==1?.491f:.315f);
            Link(hook,c,.013f,Red);
            m.Hoop(c+Y*.026f,X,Y,.057f,.019f,Brass,7,12);
            c-=Y*.043f;
            void Ring(float y,float h,float r,float s,Color color)=>
                m.Tube(c-Y*(y*f),c-Y*(h*f),r*f,s*f,color,13,7,true);
            Ring(0,.086f,.05f,.109f,Tea);
            Ring(.086f,.241f,.109f,.134f,Brass);
            Ring(.241f,.315f,.134f,.168f,Tea);
            Ring(.312f,.336f,.17f,.172f,Edge);
            Ring(.108f,.136f,.116f,.121f,Celadon);
            m.Oval(c-Y*(f*.358f),Vector3.one*.048f,Dark,8);
            if(index!=1)return;
            for(int i=0;i<4;i++)Ring(.141f+i*.023f,.162f+i*.023f,.125f+i*.005f,.13f+i*.005f,Silk);
        }
        void StarMap(Vector3 c,Vector3 p){
            c-=Z*.085f;
            for(int n=0;n<3;n++)m.Hoop(c,X,Y,.194f+.151f*n,.01f,n==0?Celadon:Tea,7,34);
            m.Tube(c,c-Z*.047f,.091f,.092f,Brass,12,10,false);
            var star=c+V(-.654f,.196f,-.046f);
            for(int j=0;j<9;j++){
                var next=c+V(-.508f+.141f*j,.232f*Sin(j*1.41f)+.048f*Cos(j*4),-.046f);
                Link(star,next,.007f,Silk,8,4);
                m.Oval(next,Vector3.one*(j%3==0?.037f:.026f),Edge,10,7,5);
                star=next;
            }
            for(int j=-1;j<=1;j+=2){
                var d=p+V(.617f*j,.058f,0);
                Link(d-Z*.117f,d+Z*.125f,.052f,Silk,8,10);
                Link(d-Z*.04f,d,.057f,Red,8,10);
            }
        }
        void DoorKeys(Vector3 c,Vector3 p){
            for(int j=0;j<5;j++){
                var hook=c+V((j-2)*.28f,.382f,-.041f);
                Link(hook+Z*.149f,hook-Z*.038f,.028f,Brass);
                if(j==2)continue; // The carpenter still carries this key.
                var centre=hook-Y*.108f;
                m.Hoop(hook-Z*.041f,X,Y,.032f,.009f,Edge,7,12);
                var bottom=centre-Y*(.467f+.074f*Sin(j*4));
                var metal=j==0 || j==3?Brass:Celadon;
                m.Hoop(centre,X,Y,.102f,.026f,metal,7,18);
                m.Tube(centre-Y*.123f,bottom,.024f,.024f,metal,7,7,true);
                m.Hoop(centre-Y*.207f,X,Z,.027f,.009f,Red,8,12);
                for(int l=0;l<2;l++)Link(bottom+Y*(.032f+.05f*l),bottom+V(.093f,.032f+.05f*l,0),.022f,metal,7);
            }
            Slat(p+Y*.055f,.741f,.112f,.157f,Board,0);
            Slat(p+Y*.144f,.155f,.075f,.317f,Oak,0);
        }
    }
}
