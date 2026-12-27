using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal sealed partial class ReefAnimal {
    void Ray(){
        var plum=C(0x512e6d);var rose=C(0xca4f81);var petal=C(0xffb7c1);
        var lace=C(0xffddbd);var dusk=C(0x30284d);
        // One foil from tip to tip. The centre of pressure sits ahead of
        // the chord midpoint and the leading edge rolls around the snout.
        Vector3 Foil(float x,float a){
            float f=Abs(x);
            float chord=Pow(Max(0,1-f*f),.72f)*(1.25f-.77f*f+.109f*Exp(-37*f*f)+.033f*Sin(f*PI*3.5f));
            float thickness=(.072f+.247f*Exp(-16.8f*x*x))*(1-f*f);
            float z=chord*Cos(a)-.142f-.46f*f*f+.071f*f*Sin(4*f*PI)*Max(0,-Cos(a));
            float y=.187f*Sin(f*PI)-.091f*f+.058f*(1-f)*Cos(a);
            return V(x*2.47f,y+thickness*Sin(a)*(1.039f+.29f*Cos(a)),z);
        }
        Color Pattern(float t,float a){
            float u=Abs(Cos(t*PI));
            var top=Mix(dusk,plum,.5f+.39f*Sin(16*u+3*Cos(a)));
            top=Mix(top,rose,.88f*Blend(.41f,.98f,u));
            top=Mix(top,petal,.26f*Exp(-82*u*u));
            float rim=1-Blend(.03f,.23f,Abs(Sin(a)));
            return Mix(Mix(C(0xd9b9b5),top,Blend(-.25f,.12f,Sin(a))),lace,rim);
        }
        m.Coat(Wing,close?64:30,close?44:19,(t,a)=>Foil(-Cos(PI*t),a),Pattern,-32-Armor);
        Cord(Wing,t=>V(.147f*t*Sin(t*5),-.096f+.28f*t*t,-1.053f-2.51f*t),X,
            t=>.117f*Pow(1-t,1.9f)+.018f,(t,a)=>Mix(plum,petal,t),34,11);
        for(int s=-1;s<=1;s+=2){
            var temple=V(s*.383f,.239f,.716f);
            var normal=V(s*.714f,.62f,.7f);
            Ellipse(temple,V(.157f,.138f,.183f),plum,Wing,14);
            Lens(temple+normal*.092f,normal,.103f,C(0xe7a04e),Wing,.87f);
            // Cephalic fins roll inward as open scoops. The curled edge
            // remains distinct from the mouth in profile and from below.
            Vector3 Curl(float u,float t){
                float a=Lerp(-.24f,4.56f-.77f*t,u);
                float roll=.138f*(1-.51f*t)*(1-.23f*u);
                return V(s*(.349f+.086f*Sin(.88f*PI*t)+roll*Cos(a)),
                    .036f-.175f*Sin(PI*t)+.115f*t+.82f*roll*Sin(a),
                    .859f+.681f*t-.123f*t*Pow(2*u-1,2));
            }
            m.Web(Wing,close?18:8,close?21:9,Curl,(u,t)=>
                Mix(Mix(dusk,rose,t*.55f),lace,Blend(.206f,.777f,u)*.93f));
            if(close)Cord(Wing,t=>Curl(.012f,t),X,t=>.018f*BellCurve(t),(t,a)=>petal,19,6);
            if(!close)continue;
            for(int j=0;j<5;j++){
                float f=.102f+.012f*j;
                Cord(Wing,t=>Foil(s*(f+.081f*t),5.27f-.099f*j+.077f*Sin(t*PI))-Y*.004f,
                    Y,t=>.011f*BellCurve(t),(t,a)=>dusk,10,5);
            }
            for(int j=0;j<12;j++){
                float f=.181f+.061f*j;
                var point=Foil(s*f,.514f+.21f*Sin(j*.75f));
                Ellipse(point,V(.039f,.009f,.069f)*(1-.46f*f+.21f*Cos(1.58f*j)),j%3==0?petal:lace,Wing,9);
            }
            // The flowers and their border follow the wave on the flippers.
            for(int j=0;j<3;j++){
                float x=.219f+.211f*j,angle=j==1?1.44f:1.83f;
                var centre=Foil(s*x,angle);
                float radius=j==1?.215f:.148f;
                for(int k=0;k<5;k++){
                    float a=k*Tau/5+j;
                    var d=Rad(a);
                    var tip=Foil(s*(x+d.x*radius/2.47f),angle-d.z*(.148f+.092f*j));
                    Bud(Wing,centre,Vector3.Lerp(centre,tip,.53f)+Y*.032f,tip,Y,.019f,radius*.289f,
                        rose,petal,11,8);
                }
                Pearl(centre+Y*.015f,radius*.231f,lace,Wing,9);
            }
        }
        Cord(Wing,t=>V((t-.5f)*.623f,-.115f+.048f*Cos((t-.5f)*PI),1.144f-.081f*Pow(2*t-1,2)),
            Y,t=>.019f*BellCurve(t),(t,a)=>dusk,16);
    }

    void Turtle(){
        var bark=C(0x404137);var belly=C(0xe2c786);var jade=C(0x49825c);
        var moss=C(0x557243);var loam=C(0x9b6b32);var shell=C(0xb1934a);
        var spot=C(0xf0c76a);var light=C(0xffd677);
        Vector3 Dome(float t,float a){
            float u=PI*t;
            float x=Sin(u)*Cos(a),z=-Cos(u),h=Sin(u)*Sin(a);
            float width=.96f+.071f*z;
            return V(x*width,h*(h>0?.629f:.312f)-.026f+.054f*z,1.27f*z);
        }
        Color Plates(float t,float a){
            float h=Sin(a);float x=Abs(Sin(PI*t)*Cos(a));
            var hue=Mix(loam,moss,.62f+.36f*Sin(t*24+5*x));
            return Mix(belly,hue,Blend(-.31f,.14f,h));
        }
        m.Coat(Body,close?44:21,close?48:22,Dome,Plates,-32-Armor);
        // Twenty four raised marginal scutes overlap the seam of the carapace.
        int edge=close?24:12;
        for(int j=0;j<edge;j++){
            float v=j*Tau/edge;
            Vector3 Rim(float f){
                float a=v+(f-.5f)*Tau/edge*1.27f;
                return V(Cos(a)*(.941f+.066f*Sin(a)),.01f+.056f*Sin(a),1.247f*Sin(a));
            }
            Cord(Body,Rim,Y,t=>(close?.068f:.053f)*(.77f+.24f*BellCurve(t)),
                (t,a)=>Mix(j%2==0?bark:shell,spot,.12f+.42f*Sin(t*PI)),8,8,1.05f);
        }
        int headStart=m.VertexCount;
        Limb(Body,Z*.73f,V(0,-.046f,1.17f),V(0,.126f,1.57f),X,
            t=>new Vector2(.281f,.284f)*BellCurve(t),(t,a)=>Mix(belly,jade,Sin(a)+.51f),14,15);
        var head=V(0,.087f,1.424f);
        Limb(Body,head-Z*.51f,head+Y*.033f,head+Z*.483f,X,
            t=>new Vector2(.422f,.363f)*BellCurve(t)*(1.083f-.21f*t),
            (t,a)=>Mix(belly,jade,Blend(-.57f,.04f,Sin(a))),19,23);
        m.ReefBand(headStart,6);
        var beak=head+V(0,-.049f,.366f);
        Ellipse(beak,V(.268f,.116f,.181f),belly,Body,24);
        Ellipse(beak+V(0,-.086f,-.009f),V(.241f,.082f,.163f),shell,Body,21);
        if(close)Cord(Body,t=>{
            float a=(t-.5f)*3.23f;
            return beak+V(Sin(a)*.257f,-.05f+.037f*Sin(a)*Sin(a),.166f*Cos(a));
        },Y,t=>.011f*BellCurve(t),(t,a)=>bark,38,7);
        Bud(Body,-Z*.92f,-Z*1.32f-Y*.22f,-Z*1.43f-Y*.18f,X,.137f,.109f,moss,jade);
        for(int s=-1;s<=1;s+=2){
            var pupil=head+V(s*.308f,.102f,.239f);
            var gaze=V(s,.28f,.61f).normalized;
            Lens(pupil,gaze,.086f,C(0xa4773a),Body,.896f);
            if(close){
                var brow=Quaternion.LookRotation(gaze);
                Cord(Body,t=>pupil+brow*V(.109f*Cos(PI*t),.093f*Sin(PI*t),.004f),
                    gaze,t=>.032f*BellCurve(t),(t,a)=>Mix(bark,jade,.4f+.37f*Cos(a)),21,8);
                Pearl(beak+V(s*.081f,.073f,.128f),.019f,bark,Body,10);
                var first=m.VertexCount;
                for(int j=0;j<7;j++){
                    float f=j/6f;
                    var c=Dome(.254f+.49f*f,s==1?.476f:PI-.476f);
                    Ellipse(c,V(.063f,.027f,.057f),light,Body,9);
                }
                m.ReefBand(first,Glow);
            }
            Vector3 Front(float t)=>V(s*(.626f+1.429f*Sin(t*1.54f)),-.143f-.107f*t+.109f*Sin(PI*t),
                .649f+.163f*Sin(PI*t)-1.48f*t*t);
            Vector3 Back(float t)=>V(s*(.391f+.497f*t),-.146f+.169f*t-.104f*Sin(PI*t),-.687f-.898f*t);
            Color Paddle(float t,float a){
                var hue=Mix(belly,Mix(jade,moss,t),Blend(-.68f,.34f,Cos(a)));
                return Mix(hue,spot,.52f*(1-Blend(.038f,.147f,Abs(Cos(a)))));
            }
            Cord(Wing,Front,Y,t=>.128f*BellCurve(t)*(1.23f-.71f*t),Paddle,37,20,2.34f,Fin);
            Cord(Wing,Back,Y,t=>.109f*BellCurve(t),Paddle,16,12,2.03f,Fin);
        }
    }
}
