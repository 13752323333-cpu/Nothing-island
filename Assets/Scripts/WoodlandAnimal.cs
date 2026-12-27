using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal sealed partial class WoodlandAnimal : CreatureArt {
    // The two UV tags are a finish and a joint, read in ForestFriends.shader.
    const int Down=0,Moist=1,Spine=2,Glass=3,Glint=4,Amber=5,Bill=6;
    const int EyeLid=1,Throat=2,Hind=3,Wrist=4,Paw=6,Ear=7,Quill=8,
        Snout=9,Feelers=10,Foot=11,Shell=12,Wing=13,Fork=14;
    internal WoodlandAnimal(ForestMesh mesh,bool near):base(mesh,near){}
    internal void Make(int id){
        switch(id){
            case 0:Frog();break;
            case 1:Hedgehog();break;
            case 2:Snail();break;
            default:Swift();break;
        }
    }

    void Frog(){
        var olive=C(0x796b38);var moss=C(0x908757);var brown=C(0x593d2e);
        var mask=C(0x3e2e29);var belly=C(0xdcc69d);var lip=C(0xeadbb4);
        var bronze=C(0xb89a63);var toes=C(0x79644e);
        // Common frog. The entire back slopes up to the nose. The eye
        // ridges, tympana and jaw stripe share the same skin profile.
        var spine=new[]{
            Section(-.364f,.132f,0,0),Section(-.295f,.134f,.106f,.087f),
            Section(-.176f,.156f,.154f,.131f),Section(-.046f,.176f,.18f,.151f),
            Section(.061f,.213f,.189f,.147f),Section(.173f,.262f,.182f,.118f),
            Section(.247f,.293f,.158f,.09f),Section(.305f,.306f,.121f,.07f),
            Section(.352f,.31f,.07f,.049f),Section(.374f,.311f,0,0)
        };
        Vector3 Face(float t,float a){
            var r=CrossSection(spine,t);
            float v=Sin(a);
            float crest=1-Ramp(.01f,.17f,Abs(v-.692f));
            float jaw=1-Ramp(0,.145f,Abs(v+.29f));
            float bump=.009f*crest*Ramp(.1f,.26f,t)*(1-Ramp(.65f,.86f,t))-.004f*jaw*Ramp(.44f,.62f,t);
            return V((r.z+bump)*Cos(a),r.y+(r.w+bump)*v,r.x);
        }
        Color Skin(float t,float a){
            float v=Sin(a);
            var top=Color.Lerp(olive,moss,.51f+.33f*Sin(9*t-3*a));
            float ridge=1-Ramp(.019f,.138f,Abs(v-.691f));
            var tone=Color.Lerp(top,bronze,ridge);
            float eyeMask=Ramp(.423f,.54f,t)*(1-Ramp(.677f,.974f,t))*Ramp(-.32f,.19f,v)*(1-Ramp(.51f,.708f,v));
            tone=Color.Lerp(tone,mask,eyeMask);
            float band=Ramp(.454f,.592f,t)*(1-Ramp(.054f,.172f,Abs(v+.116f-.079f*Sin(t*19))));
            tone=Color.Lerp(tone,lip,band);
            tone=Color.Lerp(tone,mask,Ramp(.516f,.59f,t)*(1-Ramp(.023f,.134f,Abs(v+.304f))));
            return Color.Lerp(tone,belly,Ramp(-.37f,-.69f,v));
        }
        m.Coat(Moist,close?46:19,close?48:21,Face,Skin);
        int first=m.VertexCount;
        Ellipse(V(0,.182f,.14f),V(.148f,.088f,.108f),belly,Moist,17,Quaternion.Euler(-29,0,0));
        m.BindJoint(first,Throat);
        Color LimbSkin(float t,float a){
            float band=.31f*Sin(21*t+.67f*Sin(a))+.13f*Cos(36*t-1.6f*a);
            return Color.Lerp(moss,brown,Ramp(-.07f,.312f,band));
        }
        for(int s=-1;s<=1;s+=2){
            var side=X*s;
            var orbit=V(.112f*s,.344f,.203f);
            var outward=V(.768f*s,.138f,.626f).normalized;
            Ellipse(orbit,V(.064f,.071f,.082f),olive,Moist,18);
            var eye=V(.162f*s,.363f,.249f);
            Eye(eye,outward,.045f,.041f,.021f,mask,C(0xc39759),Moist,EyeLid);
            var drum=Face(.557f,s>0?.277f:PI-.277f);
            var tilt=Quaternion.LookRotation(V(.97f*s,.23f,.069f));
            Ellipse(drum,V(.039f,.037f,.01f),mask,Moist,15,tilt);
            if(close){
                Ellipse(drum+side*.003f,V(.031f,.028f,.009f),C(0x6d5841),Moist,14,tilt);
                var nostril=Face(.829f,s>0?.627f:PI-.627f);
                var rot=Quaternion.LookRotation(V(s*.45f,.63f,.73f));
                Ellipse(nostril,V(.016f,.008f,.005f),bronze,Moist,11,rot);
                Ellipse(nostril+rot*Z*.004f,V(.009f,.0047f,.003f),mask,Glass,10,rot);
                Bristle(eye+V(.017f*s,.003f,-.052f),eye+V(.023f*s,.087f,-.012f),
                    eye+V(-.037f*s,.007f,.044f),.0042f,bronze,Moist,0);
                for(int j=0;j<16;j++){
                    var spot=Face(.11f+.021f*j,(s==1?.486f:PI-.486f)+.25f*Sin(j*1.73f));
                    Pearl(spot,.004f+.003f*Abs(Sin(7*j)),j%4==0?brown:olive,Moist,6);
                }
            }
            // In the crouch the femur runs forward to the knee, the shin
            // doubles back and the heel reaches the ground behind the hip.
            first=m.VertexCount;
            var knee=V(.233f*s,.116f,.042f);var heel=V(.238f*s,.066f,-.302f);
            Limb(Moist,V(.081f*s,.16f,-.317f),V(.193f*s,.192f,-.095f),knee+Z*.018f,
                X,t=>new Vector2(.093f,.109f)*Sqrt(4*t*(1-t)),LimbSkin,20,17);
            Limb(Moist,knee+Z*.018f,V(.331f*s,.064f,-.126f),heel-Z*.031f,
                X,t=>new Vector2(.052f,.063f)*Pow(4*t*(1-t),.344f),LimbSkin,17,14);
            var pad=V(.289f*s,.028f,-.132f);
            Bud(Moist,heel-Z*.026f,heel+V(.039f*s,-.043f,.075f),pad+Z*.034f,X,.036f,.028f,brown,toes,13,12);
            for(int j=0;j<(close?5:3);j++){
                float u=j/(close?4f:2f);
                var toe=pad+V(s*(.092f-.112f*u),-.017f,.078f+.107f*Sin(u*2.61f));
                var mid=Vector3.Lerp(pad,toe,.56f)+V(s*.026f,.008f,-.03f);
                Bud(Moist,pad,mid,toe,X,.009f,.008f,brown,toes,8,7);
            }
            m.BindJoint(first,Hind);
            first=m.VertexCount;
            var elbow=V(.198f*s,.087f,.058f);var palm=V(.214f*s,.028f,.202f);
            Limb(Moist,V(.102f*s,.212f,.179f),V(.199f*s,.14f,.089f),elbow-Z*.024f,
                X,t=>new Vector2(.047f,.053f)*Pow(4*t*(1-t),.354f),LimbSkin,14,12);
            Limb(Moist,elbow-Z*.036f,V(.233f*s,.056f,.134f),palm+Z*.012f,
                X,t=>new Vector2(.036f,.034f)*Pow(4*t*(1-t),.36f),LimbSkin,13,12);
            Ellipse(palm,V(.034f,.019f,.041f),toes,Moist,10);
            for(int j=0;j<4;j++){
                float u=j/3f;
                var tip=palm+V(s*(.094f-.16f*u),-.021f,.057f+.074f*Sin(PI*u));
                var basePoint=palm+side*(.016f-.032f*u);
                Bud(Moist,basePoint,Vector3.Lerp(basePoint,tip,.41f)+Y*.012f,tip,X,.009f,.01f,toes,bronze,9,7);
                Pearl(tip,.006f,toes,Moist,7);
            }
            m.BindJoint(first,Wrist);
        }
    }
}
