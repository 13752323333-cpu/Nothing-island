using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal sealed partial class DewFriends {
    void Whale(){
        var slate=C(0x354357);var dorsal=C(0x1f2936);
        var white=C(0xd1d6cf);var silver=C(0x879499);var night=C(0x141924);
        var spine=new[]{
            Section(-1.596f,.077f,0,0),Section(-1.473f,.099f,.132f,.061f),
            Section(-1.277f,.101f,.083f,.098f),Section(-.974f,.079f,.106f,.148f),
            Section(-.726f,.05f,.141f,.204f),Section(-.412f,.036f,.198f,.271f),
            Section(-.057f,.031f,.267f,.319f),Section(.343f,.018f,.314f,.339f),
            Section(.596f,.008f,.312f,.32f),Section(.839f,.004f,.276f,.268f),
            Section(1.113f,-.032f,.213f,.198f),Section(1.39f,-.073f,.138f,.138f),
            Section(1.531f,-.085f,.084f,.086f),Section(1.604f,-.091f,0,0)
        };
        float Jaw(float t)=>-.198f+.263f*Ramp(.637f,.807f,t)-.05f*Sin(25*t);
        Vector3 Flank(float t,float a){
            var r=CrossSection(spine,t);
            float v=Sin(a);
            float pleat=Ramp(.364f,.71f,t)*Ramp(-.156f,-.52f,v);
            float w=1+.014f*pleat*Cos(40*a)-.026f*Ramp(.64f,.78f,t)*(1-Ramp(.015f,.083f,Abs(Jaw(t)-v)));
            return V(Cos(a)*r.z*w,r.y+v*r.w*w,r.x);
        }
        m.Coat(Whalebone,64,96,Flank,(t,a)=>{
            float v=Sin(a);
            float chin=Ramp(-.49f,-.91f,v+.066f*Sin(31*t+9*a))*Ramp(.27f,.69f,t);
            var skin=Color.Lerp(dorsal,slate,Ramp(.69f,-.116f,v));
            return Color.Lerp(skin,Color.Lerp(silver,white,.57f+.36f*Cos(40*a)),chin);
        },30);
        for(int s=-1;s<=1;s+=2){
            Vector3 Side(float t,float a)=>Flank(t,s>0?a:PI-a);
            var eye=Side(.629f,-.176f);
            var norm=V(s,-.113f,.216f).normalized;
            int start=m.VertexCount;
            var basis=Quaternion.LookRotation(norm);
            Ellipse(eye-norm*.012f,V(.061f,.044f,.022f),slate,Whalebone,16,basis);
            Ellipse(eye,V(.039f,.028f,.013f),night,Whalebone,15,basis);
            m.BindJoint(start,30);
            Eye(eye+norm*.009f,norm,.024f,.021f,.009f,night,C(0x835f35),Whalebone,31);
            Bristle(eye+V(.008f*s,.013f,-.053f),eye+V(.022f*s,.068f,-.011f),
                eye+V(-.007f*s,.027f,.073f),.007f,silver,Whalebone,30);
            // The mouth follows the upper lip and narrows towards the chin.
            m.Coat(Whalebone,43,7,(u,a)=>{
                float t=.657f+.343f*u;
                float w=.008f*Sqrt(4*u*(1-u));
                return Side(t,Asin(Jaw(t)))+V(Cos(a)*w,Sin(a)*w,0);
            },(t,a)=>night,30);
            start=m.VertexCount;
            for(int i=0;i<10;i++){
                float t=.689f+.0299f*i;
                float h=.28f+.15f*t+.081f*Sin(1.24f*i);
                float w=.011f+.006f*Cos(1.83f*i);
                Ellipse(Side(t,h),V(w,w*.93f,w*1.17f),i%3==1?slate:dorsal,Whalebone,9);
                if(i%2==0)Ellipse(Side(t,-.35f),V(.012f,.01f,.015f),silver,Whalebone,7);
            }
            var vent=Side(.634f,PI*.5f-.102f);
            Ellipse(vent,V(.018f,.01f,.052f),night,Ink,12,Quaternion.Euler(0,s*11,0));
            m.BindJoint(start,30);
            // A long, swept pectoral with a scalloped leading edge. The pale
            // underside rolls into view as the calf banks and raises a fin.
            m.Coat(Whalebone,44,19,(u,a)=>{
                float w=Pow(4*u*(1-u),.514f)*(1.25f-.596f*u);
                float v=Cos(a);
                float knots=.014f*Ramp(.39f,.93f,v)*Cos(56*u);
                float reach=.247f+u*.867f;
                return V(s*reach,-.071f-.248f*u+.103f*Sin(PI*1.89f*u)-s*w*.034f*Sin(a),
                    .421f-.635f*u*u+w*(.129f*v+knots));
            },(u,a)=>{
                float pearl=Ramp(-.14f,.24f,Sin(a)*s-.21f*Cos(57*u));
                return Color.Lerp(Color.Lerp(dorsal,silver,u*.54f),white,pearl);
            },32);
            // The two flukes meet at the peduncle, with a V in the trailing edge.
            m.Coat(Whalebone,28,17,(u,a)=>{
                float w=Pow(4*u*(1-u),.363f)*(.219f-.102f*u);
                return V(s*(.696f*u-.019f),.109f+.11f*u*u-s*.249f*w*Sin(a),
                    -1.451f-.371f*u*u+.041f*Sin(PI*u)+w*Cos(a));
            },(t,a)=>Color.Lerp(dorsal,silver,Ramp(.03f,.68f,s*Sin(a))*.9f),30);
        }
        int ridge=m.VertexCount;
        for(int i=0;i<8;i++){
            var point=Flank(.723f+i*.034f,PI*.5f);
            Ellipse(point,V(.013f,.009f,.025f),slate,Whalebone,9);
        }
        m.BindJoint(ridge,30);
        Limb(Whalebone,V(0,.217f,-.162f),V(0,.426f,-.472f),V(0,.431f,-.637f),X,
            t=>new Vector2(.051f,.153f)*Sqrt(4*t*(1-t))*(1.41f-1.36f*t),
            (t,a)=>Color.Lerp(slate,dorsal,t),22,13,30);
    }
    // Aurelia. The small pool version keeps the same envelope, joints and
    // pulse but uses fewer radial sections and a coarser tentacle fringe.
    internal void Jelly(bool pool=false){
        var rim=C(0xb3e1ee);var veil=C(0x769ebc);var flesh=C(0xb5c2e9);
        var edge=C(0xe1e9e8);var core=C(0xe6bfda);
        Vector3 Cap(float t,float a){
            float u=PI*t;
            float w=Max(0,Sin(u));
            float h=(t<.5f?.182f:.27f)*Abs(Cos(u));
            float ripple=.011f*Cos(a*16)*w*w*w;
            float r=.596f*w+.31f*ripple;
            return V(r*Cos(a),.008f+h+ripple,-r*Sin(a));
        }
        m.Coat(Bell,pool?18:32,pool?48:80,Cap,(t,a)=>{
            float lip=1-Ramp(.01f,.168f,Abs(t-.5f));
            return Color.Lerp(veil,rim,lip);
        },40);
        int count=pool?32:84;
        for(int i=0;i<count;i++){
            float angle=i*Tau/count;
            var normal=Rad(-angle);
            var side=Rad(PI*.5f-angle);
            var start=Cap(.5f,angle);
            float h=.067f+.042f*Cos(i*2.149f);
            Limb(Filament,start,start-Y*(h*.63f)-normal*.019f,
                start-Y*h-normal*.046f+side*(.012f*Sin(i*3.1f)),side,
                u=>Vector2.one*(pool?.004f:.0026f)*(1.17f-u),
                (t,a)=>Color.Lerp(rim,veil,t),pool?5:8,5,41);
        }
        for(int i=0;i<4;i++){
            float angle=i*PI*.5f+.27f;
            var outward=Rad(angle);var across=Rad(angle+PI*.5f);
            // Four horseshoe-shaped organs seen through the dorsal surface.
            m.Coat(Glow,pool?17:27,pool?5:8,(u,a)=>{
                float turn=(u-.5f)*5.34f;
                var radius=outward*Cos(turn)+across*Sin(turn);
                var center=outward*.193f+radius*.111f;
                center.y=.207f-.36f*center.sqrMagnitude;
                float w=Pow(4*u*(1-u),.38f);
                return center+radius*(w*.026f*Cos(a))+Y*(w*.019f*Sin(a));
            },(t,a)=>Color.Lerp(core,edge,.45f+.3f*Sin(a)),40);
            // Each oral arm is a thin pleated curtain, folded around its
            // central groove. The pleats get wider towards the free edge.
            for(int flank=-1;flank<=1;flank+=2){
                int s=flank;
                float length=.716f+.057f*Sin(i*1.74f);
                m.Coat(Filament,pool?31:63,pool?8:14,(t,a)=>{
                    float f=.5f+.5f*Cos(a);
                    float pleat=Sin(39*t+1.61f*f+4*i+s);
                    float v=Pow(4*t*(1-t),.39f)*(1.23f-.76f*t);
                    float r=.054f+.069f*Sin(5*t+1)-.041f*t+.033f*Sin(8*t+i);
                    float hem=.139f*f*(1+.055f*pleat)+.037f*Sin(14*t+i);
                    return Y*(.172f-t*length+.009f*pleat*f)+
                        outward*(r+v*hem)+across*(.049f*t*Cos(14*t+i)+v*(s*(.034f+.021f*f*pleat)+.008f*Sin(a)));
                },(t,a)=>Color.Lerp(flesh,edge,Ramp(.387f,.961f,Cos(a))),42);
            }
        }
    }
}
