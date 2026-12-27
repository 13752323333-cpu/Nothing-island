using UnityEngine;
using static UnityEngine.Mathf;
using static VillageMesh;

internal sealed partial class Islander {
    static readonly Vector3 H=Y*2.063f;
    static float Hill(float x)=>Exp(-x*x);
    float Cheek=>id switch{0=>.177f,1=>.177f,2=>.191f,3=>.215f,4=>.217f,5=>.19f,_=>.186f};
    float Taper=>id switch{0=>.207f,1=>.093f,2=>.098f,3=>.059f,4=>.014f,5=>.131f,_=>.149f};
    float JawY=>id switch{0=>-.243f,1=>-.257f,2=>-.248f,3=>-.207f,4=>-.261f,5=>-.237f,_=>-.239f};
    float Span(float y)=>Sqrt(Max(.0001f,1-Pow((y-.009f)/(y<.009f?.009f-JawY:.258f),2)));
    float Width(float y)=>Cheek*Span(y)*(1-Taper*SmoothStep(0,1,InverseLerp(-.047f,-.228f,y)));
    float Chin(float y){
        // A continuous jaw curve keeps light from breaking into a straight
        // band where the cheek transitions into the lower lip.
        float q=Clamp01((.003f-y)/(.003f-JawY));
        return -.009f+(id==3?.081f:id==4?.092f:id==1?.101f:.092f)*q*q*q;
    }
    float Front(float x,float y){
        float u=x/Max(.0001f,Width(y));
        float z=.196f*Span(y)*Sqrt(Max(0,1-u*u));
        return Chin(y)+z+Features(x,y);
    }
    float Features(float x,float y){
        float a=Abs(x);
        float brow=(id==4?.019f:elder?.013f:id==1?.011f:.007f)*Hill((a-.083f)/.055f)*Hill((y-.048f)/.026f);
        float lid=(id==3?-.006f:id==2?-.019f:-.013f)*Hill((a-.08f)/.041f)*Hill(y/.034f);
        float cheek=(id==3?.025f:elder?.016f:.013f)*Hill((a-.093f)/.065f)*Hill((y+.059f)/.061f);
        float bridge=(id==3?.009f:id==1||id==2?.039f:female?.024f:.034f)*Hill(x/.026f)*Hill((y+.027f)/.072f);
        float nose=(elder?.031f:id==3?.011f:id==4?.035f:.024f)*Hill(x/.026f)*Hill((y+.067f)/.022f);
        float wing=(id==3?.004f:id==4?.021f:.014f)*Hill((a-(id==4?.028f:.023f))/.015f)*Hill((y+.077f)/.013f);
        float lip=.012f*Hill(x/.064f)*Hill((y+MouthY)/.038f);
        float dimple=(id==3?.005f:.002f)*Hill((a-.051f)/.013f)*Hill((y+.127f)/.016f);
        float hollow=0;
        if(elder){
            float fold=.029f-.376f*(y+.066f);
            hollow=.0027f*Hill((a-fold)/.011f)*Hill((y+.108f)/.042f)
                +.0017f*Hill((a-.096f)/.053f)*Hill((y+.029f)/.013f);
        }
        return brow+lid+cheek+bridge+nose+wing+lip-dimple-hollow;
    }
    Vector3 OnSkin(float x,float y,float z=.002f)=>H+V(x,y,Front(x,y)+z);
    void Portrait(VillageMesh m){
        Vector3 Shape(float u,float t){
            float a=(u-.5f)*Tau;
            float y=Lerp(JawY+.0001f,.2669f,t),c=Cos(a),x=Width(y)*Sin(a);
            return H+V(x,y,Chin(y)+.196f*Span(y)*c+Features(x,y)*SmoothStep(0,1,Clamp01(c*4)));
        }
        m.Surface(94,128,Shape,Color.white,Complexion);
        Color shade=Color.Lerp(skin,Dye(0x8a4639),.58f);
        for(int s=-1;s<=1;s+=2){
            var ear=H+V(s*Cheek*.954f,-.034f,.002f);
            if(id==0){
                // Taper the helix to a leaf point. Both the rim and the
                // recessed inner fold continue behind the temple.
                Vector3 Pin(float t)=>ear+V(s*(.162f*t-.017f),.049f*t*t+.062f*t,-.069f*t);
                m.Sweep(Pin,t=>new Vector2(.066f*(1-t*t),.031f*(1-t))+.001f*Vector2.one,Y,
                    skin,Skin,17,17,(u,t)=>Color.Lerp(skin,Dye(0xec9d80),.36f*t));
                m.Sweep(t=>Pin(t*.837f)+Z*(.027f*(1-t*.8f)+.003f),
                    t=>new Vector2(.039f*(.012f+Sin(PI*t)),.0071f),Y,shade,Skin,14,8);
                m.Line(t=>Pin(t)+V(0,.044f*(1-t),.012f*(1-t)),.009f,.0016f,skin,Skin,16,6);
            }else{
                m.Egg(ear,V(.039f,.062f,.035f),skin,Skin,21,14,Quaternion.Euler(0,0,-s*21));
                m.Egg(ear+V(.011f*s,0,.019f),V(.022f,.04f,.019f),shade,Skin);
                m.Curve(ear+V(0,-.022f,.036f),ear+V(s*.038f,.043f,.031f),ear+V(s*.006f,.029f,.039f),.005f,.003f,skin,Skin);
            }
            if(id==0 || id==5){
                var stud=ear+V(s*.01f,-.038f,.024f);
                m.Egg(stud,Vector3.one*.012f,gold,Gold,12,8);
                m.Ring(stud-Y*.02f,Y*.02f,V(s*.013f,0,-.008f),.0031f,gold);
                m.Egg(stud-Y*.048f,V(.011f,.021f,.011f),id==5?pearl:jade,Glaze);
            }
            // Brush-shaped brows, a shallow fold and a few individual hairs.
            Vector3 Brow(float t){
                float x=(.024f+(id==4?.132f:id==3?.127f:.112f)*t)*s;
                float y=(id==3?.055f:id==4?.034f:id==1?.042f:.046f)+(id==4?.026f:elder?-.003f:id==0?.009f:id==6?.018f:.012f)*t+(id==3?.019f:id==6?.006f:.013f)*Sin(PI*t);
                return OnSkin(x,y,.003f);
            }
            var brow=elder?Color.Lerp(hair,Dye(0x5f4643),.49f):hair*.93f;
            m.Sweep(Brow,t=>new Vector2((id==4?.0134f:female?.0069f:.0091f)*(.13f+.87f*Sin(PI*(.23f+.77f*t))),.004f)*Lerp(.064f,1,SmoothStep(0,1,Min(1,t*16))),Y,brow,Hair,21);
            for(int j=0;j<11;j++){
                float start=.069f*j;
                float lift=(female?.0064f:.0114f)*(1-.47f*start);
                var a=Brow(start)+V(0,-lift*.59f,.0031f);
                var c=Brow(start+.181f)+V(0,lift,.003f);
                m.Curve(a,Brow(start+.069f)+V(0,lift*1.12f,.008f),c,.0013f,.00021f,
                    Color.Lerp(brow,hair,.427f)*(1.04f+.124f*Cos(j*7)),Hair,6);
            }
        }
        if(id==2 || id==4)Beard(m);
    }

    void Beard(VillageMesh m){
        bool grey=id==2;
        var tone=grey?Dye(0xd6cbb2):hair;
        // The darker beard follows the jawline up into the sideburns. Keep
        // the area around the blend-shaped lips free when the mouth opens.
        float reach=grey?.149f:.192f;
        Vector3 Jaw(float u,float t){
            float x=(u-.5f)*2;
            float y=Lerp(-.245f+(grey?.073f:.163f)*x*x,
                -.163f+(grey?.082f:.107f)*x*x,t);
            return OnSkin(Clamp(x*reach,-.97f*Width(y),.97f*Width(y)),y,
                .006f+.01f*Sin(PI*t)+.0017f*Cos(27*x));
        }
        m.Surface(12,51,Jaw,tone,Hair,(u,t)=>
            Color.Lerp(tone,skin,.33f*Pow(t,5))*(.869f+.078f*t+.049f*Cos(71*u)),false);
        for(int j=-14;j<=14;j++){
            float f=j/14f;
            var q=Jaw(f*.5f+.5f,.881f-.119f*Abs(f));
            float length=(grey?.144f:.081f)*(1-.648f*f*f)*(.941f+.077f*Cos(j*7.909f));
            var control=q+V(.002f*f,-length*.435f,.015f);
            var tip=q+V(-f*.023f,-length,-.039f+.008f*Cos(5*j));
            m.Sweep(t=>Arc(q,control,tip,t),t=>new Vector2(.017f,.012f)*(.022f+Sin(PI*Pow(t,.769f))*.837f+.29f*(1-t)),X,
                tone*(.984f+.084f*Sin(19*j)),Hair,12,8);
            var root=Jaw(f*.5f+.5f,.927f+.051f*Cos(11*j))-Z*.002f;
            var strand=Color.Lerp(tone,skin,.19f)*(.92f+.119f*Sin(j*5.29f));
            m.Curve(root,control+V(.009f*f,0,.018f),
                tip+V(.006f*f,.009f,.017f),.0043f,.00031f,strand,Hair,11);
        }
        for(int s=-1;s<=1;s+=2){
            m.Sweep(t=>Arc(OnSkin(.0002f*s,-.109f,.004f),OnSkin(.057f*s,-.099f,.024f),
                OnSkin(.099f*s,grey?-.157f:-.139f),t),
                t=>new Vector2(.014f,.009f)*(.17f+Sin(PI*(.23f+.77f*t))),Y,tone*.938f,Hair,19,9);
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
        float radius=height*(elder?1.419f:id==3?1.117f:id==1?1.228f:1.153f);
        var line=elder?Dye(0x543630):Dye(id==3?0x492529:0x311f21);
        var hue=Dye(id==0?0x507452:id==1?0x77482d:id==2?0x6f5947:id==3?0x853f25:id==4?0x683d2e:id==5?0x485969:0x645136);
        for(int s=-1;s<=1;s+=2){
            Vector3 At(float u,float t){
                float a=2*u-1,b=Max(0,1-a*a);
                float x=s*(separation+a*span);
                float slope=a*(elder?-.004f:id==1?-.002f:id==4?.004f:id==3?.001f:id==6?.003f:.005f);
                if(shut){
                    // The lash edge settles onto the lower lid. Sink the
                    // cornea just below it instead of squashing the highlights.
                    float crease=slope-(id==3?.016f:.007f)*b+(id==3?-.004f:0);
                    return OnSkin(x,crease+.00031f*t,.0019f-.019f*b*t*(1-t));
                }
                float y=slope+height*Sqrt(b)*Lerp(id==3?-.886f:-.75f,1,t);
                if(id==5)y+=.0051f*b;
                if(id==3)y+=.003f*b-.005f;
                return OnSkin(x,y,.0029f+.0099f*b*(.38f+2.48f*t*(1-t)));
            }
            Color Iris(float u,float t){
                var p=At(u,t)-H;
                float a=(p.x-s*(separation-.004f))/radius,b=(p.y-.003f)/radius;
                float r=Sqrt(a*a+b*b);
                float corner=Pow(Abs(u*2-1),3);
                var white=Color.Lerp(Dye(0xfff7e9),Dye(0x996564),.31f*t*t+.34f*corner);
                float ring=Atan2(a,b);
                float grain=.047f*Sin(ring*27+4*r)+.036f*Sin(ring*53-7*r);
                var c=Color.Lerp(hue*1.47f,hue*.379f,Clamp01(.484f+b*.739f));
                var iris=Color.Lerp(c,Dye(id==0?0xb8c079:0xe6a260),.309f*Hill((r-.643f)/.203f)*Clamp01(-b));
                iris*=1+grain;
                iris=Color.Lerp(iris,Dye(0x281a1a),SmoothStep(0,1,InverseLerp(.774f,.942f,r)));
                iris=Color.Lerp(Dye(0x1e151a),iris,SmoothStep(0,1,InverseLerp(.412f,.516f,r)));
                float lid=SmoothStep(0,1,InverseLerp(.667f,.996f,t));
                iris=Color.Lerp(iris,Dye(0x645051),lid*.254f);
                return Color.Lerp(iris,white,SmoothStep(0,1,InverseLerp(.969f,1.047f,r)));
            }
            m.Surface(41,83,At,pearl,Eye,shut?null:Iris,false);
            m.Line(t=>At(t,0)+Z*.0007f,.0007f,.0017f,Color.Lerp(skin,line,.688f),Felt,24,6);
            m.Line(t=>At(.195f+.561f*t,0)+Z*(shut?-.007f:.0018f),.00082f,.00036f,Color.Lerp(pearl,skin,.29f),Eye,17,5);
            m.Line(t=>At(t,1)+Z*(shut?.0032f:.0013f),.0019f,female?.0049f:.0037f,line,Felt,24,7);
            m.Line(t=>At(.13f+.82f*t,1)+V(0,shut?.015f:.008f,shut?-.001f:.0003f),.00065f,.0015f,Color.Lerp(skin,line,.39f),Skin,18,5);
            if(id==3)m.Line(t=>At(t,1)+Z*.0016f,.0031f,.0066f,line,Felt,25,7);
            if(female)for(int j=0;j<6;j++){
                var baseAt=At(.651f+.058f*j,1)+Z*.002f;
                float end=.006f+.0014f*j;
                m.Curve(baseAt,baseAt+V(s*.0013f*j,shut?-end*.79f:end,.002f),
                    baseAt+V(s*end,shut?-.005f:.009f,.004f),.00176f,.00021f,line,Hair,6);
            }
            if(female)m.Curve(At(.81f,1),At(1,1)+Y*.007f,At(1,1)+V(.014f*s,.012f,-.005f),.0044f,.0003f,line,Felt);
            var lamp=At(.46f+s*.093f,.719f)+Z*(shut?-.014f:.0013f);
            m.Egg(lamp,Vector3.one*(id==3?.0073f:.0042f),Dye(0xfff6dc),Wick,11,8);
            m.Egg(At(.47f-s*.119f,.317f)+Z*(shut?-.012f:.001f),Vector3.one*(id==3?.004f:.0023f),pearl,Eye,8,6);
        }
    }
}
