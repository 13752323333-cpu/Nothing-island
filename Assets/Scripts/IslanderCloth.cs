using UnityEngine;
using static UnityEngine.Mathf;
using static VillageMesh;

internal sealed partial class Islander {
    float Shoulder=>id switch{0=>.208f,1=>.232f,2=>.235f,3=>.198f,4=>.298f,5=>.217f,_=>.242f};
    float Waist=>id switch{0=>.156f,1=>.191f,2=>.208f,3=>.195f,4=>.276f,5=>.202f,_=>.196f};
    float Depth=>id switch{0=>.132f,1=>.151f,2=>.167f,3=>.173f,4=>.209f,5=>.172f,_=>.162f};
    bool Artisan=>id==4 || id==6;

    void Lower(VillageMesh m){
        for(int s=-1;s<=1;s+=2)Footwear(m,s);
        hemStart=m.Count;
        if(female)Dress(m);
        else{
            CoatTails(m);
            if(Artisan)Apron(m);
        }
        Belt(m);
    }

    void Footwear(VillageMesh m,int s){
        var foot=V(s*Stance,0,s*.038f);
        var turn=Quaternion.Euler(0,s*(id==4?13:8),0);
        var toe=turn*Z;
        var across=turn*X;
        var low=foot+toe*.059f;
        bool boat=id==2,child=id==3,smith=id==4;
        float breadth=smith?.108f:child?.078f:female?.084f:.09f;
        float length=child?.15f:female?.161f:smith?.211f:.185f;
        var leather=child?Dye(0xe48982):id==1?Dye(0x302829):smith?Dye(0x583c2e):Dye(0x5d4132);
        var trim=boat?straw:child?Dye(0xffcdb5):smith?ochre:leather*1.39f;
        Block(m,low+Y*.026f,V(breadth,.027f,length),turn,boat?ochre:child?trim:dark,boat?Wood:Felt,.53f);
        m.Ring(low+Y*.044f,across*breadth,toe*length,.0076f,trim,Linen,27);
        if(boat){
            m.Egg(low+Y*.08f,V(.083f,.052f,.171f),skin,Skin,22,14,turn);
            for(int j=0;j<5;j++){
                var offset=across*(s*(.031f*j-.058f))+toe*(.165f-.006f*j);
                m.Egg(low+offset+Y*.072f,V(.022f-.0021f*j,.023f,.029f),skin,Skin,11,8,turn);
            }
            for(int k=-1;k<=1;k+=2){
                var anchor=low+across*(k*.082f)-toe*.04f+Y*.046f;
                m.Curve(anchor,low+across*(k*.083f)+Y*.192f+toe*.07f,
                    low+Y*.102f+toe*.139f,.018f,.01f,hide,Linen,16);
            }
            m.Sweep(t=>foot+Y*(.081f+t*.36f),t=>new Vector2(.054f+.022f*t,.063f+.018f*t),
                across,skin,Skin,14,19,(u,t)=>skin*(.96f-.21f*t*t));
            m.Ring(foot+Y*.137f,across*.066f,toe*.071f,.012f,hide,Linen);
        }else{
            Block(m,low+Y*.08f,V(breadth*.98f,.051f,length*.971f),turn,leather,Felt,.69f);
            m.Egg(foot+Y*.113f+toe*.021f,V(breadth*.94f,.081f,length*.617f),leather,Felt,22,14,turn);
            if(female){
                var sock=child?Dye(0xffded4):id==0?lining:indigo;
                m.Sweep(t=>foot+Y*(.122f+.294f*t),t=>new Vector2(.053f+.009f*t,.058f+.014f*t),
                    across,sock,Linen,9,16);
                m.Ring(foot+Y*.136f,across*(breadth*.91f),toe*(length*.585f),.0089f,trim,Linen,23);
                if(child){
                    for(int k=-1;k<=1;k+=2)m.Egg(low+Y*.138f+toe*.046f+across*(k*.021f),
                        V(.024f,.009f,.014f),pearl,Silk,11,7,turn);
                    m.Egg(low+Y*.143f+toe*.048f,Vector3.one*.013f,gold,Gold,11,7);
                }
                return;
            }
            float top=smith?.346f:id==1?.481f:.39f;
            Vector3 Boot(float u,float t){
                float r=breadth*(.94f+.17f*t-.09f*Sin(PI*2*t)+.038f*Sin(24*t+Tau*u*2));
                return foot+Y*Lerp(.091f,top,t)+turn*V(r*Sin(Tau*u),0,1.094f*r*Cos(Tau*u)+.031f*Pow(1-t,5));
            }
            m.Surface(22,29,Boot,leather,Felt,(u,t)=>leather*(.793f+.19f*t+.17f*Sin(24*t+u*Tau*2)));
            m.Line(u=>Boot(u,.996f),.012f,.012f,leather*1.22f,Felt,29,7);
            if(Artisan){
                for(int i=0;i<(smith?4:2);i++){
                    float f=.201f+.166f*i;
                    m.Line(u=>Boot(u,f+.048f*Sin(Tau*u+i*3)),.013f,.013f,i%2==0?leather*.84f:leather*1.24f,Felt,31,7);
                }
                Block(m,Boot(s==1?.178f:.822f,.4f),V(.014f,.016f,.021f),turn,gold,Gold);
            }
        }
        float y0=boat?.372f:smith?.318f:id==1?.441f:.355f;
        float y1=id==1?.516f:boat?.946f:1.095f;
        var trouser=smith?Dye(0x483831):id==6?Dye(0x364b5b):id==1?indigo:Dye(0x364758);
        Vector3 Trouser(float u,float t){
            float a=Tau*u;
            float r=(smith?.119f:.097f)+.021f*Sin(t*PI)+.016f*t+
                .012f*Sin(27*t+2*a)*Hill((t-.266f)/.213f)+.006f*Sin(7*a+2*t);
            if(id==1)r*=.86f-.17f*t;
            if(smith)r*=.962f;
            float pull=SmoothStep(0,1,InverseLerp(.5f,1,t));
            return foot+V(Sin(a)*r-s*Stance*.29f*pull,Lerp(y0,y1,t),
                Cos(a)*r*1.055f+(id==1?0:.016f)*Sin(PI*t)-s*.038f*pull);
        }
        m.Surface(29,32,Trouser,trouser,Linen,(u,t)=>trouser*(.945f+.14f*Wrinkle(Tau*u,t)-.22f*Pow(t,6)));
        m.Line(t=>Trouser(s==1?.25f:.75f,t),.0029f,.0029f,trouser*1.21f,Linen,21,6);
        if(boat){
            var faded=Dye(0x74818a);
            for(int k=0;k<4;k++)
                m.Line(u=>Trouser(u,k*.026f),.014f,.014f,k==3?trouser:faded,Linen,30,6);
            float center=s==1?.074f:.962f;
            Vector3 Patch(float u,float t)=>Trouser(center+.122f*(u-.5f)+.016f*t,.341f+.177f*t+.036f*u)+Z*.004f;
            m.Surface(7,6,Patch,trouser*1.27f,Linen,null,false);
            for(int j=0;j<5;j++)
                m.Rod(Patch(.21f*j,.93f)+Z*.003f,Patch(.21f*j+.08f,.93f)+Z*.003f,.0022f,straw,Linen,6);
        }
    }

    void Dress(VillageMesh m){
        bool moss=id==0,girl=id==3;
        float bottom=moss?.121f:girl?.217f:.114f;
        float width=moss?.312f:girl?.442f:.362f;
        float folds=girl?18:22;
        var baseDye=moss?Dye(0x415535):girl?robe:Dye(0x263453);
        float Pleat(float a,float t)=>.68f*Sin(a*folds+.619f*t)+.29f*Sin(a*(folds-5)-.914f*t)+.29f*Cos(a*7+1.37f*t);
        Vector3 Cut(float u,float t){
            float a=u*Tau;
            float wave=Pleat(a,t);
            float w=Waist+.006f+(width-Waist)*(1-t)+.026f*Sin(t*PI)+.014f*wave*(1-.64f*t);
            float y=Lerp(bottom,1.222f,t)+(.013f*Sin(4*a)+.016f*Cos(a)+.006f*wave)*(1-t);
            return V(w*Sin(a),y,(w*.767f+.018f)*Cos(a)-.018f*(1-t));
        }
        Color Tone(float u,float t){
            float a=Tau*u;
            var c=girl?Color.Lerp(Dye(0xe97b79),Dye(0xffcfbd),.12f+.76f*Pow(t,.712f)):baseDye;
            float shade=.924f+.087f*Pleat(a,t)+.061f*Sin(8*a+1.21f*t)-.079f*Pow(t,7);
            return c*shade;
        }
        m.Surface(30,128,Cut,baseDye,girl?Linen:Silk,Tone);
        var thread=girl?Dye(0xffddb6):moss?Dye(0x778055):Dye(0x617299);
        m.Line(u=>Cut(u,0),.008f,.008f,girl?robe:lining,Silk,127,6);
        m.Line(u=>Cut(u,.034f),.003f,.003f,thread,Silk,127,5);
        if(girl){
            m.Surface(3,112,(u,t)=>Cut(u,.018f+.087f*t)+Rad(Tau*u)*.0033f,
                robe,Silk,(u,t)=>Color.Lerp(robe,lining,.28f)*(.91f+.079f*Pleat(u*Tau,t*.1f)));
            for(int k=0;k<19;k++){
                float u=(k+.5f)/19;
                var d=Rad(u*Tau);
                var f=Cut(u,.132f+.025f*Sin(k*7))+d*.008f;
                var q=Quaternion.LookRotation(d);
                for(int j=0;j<5;j++){
                    float a=j*Tau/5;
                    m.Egg(f+q*V(.013f*Sin(a),.013f*Cos(a),0),V(.007f,.012f,.003f),
                        thread,Silk,7,5,q*Quaternion.Euler(0,0,-a*Rad2Deg));
                }
                m.Egg(f,Vector3.one*.0056f,gold,Gold,8,5);
            }
            for(int j=-1;j<=1;j+=2)
                m.Line(t=>Cut(j*(.066f+.005f*Sin(PI*t)),.104f+.895f*t),.0043f,.0031f,lining,Silk,24,6);
            return;
        }
        if(!moss){
            for(int j=-1;j<=1;j+=2){
                m.Line(t=>Cut(j*.052f,t),.008f,.006f,lining,Silk,25,6);
                m.Line(t=>Cut(j*.056f,t),.0027f,.0027f,thread,Silk,25,6);
            }
            return;
        }
        // The top layer wraps across the waist, then parts off centre. Its
        // open edge rises on one side to reveal the darker underskirt.
        Vector3 Over(float u,float t){
            float start=.079f*(1-t)-.009f*t;
            float a=Tau*(start+u*(.918f+.082f*t));
            float edge=.238f+.211f*Pow(1-u,5)+.087f*Cos(a+.64f);
            float y=Lerp(edge,1.191f,t)+.008f*Sin(6*a)*(1-t);
            float w=Lerp(.361f,Waist+.019f,t)+.029f*Sin(t*PI)+.011f*Pleat(a,t)*(1-.63f*t);
            return V(w*Sin(a),y,(w*.784f+.021f)*Cos(a)-.011f*(1-t));
        }
        m.Surface(28,106,Over,robe,Linen,(u,t)=>{
            float light=.944f+.094f*Sin(121*u+1.1f*t)+.046f*Cos(56*u)-.17f*t*t;
            return Color.Lerp(lining,robe,.57f+.43f*Sin(t*2.76f))*light;
        },false);
        for(int k=0;k<2;k++){
            m.Line(t=>Over(k,t),.008f,.006f,lining,Silk,32,6);
            m.Line(t=>Over(k==0?.011f:.989f,t),.0032f,.0032f,thread,Silk,32,6);
        }
        m.Line(u=>Over(u,.002f),.006f,.006f,lining,Linen,105,6);
        m.Line(u=>Over(u,.023f),.0029f,.0029f,thread,Silk,105,5);
    }

    void CoatTails(VillageMesh m){
        float y0=id==1?.37f:id==2?.832f:id==4?.902f:.873f;
        float width=id==1?.343f:id==2?.301f:id==4?.351f:.273f;
        Vector3 Panel(float u,float t){
            float a=Tau*u;
            float wave=.57f*Cos(a*16+1.33f*t)+.38f*Sin(11*a-3*t);
            float w=Lerp(width,Waist+.012f,t)+.023f*Sin(PI*t)+.01f*wave*(1-.71f*t);
            float thick=Lerp(width*.764f,Depth+.01f,t)+.02f*Sin(t*PI)+.009f*wave;
            float cut=Pow(Abs(Sin(a)),17)*(id==1?.158f:.093f)+.015f*Sin(3*a+.7f);
            return V(w*Sin(a),Lerp(y0+cut,1.208f,t),thick*Cos(a));
        }
        var shade=id==1?Dye(0x56667a):robe;
        m.Surface(24,96,Panel,shade,Linen,(u,t)=>Color.Lerp(shade,robe,.21f+.69f*t)*
            (.92f+.096f*Sin(Tau*u*13+t*2)+.071f*Cos(Tau*u*9-.66f*t)-.17f*Pow(t,6)));
        m.Line(u=>Panel(u,0),.008f,.008f,shade*.71f,Linen,98,6);
        m.Line(u=>Panel(u,.039f),.0027f,.0027f,shade*1.21f,Linen,98,5);
        if(Artisan)return;
        // Side vents on the long blue coat and a folded placket at the front.
        for(int s=-1;s<=1;s+=2){
            float angle=.061f*s;
            m.Line(t=>Panel(angle,t)+Z*.001f,.0056f,.0029f,shade*.76f,Linen,23);
            float v=s*.25f;
            m.Line(t=>Panel(v,.854f*t),.006f,.0022f,lining,Linen,24);
        }
        m.Line(t=>Panel(.982f,t),.008f,.005f,shade*.56f,Linen,21);
        m.Line(t=>Panel(.986f,t),.003f,.003f,shade*1.22f,Linen,21);
    }

    void Apron(VillageMesh m){
        bool smith=id==4;
        var cloth=smith?Dye(0x78482f):lining;
        Vector3 Flap(float u,float t){
            float a=(2*u-1)*(smith?1.26f:1.139f);
            float x=Lerp(smith?.418f:.314f,Waist+.056f,t);
            float z=Lerp(smith?.353f:.287f,Depth+.033f,t);
            return V(Sin(a)*x,Lerp(smith?.595f:.666f,1.193f,t)+.027f*a*a*(1-t),
                z*Cos(a)+.006f*Sin(28*u+2*t)+.019f*Sin(t*PI));
        }
        m.Surface(30,44,Flap,cloth,smith?Felt:Linen,(u,t)=>cloth*(.914f+.074f*Cos(26*u-2*t)+
            .046f*Sin(49*u+17*t)-.161f*Pow(t,6)+.122f*Pow(1-t,6)),false);
        var seam=smith?ochre:Dye(0x62717d);
        foreach(float side in new[]{.016f,.984f})
            m.Line(t=>Flap(side,t),.004f,.004f,seam,Linen,22,6);
        m.Line(u=>Flap(u,0),.009f,.009f,cloth*.73f,Felt,39,6);
        m.Line(u=>Flap(u,.036f),.0029f,.0029f,seam,Linen,39,6);
        if(smith)for(int i=0;i<19;i++){
            float u=Repeat(.17f+.681f*i,1),t=.18f+.411f*Repeat(i*.37f,1);
            m.Line(v=>Flap(u+.021f*v,t+.029f*v)+Z*.0019f,.0022f,.0006f,cloth*1.26f,Felt,4,5);
        }
    }

    // The front and back of the shirt share this cross-section with the
    // overlying bib and lapels, including the breadth of the smith's chest.
    float NeckRadius=>id switch{0=>.057f,1=>.053f,2=>.068f,3=>.073f,4=>.081f,5=>.064f,_=>.058f};
    Vector3 Bodice(float a,float t){
        float chest=Sin(2.119f*t);
        float shoulder=SmoothStep(0,1,InverseLerp(.731f,1,t));
        float front=Max(0,Cos(a));
        float w=Waist+.011f+(Shoulder+.031f-Waist)*chest;
        float z=Depth+.008f+.04f*Sin(PI*t);
        float gap=id switch{4=>.115f,6=>.083f,0=>.073f,_=>.042f};
        w=Lerp(w,NeckRadius+.046f,shoulder);
        z=Lerp(z,NeckRadius+.016f+gap*front*.907f,shoulder);
        float y=1.142f+.628f*t-shoulder*(gap*Pow(front,5)+.014f*Sin(a)*Sin(a));
        float wrinkle=.0073f*Wrinkle(a,t)*Sin(t*PI);
        return V((w+wrinkle)*Sin(a),y,(z+wrinkle)*Cos(a));
    }
    void Jacket(VillageMesh m){
        Collar(m);
        var cloth=id==3?Dye(0xf8beb4):robe;
        m.Surface(28,76,(u,t)=>Bodice(u*Tau,t),cloth,Linen,(u,t)=>cloth*
            (.923f+.088f*Wrinkle(Tau*u,t)-.157f*Pow(1-t,7)-.092f*Pow(t,5)-.121f*Pow(Abs(Sin(Tau*u)),8)));
        if(id==0 || id==1 || id==2 || id==5){
            var edge=id==0?lining:id==1?Dye(0x51637b):id==2?Dye(0x364958):Dye(0x192541);
            for(int s=-1;s<=1;s+=2){
                Vector3 Lapel(float u,float t){
                    float a=Lerp(s*.97f,-s*(id==0?.39f:.63f),t)+.252f*(u-.5f);
                    var f=Lerp(.971f,s>0?.326f:.11f,t);
                    return Bodice(a,f)+Rad(a)*(s==1?.008f:.015f);
                }
                m.Surface(24,5,Lapel,edge,Linen,null,false);
                m.Line(t=>Lapel(s==1?.065f:.935f,t),.0032f,.0029f,id==0?accent:edge*1.39f,Silk,23);
            }
        }
        Mantle(m);
    }
}
