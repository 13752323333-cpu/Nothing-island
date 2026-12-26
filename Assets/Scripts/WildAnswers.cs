using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;
using Ink=WispCanvas.Ink;
using Feature=WildAtlas.Feature;

internal sealed partial class WildPlaces {
    readonly WispCanvas wind=new WispCanvas("林野 · 驻足时",768);
    readonly Vector3[] thread=new Vector3[13];
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    const float Tau=PI*2;
    // The marks are anchored to the props, not the screen. A visitor can
    // watch a second traveller disturb a nest from across the same clearing.
    void Breathe(Scene s,float t,float d){
        if(!s.showing || d>(s.Large?55*55:27*27))return;
        float size=s.stop.size;
        var r=s.stop.rotation;
        Vector3 At(float x,float y,float z)=>s.where+r*new Vector3(x,y,z)*size;
        float seed=(s.stop.seed%113)*.37f;
        float w=s.response;
        float age=t-s.since;
        float gust=age<0?0:Sin(PI*Clamp01(age/2.21f));
        float fade=1-InverseLerp(.57f,1,d/(s.Large?55*55:27*27));
        Color sun=C(0xffcd59),dew=C(0x8ceff7),peach=C(0xff9e98);
        int model=s.model%10;
        if(s.Large){
            ShelterAir(s,t,w,fade,gust);
            return;
        }
        if(s.stop.feature==Feature.Nursery){
            var center=At(-.239f,.535f,.083f);
            float a=Repeat(t*1.347f+seed,1);
            wind.Arc(center,X,Z,size*(.09f+a*.428f),0,Tau,.021f*size,dew,fade*(1-a)*.747f,0,18);
            for(int k=0;k<6;k++){
                float u=Repeat(t*(1.62f+.043f*k)+k*.324f+seed,1);
                var q=center+(Rad(k*2.4f)*.269f*u+Y*((.163f+w*.216f)*u*4*(1-u)))*size;
                wind.Mark(q,.042f*size,dew,.927f*Sin(PI*u)*fade,Ink.Drop,Sin(k*2.4f)*(.68f-1.53f*u));
            }
        }else if(s.stop.feature==Feature.Tea){
            for(int k=0;k<8;k++){
                float u=Repeat(t*.629f+k*.368f+seed,1);
                var q=At(.505f+.282f*Sin(t*1.8f-u*5+k)*u,.719f+u*1.17f,.669f+.18f*u);
                wind.Mark(q,size*(.123f+u*.223f),C(0xffedc6),(.38f+.23f*w)*Sin(PI*u)*fade,Ink.Fog);
            }
            wind.Mark(At(0,2.092f,1.414f),.782f*size,sun,(.159f+.242f*w)*fade);
        }
        Ink form;
        Color tint;
        float y;
        int n;
        switch(s.stop.feature){
            case Feature.Dial:form=Ink.Spark;tint=sun;n=8;y=1.298f;break;
            case Feature.Pipes:form=Ink.Chord;tint=sun;n=6;y=1.49f;break;
            case Feature.Geode:form=Ink.Star;tint=dew;n=7;y=1.63f;break;
            case Feature.Conch:form=Ink.Bubble;tint=dew;n=9;y=1.133f;break;
            case Feature.MoonBloom:form=Ink.Moth;tint=peach;n=8;y=1.821f;break;
            case Feature.Apiary:form=Ink.Bee;tint=sun;n=7;y=.913f;break;
            case Feature.Tidal:form=Ink.Bubble;tint=dew;n=9;y=.628f;break;
            case Feature.StoneGate:form=Ink.Petal;tint=peach;n=14;y=3.52f;break;
            case Feature.Birdhouse:form=Ink.Feather;tint=C(0xb1ebff);n=6;y=2.81f+model*.191f;break;
            case Feature.MossLog:form=Ink.Seed;tint=C(0xe9ef97);n=11;y=.697f;break;
            case Feature.Kites:form=Ink.Leaf;tint=C(0xffd97a);n=8;y=4.63f+model*.429f;break;
            case Feature.Cairn:form=Ink.Star;tint=model==0?dew:sun;n=5;y=2.336f+.421f*model;break;
            default:return;
        }
        for(int k=0;k<n;k++){
            float a=k*2.39996f+seed;
            float u=Repeat(t*(.257f+.113f*Sin(a))+k*.38196f+seed,1);
            float life=Sin(PI*u);
            float angle=a+u*5.37f;
            float scale=.062f+.038f*Sin(a*1.437f);
            float alpha=(.39f+.52f*w)*fade;
            float radius=.43f+.911f*u;
            Vector3 q;
            if(form==Ink.Bee){
                // Bees fly from the landing board to the flowers, scatter
                // on approach, and then follow different loops home.
                float v=t*(1.34f+.37f*Cos(a))+a;
                float flight=(.5f-.5f*Cos(v))*(1+.42f*gust);
                q=At(Sin(v*1.67f+a)*1.52f*flight,
                    y+flight*(.61f+.414f*Cos(v*2.43f)+w*.494f),.721f+flight*(.614f+.28f*Cos(a)));
                angle=.416f*Cos(v*3+a);scale=.112f;
                life=1;alpha=.97f*fade;
            }else if(form==Ink.Moth){
                q=At(.73f*Cos(angle),y+.46f*Sin(angle*2)+w*u,.734f*Sin(angle));
                scale+=.109f;alpha=.26f+.68f*w;angle=Cos(angle)*.516f;
            }else if(form==Ink.Chord){
                q=At(Sin(a)*.924f,y+u*2.14f,.573f*Cos(angle));
                scale+=.116f;angle=.532f*Cos(angle);alpha=w;
            }else if(form==Ink.Feather || form==Ink.Petal){
                q=At((.428f+.842f*u)*Sin(angle),y-u*(y-.317f),.527f+.461f*Cos(angle*1.43f)+u*w);
                scale+=.053f;angle=Sin(angle+u*5);
            }else if(form==Ink.Leaf){
                q=At(1.231f-3.64f*u,y+Sin(angle)*.49f+u*w,.679f+.392f*Sin(1.37f*angle));
                scale+=.079f;
            }else{
                q=At(Cos(angle)*radius,y+u*(1.26f+w),Sin(angle)*radius*.619f);
                scale+=form==Ink.Bubble?.064f:form==Ink.Star?.107f:.016f;
                if(form==Ink.Seed)angle=.57f*Sin(angle);
            }
            wind.Mark(q,size*scale,tint,life*alpha,form,angle);
        }
    }
    void Welcome(Scene s,float t){
        float u=Clamp01((t-s.blessed)/3.1f);
        float life=Sin(PI*u);
        var hue=C(RainBell.Pigment(s.stop.island));
        var p=s.where;
        var r=s.stop.rotation;
        if(s.crowned){
            var light=p+r*Z*2.758f+Y*2.032f;
            for(int j=0;j<5;j++){
                var a=j*Tau/5+t*.381f;
                var q=light+r*X*(1.271f*Cos(a))+Y*(.41f*Sin(2*a))+r*Z*(.47f*Sin(a));
                wind.Mark(q,.164f,j%2==0?C(0xffda78):hue,.953f,Ink.Moth,.63f*Sin(a));
                wind.Mark(q,.523f,hue,.194f);
            }
        }
        if(life<=.002f)return;
        float size=s.Large?2.47f:1.23f;
        int count=s.crowned?39:14;
        for(int j=0;j<count;j++){
            float a=Tau*j/count+u*3.84f;
            float h=1.38f+u*size*1.62f+Sin(a*3+2*u)*.36f;
            var at=p+Rad(a)*(size*(1+1.23f*u))+Y*h;
            wind.Mark(at,.175f+.042f*Cos(5*a),j%3==0?C(0xffe89f):hue,life,j%3==0?Ink.Star:Ink.Moth,Sin(a)*.53f);
        }
        for(int j=0;j<3;j++)wind.Arc(p+Y*(.661f+u*size*.71f),X,Z,size*(1.07f+u),
            t*1.542f+Tau*j/3,PI*.58f,.074f,hue,life*.71f,j*.47f,16);
    }
    void ShelterAir(Scene s,float t,float w,float fade,float gust){
        int id=s.stop.island;
        var r=s.stop.rotation;
        Vector3 At(float x,float y,float z)=>s.where+r*new Vector3(x,y,z);
        var accent=C(RainBell.Pigment(id));
        var gold=C(0xffdb75);
        var ivory=C(0xfff3ce);
        var azure=C(0x83fff1);
        int n=id==2?5:14;
        for(int j=0;j<n;j++){
            float phase=j*2.39996f+id;
            float u=Repeat(t*(.211f+.053f*Sin(phase))+j*.381966f,1);
            float life=Sin(PI*u)*fade;
            float a=phase+Tau*u;
            switch(id){
                case 0:{
                    var q=At(.426f*Cos(a),1.43f+u*1.37f,-1.017f+.286f*Sin(a)+w*u);
                    wind.Mark(q,j%3==0?.143f:.066f,ivory,w*life*.843f,j%3==0?Ink.Scroll:Ink.Star,
                        Sin(a)*.628f,.74f+.26f*Sin(2*a));
                    break;
                }
                case 1:{
                    float h=.432f+u*3.357f;
                    float side=j%2==0?1:-1;
                    var q=At(side*(2.117f+u*.81f*Cos(a)),h+.731f,1.58f+.357f*Sin(a));
                    wind.Mark(q,.092f,gold,(.39f+.481f*w)*life,Ink.Seed,.523f*Sin(a));
                    break;
                }
                case 2:{
                    if(w<.01f)break;
                    float h=1.03f+j*.35f;
                    for(int k=0;k<thread.Length;k++){
                        float f=k/(thread.Length-1f);
                        thread[k]=At(3.47f*(f-.5f),h+.237f*Sin(f*8.41f+a),-.67f+w*.52f*Sin(f*PI));
                    }
                    wind.Stroke(thread,thread.Length,.038f,j%2==0?accent:azure,gold,w*.76f,j*.148f);
                    break;
                }
                case 3:{
                    float radius=1.817f+.752f*Sin(phase)+gust;
                    var q=At(radius*Cos(a),3.35f-2.467f*u,radius*Sin(a));
                    wind.Mark(q,.164f,j%3==0?ivory:C(0xff93bd),(.465f+.43f*w)*life,
                        j%4==0?Ink.Scroll:Ink.Petal,a*.542f);
                    break;
                }
                case 4:{
                    var axis=new Vector3(.57f,.276f,.929f).normalized;
                    var q=At(.286f,9.092f,.901f)+r*(axis*(1.04f+u*3.62f)+Rad(phase)*u);
                    wind.Mark(q,.162f+.127f*Cos(a),j%3==0?gold:azure,w*life,Ink.Star,phase*.14f);
                    break;
                }
                case 5:{
                    var q=At(Cos(a)*2.16f,1.72f+u*3.76f,Sin(a*.85f)*2.17f);
                    wind.Mark(q,.128f,j%3==0?gold:azure,life*(.295f+.51f*w),
                        j%3==0?Ink.Chord:Ink.Spark,Sin(a)*.476f);
                    break;
                }
                default:{
                    var q=At(1.62f*Cos(a),1.78f+u*3.511f,.19f+1.123f*Sin(a));
                    wind.Mark(q,.164f+.062f*Sin(phase),azure,(.317f+.63f*w)*life,
                        j%4==0?Ink.Chord:Ink.Bubble,Sin(a)*.26f);
                    break;
                }
            }
        }
        if(gust<=.001f)return;
        for(int j=0;j<13;j++){
            float a=Tau*j/13+t*.73f;
            wind.Mark(At(2.173f*Cos(a),.7f+gust*1.48f,2.631f+.52f*Sin(a)),.105f,
                j%3==0?accent:gold,gust*.863f,Ink.Moth,.561f*Sin(a));
        }
    }
}
