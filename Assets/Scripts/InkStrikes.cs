using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using static InkSigns;
using Mark=WispCanvas.Ink;
using Kind=InkEchoes.Kind;
using Echo=InkEchoes.Echo;

internal sealed partial class InkPainter {
    void Charge(Spirit actor,float fill){
        var face=actor.root.forward;
        var side=actor.root.right;
        var grip=(actor.Palm(0)+actor.Palm(1))*.5f+face*.13f;
        float alpha=SmoothStep(0,1,fill*5);
        for(int i=0;i<3;i++){
            float start=Circle*i/3+time*3;
            var y=(Up+face*(.51f*Sin(start))).normalized;
            Sweep(grip,side,y,1.14f-.32f*fill,start,3.84f,.038f+.051f*fill,sun,honey,.85f*alpha,-.62f,.09f);
        }
        for(int k=0;k<32;k++){
            float u=Repeat(k*.613f+time*(.92f+.53f*fill),1);
            var dir=Polar(side,Up,k*2.4f+u*1.3f)+face*(.74f*Sin(k*2.44f));
            var point=grip+dir*(1-u*u)*(1.45f+.71f*Noise(k));
            Stamp(point,.044f+.073f*u,honey,alpha*Sin(PI*u),Mark.Spark,time*3+k);
        }
        if(fill<.48f)return;
        float ready=SmoothStep(0,1,(fill-.48f)*2);
        var disc=grip+face*.54f;
        Ring(disc,side,Up,.52f+.23f*fill,.035f,honey,ready);
        for(int j=0;j<6;j++){
            float t=j*PI/3+time*1.8f;
            var radial=Polar(side,Up,t);
            var vein=Polar(side,Up,t+PI*.5f);
            var root=disc+radial*.71f;
            bool full=fill>=1;
            Petal(root,radial*(full?.56f:.23f)-face*.28f,vein*.137f,vein*.097f,
                sun,full?white:honey,.82f*ready,t,5);
            if(full)Flash(root,.19f,honey,.94f,t);
        }
        if(fill>=1)Stamp(disc,.87f,honey,.78f,Mark.Scroll,time*1.8f);
    }

    void Cut(Echo e){
        if(e.weapon>0){CounterSwing(e);return;}
        float u=e.Phase,alpha=Envelope(u,.072f,.35f),r=Rise(u);
        bool heavy=e.power>=4,finish=e.power==3,counter=e.power==7;
        int sign=e.power==2?-1:1;
        var forward=e.axis;
        var side=Across(forward);
        var above=Vector3.Cross(forward,side);
        var at=e.at+forward*(.36f+r*(heavy?1.51f:.84f));
        var color=counter?mint:heavy?sun:finish?honey:sea;
        var rim=heavy?honey:finish?white:mint;
        int n=heavy || finish?2:1;
        for(int j=0;j<n;j++){
            int dir=j==0?sign:-sign;
            var across=(side*dir+above*(heavy?.52f:.26f)).normalized;
            var normal=(forward+above*(finish?.52f:heavy?.72f:.13f)).normalized;
            float radius=(heavy?1.72f+(e.power-4)*.22f:finish?1.69f:1.27f)*(.63f+.48f*r);
            float start=-1.53f+u*1.83f;
            float angle=(heavy?3.73f:3.08f)*SmoothStep(0,1,u*3.17f);
            var center=at-forward*.87f+above*(j==0?-.24f:.25f);
            Sweep(center,across,normal,radius,start,angle,heavy?.26f:finish?.18f:.123f,
                color,rim,alpha,.25f,heavy?.54f:.17f,29);
            Sweep(center,across,normal,radius+.14f,start+.11f,angle*.96f,.039f,
                rim,white,alpha,.37f,heavy?.61f:.24f,24);
            var tip=center+Polar(across,normal,start+angle*.88f)*(radius+.29f)+above*.24f;
            Flash(tip,heavy?.46f:.23f,rim,alpha,-.35f*dir);
            for(int k=0;k<14;k++){
                float v=k/13f,rand=Noise(k);
                var pt=center+Polar(across,normal,start+angle*v)*(radius+.25f*v+r*.48f*rand);
                pt+=above*(v*.24f+u*(rand-.37f));
                Stamp(pt,.069f,rim,alpha,Mark.Spark,k+u*4);
            }
        }
        if(!heavy)return;
        var core=at+forward*.44f;
        if(counter || e.power>=6)Wings(core,side,above,forward,u,counter?sea:sun,counter?mint:honey);
        for(int j=0;j<3;j++){
            var root=core+forward*(r*(2.71f+j*.71f));
            var tail=Polar(side,above,j*2.1f+u*3);
            Fold(root,tail*(.68f+.77f*r)-forward*1.63f,Vector3.Cross(forward,tail)*.35f,
                tail*.29f,color,rim,alpha*(.67f-.11f*j),j,Finish.Wind,6);
        }
    }
    // Shoulder fans open first. Each tapered primary then folds in behind it.
    void Wings(Vector3 center,Vector3 side,Vector3 vertical,Vector3 forward,float u,Color root,Color tip){
        float fan=Rise(Clamp01(u*1.97f)),a=Envelope(u,.13f,.42f);
        for(int j=-1;j<=1;j+=2){
            var span=side*j;
            var shoulder=center+span*.3f;
            var elbow=shoulder+span*(.53f+fan*.62f)+vertical*(.47f+.36f*fan);
            Beam(shoulder,elbow,vertical*.18f,.12f,root,white,a);
            for(int k=0;k<10;k++){
                float v=k/9f,unfurl=fan*(1-.55f*u*u);
                var from=Vector3.Lerp(shoulder,elbow,1-v*.84f);
                var end=span*Lerp(1.99f,.51f,v)*unfurl+vertical*(1.51f-2.36f*v-.7f*u)
                    -forward*(.19f+.95f*(1-fan));
                var bend=span*.18f-vertical*.31f+forward*.12f;
                var half=(span*(.9f-v)-vertical*.86f).normalized;
                if(SolidRoom(18)){
                    Fold(from,end,half*.182f,bend,root,v<.51f?tip:white,a*(.87f-.45f*v),v*5,Finish.Silk,8);
                    Petal(from,end,bend,half*.129f,root,white,a*.42f,v*5);
                }else Petal(from,end,bend,half*.135f,root,v<.51f?tip:white,a*(1-.38f*v),v*5);
                if(k%2==0)Beam(from,from+end,bend,.041f,tip,white,.8f*a);
                Stamp(from+end,.12f,tip,a,Mark.Star,1.14f*j);
            }
        }
    }

    void Bolt(Vector3 p,Vector3 dir,int sign,int power,float age,int index,int arm=0){
        bool heavy=power>=4 && (sign==0 || sign==InkSigns.Ember);
        if(dir.sqrMagnitude<.2f)return;
        var axis=dir.normalized;
        var side=Across(axis);var rise=Vector3.Cross(axis,side);
        if(sign==0 && !heavy){
            Missile(arm,p,axis,side,rise,age,index,power>=3);
            return;
        }
        bool counter=sign==0 && power==7;
        if(counter && arm is InkWeapon.Fan or InkWeapon.Staff or InkWeapon.Bow){
            Missile(arm,p,axis,side,rise,age,index,true);
            return;
        }
        var tint=sign>0?Pigment(sign):counter?C(InkWeapon.Rack[arm].Hue):honey;
        float trail=Min(1,age*8);
        if(sign==Stars)Darter(p,side,rise,axis,age,(index&1)==0);
        if(sign==Return && SolidRoom(42)){
            for(int k=0;k<3;k++){
                var d=Polar(side,rise,k*Circle/3+age*13);
                Fold(p+d*.087f,d*.31f-axis*.71f,Vector3.Cross(axis,d)*.155f,d*.22f,
                    jade,mint,.92f,k,Finish.Silk);
            }
        }
        if(sign==Crane){
            Origami(p,side,rise,axis,.42f,Sin(time*24),1);
            if(SolidRoom(24))for(int i=-1;i<=1;i+=2){
                var d=side*(i*.26f);
                Fold(p+d,-axis*(2.11f*trail),side*.083f,rise*.27f,honey,white,trail,1,Finish.Paper,5);
            }
            return;
        }
        if(sign==Thunder){
            StormHead(p,axis,age);
            Lightning(p-axis*Min(5,age*29),p,age,1);
            return;
        }
        if(sign==Comet){
            ShootingStar(p,axis,.195f,1,age);
            Flash(p,.59f,white,trail);
        }
        if(sign==Rain || sign==InkManual.Bloom){
            if(SolidRoom(70))for(int k=0;k<5;k++){
                var d=Polar(side,rise,time*6+k*Circle/5);
                Fold(p,d*.28f-axis*.45f,Vector3.Cross(axis,d)*.124f,d*.152f,
                    sign==Rain?peony:sun,tint,1,k,Finish.Silk,5);
            }
            Stamp(p,.29f,tint,.96f,Mark.Petal,time*6);
        }
        if(heavy && SolidRoom(96)){
            float range=trail*2.11f;
            for(int j=0;j<6;j++){
                var radial=Polar(side,rise,j*PI/3+age*8);
                var root=p+radial*.19f;
                Fold(root,-axis*range+radial*.54f,Vector3.Cross(axis,radial)*.26f,radial*.35f,
                    counter?tint:goldLeaf,counter?white:currant,trail,j,counter?Finish.Silk:Finish.Fire,6);
            }
            Jewel(p-axis*1.17f,p+axis*.39f,.28f,tint,white,1,age);
            if(counter)Cloud(p,right,up,tint,white,.68f,age,index,Finish.Glow);
            else EmberCloud(p,1.06f,age,index,.81f);
        }
        float width=heavy?.056f:.029f;
        int count=heavy?3:2;
        float len=trail*(heavy?3.34f:2.12f);
        for(int k=0;k<count;k++){
            float a=Circle*k/count+time*8;
            for(int i=0;i<=15;i++){
                float v=i/15f;
                nodes[i]=p-axis*len*v+Polar(side,rise,a+v*5.35f)*(Sin(v*PI)*(heavy?.38f:.18f));
            }
            pen.Stroke(nodes,16,width,white,k==0?tint:counter?white:heavy?sun:sea,trail*.92f,a);
        }
        if(heavy)Stamp(p,.84f,tint,.7f,Mark.Star,time*4);
    }

    void Contact(Echo e){
        if(e.weapon>0){
            float t=e.Phase,h=1-t;
            var edge=C(InkWeapon.Rack[e.weapon].Hue);
            Flash(e.at,.71f*h,edge,h*h);
            var x=Across(e.axis);var y=Vector3.Cross(e.axis,x);
            for(int j=0;j<7 && SolidRoom(10);j++){
                var d=Polar(x,y,j*Circle/7+e.serial);
                var p=e.at+d*(Rise(t)*(.44f+.62f*Noise(j)));
                Jewel(p-d*(.39f*h),p+d*.096f,.068f*h,edge,white,h,j,.36f,4);
            }
            return;
        }
        float u=e.Phase,v=Rise(u),a=Fade(u,.15f);
        bool high=e.power>=4 && (e.sign==0 || e.sign==InkSigns.Ember);
        bool surge=e.sign==InkManual.Bloom;
        float size=high?1.23f:surge?1.05f:e.sign!=0?.74f:.58f;
        Color tint=e.sign!=0?Pigment(e.sign):e.power==7?mint:high?sun:e.power>=3?honey:sea;
        var at=e.at;
        var side=Across(e.axis);
        var rise=Vector3.Cross(e.axis,side);
        Flash(at,size*Lerp(1.54f,.43f,v),tint,a,.41f+u*.67f);
        int n=e.sign==0?high?13:9:surge?7:4;
        for(int j=0;j<n;j++){
            float b=Circle*j/n+.21f;
            float dist=size*(.59f+Noise(j)*1.31f);
            var dir=Polar(side,rise,b)+e.axis*(.95f*Sin(j*3.78f));
            var head=at+dir*dist*v-Up*.68f*u*u;
            var tail=at+dir*dist*(v-.52f*(1-u));
            var span=head-tail;
            var offset=Vector3.Cross(dir,e.axis).normalized*(.038f+size*.044f);
            if(SolidRoom(12))Fold(tail,span,offset,Up*(.16f*v)-e.axis*(.11f*v),tint,
                j%2==0?white:tint,a*.87f,b,Finish.Silk,4);
            Stamp(head,.084f*size,tint,a,Mark.Spark,b);
        }
        if(e.sign==Thunder)Rainfall(at,u,violet,Mark.Spark,16,.126f,2.63f,2.83f);
        if(e.sign==Rain || e.sign==Crane || e.sign==InkManual.Bloom)
            Rainfall(at,u,tint,Mark.Petal,13,.117f,1.41f,.96f,1.35f);
        if(e.sign==Tide)Rainfall(at,u,sea,Mark.Drop,18,.135f,1.41f,2.82f);
        if(e.sign==InkSigns.Ember)Rainfall(at,u,sun,Mark.Petal,18,.15f,1.46f,2.46f,1.84f);
        if(surge && e.power>=3)LotusFlower(at,u,1.86f,honey,white);
        if(!high)return;
        Cloud(at,right*1.39f,up*1.11f,tint,honey,a*.47f,u,3,Finish.Glow);
        for(int s=-1;s<=1;s+=2){
            var dir=(side*s+rise*.69f).normalized;
            var across=dir*size*(1.36f+v*1.2f);
            var pad=Vector3.Cross(e.axis,dir)*(.29f*size);
            Fold(at-across,across*2,pad,Up*.12f,tint,white,a,s,Finish.Silk,9);
        }
    }
    // Tilt each leaf back from the boss at the centre. In a side view the
    // raised midribs and overlapping edges form a shallow bowl. From behind
    // the traveller, a gap between the tips keeps incoming shots readable.
    void Ward(Vector3 p,Vector3 n,float radius,Color tint,float phase,float a,bool gold){
        if(a<.01f || !SolidRoom(310))return;
        var x=Across(n);
        var y=Vector3.Cross(n,x).normalized;
        var baseTint=gold?brass:lagoon;
        var edge=Color.Lerp(tint,white,gold?.43f:.17f);
        float turn=.16f*Sin(time*.92f)+.35f*(1-phase);
        for(int k=0;k<8;k++){
            float b=k*PI*.25f+turn;
            var d=Polar(x,y,b);
            var side=Vector3.Cross(n,d);
            float longEdge=k%2==0?1.04f:.83f;
            var hinge=p+(d*.12f+n*.21f)*radius;
            var end=p+(d*longEdge-n*(.54f-.19f*phase)+side*.051f)*radius;
            var bow=(n*.11f+side*.031f)*radius;
            Fold(hinge,end-hinge,side*(.328f*radius),bow,baseTint,tint,.78f*a,b,
                gold?Finish.Gem:Finish.Glacier,7,.34f,.08f);
            var tip=end+(n*.021f+d*.057f)*radius;
            Fold(Vector3.Lerp(hinge,end,.42f)+n*(.07f*radius),tip-Vector3.Lerp(hinge,end,.42f),
                side*(.082f*radius),n*(.042f*radius),tint,edge,a,b,Finish.Gem,4);
            Jewel(tip-d*.087f*radius,tip+(d*.12f+n*.024f)*radius,radius*.057f,
                goldLeaf,edge,a,b,.41f,4);
        }
        var core=p+n*(.23f*radius);
        Pearl(core,x*(.183f*radius),y*(.236f*radius),n*(.13f*radius),baseTint,edge,a,8,4);
        if(Room(1))Stamp(core,.49f*radius,tint,a*.48f);
    }
    void HoldWard(InkDuel fight,Vector3 chest){
        if(!fight.Blocking || fight.Target<0)return;
        var facing=fight.Foes[fight.Target].Position-chest;
        facing.y=Clamp(facing.y,-.42f,.42f);
        facing=facing.sqrMagnitude<.01f?North:facing.normalized;
        bool gold=fight.PreciseGuard || fight.Perfect;
        float growth=SmoothStep(0,1,Clamp01(fight.defense.Age*9));
        var shade=Color.Lerp(mint,C(fight.Arts.Arm.Hue),.48f);
        Ward(chest+facing*.89f,facing,.54f+.38f*growth+.019f*Sin(time*4),
            gold?honey:shade,growth,(gold?.96f:.61f)*growth,gold);
    }
    void Deflect(Echo e){
        float u=e.Phase,v=Rise(u),a=Fade(u,.23f);
        var n=e.axis;var x=Across(n);var y=Vector3.Cross(n,x);
        if(e.kind==Kind.Hurt){
            Rainfall(e.at,u,C(0x9f467f),Mark.Feather,14,.25f,1.45f,1.68f,-1.64f);return;
        }
        if(e.kind==Kind.Leaf){
            Rainfall(e.at,u,jade,Mark.Leaf,17,.154f,1.58f,2.03f,2.05f);
            Flash(e.at,.74f,jade,a);return;
        }
        bool precise=e.power==3;
        var p=e.kind==Kind.Guard?e.at+n*.94f:e.at;
        var tint=precise?honey:mint;
        bool raise=e.kind==Kind.Guard;
        if(raise){
            // A short, outward-opening crown also works on the unarmed
            // travelling and remote gestures, which have no active duel.
            for(int i=0;i<8 && SolidRoom(16);i++){
                float b=Circle*i/8+.47f*v;
                var d=Polar(x,y,b);
                var tip=p+d*(.22f+v*.96f)-n*(.27f*v);
                var side=Vector3.Cross(n,d);
                Fold(tip,(d*.42f-n*.29f)*v,side*.116f,n*.113f,lagoon,mint,a*.8f,b,Finish.Glacier);
                Stamp(tip,.098f,honey,a,Mark.Spark,b);
            }
            return;
        }
        if(precise)Wings(p,x,y,n,u,sea,white);
        Ward(p+n*(v*.53f),n,.41f+v*(precise?1.12f:.77f),tint,v,a*(precise?.85f:.51f),precise);
        Flash(p,.54f,tint,a);
        for(int i=0;i<14 && SolidRoom(13);i++){
            float b=Circle*i/14+.93f*Noise(i+7);
            var d=Polar(x,y,b);
            var tip=p+d*(.35f+v*(1.19f+.73f*Noise(8+i)))+n*(v*.75f)-Up*(u*u*.84f);
            Jewel(tip-d*(.34f*(1-u)),tip,.039f+.021f*Noise(i),tint,white,a,b+4*u,.68f,4);
            Stamp(tip,.11f,tint,a,Mark.Spark,b);
        }
    }
    void Resonate(Echo e){
        float u=e.Phase,v=Rise(u),a=Fade(u,.24f);
        bool gale=e.kind==Kind.Gale,chime=e.kind==Kind.Chime;
        var tint=chime?honey:gale?mint:ice;
        int n=chime?3:6;
        for(int i=0;i<n;i++){
            float b=Circle*i/n+v*(gale?3:.7f);
            var dir=Polar(right,up,b);
            var side=Polar(right,up,b+PI*.5f);
            var center=e.at+dir*(.31f+1.84f*v);
            if(chime)Ring(e.at+e.axis*(i*.39f),right,up,v*(1.52f+.36f*i),.081f,tint,a,31);
            else Petal(center-dir,dir*1.34f,side*(gale?.59f:.04f),side*.23f,blue,tint,a,b);
            Flash(center,.34f,tint,a,b);
        }
        Rainfall(e.at,u,tint,Mark.Spark,29,.19f,2.24f,2.9f,gale?3:.23f);
    }
}
