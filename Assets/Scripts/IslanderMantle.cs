using UnityEngine;
using static UnityEngine.Mathf;
using static VillageMesh;

internal sealed partial class Islander {
    static readonly Color straw=Dye(0xc39559),hide=Dye(0x573827),lichen=Dye(0x8ca755);

    void Belt(VillageMesh m){
        bool girl=id==3,worker=Artisan;
        var dye=id switch{0=>Dye(0x32452c),3=>Dye(0xd97574),5=>lining,6=>Dye(0x573e2c),_=>hide};
        float width=Waist+(worker?.062f:.038f);
        float depth=Depth+(worker?.052f:.034f);
        float height=girl?.11f:id==5?.147f:worker?.113f:.086f;
        Vector3 Loop(float a,float t){
            float r=.005f*Sin(PI*t)+.003f*Sin(7*a);
            return V((width+r)*Sin(a),1.186f+(t-.5f)*height+.01f*Sin(a),(depth+r)*Cos(a));
        }
        if(id==2){
            // Twisted hemp tucked through a loop at the left hip.
            for(int j=0;j<3;j++){
                float phase=j*Tau/3;
                Vector3 Braid(float u){
                    float a=u*Tau;
                    return Loop(a,.5f)+.012f*(Rad(a)*Sin(phase+31*a)+Y*Cos(phase+31*a));
                }
                m.Line(Braid,.014f,.014f,j==1?straw:Dye(0x9c7a50),Linen,199,6);
            }
            var knot=Loop(-.574f,.494f)+Z*.023f;
            m.Ring(knot,Y*.028f,X*.018f,.013f,straw,Linen,16);
            for(int side=-1;side<=1;side+=2){
                var tip=knot+V(side*.042f,-.249f-.039f*side,.051f);
                Vector3 Cord(float t)=>Arc(knot,knot+V(side*.036f,-.073f,.037f),tip,t);
                m.Line(Cord,.014f,.011f,straw,Linen,21,7);
                m.Line(t=>Cord(t)+Rad(t*Tau*9)*.011f,.004f,.003f,ochre,Linen,46,5);
                m.Ring(tip,X*.013f,Z*.013f,.0046f,hide,Linen,12);
            }
            return;
        }
        m.Surface(8,64,(u,t)=>Loop(u*Tau,t),dye,female?Silk:Leather,
            (u,t)=>dye*(.819f+.184f*Sin(t*PI)+.064f*Cos(Tau*u*12-3*t)));
        foreach(float f in new[]{0,1}){
            m.Line(u=>Loop(u*Tau,f),.0087f,.0087f,dye*.82f,Linen,63,6);
            m.Line(u=>Loop(u*Tau,Lerp(.113f,.887f,f)),.0024f,.0024f,girl?lining:dye*1.56f,Linen,61,5);
        }
        var buckle=Loop(0,.5f)+Z*.014f;
        if(girl){
            var bow=Loop(PI,.5f);
            for(int s=-1;s<=1;s+=2){
                m.Ring(bow+X*(s*.078f)-Z*.015f,V(s*.077f,.021f,-.013f),Y*.038f,.014f,robe,Silk);
                m.Sweep(t=>bow+V(s*.089f*t,-.239f*t,-.066f*t-.017f*Sin(PI*t)),
                    t=>new Vector2(.021f+.013f*t,.005f),X,dye,Silk);
            }
            m.Egg(bow,V(.039f,.037f,.036f),robe,Silk);
            return;
        }
        if(female){
            m.Egg(buckle,V(.037f,.033f,.015f),gold,Gold);
            m.Egg(buckle+Z*.011f,V(.027f,.025f,.011f),id==0?jade:lining,Glaze);
            if(id==0){
                var tie=Dye(0x5d4930);
                for(int i=-1;i<=1;i+=2){
                    var at=Loop(i*.617f,.49f)+Z*.012f;
                    Vector3 Sash(float v)=>at+V(i*(.039f*v+.009f*Sin(PI*v)),
                        -(.381f-.037f*i)*v,.113f*v+.011f*Sin(PI*v));
                    m.Sweep(Sash,v=>new Vector2(.016f+.006f*v,.005f),X,tie,Felt,19,8);
                    for(int k=-1;k<=1;k+=2)m.Line(v=>Sash(v)+V(k*(.014f+.006f*v),0,.004f),
                        .0026f,.0018f,hide,Linen,15,5);
                    m.Line(t=>Loop(t*Tau,.36f+.21f*i*Sin(t*Tau)) +Rad(t*Tau)*.007f,.008f,.008f,tie,Felt,66,6);
                }
                var knot=Loop(.617f,.514f)+Z*.021f;
                m.Ring(knot+V(.007f,-.084f,.042f),V(-.006f,.086f,-.038f),X*.024f,.0066f,tie,Linen);
                m.Egg(knot,Vector3.one*.017f,hide,Leather,9,7);
            }
            return;
        }
        var brass=Dye(0xad8250);
        for(int s=-1;s<=1;s+=2){
            float dy=height*.326f*s,dx=.059f*s;
            m.Rod(buckle+V(-.061f,dy),buckle+V(.061f,dy),.0067f,brass);
            m.Rod(buckle+V(dx,-height*.33f),buckle+V(dx,height*.33f),.007f,brass);
            for(int n=0;n<3;n++){
                var q=Loop(s*(.364f+n*.168f),.5f);
                m.Egg(q,Vector3.one*.0076f,brass,Gold,9,6);
            }
        }
        m.Rod(buckle-X*.013f,buckle+X*.064f,.0048f,brass);
        void Pouch(float a,float size){
            var at=Loop(a,.12f);
            var rot=Quaternion.Euler(0,a*Rad2Deg,-4);
            var pouch=at+rot*V(0,-.049f,.043f);
            Block(m,pouch,V(.087f,.09f,.046f)*size,rot,hide,Leather,.41f);
            Block(m,pouch+rot*V(0,.039f,.023f)*size,V(.09f,.051f,.034f)*size,rot,ochre*.81f,Felt,.32f);
            var tip=pouch+rot*V(0,-.001f,.059f)*size;
            m.Egg(tip,Vector3.one*(.011f*size),gold,Gold,10,8);
            m.Line(t=>tip+rot*V(.146f*(t-.5f),.013f*Abs(t-.5f),-.003f)*size,.0028f,.0028f,straw,Linen);
            for(int j=-1;j<=1;j+=2){
                var q=at+rot*X*(j*.048f*size);
                m.Rod(q+Y*.08f,q-Y*.046f,.014f,hide,Leather,8);
            }
        }
        Pouch(id==1?1.482f:1.186f,id==1?1.07f:.894f);
        if(id==4)Pouch(-1.19f,.786f);
        float angle=id==1?-1.29f:-.787f;
        for(int j=0;j<(id==1?2:1);j++){
            float a=angle+.179f*j;
            var d=Rad(a);
            var q=Loop(a,.137f)+d*.044f;
            var rot=Quaternion.Euler(0,a*Rad2Deg,j*7-6);
            var steel=id==1?wood:iron;
            m.Rod(q-rot*Y*.198f,q+rot*Y*.031f,.012f,steel,id==1?Wood:Glaze,11);
            m.Rod(q-rot*Y*.021f,q+rot*Y*(j==0?.115f:.078f),.019f,j%2==0?wood:ochre,Wood,12);
            Block(m,q-rot*Y*.077f,V(.024f,.095f,.024f),rot,j==1?hide:ochre*.86f,Felt,.34f);
            m.Ring(q,rot*X*.025f,d*.026f,.005f,gold,Gold,14);
        }
        if(id==1){
            var clasp=Loop(-.744f,.197f)+V(0,-.077f,.039f);
            m.Line(t=>Loop(-.744f,.54f)-Y*(.112f*t)+Z*(.039f*t),.006f,.006f,hide,Leather);
            m.Ring(clasp,X*.019f,Y*.023f,.0044f,gold,Gold,18);
            m.Rod(clasp-Y*.018f,clasp-Y*.188f,.011f,wood,Wood);
            m.Line(t=>clasp-Y*(.187f+t*.063f),.011f,.0013f,iron,Steel);
        }
    }

    void Collar(VillageMesh m){
        float r=NeckRadius;
        float Radius(float t)=>r*(1+.461f*Pow(1-t,4)-.38f*Pow(t,3));
        float shade=id==4?.229f:.168f;
        m.Sweep(t=>Y*(1.661f+.277f*t)-Z*(.008f+.034f*t*t),t=>new Vector2(Radius(t),Radius(t)+.004f),
            X,skin,Skin,18,27,(u,t)=>skin*(.684f+.187f*Sin(t*PI)-.19f*Pow(t,2)-shade*Hill((t-.584f)/.091f)));
        // Join the neck to the sloping shoulders and cut a V in front.
        // The skin inset and rolled facing share the shirt's last ring.
        Vector3 Neckline(float u,float t){
            float a=u*Tau;
            var start=Bodice(a,1);
            var end=Rad(a)*r+Y*(1.781f+.012f*Cos(a))-Z*.009f;
            return Vector3.Lerp(start,end,t)-Y*(.009f*Sin(t*PI));
        }
        m.Surface(9,58,Neckline,skin,Skin,(u,t)=>skin*(.77f+.129f*Sin(t*PI)));
        var tone=id switch{0=>Dye(0xb7b473),2=>Dye(0x394c5c),3=>lining,
            4=>Dye(0x803726),6=>Dye(0x58817b),_=>lining};
        Vector3 Edge(float u,float t){
            float a=u*Tau;
            var under=Bodice(a,1-.064f*(1-t));
            return under+Rad(a)*(.007f+.004f*Sin(PI*t))+Y*(.007f+.029f*t*(1-Max(0,Cos(a))));
        }
        m.Surface(9,56,Edge,tone,Linen);
        m.Line(u=>Edge(u,.99f),.0066f,.0066f,tone*1.22f,Silk,58,6);
        m.Line(u=>Edge(u,.051f),.0039f,.0039f,tone*.838f,Linen,58,6);
        if(id==4)return;

        // Fold a standing inner collar behind the ears. Two continuous
        // sloping edges meet in a narrow V just above the outer garment.
        var inner=id switch{0=>Dye(0xf3dfb9),1=>Dye(0xe7decb),2=>lining,3=>Dye(0xffeee0),
            5=>Dye(0x475773),6=>Dye(0xe4d5b6),_=>lining};
        var outer=id switch{1=>Dye(0x839bac),2=>robe*.811f,5=>lining,_=>robe};
        Vector3 Facing(float u,float t){
            float a=Tau*u;
            float z=Cos(a);
            float v=Max(0,z)*(1-.642f*Abs(Sin(a)));
            float h=(id==3?1.844f:1.853f)-(id==6?.117f:.089f)*v;
            float radius=r+.014f+(id==6?.061f:.079f)*(1-t)+.007f*Sin(t*PI);
            float rise=id==6?.052f:id==3?.046f:id==5?.042f:.036f;
            float along=z*radius*(1+.289f*(1-t))-.014f+rise*Pow(Max(0,z),4);
            var folded=V(radius*Sin(a),h-.119f*(1-t),along);
            return Vector3.Lerp(folded,Bodice(a,.836f)+Rad(a)*.005f,SmoothStep(0,1,InverseLerp(.439f,0,t)));
        }
        m.Surface(15,74,Facing,outer,Linen,(u,t)=>Color.Lerp(outer,inner,
            SmoothStep(0,1,InverseLerp(.663f,.72f,t)))*(.916f+.068f*Sin(10*t+2*PI*u)));
        m.Line(u=>Facing(u,.656f),.004f,.004f,outer*.861f,Silk,74,5);
        m.Line(u=>Facing(u,1),.0032f,.0032f,inner,Silk,74,5);
        var placket=Facing(0,.698f);
        m.Curve(placket,Facing(.949f,.526f)+Z*.013f,Facing(.911f,.269f),
            .0052f,.0021f,outer,Linen,13);
    }
    void Mantle(VillageMesh m){
        if(Artisan)WorkCoat(m);
        else if(id==1)Stole(m);
        else Cape(m);
    }

    void WorkCoat(VillageMesh m){
        bool smith=id==4;
        var cloth=smith?Dye(0x77492f):lining;
        var piping=smith?Dye(0x9e6e42):Dye(0x4e687b);
        Vector3 Bib(float u,float t){
            float f=2*u-1;
            float a=Lerp(1.204f,smith?.779f:.806f,t)*f;
            float v=Lerp(.013f,(smith?.716f:.794f)-.043f*f*f,t);
            return Bodice(a,v)+Rad(a)*(.026f+.004f*Sin(18*u+t*4));
        }
        m.Surface(25,35,Bib,cloth,smith?Leather:Linen,
            (u,t)=>cloth*(.924f+.112f*Sin(18*u-3*t)+.056f*Sin(37*u+8*t)-.125f*t*t),false);
        m.Line(u=>Bib(u,1),.008f,.008f,piping,Linen,31,6);
        for(int s=-1;s<=1;s+=2){
            float edge=.5f+.495f*s;
            m.Line(t=>Bib(edge,t),.008f,.004f,cloth*.74f,Linen,24);
            for(int j=0;j<14;j++){
                float t=.051f+j*.066f;
                m.Rod(Bib(.5f+s*.452f,t)+Z*.004f,Bib(.5f+s*.452f,t+.032f)+Z*.004f,.0024f,piping,Linen,5);
            }
            var stud=Bib(.5f+s*.403f,.909f);
            var top=V(s*.154f,smith?1.739f:1.73f,-.009f);
            Vector3 Strap(float u,float t){
                var width=X*((u-.5f)*.056f);
                if(t<.48f)return Arc(stud+Z*.012f,V(.16f*s,smith?1.768f:1.75f,stud.z*.913f),top,t/.48f)+width;
                return Arc(top,V(.164f*s,1.702f,-Depth-.022f),V(.133f*s,smith?1.51f:1.644f,-Depth+.044f),
                    (t-.48f)/.52f)+width;
            }
            // Fold the edges under the strap. A small shoulder yoke fills the
            // transition between the moving sleeve and the fixed collar.
            m.Egg(V(s*.165f,1.648f,-.012f),V(.089f,smith?.081f:.072f,smith?.161f:.135f),
                robe,Linen,28,15,Quaternion.Euler(0,0,-s*9));
            m.Surface(28,6,Strap,cloth,Felt,null,false);
            for(int side=0;side<2;side++){
                float edgeU=side;
                m.Surface(28,3,(u,t)=>{
                    var p=Strap(edgeU,t);
                    var normal=V(0,Sin(PI*t),Cos(PI*t));
                    return p-normal*(.012f*u);
                },cloth*.73f,Felt,null,false);
            }
            m.Line(t=>Strap(.1f,t),.0031f,.0031f,piping,Linen,26,5);
            m.Line(t=>Strap(.9f,t),.0031f,.0031f,piping,Linen,26,5);
            m.Egg(stud+Z*.018f,V(.012f,.012f,.007f),gold,Gold,11,8);
            if(!smith){
                var hook=Bodice(PI-s*.752f,.792f);
                m.Rod(Strap(.5f,.858f),hook,.022f,cloth,Felt);
                m.Egg(hook-Z*.008f,V(.01f,.011f,.006f),gold,Gold,10,7);
            }
        }
        if(!smith){
            var seam=Dye(0x61728b);
            Vector3 Pocket(float u,float t)=>Bib(.131f+.738f*u,.224f+.406f*t)+Z*(.028f+.009f*Sin(u*PI));
            m.Surface(12,23,Pocket,cloth*1.061f,Linen,null,false);
            foreach(float u in new[]{0,.691f,.868f,1})
                m.Line(t=>Pocket(u,t),.0022f,.0022f,seam,Linen,14,5);
            foreach(float t in new[]{0f,1f})m.Line(u=>Pocket(u,t),.0039f,.0039f,seam,Linen,23);
            for(int j=0;j<2;j++){
                var q=Pocket(.764f+j*.158f,.986f)-Z*.014f;
                Block(m,q+Y*(.012f+.012f*j),V(.009f,.038f,.009f),Quaternion.identity,
                    j==0?wood:ochre,Wood,.35f);
            }
            return;
        }
        Vector3 Back(float u,float t){
            float v=Lerp(.064f,.662f,t);
            float a=PI+Lerp(1.19f,.57f,t)*(2*u-1);
            return Bodice(a,v)+Rad(a)*.022f;
        }
        m.Surface(22,23,Back,cloth,Felt,null,false);
        m.Line(u=>Back(u,.972f),.005f,.005f,piping,Linen,23);
        Vector3 Case(float u,float t)=>Bib(.258f+u*.484f,.218f+.376f*t)+Z*(.031f+.009f*Sin(PI*u));
        m.Surface(9,28,Case,hide,Leather,(u,t)=>cloth*(.85f+.083f*Cos(Tau*4*u)+.193f*t),false);
        for(int i=0;i<=4;i++)m.Line(t=>Case(.25f*i,t),.0035f,.0035f,piping,Linen,13,5);
        for(int i=0;i<2;i++)m.Line(t=>Case(t,i),.0036f,.0036f,piping,Linen,25,5);
        for(int i=0;i<4;i++){
            var q=Case(.125f+i*.25f,.969f)-Z*.019f;
            var turn=Quaternion.Euler(0,0,i*4-8);
            var end=q+turn*Y*(i==2?.036f:.081f+.011f*Sin(i*11));
            m.Rod(q-Y*.035f,end,.012f,i>1?wood:iron,i>1?Wood:Glaze);
            if(i==3)Block(m,end,V(.033f,.012f,.013f),turn,iron,Steel);
        }
    }

    void Stole(VillageMesh m){
        // A broad triangular shawl weighted at the back. Each successive
        // fold turns over the edge of the previous one around the neck.
        Vector3 Drape(float u,float t){
            float a=Tau*u,z=Cos(a);
            float front=Max(0,z),back=Max(-z,0);
            float f=Sin(t*PI*.5f);
            float radius=Lerp(.103f,.354f,f);
            float depth=Lerp(.111f,.246f,f);
            float y=1.841f-.095f*front-.029f*back-.046f*t-
                (.12f+.177f*back*back+.037f*front)*Pow(t,1.764f);
            float roll=Sin(PI*t)*(.013f*Sin(18.4f*t+1.4f*Sin(a+.8f))+.006f*Sin(11*t-3*a));
            return V(Sin(a)*(radius+roll),y+.019f*Sin(2*a+t)-.026f*front*t+.014f*back,z*(depth+roll+.023f*front+.026f*back));
        }
        m.Surface(42,82,Drape,lining,Linen,(u,t)=>lining*(.93f+.118f*Sin(18.4f*t+1.4f*Sin(Tau*u+.8f))));
        var edge=Dye(0x536c88);
        m.Line(u=>Drape(u,1),.008f,.008f,indigo,Linen,63);
        m.Line(u=>Drape(u,.933f),.0041f,.0041f,edge,Silk,63);
        // A long scarf end and a knotted book cord cross the coat independently.
        Vector3 Tail(float u,float t){
            float a=-.623f+.506f*(u-.5f)-.076f*t;
            return Bodice(a,.737f-.425f*t)+Rad(a)*(.024f+.009f*Sin(11*u+2*t)+.016f*t);
        }
        m.Surface(21,14,Tail,lining,Silk,(u,t)=>lining*(.884f+.137f*Sin(11*u+2*t)),false);
        m.Line(u=>Tail(u,.924f),.0031f,.0031f,edge,Silk,16,5);
        var tie=Dye(0x95714d);
        var knot=V(.107f,1.492f,.225f);
        Vector3 Sling(float t)=>Drape(.189f-.123f*t,.106f+.894f*t)+Rad(Tau*(.189f-.123f*t))*.008f+Y*.005f;
        m.Line(Sling,.0053f,.0053f,tie,Linen,31);
        m.Curve(Sling(1),V(.113f,1.49f,.261f),knot,.0053f,.0053f,tie,Linen);
        m.Curve(knot,V(.038f,1.514f,.245f),V(-.037f,1.54f,.249f),.0047f,.0047f,tie,Linen);
        for(int side=-1;side<=1;side+=2){
            m.Ring(knot+V(side*.023f,-.018f,.005f),V(.018f*side,-.02f),V(.011f*side,.012f),.0042f,tie,Linen,18);
            m.Curve(knot,knot+V(.014f*side,-.059f,.006f),knot+V(.021f*side,-.114f-.018f*side,-.011f),.0052f,.003f,tie,Linen);
        }
        m.Egg(knot,Vector3.one*.013f,tie,Linen,11,7);
    }

    void Cape(VillageMesh m){
        bool rain=id==2,girl=id==3,sky=id==5;
        float slit=girl?.003f:sky?.046f:rain?.061f:.069f;
        var cloth=rain?straw:girl?Dye(0xffaea2):sky?Dye(0x252f52):Dye(0x344f38);
        var border=rain?hide:girl?Dye(0x91b784):sky?Dye(0xac9569):Dye(0x93a95e);
        float Angle(float u)=>Lerp(slit,1-slit,u)*Tau;
        Vector3 Shape(float u,float t){
            float a=Angle(u),front=Cos(a),back=.5f-.5f*front;
            float sides=Sin(a)*Sin(a);
            float fold=Sin((rain?34:girl?8:16)*a+.69f*t);
            float peak=Cos((girl?8:rain?24:sky?5:6)*a);
            float cap=Sin(1.57f*Min(1,t*(sky?2.12f:1)));
            float w=rain?.439f:girl?.426f:sky?.406f:.355f;
            float z=rain?.321f:girl?.29f:sky?.332f:.258f;
            float length=rain?.164f+.257f*back-.064f*sides:girl?.126f+.103f*back:
                sky?.731f+.741f*back:.238f+.083f*back;
            if(sky){
                // The lower part hangs behind the wrists. Rotating the hem
                // toward the back keeps the star map clear of the hands.
                float drape=SmoothStep(0,1,InverseLerp(.297f,.947f,t));
                a=Lerp(a,Lerp(1.199f,Tau-1.199f,u),drape);
                w+=.087f*drape;
                z+=.055f*drape;
                length=1.212f+.224f*back+.024f*peak;
            }
            float x=Lerp(girl?.09f:.103f,w,cap)+.009f*fold*t;
            float depth=Lerp(.099f,z,cap)+.011f*fold*t;
            float scallop=girl?-.049f:rain?.018f:sky?0:.009f;
            float y=1.809f-.069f*Max(0,front)-.036f*t-length*Pow(t,sky?1.71f:rain?1.423f:1.78f)+scallop*peak*t*t;
            if(rain)y-=.063f*sides*Sin(t*PI*.93f);
            if(!rain && !girl && !sky)y-=.034f*Sin(t*PI);
            return V(x*Sin(a),y,depth*Cos(a));
        }
        Color DyeCape(float u,float t){
            float a=Angle(u);
            float wave=Sin((rain?34:girl?8:16)*a+.69f*t);
            var color=girl?Color.Lerp(lining,cloth,.11f+.87f*t):cloth;
            return color*(.818f+.129f*Sin(2.69f*t)+.056f*wave+(rain?.143f*Sin(88*a):.038f*Sin(7*a)));
        }
        if(girl){
            // A rotated, longer layer of sepals under the pink corolla.
            Vector3 Sepal(float u,float t){
                var d=Rad(Angle(u));
                return Shape(u,t)-Y*((.074f+.011f*Cos(8*Angle(u)))*t*t+.012f)
                    +d*((.023f-.013f*Cos(8*Angle(u)))*t*t-.018f);
            }
            m.Surface(12,100,Sepal,border,Silk,(u,t)=>Color.Lerp(border*.81f,Dye(0xcdd39b),t),false);
            m.Line(u=>Sepal(u,1),.0056f,.0056f,Dye(0xe3dda9),Silk,119,5);
        }
        m.Surface(sky?36:23,112,Shape,cloth,rain||girl?Linen:Silk,DyeCape,false);
        if(rain){
            for(int j=0;j<96;j++){
                float u=j/95f;
                var n=Rad(Angle(u));
                var q=Shape(u,.998f);
                var tip=q+n*(.061f+.032f*Cos(37*j))-Y*(.097f+.046f*Sin(j*17)+.079f*Max(0,-n.z));
                var dye=Color.Lerp(ochre,straw,.63f+.36f*Sin(j*21));
                m.Line(t=>Shape(u,.26f+.74f*t)+n*.006f,.0049f,.013f,dye,Linen,11,5);
                m.Sweep(t=>Arc(q,q+n*.046f-Y*.041f,tip,t),
                    t=>new Vector2(.019f*(1-t*t)+.0005f,.0045f*(1-.88f*t)),Vector3.Cross(Y,n),dye*.93f,Linen,8,5);
                m.Line(t=>Shape(u,.223f+(.47f+.08f*Sin(j*7))*t)+n*(.01f+.024f*t)+Y*(.018f*t),
                    .0063f,.0086f,dye*1.054f,Linen,8,5);
            }
            for(int n=0;n<3;n++)m.Line(u=>Shape(u,.265f+.236f*n)+Rad(Angle(u))*.025f+Y*.013f,
                .0083f,.0083f,hide,Linen,93,6);
        }else{
            m.Line(u=>Shape(u,1),.007f,.007f,girl?robe:border,Silk,119,6);
            m.Line(u=>Shape(u,sky?.985f:.928f),.0039f,.0039f,girl?pearl:border,Silk,113,6);
            if(sky)StarMap(m,Shape);
            else if(girl){
                m.Surface(6,83,(u,t)=>Shape(u,.89f+.1f*t)+Rad(Angle(u))*.006f,robe,Silk,null,false);
                m.Line(u=>Shape(u,.878f),.007f,.007f,pearl,Silk,93,6);
            }else{
                m.Surface(5,112,(u,t)=>Shape(u,.883f+.111f*t)+Rad(Angle(u))*.006f,
                    Dye(0x776241),Linen,(u,t)=>Color.Lerp(hide,Dye(0xa8885a),.74f*Sin(t*PI)),false);
                for(int j=0;j<10;j++){
                    float u=(j+.5f)/10;
                    var n=Rad(Angle(u));
                    Vector3 Stem(float t)=>Shape(u+.036f*(t-.5f),.444f+.396f*t)+n*.005f+Y*.004f;
                    m.Line(Stem,.0024f,.0015f,border,Silk,14,5);
                    for(int i=0;i<4;i++){
                        var a=Stem(.119f+i*.191f);
                        var b=Shape(u+(i%2==0?.019f:-.023f)+.005f*i,.462f+.067f*i)+n*.007f+Y*.005f;
                        m.Sweep(t=>Vector3.Lerp(a,b,t)+Y*(.014f*Sin(PI*t)),
                            t=>new Vector2(.015f*(.017f+Sin(t*PI)),.0039f),Y+Vector3.Cross(Y,n),
                            i%2==0?border:lichen*.83f,Silk,7,5);
                    }
                }
            }
        }
        var pin=girl?V(0,1.659f,.286f):rain?V(0,1.646f,.234f):sky?V(0,1.625f,.248f):V(0,1.617f,.223f);
        for(int s=0;s<=1;s++){
            m.Line(t=>Shape(s,t),.006f,.007f,border,Silk,31,6);
            if(sky)m.Line(t=>Shape(s==1?.992f:.008f,t),.0028f,.0031f,accent,Silk,29,5);
            if(girl)continue;
            if(!rain)continue;
            var q=Shape(s,.709f);
            m.Curve(q,pin+V(.053f*(2*s-1),.023f,.009f),pin,.0067f,.005f,rain?hide:gold,Linen);
        }
        if(girl){
            var blush=Dye(0xea817a);
            for(int s=-1;s<=1;s+=2){
                Vector3 Loop(float t)=>pin+V(s*.103f*Sin(PI*t),
                    .032f*Sin(2*PI*t)+.019f*Sin(PI*t),.017f*Sin(PI*t)+.01f*Cos(2*PI*t));
                m.Sweep(Loop,t=>new Vector2(.018f+.005f*Sin(PI*t),.009f),Y,blush,Silk,26,9);
                m.Sweep(t=>Arc(pin,pin+V(.036f*s,-.013f,.032f),pin+V(.062f*s,-.098f,.031f),t),
                    t=>new Vector2(.016f+.007f*t,.004f),X,blush,Silk,15,8);
                m.Line(t=>Loop(t*.5f)+V(0,.012f,.009f),.0029f,.0012f,lining,Silk,13,6);
                var floret=Shape(s>0?.167f:.833f,.536f);
                Blossom(m,floret+Y*.012f+Z*.021f,Quaternion.Euler(-41,s*26,13*s),
                    Dye(0xf3978a),.036f);
            }
            m.Egg(pin+Z*.021f,V(.027f,.026f,.018f),robe,Silk,17,11);
        }
        else if(rain){
            m.Rod(pin-X*.038f,pin+X*.038f,.014f,wood,Wood);
            m.Rod(pin-Z*.062f,pin,.01f,hide,Wood);
            m.Ring(pin+X*.021f,Z*.016f,Y*.016f,.005f,straw,Linen);
        }else{
            var clasp=Shape(0,sky?.209f:.544f)+Z*.013f;
            for(int s=-1;s<=1;s+=2){
                var q=V(s*clasp.x,clasp.y,clasp.z);
                m.Egg(q,V(.024f,.023f,.011f),gold,Gold,14,9);
                m.Egg(q+Z*.009f,V(.014f,.014f,.006f),sky?ochre:hide,Glaze,12,7);
                m.Curve(q,q+V(-s*clasp.x*.5f,-.021f,.019f),V(0,q.y-.017f,q.z+.021f),.007f,.006f,sky?gold:hide,Linen);
            }
        }
    }

    void StarMap(VillageMesh m,System.Func<float,float,Vector3> shape){
        Vector3 Stitch(float u,float v){
            var p=shape(u,v);
            return p+Vector3.ProjectOnPlane(p,Y).normalized*.0061f+Y*.001f;
        }
        void Constellation(params Vector2[] points){
            for(int j=0;j<points.Length;j++){
                var star=points[j];
                float r=(j%3==0?.014f:.0071f);
                var p=Stitch(star.x,star.y);
                var horizontal=Vector3.Cross(Y,p).normalized;
                m.Egg(p,Vector3.one*r,gold,Gold,10,6);
                m.Egg(p+Vector3.ProjectOnPlane(p,Y).normalized*r*.66f,Vector3.one*(r*.59f),pearl,Glaze,9,6);
                if(j%3==0){
                    for(int s=-1;s<=1;s+=2){
                        m.Line(t=>p+Y*(s*r*2.03f*t),r*.63f,.0006f,accent,Silk,4,5);
                        m.Line(t=>p+horizontal*(s*r*1.736f*t),r*.63f,.0006f,accent,Silk,4,5);
                    }
                }
                if(j==0)continue;
                var prev=points[j-1];
                m.Line(t=>Stitch(Lerp(prev.x,star.x,t),Lerp(prev.y,star.y,t)),.0019f,.0019f,accent,Silk,14,5);
            }
        }
        Constellation(new(.33f,.53f),new(.403f,.587f),new(.44f,.651f),new(.512f,.621f),
            new(.574f,.689f),new(.652f,.643f),new(.616f,.576f),new(.512f,.621f));
        Constellation(new(.659f,.811f),new(.591f,.773f),new(.558f,.823f),new(.487f,.86f),
            new(.464f,.909f),new(.433f,.856f),new(.487f,.86f));
        Constellation(new(.271f,.731f),new(.322f,.797f),new(.379f,.766f),new(.361f,.694f));
        for(int i=0;i<2;i++){
            float Side(float f)=>i==0?f:1-f;
            Constellation(new(Side(.027f),.58f),new(Side(.094f),.634f),new(Side(.093f),.756f),
                new(Side(.151f),.797f),new(Side(.113f),.869f));
        }
        Constellation(new(.356f,.411f),new(.299f,.493f),new(.226f,.462f),new(.156f,.537f));
        Constellation(new(.824f,.425f),new(.755f,.498f),new(.797f,.588f),new(.718f,.628f));
        for(int i=0;i<2;i++){
            float Side(float f)=>i==0?f:1-f;
            Constellation(new(Side(.012f),.251f),new(Side(.055f),.314f),
                new(Side(.107f),.272f),new(Side(.142f),.379f),new(Side(.055f),.314f));
        }
        for(int j=0;j<108;j++){
            float u=Repeat(.117f+.618034f*j,1);
            float v=.331f+.622f*Repeat(j*.3678f,1);
            m.Egg(Stitch(u,v),Vector3.one*(j%3==0?.0067f:.0041f),j%5==0?pearl:gold,Silk,8,5);
        }
        Vector3 Hood(float u,float t){
            float a=Lerp(-1.34f,1.34f,u);
            float r=.14f+.141f*Sin(2.04f*t);
            return V(r*Sin(a),1.797f-(.167f+.22f*Cos(a))*t+.014f*Sin(4*a+.88f*t),
                -.088f-(r+.029f*Sin(2.7f*t))*Cos(a));
        }
        m.Surface(19,41,Hood,lining,Linen,(u,t)=>lining*(.934f+.16f*Sin(14*t+3*u)),false);
        m.Line(u=>Hood(u,.987f),.0078f,.0078f,Dye(0x45557a),Silk,34);
        m.Line(u=>Hood(u,.914f),.0033f,.0033f,accent,Silk,41,5);
    }
}
