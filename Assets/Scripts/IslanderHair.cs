using UnityEngine;
using static UnityEngine.Mathf;
using static VillageMesh;

internal sealed partial class Islander {
    void Coiffure(VillageMesh m){
        bool girl=id==3,smith=id==4,granny=id==5,elf=id==0;
        float part=granny||girl||elf?0:id==1?.016f:id==6?-.034f:.012f;
        float high=girl?.345f:smith?.272f:granny?.292f:id==1?.302f:.285f;
        Vector3 Crown(float a,float t){
            float front=Cos(a);
            float hairline=id switch{0=>.169f,1=>.15f,2=>.171f,3=>.166f,4=>.121f,5=>.19f,_=>.143f};
            float brow=Lerp(girl?-.083f:smith?-.044f:id==1?-.059f:-.091f,hairline,
                SmoothStep(0,1,InverseLerp(-.176f,id==1||id==2?.744f:.944f,front)));
            brow+=.007f*Sin(a*4+id)*Max(0,front)+.025f*Sin(a*3+.89f*id)*Max(0,-front);
            float angle=Lerp(Asin(brow/high),PI*.4999f,t);
            var d=Rad(a+part*Sin(PI*t));
            float r=Cos(angle)*(girl?1-.139f*Pow(1-t,6)*Max(0,-front):1);
            return H+V(d.x*(Cheek+(girl?.061f:smith?.005f:id==6?.011f:granny?.044f:.025f))*r,high*Sin(angle),-.018f+d.z*(girl?.266f:smith?.228f:.24f)*r);
        }
        m.Surface(28,61,(u,t)=>Crown(u*Tau,t),hair,Hair,(u,t)=>hair*
            (.78f+.21f*Sin(t*2.37f)+.038f*Sin(Tau*29*u+3*t)));
        // Brushed sections narrow at the crown. The temples curve back past
        // the ears, leaving a readable hairline below a bun or a headband.
        int count=smith?29:24;
        for(int j=0;j<count;j++){
            float a=Tau*(j+.149f)/count;
            if(granny && Cos(a)>.062f)continue;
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
        if(id==1 || smith)Forelock(m,smith);
        if(elf || id==6 || id==2)for(int k=0;k<19;k++){
            float a=PI*.513f+PI*.974f*k/18;
            var q=Crown(a,.046f);
            var d=Rad(a);
            var tip=Crown(a-.048f,0)-Y*(.016f+.013f*Sin(k*8))+d*.006f;
            m.Sweep(t=>Arc(q,q+d*.026f-Y*.031f,tip,t),
                t=>new Vector2(.023f,.007f)*(.037f+1-t*t),
                Vector3.Cross(Y,d),hair*(.944f+.063f*Sin(k*9)),Hair,9,6);
        }
        for(int s=-1;s<=1;s+=2){
            if(granny)SilverPart(m,s);
            if(elf || girl){
                const int strands=4;
                for(int j=0;j<strands;j++){
                    float f=j/(float)(strands-1);
                    var start=H+V(part+s*.001f,(girl?.248f:.174f)+.099f*f,.153f-.045f*f);
                    var mid=H+V(s*((girl?.207f:.143f)+.074f*f),(girl?.247f:.189f)+.106f*f,
                        .239f-.068f*f);
                    var end=H+V(s*(Cheek+(girl?.047f:.025f)),
                        (girl?.005f:-.013f)-.054f*f,.069f-.158f*f);
                    m.Sweep(t=>Arc(start,mid,end,t),
                        t=>new Vector2(girl?.047f:.037f,.026f)*(.063f+Sin(PI*Pow(t,1.28f))),
                        Y,hair*(1.036f-.018f*j),Hair,24,11);
                    if(elf){
                        var wave=Color.Lerp(hair,Dye(0xad8452),.119f);
                        m.Curve(start,mid+V(0,.012f,.063f),end-Y*.009f,
                            .0018f,.00026f,wave,Hair,25);
                    }
                }
            }
            int n=elf || granny?2:id==2?0:1;
            for(int j=0;j<n;j++){
                float length=elf?.253f:girl?.295f:granny?.311f:smith?.173f:id==1?.271f:.184f;
                var start=H+V((Cheek-.027f)*s,.137f,.137f-.011f*j);
                var tip=H+V((Cheek-.017f+.011f*j)*s,.106f-length+.037f*j,.093f-.025f*j);
                if(smith || id==6){
                    start=H+V((Cheek-.055f)*s,.149f,.073f);
                    tip.z-=.013f;
                }
                var mid=H+V((Cheek+.027f+.009f*j)*s,.021f,.106f-.019f*j);
                if(granny){
                    start=H+V(s*(.142f+.013f*j),.155f,.072f);
                    mid=H+V(s*(.225f+.011f*j),-.009f,.081f-.018f*j);
                    tip=H+V(s*(.153f+.008f*j),-.158f+.029f*j,.024f-.021f*j);
                }
                if(id==1){
                    start=H+V(.105f*s,.157f,.151f);
                    mid=H+V(.168f*s,.032f,.142f);
                    tip=H+V(.136f*s,-.143f,.113f);
                }
                if(girl){tip.x-=s*.026f;tip.z+=.019f;mid.x+=s*.009f;}
                if(smith || id==6)mid=H+V((Cheek+.009f)*s,.044f,.103f);
                m.Sweep(t=>Arc(start,mid,tip,t)+X*(s*.01f*Sin(Tau*t))+(granny?Z*(.017f*Sin(t*Tau)):Vector3.zero),t=>
                    new Vector2(girl?.016f:granny?.007f:id==1?.006f:.012f,.011f)*(.05f+1-t*t),X,hair*(1.093f-.121f*j),Hair,18,8);
            }
        }
        if(elf)for(int s=-1;s<=1;s+=2){
            var root=H+V(.127f*s,.108f,.141f);
            var tip=H+V(.151f*s,-.233f,.062f);
            m.Sweep(t=>Arc(root,H+V(s*.196f,-.013f,.098f),tip,t)+X*(s*.009f*Sin(PI*2*t)),
                t=>new Vector2(.011f,.006f)*(.013f+1-t*t),X,hair,Hair,23,7);
        }
        if(id==2)return;
        if(smith || id==6)Headband(m);
        if(smith)return;
        if(girl){
            for(int s=-1;s<=1;s+=2){
                var b=H+V(.242f*s,.241f,-.068f);
                Bun(m,b,.108f);
                Vector3 Loop(float t)=>b+V(s*(.065f*Sin(t*Tau)+.034f*Sin(t*PI)),
                    -.314f*Sin(t*PI),-.051f*Sin(t*PI)+.073f*Sin(t*Tau));
                m.Sweep(Loop,t=>new Vector2(.036f,.028f)*(.841f+.183f*Sin(t*Tau)),Z,hair,Hair,40,12);
                for(int j=0;j<4;j++){
                    float a=j*1.727f;
                    m.Line(t=>Loop(t)+V(.011f*Cos(a),.023f*Sin(a),.023f),.009f,.002f,hair*(.93f+.047f*j),Hair,28,6);
                }
                var pos=b+V(-s*.024f,-.019f,.196f);
                for(int j=0;j<4;j++){
                    float a=j*.836f;
                    var p=pos+V(.048f*s*Sin(a),.073f*Cos(a),-.023f*Sin(a));
                    Blossom(m,p,Quaternion.Euler(-6,s*27,17*j),j%2==0?Dye(0xffae94):Dye(0xffdfad),j==1?.060f:.039f);
                }
                for(int j=0;j<3;j++){
                    var end=pos+V(s*(.096f+.012f*Sin(6.2f*j)),-.068f-j*.033f,-.047f);
                    m.Curve(pos,pos+V(.052f*s,-.102f,-.033f),end,.0041f,.0026f,ochre,Wood);
                    m.Egg(end,V(.018f,.009f,.009f),j==1?pearl:Dye(0xefaa81),Silk,9,6,Quaternion.Euler(0,0,-s*26));
                }
                m.Curve(pos,pos+V(.11f*s,.011f,-.076f),pos+V(.061f*s,-.104f,-.052f),.0041f,.0021f,gold);
                m.Egg(pos+V(.061f*s,-.105f,-.052f),Vector3.one*.012f,pearl,Glaze);
            }
            return;
        }
        var knot=H+(granny?V(0,-.051f,-.234f):elf?V(0,.303f,-.149f):
            id==1?V(0,.261f,-.166f):V(0,.293f,-.138f));
        float radius=elf?.135f:granny?.132f:.096f;
        Bun(m,knot,radius);
        var tie=granny?Dye(0x89899a):elf?lining:id==1?hide:indigo;
        m.Ring(knot+V(0,granny?.024f:-.048f,.016f),X*(radius*.943f),
            (granny?Y:Z)*radius,.012f,tie,Silk,25);
        if(elf){
            // Crossed hazel pins, with a cushion of moss following the bun.
            var bark=Dye(0x684438);
            Vector3 Moss(float a)=>knot+V(.142f*Sin(a),-.024f+.013f*Sin(2*a),.179f*Cos(a)+.051f);
            m.Line(t=>Moss(t*Tau),.019f,.019f,Dye(0x485833),Felt,44);
            for(int j=0;j<54;j++){
                float a=Tau*j/54;
                var p=Moss(a)+Y*(.008f*Sin(j*29))+Rad(a)*.009f;
                var tint=Color.Lerp(Dye(0x42582b),Dye(0x96a959),.47f+.46f*Cos(j*7.9f));
                m.Egg(p,V(.014f,.018f+.006f*Cos(j*4),.014f),tint,Felt,7,5);
            }
            for(int s=-1;s<=1;s+=2){
                var p=knot+V(.058f*s,-.02f,.019f);
                var tip=knot+V(.253f*s,s==1?.068f:.026f,.052f);
                m.Line(t=>Vector3.Lerp(knot+V(-s*.293f,-.114f,-.011f),tip,t),.004f,.013f,bark,Wood,16);
                var end=tip+V(.019f*s,s==1?-.145f:.044f,.023f);
                Vector3 Stem(float t)=>Arc(p,tip-Y*.026f,end,t);
                m.Line(Stem,.0043f,.0016f,lining,Linen,15,6);
                for(int i=0;i<5;i++){
                    var root=Stem(.39f+.147f*i);
                    var v=V(s*(i%2==0?.051f:-.012f),s==1?-.057f:.051f,.027f);
                    m.Sweep(t=>root+v*t+Z*(.011f*Sin(t*PI)),
                        t=>new Vector2(.014f*(.016f+Sin(t*PI)),.0034f),X,
                        i%2==0?lichen:jade*.88f,Silk,8,5);
                }
            }
        }else if(granny){
            var end=knot+V(-.241f,.128f,.016f);
            m.Rod(knot,end,.0057f,gold);
            m.Sweep(t=>end+V(-.012f*Cos(PI*t),.034f*Sin(PI*t*1.5f),-.032f*Cos(PI*t*1.5f)),
                t=>new Vector2(.0105f,.009f)*(.031f+Sin(PI*t)),Y,gold,Gold,24,7);
            var star=end-Y*.103f;
            m.Rod(end-Y*.028f,star,.0022f,gold);
            for(int k=0;k<5;k++){
                var ray=Quaternion.Euler(k*72,0,0)*Y;
                m.Line(t=>star+ray*(.026f*t),.008f,.0007f,gold,Gold,6,6);
            }
        }else if(id==6){
            // Pencil is tucked behind the carpenter's right ear, with
            // the sharpened tip clear of his headband.
            var start=H+V(.163f,-.018f,-.074f);
            var end=H+V(.238f,.103f,.093f);
            var lead=end+(end-start).normalized*.039f;
            m.Rod(start,end,.0117f,wood,Wood,8);
            m.Line(t=>Vector3.Lerp(end,lead,t),.0117f,.001f,straw,Wood,5,8);
            m.Line(t=>Vector3.Lerp(end,lead,.803f+.197f*t),.0033f,.0006f,dark,Felt,3,6);
            for(int s=-1;s<=1;s+=2){
                var q=H+V(s*.062f,.233f,.108f);
                m.Sweep(t=>Arc(q,H+V(s*.14f,.214f,.193f),H+V(s*.13f,.133f,.164f),t),
                    t=>new Vector2(.012f,.008f)*(.062f+Sin(PI*t)),X,hair,Hair,18,7);
            }
        }
    }
    // The silver hair is parted along a single seam. The front edge
    // rolls under the hairline and each comb stroke follows the skull.
    void SilverPart(VillageMesh m,int s){
        float Section(float u)=>s>0?1-u:u;
        float Groove(float f,float t)=>Tau*(7.66f*f+.123f*Sin(PI*t*1.19f+f*5)+.039f*s);
        Vector3 Draped(float f,float t){
            float arch=Clamp01((f-.084f)/.916f);
            float a=t*(1.477f-.382f*arch);
            float q=.584f+1.432f*arch+(.193f*Sin(PI*t*1.287f)-.263f*t*t)*(1-arch);
            float roll=SmoothStep(0,1,Min(1,f/.098f));
            float crown=SmoothStep(0,1,Min(1,(1-f)*4.1f));
            float sweep=Sin(PI*Pow(t,.626f));
            float furrow=.0022f*Cos(Groove(f,t))+.00041f*Sin(17*PI*f+t*3);
            float fullness=(.012f+furrow+.013f*sweep)*crown*roll;
            float tuck=.025f*(1-roll)+.022f*(1-crown)+.021f*Pow(t,11);
            float r=fullness-tuck;
            float x=Sin(a)*(.225f+r)-.0017f*(1-t);
            return H+V(s*x,(.289f+r)*Sin(q)*Cos(a),-.018f+(.24f+r)*Cos(q)*Cos(a));
        }
        Color Tint(float u,float t){
            float f=Section(u);
            float lift=.886f+.105f*Sin(PI*t)+.041f*Cos(Groove(f,t));
            return hair*(lift-.126f*Hill(t/.075f)-.049f*Hill(f/.087f));
        }
        m.Surface(36,62,(u,t)=>Draped(Section(u),t),hair,Hair,Tint,false);
        for(int k=0;k<9;k++){
            float f=.102f+.077f*k;
            m.Line(t=>Draped(f+.009f*Sin(t*7+k),.027f+.949f*t),
                .0016f,.0005f,hair*(.974f+.069f*Sin(k*13)),Hair,30,5);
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

    void Forelock(VillageMesh m,bool smith){
        Vector3 Brush(float f,float t){
            float edge=Abs(f),v=1-t;
            var root=V(.151f*f,(smith?.179f:.156f)+.007f*Sin(PI*edge)-.019f*f*f-.081f*Pow(edge,4),.153f-.086f*f*f);
            var lift=V(.171f*f+.006f,(smith?.289f:.272f)-.124f*f*f,.186f-.091f*f*f);
            var high=V(.143f*f-(smith?.029f:.013f),(smith?.274f:.328f)-.108f*f*f,.037f);
            var knot=V(.095f*f-.021f,.251f-.037f*f*f,-.148f);
            return H+v*v*v*root+3*t*v*v*lift+3*t*t*v*high+t*t*t*knot;
        }
        m.Surface(27,42,(u,t)=>Brush(u*2-1,t),hair,Hair,null,false);
        for(int i=-10;i<=10;i++){
            float f=i/10f;
            float lift=.008f+.006f*Sin(i*10.92f+2.3f);
            Vector3 Tress(float t)=>Brush(f,t)+Y*(lift*Sin(PI*t));
            m.Sweep(Tress,t=>new Vector2(.019f,.009f)*(.082f+Sin(PI*Pow(t,.822f))),
                X,hair*(1+.068f*Sin(i*8)),Hair,21,9);
            if(smith && Abs(i)<9){
                var start=Tress(.126f);
                var tip=Tress(.457f)+V(-.014f,.011f+.013f*Sin(i*8),.023f);
                m.Sweep(t=>Arc(start,Tress(.348f)+V(.019f,.013f,.018f),tip,t),
                    t=>new Vector2(.013f,.009f)*(.019f+Sin(PI*Pow(t,.778f))),X,hair*1.129f,Hair,16,8);
            }
        }
    }

    void Fringe(VillageMesh m){
        // The middle locks fall straight and the outer two part above
        // the eyebrows, leaving the ears and peach blossoms visible.
        for(int i=-3;i<=3;i++){
            float f=i/3f;
            float x=.079f*f-.005f*Sin(PI*f)+.002f*Cos(1.7f*i);
            float h=.099f+.0029f*Sin(2.3f*i)+.023f*Pow(Abs(f),5);
            var start=H+V(.36f*x,.332f,.052f);
            var mid=H+V(x*1.073f+.008f*Cos(2.26f*i),.241f,.275f-.024f*f*f);
            var end=H+V(x,h,.203f-.018f*f*f);
            m.Sweep(t=>Arc(start,mid,end,t),t=>new Vector2(.024f,.015f)*
                (.041f+Sin(PI*Pow(t,1.81f)*(Abs(i)==2?.921f:.791f))),X,hair*(.966f+.075f*Sin(9*i)),Hair,22,9);
            m.Egg(end,V(Abs(i)==2?.006f:.015f,.003f,.007f),hair,Hair,11,7);
        }
    }

    void Headband(VillageMesh m){
        bool smith=id==4;
        var cloth=smith?Dye(0xb54534):Dye(0x50688e);
        Vector3 Wrap(float u,float t){
            var a=u*Tau;
            float y=(smith?.025f:.058f)+.112f*t+(smith?.059f:.048f)*Cos(a)-.025f*Pow(Max(0,-Cos(a)),2)+.005f*Sin(2*a+.17f);
            float r=Sqrt(Max(.1f,1-Pow(y/.311f,2)));
            return H+V((Cheek+(smith?.021f:.044f))*Sin(a)*r,y,.267f*Cos(a)*r-.019f);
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
        var peak=H+Y*.377f-Z*.027f;
        Vector3 Brim(float a,float r)=>peak+Rad(a)*r+Y*(-.772f*r+.314f*r*r+
            r*.177f*Cos(a)+r*.009f*Sin(a*5));
        var fiber=Dye(0xc89f69);
        const float width=.465f;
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
