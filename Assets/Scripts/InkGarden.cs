using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using static InkSigns;
using Echo=InkEchoes.Echo;
using Mark=WispCanvas.Ink;

internal sealed partial class InkPainter {
    static readonly Color goldLeaf=C(0xffbe38),sakura=C(0xff8eaa),peony=C(0xe42862),pollen=C(0xfff3a0),
        plum=C(0xa13886),sprout=C(0x87ec44),cedar=C(0x16885d);

    // Twin stars take the form of two swimming koi. Body, pectoral
    // fins and forked tails follow different points on the same orbit.
    void Pisces(Vector3 p,Vector3 x,Vector3 f,float u,float a){
        var tilt=(Up+.41f*f).normalized;
        var normal=Vector3.Cross(x,tilt);
        float v=Rise(u),radius=.44f+v*.91f;
        var center=p+f*(1.42f*v);
        for(int j=-1;j<=1;j+=2){
            float b=(j==1?0:PI)+v*3.82f;
            var d=Polar(x,tilt,b);
            var travel=Polar(x,tilt,b+PI*.5f);
            var head=center+d*radius;
            var baseAt=head-travel*.31f;
            var finColor=j==1?sun:blue;
            var tint=j==1?honey:ice;
            Pearl(baseAt,d*.193f,travel*.41f,normal*.175f,finColor,tint,a,9,6,Finish.Skin);
            var tail=baseAt-travel*.37f;
            float wag=.23f*Sin(14*u+j);
            for(int k=-1;k<=1;k+=2){
                var ray=d*k;
                var axis=(-travel*.68f+ray*.26f+d*wag);
                Fold(tail,axis,ray*.167f,d*(.19f-wag),finColor,white,a,j+k);
                Fold(baseAt+ray*.106f,-travel*.33f+ray*.21f,d*.098f,normal*.064f,finColor,tint,a,k);
                var eyeSpot=baseAt+travel*.19f+normal*(k*.147f)+d*.051f;
                Jewel(eyeSpot-travel*.052f,eyeSpot+travel*.075f,.05f,indigo,honey,a,k,.4f);
            }
            for(int k=1;k<=3;k++){
                var q=baseAt+normal*.103f+d*(.036f*Sin(9*u+k))+travel*(.31f-.159f*k);
                Pearl(q,d*.089f,travel*.076f,normal*.069f,tint,white,.84f*a,5,3);
            }
        }
    }

    void Zephyr(Vector3 p,float u,float a){
        float v=Rise(u);
        for(int j=0;j<3;j++){
            const int n=38;
            float b=j*Circle/3+u*5.9f;
            Vector3 floor=default,crest=default;
            for(int i=0;i<=n;i++){
                float t=i/(float)n;
                float q=b+t*4.29f;
                var ray=Rad(q);
                var root=p+ray*(.41f+v*(.88f+.57f*t))+Up*(1.77f*t-.65f+.24f*Sin(q*2));
                float width=Sin(PI*t)*(.82f+.34f*Sin(q+2*u));
                var tip=root+ray*(width*.67f)+Up*width;
                if(i>0)Face(floor,root,tip,crest,lagoon,floe,a*Lerp(.18f,.83f,InverseLerp(-.42f,.82f,Vector3.Dot(ray,Plane(p-eye)))),Finish.Wind,u,j,(i-1f)/n,t);
                floor=root;crest=tip;
                if(i%6!=1)continue;
                var leaf=tip+ray*(.11f+.28f*Noise(j+i));
                var edge=Rad(q+PI*.5f);
                Fold(leaf,(edge+Up*.68f)*.53f,Up*.14f+ray*.06f,ray*.12f,cedar,j%2==0?sprout:mint,a,j,Finish.Silk,4);
            }
        }
    }

    // Five pairs of overlapping lobes with an actual notch at the end,
    // a separate whorl and golden anthers.
    void Sakura(Vector3 p,Vector3 x,Vector3 y,float r,float phase,float a){
        var z=Vector3.Cross(x,y);
        for(int j=0;j<5;j++){
            float b=j*Circle/5+phase;
            var d=Polar(x,y,b);
            var side=Polar(x,y,b+PI*.5f);
            var end=d*r-z*(.47f*r);
            for(int k=-1;k<=1;k+=2){
                float shift=.19f*k;
                Fold(p,end+side*(shift*r),side*(r*.292f),z*(.23f*r)+side*(shift*r*.22f),
                    peony,sakura,a,b+k,Finish.Silk,8,.29f,.31f);
            }
            for(int k=-1;k<=1;k++){
                var tip=p+(d*.38f+side*(k*.114f)-z*(.29f+.03f*k))*r;
                Jewel(p,tip,.017f*r,peony,goldLeaf,a,b,.37f,4);
                Jewel(tip-z*.057f*r,tip+z*.074f*r,.044f*r,goldLeaf,white,a,b,.45f,4);
            }
        }
        Pearl(p-z*(r*.16f),x*(.176f*r),y*(.174f*r),z*(.215f*r),sun,pollen,a);
    }
    void SpringRain(Vector3 p,Vector3 x,Vector3 f,float u,float a){
        float v=Rise(u);
        Sakura(p+f*.94f+Up*.57f,x,Up,1.11f*(.17f+v),.32f+u*.57f,a);
        for(int j=0;j<27;j++){
            float t=Clamp01(u*1.36f-.35f*Noise(j+2));
            float b=j*2.4f+t;
            var ray=Rad(b);
            var petal=p+ray*(.25f+Rise(t)*(1.4f+Noise(j)))+Up*(1.13f+t*(1.42f+Noise(j+5)-3*t))+f*u;
            float spin=6*t+j;
            var across=Rad(b+PI*.5f);
            Fold(petal,Polar(ray,Up,spin)*.39f,across*.118f,Polar(ray,Up,spin+.8f)*.075f,
                peony,blush,Envelope(t),b,Finish.Silk,4,.21f,.53f);
        }
    }
    void DewGarden(Vector3 p,float u,float a){
        float v=Rise(u);
        Cloud(p+Up*.041f,East*1.97f,North*1.97f,jade,mint,.8f*a,u,8,Finish.Wash);
        for(int j=0;j<11;j++){
            float b=Circle*j/11;
            var leaf=Rad(b);
            var edge=Rad(b+PI*.5f);
            var foot=p+leaf*.34f;
            var span=leaf*(.53f+v*.76f)+Up*(.12f+v*(.53f+.76f*Noise(j)));
            Fold(foot,span,edge*(.29f*v),Up*(.41f*v)-leaf*.16f,cedar,sprout,a,b,Finish.Silk,8);
            var drop=foot+span+Up*(.2f+.48f*u);
            float r=.079f+Noise(3+j)*.111f;
            Pearl(drop,East*r,Up*(r*1.25f),North*r,sea,floe,a,7,5);
        }
        var mid=p+Up*(1.18f+v*.91f);
        Pearl(mid,East*.34f,Up*.43f,North*.34f,blue,mint,a,12,8);
        Jewel(mid,mid+Up*.68f,.226f,sea,floe,a,0,.34f,9,Finish.Dew);
    }
    void Unfurl(Vector3 root,float u,float r,float a,bool full,Color rim){
        float rise=Rise(Clamp01(u*1.42f));
        if(full)Cloud(root,East*(r*1.41f),North*(r*1.41f),sun,rim,.73f*a,u,11,Finish.Wash);
        for(int j=0;j<3;j++){
            float bloom=Rise(Clamp01((u-.072f*j)*2.36f));
            int n=12-2*j;
            for(int i=0;i<n;i++){
                float b=i*Circle/n+u*.54f+j*.41f;
                var d=Rad(b);var side=Rad(b+PI*.5f);
                var foot=root+d*(r*(.13f-.03f*j));
                float reach=r*(1.07f-.19f*j);
                float far=full?InverseLerp(-.82f,.59f,Vector3.Dot(d,Plane(root-eye))):1;
                var tip=d*(reach*(.28f+.72f*bloom))+Up*(r*(.87f-bloom*(.65f-.18f*j))*(.49f+.51f*far));
                var bend=-Up*(r*.17f)+d*(r*.08f);
                var half=side*(reach*(.21f+.14f*bloom));
                var from=full?Color.Lerp(C(0xf4401d),peony,j*.25f):Color.Lerp(indigo,plum,j*.4f);
                Fold(foot,tip,half,bend,from,Color.Lerp(rim,white,full?.09f:.21f),a*(full?.38f+.48f*far:.91f),b,Finish.Silk,9,.39f);
            }
        }
        Pearl(root+Up*(r*.21f),East*(r*.246f),Up*(r*.35f),North*(r*.246f),goldLeaf,pollen,a);
        for(int i=0;i<9;i++){
            float b=Circle*i/9+u;
            var stem=root+Rad(b)*(.27f*r);
            var ray=Rad(b)*(.43f*r);
            var tip=stem+Up*(r*(.41f+rise*(.61f+Noise(i)*.48f)))+ray;
            Jewel(tip-Up*(r*.123f),tip+Up*(r*.16f),r*.061f,goldLeaf,pollen,a,b,.49f,5);
            if(Room(3))Flash(tip,.143f*r,rim,a,b);
        }
    }
}
