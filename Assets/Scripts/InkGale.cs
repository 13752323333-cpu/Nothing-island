using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal sealed partial class InkSculpture {
    static void GaleBody(ForestMesh m){
        m.Carve(X,ink,plume,0,24,.05f,
            new Rib(0,-.55f,-1.35f,.29f,.41f),new Rib(0,-.35f,-.87f,.69f,.67f),
            new Rib(0,-.18f,-.41f,.96f,.92f),new Rib(0,.06f,.18f,1.14f,1.03f),
            new Rib(0,.31f,.69f,.96f,.85f),new Rib(0,.53f,.91f,.64f,.45f));
        for(int j=0;j<5;j++)for(int i=-3;i<=3;i++){
            float x=i*.215f*(1-.082f*j);
            var q=new Vector3(x,.31f-.21f*j,1.04f-.072f*j-x*x*.38f);
            m.Scute(q,new Vector3(x*.38f,-.58f,-.12f),X*.17f,Z*.143f,.071f,j<2?stone:plume,i%2==0?haze:slate,5);
        }
        Knot(m,Z*1.13f-Y*.22f,.215f);
    }
    static void GaleHead(ForestMesh m){
        m.Oval(Vector3.zero,new Vector3(1.01f,.931f,.782f),ink,0,19,11);
        for(int s=-1;s<=1;s+=2){
            var x=X*s;
            // The two dished facial ruffs are concentric, with separate rim feathers.
            var center=x*.452f+Y*.04f+Z*.59f;
            m.Oval(center,new Vector3(.54f,.556f,.194f),ash,2,17,10);
            m.Oval(center+Z*.065f,new Vector3(.464f,.473f,.197f),coal,6,18,12);
            for(int j=0;j<28;j++){
                float angle=j*2*PI/28;
                var d=x*Cos(angle)+Y*Sin(angle);
                var v=Y*Cos(angle)-x*Sin(angle);
                float length=.19f+Max(0,Cos(angle))*.26f+Max(0,Sin(angle))*.041f;
                m.Scute(center+d*.364f+Z*.17f,d*length-Z*.22f+v*.11f,
                    v*.118f,Z*.048f,.049f,slate,j%4==0?gilt:ash,5);
            }
            Eye(m,center+Z*.192f,.226f,.12f);
            for(int j=0;j<4;j++){
                var cheek=center-Y*(.208f+j*.062f)+Z*(.22f-j*.071f);
                m.Scute(cheek-x*.265f,x*(.71f+j*.09f)-Y*.28f-Z*.415f,Y*.114f,Z*.12f,.063f,ink,j%2==0?stone:plume,5);
            }
            var brow=x*.052f+Y*.069f+Z*1.014f;
            for(int k=0;k<5;k++){
                m.Scute(brow+Y*(k*.075f)-Z*(k*.065f),x*(1.57f-k*.116f)+Y*(.83f+.115f*k)-Z*.75f,
                    Y*.142f,Z*.13f,.096f,k==0?gilt:plume,k==0?pale:haze,k==0?4:5);
            }
            for(int k=0;k<3;k++){
                m.Scute(x*(.68f+k*.096f)-Y*.27f+Z*.51f,
                    x*(.51f+.2f*k)-Y*(.86f-.11f*k)-Z*.38f,x*.21f,Z*.12f,.08f,haze,plume,5);
            }
        }
        // Hooked beak with a dark cutting edge.
        m.Carve(X,copper,ivory,2,12,.49f,
            new Rib(0,.18f,.64f,.21f,.18f),new Rib(0,-.095f,.87f,.238f,.21f),
            new Rib(0,-.19f,1.116f,.175f,.16f),new Rib(0,-.31f,1.218f,.111f,.104f),
            new Rib(0,-.57f,1.17f,.012f,.011f));
        Knot(m,Y*.48f+Z*.766f,.178f);
    }
    static void GaleJaw(ForestMesh m){
        m.Carve(X,ash,copper,2,10,.5f,new Rib(0,0,0,.26f,.114f),
            new Rib(0,-.089f,.35f,.21f,.112f),new Rib(0,-.113f,.586f,.05f,.032f));
        m.Oval(new Vector3(0,.023f,.266f),new Vector3(.195f,.052f,.21f),mouth,6);
    }
    static void GaleWing(ForestMesh m){
        m.Carve(Y,plume,shale,0,14,.02f,new Rib(-.31f,-.12f,0,.46f,.56f),
            new Rib(.32f,.16f,0,.435f,.49f),new Rib(.85f,.17f,-.27f,.32f,.48f),
            new Rib(1.37f,.31f,-.33f,.25f,.43f),new Rib(1.65f,.37f,-.27f,.127f,.18f));
        for(int j=0;j<3;j++)for(int k=0;k<10;k++){
            float u=k/9f;
            var root=new Vector3(.04f+u*1.46f,.12f+u*.17f-j*.136f,.36f-j*.109f-.18f*u);
            var span=new Vector3(.46f+u*.54f,-1.01f+.52f*u,-1.6f)*(1-j*.26f);
            m.Scute(root,span,X*(.225f-j*.028f),Y*(.31f-.106f*j)+Z*(.12f*j),.084f,
                j==0?plume:slate,j==1?haze:j==2?ash:ink,5);
        }
    }
    static void GaleHand(ForestMesh m){
        for(int j=0;j<3;j++)for(int k=0;k<12;k++){
            float t=k/11f;
            var root=new Vector3(.57f*t,.07f-.24f*t,.06f+.109f*j-.17f*t);
            var span=new Vector3(2.65f-1.47f*t*t,.56f-1.44f*t,-.39f-1.82f*t)*(1-.22f*j);
            var across=Vector3.Cross(span,new Vector3(.18f,.9f,-.55f)).normalized;
            float w=.231f-j*.041f;
            m.Scute(root,span,across*w,Y*.113f+Z*.16f,.064f,j==0?shale:plume,
                j==0?haze:j==1?ash:stone,5);
            if(j==0 && k%2==0)m.Scute(root+span*.74f+Z*.136f,span*.19f,across*.084f,
                Z*.019f,.028f,copper,pale,3);
        }
        m.Tusk(Vector3.zero,new Vector3(.62f,.45f,.3f),new Vector3(1.38f,.61f,.54f),.112f,copper,gilt,4);
    }
    static void GaleTail(ForestMesh m){
        for(int k=-6;k<=6;k++){
            var root=X*(.058f*k);
            var span=new Vector3(.21f*k,-.7f,-2.02f+Abs(k)*.176f);
            m.Scute(root,span,X*.246f,Y*.127f,.07f,plume,haze,5);
            if(k%2==0)m.Scute(root+span*.7f+Y*.11f,span*.29f,X*.123f,Y*.055f,.036f,gilt,pale,4);
        }
    }
    static void GaleCoat(ForestMesh m){
        for(int s=-1;s<=1;s+=2)for(int j=0;j<6;j++){
            var root=new Vector3(s*(.85f-j*.083f),.58f-j*.133f,.56f+j*.078f);
            m.Scute(root,new Vector3(.81f*s,-.62f,-.2f),new Vector3(.21f*s,.21f,0),
                Z*.24f,.121f,j%3==0?gilt:slate,plume,j%3==0?4:1);
        }
    }
    static void Talon(ForestMesh m){
        m.Oval(Vector3.zero,new Vector3(.33f,.416f,.37f),plume,5);
        m.Tube(Vector3.zero,-Y*.68f,.174f,.11f,ash,11,2,false);
        for(int i=-1;i<=1;i++){
            var root=-Y*.64f+X*i*.08f;
            var tip=root+X*i*.141f+Z*.39f;
            m.Tube(root,tip,.094f,.069f,copper,9,4,false);
            m.Tusk(tip,tip+Z*.18f,tip-Y*.24f-Z*.037f,.066f,ivory,coal);
        }
    }
}
