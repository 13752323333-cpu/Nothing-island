using UnityEngine;
using static UnityEngine.Mathf;
using static VillageMesh;

internal sealed partial class Islander {
    // The seam is shared by each coastal trade. Fabric, cut and fasteners
    // follow the job. All of these details stay in the existing torso mesh.
    static readonly Color straw=Dye(0xb5844a),hide=Dye(0x653422),lichen=Dye(0x86b751);

    void Collar(VillageMesh m){
        float neck=id==4?.108f:female?.081f:.091f;
        m.Sweep(t=>Y*(1.641f+.321f*t),t=>new Vector2(neck,neck+.006f)*(1+.23f*Pow(1-t,4)+.12f*t),
             X,skin,Skin,16,29,(u,t)=>Color.Lerp(skin*.63f,skin,.31f+.58f*Sin(t*PI)));
        // Fold the collar back into the neck, tapering the nape to the jaw.
        var dye=id==2?lining:id==4?indigo:id==5?jade:pearl;
        Vector3 Edge(float u,float t){
            float a=u*Tau,front=Cos(a);
            float r=Lerp(.159f,neck+.017f,t)+.006f*Sin(t*PI);
            return V(r*Sin(a),1.715f+.111f*t-.033f*front-.027f*Pow(Max(0,front),10),r*front);
        }
        m.Surface(9,51,Edge,dye,Linen,(u,t)=>dye*(.77f+.226f*t+.033f*Sin(16*Tau*u)));
        m.Surface(3,51,(u,t)=>Edge(u,1)-Rad(u*Tau)*(.024f*t),dye*.78f,Felt);
        m.Line(u=>Edge(u,.89f),.0069f,.0069f,lining,Linen,58);
        m.Line(u=>Edge(u,.82f),.0024f,.0024f,accent,Silk,58,6);
    }

    void Mantle(VillageMesh m){
        if(id==4 || id==6){
            WorkCoat(m);return;
        }
        if(id==1){
            Stole(m);return;
        }
        bool rain=id==2,petal=id==3,sky=id==5;
        float slit=petal?.005f:sky?.024f:rain?.057f:.031f;
        int points=petal?10:sky?8:rain?27:12;
        float back=sky?.692f:petal?.188f:rain?.337f:.48f;
        var baseDye=rain?straw:petal?Dye(0xe7ab89):sky?Dye(0x353565):lining;
        var border=rain?hide:petal?robe:sky?jade:Dye(0x66914b);
        float Angle(float u)=>Lerp(slit,1-slit,u)*Tau;
        Vector3 Cape(float u,float t){
            float a=Angle(u),front=Cos(a);
            float lobes=Cos(points*a+.36f);
            float wave=rain?.013f:petal?.051f:sky?.025f:.032f;
            float length=(petal?.166f:.207f)+back*(.5f-.5f*front)+lobes*wave;
            float fold=.012f*Sin(points*a+.64f*t)*t;
            float cut=Sin(1.54f*t);
            float x=Lerp(.122f,Shoulder+(rain?.264f:.163f),cut)+fold;
            if(rain){
                // The oarsman needs an opening over each elbow. The front
                // and back skirts can still shed water to their full length.
                float sides=1-front*front;
                length-=.112f*sides*sides;
                x+=.027f*Sin(t*PI);
            }
            float z=Lerp(.125f,petal?.277f:rain?.342f:.29f,cut)+fold;
            return V(x*Sin(a),1.807f-.074f*front*front*Max(0,front)-.055f*t-length*t*t,z*front);
        }
        Color Fabric(float u,float t){
            float a=Angle(u);
            float pleat=.068f*Sin(points*a+.5f*t)+.022f*Sin(2*points*a-t);
            var c=Color.Lerp(baseDye,border,.31f*t*t+(rain?.19f*Sin(81*a):0));
            return c*(.812f+.24f*Sin(2.91f*t)+pleat);
        }
        m.Surface(23,108,Cape,baseDye,rain?Linen:Silk,Fabric,false);
        m.Line(u=>Cape(u,1),.009f,.009f,border,Silk,112,7);
        m.Line(u=>Cape(u,.942f),.004f,.004f,rain?ochre:gold,rain?Linen:Gold,111,6);
        // The boatman's split reeds hang freely below the braided rain cape.
        if(rain){
            for(int k=0;k<103;k++){
                float u=k/102f;
                var outwards=Rad(Angle(u));
                var p=Cape(u,1);
                float side=Abs(outwards.x);
                var tip=p+outwards*(.031f+.026f*Cos(k*29)+side*.026f)-Y*(.107f+.054f*Sin(19*k)-.037f*side);
                m.Line(t=>Cape(u,.28f+.72f*t)+outwards*.004f,.005f,.012f,straw*(.95f+.17f*Sin(k*37)),Linen,8,5);
                m.Curve(p,p-Y*.089f+outwards*.019f,tip,.012f,.004f,straw*(.88f+.23f*Sin(29*k)),Linen,6);
            }
        }else{
            for(int j=0;j<points;j++){
                float u=(j+.5f)/points;
                float a=Angle(u);
                var n=Rad(a);
                Vector3 Thread(float v,float t)=>Cape(v,t)+n*(.006f*t)+Y*.006f;
                if(sky){
                    Vector3 A(float f)=>Thread((j+f)/points,.799f+.062f*Sin(Tau*f+j*1.67f));
                    m.Line(A,.0018f,.0022f,gold,Gold,19,5);
                    for(int i=0;i<4;i++)
                        m.Egg(A(i*.25f),Vector3.one*(i==1?.014f:.0062f),i==1?pearl:jade,Glaze,9,6);
                    var end=Cape(u,1);
                    m.Rod(end,end-Y*.042f,.0035f,gold);
                    m.Egg(end-Y*.052f,V(.009f,.021f,.009f),jade,Glaze,10,6);
                }else{
                    Vector3 Stem(float t)=>Thread(u+.009f*Sin(PI*t),.557f+.336f*t);
                    m.Line(Stem,.0031f,.0018f,gold,Gold,12,5);
                    for(int k=0;k<3;k++){
                        float b=.205f*k+.12f;
                        float side=k==1?1:-1;
                        var tip=Thread(u+side*.015f,.68f+.29f*b);
                        m.Sweep(t=>Arc(Stem(b),Thread(u+side*.017f,.534f+.339f*b),tip,t),
                            t=>new Vector2(.012f*(.02f+Sin(t*PI)),.0026f),Y+Vector3.Cross(Y,n),
                            petal?robe:lichen,Silk,10,6);
                    }
                    m.Egg(Stem(1),Vector3.one*.0108f,petal?pearl:jade,Glaze,9,6);
                }
            }
        }
        for(int s=0;s<=1;s++){
            m.Line(t=>Cape(s,t),.008f,.011f,border,Silk,26);
            m.Curve(Cape(s,.576f),V(.077f*(2*s-1),1.654f,.263f),V(0,1.617f,.271f),.008f,.006f,rain?ochre:gold,Linen);
        }
        var pin=V(0,1.617f,.277f);
        if(petal)Bloom(m,pin,robe,.07f);
        else if(rain){
            m.Rod(pin-X*.047f,pin+X*.047f,.017f,wood,Wood);
            m.Ring(pin+X*.023f,Z*.019f,Y*.019f,.005f,straw,Linen);
        }else{
            m.Egg(pin,V(.041f,.037f,.015f),gold,Gold);
            m.Egg(pin+Z*.016f,V(.028f,.027f,.012f),sky?pearl:jade,Glaze);
            if(sky){
                m.Ring(pin+Z*.017f,X*.046f,Y*.046f,.0042f,gold);
                m.Curve(pin,pin+V(.003f,-.077f,.031f),pin+V(0,-.117f,.01f),.0039f,.0037f,gold);
                m.Egg(pin+V(0,-.126f,.01f),V(.016f,.031f,.016f),jade,Glaze);
            }
        }
    }

    // Ivory piping and knotted tassels trim the bookbinder's sash.
    void Stole(VillageMesh m){
        var dye=Dye(0x40506a);
        for(int s=-1;s<=1;s+=2){
            Vector3 Scarf(float u,float t){
                float f=u-.5f;
                float x=s*(.109f+.068f*Sin(t*PI)+f*(.151f-.055f*t));
                float y=1.764f-(s>0?.471f:.379f)*t+.011f*Sin(f*9);
                float z=.011f+.233f*Sin(Min(1,t*2.77f)*1.58f)-f*.062f+.008f*Sin(19*u+.71f*t)-.012f*t;
                // Curve over the shoulder and down the nape, under the collar.
                x+=s*.042f*(1-SmoothStep(0,1,InverseLerp(0,.29f,t)));
                return V(x,y,z);
            }
            Vector3 Tail(float u,float t){
                var start=Scarf(u,0);
                return start+V(.028f*s*t,-.264f*Pow(t,1.58f),-.204f*Sin(1.52f*t)-.009f*t);
            }
            m.Surface(19,15,Tail,dye,Silk,null,false);
            foreach(var x in new[]{0f,1f})m.Line(t=>Tail(x,t),.0068f,.004f,pearl,Silk,19);
            m.Line(u=>Tail(u,1),.005f,.005f,gold,Silk);
            m.Surface(23,15,Scarf,dye,Silk,(u,t)=>Color.Lerp(dye,lining,.45f*t)*(.91f+.13f*Cos(18*u)),false);
            foreach(var x in new[]{0f,1f})
                m.Line(t=>Scarf(x,t),.007f,.004f,pearl,Silk,22);
            for(int j=0;j<5;j++){
                m.Line(u=>Scarf(u,.686f+j*.059f)+Z*.003f,.0036f,.0036f,j==2?pearl:gold,Silk,19,5);
                var end=Scarf(.1f+j*.196f,1);
                m.Rod(end,end-Y*.051f,.005f,pearl,Silk,6);
                m.Egg(end-Y*.053f,V(.006f,.012f,.006f),jade,Glaze,9,6);
            }
        }
    }

    void WorkCoat(VillageMesh m){
        bool smith=id==4;
        var cloth=smith?hide:lining;
        // The leather bib follows the belly, with a raised welt and a line
        // of stitches along the cut edge. The joiner closes his with toggles.
        Vector3 Bib(float u,float t){
            float a=(u-.5f)*2;
            float edge=smith?1.607f-.063f*a*a:1.722f-.052f*Abs(a);
            float depth=smith?.279f:.26f;
            return V(a*(Lerp(Waist+.024f,Shoulder*.69f,t)),Lerp(1.205f,edge,t),
                     depth-.056f*a*a+.013f*Sin(t*PI)-.018f*t*t);
        }
        m.Surface(25,25,Bib,cloth,smith?Felt:Linen,
            (u,t)=>cloth*(.817f+.152f*t+.106f*Sin(9*u-2*t)+.036f*Sin(35*u+7*t)),false);
        m.Line(u=>Bib(u,1),.009f,.009f,smith?ochre:jade,Linen,23);
        for(int s=-1;s<=1;s+=2){
            float u=.5f+s*.44f;
            m.Line(t=>Bib(.5f+s*.5f,t),.006f,.006f,smith?ochre:indigo,Linen,18);
            for(int j=0;j<14;j++){
                float t=.06f+j*.061f;
                m.Rod(Bib(u,t)+Z*.004f,Bib(u,t+.034f)+Z*.004f,.0023f,smith?ochre:jade,Linen,5);
            }
            var stud=Bib(.5f+.354f*s,.904f);
            Vector3 Strap(float w,float t){
                float a=Lerp(-.042f,2.84f,t);
                var start=stud+Z*.014f;
                return start+V(s*((w-.5f)*.066f+.058f*Sin(a)),
                    (1.779f-stud.y+.012f*w)*Sin(a),start.z*(Cos(a)-1));
            }
            m.Surface(23,6,Strap,smith?hide:indigo,Felt,null,false);
            m.Line(t=>Strap(.86f,t),.003f,.003f,ochre,Linen,20);
            m.Line(t=>Strap(.14f,t),.003f,.003f,ochre,Linen,20);
            // Continue over the shoulder and cross below the shoulder
            // blades. Both ends tuck under the waist sash.
            Vector3 Brace(float w,float t){
                var start=Strap(w,1);
                var end=V(s*(-.126f+.056f*(w-.5f)),1.203f,-.161f);
                var q=Vector3.Lerp(start,end,t);
                float curve=.08f*Sin(t*PI);
                q.z-=curve*(s>0?.72f:.504f);
                return q;
            }
            m.Surface(21,6,Brace,smith?hide:indigo,Felt,null,false);
            m.Line(t=>Brace(.86f,t),.003f,.003f,ochre,Linen,20);
            m.Line(t=>Brace(.14f,t),.003f,.003f,ochre,Linen,20);
            m.Egg(stud+Z*.023f,V(.016f,.016f,.009f),gold,Gold,14,9);
        }
        if(smith){
            for(int i=0;i<3;i++){
                var loop=Bib(.57f+.103f*i,.37f);
                var a=loop+Z*.012f;
                m.Rod(a-Y*.091f,a+Y*(.063f+.041f*Sin(7*i)),.0132f,i==0?wood:indigo,i==0?Wood:Glaze);
                m.Ring(a+Y*(.062f+.041f*Sin(7*i)),X*.014f,Z*.014f,.004f,gold);
            }
            m.Surface(5,12,(u,t)=>Bib(.49f+.368f*u,.25f+.127f*t)+Z*.029f,hide*.8f,Felt,null,false);
            m.Line(u=>Bib(.49f+.368f*u,.377f)+Z*.031f,.005f,.005f,ochre,Linen,15);
        }else{
            m.Line(t=>Bib(.479f,t)+Z*.006f,.008f,.008f,indigo,Silk,18);
            for(int j=0;j<3;j++){
                var a=Bib(.467f,.301f+.247f*j)+Z*.008f;
                m.Ring(a-X*.035f,X*.071f,Y*.011f,.005f,ochre,Linen,20);
                m.Rod(a-X*.032f+Z*.006f,a+X*.068f+Z*.006f,.011f,straw,Wood);
                m.Ring(a+X*.044f+Z*.006f,Y*.014f,Z*.013f,.005f,accent,Linen,14);
            }
        }
    }
}
