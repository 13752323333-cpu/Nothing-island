using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal sealed partial class WoodlandAnimal : CreatureArt {
    // The two UV tags are a finish and a joint, read in ForestFriends.shader.
    const int Down=0,Moist=1,Spine=2,Glass=3,Glint=4,Amber=5,Bill=6;
    const int EyeLid=1,Throat=2,Hind=3,Wrist=4,Leaf=5,Paw=6,Ear=7,Quill=8,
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
        var back=C(0x329657);var lime=C(0x91c949);var cheek=C(0xb4d153);
        var sea=C(0x125451);var belly=C(0xf4eb9e);var toe=C(0xf2a637);
        // A single pear-shaped back with a pale flank seam.
        Limb(Moist,V(0,.16f,-.344f),V(0,.218f,-.043f),V(0,.241f,.273f),X,
            t=>new Vector2(.257f,.192f)*Sqrt(4*t*(1-t)),
            (t,a)=>Color.Lerp(belly,Color.Lerp(back,lime,t),SmoothStep(0,1,InverseLerp(-.48f,-.11f,Sin(a)))),
            18,28);
        // The jaw flattens at the nose and rises towards the corners.
        var head=V(0,.286f,.131f);
        Vector3 Face(float t,float a){
            float h=Cos(PI*t);
            float x=Cos(a)*Sin(PI*t),y=Sin(a)*Sin(PI*t);
            return head+V(.303f*x,.155f*y-.025f*h*h+.018f*x*x,-.247f*h);
        }
        m.Coat(Moist,close?26:12,close?38:16,Face,(t,a)=>{
            float f=Sin(a);
            var tint=Color.Lerp(cheek,C(0x61bc4e),.5f+.46f*f);
            float band=1-SmoothStep(0,1,InverseLerp(.044f,.39f,Abs(f-.21f)));
            tint=Color.Lerp(tint,C(0x267448),band*(1-SmoothStep(0,1,InverseLerp(.47f,.81f,t))));
            return Color.Lerp(belly,tint,SmoothStep(0,1,InverseLerp(-.46f,-.134f,f)));
        });
        int throat=m.VertexCount;
        Ellipse(V(0,.154f,.176f),V(.206f,.132f,.172f),belly,Moist,20);
        m.BindJoint(throat,Throat);
        Vector3 Lip(float s){
            float y=-.253f+.261f*s*s;
            float x=.83f*s;
            float f=Sqrt(1-y*y-x*x);
            return head+V(.304f*x,.156f*y-.025f*f*f+.018f*x*x,.249f*f);
        }
        for(int s=-1;s<=1;s+=2){
            var side=X*s;
            var eye=head+side*.169f+V(0,.108f,.072f);
            Ellipse(eye,V(.115f,.129f,.121f),lime,Moist,18);
            var facing=V(.31f*s,.082f,.963f).normalized;
            Eye(eye+facing*.087f,facing,.085f,.089f,.045f,sea,C(0xf9ab32),Moist,EyeLid);
            if(close){
                var nostril=head+V(.079f*s,.023f,.222f);
                Ellipse(nostril,V(.022f,.015f,.012f),cheek,Moist);
                Ellipse(nostril+Z*.009f,V(.011f,.007f,.008f),sea,Moist,9);
                Ellipse(head+V(.214f*s,.01f,.17f),V(.034f,.014f,.008f),C(0xe7a147),Moist,13,Quaternion.Euler(0,s*45,0));
                for(int k=0;k<4;k++){
                    float t=.26f+.102f*k;
                    var q=V(.188f*s*Sin(PI*t),.189f+.146f*Sin(PI*t),-.344f+.62f*t);
                    Pearl(q,.018f+.013f*(k%2),k==2?cheek:back,Moist);
                }
            }
            int leg=m.VertexCount;
            Ellipse(V(.241f*s,.141f,-.126f),V(.151f,.137f,.216f),back,Moist,19,Quaternion.Euler(13,0,s*12));
            Bud(Moist,V(.296f*s,.118f,-.274f),V(.432f*s,.073f,-.07f),V(.26f*s,.056f,.112f),X,
                .071f,.067f,back,lime,12,12);
            for(int i=0;i<(close?3:2);i++){
                var tip=V(s*(.319f+i*.048f),.026f,-.326f+i*.057f);
                var heel=V(.315f*s,.054f,-.151f);
                Stem(heel,heel-Z*.098f,tip,.019f,.011f,lime,Moist);
                Pearl(tip,.019f,toe,Moist);
            }
            m.BindJoint(leg,Hind);
            int arm=m.VertexCount;
            var elbow=V(.246f*s,.106f,.114f);var palm=V(.215f*s,.041f,.259f);
            Stem(V(.191f*s,.247f,.145f),elbow+side*.046f,elbow,.061f,.045f,back,Moist,10);
            Bud(Moist,elbow+V(0,.037f,-.026f),V(.26f*s,.057f,.15f),palm+Z*.058f,X,.057f,.052f,lime,cheek,11,10);
            Ellipse(palm,V(.059f,.031f,.059f),cheek,Moist);
            for(int i=-1;i<=1;i++){
                var tip=palm+V(s*(i*.085f+.011f),-.019f,.094f-.026f*Abs(i));
                Stem(palm,palm+V(s*i*.047f,.016f,.044f),tip,.017f,.011f,C(0xe2cc59),Moist);
                Ellipse(tip,V(.025f,.016f,.027f),toe,Moist,10);
            }
            m.BindJoint(arm,Wrist);
        }
        int n=close?18:8;
        for(int j=0;j<n;j++){
            float s=j*2f/n-1;
            Stem(Lip(s),Lip(s+1f/n),Lip(s+2f/n),.0037f,.0037f,C(0x654125),Moist,5);
        }
        // A yellow leaf caught on the crown. Its stalk follows a hop.
        int leaf=m.VertexCount;
        var stem=V(0,.4f,.066f);
        Stem(stem,V(.028f,.512f,.025f),V(.09f,.535f,-.093f),.009f,.004f,Gold,Bill);
        m.Vane(stem+Y*.043f,V(.158f,.096f,-.24f),V(.072f,0,.046f),Y*.093f,C(0xf29625),C(0xffdf57),Bill);
        m.BindJoint(leaf,Leaf);
    }
}
