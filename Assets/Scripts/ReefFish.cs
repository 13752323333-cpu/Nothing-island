using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal sealed partial class ReefAnimal {
    void Fish(bool leaf,bool fry){
        bool copper=!leaf && !fry;
        float w=fry?.103f:leaf?.133f:.226f,h=fry?.157f:leaf?.432f:.649f;
        float front=fry?.439f:leaf?.949f:1.071f, back=fry?.417f:leaf?.919f:.87f;
        var deep=leaf?C(0x07544c):fry?Mix(Teal,weed,.39f):C(0xb9581a);
        var flank=leaf?C(0x5dac54):fry?Mix(Mint,accent,.45f):C(0xffaf23);
        var belly=leaf?C(0xcade88):fry?C(0xe2edec):C(0xfffae4);
        var edge=leaf?C(0xe8e598):fry?glow:C(0xffdf71);
        var band=leaf?C(0x183731):C(0x182036);
        float Radius(float u){
            if(copper){
                // Broad disc narrows sharply to a slender feeding tube.
                float disc=.63f+.37f*Blend(.054f,.314f,u);
                float nose=1-.823f*Blend(.661f,.911f,u);
                return BellCurve(u)*disc*nose*(1-.072f*u);
            }
            float peduncle=1-(fry?.32f:.48f)*(1-Blend(.08f,.36f,u));
            return BellCurve(u)*peduncle*(.85f+.29f*u)*(1-.45f*Blend(.81f,1,u));
        }
        Vector3 At(float u,float a){
            float r=Radius(u),ca=Cos(a),sa=Sin(a);
            float mid=(leaf?.17f*(u-.53f):.081f*Sin(u*4.2f)-.045f*Blend(.78f,1,u))*h;
            if(copper)mid=.052f*Sin(4.29f*u)-.108f*Blend(.67f,.928f,u);
            return V(w*ca*r,mid+h*sa*r,Lerp(-back,front,u));
        }
        Color Scales(float t,float a){
            float u=Ease(t),y=Sin(a);
            var tone=Mix(belly,flank,Blend(-.89f,-.09f,y));
            tone=Mix(tone,deep,Blend(.19f,1,y)*.84f);
            if(fry){
                tone=Mix(tone,Ink,.82f*(1-Blend(.035f,.22f,Abs(y-.02f))));
                return Mix(tone,glow,.87f*(1-Blend(.05f,.22f,Abs(y-.22f))));
            }
            if(leaf){
                float arc=u+.14f*Abs(y)+.083f*y*y;
                float cut=Abs(Frac(arc*7+.07f)-.5f);
                tone=Mix(tone,deep,.68f*(1-Blend(.027f,.19f,cut)));
                var vein=Mix(tone,edge,.71f*(1-Blend(.02f,.097f,Abs(y+.12f-.18f*u))));
                return Mix(deep,vein,Blend(.013f,.309f,Min(u,1-u)));
            }
            float line=u+.033f*y-.017f*y*y;
            float mask=Min(Abs(u-.758f+.091f*y)-.046f,Min(Abs(line-.537f)-.058f,
                Min(Abs(line-.346f)-.063f,Abs(line-.155f)-.076f)));
            var pearl=Mix(belly,C(0xa7c6c7),.52f*Blend(.18f,1,y));
            var copperBand=Mix(Mix(flank,deep,Blend(.12f,1,y)*.49f),C(0x833818),Blend(-.014f,.005f,mask));
            tone=Mix(copperBand,pearl,Blend(.003f,.017f,mask));
            return Mix(tone,band,(1-Blend(.041f,.075f,u))*.92f);
        }
        m.Coat(Body,close?(fry?38:copper?92:60):copper?42:26,close?32:14,(t,a)=>At(Ease(t),a),Scales);
        Vector3 Tail(float u,float t){
            float k=u*2-1;
            if(copper)return V(w*.055f*Sin(PI*t)*Cos(u*Tau),h*k*(.15f+.32f*t),
                -back*(.825f+t*(.588f-.103f*k*k)));
            float fork=.63f+.37f*Abs(k)+.11f*Sin(PI*u);
            return V(w*.17f*Sin(PI*t)*Cos(u*Tau),h*k*(.126f+t*(leaf?.73f:fry?.87f:.59f)),
                -back*(.824f+t*(leaf?.91f:.83f)*fork-.112f*t*Pow(Abs(k),9)));
        }
        Fan(Body,10,Tail,copper?belly:deep,copper?C(0xb9cbc7):flank,edge,10,!fry);
        for(int side=-1;side<=1;side+=2){
            float s=side;
            // Paired dorsal and anal webs have their own scalloped outline.
            Vector3 Sail(float u,float t){
                float f=.14f+.64f*u;
                var at=At(f,PI*.5f*s);
                float r=Pow(Max(0,Sin(PI*u)),.7f);
                float spread=(.13f+.82f*r)*(1.17f-.67f*u);
                if(copper){
                    float round=Pow(Max(0,Sin(PI*u)),.49f)*(1-.79f*u);
                    float fin=(s>0?.65f:.47f)*round;
                    return at+V(.008f*Sin(PI*u),s*h*((fin+.069f)*t-.062f),
                        -back*t*.741f*round);
                }
                float depth=fry?.53f:leaf?.72f:s>0?.88f:.57f;
                float lip=leaf?.059f*Sin(u*Tau*7):.016f*Sin(u*Tau*9);
                return at+V(w*.12f*t*Sin(u*PI),s*h*((depth*spread+lip)*t-.072f),
                    -back*t*(fry?.32f:.74f)*spread);
            }
            Fan(Body,leaf?7:9,Sail,deep,flank,edge,10,!fry);
            float pos=leaf?.808f:copper?.742f:.728f;
            var spot=At(pos,.181f);
            spot.x*=s*.997f;
            Lens(spot,V(s,.03f,.35f),fry?.035f:leaf?.076f:.063f,leaf?Honey:copper?C(0x966128):C(0x7cc4bc));
            Vector3 Hand(float u,float t){
                var root=At(.571f,(u-.73f)*.42f);
                root.x*=s*.928f;
                float scallop=.78f+.25f*Sin(PI*u);
                return root+V(s*w*t*(leaf?2.34f:copper?.96f:1.32f)*scallop,
                    h*t*((u-.5f)*.47f-.26f)+h*.075f*Sin(PI*t),-back*t*.65f*scallop);
            }
            Fan(Wing,6,Hand,copper?edge:deep,leaf?weed:copper?C(0xc8d0b9):flank,copper?belly:edge,7,!fry);
            if(!close || fry)continue;
            Vector3 Gill(float t){
                var p=At(.63f-.045f*Sin(t*PI),Lerp(-.73f,.73f,t));
                p.x*=1.005f*s;return p;
            }
            Cord(Body,Gill,X,t=>(leaf?.009f:.005f)*BellCurve(t),(t,a)=>leaf?band:deep,17,6);
            for(int j=0;j<8;j++){
                float f=.194f+j*.047f;
                var p=At(f,-.183f+.067f*Sin(j*2.3f));
                p.x*=s;
                Ellipse(p,V(.005f,.014f,.021f),edge,Body,7);
            }
            if(leaf){
                for(int j=0;j<5;j++){
                    float f=.226f+.069f*j;
                    Vector3 Rib(float t){
                        var p=At(f+t*.147f,s*t*1.21f);
                        p.x*=s*1.006f;return p;
                    }
                    Cord(Body,Rib,X,t=>.0064f*(1-.52f*t),(t,a)=>Mix(edge,deep,t),13,5);
                }
            }
        }
        var mouth=At(1,0)-Z*front*.014f;
        if(copper){
            Ellipse(mouth,V(.026f,.031f,.043f),belly,Body,13);
            if(close)Ellipse(mouth+Z*.038f,V(.021f,.008f,.008f),band,Body);
            return;
        }
        Ellipse(mouth,V(w*.32f,h*.087f,front*.049f),leaf?deep:Honey,Body,13);
        if(close)Ellipse(mouth+Z*(front*.044f),V(w*.23f,h*.022f,front*.016f),Ink,Body);
    }

    static float Frac(float x)=>x-Floor(x);
}
