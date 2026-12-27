using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal sealed partial class WoodlandAnimal {
    void Snail(){
        var skin=C(0x6a5b50);var chest=C(0x4c4037);var fold=C(0xb9a58a);
        var bronze=C(0x6a4429);var silver=C(0xb39f87);
        // The muscular sole widens along the mantle, with a flat pale
        // fringe along the ground. Two pairs of tentacles retract with it.
        Vector3 Sole(float t,float a){
            float r=Sin(PI*t),x=Cos(a),y=Sin(a);
            float flare=1+.172f*Pow(Abs(x),6)+.037f*Sin(69*t+2*a);
            return V(x*r*flare*(.084f+.107f*t),.046f+r*(y>.02f?.117f:.044f)*y,
                -.074f-.556f*Cos(PI*t));
        }
        m.Coat(Moist,close?44:18,close?24:12,Sole,
            (t,a)=>Color.Lerp(fold,skin,Ramp(-.19f,.29f,Sin(a))),Foot);
        var face=new[]{
            Section(.008f,.106f,0,0),Section(.087f,.143f,.134f,.103f),
            Section(.189f,.133f,.158f,.121f),Section(.271f,.116f,.117f,.094f),
            Section(.36f,.141f,.106f,.096f),Section(.433f,.151f,.098f,.081f),
            Section(.483f,.142f,.072f,.058f),Section(.512f,.141f,0,0)
        };
        Loft(Moist,Foot,31,26,(t,a)=>{
            float v=Sin(a);
            var tone=Color.Lerp(chest,skin,Ramp(.27f,.48f,t));
            return Color.Lerp(tone,fold,Ramp(-.076f,-.68f,v));
        },face);
        for(int s=-1;s<=1;s+=2){
            var root=V(s*.047f,.191f,.427f);
            var tip=V(s*.192f,s==1?.391f:.346f,s==1?.57f:.597f);
            var mid=V(s*.121f,.317f,.474f);
            Limb(Moist,root,mid,tip,X,t=>Vector2.one*(.034f-.045f*t+.024f*t*t),
                (t,a)=>Color.Lerp(skin,silver,t),17,12,Feelers);
            int first=m.VertexCount;
            Ellipse(tip,V(.017f,.017f,.02f),silver,Moist,13);
            Ellipse(tip+V(.005f*s,.003f,.015f),V(.007f,.006f,.005f),Dark,Glass,10);
            m.BindJoint(first,Feelers);
            var touch=V(s*.126f,.104f,.547f);
            Limb(Moist,V(s*.048f,.142f,.453f),V(s*.108f,.129f,.495f),touch,
                X,t=>Vector2.one*(.019f-.012f*t),(t,a)=>Color.Lerp(skin,silver,t),11,9,Feelers);
            first=m.VertexCount;
            Pearl(touch,.008f,silver,Moist,9);
            m.BindJoint(first,Feelers);
            if(close)for(int j=0;j<13;j++){
                var point=Sole(.268f+.041f*j,s>0?.213f:PI-.213f);
                Ellipse(point,V(.006f,.007f,.018f),fold,Moist,7);
            }
        }
        int shell=m.VertexCount;
        // A single watertight shell. The suture and rolled lip are relief
        // in the surface, so both flanks meet continuously across the back.
        var center=V(0,.362f,-.083f);
        float Turn(float r)=>Tau*2.83f*Log(1+8.53f*r)/Log(9.53f);
        float Suture(float r,float a)=>.5f+.5f*Cos(Turn(r)-a-1.06f);
        Vector3 ShellPoint(float t,float a){
            float r=Sin(PI*t);
            float seam=Pow(Suture(r,a),9)*SmoothStep(0,1,Min(r*14,(1-r)*6));
            float x=-Cos(PI*t)*(.244f-.024f*Cos(PI*t)+.028f*Sin(PI*r)-.026f*seam);
            float y=Cos(a)*r,z=Sin(a)*r;
            float flare=Pow(Max(0,z*.84f-y*.54f),5);
            return center+V(x,.288f*y-.028f*flare,.34f*z+.026f*flare);
        }
        Color Stripe(float t,float a){
            float r=Sin(PI*t),phase=Turn(r)-a-1.06f;
            float seam=Suture(r,a);
            var tone=Color.Lerp(C(0x422c22),C(0x976641),.43f+.36f*Sin(phase)+.13f*Sin(38*t+5*a));
            float band=Pow(.5f+.5f*Cos(phase*2+1.14f),8);
            tone=Color.Lerp(tone,C(0xc5a36f),band);
            tone=Color.Lerp(tone,C(0x35251d),Pow(seam,6));
            return Color.Lerp(fold,tone,Ramp(.05f,.21f,r));
        }
        m.Coat(Amber,close?108:36,close?57:22,ShellPoint,Stripe,Shell);
        var aperture=center+V(0,-.18f,.219f);
        Ellipse(aperture,V(.157f,.179f,.092f),bronze,Amber,18,Quaternion.Euler(36,0,0));
        m.Hoop(aperture,X,V(0,.826f,.564f),.163f,.018f,C(0xbc9b69),Amber,close?34:16);
        m.RotateFrom(shell,center,Quaternion.Euler(0,-8,-13));
        m.BindJoint(shell,Shell);
        Ellipse(V(0,.15f,-.053f),V(.206f,.078f,.33f),skin,Moist,18);
    }
}
