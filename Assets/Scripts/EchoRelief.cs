using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// Hand-carved relief shared by a mountain mouth, its gate and its spring.
// X and Y are the local half extents. Z points out of the stone.
internal readonly struct EchoRelief {
    readonly ForestMesh m;
    readonly Vector3 center,x,y,z;
    readonly EchoMinerals dye;
    readonly bool glass;
    readonly int foliage,pearl,metal;

    internal EchoRelief(ForestMesh mesh,int id,Vector3 center,Vector3 x,Vector3 y,Vector3 face,bool outside=false){
        m=mesh;
        this.center=center;this.x=x;this.y=y;
        z=face.normalized*Min(x.magnitude,y.magnitude);
        dye=EchoMinerals.In(id);
        glass=(id&1)==1;
        foliage=outside?6:3;
        pearl=8;
        metal=outside?1:6;
        switch(id/2){
            case 0:Fiddlehead();break;
            case 1:Birch();break;
            case 2:RainTree();break;
            case 3:WildCherry();break;
            case 4:FireCone();break;
            case 5:Ammonite();break;
            default:FanCoral();break;
        }
    }
    Vector3 P(float u,float v,float d=0)=>center+x*u+y*v+z*d;
    void Line(Vector3 a,Vector3 b,float start,float end,Color c,int kind){
        m.Tube(a,b,start*z.magnitude,end*z.magnitude,c,4,kind,false);
    }
    void Cut(Vector3 a,Vector3 b,Vector3 width,Color c,float fold=.1f){
        if(glass){
            var shoulder=Vector3.Lerp(a,b,.72f);
            var ridge=shoulder+z*fold;
            m.Quad(a-width*.41f,shoulder-width,ridge,a,c*.72f,4);
            m.Quad(a,ridge,shoulder+width,a+width*.41f,c*.94f,4);
            m.Facet(shoulder-width,b,ridge,dye.bloom,pearl);
            m.Facet(shoulder+width,ridge,b,Color.Lerp(c,Color.white,.64f),pearl);
        }else m.Quill(a,b,width,z*fold,c,foliage);
    }
    void Seed(Vector3 p,float r){
        Cut(p-y*r*1.6f,p+y*r*1.6f,x*r,dye.bloom,r);
        Line(p-y*r*1.4f,p+z*r,.013f,.024f,dye.ember,pearl);
    }
    Color Tone(float t)=>Color.Lerp(dye.moss,dye.bloom,t);
    void Fiddlehead(){
        var q=P(-.36f,-1);
        for(int i=0;i<21;i++){
            float u=i/20f;
            float a=u*PI*2.3f,r=.76f-.66f*u;
            var d=x*Sin(a)-y*Cos(a);
            var b=P(.05f,.22f,u*.12f)+d*r;
            Line(q,b,.063f-.044f*u,.061f-.044f*u,Tone(u),foliage);
            if(i>0 && i<17 && i%2==1){
                var turn=(x*Cos(a)+y*Sin(a));
                Cut(b,b+(d+turn*.37f)*(.42f-.2f*u),turn*(.129f-.06f*u),Tone(.23f+u));
            }
            q=b;
        }
        Seed(q+z*.08f,.123f);
        Cut(P(-.36f,-.96f),P(-1,.04f),x*.17f+y*.096f,Tone(.28f));
    }
    void Birch(){
        for(int s=-1;s<=1;s+=2){
            for(int i=0;i<4;i++){
                var stem=P(0,-.94f,.064f);
                var edge=P(s*(.13f+i*.26f),.93f-.095f*i*i,.03f*i);
                var v=(x*(1-i*.11f)-s*y*(i*.23f))*.206f;
                Cut(stem,edge,v,Tone(1-i*.17f),.13f);
                Line(stem,edge+z*.044f,.028f,.008f,dye.ember,metal);
            }
            Line(P(0,-.84f),P(s*.86f,-.41f),.051f,.009f,Tone(.59f),foliage);
        }
        Seed(P(0,-.51f,.164f),.14f);
    }
    void RainTree(){
        for(int s=-1;s<=1;s+=2){
            var q=P(s*.39f,-1);
            for(int j=1;j<=8;j++){
                float u=j*.125f;
                var b=P(s*(.14f+.26f*Cos(2*PI*u)),u*1.66f-1,.06f*Sin(2*PI*u)*s);
                Line(q,b,.079f,.066f,dye.moss,foliage);
                q=b;
            }
            for(int i=0;i<4;i++){
                var branch=P(s*(.16f+.275f*i),.69f-.046f*i*i,.08f);
                var hanging=branch-y*(.26f+.44f*Abs(Sin(i*2.39f+s)));
                Cut(q-y*.23f,branch+y*.17f,y*.15f,Tone(.47f+.15f*i));
                Line(branch,hanging,.016f,.011f,Tone(.76f),metal);
                Seed(hanging,.067f);
            }
        }
        Cut(P(-.18f,.41f),P(0,1.06f),x*.28f,Tone(.9f));
    }
    void WildCherry(){
        for(int i=0;i<5;i++){
            float a=i*1.2566371f;
            var r=x*Sin(a)+y*Cos(a);var t=x*Cos(a)-y*Sin(a);
            for(int s=-1;s<=1;s+=2){
                var end=center+r*.94f+t*(s*.2f);
                Cut(center,end,t*.31f-r*(s*.07f),Tone(s<0?.54f:.88f),.21f);
                Line(center+z*.17f,center+r*.46f+t*(s*.11f)+z*.22f,.026f,.008f,dye.ember,pearl);
            }
        }
        Seed(center+z*.25f,.13f);
    }
    void FireCone(){
        for(int layer=0;layer<4;layer++){
            var root=P(0,-.94f+.37f*layer,.11f*layer);
            float spread=layer==3?.58f:1;
            for(int i=-2;i<=2;i++){
                float t=i*.37f;
                var point=root+(x*(t*spread)+y*(.82f-t*t*.56f));
                Cut(root,point,(x*.19f-y*(.27f*t))*spread,Tone(.32f+.2f*layer),.13f);
                Line(root+z*.075f,point+z*.04f,.043f,.007f,dye.ember,metal);
            }
        }
    }
    Vector3 Shell(float u){
        float a=u*PI*3.67f+.21f;
        return center+(x*Cos(a)+y*Sin(a))*(.062f+.97f*u*u)+z*.27f*(1-u);
    }
    void Ammonite(){
        for(int j=0;j<42;j++){
            float u=j/42f;
            var a=Shell(u);var b=Shell(u+1/42f);
            Line(a,b,.033f+u*.057f,.036f+u*.057f,Tone(u),pearl);
            if(j<19)continue;
            var c=Shell(u-.51f);var d=Shell(u+1/42f-.51f);
            m.Quad(a,b,d,c,Tone(j%2==0?.31f:.07f),foliage);
            if(j%2==0)Line(a,c,.03f,.009f,dye.ember,metal);
        }
        Seed(center+z*.36f,.122f);
    }
    void FanCoral(){
        for(int j=-3;j<=3;j++){
            float a=j*.397f;
            var d=x*Sin(a)+y*Cos(a);
            var t=x*Cos(a)-y*Sin(a);
            var start=P(0,-.9f);
            for(int i=0;i<4;i++){
                var b=start+(d+t*(i==2?-.21f:.14f))*(.454f-.058f*Abs(j));
                Line(start,b,.062f-i*.011f,.051f-i*.011f,Tone(i*.264f),foliage);
                if(i>0){
                    var end=start+t*.18f+d*.24f;
                    Cut(start,end,t*.082f,Tone(.36f+i*.2f));
                }
                start=b;
            }
            Seed(start,.084f);
        }
    }
}
