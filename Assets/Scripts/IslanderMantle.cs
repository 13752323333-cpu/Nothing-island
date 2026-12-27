using UnityEngine;
using static UnityEngine.Mathf;
using static VillageMesh;

internal sealed partial class Islander {
    static readonly Color straw=Dye(0xc39559),hide=Dye(0x573827),lichen=Dye(0x8ca755);

    void Belt(VillageMesh m){
        bool girl=id==3,worker=Artisan;
        var dye=id switch{0=>Dye(0x534429),3=>Dye(0xd97574),5=>lining,6=>Dye(0x573e2c),_=>hide};
        float width=Waist+(worker?.062f:.038f);
        float depth=Depth+(worker?.052f:.034f);
        float height=girl?.11f:id==5?.147f:worker?.113f:.086f;
        Vector3 Loop(float a,float t){
            float r=.005f*Sin(PI*t)+.003f*Sin(7*a);
            return V((width+r)*Sin(a),1.186f+(t-.5f)*height+.01f*Sin(a),(depth+r)*Cos(a));
        }
        m.Surface(8,64,(u,t)=>Loop(u*Tau,t),dye,female?Silk:Felt,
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
            if(id==0)for(int i=0;i<2;i++){
                var at=Loop(.617f,.41f);
                m.Sweep(t=>at+V(.024f*t+.018f*i,-(.403f-.1f*i)*t,.123f*t+.029f*Sin(t*PI)),
                    t=>new Vector2(.017f+.007f*t,.006f),X,dye*(1+.16f*i),Felt);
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
        if(id==2)return;
        void Pouch(float a,float size){
            var at=Loop(a,.12f);
            var rot=Quaternion.Euler(0,a*Rad2Deg,-4);
            var pouch=at+rot*V(0,-.049f,.043f);
            Block(m,pouch,V(.087f,.09f,.046f)*size,rot,hide,Felt,.41f);
            Block(m,pouch+rot*V(0,.039f,.023f)*size,V(.09f,.051f,.034f)*size,rot,ochre*.81f,Felt,.32f);
            var tip=pouch+rot*V(0,-.001f,.059f)*size;
            m.Egg(tip,Vector3.one*(.011f*size),gold,Gold,10,8);
            m.Line(t=>tip+rot*V(.146f*(t-.5f),.013f*Abs(t-.5f),-.003f)*size,.0028f,.0028f,straw,Linen);
            for(int j=-1;j<=1;j+=2){
                var q=at+rot*X*(j*.048f*size);
                m.Rod(q+Y*.08f,q-Y*.046f,.014f,hide,Felt,8);
            }
        }
        Pouch(id==1?1.482f:1.186f,id==1?1.07f:.894f);
        if(id==4)Pouch(-1.19f,.786f);
        float angle=id==1?-1.29f:-.787f;
        for(int j=0;j<(id==6?3:2);j++){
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
        if(id==6){
            // A folding rule and a pair of square marking pencils sit
            // on the belt when the house key is in the right hand.
            var at=Loop(.559f,.11f)+Rad(.559f)*.052f;
            var turn=Quaternion.Euler(0,29,-8);
            Block(m,at,V(.024f,.123f,.009f),turn,straw,Wood,.19f);
            for(int j=0;j<12;j++){
                var point=at+turn*V(.022f,.116f-.019f*j,.011f);
                m.Rod(point,point-turn*X*(j%3==0?.023f:.012f),.0018f,hide,Felt,5);
            }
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
        var inner=id switch{1=>Dye(0xe7decb),2=>lining,3=>Dye(0xffeee0),
            5=>Dye(0x475773),6=>Dye(0xe4d5b6),_=>lining};
        var outer=id switch{1=>Dye(0x839bac),2=>robe*.811f,5=>lining,_=>robe};
        Vector3 Facing(float u,float t){
            float a=Tau*u;
            float z=Cos(a);
            float v=Max(0,z)*(1-.642f*Abs(Sin(a)));
            float h=(id==3?1.844f:1.853f)-(id==6?.117f:.089f)*v;
            float radius=r+.014f+.079f*(1-t)+.009f*Sin(t*PI);
            float rise=id==6?.072f:id==3?.046f:id==5?.042f:.036f;
            float along=z*radius*(1+.289f*(1-t))-.014f+rise*Pow(Max(0,z),4);
            return V(radius*Sin(a),h-.119f*(1-t),along);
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
        m.Surface(25,35,Bib,cloth,smith?Felt:Linen,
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
            var top=V(s*.146f,1.731f,-.029f);
            Vector3 Strap(float u,float t){
                var width=X*((u-.5f)*.056f);
                if(t<.48f)return Arc(stud+Z*.012f,V(.16f*s,1.789f,stud.z),top,t/.48f)+width;
                return Arc(top,V(.164f*s,1.707f,-Depth-.025f),V(.133f*s,smith?1.51f:1.644f,-Depth+.044f),
                    (t-.48f)/.52f)+width;
            }
            m.Surface(26,6,Strap,cloth,Felt,null,false);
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
        for(int i=0;i<3;i++){
            var q=Bib(.56f+.104f*i,.532f)+Z*.021f;
            m.Rod(q-Y*.065f,q+Y*(.054f+.032f*Cos(7*i)),.012f,i==1?iron:wood,i==1?Glaze:Wood);
            m.Ring(q+Y*.039f,X*.013f,Z*.013f,.0031f,gold,Gold,13);
        }
        m.Surface(5,15,(u,t)=>Bib(.494f+u*.335f,.421f+.139f*t)+Z*.034f,hide,Felt,null,false);
        m.Line(t=>Bib(.494f+t*.335f,.566f)+Z*.037f,.0042f,.0042f,piping,Linen,16);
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
            return V(Sin(a)*radius,y+.017f*Sin(2*a+t),z*depth);
        }
        m.Surface(19,68,Drape,lining,Linen,(u,t)=>lining*(.827f+.154f*Sin(19*t+1.1f*Cos(Tau*u*3))));
        var edge=Dye(0x536c88);
        m.Line(u=>Drape(u,1),.008f,.008f,indigo,Linen,63);
        m.Line(u=>Drape(u,.933f),.0041f,.0041f,edge,Silk,63);
        for(int j=0;j<3;j++){
            float level=.11f+.208f*j;
            Vector3 Loop(float u,float t){
                float a=u*Tau;
                float v=level+t*.279f+.072f*Sin(2*a+.912f*j);
                return Drape(u,v)+Rad(a)*(.009f+.009f*Sin(t*PI)+.005f*Sin(a+j))+
                    Y*(.009f*Sin(PI*t)-.053f*Pow(Max(0,Cos(a)),4));
            }
            m.Surface(9,54,Loop,lining,Silk,(u,t)=>Color.Lerp(indigo,edge,.29f+.48f*Sin(t*PI)));
            m.Line(u=>Loop(u,.939f),.005f,.005f,lining,Linen,52,6);
        }
    }

    void Cape(VillageMesh m){
        bool rain=id==2,girl=id==3,sky=id==5;
        float slit=girl?.003f:sky?.046f:rain?.061f:.031f;
        var cloth=rain?straw:girl?Dye(0xffaea2):sky?Dye(0x252f52):Dye(0x344f38);
        var border=rain?hide:girl?Dye(0x91b784):sky?Dye(0xac9569):Dye(0x93a95e);
        float Angle(float u)=>Lerp(slit,1-slit,u)*Tau;
        Vector3 Shape(float u,float t){
            float a=Angle(u),front=Cos(a),back=.5f-.5f*front;
            float sides=Sin(a)*Sin(a);
            float fold=Sin((rain?34:girl?8:16)*a+.69f*t);
            float peak=Cos((girl?8:rain?24:sky?5:6)*a);
            float cap=Sin(1.57f*Min(1,t*(sky?2.12f:1)));
            float w=rain?.439f:girl?.436f:sky?.374f:.355f;
            float z=rain?.321f:girl?.29f:sky?.314f:.258f;
            float length=rain?.164f+.257f*back-.064f*sides:girl?.126f+.103f*back:
                sky?.731f+.741f*back:.238f+.083f*back;
            if(sky){
                // The lower part hangs behind the wrists. Rotating the hem
                // toward the back keeps the star map clear of the hands.
                float drape=SmoothStep(0,1,InverseLerp(.297f,.947f,t));
                a=Lerp(a,Lerp(1.199f,Tau-1.199f,u),drape);
                w+=.112f*drape;
                z+=.055f*drape;
                length=1.26f+.213f*back+.052f*peak;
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
        m.Surface(sky?36:23,112,Shape,cloth,rain||girl?Linen:Silk,DyeCape,false);
        if(rain){
            for(int j=0;j<96;j++){
                float u=j/95f;
                var n=Rad(Angle(u));
                var q=Shape(u,.998f);
                var tip=q+n*(.034f+.027f*Cos(37*j))-Y*(.056f+.046f*Sin(j*17)+.061f*Max(0,-n.z));
                var dye=Color.Lerp(ochre,straw,.63f+.36f*Sin(j*21));
                m.Line(t=>Shape(u,.26f+.74f*t)+n*.006f,.0049f,.013f,dye,Linen,11,5);
                m.Curve(q,q+n*.023f-Y*.063f,tip,.013f,.0023f,dye*.93f,Linen,7);
                m.Line(t=>Shape(u,.223f+(.47f+.08f*Sin(j*7))*t)+n*(.01f+.024f*t)+Y*(.018f*t),
                    .0063f,.0086f,dye*1.054f,Linen,8,5);
            }
            for(int n=0;n<3;n++)m.Line(u=>Shape(u,.382f+.061f*n)+Rad(Angle(u))*.022f,
                .0083f,.0083f,n==1?straw:ochre,Linen,87,6);
        }else{
            m.Line(u=>Shape(u,1),girl?.014f:.007f,girl?.014f:.007f,border,Silk,119,6);
            m.Line(u=>Shape(u,sky?.985f:.928f),.0039f,.0039f,girl?pearl:border,Silk,113,6);
            if(sky)StarMap(m,Shape);
            else if(girl){
                m.Surface(6,83,(u,t)=>Shape(u,.89f+.1f*t)+Rad(Angle(u))*.006f,border,Silk,null,false);
                m.Line(u=>Shape(u,.878f),.007f,.007f,pearl,Silk,93,6);
            }else{
                for(int j=0;j<12;j++){
                    float u=(j+.5f)/12;
                    var n=Rad(Angle(u));
                    Vector3 Stem(float t)=>Shape(u+.014f*Sin(PI*t),.526f+.351f*t)+n*.005f+Y*.004f;
                    m.Line(Stem,.0024f,.0015f,border,Silk,14,5);
                    for(int i=0;i<4;i++){
                        var a=Stem(.119f+i*.191f);
                        var b=Shape(u+(i%2==0?.026f:-.008f),.642f+.057f*i)+n*.007f+Y*.005f;
                        m.Sweep(t=>Vector3.Lerp(a,b,t)+Y*(.014f*Sin(PI*t)),
                            t=>new Vector2(.0125f*(.017f+Sin(t*PI)),.0039f),Y+Vector3.Cross(Y,n),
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
            var q=Shape(s,sky?.318f:.709f);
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
            m.Egg(pin,V(.033f,.037f,.014f),gold,Gold);
            m.Egg(pin+Z*.015f,V(.023f,.026f,.011f),sky?pearl:jade,Glaze);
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
                float r=(j%3==0?.013f:.0071f);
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
        for(int j=0;j<54;j++){
            float u=Repeat(.117f+.618034f*j,1);
            float v=.443f+.513f*Repeat(j*.3678f,1);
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
