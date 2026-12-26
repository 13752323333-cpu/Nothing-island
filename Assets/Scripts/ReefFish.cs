using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal sealed partial class ReefAnimal {
    void Fish(bool leaf,bool fry){
        float w=fry?.103f:leaf?.133f:.276f,h=fry?.157f:leaf?.432f:.599f;
        float front=fry?.439f:leaf?.949f:.93f, back=fry?.417f:leaf?.919f:.87f;
        var deep=leaf?C(0x07544c):fry?Mix(Teal,weed,.39f):C(0xbd3e1c);
        var flank=leaf?C(0x5dac54):fry?Mix(Mint,accent,.45f):C(0xf49623);
        var belly=leaf?C(0xcade88):fry?C(0xe2edec):C(0xffedbc);
        var edge=leaf?C(0xe8e598):fry?glow:C(0xffda60);
        var band=leaf?C(0x183731):C(0x182036);
        float Radius(float u){
            float peduncle=1-(fry?.32f:.48f)*(1-Blend(.08f,.36f,u));
            return BellCurve(u)*peduncle*(.85f+.29f*u)*(1-.45f*Blend(.81f,1,u));
        }
        Vector3 At(float u,float a){
            float r=Radius(u),ca=Cos(a),sa=Sin(a);
            float mid=(leaf?.17f*(u-.53f):.081f*Sin(u*4.2f)-.045f*Blend(.78f,1,u))*h;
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
            float arc=leaf?u+.14f*Abs(y)+.083f*y*y:u-.076f*y+.029f*y*y;
            float cut=Abs(Frac(arc*(leaf?7:4.6f)+.07f)-.5f);
            tone=Mix(tone,leaf?deep:C(0xffcb42),.68f*(1-Blend(.027f,.19f,cut)));
            if(leaf){
                var vein=Mix(tone,edge,.71f*(1-Blend(.02f,.097f,Abs(y+.12f-.18f*u))));
                return Mix(deep,vein,Blend(.013f,.309f,Min(u,1-u)));
            }
            float mask=Min(Abs(u-.744f+.092f*y),Min(Abs(arc-.454f),Abs(arc-.183f)));
            tone=Mix(tone,belly,1-Blend(.061f,.083f,mask));
            return Mix(tone,band,1-Blend(.039f,.067f,mask));
        }
        m.Coat(Body,close?(fry?38:60):26,close?32:14,(t,a)=>At(Ease(t),a),Scales);
        Vector3 Tail(float u,float t){
            float k=u*2-1;
            float fork=.63f+.37f*Abs(k)+.11f*Sin(PI*u);
            return V(w*.17f*Sin(PI*t)*Cos(u*Tau),h*k*(.126f+t*(leaf?.73f:fry?.87f:.59f)),
                -back*(.824f+t*(leaf?.91f:.83f)*fork-.112f*t*Pow(Abs(k),9)));
        }
        Fan(Body,10,Tail,deep,flank,edge,10,!fry);
        for(int side=-1;side<=1;side+=2){
            float s=side;
            // Paired dorsal and anal webs have their own scalloped outline.
            Vector3 Sail(float u,float t){
                float f=.14f+.64f*u;
                var at=At(f,PI*.5f*s);
                float r=Pow(Max(0,Sin(PI*u)),.7f);
                float spread=(.13f+.82f*r)*(1.17f-.67f*u);
                float depth=fry?.53f:leaf?.72f:s>0?.88f:.57f;
                float lip=leaf?.059f*Sin(u*Tau*7):.016f*Sin(u*Tau*9);
                return at+V(w*.12f*t*Sin(u*PI),s*h*((depth*spread+lip)*t-.072f),
                    -back*t*(fry?.32f:.74f)*spread);
            }
            Fan(Body,leaf?7:9,Sail,deep,flank,edge,10,!fry);
            float pos=leaf?.808f:.728f;
            var spot=At(pos,.181f);
            spot.x*=s*.997f;
            Lens(spot,V(s,.03f,.35f),fry?.035f:leaf?.076f:.098f,leaf?Honey:C(0x7cc4bc));
            Vector3 Hand(float u,float t){
                var root=At(.571f,(u-.73f)*.42f);
                root.x*=s*.928f;
                float scallop=.78f+.25f*Sin(PI*u);
                return root+V(s*w*t*(leaf?2.34f:1.32f)*scallop,
                    h*t*((u-.5f)*.47f-.26f)+h*.075f*Sin(PI*t),-back*t*.65f*scallop);
            }
            Fan(Wing,6,Hand,deep,leaf?weed:flank,edge,7,!fry);
            if(!close || fry)continue;
            Vector3 Gill(float t){
                var p=At(.63f-.045f*Sin(t*PI),Lerp(-.73f,.73f,t));
                p.x*=1.005f*s;return p;
            }
            Cord(Body,Gill,X,t=>.009f*BellCurve(t),(t,a)=>band,17,6);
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
            }else{
                var p=At(.282f,.616f);p.x*=s;
                var q=Quaternion.LookRotation(V(s,.43f,-.52f));
                Ellipse(p,V(.117f,.127f,.033f),edge,Body,19,q);
                Ellipse(p+q*Z*.018f,V(.089f,.098f,.027f),Ink,Body,17,q);
                Pearl(p+q*(Y*.048f+Z*.041f),.013f,Snow,Body);
            }
        }
        var mouth=At(1,0)-Z*front*.014f;
        Ellipse(mouth,V(w*.32f,h*.087f,front*.049f),leaf?deep:Honey,Body,13);
        if(close)Ellipse(mouth+Z*(front*.044f),V(w*.23f,h*.022f,front*.016f),Ink,Body);
    }

    static float Frac(float x)=>x-Floor(x);
}
