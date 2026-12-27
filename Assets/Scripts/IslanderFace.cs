using UnityEngine;
using static UnityEngine.Mathf;
using static VillageMesh;

internal sealed partial class Islander {
    static readonly Vector3 H=Y*2.063f;
    static float Hill(float x)=>Exp(-x*x);
    // Local origin at the eye line. The jaw, lids and derived pigment
    // landmarks share these dimensions through all poses.
    float Cheek=>id switch{0=>.175f,1=>.162f,2=>.172f,3=>.204f,4=>.173f,5=>.175f,_=>.165f};
    float Taper=>id switch{0=>.149f,1=>.117f,2=>.072f,3=>.046f,4=>.054f,5=>.076f,_=>.106f};
    float JawY=>id switch{0=>-.223f,1=>-.249f,2=>-.246f,3=>-.199f,4=>-.263f,5=>-.241f,_=>-.243f};
    float NoseY=>id switch{0=>.089f,1=>.096f,2=>.096f,3=>.066f,4=>.086f,5=>.089f,_=>.094f};
    float Span(float y)=>Sqrt(Max(.0001f,1-Pow((y-.009f)/(y<.009f?.009f-JawY:.258f),2)));
    float Width(float y){
        float wedge=id switch{1=>.97f,2=>.904f,3=>.98f,4=>1-.521f*Hill((y+.16f)/.098f),5=>.949f,6=>.92f,_=>.942f};
        float span=Span(y);
        return Cheek*(y<.009f?Pow(span,wedge):span)*(1-Taper*SmoothStep(0,1,InverseLerp(-.047f,-.228f,y)));
    }
    float Chin(float y){
        // A continuous jaw curve keeps light from breaking into a straight
        // band where the cheek transitions into the lower lip.
        float q=Clamp01((.003f-y)/(.003f-JawY));
        return -.008f+(id==3?.087f:id==4?.122f:id==1?.099f:id==6?.11f:.095f)*q*q*q;
    }
    float Front(float x,float y){
        float u=x/Max(.0001f,Width(y));
        float z=.196f*Span(y)*Sqrt(Max(0,1-u*u));
        return Chin(y)+z+Features(x,y);
    }
    float Features(float x,float y){
        float a=Abs(x);
        float brow=(id==4?.023f:elder?.015f:id==1?.011f:.008f)*
            Hill((a-EyeSpacing)/.054f)*Hill((y-(id==4?.031f:.049f))/.027f);
        float lid=(id==3?-.004f:id==2?-.017f:id==4?-.021f:-.011f)*
            Hill((a-EyeSpacing)/.041f)*Hill(y/.036f);
        float cheek=(id==3?.019f:elder?.021f:id==4?.022f:.014f)*Hill((a-.093f)/.063f)*Hill((y+.064f)/.055f);
        float bridge=(id==3?.01f:id==1||id==2?.039f:id==0?.018f:id==5?.024f:.032f)*
            Hill(x/(id==4?.032f:.026f))*Hill((y+NoseY*.48f)/(.041f+NoseY*.44f));
        float nose=(id==2?.036f:id==3?.014f:id==4?.037f:id==5?.029f:id==0?.020f:.026f)*
            Hill(x/(id==2||id==4?.033f:.026f))*Hill((y+NoseY)/.023f);
        float wing=(id==3?.004f:id==4||elder?.018f:.013f)*
            Hill((a-(id==4||elder?.032f:.023f))/.016f)*Hill((y+NoseY+.008f)/.014f);
        float jaw=(id==4?.032f:id==2?.023f:id==1?.012f:.009f)*
            Hill(x/.106f)*Hill((y-JawY-.042f)/.064f);
        float lip=.014f*Hill(x/.067f)*Hill((y+MouthY)/.038f);
        float dimple=(id==3?.005f:elder?.004f:.002f)*Hill((a-LipWidth)/.013f)*Hill((y+MouthY-.006f)/.019f);
        float hollow=0;
        if(elder || id==4){
            float fold=.042f-.421f*(y+NoseY);
            hollow=.0039f*Hill((a-fold)/.011f)*Hill((y+.125f)/.047f)
                +.0026f*Hill((a-EyeSpacing)/.053f)*Hill((y+.029f)/.013f);
        }
        // The philtrum, nostrils and chin crease stay on the animated lip surface.
        float philtrum=(id==3?.0011f:.0027f)*(Hill((a-.011f)/.007f)-.51f*Hill(a/.009f))
            *Hill((y+.5f*(MouthY+NoseY))/.018f);
        float nostril=(id==3?.0016f:id==0?.0024f:.0042f)*
            Hill((a-(id==4||elder?.024f:.017f))/.008f)*Hill((y+NoseY+.013f)/.0058f);
        float crease=(id==3?.0015f:id==4?.005f:.0033f)*Hill(a/.046f)*Hill((y+MouthY+.026f)/.011f);
        return brow+lid+cheek+bridge+nose+wing+lip+jaw+philtrum-dimple-hollow-nostril-crease;
    }
    Vector3 OnSkin(float x,float y,float z=.002f)=>H+V(x,y,Front(x,y)+z);
    void Portrait(VillageMesh m){
        Vector3 Shape(float u,float t){
            float a=(u-.5f)*Tau;
            float y=Lerp(JawY+.0001f,.2669f,t),c=Cos(a),x=Width(y)*Sin(a);
            return H+V(x,y,Chin(y)+.196f*Span(y)*c+Features(x,y)*SmoothStep(0,1,Clamp01(c*4)));
        }
        m.Surface(112,144,Shape,Color.white,Complexion);
        Color shade=Color.Lerp(skin,Dye(0x8a4639),.58f);
        for(int s=-1;s<=1;s+=2){
            var ear=H+V(s*Cheek*(id==0?.954f:.998f),-.034f,.007f);
            if(id==0){
                // Taper the helix to a leaf point. Both the rim and the
                // recessed inner fold continue behind the temple.
                Vector3 Pin(float t)=>ear+V(s*(.149f*t-.017f),.038f*t*t+.046f*t,-.073f*t);
                m.Sweep(Pin,t=>new Vector2(.066f*(1-t*t),.031f*(1-t))+.001f*Vector2.one,Y,
                    skin,Skin,17,17,(u,t)=>Color.Lerp(skin,Dye(0xec9d80),.36f*t));
                m.Sweep(t=>Pin(t*.837f)+Z*(.027f*(1-t*.8f)+.003f),
                    t=>new Vector2(.039f*(.012f+Sin(PI*t)),.0071f),Y,shade,Skin,14,8);
                m.Line(t=>Pin(t)+V(0,.048f*(1-t*t),.016f*(1-t)),.008f,.0016f,skin,Skin,16,6);
                m.Curve(Pin(.049f)+Z*.03f-Y*.028f,Pin(.27f)+Y*.021f+Z*.038f,
                    Pin(.689f)+Z*.022f,.0058f,.0012f,Color.Lerp(skin,shade,.28f),Skin,17);
            }else{
                m.Egg(ear,V(.039f,.062f,.035f),skin,Skin,21,14,Quaternion.Euler(0,0,-s*21));
                m.Egg(ear+V(.011f*s,0,.019f),V(.022f,.04f,.019f),shade,Skin);
                m.Curve(ear+V(0,-.022f,.036f),ear+V(s*.038f,.043f,.031f),ear+V(s*.006f,.029f,.039f),.005f,.003f,skin,Skin);
            }
            if(id==0){
                var stud=ear+V(s*.01f,-.038f,.024f);
                m.Egg(stud,Vector3.one*.012f,gold,Gold,12,8);
                m.Ring(stud-Y*.02f,Y*.02f,V(s*.013f,0,-.008f),.0031f,gold);
                m.Egg(stud-Y*.048f,V(.011f,.021f,.011f),jade,Glaze);
            }
            // Brush-shaped brows, a shallow fold and a few individual hairs.
            Vector3 Brow(float t){
                float start=id==4?.014f:id==3?.056f:id==6?.029f:id==0?.031f:.026f;
                float end=id==3?.164f:id==0?.148f:id==6?.149f:.134f;
                float rise=id switch{0=>.05f,1=>.043f,2=>.051f,3=>.082f,4=>.018f,5=>.058f,_=>.04f};
                float tilt=id switch{0=>.004f,1=>-.004f,2=>-.011f,3=>-.019f,4=>.029f,5=>-.014f,_=>.009f};
                float y=rise+tilt*t+(id==3?.018f:id==4?.012f:id==6?.016f:.011f)*Sin(PI*t);
                return OnSkin(s*Lerp(start,end,t),y,.003f);
            }
            var brow=elder?Color.Lerp(hair,Dye(0x604341),id==2?.148f:.299f):Color.Lerp(hair,skin,id==4?.023f:.048f);
            m.Sweep(Brow,t=>new Vector2((id==4?.0131f:id==6?.0096f:elder?.0085f:id==0?.0049f:female?.0056f:.0066f)*(.13f+.87f*Sin(PI*(.23f+.77f*t))),.004f)*Lerp(.064f,1,SmoothStep(0,1,Min(1,t*16))),Y,brow,Hair,21);
            for(int j=0;j<11;j++){
                float start=.069f*j;
                float lift=(female?.0064f:.0114f)*(1-.47f*start);
                var a=Brow(start)+V(0,-lift*.59f,.0031f);
                var c=Brow(start+.181f)+V(0,lift,.003f);
                m.Curve(a,Brow(start+.069f)+V(0,lift*1.12f,.008f),c,.0013f,.00021f,
                    Color.Lerp(brow,hair,.427f)*(1.04f+.124f*Cos(j*7)),Hair,6);
            }
        }
        if(id==1)Spectacles(m);
        if(id==2)Goatee(m);
    }

    void Spectacles(VillageMesh m){
        var brass=Dye(0x634530);
        var edge=Dye(0xbd915a);
        for(int s=-1;s<=1;s+=2){
            Vector3 Rim(float a)=>H+V(s*(.081f+.055f*Cos(a)),-.01f+.052f*Sin(a),
                .205f-.029f*Cos(a)-.0026f*Sin(a));
            m.Line(t=>Rim(t*Tau),.0031f,.0031f,brass,Gold,57,8);
            m.Line(t=>Rim(.246f+t*1.611f)+Z*.0024f,.001f,.00044f,edge,Gold,19,5);
            m.Line(t=>Rim(3.89f+.84f*t)+Z*.0023f,.00084f,.00023f,edge,Gold,14,6);
            var hinge=Rim(.152f);
            m.Egg(hinge,V(.008f,.005f,.005f),brass,Gold);
            m.Curve(hinge,H+V(s*.176f,.007f,.119f),H+V(s*.172f,.006f,-.021f),
                .0033f,.0025f,brass,Gold,22);
            m.Egg(hinge+Z*.0049f,Vector3.one*.0027f,edge,Gold,7,6);
            m.Curve(Rim(2.71f),H+V(s*.015f,.005f,.245f),H+V(0,.006f,.245f),.0031f,.0029f,brass,Gold);
            m.Egg(H+V(s*.026f,-.029f,.223f),V(.0034f,.009f,.009f),edge,Gold);
        }
    }

    void Goatee(VillageMesh m){
        var tone=Dye(0xd4ccc1);
        // A narrow silver tuft starts below the lower lip. Sideburns
        // stop at the jaw so that the weathered cheeks stay visible.
        for(int j=-11;j<=11;j++){
            float f=j/11f;
            var root=OnSkin(.068f*f,-.193f-.011f*f*f+.008f*Sin(j*5),-.007f);
            var mid=H+V(.063f*f+.005f*Cos(11*j),-.263f,.161f-.048f*f*f);
            var end=H+V(.013f*f+.007f*Sin(7*j),-.347f+.054f*f*f+.006f*Cos(j*9),.153f+.009f*Cos(13*j));
            var tint=tone*(.903f+.091f*Cos(17*j));
            m.Sweep(t=>Arc(root,mid,end,t),
                t=>new Vector2(.016f,.028f)*(.028f+Sin(PI*Pow(t,.742f))),X,tint,Hair,16,8);
            m.Curve(root+Z*.004f,mid+Z*.037f,end+Z*.011f,.0017f,.0003f,tint*1.092f,Hair,17);
        }
        for(int s=-1;s<=1;s+=2){
            for(int j=0;j<7;j++){
                float t=j/6f;
                var top=OnSkin(s*(-.003f+.038f*t),-.126f+.014f*t,.003f);
                var middle=OnSkin(s*(.053f+.024f*t),-.119f-.007f*t,.034f);
                var end=OnSkin(s*(.091f+.007f*t),-.159f+.024f*t+.005f*Cos(j*8),.003f);
                m.Sweep(u=>Arc(top,middle,end,u),
                    u=>new Vector2(.0101f,.009f)*(.071f+Sin(PI*(.21f+.79f*u))),Y,
                    tone*(1.032f+.096f*Cos(j*7)),Hair,16,8);
                m.Curve(top+Z*.011f,middle+Z*.014f,end+Y*.002f,
                    .0016f,.00027f,tone*(.99f+.159f*Sin(j*11)),Hair,16);
            }
            for(int j=0;j<11;j++){
                float f=.872f+.0107f*j;
                float start=-.011f-.027f*Sin(1.39f*j);
                float end=-.166f-.043f*Sin(7.89f*j);
                Vector3 Whisker(float t){
                    float y=Lerp(start,end,t);
                    float side=f+.011f*Sin(t*PI+.71f*j)-.027f*t;
                    return OnSkin(s*Width(y)*side,y,.0029f*Sin(PI*t));
                }
                m.Sweep(Whisker,t=>Vector2.one*(.0038f*Sin(t*PI)+.00015f),
                    X,Color.Lerp(hair,tone,.32f+.285f*Sin(8*j)),Hair,16,5);
            }
        }
    }

    SkinnedMeshRenderer lids;
    void BindBlink(Transform piece,Mesh mesh,Material mat){
        var closed=new VillageMesh();
        Gaze(closed,true);
        closed.AddShape(mesh,H,"闭眼");
        lids=BindFeature(piece,mesh,mat,new Bounds(Z*.151f,V(.418f,.183f,.224f)));
    }

    // The eye surface follows the cheek even at the outer corner. Its
    // almond-shaped opening and highlights close together on each blink.
    void Gaze(VillageMesh m,bool shut){
        float span=EyeWidth,height=EyeHeight,separation=EyeSpacing;
        float radius=id switch{0=>.0273f,1=>.0197f,2=>.0161f,3=>.0384f,4=>.0162f,5=>.0198f,_=>.0239f};
        var line=elder?Dye(0x664637):Dye(id==3?0x4f2d25:0x35221e);
        var hue=Dye(id==0?0x318452:id==1?0x5a3526:id==2?0x574033:id==3?0xa35c1e:id==4?0x523427:id==5?0x59807b:0x398673);
        for(int s=-1;s<=1;s+=2){
            Vector3 At(float u,float t){
                float a=2*u-1,b=Max(0,1-a*a);
                float x=s*(separation+a*span);
                float slope=a*(elder?-.003f:id==1?-.002f:id==4?.005f:id==3?.0005f:id==6?.002f:id==0?.0025f:.004f);
                if(shut){
                    // The lash edge settles onto the lower lid. Sink the
                    // cornea just below it instead of squashing the highlights.
                    float crease=slope-(id==3?.016f:.007f)*b+(id==3?-.004f:0);
                    return OnSkin(x,crease+.00031f*t,.0019f-.019f*b*t*(1-t));
                }
                float arch=Sqrt(b)*(1-.078f*a);
                float y=slope+height*arch*Lerp(id==3?-.884f:id==0?-.84f:-.736f,1+.064f*a,t);
                if(id==5)y+=.0007f*b;
                if(id==3)y+=.002f*b-.003f;
                if(id==4)y-=.004f*b;
                return OnSkin(x,y,.0029f+.0099f*b*(.38f+2.48f*t*(1-t)));
            }
            Color Iris(float u,float t){
                var p=At(u,t)-H;
                float a=(p.x-s*(separation-.004f))/radius,b=(p.y-(id==4?-.002f:.0005f))/radius;
                float r=Sqrt(a*a+b*b);
                float corner=Pow(Abs(u*2-1),3);
                var white=Color.Lerp(Dye(0xfff7e9),Dye(0x996564),.31f*t*t+.34f*corner);
                float ring=Atan2(a,b);
                float grain=.047f*Sin(ring*27+4*r)+.036f*Sin(ring*53-7*r);
                var c=Color.Lerp(hue*(id==3?1.401f:1.309f),hue*.389f,Clamp01(.484f+b*.739f));
                var iris=Color.Lerp(c,Dye(id==0||id==6||id==5?0xb8cf9b:id==3?0xf8ba46:0xe6a260),(id==3?.551f:id==0||id==6?.441f:.319f)*Hill((r-.701f)/.23f)*Clamp01(-b));
                iris*=1+grain;
                iris=Color.Lerp(iris,Dye(0x281a1a),SmoothStep(0,1,InverseLerp(.774f,.942f,r)));
                iris=Color.Lerp(Dye(0x1e151a),iris,SmoothStep(0,1,InverseLerp(id==3?.525f:.399f,id==3?.654f:.516f,r)));
                float lid=SmoothStep(0,1,InverseLerp(.667f,.996f,t));
                iris=Color.Lerp(iris,Dye(0x645051),lid*.254f);
                return Color.Lerp(iris,white,SmoothStep(0,1,InverseLerp(.969f,1.047f,r)));
            }
            m.Surface(41,83,At,pearl,Eye,shut?null:Iris,false);
            m.Line(t=>At(t,0)+Z*.0007f,.00047f,.0011f,Color.Lerp(skin,line,elder?.418f:id==3||id==6?.219f:.412f),Felt,24,6);
            m.Line(t=>At(.195f+.561f*t,0)+Z*(shut?-.007f:.0018f),.00082f,.00036f,Color.Lerp(pearl,skin,.29f),Eye,17,5);
            m.Line(t=>At(t,1)+Z*(shut?.0032f:.0013f),.0013f,id==3?.0046f:id==0||id==6?.0038f:.0027f,line,Felt,24,7);
            m.Line(t=>At(.13f+.82f*t,1)+V(0,shut?.015f:.008f,shut?-.001f:.0003f),.00065f,.0015f,Color.Lerp(skin,line,.39f),Skin,18,5);
            if(id==3)m.Line(t=>At(t,1)+Z*.0016f,.0031f,.0066f,line,Felt,25,7);
            if(female)for(int j=0;j<(id==5?3:6);j++){
                var baseAt=At(.651f+.058f*j,1)+Z*.002f;
                float end=.006f+.0014f*j;
                m.Curve(baseAt,baseAt+V(s*.0013f*j,shut?-end*.79f:end,.002f),
                    baseAt+V(s*end,shut?-.005f:.009f,.004f),id==5?.00107f:.00169f,.00021f,line,Hair,6);
            }
            if(female)m.Curve(At(.81f,1),At(1,1)+Y*.007f,At(1,1)+V((id==5?.007f:.012f)*s,id==5?.004f:.012f,-.005f),id==5?.002f:.0044f,.0003f,line,Felt);
            var lamp=At(.46f+s*.093f,.719f)+Z*(shut?-.014f:.0013f);
            m.Egg(lamp,Vector3.one*(id==3?.0074f:id==2||id==4?.0023f:id==0?.0045f:.0038f),Dye(0xfff6dc),Wick,11,8);
            m.Egg(At(.47f-s*.119f,.317f)+Z*(shut?-.012f:.001f),Vector3.one*(id==3?.004f:.0023f),pearl,Eye,8,6);
        }
    }
}
