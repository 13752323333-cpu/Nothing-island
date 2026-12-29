using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
using static ForestMesh;

// A light leaf-shaped pad underneath the traveller. Build it at rider scale,
// so a small fish and the largest ray can share one set of seams and tassels.
internal sealed partial class SkyCaravan {
    readonly Body[] pads=new Body[2];
    Mesh saddle;
    internal void Pad(int slot,Transform rider,bool mounted){
        if(!mounted){
            pads[slot]?.Hide();
            return;
        }
        if(!saddle)saddle=SaddleMesh();
        pads[slot]??=new Body(root,"风叶鞍");
        pads[slot].Set(new RayVoyage.Frame{center=rider.position,rotation=rider.rotation,scale=1},mantle,saddle);
    }
    static Mesh SaddleMesh(){
        var m=new ForestMesh(123,Detail.Distant);
        var gold=C(0xecba67);var leaf=C(0x277167);var seam=C(0x8ed8ae);var deep=C(0x163a41);
        Vector3 Pad(float u,float a){
            float r=Pow(Max(0,Sin(PI*u)),.51f),z=Lerp(-.43f,.44f,u);
            return new Vector3(Cos(a)*r*(.37f+.08f*(1-u)),
                -.037f+.236f*r*Sin(a)+.21f*z*z,z);
        }
        m.Coat(0,18,26,Pad,(u,a)=>Color.Lerp(deep,leaf,InverseLerp(-.13f,.6f,Sin(a))*(.89f+.11f*Cos(u*28))));
        void Braid(System.Func<float,Vector3> f,Color colour,float size,int count=20){
            var pts=new Vector3[count+1];var width=new float[count+1];
            for(int i=0;i<=count;i++){
                float u=(float)i/count;
                pts[i]=f(u);width[i]=size*(.48f+.52f*Sin(PI*u));
            }
            m.Sweep(pts,width,colour,6,0,false,0);
        }
        for(int s=-1;s<=1;s+=2){
            Vector3 Drape(float u,float v){
                float x=.19f+.349f*v;
                float z=(u-.5f)*(.732f-.559f*v*v)-.17f*v;
                return new Vector3(s*x,.125f-.48f*v*v-.115f*v-.124f*z*z,z);
            }
            m.Web(0,16,16,Drape,(u,v)=>Color.Lerp(deep,leaf,.66f+.31f*Cos(PI*u*2+v*3)));
            for(int k=0;k<2;k++){
                float u=.055f+.89f*k;
                Braid(t=>Drape(u,t)+new Vector3(s*.003f,.006f,0),gold,.017f);
            }
            Braid(t=>Drape(.5f,t)+up*.007f,seam,.009f);
            Braid(t=>Pad(.03f+.94f*t,s==1?.35f:PI-.35f),gold,.024f);
            Braid(t=>Pad(.045f+.91f*t,s==1?.56f:PI-.56f),seam,.011f);
            for(int j=0;j<3;j++){
                float start=.22f+j*.19f;
                Braid(t=>Drape(.5f+.33f*t,start+.15f*t)+up*.007f,seam,.013f,7);
            }
            // Side leaves curl around the heels and lead to the two
            // handles. All sizes stay in the rider's local coordinates.
            var heel=Spirit.Stirrup(s);
            var grip=Spirit.Rein(s);
            var face=Spirit.StirrupAngle(s);
            Vector3 Rest(float t,float a){
                float r=Pow(Max(0,Sin(PI*t)),.66f);
                return heel+face*new Vector3(.079f*r*Cos(a),-.022f+.018f*r*Sin(a),.275f*t-.064f);
            }
            m.Coat(0,10,11,Rest,(u,v)=>Color.Lerp(deep,seam,.39f+.33f*Sin(v)));
            Braid(t=>Rest(t,PI),gold,.011f,9);Braid(t=>Rest(t,0),gold,.011f,9);
            Braid(t=>Vector3.Lerp(Pad(.73f,s==1?.516f:PI-.516f),heel+forward*.089f,t)+
                up*(.019f*Sin(PI*t)),deep,.045f,11);
            Braid(t=>Vector3.Lerp(Drape(.91f,.422f),heel-forward*.036f,t)+
                right*(s*.052f*Sin(PI*t)),gold,.013f,9);
            var baseGrip=new Vector3(s*.163f,.106f,.324f);
            Braid(t=>Vector3.Lerp(baseGrip,grip,t)+new Vector3(-s*.035f*Sin(t*PI),0,.047f*Sin(t*PI)),leaf,.029f,13);
            Braid(t=>grip+right*(.204f*t-.102f),gold,.021f,10);
            for(int j=-1;j<=1;j+=2)
                Braid(t=>Vector3.Lerp(baseGrip+right*(j*.035f),grip+right*(j*.096f),t)+
                    new Vector3(j*.043f*Sin(PI*t),0,.071f*Sin(PI*t)),gold,.009f,11);
            var tip=Drape(.5f,.97f);
            m.Coat(1,6,9,(t,a)=>tip+new Vector3(.025f*Cos(a)*Sin(t*PI),.055f-.118f*t,.037f*Sin(a)*Sin(t*PI)),(t,a)=>gold);
        }
        return m.Bake("风叶鞍 · 镶金叶脉");
    }
}
