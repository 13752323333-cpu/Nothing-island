using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal sealed partial class ReefAnimal {
    static Vector3 Crown(float f,float a){
        float s=Sin(f*1.767f);
        float edge=Pow(f,4);
        return Rad(a)*(s*(1.094f+.032f*Cos(16*a)*edge))+
            Y*(1.013f*Cos(f*1.559f)+.067f*edge*Cos(16*a));
    }
    internal static ForestMesh Veil(bool close){
        var mesh=new ForestMesh(57,Detail.Distant);
        mesh.Coat(Bell,close?20:9,close?96:48,(t,a)=>Crown(.002f+.998f*t,a),
            (t,a)=>Mix(C(0x779feb),C(0x9ee4ec),t),0,false);
        return mesh;
    }
    void Moon(){
        var silk=C(0x8ac7d0);var iris=C(0x5b6cae);var pearl=C(0xffd3c3);
        var rose=C(0xdc739c);var lilac=C(0xa6a0f3);
        // Four folds inside the canopy are visible through the clear outer
        // skin. Oral arms twist around the centre, separate from the fine
        // stinging threads which hang from the margin.
        Ellipse(Y*.46f,V(.377f,.304f,.377f),iris,Bell,22);
        Ellipse(Y*.743f,V(.308f,.239f,.308f),lilac,Bell,16);
        for(int j=0;j<4;j++){
            float a=j*PI*.5f;
            var outward=Rad(a);var side=Rad(a+PI*.5f);
            Vector3 Petal(float t){
                float u=(t-.5f)*PI*1.61f;
                return outward*(.369f+.234f*Cos(u))+side*(.224f*Sin(u))+Y*(.551f+.062f*Cos(u));
            }
            Cord(Bell,Petal,Y,t=>.064f*(.47f+.61f*BellCurve(t)),(t,r)=>Mix(rose,pearl,.57f+.35f*Sin(r)),18,8);
            float stride=2.3f+.39f*Sin(j*4.27f);
            Vector3 Arm(float t)=>Rad(a+1.86f*t+.33f*Sin(9*t))*(.168f+.178f*t)+Y*(.437f-t*stride);
            Cord(Bell,Arm,outward,t=>.099f*(1-.82f*t)*(1+.13f*Sin(t*45)),
                (t,r)=>Mix(iris,lilac,.36f+.24f*Sin(29*t)+.31f*t),34,9);
            for(int s=-1;s<=1;s+=2){
                Vector3 Fold(float t,float w){
                    float spread=(.026f+.134f*Sin(PI*t))*(.82f+.18f*Cos(64*t));
                    var d=Rad(a+1.86f*t+s*1.44f+Sin(t*53)*.39f);
                    return Arm(t)+d*spread*w+Y*(.047f*w*Sin(t*64));
                }
                m.Web(Bell,close?48:19,close?4:2,Fold,
                    (t,f)=>Mix(Mix(iris,rose,t),silk,.64f*f+.11f*Sin(55*t)));
            }
        }
        Cord(Bell,t=>Crown(1,t*Tau),Y,t=>.034f,(t,a)=>Mix(iris,silk,.45f+.36f*Sin(a)),110,6);
        int n=close?32:16;
        for(int j=0;j<n;j++){
            float a=j*Tau/n;
            if(j%(n/8)==0){
                Cord(Bell,t=>Crown(t,a),Rad(a+PI*.5f),t=>.014f+.008f*t,
                    (t,r)=>Mix(lilac,silk,t),21,6);
                if(close)for(int s=-1;s<=1;s+=2)
                    Cord(Bell,t=>Crown(.47f+.527f*t,a+s*(.19f*t+.028f*Sin(t*Tau))),Y,t=>.009f,
                        (t,r)=>silk,13,5);
            }
            float length=j%2==0?2.59f+.56f*Sin(7.4f*j):.9f+.43f*Sin(j*4.26f);
            var start=Crown(1,a);
            float phase=a*9;
            Vector3 Strand(float t){
                var d=Rad(a+.19f*t*Sin(10*t+phase));
                return Vector3.Lerp(start,d*(1-.37f*t),t)+Y*(-length*t)+
                    Rad(a)*((.103f+.116f*Sin(8*t+phase))*Sin(PI*t));
            }
            Cord(Bell,Strand,Rad(a),t=>(.024f-.018f*t)*(j%2==0?1:.6f),
                (t,r)=>Mix(lilac,silk,.35f+.28f*Sin(18*t+phase)+.31f*t),27,6);
            if(!close)continue;
            Pearl(start,.041f,pearl,Bell,8);
            if(j%2==0)Ellipse(Strand(1),V(.019f,.044f,.019f),pearl,Bell,8);
        }
    }
}
