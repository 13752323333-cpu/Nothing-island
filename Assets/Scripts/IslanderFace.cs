using UnityEngine;
using static UnityEngine.Mathf;
using static VillageMesh;

internal sealed partial class Islander {
    static readonly Vector3 H=Y*2.063f;
    static float Hill(float x)=>Exp(-x*x);
    float Cheek=>id switch{0=>.181f,1=>.182f,2=>.197f,3=>.195f,4=>.212f,5=>.184f,_=>.199f};
    float Taper=>id switch{0=>.19f,1=>.16f,2=>.076f,3=>.13f,4=>.017f,5=>.12f,_=>.068f};
    float Span(float y)=>Sqrt(Max(.0001f,1-Pow((y-.009f)/.258f,2)));
    float Width(float y)=>Cheek*Span(y)*(1-Taper*SmoothStep(0,1,InverseLerp(-.047f,-.228f,y)));
    static float Chin(float y)=>-.009f+.096f*SmoothStep(0,1,InverseLerp(-.101f,-.249f,y));
    float Front(float x,float y){
        float u=x/Max(.0001f,Width(y));
        float z=.196f*Span(y)*Sqrt(Max(0,1-u*u));
        return Chin(y)+z+Features(x,y);
    }
    float Features(float x,float y){
        float a=Abs(x);
        float brow=.008f*Hill((a-.083f)/.055f)*Hill((y-.048f)/.026f);
        float lid=-.012f*Hill((a-.08f)/.041f)*Hill(y/.034f);
        float cheek=(id==3?.021f:elder?.011f:.015f)*Hill((a-.093f)/.065f)*Hill((y+.059f)/.061f);
        float bridge=(id==3?.016f:id==1||id==2?.034f:female?.021f:.028f)*Hill(x/.026f)*Hill((y+.027f)/.072f);
        float nose=(elder?.035f:.026f)*Hill(x/.026f)*Hill((y+.067f)/.022f);
        float wing=.018f*Hill((a-.023f)/.014f)*Hill((y+.077f)/.013f);
        float lip=.009f*Hill(x/.056f)*Hill((y+.132f)/.027f);
        float dimple=(id==3?.005f:.002f)*Hill((a-.051f)/.013f)*Hill((y+.127f)/.016f);
        float hollow=0;
        if(elder){
            float fold=.029f-.376f*(y+.066f);
            hollow=.004f*Hill((a-fold)/.009f)*Hill((y+.108f)/.042f)
                +.003f*Hill((a-.096f)/.053f)*Hill((y+.029f)/.009f);
        }
        return brow+lid+cheek+bridge+nose+wing+lip-dimple-hollow;
    }
    Vector3 OnSkin(float x,float y,float z=.002f)=>H+V(x,y,Front(x,y)+z);
    void Portrait(VillageMesh m){
        Vector3 Shape(float u,float t){
            float y=Lerp(-.2489f,.2669f,t),c=Cos(u*Tau),x=Width(y)*Sin(u*Tau);
            return H+V(x,y,Chin(y)+.196f*Span(y)*c+(c>0?Features(x,y):0));
        }
        Color Blush(float u,float t){
            var point=Shape(u,t)-H;
            float x=Abs(point.x),y=point.y;
            float pink=Hill((x-.097f)/.061f)*Hill((y+.057f)/.04f);
            float tip=Hill(x/.029f)*Hill((y+.074f)/.018f);
            float socket=Hill((x-.08f)/.068f)*Hill((y-.018f)/.04f);
            Color c=Color.Lerp(skin,Dye(0xd46e5b),Max(pink*(elder?.23f:.41f),tip*.3f));
            c=Color.Lerp(c,Dye(0x945458),socket*.35f);
            float shade=SmoothStep(0,1,InverseLerp(.077f,.168f,y));
            float side=SmoothStep(0,1,InverseLerp(Cheek*.62f,Cheek,x));
            float fold=Hill((x-.032f)/.009f)*Hill((y+.08f)/.01f);
            float philtrum=Hill(x/.008f)*Hill((y+.109f)/.019f);
            float jaw=Hill((y+.153f)/.009f)*Hill(x/.047f);
            c=Color.Lerp(c,Dye(0xa26150),.22f*side+.42f*shade+.31f*fold+.079f*philtrum+.22f*jaw);
            if(elder){
                float laugh=Hill((x-.029f+.376f*(y+.066f))/.008f)*Hill((y+.111f)/.044f);
                float underEye=Hill((x-.093f)/.047f)*Hill((y+.031f)/.013f);
                float temple=Hill((x-.139f)/.022f)*Hill((y+.042f)/.051f);
                c=Color.Lerp(c,Dye(0x89493e),.26f*laugh+.22f*underEye+.17f*temple);
            }
            var jawLight=Color.Lerp(c,Dye(0xf6b293),.106f*Hill((y+.189f)/.023f));
            return point.z<0?skin:jawLight*Lerp(.82f,1,InverseLerp(-.255f,-.146f,y));
        }
        m.Surface(87,108,Shape,skin,Skin,Blush);
        Color shade=Color.Lerp(skin,Dye(0x8a4639),.58f);
        for(int s=-1;s<=1;s+=2){
            var ear=H+V(s*Cheek*.954f,-.034f,.002f);
            m.Egg(ear,V(.042f,.063f,.036f),skin,Skin,21,14,Quaternion.Euler(0,0,-s*21));
            m.Egg(ear+V(.011f*s,0,.019f),V(.022f,.04f,.019f),shade,Skin);
            m.Curve(ear+V(0,-.022f,.036f),ear+V(s*.038f,.043f,.031f),ear+V(s*.006f,.029f,.039f),.005f,.003f,skin,Skin);
            if(female || id==1){
                var stud=ear+V(s*.01f,-.038f,.024f);
                m.Egg(stud,Vector3.one*.012f,gold,Gold,12,8);
                m.Ring(stud-Y*.02f,Y*.02f,V(s*.013f,0,-.008f),.0031f,gold);
                m.Egg(stud-Y*.048f,V(.011f,.021f,.011f),id==5?pearl:jade,Glaze);
            }
            m.Egg(OnSkin(s*.018f,-.081f,.0007f),V(.0067f,.0025f,.0021f),shade,Skin,15,8,Quaternion.Euler(0,0,s*16));
            // Brush-shaped brows, a shallow fold and a few individual hairs.
            Vector3 Brow(float t){
                float x=(.027f+.113f*t)*s;
                float y=.052f+(id==4?.026f:elder?-.006f:id==0?.009f:id==6?.02f:.014f)*t+(id==3?.019f:id==6?.006f:.013f)*Sin(PI*t);
                return OnSkin(x,y,.003f);
            }
            var brow=elder?Color.Lerp(hair,Dye(0x5f4643),.42f):hair*.89f;
            m.Sweep(Brow,t=>new Vector2((female?.007f:.0117f)*(.13f+.87f*Sin(PI*(.23f+.77f*t))),.004f)*Lerp(.064f,1,SmoothStep(0,1,Min(1,t*16))),Y,brow,Hair,21);
            if(elder){
                var fold=Color.Lerp(skin,shade,.42f);
                m.Line(t=>OnSkin(s*(.041f+t*.076f),-.017f-.013f*Sin(PI*t)-.004f*t,.0011f),
                    .00045f,.0013f,fold,Skin,13,5);
                m.Line(t=>OnSkin(s*(.031f+.028f*t),-.083f-.058f*t,.0012f),
                    .0014f,.00041f,fold,Skin,13,5);
                for(int j=0;j<2;j++)
                    m.Line(t=>OnSkin(s*(.115f+t*.026f),-.015f-.012f*j-.016f*t+.008f*t*j,.0014f),
                        .00148f,.00051f,Color.Lerp(skin,shade,.62f),Skin,9,5);
            }
        }
        if(!female && (id==2 || id==4)){
            var tone=Color.Lerp(hair,Dye(0x594846),.28f);
            for(int j=-9;j<=9;j++){
                float f=j/9f;
                var q=OnSkin(f*.071f,-.177f+.013f*f*f);
                float length=(id==2?.137f:.067f)*(1-.64f*f*f);
                m.Curve(q,q+V(.013f*f,-length*.35f,.033f),q+V(-.011f*f,-length,.016f),
                    .016f,.0007f,tone*(1+.091f*Sin(19*j)),Hair,12);
            }
            for(int s=-1;s<=1;s+=2)
                m.Curve(OnSkin(0,-.107f),OnSkin(.049f*s,-.108f,.019f),OnSkin(.083f*s,id==2?-.176f:-.131f),
                    .014f,.002f,tone,Hair,14);
        }
        if(id==0 || id==3)m.Egg(OnSkin(0,.079f),V(.006f,.011f,.003f),red,Felt,14,9);
        if(id==1 || id==3)for(int k=0;k<12;k++){
            float x=(k%2==0?-1:1)*(.086f+.033f*Sin(7.5f*k));
            m.Egg(OnSkin(x,-.053f+.012f*Cos(1.9f*k)),Vector3.one*.0019f,Color.Lerp(shade,skin,.36f),Skin,8,5);
        }
    }

    // The eye surface follows the cheek even at the outer corner. Its
    // almond-shaped opening and highlights close together on each blink.
    void Gaze(VillageMesh m){
        float span=id==3?.056f:id==5?.049f:id==4?.046f:female?.052f:.048f;
        float height=elder?.019f:id==3?.033f:id==4?.021f:id==0?.029f:id==6?.026f:.024f;
        float radius=height*(elder?1.27f:1.052f);
        float separation=Cheek*.45f;
        var line=elder?Dye(0x573c38):Dye(0x3a2430);
        var hue=Dye(id==0?0x608a68:id==1?0x875332:id==2?0x645248:id==3?0x9d573c:id==4?0x754329:id==5?0x3d7684:0x507664);
        for(int s=-1;s<=1;s+=2){
            Vector3 At(float u,float t){
                float a=2*u-1,b=Max(0,1-a*a);
                float x=s*(separation+a*span);
                float y=a*(elder?-.006f:id==1?-.002f:id==4?.008f:id==3?.001f:.006f)+height*Sqrt(b)*Lerp(-.75f,1,t);
                return OnSkin(x,y,.0035f+.0105f*b*(.38f+2.48f*t*(1-t)));
            }
            Color Iris(float u,float t){
                var p=At(u,t)-H;
                float a=(p.x-s*(separation-.004f))/radius,b=(p.y-.003f)/radius;
                float r=Sqrt(a*a+b*b);
                var white=Color.Lerp(Dye(0xfff6e9),Dye(0x9d7470),.41f*t*t);
                var c=Color.Lerp(hue*1.46f,hue*.38f,Clamp01(.48f+b*.67f));
                c=Color.Lerp(c,Dye(0x251c23),Max(SmoothStep(0,1,InverseLerp(.76f,.98f,r)),1-SmoothStep(0,1,InverseLerp(.42f,.57f,r))));
                return Color.Lerp(c*(.946f+.064f*Sin(Atan2(a,b)*26)),white,SmoothStep(0,1,InverseLerp(.943f,1.058f,r)));
            }
            m.Surface(41,83,At,pearl,Eye,Iris,false);
            m.Line(t=>At(t,0)+Z*.0007f,.0009f,.0021f,Color.Lerp(skin,line,.69f),Felt,18,6);
            m.Line(t=>At(t,1)+Z*.0013f,.0019f,female?.0049f:.0037f,line,Felt,24,7);
            m.Line(t=>At(.13f+.82f*t,1)+V(0,.008f,.0003f),.00065f,.0015f,Color.Lerp(skin,line,.39f),Skin,18,5);
            if(female)m.Curve(At(.81f,1),At(1,1)+Y*.007f,At(1,1)+V(.014f*s,.012f,-.005f),.0044f,.0003f,line,Felt);
            var lamp=At(.46f+s*.093f,.719f)+Z*.0013f;
            m.Egg(lamp,Vector3.one*.0059f,Dye(0xfff6dc),Wick,11,8);
            m.Egg(At(.47f-s*.119f,.317f)+Z*.001f,Vector3.one*.0028f,pearl,Eye,8,6);
        }
    }
}
