using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// The same longitudinal sections define the root of each fin and the
// pattern on the scales. The head, eyes and mouth move as one rigid unit.
internal sealed class CloudKoi:CreatureArt {
    const int Hide=1,Sail=2,Vein=3,Brush=4,Ridge=5,DetailInk=6;
    static readonly Color Red=C(0xad4b31),Copper=C(0xde8244),Flax=C(0xf4d6a4),
        Rice=C(0xffefd4),Lake=C(0x2d6259),Umber=C(0x633431);
    readonly bool swallow;
    CloudKoi(ForestMesh m,bool fine,bool forked):base(m,fine){swallow=forked;}
    internal static Mesh Make(bool fine,bool swallow){
        var f=new ForestMesh(117,Detail.Distant);
        var koi=new CloudKoi(f,fine,swallow);
        koi.Shape();
        var mesh=f.Bake(swallow?"燕尾云锦":"纱翅云锦");
        var box=mesh.bounds;box.Expand(new Vector3(1.72f,2.581f,1.164f));mesh.bounds=box;
        return mesh;
    }
    static Vector3 Body(float t,float a){
        float w=Pow(Max(0,Sin(PI*t)),.594f)*(.36f+t*1.252f);
        return V(Cos(a)*.309f*w,Sin(a)*.367f*w+.067f*Sin(t*PI)-.035f,1.989f*t-1.092f);
    }
    static Color Pattern(float t,float a){
        float pigment=.61f+.236f*Cos(t*26+2*Cos(a*2.15f))+.34f*Sin(t*16-Sin(a*3.18f));
        var coat=Color.Lerp(Copper,Red,Clamp01(Sin(a)+.16f));
        coat=Color.Lerp(Flax,coat,SmoothStep(0,1,pigment*1.764f-.139f));
        return Color.Lerp(coat,Rice,SmoothStep(0,1,-Sin(a)*2.14f-.27f));
    }
    void Shape(){
        m.Coat(Hide,close?43:14,close?36:12,Body,Pattern);
        for(int s=-1;s<=1;s+=2){
            var look=V(s,.184f,.435f).normalized;
            var eye=Body(.833f,s>0?.203f:PI-.203f)+look*.014f;
            Ellipse(eye-look*.022f,V(.119f,.114f,.049f),Gold,DetailInk,14,Quaternion.LookRotation(look));
            Eye(eye,look,.097f,.099f,.045f,Umber,C(0x9c6438),DetailInk,0);
            AirFin(s);Fork(s);
            if(!close)continue;
            // Gill crescent, cheek spots and second pair of smaller fins.
            Vector3 Cheek(float t){
                float phi=.913f-t*1.622f;
                return Body(.738f-.061f*Sin(t*PI),s>0?phi:PI-phi)+X*s*.008f;
            }
            Line(Cheek,.014f,.012f,Gold,DetailInk,10);
            for(int k=0;k<3;k++)
                Pearl(Cheek(.51f+.103f*k)+Z*(.09f+.018f*k),.018f,Flax,DetailInk,7);
            Bud(Brush,V(.103f*s,-.112f,-.268f),V(.327f*s,-.27f,-.51f),
                V(.491f*s,-.231f,-.857f),Y,.084f,.033f,Red,Gold,9,7);
            var nose=V(s*.074f,-.046f,.861f);
            Line(t=>nose+V(s*(t*.343f+.03f*Sin(t*4)),-.127f*t-.129f*Sin(t*PI)+.044f*t*t,
                .083f*Sin(t*PI)-t*t*.35f),.018f,.003f,Gold,DetailInk,13);
            Pearl(V(s*.098f,.065f,.816f),.019f,Umber,DetailInk,8);
        }
        if(close){
            m.Hoop(V(0,-.035f,.88f),X,Y*.626f,.078f,.02f,Red,DetailInk,22);
            Ellipse(V(0,-.033f,.894f),V(.061f,.032f,.012f),Umber,DetailInk,10);
        }
        m.Web(Ridge,close?20:8,close?7:3,(u,v)=>{
            var q=Body(.191f+.456f*u,PI*.5f);
            return q+V(.023f*v*Sin(u*PI*6),-.021f+v*(.073f+.151f*Sin(PI*u)),v*(-.343f+.142f*u));
        },(u,v)=>Color.Lerp(Red,Gold,v));
    }
    void Line(System.Func<float,Vector3> sample,float a,float b,Color c,int id,int steps=10){
        var nodes=new Vector3[steps+1];var radii=new float[steps+1];
        for(int j=0;j<=steps;j++){
            float u=j/(float)steps;
            nodes[j]=sample(u);radii[j]=Lerp(a,b,u);
        }
        m.Sweep(nodes,radii,c,5,id,false,.012f);
    }
    void AirFin(int s){
        // A curved ray fan. Increasing the sweep on the leading ray gives
        // one morph a pointed wing, the second a round trailing veil.
        Vector3 At(float u,float v){
            float reach=swallow?.267f+1.051f*Pow(u,.691f):
                .421f+.838f*Pow(Max(.001f,Sin(PI*(u*.813f+.047f))),.738f);
            float x=.211f+v*(reach-.029f*Cos(Tau*u*8));
            float y=-.066f+.096f*Sin(PI*v)+v*(u*.241f-.038f+.023f*Cos(PI*16*u));
            float z=.413f*u-.14f+v*(u*.364f-.914f)-.298f*v*v;
            return V(x*s,y,z);
        }
        m.Web(Sail,close?48:10,close?15:4,At,(u,v)=>{
            var hue=Color.Lerp(Lake,Flax,.314f+.52f*v+.197f*Cos(u*PI));
            return Color.Lerp(hue,Gold,SmoothStep(0,1,18*(v-.91f)));
        });
        if(!close)return;
        for(int j=0;j<=8;j++){
            float u=j*.125f;
            Line(t=>At(u,t),.017f,.004f,j%2==0?Gold:Flax,Vein,9);
        }
    }
    void Fork(int s){
        // Paired lobes meet the caudal peduncle, then fork and curl out.
        Vector3 At(float u,float v){
            float h=(.02f+u*.074f)*(1-v)+(.061f+.538f*u)*v+
                .095f*v*Sin(u*PI)+.105f*Sin(v*PI)*u;
            float z=-.811f-v*(.712f+.42f*u)-.123f*v*v-(swallow?.29f*u*v:0)-.198f*v*Sin(PI*u)+.022f*v*Cos(6*Tau*u);
            return V(.12f*s*v*Sin(v*5+u)+.013f*v*Cos(u*Tau*6),s*h-.045f,z);
        }
        m.Web(Brush,close?36:8,close?16:5,At,(u,v)=>
            Color.Lerp(Color.Lerp(Red,Copper,u),Rice,Clamp01(v*(.397f+.291f*Sin(u*PI))+.516f*v*v*v)));
        if(!close)return;
        for(int j=0;j<=6;j++){
            float u=j/6f;
            Line(t=>At(u,t),.014f,.003f,j%3==0?Gold:Copper,Brush,10);
        }
    }
}
