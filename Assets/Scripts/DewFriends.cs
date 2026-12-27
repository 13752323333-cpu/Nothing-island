using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// Companion geometry is shared between the terrace, field and wardrobe.
// Joint IDs 10–17 mark the fox, 20–26 the owl, 30–33 the whale, 40+ the jelly.
internal sealed partial class DewFriends : CreatureArt {
    const int Russet=-10,Plume=-11,Whalebone=-12,Bell=-13,Ink=-14,Glow=-15,Filament=-16;
    internal DewFriends(ForestMesh source):base(source,true){}
    public void Make(int i){
        switch(i){
            case 2:Fox();break;
            case 4:Owl();break;
            case 5:Whale();break;
            case 6:Jelly();break;
        }
    }
    void Fox(){
        int start=m.VertexCount;
        var gold=C(0xb96c39);
        var rufous=C(0x8e5533);
        var pale=C(0xe4d8be);
        var dark=C(0x382820);
        Color Coat(float t,float a){
            float v=Sin(a);
            var rust=Color.Lerp(rufous,gold,Ramp(.26f,.72f,t+.07f*Sin(a*3)));
            rust=Color.Lerp(rust,C(0x837463),.76f*Ramp(.626f,.24f,t)*Ramp(-.63f,.14f,v));
            return Color.Lerp(rust,pale,Ramp(-.47f,-.823f,v));
        }
        TrunkSkin(Russet,10,42,30,Coat,
            Rib(-.702f,.711f,-.702f,.711f,0),Rib(-.626f,.852f,-.574f,.523f,.138f),
            Rib(-.473f,.937f,-.358f,.484f,.217f),Rib(-.239f,.942f,-.193f,.462f,.196f),
            Rib(.116f,.934f,.143f,.397f,.224f),Rib(.308f,.951f,.417f,.427f,.213f),
            Rib(.388f,1.046f,.578f,.616f,.182f),Rib(.427f,1.091f,.735f,.848f,.157f),
            Rib(.517f,1.106f,.708f,.941f,.105f),Rib(.55f,1.023f,.55f,1.023f,0));
        m.Pelt(start,-Z-Y*.59f,.048f);
        start=m.VertexCount;
        Limb(Russet,V(0,.746f,-.483f),V(.109f,.451f,-1.241f),V(.256f,.157f,-1.683f),X,
            t=>new Vector2(.14f,.143f)*Pow(Max(0,Sin(PI*t)),.54f)*(.75f+.59f*t),
            (t,a)=>Color.Lerp(Color.Lerp(C(0x665344),C(0xb0946c),.5f-.39f*Sin(a)),pale,Ramp(.807f,.952f,t+.069f*Sin(a*3))),34,27,11);
        m.Pelt(start,-Z-Y*.39f,.068f);
        start=m.VertexCount;
        Loft(Russet,12,34,32,(t,a)=>{
            float cheek=Ramp(.05f,-.29f,Sin(a)+.079f*Cos(a*6));
            var coat=Color.Lerp(rufous,gold,Ramp(.04f,.53f,t));
            var muzzle=Ramp(.56f,.86f,t)*Ramp(.44f,-.02f,Sin(a));
            return Color.Lerp(coat,pale,Max(cheek,muzzle));
        },
            Section(.375f,1.035f,0,0),Section(.457f,1.021f,.187f,.168f),Section(.57f,1.032f,.229f,.218f),
            Section(.67f,1.054f,.206f,.21f),Section(.76f,1.02f,.166f,.156f),
            Section(.847f,.988f,.116f,.109f),Section(.951f,.958f,.087f,.077f),Section(1.055f,.957f,.057f,.046f),
            Section(1.073f,.964f,0,0));
        m.Pelt(start,-Z-Y*.43f,.026f,2);
        start=m.VertexCount;
        Ellipse(V(0,.976f,1.049f),V(.057f,.035f,.04f),dark,Ink,16);
        m.BindJoint(start,12);
        for(int s=-1;s<=1;s+=2){
            var eye=V(s*.149f,1.073f,.778f);
            var outward=V(s*.628f,.083f,.844f);
            start=m.VertexCount;
            Ellipse(eye-outward*.013f,V(.049f,.029f,.016f),dark,Russet,14,Quaternion.LookRotation(outward));
            m.BindJoint(start,12);
            Eye(eye,outward,.033f,.026f,.013f,dark,C(0xb26a28),Russet,13);
            Bristle(eye+V(-.012f*s,-.018f,.017f),eye+V(-.022f*s,-.042f,.063f),
                V(.077f*s,1.006f,.907f),.0057f,C(0x503124),Russet,12);
            Bristle(V(0,.924f,1.051f),V(.072f*s,.903f,.991f),V(.102f*s,.922f,.871f),.005f,dark,Russet,12);
            for(int j=0;j<6;j++){
                var muzzle=V(s*(.075f+.0057f*j),.947f+.005f*(j%3),.97f-.014f*j);
                Bristle(muzzle,muzzle+V(.12f*s,.053f-.013f*j,.021f),muzzle+V(.206f*s,.051f-.031f*j,-.046f),
                    .0015f,j<3?dark:pale,Russet,12);
            }
            start=m.VertexCount;
            m.Coat(Russet,21,23,(t,a)=>{
                float edge=Sqrt(t)*(1-t)*2.46f;
                float v=-Sin(a);
                return V(s*(.101f+.082f*t)+.104f*edge*Cos(a),1.134f+.29f*t,
                    .544f-.103f*t+edge*(.071f*v-.059f*Max(0,v*v-.34f)));
            },(t,a)=>{
                float margin=Ramp(-.63f,-.33f,Sin(a));
                float tip=Ramp(.718f,1,t);
                var cup=Color.Lerp(C(0x604739),pale,.81f*Ramp(.27f,.92f,Abs(Cos(a))));
                return Color.Lerp(Color.Lerp(cup,Color.Lerp(gold,dark,Ramp(.03f,.79f,Sin(a))),margin),dark,tip);
            },14);
            m.Pelt(start,Y,.021f,2);
            for(int j=-1;j<=1;j+=2){
                int paw=m.VertexCount;
                bool back=j<0;
                float heel=back?-.528f:.342f;
                var q=V(.137f*s,0,heel);
                // The hock sits behind the heel and the stifle comes
                // forward under the belly. Use one continuous leg from
                // paw to hip so the ankle flexes without a seam.
                var leg=back?new[]{
                    Section(heel,.036f,0,0),Section(heel-.015f,.083f,.037f,.048f),
                    Section(-.598f,.218f,.034f,.043f),Section(-.613f,.259f,.045f,.058f),
                    Section(-.534f,.335f,.052f,.081f),Section(-.427f,.466f,.084f,.137f),
                    Section(-.419f,.585f,.111f,.178f),Section(-.448f,.728f,.103f,.178f),
                    Section(-.456f,.839f,.059f,.117f),Section(-.483f,.898f,0,0)
                }:new[]{
                    Section(heel,.028f,0,0),Section(heel-.021f,.073f,.039f,.043f),
                    Section(.309f,.145f,.033f,.045f),Section(.316f,.262f,.036f,.049f),
                    Section(.309f,.344f,.043f,.053f),Section(.269f,.445f,.054f,.07f),
                    Section(.274f,.542f,.079f,.105f),Section(.309f,.662f,.091f,.122f),
                    Section(.29f,.761f,.062f,.117f),Section(.253f,.875f,0,0)
                };
                m.Coat(Russet,33,17,(t,a)=>{
                    var k=CrossSection(leg,t);
                    float inner=Ramp(.54f,1,t);
                    return V(s*(.137f-.051f*inner)+Cos(a)*k.z,k.y,k.x-Sin(a)*k.w);
                },(t,a)=>{
                    var upper=Color.Lerp(back?C(0x947256):gold,rufous,.33f+.29f*Sin(a));
                    return Color.Lerp(dark,upper,Ramp(.292f,.664f,t-.032f*Sin(3*a)));
                });
                m.Pelt(paw,-Y-Z*.42f,.021f,3);
                Ellipse(q+Y*.045f+Z*.021f,V(.055f,.042f,.078f),dark,Russet);
                for(int k=-1;k<=1;k++){
                    var toe=q+V(k*.031f,.024f,.079f-.013f*Abs(k));
                    Ellipse(toe,V(.022f,.023f,.042f),C(0x482e23),Russet,9);
                    Bristle(toe+Z*.029f,toe+Z*.056f,toe+Z*.059f-Y*.014f,.007f,C(0x765946),Ink,0);
                }
                m.BindJoint(paw,15+(s==j?0:1));
            }
        }
    }
    void Owl(){
        var umber=C(0x403733);var cinnamon=C(0x715c49);var straw=C(0xcfc6b1);
        var chalk=C(0xebe5d9);
        int first=m.VertexCount;
        Limb(Plume,V(0,-.168f,-.316f),V(0,.223f,.158f),V(0,.782f,.11f),X,
            t=>new Vector2(.39f,.361f)*Pow(4*t*(1-t),.54f),(t,a)=>{
                float front=Ramp(-.018f,-.54f,Sin(a));
                float bands=Sin(16*a+.39f*Sin(t*23))+Cos(9*PI*t)*.34f;
                var back=Color.Lerp(umber,cinnamon,.51f+.33f*Sin(a*6));
                return Color.Lerp(back,Color.Lerp(chalk,cinnamon,Ramp(.18f,.92f,bands)),front);
            },32,48,20);
        m.Pelt(first,-Y-Z*.56f,.042f);
        for(int i=-4;i<=4;i++){
            var q=V(i*.036f,.184f,-.179f);
            Feather(Plume,20,q,q+V(.019f*i,-.138f,-.384f),V(i*.065f,-.104f,-.796f+.022f*Abs(i)),X*.083f,
                umber,i%2==0?straw:cinnamon,10);
        }
        first=m.VertexCount;
        Loft(Plume,21,32,31,(t,a)=>{
            float fleck=Sin(13*a+t*6)*Cos(t*39+a*5);
            return Color.Lerp(umber,Color.Lerp(cinnamon,chalk,Ramp(.29f,.76f,fleck)),.94f);
        },Section(-.194f,.711f,0,0),Section(-.098f,.719f,.261f,.221f),Section(.068f,.724f,.353f,.3f),
            Section(.234f,.731f,.355f,.293f),Section(.373f,.715f,.305f,.24f),Section(.476f,.739f,0,0));
        m.Pelt(first,Y*.44f-Z,.027f);
        for(int s=-1;s<=1;s+=2){
            var centre=V(.146f*s,.758f,.385f);
            int begin=m.VertexCount;
            var tilt=Quaternion.Euler(-6,19*s,-9*s);
            Ellipse(centre-Z*.028f,V(.18f,.181f,.083f),straw,Plume,20,tilt);
            Ellipse(centre,V(.163f,.151f,.068f),umber,Plume,19,tilt);
            m.BindJoint(begin,21);
            for(int j=0;j<23;j++){
                float a=j*Tau/23;
                var v=V(Cos(a),Sin(a),-.269f*Cos(a)*s);
                var side=V(-Sin(a),Cos(a),0);
                var rim=centre+v*.137f;
                Feather(Plume,21,rim-v*.069f+Z*.05f,rim+Z*.066f,rim+(.044f+.024f*Sin(a*31))*v+Z*.013f,side*.037f,
                    umber,Sin(a)<.32f && j%4==2?straw:cinnamon,6);
            }
            for(int j=0;j<4;j++){
                var brow=V(.025f*s,.812f+.014f*j,.457f-.011f*j);
                Feather(Plume,21,brow,V(.169f*s,.858f+.027f*j,.514f-.012f*j),
                    V(.304f*s,.917f+.012f*j,.289f),Y*.022f,j==3?straw:chalk,chalk);
            }
            Eye(centre+V(.003f*s,.019f,.066f),V(s*.243f,.045f,1),.065f,.058f,.024f,
                Dark,C(0xdaCA78),Plume,22);
            WingFan(s,23,V(.233f*s,.495f,.143f),1.297f,.737f,umber,cinnamon,straw);
            Talons(s,20,V(.132f*s,-.235f,.029f),.917f,C(0xb99252));
        }
        Limb(Ink,V(0,.806f,.425f),V(0,.762f,.571f),V(0,.626f,.491f),X,
            t=>new Vector2(.05f,.044f)*Sqrt(4*t*(1-t))*(1.19f-t),
            (t,a)=>Color.Lerp(C(0xc9b868),C(0x776035),t),13,11,21);
    }
}
