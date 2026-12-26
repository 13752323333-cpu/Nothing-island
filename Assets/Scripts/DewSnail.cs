using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal sealed partial class WoodlandAnimal {
    void Snail(){
        var mint=C(0x72cea4);var sea=C(0x16796d);var pale=C(0xcce891);
        var bronze=C(0x99482b);var gold=C(0xffdb76);
        // A broad ruffled sole with a raised mantle that closes around the lip.
        Vector3 Sole(float t,float a){
            float r=Sin(PI*t),x=Cos(a),y=Sin(a);
            float flare=1+.19f*Pow(Abs(x),6)+.047f*Sin(62*t+2*a);
            return V(x*r*flare*(.073f+.151f*t),.057f+r*(y>.02f?.118f:.054f)*y,
                -.074f-.556f*Cos(PI*t));
        }
        m.Coat(Moist,close?44:18,close?24:12,Sole,(t,a)=>Color.Lerp(pale,sea,SmoothStep(0,1,Sin(a)*1.84f+.14f)),Foot);
        Limb(Moist,V(0,.086f,.091f),V(0,.141f,.389f),V(0,.432f,.448f),X,
            t=>new Vector2(.157f,.127f)*Pow(4*t*(1-t),.37f),
            (t,a)=>Color.Lerp(mint,pale,SmoothStep(0,1,-Sin(a)*.85f)),18,20,Foot);
        var head=V(0,.351f,.427f);
        Ellipse(head,V(.148f,.118f,.129f),mint,Moist,19);
        for(int s=-1;s<=1;s+=2){
            int first=m.VertexCount;
            var tip=V(s*.132f,.59f,.505f);
            var root=head+V(s*.064f,.058f,0);
            Stem(root,V(.107f*s,.523f,.436f),tip,.031f,.021f,mint,Moist,12);
            Ellipse(tip,V(.063f,.067f,.061f),pale,Moist,16);
            Eye(tip+V(.013f*s,.002f,.051f),V(.34f*s,.1f,1),.041f,.046f,.023f,sea,C(0x4ac5b0),Moist,Feelers);
            var whisker=head+V(.187f*s,-.01f,.158f);
            Stem(head+V(.072f*s,-.041f,.063f),head+V(.126f*s,-.064f,.102f),whisker,.02f,.011f,pale,Moist);
            Pearl(whisker,.018f,gold,Bill);
            m.BindJoint(first,Feelers);
            if(close){
                Stem(head+V(0,-.029f,.126f),head+V(.044f*s,-.036f,.123f),head+V(.076f*s,-.01f,.11f),
                    .0048f,.0035f,sea,Moist,6);
                Ellipse(head+V(.102f*s,-.016f,.09f),V(.022f,.01f,.006f),C(0xffac69),Moist,10,Quaternion.Euler(0,47*s,0));
                for(int j=0;j<8;j++){
                    float t=.44f+.049f*j;
                    var q=Sole(t,s>0?.14f:PI-.14f);
                    Pearl(q,.008f+.003f*Cos(j),pale,Moist,7);
                }
            }
        }
        // A single watertight shell. The suture and rolled lip are relief
        // in the surface, so both flanks meet continuously across the back.
        var center=V(0,.394f,-.083f);
        float Turn(float r)=>Tau*2.36f*Log(1+3.12f*r)/Log(4.12f);
        float Suture(float r,float a)=>.5f+.5f*Cos(Turn(r)-a-1.06f);
        Vector3 ShellPoint(float t,float a){
            float r=Sin(PI*t);
            float seam=Pow(Suture(r,a),9)*SmoothStep(0,1,Min(r*14,(1-r)*6));
            float x=-Cos(PI*t)*(.233f+.023f*Sin(PI*r)-.039f*seam);
            float y=Cos(a)*r,z=Sin(a)*r;
            float flare=Pow(Max(0,z*.84f-y*.54f),5);
            return center+V(x,.307f*y-.028f*flare,.34f*z+.026f*flare);
        }
        Color Stripe(float t,float a){
            float r=Sin(PI*t),phase=Turn(r)-a-1.06f;
            float seam=Suture(r,a);
            var tone=Color.Lerp(C(0xb95b28),C(0xffbd4f),.51f+.46f*Sin(phase));
            tone=Color.Lerp(tone,C(0xffe197),Pow(.5f+.5f*Cos(phase+1.19f),12));
            tone=Color.Lerp(tone,C(0x7d3124),Pow(seam,7));
            return Color.Lerp(C(0x954328),tone,SmoothStep(0,1,r*14));
        }
        m.Coat(Amber,close?108:36,close?57:22,ShellPoint,Stripe,Shell);
        var aperture=center+V(0,-.18f,.219f);
        Ellipse(aperture,V(.157f,.179f,.092f),bronze,Amber,18,Quaternion.Euler(36,0,0));
        int lip=m.VertexCount;
        m.Hoop(aperture,X,V(0,.826f,.564f),.161f,.022f,C(0xffcc73),Amber,close?34:16);
        m.BindJoint(lip,Shell);
        Ellipse(V(0,.15f,-.053f),V(.206f,.078f,.33f),sea,Moist,18);
    }
}
