using UnityEngine;
using static UnityEngine.Mathf;
using static VillageMesh;

internal sealed partial class Islander {
    static readonly Vector3 H=Y*2.063f;
    static float Hill(float x)=>Exp(-x*x);
    float Cheek=>female?.182f:elder?.196f:id==4?.21f:.191f;
    float Span(float y)=>Sqrt(Max(.0001f,1-Pow((y-.009f)/.258f,2)));
    float Width(float y)=>Cheek*Span(y)*(1-(female?.157f:.057f)*SmoothStep(0,1,InverseLerp(-.047f,-.228f,y)));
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
        float cheek=.014f*Hill((a-.093f)/.065f)*Hill((y+.059f)/.061f);
        float bridge=(female?.021f:.03f)*Hill(x/.026f)*Hill((y+.027f)/.072f);
        float nose=(elder?.035f:.026f)*Hill(x/.026f)*Hill((y+.067f)/.022f);
        float wing=.018f*Hill((a-.023f)/.014f)*Hill((y+.077f)/.013f);
        return brow+lid+cheek+bridge+nose+wing+.009f*Hill(x/.056f)*Hill((y+.132f)/.027f);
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
            float pink=Hill((x-.097f)/.057f)*Hill((y+.057f)/.037f);
            float tip=Hill(x/.029f)*Hill((y+.074f)/.018f);
            float socket=Hill((x-.08f)/.068f)*Hill((y-.018f)/.04f);
            Color c=Color.Lerp(skin,Dye(0xd46e5b),Max(pink*.39f,tip*.24f));
            c=Color.Lerp(c,Dye(0x945458),socket*.285f);
            return point.z<0?skin:c*Lerp(.865f,1,InverseLerp(-.255f,-.146f,y));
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
                float y=.052f+(id==4?.026f:elder?.003f:.014f)*t+.013f*Sin(PI*t);
                return OnSkin(x,y,.003f);
            }
            var brow=elder?Color.Lerp(hair,Dye(0x4e4143),.68f):hair*.89f;
            m.Sweep(Brow,t=>new Vector2((female?.008f:.013f)*(.13f+.87f*Sin(PI*(.23f+.77f*t))),.004f)*Lerp(.064f,1,SmoothStep(0,1,Min(1,t*16))),Y,brow,Hair,21);
            if(elder){
                for(int j=0;j<2;j++)
                    m.Line(t=>OnSkin(s*(.115f+t*.026f),-.015f-.012f*j-.016f*t+.008f*t*j,.0014f),
                        .0015f,.0003f,Color.Lerp(skin,shade,.57f),Skin,9,5);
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
        float span=female?.053f:.049f;
        float height=elder?.019f:female?.031f:.025f;
        float radius=height*(elder?1.27f:1.052f);
        float separation=Cheek*.45f;
        var line=elder?Dye(0x573c38):Dye(0x3a2430);
        var hue=Dye(id==0?0x608a68:id==1?0x875332:id==2?0x645248:id==3?0x9d573c:id==4?0x754329:id==5?0x3d7684:0x507664);
        for(int s=-1;s<=1;s+=2){
            Vector3 At(float u,float t){
                float a=2*u-1,b=Max(0,1-a*a);
                float x=s*(separation+a*span);
                float y=a*(elder?-.005f:.005f)+height*Sqrt(b)*Lerp(-.75f,1,t);
                return OnSkin(x,y,.0035f+.0105f*b*(.38f+2.48f*t*(1-t)));
            }
            Color Iris(float u,float t){
                var p=At(u,t)-H;
                float a=(p.x-s*(separation-.004f))/radius,b=(p.y-.003f)/radius;
                float r=Sqrt(a*a+b*b);
                var white=Color.Lerp(Dye(0xffefda),Dye(0x9d7470),.34f*t*t);
                var c=Color.Lerp(hue*1.46f,hue*.38f,Clamp01(.48f+b*.67f));
                c=Color.Lerp(c,Dye(0x251c23),Max(SmoothStep(0,1,InverseLerp(.76f,.98f,r)),1-SmoothStep(0,1,InverseLerp(.42f,.57f,r))));
                return Color.Lerp(c*(.975f+.025f*Sin(Atan2(a,b)*26)),white,SmoothStep(0,1,InverseLerp(.943f,1.058f,r)));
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
    void Lips(VillageMesh m){
        float span=female?.044f:.049f;
        Vector3 Bow(float t){
            float x=2*t-1;
            return OnSkin(span*x,-.132f+.008f*x*x,.004f);
        }
        var tone=Color.Lerp(skin,Dye(0xa03b3b),female?.76f:.57f);
        m.Sweep(Bow,t=>new Vector2(.006f*Sin(PI*t)+.00032f,.002f),Y,Dye(0x622e2c),Felt,22);
        m.Line(t=>Bow(t)+Y*(.0022f+.0026f*Abs(Sin(2*PI*t)))+Z*.001f,.002f,.002f,tone,Skin,23);
        m.Sweep(t=>Bow(t)-Y*(.0061f*Sin(PI*t))+Z*.0016f,t=>new Vector2(.0051f,.0034f)*(.01f+Sin(PI*t)),
            Y,Color.Lerp(tone,skin,.35f),Skin,22);
    }
}
