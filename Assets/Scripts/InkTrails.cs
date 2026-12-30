using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using Mark=WispCanvas.Ink;

internal sealed partial class InkPainter {
    // Trace the distance the capsule actually travelled. A wall stops the
    // ribbons at the same point as the traveller, including in the water.
    void Slipstream(InkDodge dodge,Vector3 pos,int hue){
        if(dodge.Recovery<=0 || dodge.Age>.56f || !Room(220))return;
        float t=dodge.Age/.56f;
        float a=Envelope(t,.095f,.43f);
        var start=dodge.Origin+Up*.87f;
        var end=pos+Up*.87f;
        var span=end-start;
        if(span.sqrMagnitude>36)return;
        var across=Across(dodge.Direction);
        Color color=C(hue);
        float tail=SmoothStep(0,1,InverseLerp(.31f,1,t));
        for(int i=0;i<6;i++){
            float phase=2.4f*i;
            var r=Polar(across,Up,phase);
            var s=Vector3.Lerp(start,end,tail)+r*(.2f+.34f*t);
            var e=end+r*.25f;
            var bend=Polar(across,Up,phase+t*5)*(.15f+.12f*Sin(phase+t*5));
            if(SolidRoom(16) && span.sqrMagnitude>.04f)
                Fold(s,e-s,r*(.109f+.021f*(i%3)),bend,i%2==0?color:sea,mint,.56f*a,i,Finish.Wind,7);
            Beam(s,e,bend,.026f+.009f*(i%3),i%2==0?color:sea,mint,.62f*a,10);
            var glint=Vector3.Lerp(s,e,Repeat(t*1.6f+Noise(i),1));
            Stamp(glint,.078f,white,.88f*a,Mark.Star,phase+.93f*t);
        }
        for(int i=0;i<3;i++){
            var center=Vector3.Lerp(start,end,Lerp(.15f*i,.83f,tail));
            float r=.37f+.59f*t-.07f*i;
            Sweep(center,across,Up,r,4.71f*t+i*2.09f,3.61f,.043f,color,white,a*.77f,.21f,.03f,16);
        }
        if(dodge.Invulnerable)Ring(end,across,Up,.79f,.042f,white,.73f*a,24);
    }
    // Broad curved blade with a raised leading bevel. Unlike a thin
    // stroke it has a distinct sweep plane from any camera elevation.
    void Crescent(Vector3 p,Vector3 x,Vector3 y,float radius,float start,float sweep,
            float width,Color shade,Color tint,float a,float u){
        var norm=Vector3.Cross(x,y).normalized;
        Vector3 oldEdge=default,oldMid=default,oldBase=default;
        const int n=29;
        float span=sweep*SmoothStep(0,1,u*3.7f);
        for(int i=0;i<=n;i++){
            float t=i/(float)n;
            var d=Polar(x,y,start+span*t);
            float thick=width*Pow(Max(.0001f,Sin(t*PI)),.77f);
            var outer=p+d*(radius+.13f*t);
            var inside=outer-d*thick;
            var mid=outer-d*(thick*.32f)+norm*(thick*.21f);
            if(i>0){
                float v=(i-1f)/n;
                Face(oldBase,inside,mid,oldMid,shade,tint,.84f*a,Finish.Slice,u,3,v,t,0,.71f);
                Face(oldMid,mid,outer,oldEdge,tint,white,a*(.62f+.38f*t),Finish.Slice,u,3,v,t,.71f,1);
            }
            if(i%4==2){
                var mist=inside-norm*(u*.19f)+d*(u-.14f)*.63f;
                Cloud(mist,right*.38f,up*.31f,shade,tint,.37f*a,u,i,Finish.Smoke);
                Stamp(outer,.098f,tint,a,Mark.Star,t*4);
            }
            oldEdge=outer;oldMid=mid;oldBase=inside;
        }
        Flash(oldEdge,.39f,tint,a,u*4);
    }
    // The counter opens at the hand. Its short leading edge gives way to
    // Answer at contact, or fades on its own when a missile hits a wall.
    void CounterSwing(InkEchoes.Echo e){
        float u=e.Phase,a=Envelope(u,.084f,.21f),v=Rise(u);
        if(a<=.008f)return;
        var f=e.axis;var x=Across(f);var y=Vector3.Cross(f,x);
        var tint=C(InkWeapon.Rack[e.weapon].Hue);
        var hand=e.at;
        var core=hand+f*(.19f+.88f*v);
        Flash(core,.48f,tint,.51f*a);
        if(!SolidRoom(248))return;
        switch(e.weapon){
            case InkWeapon.Sword:
                Crescent(hand+f*.31f,(x+y*.46f).normalized,f,1.03f+v*.98f,-.11f+.46f*u,
                    3.03f,.68f,lagoon,tint,a,u);
                for(int i=0;i<8;i++){
                    var d=Polar(x,f,i*.31f+.28f*u);
                    var p=hand+d*(.73f+v*1.24f)+y*(.27f*Sin(i+u));
                    Fold(p,(f+d)*.48f,y*.095f,d*.13f,jade,pollen,a,i,Finish.Silk,5);
                }
                break;
            case InkWeapon.Fan:
                for(int j=0;j<11;j++){
                    float angle=Lerp(-1.37f,1.37f,j*.1f)*(.29f+.71f*v);
                    var dir=Polar(f,x,angle);
                    var half=Polar(x,-f,angle)*(.089f+.18f*v);
                    var span=dir*(.46f+v*1.21f)+y*(.13f+j*.052f);
                    var point=hand+span;
                    Fold(hand,span,half,y*.27f,peony,tint,a,j,Finish.Paper,6,.49f,.39f);
                    Jewel(point-dir*.44f,point+dir*.16f,.047f,goldLeaf,white,a,j,.75f,4);
                }
                break;
            case InkWeapon.Spear:{
                var end=hand+f*(.56f+2.41f*v);
                Jewel(hand,end,.22f,abyss,floe,a,u,.69f,6,Finish.Glacier);
                for(int j=0;j<4;j++){
                    var d=Polar(x,y,j*PI*.5f+u*2.43f);
                    Fold(hand+d*.66f,end-hand-d*.66f,Vector3.Cross(f,d)*.163f,d*.39f,
                        sea,tint,a,j,Finish.Water,8);
                    Pearl(hand+d*(.47f+.42f*v)+f*.63f,x*.071f,y*.071f,f*.2f,blue,floe,a,5,3);
                }
                break;
            }
            case InkWeapon.Twins:
                for(int i=-1;i<=1;i+=2){
                    var axis=(x*i+y*.81f).normalized;
                    float k=Clamp01((u-(i<0?.09f:0))*1.12f);
                    Crescent(hand-x*(.31f*i),axis,f,1.11f+.51f*v,.4f*k,2.88f,.51f,
                        i==1?sun:peony,i==1?tint:blush,Envelope(k,.1f,.24f),k);
                }
                break;
            case InkWeapon.Hammer:
                Crescent(hand,y,f,1.32f,-.43f+.78f*u,2.17f,.88f,currant,tint,a,u);
                for(int j=0;j<7;j++){
                    var d=Polar(x,y,j*Circle/7+u*2);
                    var p=core+d*(.16f+.69f*v)-y*(.32f*u);
                    Jewel(p-d*.21f,p+d*.19f,.14f,charcoal,brass,a,j,.44f,5,Finish.Basalt);
                    EmberCloud(p,.27f,u,j,.69f*a);
                }
                break;
            case InkWeapon.Bow:
                for(int j=-1;j<=1;j++){
                    var dir=(f+x*(j*.28f)).normalized;
                    var head=hand+dir*(.42f+(j==0?2.67f:1.78f)*v);
                    Jewel(head-dir*.72f,head+dir*.34f,.139f,indigo,tint,a,j,.65f,5);
                    Jewel(hand,head,.041f,violet,white,a,u,.33f,4);
                    for(int i=-1;i<=1;i+=2)
                        Fold(head-dir*.59f,y*(i*.33f)-dir*.61f,(dir+y*i)*.081f,x*.081f,
                            violet,tint,a,i,Finish.Silk,6);
                }
                break;
            case InkWeapon.Staff:
                Pearl(core,x*.31f,y*.31f,f*.39f,cedar,tint,a,7,4);
                for(int j=0;j<9;j++){
                    var d=Polar(x,y,j*Circle/9+u*2.9f);
                    var span=d*(.37f+.64f*v)+f*(.59f-.85f*v);
                    Fold(core,span,Vector3.Cross(d,f)*.186f,f*.31f,cedar,tint,a,j,Finish.Silk,7);
                    Jewel(core+span,core+span+d*.16f,.064f,honey,white,a,j,.36f,5);
                }
                break;
        }
    }
    // The response reads the weapon at contact. Switching equipment later
    // cannot repaint the last few sparks of a previous weapon's strike.
    void Answer(InkEchoes.Echo e){
        if(!SolidRoom(470) || !Room(106))return;
        float u=e.Phase,a=Envelope(u,.05f,.35f),v=Rise(u);
        var at=e.at;
        var f=Plane(e.axis);var x=Across(f);
        var hue=C(InkWeapon.Rack[e.power].Hue);
        switch(e.power){
            case InkWeapon.Sword:
                for(int s=-1;s<=1;s+=2){
                    var aim=(f+Up*(.17f*s)).normalized;
                    Crescent(at,x*s,aim,.47f+3.8f*v,-1.63f+u,2.96f,.56f,sea,hue,a,u);
                }
                Rainfall(at-Up,u,hue,Mark.Leaf,17,.16f,3.84f,2.17f);
                break;
            case InkWeapon.Hammer:
                for(int j=0;j<9;j++){
                    var d=Polar(x,f,j*Circle/9);
                    var delta=d*(.32f+v*1.81f)+Up*(u*4.8f-u*u*6.21f);
                    var axis=Polar(Up,d,j+u*7.3f)*(.18f+.21f*Noise(j));
                    Jewel(at+delta-axis,at+delta+axis,.18f,clay,hue,a,j,.56f,6,Finish.Basalt);
                    EmberCloud(at+delta,.51f,u,j,a*.78f);
                }
                break;
            case InkWeapon.Spear:
                for(int k=0;k<6;k++){
                    var d=Polar(x,Up,k*Circle/6+u*1.86f);
                    var tangent=Vector3.Cross(d,f);
                    var end=at+d*(.43f+v*.72f)+f*(v*3.44f-1.22f);
                    Jewel(end-f*2.8f,end,.115f,blue,hue,a,k,.69f,5,Finish.Glacier);
                    Fold(end-f*.21f,-f*2.37f+d*.37f,tangent*.14f,-d*.47f,ice,blue,a,k,Finish.Silk,6);
                }
                break;
            case InkWeapon.Twins:
                for(int s=-1;s<=1;s+=2){
                    var span=(x+Up*(s*.88f)).normalized;
                    Crescent(at+f*(.14f*s),span,-f*s,1.79f,-.96f+u,3.6f,.48f,
                        peony,hue,a,Max(0,u-(s==1?.071f:0)));
                    Origami(at+span*s*(v*2.41f),x,Up,f,.84f,Sin(u*9.12f),a);
                }
                break;
            case InkWeapon.Fan:
                for(int j=0;j<17;j++){
                    float b=Circle*j/17+u*3.12f;
                    var d=Polar(x,f,b);
                    var start=at-Up*.92f+d*(1.23f+.87f*v);
                    Fold(start,Up*(.81f+1.42f*v)+Vector3.Cross(d,Up)*.84f,d*.18f,
                        d*.34f,peony,hue,a,b,Finish.Silk,7);
                }
                Rainfall(at-Up,u,hue,Mark.Petal,36,.197f,2.03f,2.61f,4.3f);
                break;
            case InkWeapon.Bow:
                for(int s=-1;s<=1;s+=2){
                    var axis=(f+x*(s*.31f)+Up*.32f).normalized;
                    var p=at+axis*(v*2.33f-.34f);
                    ShootingStar(p,axis,.235f,a,u);
                    Cloud(p,right*.61f,up*.59f,blue,hue,.67f*a,u,1+s,Finish.Glow);
                }
                break;
            case InkWeapon.Staff:
                for(int j=0;j<7;j++){
                    float b=j*Circle/7;
                    var d=Polar(x,f,b);
                    var stem=at-Up*.91f+d*.81f;
                    var bud=stem+(Up*(.79f+Noise(j)*.63f)+d*.46f)*v;
                    Jewel(stem,bud,.055f,cedar,jade,a,b,.54f,5);
                    for(int k=-1;k<=1;k+=2)Fold(bud,d*.57f+Up*.14f+x*(k*.37f),
                        Vector3.Cross(d,Up)*.161f,Up*.31f,jade,hue,a,k,Finish.Silk,6);
                    Flash(bud,.27f,hue,a,b);
                }
                break;
        }
    }
    void WeaponTrail(Spirit actor,InkArts gear){
        var hands=actor.Signs;
        if(gear.Weapon==0 || hands.Last!=0 || hands.Pulse<=.04f || hands.hold.Held ||
            hands.Beat>=4 || hands.riposte || hands.dodge.Active || !Room(180) || !SolidRoom(480))return;
        var c=C(gear.Arm.Hue);
        int beat=hands.Beat;
        float u=1-hands.Pulse/.48f;
        float a=Envelope(u,.11f,.43f);
        float v=Rise(Clamp01(u*1.65f));
        if(a<.01f)return;
        var x=actor.root.right;
        var z=actor.root.forward;
        var h=actor.Palm(0);
        var center=actor.root.position+Up*1.12f;
        var shoulder=center+z*.38f;
        bool end=beat==3;
        switch(gear.Weapon){
            case InkWeapon.Sword:{
                var line=beat==1?x+Up*.19f:beat==2?-x+Up*.91f:x*.24f-Up;
                float radius=(end?2.11f:1.64f)*(.79f+.25f*v);
                Crescent(shoulder,line.normalized,z,radius,.08f+u*.69f,2.68f,end?.94f:.61f,lagoon,c,a,u);
                if(end)Crescent(shoulder+z*.38f,x,z,radius*.76f,.09f+u*.67f,2.9f,.51f,sea,honey,a,u);
                break;
            }
            case InkWeapon.Fan:
                for(int i=-3;i<=3;i++){
                    float angle=.31f*i;
                    var dir=Polar(z,x,angle);
                    var edge=Polar(x,-z,angle);
                    var ray=(dir+Up*(.24f*Sin(4*u+angle)+.038f*i*i))*(1.83f*v);
                    var baseAt=shoulder+dir*.34f;
                    Fold(baseAt,ray,edge*.44f,Up*.22f,peony,c,a,i,Finish.Paper,7,.35f,.28f);
                    var petal=baseAt+ray+dir*(u*.96f);
                    Fold(petal,dir*.39f+Up*.18f,edge*.154f,Up*.151f,peony,c,a,i,Finish.Silk,5,.21f,.48f);
                    Stamp(petal,.184f,c,a,Mark.Petal,angle-u*3);
                }
                break;
            case InkWeapon.Spear:{
                var p=h+z*(.44f+(end?2.87f:2.12f)*v);
                Jewel(p-z*1.96f,p+z*1.24f,end?.261f:.176f,abyss,floe,a,u,.71f,6);
                for(int i=0;i<6;i++){
                    float b=i*Circle/6+u*5;
                    var edge=Polar(x,Up,b);
                    var tangent=Polar(x,Up,b+PI*.5f);
                    Fold(p+edge*.18f,edge*.63f-z*1.47f,tangent*.158f,edge*.18f,ice,blue,a,i,Finish.Silk);
                    Jewel(p+edge*.15f,p+edge*.44f-z*.38f,.092f,sea,c,a,b,.68f,4);
                }
                Cloud(p,right*1.22f,up*1.16f,blue,c,.47f*a,u,1,Finish.Wash);
                Flash(p+z*1.12f,.55f,ice,a,u);
                break;
            }
            case InkWeapon.Twins:
                for(int i=0;i<2;i++){
                    var d=x*(i==0?-1:1);
                    var axis=(d+Up*(beat==2?-1.13f:1.13f)).normalized;
                    var front=(z+axis*.24f).normalized;
                    float t=Clamp01((u-.082f*i)*1.11f);
                    Crescent(shoulder+d*.21f,axis,front,1.52f+.25f*v,-.08f+t*.61f,2.77f,
                        end?.59f:.42f,i==0?peony:sun,i==0?blush:c,Envelope(t,.17f,.42f),t);
                }
                break;
            case InkWeapon.Hammer:
                var arm=(z+Up*(1.3f-2.64f*SmoothStep(0,1,Clamp01(u*1.67f)))).normalized;
                var head=h+arm*.69f;
                EmberCloud(head,end?.76f:.61f,u,beat,.91f*a);
                Crescent(shoulder,Up,z,1.42f,-.41f,2.36f,end?.85f:.62f,cinnabar,c,a,u);
                break;
            case InkWeapon.Bow:{
                var shaft=h+z*(.86f+2.31f*v);
                Jewel(shaft-z*2.35f,shaft+z*.7f,.116f,indigo,white,a,u,.79f);
                for(int i=0;i<4;i++){
                    var d=Polar(x,Up,i*PI*.5f+.21f*u);
                    Fold(shaft+z*.5f,d*.42f-z*.72f,(z+d)*.146f,-z*.112f,violet,c,a,i,Finish.Paper);
                    Fold(shaft-z*.92f,d*.81f-z*1.27f,(z+d)*.176f,d*.24f,blue,c,a,i,Finish.Silk);
                }
                Crescent(shoulder+z*.98f,x,Up,1.07f,.57f+u*.44f,4.34f,.36f,indigo,c,.69f*a,u);
                Flash(shaft,.34f,c,a,u*4);
                break;
            }
            case InkWeapon.Staff:{
                var orb=shoulder+z*(.38f+v*1.04f)+Up*.119f;
                float radius=.47f+v*.57f;
                Pearl(orb,x*.35f,Up*.35f,z*.35f,cedar,c,a);
                for(int i=0;i<8;i++){
                    float b=u*2.46f+i*Circle/8;
                    var d=Polar(x,Up,b);
                    var side=Polar(x,Up,b+PI*.5f);
                    var stem=orb+d*.16f;
                    var leaf=d*radius+z*(.27f+.19f*Sin(4*u+i));
                    Fold(stem,leaf,side*.231f,side*.16f-z*.22f,cedar,c,a,i,Finish.Silk,7);
                    Jewel(stem+leaf-d*.086f,stem+leaf+d*.127f,.074f,sprout,pollen,a,b,.57f);
                    Flash(stem+leaf,.171f,c,a,b);
                }
                break;
            }
        }
    }
}
