using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using static InkSigns;
using Echo=InkEchoes.Echo;
using Mark=WispCanvas.Ink;

internal sealed partial class InkPainter {
    // Jointed paper wings, split tail and a folded vermilion crown.
    // A smaller version follows each live projectile all the way to contact.
    void Origami(Vector3 p,Vector3 side,Vector3 y,Vector3 f,float size,float flap,float a){
        if(!SolidRoom(149) || a<.01f)return;
        side*=size;y*=size;f*=size;
        var tail=p-f*.72f+y*.28f;
        var stern=p-f*.27f-y*.11f;
        var neck=p+f*.36f;
        var head=neck+f*.37f+y*.48f;
        var ivory=C(0xffefd4);
        var paper=C(0xffbc77);
        for(int k=-1;k<=1;k+=2){
            var d=side*k;
            var baseAt=p+d*.13f;
            var root=baseAt+f*.21f;
            var hinge=baseAt+d*.54f+y*(.34f+.44f*flap);
            var tip=hinge+d*.69f-f*.22f+y*(.74f*flap-.06f);
            var fold=hinge-f*.33f+y*.036f;
            var low=stern+d*.17f;
            Face(low,root,hinge,fold,paper,ivory,a,Finish.Paper);
            Face(fold,hinge,tip,tip,ivory,white,a,Finish.Paper);
            Face(stern,root,neck,low,paper,ivory,a,Finish.Paper);
            Face(p,tail+d*.17f,tail-f*.22f,low,ivory,paper,a,Finish.Paper);
            for(int i=0;i<4;i++){
                var foot=Vector3.Lerp(fold,hinge,.25f*i);
                var width=(d*.048f+f*.066f);
                Fold(foot,tip-foot-f*(.47f-.119f*i)-d*(.092f*(3-i)),width,y*.11f,
                    ivory,i==3?goldLeaf:peony,a,i,Finish.Paper,3);
            }
            var direction=head-neck;
            Face(p,neck+d*.067f,head,head-f*.13f,ivory,pollen,a,Finish.Paper);
            Face(neck,neck+d*.058f,head,neck+direction*.8f,peony,white,a,Finish.Paper);
        }
        Jewel(head-f*.09f,head+f*.13f,.127f*size,peony,sun,a,0,.45f,5,Finish.Paper);
        Jewel(head,head+f*.36f-y*.097f,.059f*size,indigo,goldLeaf,a,0,.28f,4,Finish.Paper);
    }
    void Migration(Vector3 hand,Vector3 x,Vector3 f,float u,float a){
        for(int j=-1;j<=1;j++){
            var aim=(f+x*(j*.53f)).normalized;
            var p=hand+aim*(.32f+u*4.83f)+x*j*Sin(PI*u)*.92f+Up*(Rise(u)*(1.26f+.36f*Abs(j))-u*u*.93f);
            float flap=Sin(u*14.48f+.97f*j);
            Origami(p,Across(aim),Up,aim,j==0?.99f:.69f,flap,a);
            for(int i=0;i<5;i++){
                float t=Noise(3*i+5*j);
                var point=Vector3.Lerp(hand,p,.24f+.73f*t)+x*(Noise(i+4*j)-.5f)+Up*(t*.49f-u*.63f);
                var tilt=Polar(Up,x,u*6+t*5);
                Fold(point,-aim*.44f+tilt*.21f,tilt*.109f,Up*.092f,blush,pollen,a*.85f,t,Finish.Paper,4);
            }
        }
    }

    void Moth(Vector3 p,Vector3 x,Vector3 y,float r,float phase,float a,bool hero=false){
        if(!SolidRoom(155))return;
        var z=Vector3.Cross(x,y);
        float beat=.39f+.71f*Sin(phase);
        Jewel(p-y*(r*.47f),p+y*(r*.41f),.047f*r,indigo,pollen,a,0,.61f,5);
        for(int j=-1;j<=1;j+=2){
            var wing=(x*(j*Cos(beat))+z*Sin(beat))*r;
            var rise=y*r;
            for(int k=0;k<2;k++){
                var span=k==0?wing*1.18f+rise*.84f:wing*.77f-rise*.69f;
                var half=k==0?wing*.28f-rise*.43f:wing*.33f+rise*.32f;
                Fold(p,span,half,wing*.06f,indigo,k==0?blush:violet,a,phase,Finish.Wings,7,j*.14f,.24f);
                var dot=p+span*.67f+wing*.046f-z*(.061f*r);
                Jewel(dot-rise*.127f,dot+rise*.138f,r*.115f,plum,k==0?ice:honey,a,1,.48f,5);
                if(Room(1))Stamp(dot,.12f*r,white,a,Mark.Star);
                if(hero && k==0)
                    for(int h=-1;h<=1;h++){
                        var d=p+span*.77f+half*(.69f*h)-z*(.09f*r);
                        Jewel(d-rise*.046f,d+rise*.052f,r*.046f,honey,white,a,h,.55f,5);
                    }
            }
            Fold(p+rise*.31f,wing*.21f+rise*.36f,rise*.033f,-wing*.048f,plum,pollen,a,j,Finish.Silk,3);
        }
    }
    void DreamFlight(Vector3 p,Vector3 x,Vector3 f,float u,float a){
        var center=p+f*(1.2f+u*1.46f)+Up*(.73f+.49f*Sin(u*PI));
        Cloud(center,right*1.92f,up*1.65f,plum,violet,.52f*a,u,1,Finish.Wash);
        Moth(center,x,Up,1.23f*(.22f+.78f*Rise(u)),u*14.17f,a,true);
        for(int i=0;i<8;i++){
            float b=i*Circle/8+u*3.2f;
            var d=Rad(b);
            var perch=p+d*(.39f+Rise(u)*2.31f)+Up*(.72f+.46f*Sin(i*1.18f+u*6));
            Moth(perch,Rad(b+.62f),Up,.23f+Noise(i)*.21f,u*21.41f+i,a);
            Cloud(perch,right*.46f,up*.33f,plum,blush,.39f*a,u,i);
        }
    }
    void Phoenix(Vector3 p,Vector3 x,Vector3 f,float u,float a){
        float v=Rise(Clamp01(u*1.93f)),fall=u*u;
        var body=p+f*(.21f+v*.58f)+Up*(.56f+u*.63f);
        var beak=body+Up*.41f+f*.53f;
        Pearl(body,x*.21f,Up*.34f,f*.57f,peony,goldLeaf,a,11,6,Finish.Fire);
        Jewel(body-Up*.06f,beak,.181f,sun,pollen,a,u,.62f,7);
        Jewel(beak-f*.07f,beak+f*.38f-Up*.17f,.118f,goldLeaf,white,a,u,.25f,5);
        for(int k=-2;k<=2;k++){
            var span=Up*(.46f-.16f*Abs(k))+x*(k*.17f)-f*.38f;
            Fold(beak-f*.09f,span,x*.064f,Up*.15f,sun,pollen,a,k,Finish.Fire,6);
            var tail=-f*(.79f+v*.44f)+x*k*.39f-Up*(1.04f-.15f*Abs(k));
            Fold(body,tail,x*.21f,x*Sin(9*u+2*k)*.31f-Up*.32f,peony,honey,a,k,Finish.Fire,8);
        }
        EmberCloud(body,.87f,u,3,.76f*a);
        for(int j=-1;j<=1;j+=2){
            var side=x*j;
            var shoulder=body+side*.14f;
            var joint=shoulder+side*(.54f+.63f*v)+Up*(.48f+.39f*v-.49f*fall);
            Cloud(joint,right*1.73f,up*1.31f,sun,goldLeaf,a*.54f,u,j,Finish.Wash);
            for(int k=0;k<13;k++){
                float t=k/12f;
                var from=Vector3.Lerp(joint,shoulder,.8f*t);
                float variation=Noise(k+7*j);
                var span=side*((2.08f-t*1.59f+.34f*variation)*v*(1-.44f*fall))+
                    Up*(1.24f-2.46f*t+.41f*Sin(u*11-4*t)-fall*.54f+.28f*variation)-f*(.13f+t*.51f);
                var edge=(side*(.81f-t)-Up*.91f).normalized;
                var bend=side*.36f-Up*.47f;
                Fold(from,span,edge*.207f,bend,peony,sun,.61f*a,t,Finish.Silk,8);
                Fold(from-f*.052f,span+Up*.29f,edge*.268f,bend+f*.116f,sun,pollen,a,t,Finish.Fire,8);
                var end=from+span;
                var plume=Up*(.45f+Noise(k)*.76f)+side*(.183f+.11f*Sin(11*u+3*k));
                Fold(end-span*.17f,plume,side*.16f,side*.104f,sun,honey,.82f*a,k,Finish.Fire,6);
                float age=Repeat(1.4f*u+.78f*variation,1);
                var smoke=end+plume*(age+.19f);
                float width=.38f+.39f*variation;
                if(k%2==0){
                    Cloud(smoke,right*width,up*width*1.27f,cinnabar,lapis,.54f*a*Sin(PI*age),u,k,Finish.Smoke);
                    EmberCloud(end, .41f+width*.35f,u,k,.94f*a);
                }
                if(Room(1))Stamp(smoke,.087f,pollen,a*Sin(PI*age),Mark.Spark,t+u*5,.51f);
            }
            for(int k=0;k<8;k++){
                float t=k/7f;
                var start=Vector3.Lerp(shoulder,joint,t)+Up*.046f;
                Fold(start,side*.37f-Up*(.43f+.32f*t)-f*.29f,side*.21f,side*.113f,
                    honey,white,.82f*a,k,Finish.Fire);
            }
        }
    }

    void ShootingStar(Vector3 p,Vector3 axis,float r,float a,float age){
        if(!SolidRoom(138))return;
        var x=Across(axis);var y=Vector3.Cross(axis,x);
        Jewel(p-axis*(r*1.14f),p+axis*r,r*.87f,indigo,floe,a,age*6,.51f,7);
        for(int j=0;j<5;j++){
            var d=Polar(x,y,j*Circle/5+age*3.61f);
            var tangent=Vector3.Cross(axis,d);
            Jewel(p+d*(r*.37f),p+d*(r*1.66f),r*.32f,sea,white,a,j,.28f,4);
            var reach=-axis*(r*(4+Noise(j)*3));
            var bend=d*(r*1.59f);
            Fold(p+d*r*.73f,reach,tangent*.56f*r,bend,floe,j%2==0?blue:violet,.92f*a,j,Finish.Silk,5);
        }
    }
    void MeteorShower(Vector3 p,Vector3 x,Vector3 f,float u,float a){
        for(int j=0;j<5;j++){
            float t=Clamp01((u-j*.064f)*1.36f);
            float v=Envelope(t,.14f,.65f);
            if(v<.01f)continue;
            var origin=p+Up*(3.72f+.48f*Sin(j*2.7f))+x*((j-2)*1.49f)-f*.26f;
            var step=f*(5.84f+Noise(j)*2.12f)-x*(.66f*(j-2));
            var point=origin+step*t-Up*(t*t*4.13f);
            var axis=(step-Up*(t*8.26f)).normalized;
            for(int k=0;k<6;k++){
                float past=Max(0,t-.034f*(k+1));
                var prior=origin+step*past-Up*(past*past*4.13f);
                float size=.69f-.047f*k;
                var tint=(j%2==0)?violet:blue;
                Cloud(prior,right*size,up*size*.82f,tint,ice,v*(.63f-.08f*k),t,6*j+k,Finish.Smoke);
                if(Room(1)){
                    var ember=prior+Rad(j+4*k+t*.89f)*(.17f+.39f*Noise(k+27*j));
                    Stamp(ember,.081f,arc,a*v,Mark.Star,j+4*k+t*6);
                }
            }
            ShootingStar(point,axis,.269f,v,u+j);
            Cloud(point,right*.83f,up*.84f,indigo,ice,.57f*v,u,j,Finish.Wash);
            if(Room(3))Flash(point,.69f,ice,v,u*3.6f+j);
        }
    }
    void BambooGate(Vector3 floor,Vector3 x,Vector3 f,float u,float a){
        for(int j=-4;j<=4;j++){
            float b=j*.42f;
            var d=Polar(f,x,b);
            var root=floor+d*1.66f-Up*.22f;
            var side=Polar(f,x,b+PI*.5f);
            float v=Rise(Clamp01((u-.037f*Abs(j))*2.14f));
            float h=(.97f+Abs(j)*.37f+.62f*Noise(j))*v;
            var axis=(Up+d*(.09f+.13f*Noise(j+4))+side*(.068f*Sin(u*6.3f+1.35f*j)))*h;
            for(int i=0;i<4;i++){
                var baseAt=root+axis*(i*.25f);
                var end=baseAt+axis*.25f;
                float width=.083f-.007f*i;
                for(int k=0;k<6;k++){
                    var s=Rad(k*Circle/6)*width;var e=Rad((k+1)*Circle/6)*width;
                    Face(baseAt+s,baseAt+e,end+e,end+s,cedar,sprout,a,Finish.Paper);
                    Face(end+s*1.26f,end+e*1.26f,end+e+Up*.057f,end+s+Up*.057f,cedar,goldLeaf,a,Finish.Skin);
                }
                var branch=side*(i%2==0?1:-1);
                if(i<1)continue;
                var span=(branch*(.31f+.28f*Noise(6*j+i))+Up*(.19f+.17f*Sin(6*u+j+i)))*v;
                Fold(end,span,(branch-Up)*.078f,Up*.15f,cedar,sprout,a,b,Finish.Silk,4);
                Fold(end+span*.31f,span*.74f-Up*.26f,Up*.11f,Up*.18f,cedar,mint,a,b,Finish.Silk,4);
                Fold(end+span*.46f,Up*.47f+branch*.17f,branch*.086f,branch*.14f,
                    jade,pollen,a,b+1,Finish.Silk,4);
            }
            if(j==-4)continue;
            var other=Polar(f,x,b+.42f);
            var next=floor+other*1.66f-Up*.22f;
            var spanUp=Up*(v*(1.41f+.33f*Abs(j+.5f)));
            Face(root,next,next+spanUp,root+spanUp,cedar,mint,.59f*a,Finish.Wind,u,j);
        }
    }
}
