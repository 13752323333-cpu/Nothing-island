using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal sealed partial class InkSculpture {
    static void CragBody(ForestMesh m){
        m.Carve(X,ink,shale,0,25,.11f,
            new Rib(0,.1f,-1.8f,.16f,.17f),new Rib(0,.08f,-1.57f,.61f,.67f),
            new Rib(0,.01f,-1.08f,.91f,.84f),new Rib(0,-.13f,-.46f,.81f,.78f),
            new Rib(0,-.09f,.12f,.97f,.97f),new Rib(0,.03f,.65f,1.08f,1.11f),
            new Rib(0,.14f,1.18f,.81f,.92f),new Rib(0,.29f,1.43f,.53f,.54f));
        for(int s=-1;s<=1;s+=2){
            for(int i=0;i<8;i++){
                float f=i/7f;
                var root=new Vector3(s*(.46f+.51f*Sin(f*PI)),.6f-f*1.03f,.98f-f*.43f);
                m.Scute(root,new Vector3(.26f*s,-.52f,-1.08f),.29f*(X*s+Y),X*s*.14f,.13f,shale,slate);
            }
        }
        m.Scute(new Vector3(0,.24f,1.29f),new Vector3(0,-1.19f,-.29f),X*.64f,Z*.34f,.17f,copper,ash,4);
        Knot(m,new Vector3(0,-.4f,1.51f),.31f);
    }
    static void CragCoat(ForestMesh m){
        for(int i=0;i<7;i++){
            float t=i/6f;
            var q=new Vector3(0,1.02f-t*.33f+.13f*Cos(t*PI*2),.85f-t*2.16f);
            m.Scute(q,new Vector3(0,.5f*(1-t*.67f),-.85f),X*(.53f-.25f*t),Y*.15f,.21f,slate,shale);
            m.Tusk(q,q+Y*.38f,q+new Vector3(0,.57f-.22f*t,-.53f),.18f,ash,gilt,4);
            for(int s=-1;s<=1;s+=2){
                var d=new Vector3(.6f*s,-.3f,0);
                m.Scute(q+d,new Vector3(.4f*s,-.21f,-.97f),new Vector3(.26f*s,-.36f,0),
                    new Vector3(.1f*s,.15f,0),.15f,stone,slate);
            }
        }
    }
    static void CragHead(ForestMesh m){
        m.Carve(X,ink,slate,0,24,.13f,
            new Rib(0,.06f,-.71f,.59f,.61f),new Rib(0,.08f,-.34f,.99f,.93f),
            new Rib(0,.1f,.18f,1.07f,.88f),new Rib(0,.04f,.56f,.89f,.72f),
            new Rib(0,-.13f,.79f,.65f,.44f),new Rib(0,-.21f,1.09f,.46f,.25f));
        // A double mantle of separate, swept locks wraps behind the jaw.
        for(int i=0;i<24;i++){
            float a=PI*i/12;
            var d=X*Cos(a)+Y*Sin(a);
            var side=Y*Cos(a)-X*Sin(a);
            float fan=.76f+.17f*Sin(5*a);
            var root=d*(.67f+.07f*Cos(3*a))+Z*.11f;
            var flow=d*fan-Z*.91f+side*.26f+Y*.11f;
            m.Scute(root,flow,side*.32f,d*.23f,.22f,slate,ink,1);
            var rim=root+Z*.23f;
            m.Scute(rim,d*(.63f+.18f*Sin(7*a))-Z*.55f-side*.17f,side*.21f,d*.12f,.18f,i%3==0?stone:shale,slate);
            if(i%2==1)m.Tusk(rim+d*.31f,rim+d*.6f-Z*.22f,rim+d*.69f-Z*.42f,.06f,copper,amber,3);
        }
        m.Oval(new Vector3(0,-.38f,.82f),new Vector3(.54f,.15f,.49f),mouth,0,15,8);
        for(int s=-1;s<=1;s+=2){
            var side=X*s;
            var ear=side*.88f+Y*.56f-Z*.05f;
            m.Scute(ear,side*.68f+Y*.48f-Z*.3f,Y*.33f,Z*.08f,.15f,shale,stone);
            m.Scute(ear+Z*.11f,side*.51f+Y*.38f-Z*.21f,Y*.2f,Z*.09f,.05f,mouth,copper,4);
            var baseHorn=new Vector3(.59f*s,.6f,.04f);
            m.Carve(Z,slate,ivory,2,16,.21f,
                new Rib(baseHorn,.323f,.33f),new Rib(baseHorn+side*.26f+Y*.15f-Z*.13f,.326f,.32f),
                new Rib(baseHorn+side*.59f+Y*.52f-Z*.44f,.297f,.24f),
                new Rib(baseHorn+side*.76f+Y*.86f-Z*.58f,.205f,.168f),
                new Rib(baseHorn+side*.78f+Y*1.15f-Z*.52f,.13f,.1f),
                new Rib(baseHorn+side*.69f+Y*1.39f-Z*.34f,.064f,.062f),
                new Rib(baseHorn+side*.55f+Y*1.55f-Z*.1f,.007f,.006f));
            m.Tusk(baseHorn+side*.46f+Y*.4f-Z*.31f,baseHorn+side*.31f+Y*.78f-Z*.48f,
                baseHorn+side*.35f+Y*1.12f-Z*.33f,.152f,copper,ivory);
            m.Tube(baseHorn+side*.23f+Y*.14f-Z*.13f,baseHorn+side*.32f+Y*.24f-Z*.19f,.353f,.33f,gilt,16,4,false);
            Eye(m,new Vector3(.518f*s,.085f,.786f),.169f,.19f);
            m.Scute(new Vector3(.116f*s,.24f,.912f),new Vector3(.94f*s,.34f,-.41f),Y*.206f,Z*.09f,.173f,ash,stone,1);
            m.Tusk(side*.23f+Y*.12f+Z*.89f,side*.81f+Y*.41f+Z*.98f,
                side*1.09f+Y*.48f+Z*.48f,.05f,copper,gilt,4);
            m.Oval(new Vector3(.32f*s,-.188f,.938f),new Vector3(.345f,.256f,.339f),stone,0,16,9);
            for(int i=0;i<3;i++){
                var q=new Vector3((.44f-.064f*i)*s,-.16f-.044f*i,1.21f);
                m.Tusk(q,q+side*.67f-Y*(.37f+.13f*i),q+side*(.95f-.04f*i)+Y*(.215f-.19f*i)-Z*.48f,.028f,gilt,amber,4,6);
            }
            var fang=new Vector3(.407f*s,-.336f,1.118f);
            m.Tusk(fang,fang+new Vector3(.12f*s,-.29f,.17f),fang+new Vector3(.068f*s,-.563f,.036f),.109f,ash,ivory);
            for(int i=0;i<3;i++){
                var q=new Vector3((.051f+.109f*i)*s,-.394f,1.162f);
                m.Tusk(q,q-Y*.072f,q-Y*.161f,.061f,ash,ivory,2,6);
            }
        }
        m.Oval(new Vector3(0,-.039f,1.181f),new Vector3(.315f,.183f,.174f),coal,6,16,10);
        for(int s=-1;s<=1;s+=2)m.Oval(new Vector3(.155f*s,-.06f,1.334f),new Vector3(.069f,.04f,.036f),ink,0,10);
        m.Scute(Y*.98f-Z*.03f,new Vector3(0,-.93f,.93f),X*.36f,(Y+Z)*.25f,.15f,shale,stone);
        Knot(m,new Vector3(0,.55f,.894f),.233f);
    }
    static void CragJaw(ForestMesh m){
        m.Carve(X,ink,slate,0,14,.21f,
            new Rib(0,0,0,.67f,.42f),new Rib(0,-.27f,.37f,.61f,.31f),
            new Rib(0,-.37f,.68f,.43f,.19f),new Rib(0,-.36f,.89f,.28f,.14f));
        m.Oval(new Vector3(0,-.23f,.53f),new Vector3(.45f,.088f,.34f),mouth,6,14,8);
        for(int i=-3;i<=3;i++){
            var p=new Vector3(i*.11f,-.24f,.83f-.016f*i*i);
            m.Tusk(p,p+Y*.12f,p+Y*(Abs(i)==3?.31f:.14f)+Z*.035f,.069f,ash,ivory);
            m.Scute(p-Y*.22f,-Y*(.46f-.08f*Abs(i))+X*i*.073f-Z*.12f,X*.096f,Z*.092f,.07f,slate,ink);
        }
    }
    static void Shoulder(ForestMesh m){
        m.Carve(X,shale,ink,0,16,.13f,new Rib(0,.95f,0,.28f,.28f),new Rib(.05f,.48f,0,.58f,.65f),
            new Rib(0,.03f,0,.5f,.62f),new Rib(0,-.43f,0,.39f,.41f),new Rib(0,-.69f,0,.32f,.34f));
        for(int i=0;i<4;i++){
            var q=new Vector3(.24f,.83f-.29f*i,.18f);
            m.Scute(q,new Vector3(.29f,-.58f,-.6f),new Vector3(0,.16f,.51f),X*.21f,.125f,stone,shale);
            m.Tusk(q+X*.29f,q+X*.41f-Z*.27f,q+X*.58f+Y*.35f-Z*.66f,.131f,copper,ivory);
        }
    }
    static void Haunch(ForestMesh m){
        m.Oval(Y*.29f,new Vector3(.51f,.85f,.63f),shale,0,15,9);
        m.Scute(Y*.77f+X*.21f,X*.27f-Y*1.35f-Z*.12f,Z*.54f,X*.34f,.18f,slate,ink);
        m.Tube(Vector3.zero,-Y*.64f,.41f,.29f,ink,15,0,false);
    }
    static void Shin(ForestMesh m){
        m.Carve(X,ink,slate,1,16,.03f,new Rib(0,.29f,0,.255f,.24f),new Rib(0,0,0,.364f,.39f),
            new Rib(0,-.29f,0,.312f,.31f),new Rib(0,-.69f,0,.34f,.36f));
        m.Tube(-Y*.31f,-Y*.42f,.337f,.351f,gilt,18,4,false);
        Knot(m,-Y*.31f+Z*.344f,.115f);
    }
    static void Hock(ForestMesh m){
        m.Tube(Y*.21f,-Y*.7f,.29f,.245f,slate,14,1,false);
        m.Tube(-Y*.31f,-Y*.4f,.31f,.3f,copper,16,4,false);
    }
    static void Paw(ForestMesh m){
        m.Oval(Vector3.zero,new Vector3(.41f,.23f,.48f),shale,0,14,8);
        for(int i=-1;i<=1;i++){
            var at=Z*(.385f-.099f*Abs(i))+X*i*.24f;
            m.Oval(at,new Vector3(.165f,.19f,.29f),slate,1,12,8);
            m.Tusk(at+Z*.13f,at+Z*.41f,at+Z*.49f-Y*.18f,.097f,ash,ivory);
        }
    }
    static void CragTail(ForestMesh m){
        m.Carve(X,ink,slate,0,13,.04f,new Rib(0,0,0,.37f,.38f),new Rib(0,-.06f,-.51f,.24f,.21f),
            new Rib(0,.09f,-.95f,.16f,.15f),new Rib(.33f,.47f,-1.42f,.17f,.17f),
            new Rib(.38f,.92f,-1.86f,.18f,.17f),new Rib(.19f,1.2f,-2.18f,.21f,.19f));
        for(int i=0;i<8;i++){
            var d=Rad(PI*i/4);
            m.Scute(new Vector3(.34f,.89f,-1.86f),Y*1.1f-Z*.36f-X*.53f+d*.18f,
                Vector3.Cross(d,Y)*.19f,d*.21f,.1f,i%3==0?amber:ash,ink,i%3==0?3:1);
        }
    }
}
