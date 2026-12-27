using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// Fawn proportions. The spine, face and each cannon bone have independent
// longitudinal profiles. Spots follow the hide, even while the neck bends.
internal sealed class VelvetDeer : CreatureArt {
    const int Hide=-1,Nose=-4,Ear=-6,Spots=-7;
    const int Lid=1,Flick=2,Brush=3,Head=8;
    static readonly Color Chestnut=C(0x574337),Fawn=C(0x906043),Sun=C(0xc09369),
        Flax=C(0xd0ad89),Milk=C(0xeee1c8),Cocoa=C(0x2a211e),Blush=C(0xc7a990);
    internal VelvetDeer(ForestMesh mesh):base(mesh,true){}
    static Color Belly(Color baseCoat,float side,float front){
        var tint=Color.Lerp(Sun,baseCoat,.48f+.51f*side);
        return Color.Lerp(tint,Milk,SmoothStep(0,1,(-side-.49f+front)*4.65f));
    }
    internal void Build(){
        int first=m.VertexCount;
        TrunkSkin(Spots,0,56,39,(t,a)=>{
            float side=Sin(a);
            var coat=Color.Lerp(Fawn,Chestnut,Ramp(.08f,.94f,side)*.88f);
            return Belly(coat,side,Ramp(.39f,.98f,t)*.143f);
        },Rib(-.712f,1.028f,-.712f,1.028f,0),
            Rib(-.637f,1.197f,-.599f,.839f,.151f),Rib(-.491f,1.272f,-.363f,.791f,.219f),
            Rib(-.283f,1.273f,-.179f,.789f,.226f),Rib(-.038f,1.259f,.071f,.724f,.215f),
            Rib(.167f,1.25f,.316f,.707f,.22f),Rib(.286f,1.264f,.468f,.762f,.208f),
            Rib(.346f,1.362f,.563f,.927f,.158f),Rib(.383f,1.469f,.616f,1.103f,.131f),
            Rib(.412f,1.565f,.655f,1.304f,.115f),Rib(.461f,1.599f,.641f,1.515f,.122f),
            Rib(.543f,1.596f,.543f,1.596f,0));
        m.Pelt(first,-Z-Y*.53f,.019f);
        for(int s=-1;s<=1;s+=2){
            LowerLeg(s,true);
            LowerLeg(s,false);
        }
        int tail=m.VertexCount;
        Bud(Hide,V(0,1.132f,-.572f),V(0,1.037f,-.71f),V(0,.972f,-.78f),X,.077f,.074f,Chestnut,Sun,13,12);
        Bud(Hide,V(0,1.012f,-.598f),V(0,.974f,-.71f),V(0,.938f,-.764f),X,.068f,.059f,Flax,Snow,11,12);
        m.Pelt(tail,-Y-Z,.032f,2);
        m.BindJoint(tail,Brush);
        Face();
    }
    void LowerLeg(int s,bool fore){
        float x=s*(fore?.137f:.148f),z=fore?.349f:-.589f;
        var line=new[]{
            Section(.033f,z+.031f,.026f,.036f),Section(.097f,z,.038f,.048f),
            Section(.175f,z-.017f,.041f,.046f),Section(.321f,z+(fore?-.012f:-.046f),.032f,.039f),
            Section(.467f,z+(fore?.014f:-.064f),.039f,.049f),
            Section(.531f,z+(fore?.011f:-.054f),.047f,.067f),
            Section(.664f,z+(fore?-.028f:.051f),.06f,fore?.066f:.112f),
            Section(.767f,z+(fore?-.055f:.127f),.076f,fore?.107f:.162f),
            Section(.93f,z+(fore?-.026f:.156f),fore?.097f:.114f,fore?.134f:.193f),
            Section(1.053f,z+(fore?-.021f:.127f),.086f,.109f),
            Section(1.119f,z+(fore?-.031f:.096f),0,0)
        };
        int first=m.VertexCount;
        m.Coat(Hide,32,16,(t,a)=>{
            var r=CrossSection(line,t);
            return V(x*(1-.36f*Ramp(.826f,1.109f,r.x))+r.z*Cos(a),r.x,r.y-r.w*Sin(a));
        },(t,a)=>Color.Lerp(Color.Lerp(Cocoa,Flax,SmoothStep(0,1,t*6.3f)),
            Belly(Fawn,Cos(a)*s,.01f),SmoothStep(0,1,(t-.25f+.052f*Cos(a)*s)*3.39f)));
        for(int h=-1;h<=1;h+=2){
            m.Coat(Nose,10,12,(t,a)=>{
                float w=Pow(Max(0,4*t*(1-t)),.32f)*(1.164f-.495f*t);
                return V(x+h*(.021f+.004f*Sin(a))+Cos(a)*.025f*w,
                    .09f*t,z+.052f-.06f*t-Sin(a)*.067f*w);
            },(t,a)=>Color.Lerp(Dark,C(0x874638),t*.73f));
        }
        m.BindJoint(first,(fore?6:4)+(s>0?1:0));
    }
    void Face(){
        // A young deer has a narrow, sloping forehead, long nasal bridge
        // and a darker bare muzzle. The eyes sit on the sides of the head.
        int start=m.VertexCount;
        Loft(Hide,Head,40,36,(t,a)=>{
            float side=Sin(a);
            var tone=Color.Lerp(Fawn,Chestnut,Ramp(.07f,.83f,side));
            tone=Color.Lerp(tone,Milk,Ramp(.19f,.53f,t)*Ramp(-.32f,-.77f,side));
            float ring=1-Ramp(.09f,.31f,Abs(t-.51f)*1.4f+Abs(side-.21f)*.63f);
            tone=Color.Lerp(tone,Flax,ring*.8f);
            return Color.Lerp(tone,C(0x413833),Ramp(.73f,.98f,t)*Ramp(-.66f,.62f,side));
        },
            Section(.353f,1.533f,0,0),Section(.404f,1.531f,.111f,.13f),
            Section(.491f,1.553f,.152f,.173f),Section(.581f,1.55f,.171f,.181f),
            Section(.677f,1.525f,.149f,.157f),Section(.752f,1.492f,.12f,.124f),
            Section(.828f,1.451f,.093f,.092f),Section(.898f,1.443f,.076f,.072f),Section(.951f,1.444f,0,0));
        m.Pelt(start,-Z-Y*.31f,.017f,2);
        start=m.VertexCount;
        Ellipse(V(0,1.465f,.929f),V(.077f,.043f,.041f),C(0x292327),Nose,18);
        m.BindJoint(start,Head);
        for(int s=-1;s<=1;s+=2){
            var eye=V(s*.141f,1.555f,.686f);
            var outwards=V(s*.89f,.131f,.446f);
            Eye(eye,outwards,.044f,.033f,.016f,Cocoa,C(0x583626),Hide,Lid);
            Bristle(eye+V(s*.016f,.005f,-.038f),eye+V(s*.012f,.052f,0),
                eye+V(s*-.019f,.005f,.042f),.0031f,Cocoa,Hide,Lid);
            Bristle(eye+V(-s*.006f,-.011f,.028f),eye+V(-s*.012f,-.021f,.046f),
                eye+V(-s*.022f,-.031f,.057f),.006f,Cocoa,Hide,Head);
            start=m.VertexCount;
            var nostril=V(s*.048f,1.47f,.96f);
            Ellipse(nostril,V(.018f,.009f,.007f),C(0x100e14),Nose,11,Quaternion.Euler(0,s*31,s*34));
            Bristle(V(0,1.418f,.948f),V(s*.076f,1.393f,.914f),V(s*.091f,1.417f,.833f),.0039f,Cocoa,Hide,0);
            for(int j=0;j<5;j++){
                var root=V(s*(.069f+.0046f*j),1.444f-.007f*j,.892f-.018f*j);
                Bristle(root,root+V(s*.034f,-.006f,.03f),root+V(s*.061f,-.013f-j*.011f,.013f),
                    .00089f,Flax,Hide,0);
            }
            m.BindJoint(start,Head);
            Pinna(s);
        }
    }
    void Pinna(int s){
        int start=m.VertexCount;
        Vector3 EarPoint(float t,float a){
            float w=Pow(Max(0,Sin(t*PI)),.73f),u=Cos(a),v=Sin(a);
            return V(s*(.092f+.177f*t-.078f*w*u),1.614f+.351f*t+.048f*w*u,
                .524f-.061f*t+w*(s*.034f*v-.049f*(1-u*u)+.017f*Pow(Abs(u),4)));
        }
        m.Coat(Ear,25,26,EarPoint,(t,a)=>{
            float hem=Ramp(.59f,.95f,Abs(Cos(a)));
            var skin=Sin(a)*s<=0?Color.Lerp(Fawn,Chestnut,t):
                Color.Lerp(Color.Lerp(C(0x665045),Blush,t),Milk,hem);
            return Color.Lerp(skin,Cocoa,Ramp(.76f,.995f,t));
        },Flick);
        m.Pelt(start,V(s*.47f,1,.36f),.023f,2);
    }
}
