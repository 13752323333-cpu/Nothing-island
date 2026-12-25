using UnityEngine;
using static ForestMesh;

internal sealed partial class TrailShelters {
    static void Cottage(ForestMesh m,int id,Color timber,out Vector3 front,out Vector3 other){
        float peak=id==0?6.14f:id==1?5.34f:5.76f;
        Color wall=C(id==1?0xe1c083:id==0?0x996c43:0xa65d34);
        // Doorway width 2.1 m, headroom 2.84 m. All four walls stop the capsule.
        for(int j=-1;j<=1;j+=2){
            m.Box(P(j*2.42f,1.67f,.18f),P(.183f,3.34f,4.12f),wall);
            m.Box(P(j*1.75f,1.67f,-1.91f),P(1.34f,3.34f,.16f),wall);
            for(int k=0;k<12;k++){
                float y=.14f+.277f*k;
                var plank=wall*m.Range(.82f,1.11f);
                m.Box(P(j*2.49f,y,.18f),P(.09f,.265f,4.16f),plank,0,false);
                m.Box(P(j*1.75f,y,-1.99f),P(1.34f,.264f,.076f),plank,0,false);
            }
            for(int k=-1;k<=1;k+=2){
                var col=P(j*2.42f,0,k*2.05f+.085f);
                m.Box(col+Y*1.72f,P(.245f,3.46f,.238f),timber);
                Beam(m,col+Y*.53f+X*(j*.157f),col+Y*1.38f+Z*(k*-.79f)+X*(j*.157f),.082f,Dark);
                m.Box(col+Y*.206f,P(.37f,.42f,.37f),Stone,6,false);
            }
            m.Box(P(j*1.087f,1.49f,-2.06f),P(.144f,2.98f,.22f),timber);
            var post=P(j*2.29f,0,-3.05f);
            m.Tube(post,post+Y*3.46f,.125f,.11f,timber,10);
            Beam(m,post+Y*2.52f,post-X*(j*.68f)+Y*3.4f,.078f,timber);
            m.Tube(post+Y*.18f,post+Y*.27f,.153f,.153f,Brass,10,7,false);
            Window(m,j*1.746f,-2.062f,timber,id);
            // Glass, sill and shutters on the long wall.
            for(int k=-1;k<=1;k++){
                m.Box(P(j*2.553f,1.73f,k*.47f),P(.049f,1.14f,.427f),C(Glass[id])*.54f,10,false);
                m.Box(P(j*2.595f,1.73f,k*.47f+.236f),P(.085f,1.27f,.061f),timber,0,false);
                m.Box(P(j*2.588f,1.73f+k*.59f,.018f),P(.1f,.062f,1.55f),timber,0,false);
            }
            m.Box(P(j*2.53f,1.74f,-.701f),P(.17f,1.27f,.076f),timber,0,false);
            Plant(m,P(j*1.77f,0,-2.66f),id);
        }
        m.Box(P(0,3.125f,-1.91f),P(2.22f,.45f,.176f),wall);
        m.Box(P(0,1.68f,2.17f),P(4.88f,3.36f,.185f),wall);
        m.Box(P(0,2.93f,-2.04f),P(2.64f,.168f,.225f),timber);
        m.Box(P(0,3.4f,-3.06f),P(5.66f,.21f,.21f),timber);
        m.Box(P(0,3.42f,.08f),P(4.98f,.181f,4.37f),timber);
        for(int side=-1;side<=1;side+=2){
            float z=side<0?-2.01f:2.26f;
            // A boarded gable with a circular mullioned window beneath the ridge.
            for(int k=-11;k<=11;k++){
                float x=k*.21f;
                float h=(peak-3.21f)*(1-Mathf.Abs(x)*.358f);
                m.Box(P(x,3.31f+h*.5f,z),P(.204f,h,.142f),wall*m.Range(.78f,1.06f));
            }
            var eye=P(0,3.44f+(peak-3.44f)*.38f,z+side*.125f);
            m.Tube(eye,eye+Z*(side*.042f),.47f,.47f,C(Glass[id])*.69f,32,10,false);
            Vector3 Ring(float t)=>eye+Z*(side*.069f)+P(Mathf.Cos(t),Mathf.Sin(t),0)*.48f;
            for(int n=0;n<24;n++)Beam(m,Ring(n*Mathf.PI/12),Ring((n+1)*Mathf.PI/12),.067f,Brass,7);
            if(id==1){
                for(int k=0;k<12;k++){
                    var pivot=eye+Z*(side*.079f);
                    var tip=Ring(k*Mathf.PI/6);
                    Beam(m,tip,Vector3.Lerp(tip,pivot,.19f),.024f,Dark);
                }
                var axis=eye+Z*(side*.113f);
                Beam(m,axis,axis+P(-.27f,.23f,0),.03f,Dark);
                Beam(m,axis,axis+P(.21f,.093f,0),.043f,Dark);
                m.Tube(axis,axis+Z*(side*.073f),.062f,.049f,Brass,12,7,false);
            }else{
                for(int k=0;k<(id==4?2:4);k++){
                    float turn=k*(id==4?1.5708f:.7854f);
                    Beam(m,Ring(turn),Ring(turn+Mathf.PI),.034f,timber);
                }
            }
        }
        Gable(m,id,peak);
        var chimney=P(id==1?-1.61f:1.56f,0,1.19f);
        for(int k=0;k<10;k++){
            float y=peak-1.35f+.21f*k;
            m.Box(chimney+Y*y,P(k==9?.97f:.71f,.203f,k==9?.93f:.72f),Stone*m.Range(.78f,1.24f),6);
        }
        m.Box(chimney+Y*(peak+.65f),P(.51f,.06f,.52f),Dark,0,false);
        front=Lamp(m,id,P(-1.42f,3.36f,-3.06f),.19f,1.16f);
        Lamp(m,id,P(1.46f,3.36f,-3.06f),.33f,.86f);
        other=Lamp(m,id,P(-.48f,3.4f,.72f),.27f,1.24f);
        Table(m,P(.01f,0,1.54f),timber,id!=4);
        m.Box(P(0,.018f,.28f),P(2.28f,.036f,1.28f),C(id==1?0x3c8c89:0xa44931),9,false);
        for(int j=-1;j<=1;j+=2){
            m.Box(P(0,.039f,.28f+j*.55f),P(2.25f,.007f,.042f),C(0xffbf7a),9,false);
            m.Box(P(j*1.93f,.24f,.24f),P(.53f,.5f,1.67f),timber);
            m.Box(P(j*1.93f,.557f,.24f),P(.56f,.116f,1.71f),wall,9,false);
        }
        // Stacked split firewood. The cut end faces out from the porch.
        for(int k=0;k<4;k++)for(int r=0;r<4-k;r++){
            var q=P(2.93f,.113f+.18f*k,.25f*r+.117f*k-.46f);
            Beam(m,q-X*.38f,q+X*.37f,.124f,timber);
            m.Tube(q+X*.371f,q+X*.376f,.101f,.103f,C(0xe8bd75),10,5,false);
        }
        if(id==4){
            // Split-log facade and adjoining lean-to over the log rack.
            for(int j=-1;j<=1;j+=2){
                for(int k=0;k<13;k++){
                    float y=.19f+k*.248f;
                    Beam(m,P(2.51f*j,y,-2.26f),P(2.51f*j,y,2.48f),.145f,timber*m.Range(.73f,1.21f));
                    m.Tube(P(2.51f*j,y,-2.266f),P(2.51f*j,y,-2.272f),.119f,.111f,C(0xd9a967),12,5,false);
                }
            }
            for(int j=-1;j<=1;j+=2){
                float z=.91f*j;
                m.Tube(P(3.55f,-1.44f,z),P(3.55f,1.43f,z),.082f,.082f,timber,8);
                Beam(m,P(3.66f,1.41f,z),P(2.45f,2.13f,z),.089f,timber);
            }
            m.Quad(P(2.39f,2.16f,-1.08f),P(2.39f,2.16f,1.08f),P(3.78f,1.48f,1.08f),P(3.78f,1.48f,-1.08f),C(0x855343),6,true);
            for(int k=0;k<10;k++){
                float z=-1.08f+k*.24f;
                Beam(m,P(2.39f,2.17f,z),P(3.78f,1.49f,z),.04f,C(0xb17455),6);
            }
        }
        Plant(m,P(-1.86f,0,1.61f),id);
        Furnish(m,id,timber);
    }
    static void Window(ForestMesh m,float x,float z,Color timber,int id){
        var center=P(x,1.63f,z);
        m.Box(center,P(.93f,1.31f,.048f),C(Glass[id])*.54f,10,false);
        for(int k=-1;k<=1;k++){
            m.Box(center+P(.47f*k,0,-.052f),P(.072f,1.36f,.092f),timber,0,false);
            m.Box(center+P(0,.65f*k,-.052f),P(1.02f,.082f,.089f),timber,0,false);
        }
        m.Box(center+P(0,-.72f,-.067f),P(1.14f,.119f,.286f),Dark,0,false);
    }
    static void Gable(ForestMesh m,int id,float ridge){
        var paint=C(Roof[id]);
        float tip=id==0?3.16f:3.43f;
        Vector3 RoofPoint(int side,float t,float z){
            float roll=.132f*Mathf.Pow(Mathf.Abs(z)*.31f,3);
            return P(side*3.13f*t,Mathf.Lerp(ridge,tip,t)-.26f*Mathf.Sin(t*Mathf.PI)+roll,z);
        }
        for(int j=-1;j<=1;j+=2){
            for(int r=0;r<9;r++){
                float u=r/9f,v=(r+1)/9f;
                Vector3 At(float t,float z)=>RoofPoint(j,t,z);
                // Opposite winding on the two sides: both roof faces take landings.
                var l=At(u,-3.46f);var a=At(u,2.78f);
                var b=At(v,2.78f);var c=At(v,-3.46f);
                if(j==1)m.Quad(l,a,b,c,paint,6,true);
                else m.Quad(c,b,a,l,paint,6,true);
                for(int k=0;k<15;k++){
                    float z=-3.46f+.416f*k;
                    var offset=Y*(.04f+m.Range(.01f,.031f));
                    var L=At(v,z)+offset;var R=At(v,z+.409f)+offset;
                    var color=paint*m.Range(.77f,1.29f);
                    m.Quad(At(u,z)+Y*.008f,At(u,z+.409f)+Y*.008f,R,L,color,6);
                    m.Quad(L,R,At(v,z+.409f),At(v,z),color*.56f,6);
                }
                Beam(m,l+Y*.018f,c+Y*.018f,.126f,C(Frame[id]));
                Beam(m,l+Y*.109f,c+Y*.109f,.049f,Brass,7);
                Beam(m,a,b,.116f,C(Frame[id]));
            }
            var start=RoofPoint(j,1,-3.47f);var finish=RoofPoint(j,1,2.79f);
            Beam(m,start,finish,.136f,C(Frame[id]));
            Vines(m,start,finish,id,id==0?28:10);
            Vines(m,start,RoofPoint(j,.54f,-3.47f),id,id==0?20:7);
        }
        Beam(m,P(0,ridge+.13f,-3.64f),P(0,ridge+.13f,2.89f),.154f,paint);
        m.Tube(P(0,ridge+.15f,-3.51f),P(0,ridge+.77f,-3.51f),.152f,.008f,Brass,9,7,false);
    }
}
