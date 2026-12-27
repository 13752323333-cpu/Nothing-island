using UnityEngine;
using static UnityEngine.Mathf;

// The glow is a distance cue, not the size of the beetle. Only a lens
// close enough to see the actual insect requests a shared detailed mesh.
internal sealed class LanternBeetle:CreatureArt {
    internal const float Length=.0132f;
    const int Cuticle=8,Sheath=9,Light=10,Vein=11;
    const int Elytron=15,Flight=16,Feelers=17;
    static readonly Color Black=ForestMesh.C(0x211f20),Back=ForestMesh.C(0x242629),
        GoldEdge=ForestMesh.C(0xd7b972),Rose=ForestMesh.C(0xe85735),Joint=ForestMesh.C(0x493229);
    internal LanternBeetle(ForestMesh mesh):base(mesh,true){}
    internal void Build(){
        // Abdomen is ribbed, the two ventral lantern segments lie under
        // the wing cases. The small head is partly hidden by the shield.
        for(int i=0;i<7;i++){
            float z=.11f-.088f*i;
            float width=.14f-.064f*Ramp(3,7,i);
            Ellipse(V(0,-.018f,z),V(width,.066f,.084f),
                i==4 || i==5?ForestMesh.C(0xf6e872):Joint,i==4 || i==5?Light:Cuticle,11);
        }
        Loft(Cuticle,0,11,17,(t,a)=>{
            float fromEdge=Abs(Cos(a));
            float rim=Max(fromEdge,Ramp(.59f,1,t));
            var mantle=Color.Lerp(Rose,Black,Ramp(.514f,.193f,fromEdge+.837f*Abs(t-.513f)));
            return Color.Lerp(mantle,GoldEdge,Ramp(.71f,.9f,rim));
        },Section(.096f,.017f,0,0),Section(.143f,.034f,.149f,.059f),
          Section(.26f,.033f,.146f,.088f),Section(.371f,.012f,.116f,.066f),
          Section(.408f,.003f,0,0));
        Ellipse(V(0,-.027f,.389f),V(.089f,.062f,.093f),Black,Cuticle,11);
        for(int s=-1;s<=1;s+=2){
            var eye=V(.074f*s,-.026f,.422f);
            Ellipse(eye,V(.032f,.042f,.041f),Black,3,10);
            var stem=V(.044f*s,-.012f,.446f);
            Limb(Cuticle,stem,V(.104f*s,.035f,.648f),V(.247f*s,.072f,.729f),X,
                t=>Vector2.one*(.01f*(1-.73f*t)*(.96f+.13f*Cos(22*PI*t))),
                (t,a)=>Color.Lerp(Black,Joint,.44f+.38f*Sin(22*PI*t)),30,6,Feelers);
            var hinge=V(.083f*s,.064f,.147f);
            int wing=m.VertexCount;
            Limb(Sheath,hinge,V(.105f*s,.141f,-.182f),V(.068f*s,-.017f,-.514f),X,
                t=>new Vector2(.081f,.043f)*Pow(Max(0,Sin(PI*t)),.221f),
                (t,a)=>Color.Lerp(Back,GoldEdge,Ramp(.79f,.989f,Abs(Cos(a)))),20,21);
            m.BindJoint(wing,Elytron,s);
            // A single curved membrane behind the elytron. All of its
            // veins belong to the same hinge, including the inner edge.
            wing=m.VertexCount;
            Vector3 WingPoint(float u,float t){
                float width=.007f+.058f*Pow(Max(.001f,Sin(PI*t)),.62f);
                return V(s*(.083f+.022f*t+(u-.5f)*width*2),
                    .028f+.021f*Sin(t*PI)-.033f*t+.004f*Sin(u*PI*4),
                    .139f-(.647f-.085f*Pow(u,3))*t-u*.014f);
            }
            var honey=ForestMesh.C(0xcba773);
            var glass=ForestMesh.C(0x7a654f);
            m.Web(Vein,12,18,WingPoint,(u,t)=>Color.Lerp(glass,honey,
                .31f+.26f*Cos(u*PI*8)+.19f*Sin(t*PI)));
            for(int n=0;n<=4;n++){
                float u=n*.25f;
                m.Coat(Vein,14,5,(t,a)=>{
                    float r=(t==0 || t==1)?0:.0034f-.0023f*t;
                    return WingPoint(u,t)+V(r*Cos(a),-r*Sin(a),0);
                },(t,a)=>Color.Lerp(Joint,GoldEdge,t));
            }
            m.BindJoint(wing,Flight,s);
            for(int j=0;j<3;j++){
                float z=.21f-.132f*j;
                var coxa=V(.079f*s,-.032f,z);
                var knee=V((.179f+.023f*j)*s,-.066f,z+.111f*(1-j));
                var heel=V((.208f+.019f*j)*s,-.179f,z+.16f*(1-j));
                var foot=heel+V(.047f*s,-.022f,-.046f*j+.024f);
                Stem(coxa,(coxa+knee)*.5f,knee,.019f,.012f,Joint,Cuticle,5);
                Stem(knee,(knee+heel)*.5f,heel,.013f,.007f,Black,Cuticle,5);
                Stem(heel,(heel+foot)*.5f-Y*.016f,foot,.008f,.002f,Joint,Cuticle,5);
            }
        }
    }
}
