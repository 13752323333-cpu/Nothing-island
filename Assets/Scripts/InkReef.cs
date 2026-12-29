using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal sealed partial class InkSculpture {
    static void ReefBody(ForestMesh m){
        m.Carve(X,kelp,shale,0,28,.06f,new Rib(0,.05f,-1.64f,.55f,.64f),
            new Rib(0,0,-1.15f,.86f,.88f),new Rib(0,-.08f,-.43f,1.15f,1.08f),
            new Rib(0,0,.34f,1.23f,1.18f),new Rib(0,.08f,.89f,1.06f,1.01f),
            new Rib(0,.07f,1.42f,.82f,.74f));
        for(int s=-1;s<=1;s+=2){
            var d=X*s;
            for(int i=0;i<6;i++){
                var where=d*(.87f+.16f*Sin(i*.46f))+Z*(.91f-i*.31f)+Y*.22f;
                m.Scute(where,d*.078f-Y*.88f-Z*.48f,Z*.19f,X*s*.25f,.121f,fin,kelp);
                m.Tusk(where+d*.19f,where+d*.48f-Y*.58f,where-Y*.89f-Z*.4f,.044f,teal,ivory,3,7);
            }
            for(int i=0;i<17;i++){
                var q=new Vector3(s*(.71f+.32f*Sin(.19f*i)),.64f+.061f*Sin(2.12f*i),1.1f-i*.149f);
                m.Oval(q,new Vector3(.06f,.04f,.077f),i%3==0?gilt:teal,3,7,5);
            }
        }
        // Tall, backward swept dorsal fin and smaller stabiliser.
        for(int j=0;j<2;j++){
            var at=Y*(.96f-.26f*j)-Z*(.02f+j*1.11f);
            float r=1-.57f*j;
            m.Carve(Z,kelp,teal,1,12,.29f,new Rib(at,.81f*r,.17f*r),
                new Rib(at+(Y*.41f-Z*.21f)*r,.58f*r,.155f*r),new Rib(at+(Y*.93f-Z*.48f)*r,.25f*r,.117f*r),
                new Rib(at+(Y*1.36f-Z*1.36f)*r,.017f,.021f));
        }
    }
    static void ReefHead(ForestMesh m){
        m.Carve(X,shale,fin,0,24,.12f,
            new Rib(0,.06f,-.63f,.93f,.916f),new Rib(0,.1f,.02f,1.17f,.97f),
            new Rib(0,.196f,.62f,1.25f,.77f),new Rib(0,.24f,1.14f,1.08f,.52f),
            new Rib(0,.22f,1.68f,.61f,.264f),new Rib(0,.149f,1.87f,.231f,.118f));
        m.Oval(new Vector3(0,-.22f,.796f),new Vector3(1.08f,.37f,.861f),mouth,0,22,12);
        for(int s=-1;s<=1;s+=2){
            var d=s*X;
            Eye(m,d*.88f+Y*.271f+Z*1.21f,.167f,.68f);
            m.Carve(Y,kelp,shale,1,14,.37f,
                new Rib(d*.48f+Y*.242f+Z*1.65f,.04f,.02f),
                new Rib(d*.94f+Y*.451f+Z*1.34f,.121f,.164f),
                new Rib(d*1.24f+Y*.64f+Z*.95f,.141f,.12f),
                new Rib(d*1.57f+Y*.91f+Z*.35f,.012f,.008f));
            for(int k=0;k<3;k++){
                var q=d*(.48f+.128f*k)+Y*.038f+Z*(1.601f-.069f*k);
                m.Tusk(q,q+d*.509f+Y*.045f-Z*.29f,q+d*.61f-Y*(.117f+.094f*k)-Z*.708f,.072f,kelp,k==0?gilt:teal,1);
            }
            m.Oval(d*.269f+Y*.337f+Z*1.74f,new Vector3(.072f,.036f,.071f),ink,6,10);
            m.Scute(d*.14f+Z*1.61f+Y*.402f,d*1.42f+Y*.53f-Z*1.14f,Y*.124f,
                Z*.18f,.174f,gilt,kelp);
            m.Scute(d*.77f+Z*.57f+Y*.42f,d*1.27f+Y*.36f-Z*1.37f,Y*.241f,
                Z*.41f,.105f,fin,teal,5);
            for(int k=0;k<8;k++){
                float a=(k+.5f)*PI/16;
                var q=d*(Sin(a)*1.053f)+Z*(Cos(a)*1.28f+.32f)-Y*(.079f+.28f*Sin(a));
                m.Tusk(q,q-Y*.173f+Z*.045f,q-Y*(k%3==0?.42f:.238f)-Z*.083f,.106f,ash,ivory,2,7);
            }
            var horn=d*.39f+Y*.81f+Z*.17f;
            m.Tusk(horn,horn+Y*1.07f+d*.484f+Z*.67f,horn+Y*1.1f+d*.74f-Z*.82f,.209f,copper,teal);
            var whisker=d*.67f+.142f*Y+Z*1.512f;
            m.Tusk(whisker,whisker+d*1.95f-Y*1.57f,whisker+d*1.58f-Y*.32f-Z*2.39f,.065f,gilt,teal,4);
        }
        Knot(m,new Vector3(0,.703f,1.032f),.21f);
    }
    static void ReefJaw(ForestMesh m){
        m.Carve(X,fin,ash,2,20,.19f,new Rib(0,0,-.48f,.91f,.61f),
            new Rib(0,-.384f,.03f,1.05f,.42f),new Rib(0,-.51f,.76f,.913f,.28f),
            new Rib(0,-.483f,1.27f,.65f,.228f),new Rib(0,-.45f,1.48f,.36f,.17f));
        m.Oval(-Y*.293f+Z*.771f,new Vector3(.89f,.14f,.72f),mouth,0,15,8);
        for(int i=-7;i<=7;i++){
            var q=new Vector3(.904f*Sin(i*PI/15),-.306f,1.16f*Cos(i*PI/15)+.323f);
            m.Tusk(q,q+Y*.193f+Z*.08f,q+Y*(Abs(i)==5?.527f:.241f)-Z*.088f,.088f,ash,ivory,2,8);
        }
    }
    static void ReefStem(ForestMesh m){
        m.Carve(X,kelp,fin,0,19,.08f,new Rib(0,0,.39f,.849f,.891f),new Rib(0,.04f,-.37f,.57f,.66f),
            new Rib(0,-.04f,-.94f,.35f,.39f),new Rib(0,0,-1.72f,.19f,.28f));
        for(int i=0;i<6;i++){
            float f=1-i*.116f;
            var q=new Vector3(0,.65f*f,-i*.255f);
            m.Scute(q,(Y*.54f-Z*.67f)*f,X*.134f,Y*.048f,.123f,fin,teal,5);
        }
    }
    static void ReefTail(ForestMesh m){
        for(int s=-1;s<=1;s+=2){
            var y=Y*s;
            var f=s>0?1:.73f;
            m.Carve(Z,fin,teal,5,13,.31f,
                new Rib(Vector3.zero,.36f,.26f),new Rib(y*.42f-Z*.4f,.49f,.17f),
                new Rib((y*.93f-Z*.72f)*f,.41f,.136f),
                new Rib((y*1.43f-Z*1.38f)*f,.26f,.086f),
                new Rib((y*1.71f-Z*2.17f)*f,.032f,.013f));
        }
    }
    static void ReefFin(ForestMesh m){
        m.Carve(Z,kelp,teal,5,14,.21f,new Rib(-.29f,0,0,.65f,.31f),
            new Rib(.36f,.04f,0,.83f,.29f),new Rib(1.01f,0,-.36f,.76f,.158f),
            new Rib(1.6f,-.21f,-.96f,.47f,.103f),new Rib(2.04f,-.28f,-1.67f,.27f,.064f),
            new Rib(2.28f,-.18f,-2.46f,.05f,.018f));
        for(int i=0;i<5;i++){
            m.Scute(new Vector3(.34f,.12f,.73f-i*.286f),new Vector3(1.66f-i*.213f,-.42f,-2.25f),
                Z*.115f,new Vector3(.17f,.109f,.23f),.045f,i==0?gilt:teal,kelp,i==0?4:5);
        }
    }
    static void ReefCoat(ForestMesh m){
        for(int s=-1;s<=1;s+=2)for(int i=0;i<7;i++){
            var point=new Vector3(.58f*s,.799f+.11f*Cos(.56f*i),1.13f-i*.32f);
            m.Scute(point,new Vector3(.39f*s,.17f,-.93f),new Vector3(.29f*s,-.26f,0),
                new Vector3(.16f*s,.15f,0),.17f,slate,i%2==0?teal:kelp);
        }
    }
}
