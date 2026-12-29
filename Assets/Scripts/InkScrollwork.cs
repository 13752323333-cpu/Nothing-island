using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using static InkSigns;

// Raised metal and enamel settings on dyed silk. Each scroll uses the same
// colours and silhouette as its spell, including the seven second volumes.
internal static class InkScrollwork {
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    static readonly Color gild=C(0xf5ba56),pearl=C(0xfff5db),ebony=C(0x202b3b),copper=C(0xa95035);
    internal static Mesh Make(int sign){
        var m=new ForestMesh(560+sign){Loupe=true};
        var dye=C(InkSigns.Tints[sign]);
        var ground=Color.Lerp(ebony,dye,.24f);
        var border=Color.Lerp(dye,pearl,.42f);
        Vector3 Paper(float x,float y)=>new Vector3(x,y,.023f*Sin(7.1f*y)+.027f*Cos(8*x));
        void Rod(Vector3 p,Vector3 q,float r,float end,Color c,int kind=Alloy)=>
            m.Tube(p,q,r,end,c,14,kind,false);
        void Strip(float a,float b,Color c,int kind){
            for(int j=0;j<21;j++){
                float y=(j-10.5f)*.056f;
                m.Quad(Paper(a,y),Paper(b,y),Paper(b,y+.056f),Paper(a,y+.056f),c,kind);
            }
        }
        for(int i=-4;i<=4;i++)Strip(.058f*i-.029f,.058f*i+.029f,i%2==0?ground:Color.Lerp(ground,ebony,.094f),Silk);
        for(int s=-1;s<=1;s+=2){
            var v=X*s;
            Strip(.261f*s,.27f*s,gild,Alloy);
            Strip(.27f*s,.299f*s,dye,Silk);
            Strip(.299f*s,.308f*s,gild,Alloy);
            var q=Y*(s*.588f);
            Rod(q-X*.353f,q+X*.353f,.054f,.054f,ebony,BlossomGlaze);
            Rod(q-X*.308f,q+X*.308f,.056f,.056f,ground,Silk);
            for(int k=-1;k<=1;k+=2){
                var edge=X*k;
                Rod(q+edge*.284f,q+edge*.314f,.061f,.061f,gild);
                Rod(q+edge*.339f,q+edge*.387f,.072f,.053f,gild);
                m.Bead(q+edge*.386f,.041f,dye,Crystal);
            }
            var tip=Y*(s*.406f)+Z*.052f;
            m.StarCut(tip,X*.039f,Y*.083f,Z*.015f,gild);
            for(int k=0;k<4;k++)m.Bead(tip-X*(s*(.064f+k*.045f)),.011f-.001f*k,pearl);
            var end=v*.236f-Y*.584f;
            m.Link(end-Y*.063f,Y*.05f,X*.029f,.006f,gild);
            var bead=end-Y*.14f;
            m.Bead(bead,.034f,dye,Crystal);
            for(int j=-2;j<=2;j++)
                m.Tusk(bead-Y*.016f,bead-Y*.102f,bead+v*(.018f*j)-Y*(.166f+.016f*Cos(j)),
                    .012f,gild,dye,Silk,6);
        }
        m.Wire(t=>Y*(.615f+.19f*Sin(PI*t))+X*(.27f-.54f*t),.009f,gild,38);
        m.Bead(Y*.801f,.032f,dye,Crystal);
        var at=Z*.071f;
        m.Link(at,X*.231f,Y*.25f,.009f,gild,48);
        m.Link(at,X*.214f,Y*.228f,.004f,copper,48);
        for(int i=0;i<16;i++){
            float turn=PI*i/8;
            m.Bead(at+X*(.23f*Cos(turn))+Y*(.25f*Sin(turn)),i%4==0?.019f:.01f,i%4==0?dye:pearl,Crystal);
        }
        Relief(m,at+Z*.029f,sign,dye,border);
        var result=m.Bake(InkManual.Name(sign)+" · 绣卷");result.RecalculateBounds();
        return result;
    }
    static void Relief(ForestMesh m,Vector3 center,int sign,Color c,Color tip){
        Vector3 V(float x,float y,float z=0)=>center+X*x+Y*y+Z*z;
        Vector3 Rad(float angle)=>X*Cos(angle)+Y*Sin(angle);
        void Leaf(Vector3 from,Vector3 span,float r,Color low,Color high,float curve=.022f){
            var side=Vector3.Cross(span,Z).normalized;
            m.Scute(from,span,side*r,Z*curve,r*.31f,low,high,BlossomGlaze);
        }
        void Spark(Vector3 p,float size)=>m.StarCut(p,X*size,Y*size*1.28f,Z*(size*.44f),gild);
        switch(sign){
            case Stars:case Comet:
                for(int j=0;j<(sign==Stars?2:5);j++){
                    var at=sign==Stars?V((j*2-1)*.096f,(j*2-1)*.061f):center+Rad(j*1.2566f)*.118f;
                    Spark(at,sign==Stars?.081f:.046f);
                    Leaf(at,sign==Stars?Rad(j*PI+1.23f)*.103f:new Vector3(.084f,.156f,-.02f),.025f,c,tip);
                    m.Bead(at+Z*.025f,.027f,c,Crystal);
                }
                break;
            case Return:case Tide:
                for(int i=0;i<3;i++){
                    float angle=2.0944f*i;
                    var a=center+Rad(angle)*.049f;
                    m.Tusk(a,center+Rad(angle+1.22f)*.267f,center+Rad(angle+2.26f)*.161f,.054f,c,pearl,Crystal,11);
                    m.Bead(a,.014f,pearl);
                }
                if(sign==Tide){
                    m.Oval(V(.018f,0,.065f),new Vector3(.151f,.069f,.046f),c,Crystal,16,8);
                    for(int i=-1;i<=1;i+=2)Leaf(V(-.093f,0,.064f),Y*i*.101f-X*.075f,.036f,gild,pearl);
                    m.Bead(V(.109f,.016f,.093f),.014f,ebony,Alloy);
                }else Spark(center+Z*.036f,.045f);
                break;
            case Frost:
                for(int i=0;i<6;i++){
                    var d=Rad(i*PI/3);
                    var x=Vector3.Cross(Z,d);
                    m.Brilliant(center+d*.11f,x*.033f,d*.098f,Z*.017f,c);
                    for(int j=-1;j<=1;j+=2)Leaf(center+d*.059f,d*.064f+x*.041f*j,.016f,gild,tip);
                }
                m.Bead(center+Z*.03f,.038f,pearl);
                break;
            case Dew:
                m.Brilliant(center,X*.114f,Y*.163f,Z*.053f,c,true);
                for(int i=-1;i<=1;i+=2)Leaf(V(0,-.155f,.033f),X*i*.15f+Y*.141f,.037f,gild,c);
                break;
            case Lotus:case InkManual.Bloom:case Rain:{
                bool rain=sign==Rain;
                int rings=sign==InkManual.Bloom?3:1;
                for(int k=0;k<rings;k++){
                    int n=rain?5:7;
                    var root=center-Y*(rain?0:.094f)+Z*(k*.025f);
                    for(int i=0;i<n;i++){
                        float angle=rain?i*2*PI/n:.14f+i*.474f;
                        var span=Rad(angle)*(rain?.192f:(.191f+.078f*Sin(angle))*(1-k*.23f));
                        Leaf(root,span,rain?.085f:.056f,Color.Lerp(c,copper,k*.36f),tip,.036f);
                    }
                }
                m.Bead(V(0,rain?0:-.068f,.064f),.039f,gild,Alloy);
                break;
            }
            case Thunder:
                m.Tusk(V(.114f,.173f),V(-.068f,-.061f),V(-.12f,0),.054f,c,gild,Crystal);
                m.Tusk(V(-.089f,.019f),V(.079f,.019f),V(.095f,.033f),.033f,gild,tip,Alloy);
                m.Tusk(V(.074f,.038f),V(-.067f,-.166f),V(-.102f,-.211f),.047f,gild,pearl,Alloy);
                for(int i=-1;i<=1;i+=2)Spark(V(.146f*i,-.069f*i),.031f);
                break;
            case Bamboo:
                for(int i=-1;i<=1;i++){
                    var q=V(i*.086f,-.156f);
                    int h=i==0?4:3;
                    for(int j=0;j<h;j++){
                        var end=q+Y*.088f;
                        m.Tube(q,end,.024f,.018f,c,10,Crystal,false);
                        m.Tube(q,q+Y*.015f,.026f,.026f,gild,10,Alloy,false);
                        if(j>0)Leaf(q,X*(j%2==0?.084f:-.08f)+Y*.051f+Z*.04f,.022f,gild,c);
                        q=end;
                    }
                }
                break;
            case Crane:case Dream:case InkSigns.Ember:
                for(int s=-1;s<=1;s+=2){
                    var x=X*s;
                    if(sign==Dream){
                        Leaf(center,x*.142f+Y*.143f,.084f,c,tip);
                        Leaf(center,x*.127f-Y*.136f,.068f,copper,c);
                        m.Bead(center+x*.091f+Y*.094f+Z*.046f,.023f,gild);
                    }else for(int j=0;j<5;j++)
                        Leaf(center-Y*.036f+Z*(j*.006f),x*(.154f+.043f*Sin(j*.66f))+Y*(.174f-.063f*j),
                            .033f,j%2==0?copper:c,tip);
                }
                if(sign==Crane)m.Tusk(center,V(-.072f,.193f),V(.071f,.106f),.031f,pearl,gild,Alloy);
                else m.Brilliant(center+Z*.06f,X*.029f,Y*.116f,Z*.019f,gild,true);
                break;
        }
    }
}
