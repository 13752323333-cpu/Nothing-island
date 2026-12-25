using UnityEngine;
using static ForestMesh;

internal sealed partial class TrailShelters {
    static void Pavilion(ForestMesh m,int id,float width,Color timber,out Vector3 front,out Vector3 other){
        bool cherry=id==3;
        float h=cherry?3.34f:3.91f;
        float w=width-.26f;
        var roof=C(Roof[id]);
        for(int j=-1;j<=1;j+=2){
            for(int k=-1;k<=1;k+=2){
                var basePoint=P(j*w,0,k*2.02f);
                m.Tube(basePoint,basePoint+Y*(h+.34f),.142f,.13f,timber,11);
                m.Tube(basePoint,basePoint+Y*.36f,.203f,.169f,Stone,10,6,false);
                for(int t=0;t<3;t++)
                    m.Tube(basePoint+Y*(h-.195f+t*.17f),basePoint+Y*(h-.116f+t*.17f),.164f+t*.036f,.164f+t*.036f,Brass,9,7,false);
                for(int v=0;v<2;v++){
                    var dir=v==0?X*j:Z*k;
                    var start=basePoint+Y*(h-.81f);
                    m.StemArc(start,start+Y*.69f-dir*.16f,start+Y*.82f-dir*.89f,.081f,.047f,timber,7);
                }
            }
            var beam=P(j*w,h,0);
            Beam(m,beam-Z*2.55f,beam+Z*2.55f,.141f,timber);
            Beam(m,P(-w-.25f,h,j*2.02f),P(w+.25f,h,j*2.02f),.134f,timber);
            Rails(m,P(j*w,0,-1.98f),P(j*w,0,1.95f),timber);
            m.Box(P(j*(w-.38f),.245f,.26f),P(.48f,.48f,2.71f),timber);
            m.Box(P(j*(w-.38f),.531f,.26f),P(.51f,.092f,2.78f),C(cherry?0xc57e82:0xad793b),9,false);
        }
        Rails(m,P(-w,0,2.01f),P(w,0,2.01f),timber);
        var peak=P(0,h+(cherry?2.34f:1.84f),0);
        // Four swept roof planes, ridged tiles and upturned, vine-covered corners.
        Vector3 Edge(int side,float u){
            float x=w+.56f,z=2.68f;
            var corner=side==0?P(-x,0,-z):side==1?P(x,0,-z):side==2?P(x,0,z):P(-x,0,z);
            var dir=side==0?X*x:side==1?Z*z:side==2?-X*x:-Z*z;
            return corner+dir*(2*u)+Y*(h+.17f+.53f*Mathf.Pow(Mathf.Abs(u*2-1),4));
        }
        for(int side=0;side<4;side++){
            Vector3 At(float u,float v)=>Vector3.Lerp(peak,Edge(side,u),v)-Y*(.38f*Mathf.Sin(v*3.14159f));
            for(int k=0;k<14;k++){
                float a=k/14f,b=(k+1)/14f;
                for(int j=0;j<5;j++){
                    float u=.034f+.966f*j/5f,v=.034f+.966f*(j+1)/5f;
                    m.Quad(At(a,u),At(b,u),At(b,v),At(a,v),roof*m.Range(.84f,1.22f),6,true);
                    Beam(m,At(a,u),At(a,v),k==0?.091f:.034f,k==0?Brass:roof*1.22f,6);
                }
                Beam(m,Edge(side,a),Edge(side,b),.106f,timber);
                if(k%2==0)Vines(m,Edge(side,a),Edge(side,b),id,3);
            }
        }
        m.Tube(peak-Y*.18f,peak+Y*.134f,.29f,.21f,roof,12,6);
        m.Tube(peak,peak+Y*.81f,.176f,.018f,Brass,10,7,false);
        if(cherry){
            Table(m,Z*1.46f,timber,false);
            Beam(m,P(-w,h,-2.26f),P(w,h,-2.26f),.067f,timber);
        }else{
            Cord(m,P(-w,h-.44f,-1.98f),P(w,h-.44f,-1.98f),-.41f);
            for(int i=-2;i<=2;i++){
                var tie=P(i*.79f,h,-1.98f);
                Beam(m,tie,tie-Y*(.062f+.18f*Mathf.Abs(i)),.014f,Brass);
            }
        }
        for(int j=-1;j<=1;j+=2)Plant(m,P(j*(w-.26f),0,-2.66f),id);
        front=Lamp(m,id,P(-w+.35f,h,-2.025f),.53f,1.23f);
        other=Lamp(m,id,P(w-.35f,h,-2.025f),.45f);
        for(int k=-2;k<=2;k++)Lamp(m,id,P(k*w*.35f,h,2.02f),.21f+.11f*(2-Mathf.Abs(k)),.72f);
    }

    static void Pier(ForestMesh m,Color timber,out Vector3 front,out Vector3 other){
        m.Box(P(0,-.17f,-.34f),P(3.18f,.28f,10.2f),Dark);
        for(int k=0;k<34;k++){
            float z=-5.29f+k*.30f;
            m.Box(P(0,-.028f,z),P(m.Range(3.15f,3.31f),.056f,.288f),timber*m.Range(1.15f,1.71f),0,false);
        }
        for(int k=0;k<6;k++)
            m.Box(P(0,-.124f*(k+1)-.136f,4.96f+.395f*k),P(2.68f,.272f,.40f),timber);
        for(int sign=-1;sign<=1;sign+=2){
            for(int k=0;k<6;k++){
                var foot=P(sign*1.47f,0,-5.1f+k*1.9f);
                float height=k==0||k==4?3.54f:1.02f;
                m.Tube(foot-Y*2.37f,foot+Y*height,.16f,.099f,timber,10);
                m.Tube(foot+Y*height,foot+Y*(height+.135f),.163f,.027f,Brass,8,7,false);
                for(int n=0;n<3;n++){
                    var tie=foot+Y*(.79f+.054f*n);
                    m.Tube(tie,tie+.042f*Y,.146f,.142f,C(0xc9a96e),10,0,false);
                }
                if(k<5)Cord(m,foot+Y*.88f,foot+Y*.88f+Z*1.9f,.24f,.029f);
            }
            var a=P(sign*1.47f,3.49f,-5.1f);var b=a+Z*7.6f;
            Cord(m,a,b,.41f);
            for(int k=1;k<4;k++){
                float u=.25f*k;
                var q=Vector3.Lerp(a,b,u)-Y*(4*.41f*u*(1-u));
                if(sign==1&&k==2)continue;
                Lamp(m,5,q,.175f,.77f);
            }
        }
        Beam(m,P(1.47f,3.16f,-2.1f),P(1.47f,3.11f,-2.1f),.018f,Brass);
        // Mooring arch and fishing creels beside the open approach.
        Beam(m,P(-1.83f,3.416f,-5.1f),P(1.83f,3.416f,-5.1f),.11f,timber);
        front=Lamp(m,5,P(-1.03f,3.414f,-5.1f),.43f,1.22f);
        other=Lamp(m,5,P(1.03f,3.414f,-5.1f),.56f);
        for(int i=0;i<2;i++){
            var q=P(-1.09f,0,2.74f+i*.76f);
            m.Tube(q,q+Y*.58f,.248f,.319f,C(0x9b704a),13);
            for(int k=0;k<7;k++){
                float r=.272f+.012f*k;
                m.Tube(q+Y*(.086f*k),q+Y*(.086f*k+.031f),r,r,C(0xcb9f60),13,0,false);
            }
            m.Tube(q+Y*.587f,q+Y*.592f,.29f,.29f,Dark,12,0,false);
        }
    }
}
