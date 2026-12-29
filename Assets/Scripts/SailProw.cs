using UnityEngine;
using static ForestMesh;
using static IslandPigments;
using static UnityEngine.Mathf;

internal sealed partial class SailBarge {
    // Each of the six envelopes has a smaller carving a visitor can see
    // when approaching level with the deck. All branches grow from a keel
    // timber beyond the last open bay of the side rails.
    void Prow(){
        var root=V(0,Raise(11)+1.015f,11.56f);
        var neck=root+V(0,.287f,.116f);
        m.Tube(root-Y*.37f,neck,.28f,.398f,deep,rich?12:6,Lacquer,true);
        Rod(neck,neck+Y*.067f,.437f,Gilt);
        for(int s=-1;s<=1;s+=2){
            var foot=Side(s,8.94f,.354f);
            var tip=neck+V(1.271f*s,-.23f,-.818f);
            m.StemArc(foot,root+V(s*.42f,-.64f,.845f),tip,.174f,.051f,deep,rich?9:5,Lacquer,false);
            if(!rich)continue;
            m.Quill(foot,tip,V(.229f*s,-.036f,.121f),V(.316f*s,-.18f,.637f),bright,Lacquer);
            m.Quill(foot,tip+V(s*.21f,-.67f,.21f),V(.118f*s,-.071f,.238f),
                V(.207f*s,-.069f,.56f),Gilt,Metal);
            var curl=tip+V(s*.021f,-.106f,-.068f);
            m.Hoop(curl,Y,Z,.164f,.042f,Gilt,Metal,16);
            m.Oval(curl,V(.116f,.12f,.124f),linen,Filament,7,6);
        }
        switch(kind){
            case 0:{
                var waist=neck+Y*.814f;
                m.Oval(neck+Y*.424f,V(.559f,.526f,.549f),bright,Lacquer,rich?17:8,rich?11:5,true);
                m.Oval(waist+V(.061f,.261f,0),V(.408f,.406f,.381f),bright,Lacquer,rich?15:8,rich?9:5,true);
                m.Hoop(waist,X,Z,.381f,.074f,Braid,Cord,rich?24:9);
                var top=waist+Y*.573f;
                Chain(t=>top+V(.291f*t+.176f*Sin(5*t),.512f*t,.041f),rich?10:4,.069f,Gilt,Metal);
                m.Quill(top+Y*.209f,top+V(-.78f,-.218f,.239f),Y*.182f,Z*.21f,deep,Lacquer);
                if(rich){
                    for(int j=0;j<9;j++){
                        var d=Rad(j*Tau/9);
                        Chain(t=>neck+Y*(.426f-.464f*Cos(t*PI))+d*(.568f*Sin(t*PI)),11,.013f,Gilt,Metal);
                    }
                    Tassel(waist+X*.349f,.871f);
                }
                break;
            }
            case 1:{
                Rod(neck,neck+Y*1.6f,.108f,deep,Lacquer,true);
                for(int s=-1;s<=1;s+=2){
                    var top=neck+V(s*.631f,1.467f+s*.151f,0);
                    m.StemArc(neck+Y*1.297f,top-X*s*.125f-Y*.13f,top+X*s*.361f+Y*.248f,
                        .083f,.061f,Gilt,7,Metal,true);
                    Rod(top,top-Y*.326f,.033f,Gilt);
                    Lamp(top-Y*.739f,.52f);
                    m.Tube(top-Y*1.183f,top-Y*1.621f,.047f,.146f,bright,7,Cord,false);
                }
                m.Oval(neck+Y*1.693f,V(.173f,.229f,.173f),Gilt,Metal,8,5);
                break;
            }
            case 2:{
                var pin=neck+Y*.084f;
                Vector3 End(int i){
                    float a=(i/14f-.5f)*2.263f;
                    return pin+V(1.68f*Sin(a),1.68f*Cos(a),i%2==0?.18f:-.091f);
                }
                for(int j=0;j<14;j++){
                    var a=End(j);var b=End(j+1);
                    var c=Vector3.Lerp(pin,a,.493f);var d=Vector3.Lerp(pin,b,.493f);
                    m.SailPanel(c,a,b,d,j%2==0?bright:linen,Lacquer);
                    Rod(pin,a,.028f,Gilt);
                    if(!rich)continue;
                    Rod(a,b,.031f,Gilt);
                    var f=(a+b)*.5f;
                    m.Quill(f,Z*.015f+Vector3.Lerp(pin,f,.63f),(b-a)*.42f,Z*.037f,deep,Lacquer);
                }
                Rod(pin,End(14),.036f,Gilt);
                Rod(pin-Z*.115f,pin+Z*.136f,.174f,Brass);
                break;
            }
            case 3:{
                var body=neck+V(0,.609f,-.04f);
                m.Oval(body,V(.535f,.531f,.728f),linen,Lacquer,rich?16:8,rich?11:5,true);
                m.Oval(body+Y*.289f,V(.467f,.318f,.646f),bright,Lacquer,rich?12:6,rich?9:5);
                var jaw=body+V(0,-.016f,.698f);
                m.Hoop(jaw,X,Y,.145f,.047f,Gilt,Metal,rich?18:9);
                Rod(jaw-Z*.021f,jaw+Z*.007f,.144f,deep);
                var back=body+V(0,.761f,-.868f);
                m.StemArc(body,body-Z*.882f,back,.43f,.157f,bright,9,Lacquer,true);
                for(int s=-1;s<=1;s+=2){
                    var eye=body+V(s*.371f,.122f,.47f);
                    m.Oval(eye,V(.142f,.16f,.143f),deep,Lacquer,10,7);
                    m.Oval(eye+V(s*.092f,.064f,.078f),Vector3.one*.052f,Paper,Filament,6,5);
                    m.Quill(back-Y*.106f,back+V(s*.586f,.624f,-.193f),X*.29f,Z*.213f,bright,Lacquer);
                    m.Quill(body+X*s*.294f,body+V(s*1.138f,.349f,-.643f),Y*.253f,Z*.247f,Gilt,Metal);
                    if(rich)Chain(t=>jaw+X*s*(.107f+.619f*t)-Y*(.113f+.259f*Sin(PI*t))+Z*.072f*t,12,.026f,Gilt,Metal);
                }
                break;
            }
            case 4:{
                var bulb=neck+Y*.539f;
                m.Oval(bulb,V(.462f,.521f,.462f),linen,Filament,rich?16:8,rich?10:5,true);
                for(int j=0;j<14;j++){
                    float a=j*Tau/14;
                    var d=Rad(a);var side=Vector3.Cross(d,Y);
                    bool inner=j%2==0;
                    Vector3 At(float u,float v){
                        float t=(u-.5f)*2;
                        float bend=Sin(v*PI);
                        return neck+d*((inner?.436f:.961f)*v+(.413f-.139f*t*t)*bend)
                            +Y*((inner?1.364f:.774f)*v+.124f*t*t*bend)
                            +side*((.046f+.364f*bend)*t);
                    }
                    m.Web(Lotus,rich?7:3,rich?9:4,At,(u,v)=>Color.Lerp(inner?deep:bright,inner?bright:linen,v));
                    if(rich)Chain(t=>At(.5f,t),9,.014f,Gilt,Metal);
                }
                break;
            }
            default:{
                var q=neck+Y*.983f;
                var upper=q+Y*.717f;
                var lower=neck-Y*.02f;
                for(int s=-1;s<=1;s+=2){
                    var e=q+X*s*1.291f;
                    var hinge=q+Z*.296f;
                    m.SailPanel(hinge,upper,e,lower,s==1?bright:linen,Lacquer);
                    m.Quill(hinge+Z*.007f,e+Z*.008f,Y*.161f,Z*.114f,s==1?deep:bright,Lacquer);
                    Rod(hinge,upper,.029f,Gilt);Rod(hinge,lower,.029f,Gilt);
                    Rod(e,upper,.035f,Gilt);Rod(e,lower,.043f,Gilt);
                    Rod(e,hinge,.029f,Brass);
                    if(rich)Tassel(e,1.131f);
                }
                m.Oval(q+Z*.308f,V(.17f,.161f,.107f),linen,Filament,8,6);
                break;
            }
        }
    }
}
