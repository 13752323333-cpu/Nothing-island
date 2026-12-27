using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal sealed partial class ReefAnimal {
    void Dragon(){
        var straw=C(0xfadc74);var brass=C(0xb3752d);var leaf=C(0x97aa47);
        var kelp=C(0x596b2c);
        var spine=new[]{
            Section(-1.48f,.177f,0,0),Section(-1.32f,.219f,.021f,.022f),
            Section(-1.063f,.241f,.033f,.032f),Section(-.827f,.117f,.041f,.049f),
            Section(-.631f,.074f,.047f,.062f),Section(-.451f,.172f,.068f,.104f),
            Section(-.304f,.123f,.087f,.134f),Section(-.087f,-.016f,.112f,.179f),
            Section(.092f,-.169f,.108f,.161f),Section(.245f,-.187f,.067f,.078f),
            Section(.354f,-.091f,.055f,.08f),Section(.469f,-.048f,.082f,.087f),
            Section(.582f,-.111f,.073f,.069f),Section(.646f,-.167f,0,0)};
        Vector3 RibPoint(float t,float a){
            var r=CrossSection(spine,t);
            float edge=1+.051f*Cos(5*a+PI*.5f)+.033f*Cos(36*t*Tau);
            return V(r.z*Cos(a)*edge,r.y+r.w*Sin(a)*edge,r.x-.038f*Sin(a)*BellCurve(t));
        }
        m.Coat(Body,114,18,RibPoint,(t,a)=>Mix(brass,straw,.39f+.22f*Sin(5*a)+.21f*Sin(35*Tau*t)));
        for(int j=0;j<19;j++){
            float t=.099f+j*.043f;
            Cord(Body,u=>RibPoint(t,u*Tau)*1.001f,Z,u=>.005f+.005f*BellCurve(t),
                (u,a)=>Mix(straw,Bone,.73f),23,5);
            for(int s=-1;s<=1;s+=2){
                float a=PI*.5f*s;
                var knot=RibPoint(t,a);
                var tip=knot+V(0,s*(.034f+.144f*Ramp(.253f,.52f,t)),-.047f);
                Bud(Body,knot-Y*.012f*s,knot+Y*.066f*s,tip,X,.012f,.015f,brass,straw,7,6);
            }
        }
        var mouth=V(0,-.503f,.928f);
        Limb(Body,V(0,-.094f,.561f),V(0,-.296f,.747f),mouth,X,
            t=>new Vector2(.04f,.043f)*(1+.343f*Cos(t*Tau)),(t,a)=>Mix(brass,straw,t),21,13);
        Ellipse(mouth,V(.053f,.041f,.048f),straw,Body,12);
        Ellipse(mouth+V(0,-.029f,.031f),V(.041f,.013f,.029f),kelp,Body,12,Quaternion.Euler(36,0,0));
        for(int s=-1;s<=1;s+=2){
            Lens(V(.07f*s,-.104f,.562f),V(s,.064f,.316f),.038f,Gold);
            Fan(Wing,7,(u,t)=>V(s*(.031f+.144f*t),-.118f+(u-.5f)*(.067f+.126f*t),
                .369f-.194f*t),straw,leaf,Bone,6);
        }
        Fan(Wing,11,(u,t)=>V(.017f*t*Sin(8*u),.101f+.183f*t+.024f*Cos(u*Tau),
            -.792f+.227f*u-.119f*t),leaf,straw,Bone,8);

        // Leafy lobes branch from slender rigid stems on both flanks.
        // Only the tiny clear pectoral and dorsal fins provide propulsion.
        void Branch(Vector3 a,Vector3 step,int index){
            var b=a+step;
            var arch=(a+b)*.5f+X*.053f*Sin(8*index)+Z*.053f;
            float r=step.magnitude;
            var perp=Vector3.Cross(X,step).normalized*(index%2==0?1:-1);
            var across=(perp+X*.67f*Sin(index*3.81f)).normalized;
            Limb(Bell,a,arch,b,X,t=>Vector2.one*(.009f+.016f*(1-t)),
                (t,u)=>Mix(brass,leaf,t),12,7);
            for(int j=0;j<3;j++){
                float t=.291f+.246f*j;
                float side=j==2?0:j==0?-1:1;
                var root=Vector3.Lerp(Vector3.Lerp(a,arch,t),Vector3.Lerp(arch,b,t),t);
                var end=root+step*(j==2?.565f:.34f)+r*(perp*(side*.266f)+X*.16f*Sin(index+j*3));
                var mid=(root+end)*.5f+perp*r*.11f*Cos(index+7*j);
                var width=across*(r*(j==2?.144f:.097f));
                Feather(Bell,0,root,mid,end,width,Mix(leaf,kelp,.68f),Mix(straw,leaf,.41f),10);
                Bristle(root,mid,end,.006f,straw,Bell,0);
            }
        }
        (float t,float x,float y,float z)[] sprouts={
            (.058f,-.067f,-.267f,-.121f),(.172f,.083f,.277f,-.258f),
            (.241f,.007f,-.335f,-.206f),(.316f,-.087f,.438f,-.117f),
            (.418f,.058f,-.47f,-.229f),(.513f,.096f,.304f,-.131f),
            (.592f,-.117f,-.401f,-.091f),(.643f,-.095f,.496f,-.198f),
            (.702f,.116f,-.419f,-.015f),(.786f,.062f,.28f,.037f),
            (.843f,-.073f,-.243f,.052f),(.902f,.033f,.193f,.119f)};
        for(int i=0;i<sprouts.Length;i++){
            var p=sprouts[i];
            Branch(RibPoint(p.t,Sign(p.y)*PI*.5f),V(p.x,p.y,p.z),i);
        }
    }
}
