using UnityEngine;
using static UnityEngine.Mathf;
using static VillageMesh;

internal sealed partial class Islander {
    void Coiffure(VillageMesh m){
        bool girl=id==3,smith=id==4,granny=id==5,elf=id==0;
        float part=granny||girl?0:id==1?.047f:id==6?-.038f:.014f;
        float high=girl?.306f:smith?.274f:granny?.299f:.287f;
        Vector3 Crown(float a,float t){
            float front=Cos(a);
            float brow=Lerp(girl?-.174f:smith?-.083f:-.113f,girl?.092f:granny?.132f:.118f,
                SmoothStep(0,1,InverseLerp(-.286f,.907f,front)));
            brow+=.014f*Sin(a*4+id)*Max(0,front)+.025f*Sin(a*3+.89f*id)*Max(0,-front);
            float angle=Lerp(Asin(brow/high),PI*.4999f,t);
            var d=Rad(a+part*Sin(PI*t));
            float r=Cos(angle);
            return H+V(d.x*(Cheek+(girl?.042f:.022f))*r,high*Sin(angle),-.018f+d.z*(girl?.266f:.24f)*r);
        }
        m.Surface(28,61,(u,t)=>Crown(u*Tau,t),hair,Hair,(u,t)=>hair*
            (.78f+.21f*Sin(t*2.37f)+.038f*Sin(Tau*29*u+3*t)));
        // Brushed sections narrow at the crown. The temples curve back past
        // the ears, leaving a readable hairline below a bun or a headband.
        int count=smith?29:24;
        for(int j=0;j<count;j++){
            float a=Tau*(j+.149f)/count;
            float side=Sign(Sin(a));
            float thickness=1+.146f*Sin(17.17f*j);
            Vector3 Lock(float t){
                float angle=a+(.092f*Sin(2*a+id)-side*(granny?.397f:.231f))*Sin(t*PI);
                return Crown(angle,t)+Rad(angle)*(.006f*thickness*Sin(t*PI))+Y*(.004f*Sin(PI*t));
            }
            var tone=hair*(.943f+.093f*Cos(j*3.71f));
            m.Sweep(Lock,t=>new Vector2(.034f*thickness*Cos(1.41f*t),smith?.01f:.014f)*
                (.061f+Sin(PI*Pow(t,.736f))),Rad(a+PI*.5f),tone,Hair,17,8);
        }
        if(girl)Fringe(m);
        for(int k=0;k<19;k++){
            float a=PI*.513f+PI*.974f*k/18;
            var q=Crown(a,.046f);
            var d=Rad(a);
            var tip=Crown(a-.048f,0)-Y*((girl?.03f:.027f)+.022f*Sin(k*8))+d*.006f;
            m.Sweep(t=>Arc(q,q+d*.026f-Y*.031f,tip,t),
                t=>new Vector2(.023f,.007f)*(.037f+1-t*t),
                Vector3.Cross(Y,d),hair*(.944f+.063f*Sin(k*9)),Hair,9,6);
        }
        for(int s=-1;s<=1;s+=2){
            if(!girl && !smith && id!=6){
                int strands=granny?5:id==2?2:4;
                for(int j=0;j<strands;j++){
                    float f=j/(float)(strands-1);
                    var start=H+V(part,.18f+.082f*f,.154f-.067f*f);
                    var mid=H+V(s*(.135f+.11f*f),.152f+.13f*f,.251f-.063f*f);
                    var end=H+V(s*(Cheek+.009f),.013f-.084f*f,.069f-.111f*f);
                    if(!granny && id!=2){
                        mid.y-=(s>0 || elf?.041f:.025f)*(1-f);
                        mid.z+=.024f*(1-f);
                    }
                    m.Sweep(t=>Arc(start,mid,end,t),
                        t=>new Vector2(granny?.041f:.053f,.024f)*(.063f+Sin(PI*Pow(t,1.39f))),
                        Y,hair*(1.079f-.036f*j),Hair,22,10);
                }
            }
            int n=elf || girl?3:granny?2:1;
            for(int j=0;j<n;j++){
                float length=elf?.327f:girl?.231f:granny?.136f:smith?.157f:.138f;
                var start=H+V((Cheek-.027f)*s,.137f,.137f-.011f*j);
                var tip=H+V((Cheek-.017f+.011f*j)*s,.106f-length+.037f*j,.093f-.025f*j);
                if(smith || id==6){
                    start=H+V((Cheek-.055f)*s,.149f,.073f);
                    tip.z-=.013f;
                }
                var mid=H+V((Cheek+.027f+.009f*j)*s,.021f,.106f-.019f*j);
                if(smith || id==6)mid=H+V((Cheek+.009f)*s,.044f,.103f);
                m.Sweep(t=>Arc(start,mid,tip,t)+X*(s*.01f*Sin(Tau*t)),t=>
                    new Vector2(girl?.026f:.019f,.014f)*(.05f+1-t*t),X,hair*(1.093f-.121f*j),Hair,18,8);
            }
        }
        if(id==2)return;
        if(smith || id==6)Headband(m);
        if(smith)return;
        if(girl){
            for(int s=-1;s<=1;s+=2){
                var b=H+V(.232f*s,.157f,-.092f);
                Bun(m,b,.112f);
                Bun(m,b+V(.026f*s,-.151f,-.024f),.071f);
                var pos=b+V(s*.029f,.007f,.101f);
                for(int j=0;j<4;j++){
                    float a=j*.836f;
                    var p=pos+V(.057f*s*Sin(a),.068f*Cos(a),-.023f*Sin(a));
                    Blossom(m,p,Quaternion.Euler(-6,s*27,17*j),j%2==0?Dye(0xffae94):Dye(0xffdfad),j==1?.045f:.034f);
                }
                m.Curve(pos,pos+V(.11f*s,.011f,-.076f),pos+V(.061f*s,-.104f,-.052f),.0041f,.0021f,gold);
                m.Egg(pos+V(.061f*s,-.105f,-.052f),Vector3.one*.012f,pearl,Glaze);
            }
            return;
        }
        var knot=H+(granny?V(0,-.051f,-.234f):elf?V(0,.284f,-.149f):
            id==1?V(0,.214f,-.191f):V(0,.276f,-.138f));
        float radius=elf?.127f:granny?.132f:.093f;
        Bun(m,knot,radius);
        var tie=granny?Dye(0x89899a):elf?lining:id==1?hide:indigo;
        m.Ring(knot+V(0,granny?.024f:-.048f,.016f),X*(radius*.943f),
            (granny?Y:Z)*radius,.012f,tie,Silk,25);
        if(elf){
            var twig=V(.249f,.072f,-.043f);
            m.Rod(knot-twig,knot+twig,.007f,wood,Wood);
            for(int s=-1;s<=1;s+=2){
                var p=knot+V(s*.108f,-.031f,.042f);
                for(int i=0;i<5;i++){
                    float a=.197f+i*.351f;
                    var end=p+V(s*(.067f+.103f*Sin(a)),.117f*Cos(a),.087f*Sin(a*2));
                    Vector3 Leaf(float t)=>Arc(p,Vector3.Lerp(p,end,.49f)+Y*.066f,end,t);
                    m.Sweep(Leaf,t=>new Vector2(.029f*(.036f+Sin(t*PI)),.008f),Y,
                        i%2==0?lichen:jade*.74f,Silk,11,7);
                    m.Line(t=>Leaf(t)+Z*.005f,.0039f,.0006f,accent,Silk,9,5);
                }
                for(int k=0;k<4;k++)
                    m.Egg(p+V(s*.028f*k,.014f*Sin(7*k),.031f),Vector3.one*.013f,k==3?pearl:gold,Gold,10,6);
            }
        }else if(granny){
            var d=V(.224f,.052f,.005f);
            m.Rod(knot-d,knot+d,.0063f,gold);
            m.Egg(knot-d,V(.017f,.016f,.012f),pearl,Glaze,14,9);
        }else if(id==6){
            var stick=V(.247f,.027f,-.026f);
            m.Rod(knot-stick,knot+stick,.0093f,straw,Wood,9);
            m.Line(t=>knot+stick*(1+.131f*t),.0093f,.002f,indigo,Felt,4);
            m.Ring(knot-stick*.741f,Y*.011f,Z*.011f,.0039f,gold);
        }
    }
    void Bun(VillageMesh m,Vector3 at,float r){
        m.Egg(at,V(r,r*.958f,r*.976f),hair,Hair,26,16);
        for(int i=0;i<9;i++){
            float a=i*Tau/9;
            Vector3 Lock(float t){
                var q=Rad(a+t*2.099f);
                float x=Sin(PI*t);
                return at+r*V(q.x*x,-Cos(PI*t)*.908f,q.z*x);
            }
            m.Sweep(Lock,t=>new Vector2(.253f,.123f)*r*(.083f+Sin(t*PI)),
                Rad(a+PI*.5f),hair*(.91f+.127f*Sin(i*7)),Hair,16,7);
        }
    }

    void Fringe(VillageMesh m){
        for(int i=-5;i<=5;i++){
            float f=i/5f;
            float x=.182f*f;
            float h=.069f+.009f*Sin(7*i)+.027f*Pow(Abs(f),5);
            var start=H+V(.36f*x,.293f,.052f);
            var mid=H+V(x*.889f,.234f,.285f-.069f*f*f);
            var end=H+V(x,h,.229f-.077f*f*f);
            m.Sweep(t=>Arc(start,mid,end,t),t=>new Vector2(.031f,.015f)*
                (.101f+Sin(PI*Pow(t,1.87f)*.837f)),X,hair*(.962f+.096f*Sin(9*i)),Hair,22,9);
            m.Egg(end,V(.019f,.006f,.009f),hair,Hair,11,7);
        }
    }

    void Headband(VillageMesh m){
        bool smith=id==4;
        var cloth=smith?Dye(0x933325):Dye(0x293c53);
        Vector3 Wrap(float u,float t){
            var a=u*Tau;
            float y=.092f+.074f*t+.024f*Cos(a)-.044f*Pow(Max(0,-Cos(a)),2)+.01f*Sin(a+.917f);
            float r=Sqrt(Max(.1f,1-Pow(y/.311f,2)));
            return H+V((Cheek+.049f)*Sin(a)*r,y,.27f*Cos(a)*r-.019f);
        }
        m.Surface(9,54,Wrap,cloth,Linen,(u,t)=>cloth*(.931f+.119f*Sin(14*t+2*Tau*u)));
        foreach(float t in new[]{0f,.92f})
            m.Line(u=>Wrap(u,t),.0068f,.0068f,cloth*.83f,Linen,53,6);
        var knot=Wrap(.521f,.341f);
        m.Egg(knot,V(.044f,.037f,.024f),cloth,Silk);
        for(int s=-1;s<=1;s+=2)
            m.Sweep(t=>knot+V(s*.089f*t,-(.17f+.044f*s)*t,-.035f*Sin(PI*t)-.051f*t),
                t=>new Vector2(.032f-.008f*t,.008f),X,cloth,Silk,15);
    }

    static void Blossom(VillageMesh m,Vector3 at,Quaternion turn,Color c,float r){
        for(int k=0;k<5;k++){
            float a=Tau*k/5;
            var d=V(Cos(a),Sin(a));
            // A ridged, slightly cupped silk petal instead of a round bead.
            var side=V(-d.y,d.x,0);
            Vector3 Petal(float u,float v){
                float x=2*u-1;
                float width=Pow(Max(0,Sin(PI*v)),.54f)*(.6f+.52f*v);
                var lift=.11f*x*x+.19f*v*v+.071f*Sin(PI*v)-.049f*Hill(x*3.5f)*v;
                return at+turn*(r*(d*(.077f+.99f*v-.09f*v*v*Hill(x*2.89f))+
                    side*(x*.447f*width)+Z*lift));
            }
            m.Surface(7,6,Petal,c,Silk,(u,v)=>Color.Lerp(c*.694f,Color.Lerp(c,pearl,.253f),v),false);
            m.Line(t=>Petal(.5f,.02f+.83f*t)+turn*Z*.0012f,r*.018f,r*.006f,Color.Lerp(c,pearl,.379f),Silk,8,5);
        }
        m.Egg(at+turn*Z*(.15f*r),Vector3.one*(r*.314f),gold,Gold,11,8);
    }
    void StrawHat(VillageMesh m){
        var peak=H+Y*.447f-Z*.027f;
        Vector3 Brim(float a,float r)=>peak+Rad(a)*r+Y*(-.769f*r+.385f*r*r+
            r*.081f*Cos(a)+r*.017f*Sin(a*5));
        var fiber=Dye(0xc09153);
        const float width=.512f;
        m.Surface(23,83,(u,t)=>Brim(u*Tau,t*width),fiber,Wood,
            (u,t)=>fiber*(.997f+.073f*Sin(Tau*58*u)+.064f*Cos(61*t)));
        m.Surface(11,64,(u,t)=>Brim(u*Tau,t*width)-Y*.012f,hide,Wood);
        for(int i=1;i<=18;i++){
            float r=width*i/18;
            m.Line(t=>Brim(Tau*t,r),i==18?.012f:.0043f,i==18?.012f:.0043f,
                i==18?ochre:fiber*.878f,Wood,61,5);
        }
        for(int k=0;k<33;k++){
            float a=Tau*k/33;
            m.Line(t=>Brim(a,width*t)-Y*.013f,.0061f,.004f,fiber*.781f,Wood,9,5);
        }
        for(int s=-1;s<=1;s+=2)m.Curve(H+V(.228f*s,.14f,.041f),H+V(.181f*s,-.104f,.071f),
            H+V(0,-.261f,.135f),.0041f,.0054f,hide,Linen,24);
    }
}
