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
                Face(oldBase,inside,mid,oldMid,shade,tint,.77f*a,Finish.Wind,u,3,v,t,0,.77f);
                Face(oldMid,mid,outer,oldEdge,tint,white,a*(.54f+.44f*t),Finish.Silk,u,1,v,t,.29f,.86f);
            }
            if(i%5==2)Stamp(outer,.11f,tint,a,Mark.Star,t*4);
            oldEdge=outer;oldMid=mid;oldBase=inside;
        }
        Flash(oldEdge,.39f,tint,a,u*4);
    }
    void HammerFall(Vector3 p,float u,float a,Color c,bool smash){
        float v=Rise(Clamp01(u*1.45f));
        float reach=smash?2.74f:1.92f;
        float radius=reach*(.19f+.81f*v);
        Cloud(p,East*radius,North*radius,sun,honey,a,u,4,Finish.Wash);
        for(int j=0;j<15;j++){
            var d=Rad(j*Circle/15);
            var tangent=Rad(j*Circle/15+PI*.5f);
            var at=p+d*radius;
            float h=Noise(j)*.61f+.28f;
            var span=Up*(h*v)+d*.31f;
            Fold(at-d*.31f,span,tangent*.18f,-d*.14f,sun,c,a,j,Finish.Fire);
            var shard=at+Up*(h*(1.14f-Abs(u-.39f)*1.8f));
            var longEdge=Polar(tangent,Up,j+5*u)*(.12f*h+.065f);
            Jewel(shard-longEdge,shard+longEdge,smash?.151f:.11f,C(0x713c36),c,a,j,.54f,5);
            Cloud(at+Up*.22f,right*.48f,up*.34f,C(0xa4441b),pollen,a*.47f,u,j);
        }
        if(Room(26))Ring(p+Up*.18f,East,North,radius,.084f,c,a,24);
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
                HammerFall(center+z*1.22f-Up*.98f,u,a,c,end);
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
