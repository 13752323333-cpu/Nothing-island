using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal sealed partial class ReefAnimal {
    void Moray(){
        var wine=C(0x772f36);var copper=C(0xcb6645);var freckles=C(0xf4b364);
        // Broad cheeks and a low, continuous median fin. A moray has
        // tubular nostrils, a projecting mandible and no paired fins.
        var spine=new[]{
            Section(-2.76f,.046f,0,0),Section(-2.5f,.021f,.046f,.082f),
            Section(-2.04f,-.054f,.079f,.14f),Section(-1.39f,-.05f,.103f,.19f),
            Section(-.681f,.032f,.139f,.213f),Section(-.09f,.052f,.178f,.222f),
            Section(.432f,.013f,.184f,.206f),Section(.691f,.008f,.164f,.151f),
            Section(.836f,.029f,.132f,.09f),Section(1.025f,.019f,.079f,.053f),
            Section(1.071f,.012f,0,0)};
        Loft(Body,0,81,22,(t,a)=>{
            float v=Sin(a);
            var baseTone=Mix(Bone,copper,Ramp(-1,-.25f,v));
            return Mix(baseTone,wine,.66f*Ramp(-.19f,.95f,v)+.23f*Cos(26*t));
        },spine);
        for(int side=-1;side<=1;side+=2){
            float end=side==1?.647f:.42f;
            Vector3 Fringe(float u,float v){
                var row=CrossSection(spine,.012f+u*end);
                float r=v*BellCurve(u)*(.116f+.021f*Sin(11*u));
                return V(r*Sin(22*u)*.18f,row.y+side*(row.w*(.83f+.15f*v)+r),row.x-r*.49f);
            }
            m.Web(Body,52,5,Fringe,(u,v)=>Mix(wine,freckles,Pow(v,3)));
        }
        Loft(Bell,0,26,19,(t,a)=>Mix(Bone,copper,.54f+.39f*Sin(a)),
            Section(.466f,-.061f,0,0),Section(.649f,-.091f,.141f,.088f),
            Section(.83f,-.103f,.116f,.066f),Section(1.025f,-.081f,.075f,.042f),
            Section(1.085f,-.069f,0,0));
        Ellipse(V(0,-.047f,.883f),V(.112f,.025f,.181f),C(0x581f30),Body,18);
        for(int s=-1;s<=1;s+=2){
            Vector3 At(float x,float y,float z)=>V(s*x,y,z);
            Lens(At(.124f,.055f,.823f),At(.931f,.087f,.4f),.039f,freckles);
            var nostril=At(.055f,.066f,1.009f);
            SegmentTube(Body,At(.063f,.044f,.957f),nostril,.02f,.014f,copper);
            Pearl(nostril,.011f,wine,Body,8);
            Bud(Body,At(.177f,.047f,.455f),At(.199f,.006f,.42f),At(.169f,-.047f,.403f),X,
                .008f,.018f,Dark,wine);
            for(int j=0;j<4;j++){
                var a=At(.106f-.008f*j,-.025f,.86f+.038f*j);
                Bud(Body,a,a-Y*.016f,a-Y*.032f-Z*.008f,X,.007f,.007f,Bone,Snow,6,5);
            }
        }
    }
    void SegmentTube(int kind,Vector3 start,Vector3 end,float w,float h,Color tint){
        Limb(kind,start,.5f*(start+end),end,Abs((end-start).normalized.x)>.8f?Y:X,
            t=>Vector2.one*Lerp(w,h,t),(t,a)=>tint,9,8);
    }

    void Glide(){
        var blue=C(0x244276);var grey=C(0x5e9eba);var silver=C(0xc2e7ec);
        var violet=C(0x756490);
        Loft(Body,0,54,24,(t,a)=>{
            var side=Mix(Bone,silver,Ramp(-1,.25f,Sin(a)));
            return Mix(side,Mix(grey,blue,Ramp(.2f,.9f,Sin(a))),Ramp(.015f,.19f,Sin(a)));
        },Section(-.962f,0,0,0),Section(-.84f,0,.023f,.034f),Section(-.51f,0,.062f,.077f),
        Section(-.154f,.017f,.124f,.132f),Section(.229f,.006f,.156f,.171f),
        Section(.423f,-.009f,.144f,.158f),Section(.593f,.007f,.097f,.102f),
        Section(.721f,.014f,.04f,.046f),Section(.743f,.022f,0,0));
        for(int s=-1;s<=1;s+=2){
            Vector3 At(float x,float y,float z)=>V(s*x,y,z);
            Lens(At(.108f,.024f,.569f),At(.89f,.039f,.4f),.061f,grey);
            Bristle(At(.089f,-.026f,.623f),At(.086f,-.012f,.704f),At(.017f,.017f,.742f),.008f,Ink,Body,0);
            Bristle(At(.127f,.082f,.432f),At(.198f,-.029f,.324f),At(.096f,-.132f,.396f),.011f,grey,Body,0);
            for(int j=0;j<2;j++){
                bool pelvic=j==1;
                float reach=pelvic?.498f:1.184f;
                var joint=pelvic?At(.089f,-.058f,-.231f):At(.128f,.033f,.334f);
                Vector3 Sail(float u,float f){
                    // The rays converge at the girdle. The last ones sweep
                    // far aft instead of making a symmetrical leaf.
                    float a=.161f+u*(pelvic?1.026f:1.124f);
                    float d=f*reach*(1-.325f*u+.089f*Sin(PI*u));
                    return joint+At(Cos(a)*d,
                        d*(pelvic?-.113f:.091f)+.063f*Sin(f*PI)*Sin(u*PI),
                        -d*Sin(a)-u*.098f);
                }
                Fan(Wing,pelvic?8:15,Sail,grey,silver,Snow,11);
            }
            float tail=s<0?.501f:.289f;
            Fan(Body,8,(u,f)=>V(.009f*Sin(3*u)*f,s*(.036f*(1-u)+tail*f*(1-.987f*u)),
                -.848f-.082f*u-f*Lerp(tail*1.019f,.144f,u)),grey,violet,silver,7);
            Fan(Body,6,(u,f)=>V(0,s*(.047f+.053f*u+.126f*f*(.36f+.67f*u)),
                -.681f+.284f*u-.138f*f),blue,grey,silver,6);
        }
    }

    void Puffer(){
        var flax=C(0xf6ca6a);var back=C(0xb58339);var butter=C(0xfdf2c8);
        var umber=C(0x653524);
        Loft(Body,0,54,48,(t,a)=>Mix(Mix(Snow,butter,.68f),Mix(flax,back,Ramp(.46f,1,Sin(a))),
            Ramp(-.27f,.6f,Sin(a))),
            Section(-.614f,.039f,0,0),Section(-.497f,.047f,.084f,.074f),
            Section(-.299f,.028f,.206f,.197f),Section(-.107f,-.011f,.299f,.294f),
            Section(.133f,-.014f,.327f,.316f),Section(.342f,.011f,.266f,.253f),
            Section(.483f,.017f,.154f,.161f),Section(.572f,-.016f,.088f,.093f),
            Section(.596f,-.029f,0,0));
        for(int s=-1;s<=1;s+=2){
            Vector3 At(float x,float y,float z)=>V(s*x,y,z);
            var eye=At(.192f,.117f,.384f);
            Ellipse(eye,V(.079f,.094f,.084f),back,Body,14);
            Lens(eye+At(.037f,.017f,.031f),At(.83f,.12f,.642f),.069f,C(0x6c96ae));
            Ellipse(At(.099f,.104f,.496f),V(.019f,.021f,.016f),umber,Body,10);
            Bud(Body,At(.318f,.063f,.138f),At(.329f,.011f,.113f),At(.309f,-.048f,.054f),
                X,.011f,.017f,umber,back,10);
            Fan(Wing,9,(u,f)=>At(.287f+.258f*f*(.82f+.19f*Sin(u*PI)),
                .04f+(u-.5f)*(.114f+f*.162f),.067f-f*(.183f-.056f*Cos(u*PI))),back,flax,butter);
            Fan(Body,7,(u,f)=>V(0,.029f+s*(.102f+.069f*u+f*(.109f+.084f*u)),
                -.452f+.149f*u-.124f*f),back,flax,butter,6);
        }
        Ellipse(V(0,-.035f,.582f),V(.084f,.044f,.043f),Dark,Body,14);
        for(int s=-1;s<=1;s+=2)
            Ellipse(V(0,-.033f+.033f*s,.601f),V(.081f,.028f,.041f),s>0?umber:C(0xab6244),Body,15);
        Fan(Body,11,(u,f)=>V(.018f*Sin(f*PI),.04f+(u-.5f)*(.131f+.218f*f),
            -.497f-.472f*f-.022f*f*Sin(u*PI)),back,flax,butter);
    }
}
