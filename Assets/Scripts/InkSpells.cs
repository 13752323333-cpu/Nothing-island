using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using static InkSigns;
using Mark=WispCanvas.Ink;
using Echo=InkEchoes.Echo;

internal sealed partial class InkPainter {
    void First(Echo e){
        float u=e.Phase,v=Rise(u),a=Envelope(u);
        var f=Plane(e.axis);var side=Across(f);
        var at=e.at+f*.39f;
        switch(e.sign){
            case Stars:
                // Two differently coloured lights coil apart and return.
                for(int j=-1;j<=1;j+=2){
                    float b=(j==1?0:PI)+v*3.82f;
                    var x=side;var y=(Up+.41f*f).normalized;
                    var c=j==1?honey:sea;
                    var origin=at+f*(1.42f*v);
                    float radius=.44f+v*.91f;
                    Sweep(origin,x,y,radius*.58f,b-3.38f,3.38f,.119f,j==1?sun:indigo,c,a,radius*.42f,0,30);
                    var head=origin+Polar(x,y,b)*radius;
                    Flash(head,.41f,c,.7f*a,b);
                    var d=Polar(x,y,b+PI*.5f);
                    for(int k=0;k<3;k++)Petal(head,-d*(.56f+k*.06f),Polar(x,y,b)*((k-1)*.18f),
                        f*.098f+Polar(x,y,b)*.064f,white,c,a,b,6);
                    for(int k=0;k<9;k++){
                        float q=b-k*.37f;
                        Stamp(origin+Polar(x,y,q)*(radius*(1-k*.047f)),.086f,c,a,Mark.Star,q);
                    }
                }
                break;
            case Return:
                Rainfall(at-Up*.8f,u,mint,Mark.Feather,29,.22f,2.21f,3.8f,4.46f);
                break;
            case Frost:
                Rainfall(at-Up*.48f,u,ice,Mark.Spark,37,.103f,3.02f,2.94f);
                break;
            case Rain:
                for(int i=-1;i<=1;i+=2)
                    Flash(at+f*(.88f+.31f*v)+side*(i*(.63f+.73f*v))+Up*(.77f+i*.34f+u*.26f),.27f,honey,.7f*a);
                Rainfall(at+Up*1.39f,u,pink,Mark.Petal,34,.123f,2.78f,-2.12f,2.18f);
                break;
            case Dew:
                Rainfall(at-Up*.84f,u,mint,Mark.Bubble,24,.12f,1.55f,3.46f,2.7f);
                break;
            case Lotus:
                Rainfall(at,u,blush,Mark.Petal,24,.127f,1.57f,2.49f,1.56f);
                for(int k=0;k<8;k++){
                    float b=Circle*k/8+u*2.72f;
                    Sweep(at,East,North,1.36f,b,1.83f,.056f,violet,blush,a,-1.24f,1.15f,15);
                }
                break;
            case InkManual.Bloom:
                // Leave the reticle clear while the flower opens below the hands.
                var tint=e.power switch{1=>mint,2=>blush,3=>violet,_=>honey};
                var basePoint=at-Up*.86f;
                Rainfall(basePoint,u,tint,Mark.Petal,42,.21f,2.7f,4.46f,1.36f);
                for(int j=0;j<7;j++){
                    float b=j*Circle/7+u*.47f;
                    var ray=Rad(b);var baseAt=basePoint+ray*(1.21f+1.29f*v);
                    float height=2.36f+Noise(j)*2;
                    var tip=baseAt+Up*height*v+ray*.59f;
                    if(SolidRoom(24))Fold(baseAt,tip-baseAt,Across(ray)*.34f,-ray*.61f,
                        peony,tint,a*.65f,j,Finish.Silk,10);
                    Flash(tip,.33f,tint,a,b);
                }
                Cloud(basePoint,East*3.81f,North*3.81f,sun,tint,.62f*a,u,2,Finish.Wash);
                break;
        }
    }
    void Blossom(Vector3 at,Vector3 x,Vector3 y,Vector3 front,float u,float radius){
        float a=Envelope(u),r=radius*(.19f+Rise(u)*.96f);
        for(int j=0;j<5;j++){
            float b=j*Circle/5+.32f+u*.57f;
            var d=Polar(x,y,b);var side=Polar(x,y,b+PI*.5f);
            for(int k=-1;k<=1;k+=2)
                Petal(at,d*r+side*(k*.17f*r),-front*(r*.26f),side*(r*.28f),pink,blush,a*.93f,b);
            Beam(at,at+d*r*.52f,side*.065f,.041f,honey,white,a,5);
            Stamp(at+d*r*.52f,.105f,honey,a);
        }
        Flash(at,r*.53f,honey,a);
    }
    void LotusFlower(Vector3 at,float u,float scale,Color c,Color rim){
        float a=Envelope(u,.12f,.52f),bloom=Rise(Clamp01(u*1.74f));
        for(int j=0;j<16;j++){
            var inner=j%2==0;
            float b=j*Circle/16+.34f*u;
            var axis=Rad(b);
            float radius=scale*(.19f+bloom*(inner?.46f:.91f));
            var delta=axis*radius+Up*scale*(1.12f-bloom*(inner?.59f:.91f));
            var half=Rad(b+PI*.5f)*radius*(inner?.39f:.32f);
            var bend=-Up*(.23f*scale);
            Petal(at,delta,bend,half,c,rim,.68f*a,b,8);
            Beam(at,at+delta,bend,.032f*scale,c,white,a,8);
            if(inner)Flash(at+delta,.18f*scale,c,a,b);
        }
        Rainfall(at,u,c,Mark.Petal,22,.091f*scale,1.24f*scale,1.88f*scale,1.27f);
    }
    void Cold(Vector3 at,float remaining,float size){
        float a=Clamp01(remaining*4);
        Stamp(at,size*1.41f,ice,a*.84f,Mark.Scroll,time*.41f);
        for(int k=0;k<6;k++){
            float b=k*PI/3+time*.41f;
            var p=at+Polar(right,up,b)*size;
            Stamp(p,size*.21f,ice,a,Mark.Spark,b-PI*.5f);
        }
    }
    void Inscription(Echo e){
        float u=e.Phase,a=Envelope(u);
        var c=Pigment(e.sign);
        var origin=e.at-Up*.68f;
        for(int i=0;i<7;i++){
            float b=Circle*i/7+u*2.48f;
            var mark=origin+Rad(b)*(.79f+.86f*u)+Up*(1.96f*u+.21f*Sin(3*b));
            Stamp(mark,.21f,c,a,Mark.Scroll,b);Flash(mark,.25f,honey,a,b);
        }
        Ring(origin,East,North,.27f+1.24f*Rise(u),.054f,c,a);
        Rainfall(origin,u,c,Mark.Petal,19,.14f,1.6f,2.64f,1.9f);
    }
    void Depart(Echo e){
        float u=e.Phase,a=Envelope(u,.09f,.47f);
        var tint=e.sign>0 && e.sign<=7?C(InkMood.Hue[e.sign-1]):honey;
        for(int j=0;j<7;j++){
            float b=Circle*j/7+u*2;
            float height=u*(2.1f+1.14f*Noise(j));
            var point=e.at+Rad(b)*(.19f+1.15f*Rise(u))+Up*height;
            Beam(e.at+Rad(b-.74f)*.46f+Up*height*.46f,point,Rad(b-1)*.42f,.067f,
                Color.Lerp(indigo,tint,u*2),white,a,13);
            Stamp(point,.261f,Color.Lerp(tint,white,u),a,Mark.Moth,b*.3f);
        }
        Rainfall(e.at,u,white,Mark.Feather,24,.22f,2.19f,3.27f,1.74f);
        if(e.power==2)Blossom(e.at+Up*.46f,right,up,camera.forward,u,1.41f);
    }
}
