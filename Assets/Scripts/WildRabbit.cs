using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// Living rabbits share this skeleton. The festival's upright wooden
// flower carrier keeps its own handles and the original basket pose.
internal sealed class WildRabbit : CreatureArt {
    const int Wool=-17,Leather=-18,Silk=-19;
    const int Trunk=46,Lid=47,Head=50,Tail=55,Nose=56;
    readonly Color back,flank,ivory,edge,pad;
    static readonly Color Soot=C(0x3b291f),Sepia=C(0x563722),Whisker=C(0xeee3d0);
    internal WildRabbit(ForestMesh mesh,bool white=false):base(mesh,true){
        back=C(white?0xc9beae:0x665548);
        flank=C(white?0xe6e1d7:0xa48461);
        ivory=C(white?0xfffcf5:0xf3e3c9);
        edge=C(white?0x928478:0x604634);
        pad=C(white?0xddaaa1:0x825046);
    }
    static float Ease(float a,float b,float x)=>SmoothStep(0,1,InverseLerp(a,b,x));
    Color Fur(float normal,float t){
        var coat=Color.Lerp(flank,back,Ease(-.05f,.84f,normal));
        return Color.Lerp(ivory,coat,Ease(-.57f,-.13f,normal+.08f*Cos(t*8)));
    }
    // Follow the spine from croup to brisket. The deep pelvis, narrower
    // shoulders and tucked waist flow into each other without sphere seams.
    internal void Build(){
        int first=m.VertexCount;
        TrunkSkin(Wool,Trunk,46,38,(t,a)=>{
            float v=Sin(a);
            var fur=Fur(v,t);
            float bib=Ease(.46f,.87f,t)*Ease(-.18f,-.64f,v);
            float nape=Ease(.55f,.88f,t)*Ease(-.37f,.25f,v);
            return Color.Lerp(Color.Lerp(fur,flank,nape),ivory,bib);
        },Rib(-.474f,.222f,-.474f,.222f,0),Rib(-.422f,.356f,-.41f,.108f,.143f),
            Rib(-.295f,.434f,-.277f,.047f,.213f),Rib(-.169f,.465f,-.1f,.033f,.216f),
            Rib(-.032f,.482f,.076f,.051f,.189f),Rib(.055f,.479f,.197f,.109f,.168f),
            Rib(.114f,.508f,.283f,.213f,.149f),Rib(.139f,.566f,.319f,.369f,.127f),
            Rib(.156f,.599f,.33f,.521f,.113f),Rib(.228f,.593f,.228f,.593f,0));
        m.Pelt(first,-Z-Y*.65f,.023f);
        first=m.VertexCount;
        Limb(Wool,V(0,.19f,-.39f),V(0,.153f,-.516f),V(0,.245f,-.548f),X,
            t=>new Vector2(.061f,.059f)*Sqrt(4*t*(1-t)),
            (t,a)=>Color.Lerp(ivory,back,Ease(.36f,.91f,Sin(a))),13,19,Tail);
        m.Pelt(first,Y-Z,.029f);
        for(int i=-1;i<=1;i+=2){Leg(i,true);Leg(i,false);}
        Face();
    }
    void Leg(int s,bool front){
        int joint=(front?51:53)+(s>0?1:0);
        int start=m.VertexCount;
        float outside=s*(front?.078f:.151f);
        if(front){
            Limb(Wool,V(s*.087f,.391f,.14f),V(s*.099f,.192f,.154f),V(outside,.01f,.231f),X,
                t=>new Vector2(.076f-.047f*t,.109f-.075f*t)*Pow(4*t*(1-t),.26f),
                (t,a)=>Color.Lerp(flank,ivory,t),17,16,joint);
        }else{
            Limb(Wool,V(s*.106f,.386f,-.343f),V(s*.158f,.176f,-.212f),V(s*.137f,.028f,-.117f),X,
                t=>new Vector2(.105f,.195f)*Sqrt(4*t*(1-t)),
                (t,a)=>Color.Lerp(back,Color.Lerp(flank,ivory,Ease(.58f,.98f,t)),.29f+.69f*t),22,25,joint);
            Limb(Wool,V(outside,.209f,-.174f),V(s*.189f,.119f,-.298f),V(outside,.017f,-.313f),X,
                t=>new Vector2(.058f,.075f)*Sqrt(4*t*(1-t)),
                (t,a)=>Color.Lerp(flank,ivory,t),12,14,joint);
        }
        m.Pelt(start,-Y-Z*.31f,.014f,2);
        start=m.VertexCount;
        var foot=V(outside,.03f,front?.252f:-.183f);
        var len=front?.086f:.152f;
        Limb(Wool,foot-Z*len,foot+Y*(front?.009f:.014f),foot+Z*len,X,
            t=>new Vector2(front?.041f:.053f,front?.032f:.036f)*Sqrt(4*t*(1-t)),
            (t,a)=>Color.Lerp(ivory,flank,.34f+.31f*Sin(a)-t*.31f),14,15,joint);
        for(int j=-1;j<=1;j++){
            var toe=foot+V(.022f*j,-.012f,len-.01f-.007f*Abs(j));
            Ellipse(toe,V(.014f,.018f,.025f),ivory,Wool,9);
            Stem(toe,toe+Z*.022f,toe+Z*.031f-Y*.009f,.005f,.001f,edge,Leather,5);
        }
        m.BindJoint(start,joint);
    }
    void Face(){
        int start=m.VertexCount;
        var skull=new[]{
            Section(.102f,.538f,0,0),Section(.142f,.536f,.098f,.102f),
            Section(.215f,.54f,.132f,.129f),Section(.298f,.539f,.145f,.14f),
            Section(.373f,.529f,.14f,.121f),Section(.446f,.501f,.112f,.092f),
            Section(.493f,.474f,.081f,.067f),Section(.522f,.465f,.059f,.044f),Section(.539f,.47f,0,0)
        };
        m.Coat(Wool,36,40,(t,a)=>{
            var r=CrossSection(skull,t);
            float cleft=Ease(.64f,.93f,t)*Ease(-.19f,-.79f,Sin(a));
            return V(Cos(a)*r.z,r.y+r.w*Sin(a),r.x-.014f*cleft*Exp(-33*Cos(a)*Cos(a)));
        },(t,a)=>{
            float side=Sin(a);
            var tint=Fur(side,t);
            float circle=Pow((t-.51f)/.163f,2)+Pow((side-.198f)/.489f,2);
            tint=Color.Lerp(tint,ivory,.78f*(1-Ease(.41f,1.12f,circle)));
            tint=Color.Lerp(tint,edge,.63f*Ease(.81f,.99f,t));
            return Color.Lerp(tint,ivory,Ease(.58f,.78f,t)*Ease(-.38f,-.72f,side));
        },Head);
        m.Pelt(start,-Z-Y*.26f,.012f,2);
        for(int s=-1;s<=1;s+=2){
            int joint=s==1?49:48;
            Ear(s,joint);
            var normal=V(.941f*s,.182f,.34f).normalized;
            var eye=V(.134f*s,.552f,.38f);
            Eye(eye,normal,.032f,.029f,.012f,Soot,Sepia,Wool,Lid);
            var rim=Quaternion.LookRotation(normal);
            Bristle(eye+rim*V(-.034f,.006f,.002f),eye+rim*V(0,.049f,.005f),
                eye+rim*V(.034f,.005f,.001f),.0023f,Soot,Leather,Lid);
            for(int i=0;i<7;i++){
                var root=V(s*(.072f-.0046f*(i%4)),.485f-.0071f*i,.486f+.008f*(i%4));
                var bend=root+V(s*(.089f+i*.009f),.018f-.007f*i,.064f);
                var tip=root+V(s*(.158f+i*.012f),.045f-.027f*i,-.046f+.016f*i);
                Bristle(root,bend,tip,.00084f,i%3==0?edge:Whisker,Silk,Head);
            }
            Bristle(V(0,.449f,.528f),V(.021f*s,.437f,.522f),V(.047f*s,.436f,.501f),
                .0017f,Soot,Leather,Head);
        }
        start=m.VertexCount;
        var muzzle=V(0,.478f,.535f);
        Ellipse(muzzle,V(.022f,.012f,.011f),pad,Leather,14);
        for(int s=-1;s<=1;s+=2){
            var nostril=muzzle+V(s*.011f,.001f,.008f);
            Stem(nostril+Y*.006f,nostril-Z*.003f,nostril+V(-s*.004f,-.009f,0),
                .0034f,.0013f,Soot,Leather);
        }
        Stem(muzzle+Z*.011f,muzzle+V(0,-.022f,.003f),muzzle+V(0,-.029f,-.006f),
            .0021f,.0017f,edge,Leather);
        m.BindJoint(start,Nose);
    }
    void Ear(int s,int joint){
        int first=m.VertexCount;
        // Concave pinna, rolled rim, thin translucent canal and a dark tip.
        void Pinna(bool lining){
            m.Coat(lining?Leather:Wool,28,28,(t,a)=>{
                float u=lining?.103f+.821f*t:t;
                float spread=Sin(PI*t);
                float r=Sqrt(Max(0,spread));
                float h=s==1?.307f:.29f;
                float x=s*(.061f+(s>0?.045f:.094f)*u+.009f*Sin(PI*u));
                float z=.221f-.109f*u-.023f*Sin(PI*u);
                float v=Cos(a)*r;
                float canal=-.019f*Sin(a)*r-.019f*(1-v*v)*r;
                float width=lining?.048f:.065f;
                float depth=lining?.0036f-.003f*r*Sin(a)+.011f*v*v:canal;
                return V(x+v*width,.589f+h*u-s*.014f*v,z+depth);
            },(t,a)=>{
                var tint=lining?Color.Lerp(pad,ivory,.57f+.27f*Cos(a*2)):Color.Lerp(back,ivory,.44f+.29f*Sin(a));
                return Color.Lerp(tint,edge,Ease(.82f,.99f,t)*(lining?.24f:.96f));
            },joint);
        }
        Pinna(false);m.Pelt(first,Y,.008f,3);Pinna(true);
    }
}
