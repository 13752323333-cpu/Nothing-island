using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;
using static InkSigns;
using Echo=InkEchoes.Echo;
using Mark=WispCanvas.Ink;

internal sealed partial class InkPainter {
    void Needle(Vector3 at,Vector3 velocity,float age,float opacity,bool enlarged){
        if(!SolidRoom(70) || velocity.sqrMagnitude<.01f)return;
        var f=velocity.normalized;
        var x=Across(f);
        var y=Vector3.Cross(f,x);
        float z=Min(1,age*6.7f);
        float r=enlarged?.31f:.24f;
        var back=at-f*(.42f+.67f*z);
        Jewel(back,at+f*.26f,r,charcoal,cinnabar,opacity,age,.62f,5,Finish.Lacquer);
        for(int j=0;j<3;j++){
            var d=Polar(x,y,j*Circle/3+age*6);
            var tangent=Vector3.Cross(f,d);
            var root=at-f*.16f+d*r*.47f;
            Fold(root,d*r*1.74f-f*(.77f+.42f*z),tangent*.133f,d*.063f,cinnabar,currant,
                opacity,j,Finish.Lacquer,4);
            Jewel(root+d*r,at+f*.28f,.061f,currant,brass,opacity,j,.59f,4);
        }
        Cloud(at,right*.64f,up*.61f,cinnabar,currant,opacity*.67f,age,1,Finish.Glow);
        Cloud(back,right*.57f,up*.49f,charcoal,currant,opacity*.69f,age,7,Finish.Smoke);
    }

    void Missile(int arm,Vector3 at,Vector3 f,Vector3 x,Vector3 y,float t,int seed,bool end){
        float u=Min(1,t*9);
        var color=C(InkWeapon.Rack[arm].Hue);
        if(!SolidRoom(112)){
            if(Room(3))Flash(at,.31f,color,1);
            return;
        }
        switch(arm){
            case InkWeapon.Bow:{
                var tail=at-f*(.38f+.91f*u);
                Jewel(at-f*.29f,at+f*.199f,end?.16f:.108f,indigo,floe,1,t,.33f,4);
                Jewel(tail,at-f*.12f,.035f,blue,pollen,1,0,.51f,5,Finish.Lacquer);
                for(int i=0;i<3;i++){
                    var d=Polar(x,y,i*Circle/3+t*11);
                    Fold(tail+f*.37f,-f*.49f+d*.092f,d*.079f,d*.052f,indigo,white,1,i,Finish.Silk,5,.46f,.64f);
                    Jewel(at-f*.367f+d*.137f,at,.054f,blue,color,1,0,.42f,4);
                }
                Cloud(tail,right*.36f,up*.31f,indigo,ice,.71f*u,t,seed,Finish.Smoke);
                break;
            }
            case InkWeapon.Fan:{
                var axis=Polar(x,y,t*13+seed);
                var normal=Vector3.Cross(f,axis);
                for(int s=-1;s<=1;s+=2){
                    var leaf=axis*(s*.53f);
                    Fold(at-f*.09f,leaf-f*.28f,f*.201f,normal*.16f,peony,pollen,1,s,Finish.Silk,8,.41f,.29f);
                    Jewel(at,at+leaf-f*.15f,.035f,goldLeaf,white,1,t,.46f,4);
                }
                Pearl(at,x*.15f,y*.136f,f*.24f,peony,white,1,6,4);
                break;
            }
            case InkWeapon.Staff:{
                Pearl(at,x*.194f,y*.193f,f*.28f,cedar,color,.91f,8,5);
                for(int j=0;j<5;j++){
                    var d=Polar(x,y,j*Circle/5+8*t);
                    Fold(at+f*.069f,-f*.81f+d*.22f,Vector3.Cross(f,d)*.16f,d*.196f,
                        jade,honey,.94f,j,Finish.Silk,6);
                }
                break;
            }
            default:{
                Pearl(at,x*.236f,y*.234f,f*.321f,sea,mint,.87f,8,5);
                for(int i=0;i<3;i++){
                    var v=Polar(x,y,t*11+i*Circle/3);
                    Fold(at+f*.11f,v*.29f-f*.62f,Vector3.Cross(v,f)*.097f,v*.146f,blue,white,.9f,i,Finish.Dew,5);
                }
                break;
            }
        }
        float r=end?.75f:.51f;
        Cloud(at,right*r,up*r,color,white,.89f,t,seed,Finish.Glow);
        if(Room(3))Flash(at,.29f,color,.77f,t);
    }

    // The material branches are keyed by the thing that made contact. The
    // fast spray falls away first. The broad wake retains momentum and heat.
    void Burst(Echo e){
        float u=e.Phase;
        float a=Fade(u,.12f);
        if(a<.02f || !SolidRoom(176))return;
        int sign=e.sign;
        bool flame=sign==InkSigns.Ember || sign==0 && e.power==6;
        bool water=sign==Tide || sign==Frost;
        bool shatter=sign==0 && e.power>=3 || sign is Thunder or Comet;
        var color=sign==0?e.power>=4?goldLeaf:lagoon:Pigment(sign);
        var low=water?abyss:flame?currant:sign==Thunder?storm:charcoal;
        float size=shatter || flame?1.14f:water?.91f:.67f;
        float hot=Exp(-11f*e.age);
        Cloud(e.at,right*(size*1.63f),up*(size*1.59f),color,white,hot,u,0,Finish.Glow);
        var f=e.axis;var x=Across(f);
        var y=Vector3.Cross(f,x);
        for(int j=0;j<(shatter?15:9);j++){
            int seed=j+e.serial*19;
            float t=e.age;
            float v=Noise(seed),w=Noise(seed+17);
            var radial=Polar(x,y,j*2.4f+v*.64f);
            var dir=(radial*(.48f+.89f*v)+f*(w-.65f)).normalized;
            float range=1-Exp(-7.3f*t);
            var at=e.at+dir*size*(.19f+(.49f+.86f*w)*range)+Up*(t*(1.84f+v)-6.32f*t*t);
            var axis=Polar(radial,f,v*4.2f+t*11)*size*(.071f+.189f*w);
            if(flame){
                if(j%2==0)EmberCloud(at+Up*(t*t*6.32f),.37f+v*.43f,u,seed,a);
            }else{
                if(shatter || sign==0)Jewel(at-axis*.68f,at+axis,.043f+.041f*v,low,color,a,
                    5.2f*v+t*7,.5f,4,sign==Thunder?Finish.Gem:Finish.Lacquer);
                if(j%3==1){
                    var q=e.at+dir*(size*range)+Up*t*.62f;
                    float r=size*(.32f+.87f*range);
                    Cloud(q,right*r,up*r*.91f,low,color,.63f*a,u,seed,water?Finish.Foam:Finish.Smoke);
                }
            }
        }
    }
    void BlossomMist(Echo e,Vector3 center,Vector3 x,Vector3 f,float a){
        int id=e.sign;
        float u=e.Phase;
        bool cold=id==Frost || id==Tide;
        // Tiny creatures need clear sky behind them. Keep the cloud low,
        // and reserve the larger plume for effects that displace the ground.
        if(id is Stars or Crane or Comet or InkSigns.Ember)return;
        bool field=id==Dew || id==Bamboo || cold || id==InkManual.Bloom;
        float r=id==InkManual.Bloom?1.72f:field?1.33f:.82f;
        var tone=id==Tide?lagoon:id==Rain?peony:id==Thunder?violet:Pigment(id);
        var dark=cold?abyss:id==Dew || id==Bamboo?cedar:Color.Lerp(charcoal,tone,.33f);
        float sweep=Rise(u);
        var root=center+(field?-Up*.83f:Up*.07f)+f*(id==Tide?7.2f*u:.47f);
        for(int j=0;j<9;j++){
            float s=Noise(j+id*23);
            float angle=j*2.4f+u*(field?.47f:1.27f);
            var d=Polar(x,f,angle);
            var q=root+d*((.29f+s*.61f+1.05f*sweep)*r);
            float h=(field?.17f:.63f)*u;
            q+=Up*(h+.14f+s*.36f+.11f*Sin(4.6f*u+j));
            float b=(.33f+.59f*s+.38f*u)*r;
            float height=field?.54f:.82f;
            Cloud(q,right*b,up*b*height,dark,tone,a*(field?.43f:.21f),u,s*5,cold?Finish.Foam:Finish.Smoke);
        }
        if(!field)return;
        Cloud(root+Up*.32f,right*(1.64f*r),up*(.61f*r),tone,white,a*(id==Bamboo?.22f:.31f),u,1,Finish.Glow);
    }
}
