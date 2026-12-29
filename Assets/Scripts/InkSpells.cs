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
                    Flash(head,.73f,c,a,b);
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
                for(int j=0;j<4;j++){
                    float b=j*PI*.5f+v*4.37f;
                    var baseAt=at-Up*(.87f-.19f*j);
                    Sweep(baseAt,East,North,.54f+1.33f*v,b,4.97f,.13f,sea,mint,a,.58f,1.55f,36);
                    Sweep(baseAt,East,North,.59f+1.33f*v,b,4.84f,.042f,mint,white,a,.66f,1.68f,36);
                    Stamp(baseAt+Rad(b+4.84f)*(1.25f+1.33f*v)+Up*1.68f,.32f,mint,a,Mark.Feather,b);
                }
                Rainfall(at-Up*.8f,u,mint,Mark.Feather,29,.22f,2.21f,3.8f,4.46f);
                break;
            case Frost:
                at-=Up*.7f;
                Ring(at,East,North,.42f+3.43f*v,.069f,ice,a);
                for(int j=0;j<12;j++){
                    float b=Circle*j/12;
                    var n=Rad(b);var tangent=Rad(b+PI*.5f);
                    float radius=.44f+v*(j%2==0?2.65f:2.12f);
                    var root=at+n*radius;
                    float height=a*(j%2==0?1.34f:.72f);
                    var tip=root+Up*height+n*(.34f*v);
                    Petal(root,tip-root,n*.09f,tangent*.25f,blue,ice,a,b,5);
                    Petal(root,tip-root,n*.09f,n*.14f,blue,white,.72f*a,b,5);
                    Beam(at+n*.28f,root,Up*.07f,.054f,ice,white,a,5);
                    Stamp(tip,.26f,ice,a,Mark.Spark,b);
                }
                Rainfall(at,u,ice,Mark.Spark,32,.097f,3.02f,2.94f);
                break;
            case Rain:
                Blossom(at+f*.94f+Up*.57f,side,Up,f,u,1.02f);
                for(int i=0;i<5;i++){
                    float b=Circle*i/5+.38f+v;
                    var d=Polar(side,Up,b);
                    var end=at+d*(v*2.45f)+Up*(1.13f-u*u*1.74f)+f*(.55f+u*3.2f);
                    Beam(at,end,Up*1.08f,.08f,pink,blush,a,16);
                    Stamp(end,.234f,pink,a,Mark.Petal,b);
                }
                Rainfall(at+Up*1.39f,u,pink,Mark.Petal,42,.123f,2.78f,-2.12f,2.18f);
                break;
            case Dew:
                at-=Up*.84f;
                for(int j=0;j<3;j++){
                    float age=Clamp01(u*1.38f-.18f*j);
                    var baseAt=at+Up*(age*age*.61f);
                    Ring(baseAt,East,North,.37f+1.47f*Rise(age),.054f,j==0?ice:mint,Envelope(age));
                }
                for(int j=0;j<10;j++){
                    float b=Circle*j/10;
                    var origin=at+Rad(b)*.5f;
                    var tip=origin+Rad(b)*(.37f+v*.59f)+Up*(.16f+v*(.43f+Noise(j)));
                    Petal(origin,tip-origin,Up*(.16f*v),Rad(b+PI*.5f)*.14f,jade,mint,a,b);
                    Stamp(tip,.19f,ice,a,Mark.Drop);
                }
                Rainfall(at,u,mint,Mark.Bubble,36,.17f,1.55f,3.46f,2.7f);
                break;
            case Lotus:
                LotusFlower(at+f*.4f+Up*(.25f+u*.43f),u,.96f,indigo,blush);
                for(int k=0;k<8;k++){
                    float b=Circle*k/8+u*2.72f;
                    Sweep(at,East,North,1.36f,b,1.83f,.056f,violet,blush,a,-1.24f,1.15f,15);
                }
                break;
            case InkManual.Bloom:
                // Leave the reticle clear while the flower opens below the hands.
                var tint=e.power switch{1=>mint,2=>blush,3=>violet,_=>honey};
                var basePoint=at-Up*.86f;
                LotusFlower(basePoint,u,2.45f,tint,white);
                for(int j=0;j<7;j++){
                    float b=j*Circle/7+u*.47f;
                    var ray=Rad(b);var baseAt=basePoint+ray*(1.21f+1.29f*v);
                    float height=2.36f+Noise(j)*2;
                    var tip=baseAt+Up*height*v+ray*.59f;
                    Beam(baseAt,tip,ray*-.27f,.096f,tint,white,a*.78f,14);
                    Flash(tip,.33f,tint,a,b);
                }
                Ring(basePoint,East,North,.4f+v*4.21f,.101f,tint,a);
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
