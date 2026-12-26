using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// The same little hare waits in the cedar grove and carries the flower
// basket. Ears have a concave inner surface and a softly rolled pale rim.
internal static class ShoreHare {
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    static readonly Color Pale=C(0xfff3d8),Cream=C(0xf4ddb7),Honey=C(0xce8b46),
        Rust=C(0xb54b38),Ink=C(0x301d2b),Pink=C(0xe89d91);
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    public static void Build(ForestMesh m,bool carrying,bool onStage=true){
        bool lit=carrying && onStage;
        int fur=lit?2:5,eye=lit?2:6,glint=lit?3:7;
        var face=V(0,1.038f,.193f);
        void Tuft(Vector3 start,Vector3 d,Vector3 w,Vector3 bow,Color col){
            m.Vane(start,d,w,bow,col,Pale,fur);
        }
        m.Oval(V(0,.533f,-.058f),V(.343f,.461f,.35f),Cream,fur,23,14);
        m.Oval(V(0,.545f,.108f),V(.294f,.389f,.269f),Pale,fur,18,12);
        m.Oval(V(0,.408f,-.41f),V(.186f,.182f,.21f),Pale,fur,15,9);
        for(int i=-1;i<=1;i+=2){
            var x=i*X;
            m.Oval(V(i*.276f,.312f,-.135f),V(.203f,.283f,.288f),Cream,fur,17,10);
            m.Oval(V(i*.288f,.104f,.102f),V(.167f,.106f,.276f),Pale,fur,17,10);
            for(int toe=-1;toe<=1;toe++){
                var q=V(i*.293f+toe*.064f,.088f,.326f-.02f*Abs(toe));
                m.Oval(q,V(.055f,.057f,.083f),Pale,fur,8,5);
            }
            var shoulder=V(i*.239f,.698f,.068f);
            var paw=carrying?V(i*.279f,.717f,.618f):V(i*.148f,.461f,.357f);
            m.StemArc(shoulder,shoulder+x*.084f+Z*.146f-Y*.124f,paw,.119f,.082f,Cream,12,fur);
            m.Oval(paw,V(.098f,.124f,.107f),Pale,fur,12,8);
            for(int j=0;j<8;j++){
                var q=V(i*(.222f+j*.015f),.671f-.043f*j,.265f-.015f*j);
                Tuft(q,-Y*.13f+x*.068f,x*.018f,Z*.015f,Cream);
            }
        }
        // Vermilion ribbon, enamel bead and the small bell carried on the chest.
        m.Hoop(V(0,.772f,.122f),X,Z,.274f,.054f,Rust,2,32);
        for(int i=-1;i<=1;i+=2){
            var pos=V(.193f*i,.763f,.327f);
            m.StemArc(pos,V(i*.11f,.719f,.39f),V(0,.675f,.421f),.018f,.014f,Honey,8,1);
            m.Vane(pos,V(.164f*i,-.208f,-.028f),V(.055f,.026f,.006f),-Y*.02f,Rust,C(0xcc6540),1);
        }
        m.Oval(V(0,.645f,.422f),V(.084f,.083f,.076f),Honey,1,16,9);
        m.Hoop(V(0,.649f,.421f),X,Z,.084f,.009f,Pale,1,22);
        m.Oval(V(0,.638f,.493f),V(.022f,.037f,.016f),C(0xffe196),3);
        m.Oval(face,V(.378f,.335f,.341f),Cream,fur,26,18);
        m.Oval(face+V(0,-.077f,.121f),V(.346f,.231f,.257f),Pale,fur,21,12);
        for(int s=-1;s<=1;s+=2){
            var side=X*s;
            for(int j=0;j<7;j++){
                Vector3 cheek=face+V(.262f*s,.053f-j*.028f,.126f);
                Tuft(cheek,side*(.14f+.025f*Sin(j))-.053f*Y,Y*.041f,Z*.052f,Pale);
            }
            m.Oval(face+V(s*.22f,-.068f,.292f),V(.072f,.031f,.029f),Pink,fur,12,6);
            var at=face+V(.181f*s,.027f,.303f);
            m.Oval(at+Y*.013f-Z*.029f,V(.104f,.104f,.046f),C(0xf1cea6),fur,14,8);
            m.Iris(at,V(.064f,.079f,.046f),Ink,Honey,Pale,eye,glint);
            m.StemArc(at-side*.057f+Y*.021f,at+Y*.106f,at+side*.079f+Y*.051f,
                .007f,.004f,Ink,6,eye);
            m.Oval(face+V(.057f*s,-.081f,.347f),V(.079f,.061f,.06f),Pale,fur,12,7);
            for(int j=0;j<3;j++)m.StemArc(face+V(.093f*s,-.089f,.385f),
                face+V(.251f*s,-.059f-.036f*j,.415f),face+V(.389f*s,-.039f-.068f*j,.43f),
                .004f,.001f,C(0xd7b394),5,1);
            m.StemArc(face+V(0,-.077f,.412f),face+V(.037f*s,-.125f,.409f),
                face+V(.084f*s,-.11f,.401f),.006f,.003f,C(0x854a3e),6,1);
            Ear(m,face,s,fur);
        }
        m.Oval(face+V(0,-.052f,.406f),V(.038f,.026f,.021f),C(0xab615b),fur,11,7);
        for(int j=0;j<7;j++)Tuft(face+V(.018f*(j-3),.233f,.082f),
            V((j-3)*.026f,.133f+.021f*Sin(j*3),.017f),X*.034f,Z*.069f,Cream);
    }
    static void Ear(ForestMesh m,Vector3 face,int sign,int kind){
        Vector3 At(float u,float v,bool back=false){
            float bell=Pow(Max(0,Sin(PI*u)),.56f);
            float height=sign>0?.876f:.749f;
            var center=face+V(sign*(.139f+.173f*u+.072f*Sin(PI*u)),.18f+height*u,
                -.041f+u*.187f-.19f*Sin(PI*u));
            return center+V(.139f*v*bell,-sign*.027f*v*bell,
                (back?-.083f*(1-v*v):.008f+.044f*Sin(Abs(v)*PI))*bell);
        }
        int n=20;
        for(int i=0;i<n;i++){
            float u=i/(float)n,w=(i+1)/(float)n;
            for(int j=-7;j<7;j++){
                float a=j/7f,b=(j+1)/7f;
                Color inner=u<.14f||u>.86f||Abs(j+.5f)>4.5f?Pale:Color.Lerp(Pink,C(0xf8c0ab),Abs(a));
                m.Quad(At(u,a),At(u,b),At(w,b),At(w,a),inner,kind);
                m.Quad(At(u,b,true),At(u,a,true),At(w,a,true),At(w,b,true),Cream,kind);
            }
        }
    }
}
