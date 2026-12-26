using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal sealed partial class DewFriends {
    static readonly Color Indigo=C(0x194377),Pool=C(0x358fd0),Ice=C(0xa7ffed),Moon=C(0xd8fbf4);
    void Whale(){
        // Single spine from tail peduncle to the blunt forehead. The
        // pleated ventral grooves and dorsal mottling follow those sections.
        Vector3 Spine(float t,float a){
            float w=Sqrt(Max(0,4*t*(1-t)))*(.223f+.789f*SmoothStep(0,1,(t-.113f)*2.1f));
            w+=.127f*Sin(PI*Pow(t,3.3f));
            float belly=SmoothStep(0,1,-Sin(a)*1.55f)*SmoothStep(0,1,t*3.14f-1.19f);
            w*=1-.0076f*belly*Cos(a*32);
            return V(.547f*w*Cos(a),.351f*Pow(1-t,3)+.503f*w*Sin(a),-1.518f+2.981f*t);
        }
        m.Coat(Whalebone,46,52,Spine,(t,a)=>{
            float mask=SmoothStep(0,1,(-Sin(a)-.321f+.117f*Sin(9*t))*7.4f);
            var blue=Color.Lerp(Pool,Indigo,Sin(a)*.972f);
            var white=Color.Lerp(Ice,Moon,.52f-.39f*Cos(32*a));
            return Color.Lerp(blue,white,mask);
        },30);
        for(int side=-1;side<=1;side+=2){
            var sideAxis=side*X;
            Eye(Spine(.782f,side==1?-.099f:PI+.099f),V(.899f*side,-.134f,.41f),
                .077f,.084f,.046f,Indigo,C(0x49b8d4),Whalebone,31);
            int first=m.VertexCount;
            for(int i=0;i<14;i++){
                float t=.386f+.032f*i;
                float a=.58f+.118f*Sin(i*2.43f)+.187f*Cos(i*2.997f);
                var q=Spine(t,side==1?a:PI-a);
                Pearl(q,.013f+.017f*Abs(Cos(2.37f*i)),i%3==0?Ice:Moon,Glow,11);
            }
            var a0=Spine(.804f,side==1?-.319f:PI+.319f);
            for(int i=1;i<=16;i++){
                float angle=.317f+.013f*Cos(i*PI/9);
                var b=Spine(.804f+.196f*i/16,side==1?-angle:PI+angle);
                m.Tube(a0,b,.009f,.008f,Indigo,6,Whalebone,false);
                a0=b;
            }
            m.BindJoint(first,30);
            Limb(Whalebone,sideAxis*.38f+V(0,-.107f,.24f),sideAxis*.953f+V(0,-.205f,.17f),
                sideAxis*1.191f+V(0,-.223f,-.519f),Z,
                t=>new Vector2(.207f,.062f)*Sqrt(4*t*(1-t))*(1.27f-.683f*t),
                (t,a)=>Color.Lerp(Pool,Ice,Max(side*Sin(a)*2,t*t)),22,18,32);
            Limb(Whalebone,V(0,.297f,-1.322f),sideAxis*.329f+V(0,.374f,-1.434f),
                sideAxis*.708f+V(0,.437f,-1.889f),Z,
                t=>new Vector2(.231f,.091f)*Sqrt(4*t*(1-t))*(1.31f-.648f*t),
                (t,a)=>Color.Lerp(Indigo,Ice,t*t),19,15,30);
        }
        Bud(Whalebone,V(0,.316f,-.043f),V(0,.732f,-.129f),V(0,.611f,-.614f),X,
            .084f,.172f,Pool,Ice,15,12,30);
        for(int i=-1;i<=1;i+=2){
            var tip=Spine(.723f,PI*.5f+i*.092f);
            int k=m.VertexCount;
            Ellipse(tip,V(.023f,.012f,.049f),Indigo,Ink,9);
            m.BindJoint(k,30);
            k=m.VertexCount;
            var start=tip-Y*.011f;
            Bud(Glow,start,start+V(.059f*i,.369f,.012f),start+V(.225f*i,.224f,-.113f),X,
                .017f,.021f,Ice,Moon);
            Pearl(start+V(.243f*i,.187f,-.131f),.023f,Ice,Glow);
            m.BindJoint(k,33,tip.y);
        }
    }
    void Jelly(){
        var lilac=C(0x8170ed);var orchid=C(0xe5aeff);var rose=C(0xfe84c1);
        // Radial lobes, a scalloped fringe, and a padded concave bell.
        Vector3 Cap(float t,float a){
            float u=PI*t,w=Sin(u),h=t>.5f?-.357f*Cos(u):-.111f*Sqrt(Max(0,w));
            float ripple=Cos(12*a)*w*w;
            return V(.601f*w*Cos(a),.438f+h-.041f*ripple,.601f*w*Sin(a))+
                Rad(a)*(.031f*ripple*w);
        }
        m.Coat(Bell,34,84,(t,a)=>Cap(t,-a),(t,a)=>
            Color.Lerp(Color.Lerp(Ice,lilac,t),orchid,.146f+.36f*Pow(.5f+.5f*Cos(a*12),3)),40);
        for(int i=0;i<12;i++){
            float angle=i*Tau/12;
            var dir=Rad(angle);
            var axis=Rad(angle+PI/2);
            int first=m.VertexCount;
            var rim=Cap(.505f,angle);
            Bud(Glow,rim+Y*.023f-dir*.018f,rim-Y*.16f-dir*.078f,rim-Y*.097f-dir*.248f,axis,
                .138f,.072f,i%2==0?rose:lilac,Moon,15,13);
            for(int j=2;j<7;j++){
                var q=Cap(.527f+.051f*j,angle);
                Pearl(q,.041f-.0035f*j,i%3==0?Ice:Moon,Glow,7);
            }
            m.BindJoint(first,40);
            float h=.777f+.252f*Cos(i*2.54f);
            Vector3 Fan(float t)=>dir*(.431f+.124f*Sin(i+7*t)*t-.112f*t)
                +axis*(.087f*Sin(t*Tau*2+i)*t)+Y*(.393f-t*h);
            m.Coat(Filament,32,8,(t,a)=>{
                float r=.029f+.018f*Cos(i+t*17);
                return Fan(t)+axis*(r*Cos(a))-dir*(.026f*Sin(a));
            },(t,a)=>Color.Lerp(i%2==0?rose:lilac,Ice,t),41);
            first=m.VertexCount;
            Pearl(Fan(1),.039f,i%2==0?Ice:orchid,Glow,13);
            m.BindJoint(first,41);
        }
        for(int i=0;i<5;i++){
            var dir=Rad(i*Tau/5);
            var axis=Rad(i*Tau/5+PI/2);
            m.Coat(Filament,38,12,(t,a)=>{
                float w=Pow(Max(0,Sin(PI*t)),.67f);
                return Y*(.408f-t*(1.153f+.094f*Cos(i)))+dir*(.173f+.098f*Sin(12*t+i))
                    +axis*(.095f*Cos(a)*w+.055f*Sin(19*t+i))-dir*(.059f*Sin(a)*w);
            },(t,a)=>Color.Lerp(orchid,Moon,t),42);
        }
        for(int s=-1;s<=1;s+=2){
            Eye(V(.201f*s,.533f,.546f),V(.36f*s,.34f,1),.063f,.081f,.042f,Indigo,Leaf,Bell,43);
        }
    }
}
