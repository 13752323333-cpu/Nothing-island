using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using static EchoPassage;

// The surface forest, waterline and mineral colour repeat underground.
// These details grow from rock lips and wet ledges, clear of the lamp routes.
internal sealed partial class EchoGrotto {
    Color ShoreTint=>C(plan.Bank switch {
        0=>0x86efc7,1=>0xffd477,2=>0x61dfaa,3=>0xff9eba,
        4=>0xff9866,5=>0xb0b4ff,_=>0x79e8fb
    });

    // A small shelf carries the falling water back to the side of the cavern.
    void SpringLip(ForestMesh m,int side,float z){
        float h=plan.Height(z);
        var rim=BankPoint(z,side*.72f)+Y*(h*.51f);
        var high=BankPoint(z,side*.93f)+Y*(h*.54f);
        var lip=rim-X*(side*.7f);
        m.Tube(high,lip,2.25f,1.12f,shale,8,0,false);
        m.Crown(lip+Y*.59f,new Vector3(1.42f,.64f,2.1f),leaf,8,3);
        var mouth=lip-X*(side*.93f)+Y*.93f;
        var splash=mouth;splash.y=plan.Rise(z)-.29f;
        var width=new Vector3(.36f,0,side*1.39f);
        var edge=mouth-splash;
        haze.EchoVeil(splash-width,splash+width,edge,light,3);
        haze.EchoVeil(splash-X*.9f,splash+X*.9f,edge,light,3);
        haze.EchoHalo(splash+Y*.58f,light,4.2f);
        for(int i=0;i<6;i++){
            var p=splash+width*m.Range(-1,1);
            m.Oval(p,new Vector3(.65f,.12f,.51f),light,4,6,3);
            haze.EchoHalo(p+Y*m.Range(.3f,1.43f),light,.155f,1);
        }
    }

    void ShoreDetails(){
        var m=new ForestMesh(plan.seed+439,Detail.Distant);
        var tint=ShoreTint;
        void Tip(Vector3 q,float r,Color c){
            m.Oval(q,new Vector3(r,.136f+r,r),c,4,6,3);
            haze.EchoHalo(q,c,r*7);
        }
        void Blade(Vector3 root,Vector3 tip,Vector3 rib,float width,Color c){
            var mid=Vector3.Lerp(root,tip,.49f);
            var center=mid+Y*(width*.42f);
            var border=rib*width;
            m.Facet(root,center,mid-border,c*.76f,3);
            m.Facet(mid-border,center,tip,c,3);
            m.Facet(tip,center,mid+border,c*.91f,3);
            m.Facet(mid+border,center,root,c*.62f,3);
        }
        for(int hall=0;hall<=Chambers;hall++)for(int s=-1;s<=1;s+=2){
            float z=Depth(hall);
            var inward=-s*X;
            for(int k=0;k<4;k++){
                float u=z-11.7f+6.2f*k;
                var anchor=BankPoint(u,.74f*s);
                float size=m.Range(1.56f,2.51f);
                if(plan.Bank==0){
                    // Fog fir. Curved fern fronds tipped in luminous drops.
                    for(int j=0;j<5;j++){
                        var outwards=Rad(u+j*2.4f);
                        float len=size*m.Range(.59f,1.22f);
                        Vector3 Stem(float a)=>anchor+outwards*(a*a*len)+Y*(len*a*(2.52f-1.68f*a));
                        for(int i=0;i<7;i++){
                            float f=i/7f;
                            var p=Stem(f);var b=Stem(f+1f/7);
                            m.Tube(p,b,.052f,.039f,leaf,4,3,false);
                            if(i<2)continue;
                            for(int n=-1;n<=1;n+=2){
                                var ray=Vector3.Cross(outwards,Y)*n;
                                var tip=p+(.64f*ray+.48f*outwards+Y*.26f)*len*(1.1f-f);
                                Blade(p,tip,outwards,.12f*len*(1.4f-f),Color.Lerp(leaf,tint,.62f*f));
                            }
                        }
                        if(j%2==0)Tip(Stem(1)-Y*.078f,.091f,light);
                    }
                }else if(plan.Bank==1 || plan.Bank==4){
                    // Birch shale and redwood amber. Cross-sections of the
                    // same seam, swept in different directions by the spring.
                    for(int j=0;j<5;j++){
                        var dir=Z*(.21f*(j-2))+inward*(plan.Bank==1?.41f:.04f);
                        var start=anchor+Z*((j-2)*.69f);
                        float rise=size*m.Range(.81f,2.21f);
                        float w=m.Range(.55f,.95f);
                        var crown=start+(Y+dir)*rise;
                        m.Tube(start,crown,w,w*.8f,Color.Lerp(shale,tint,.17f),6,0,false);
                        m.Tube(crown,crown+Y*.08f,w*.83f,w*.79f,tint,6,4,false);
                        m.Tube(crown+Y*.08f,crown+Y*.34f,w*.79f,w*.68f,Color.Lerp(shale,tint,.47f),6,3,false);
                        haze.EchoHalo(crown+inward*w,tint,w*2.43f);
                    }
                }else if(plan.Bank==2){
                    // Banyan. Undercut roots anchored in the stream.
                    var top=BankPoint(u,s*.57f)+Y*plan.Height(u);
                    for(int j=0;j<4;j++){
                        Vector3 Root(float f){
                            float arc=Sin(PI*f);
                            return Vector3.Lerp(top,anchor+Z*(j-1.5f),f)+
                                inward*(arc*(size*.76f+1.1f*Sin(j+6*f)))+Z*(arc*Cos(j+9*f));
                        }
                        for(int i=0;i<15;i++){
                            var a=Root(i/15f);var b=Root((i+1)/15f);
                            float r=.36f-.018f*i;
                            m.Tube(a,b,r,r*.95f,C(0x63584c),6,3,false);
                            if(i%2==0){
                                Blade(b,b+inward*.76f-Y*.81f,Z,.24f,leaf*1.4f);
                                if(i%6==0)Tip(b+inward*.63f-Y*.69f,.108f,light);
                            }
                        }
                    }
                }else if(plan.Bank==3){
                    // Clusters of five-petalled pink spar on limestone.
                    for(int j=0;j<5;j++){
                        float angle=u+j*2.4f;
                        var stem=anchor+Y*m.Range(.35f,1.64f);
                        var p=stem+(Rad(angle)+Y)*size*.76f;
                        m.Tube(anchor,stem,.26f,.14f,shale,6,0,false);
                        m.Tube(stem,p,.14f,.09f,leaf,5,3,false);
                        for(int n=0;n<5;n++){
                            var spoke=Rad(angle+n*1.25664f);
                            Blade(p,p+(spoke+Y*.48f)*size*.47f,Vector3.Cross(spoke,Y),.32f*size*.5f,
                                Color.Lerp(tint,C(0xffdfbe),m.Range(0,.39f)));
                        }
                        Tip(p+Y*.17f,.156f,tint);
                    }
                }else if(plan.Bank==5){
                    // Moon shells embedded in the dry seabed.
                    var radius=size*.89f;
                    var c=anchor+Y*radius;
                    m.Oval(c,new Vector3(.41f,1,1)*radius,C(0x616687),3,12,6);
                    Vector3 Whorl(float f){
                        float a=f*PI*4.13f;
                        return c+radius*(inward*(.46f-.22f*f*f)+
                            (Z*Cos(a)+Y*Sin(a))*(.029f+.895f*f));
                    }
                    for(int j=0;j<42;j++){
                        float f=j/42f;
                        var p=Whorl(f);var b=Whorl(f+1f/42);
                        float r=.022f+f*.079f;
                        m.Tube(p,b,r,r,tint,5,4,false);
                        if(j>21 && j%2==0)
                            m.Tube(p,Whorl(f-.24f),r*.49f,r*.41f,shale,4,3,false);
                    }
                    Tip(Whorl(0),.164f,light);
                }else{
                    // Tidal fans with pale pearls on the new growth.
                    for(int j=-3;j<=3;j++){
                        var a=anchor;
                        for(int i=0;i<5;i++){
                            var dir=(Y*Cos(.34f*j)+Z*Sin(.34f*j)+inward*.37f);
                            var b=a+dir*size*.39f;
                            float rad=.17f-.024f*i;
                            m.Tube(a,b,rad,rad*.89f,tint,5,3,false);
                            if(i>1){
                                var tip=b+Vector3.Cross(dir,X)*.29f+Y*.4f;
                                m.Tube(b,tip,rad*.7f,rad*.48f,light,5,4,false);
                                if(j%2==0)Tip(tip,.087f,C(0xffefd3));
                            }
                            a=b;
                        }
                    }
                }
            }
        }
        Fringe(Place("岩岸与泉生群落",m));
    }
}
