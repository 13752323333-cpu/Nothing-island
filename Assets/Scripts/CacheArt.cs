using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// The local +Z face carries the catch. The moving part is modeled around
// its back hinge so every inlay follows the wood as the lid opens.
internal static class CacheArt {
    internal const float BodyLift=.086f,InsertTop=.451f,CoinHeight=.054f;
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    static readonly Color Dark=C(0x352123), Cedar=C(0x9c482e),Light=C(0xd3843e),
        Brass=C(0xd79c41),Gold=C(0xffce64),Black=C(0x292633),Jade=C(0x19645f);
    static readonly int[] Coast={0x217669,0xb44533,0x185572,0xa03b52,0x82422f,0x414477,0x387345};
    static readonly int[] Gems={0xffd975,0xffb665,0x65e9ea,0xff9bbf,0xffdd76,0xb5beff,0xaaee95};
    internal static Color Gem(int island)=>C(Gems[island]);
    internal static Color Lacquer(int island)=>C(Coast[island]);
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    static void Plate(ForestMesh m,Vector3 p,float x,float y,float z,Color c,int kind=1)=>
        m.Box(p,V(x,y,z),c,kind,false);
    static void Rivet(ForestMesh m,Vector3 p,float r)=>m.Oval(p,V(1,1,.67f)*r,Gold,1,8,4);
    internal static void Base(ForestMesh m,int island,bool fine){
        Color enamel=Lacquer(island);
        // The recessed bottom, lining and individual walls remain visible after looting.
        Plate(m,Y*.128f,1.53f,.12f,.98f,Dark,0);
        Plate(m,Y*.162f,1.55f,.039f,1,Brass);
        // The velvet insert supports the discs just below the opening.
        Plate(m,Y*(InsertTop-.03f),1.23f,.06f,.74f,C(0x692339),0);
        for(int side=-1;side<=1;side+=2){
            Plate(m,V(.59f*side,InsertTop,0),.012f,.005f,.69f,Brass);
            Plate(m,V(0,InsertTop,.342f*side),1.18f,.005f,.012f,Brass);
        }
        for(int s=-1;s<=1;s+=2){
            Plate(m,X*(s*.665f)+Y*.409f,.088f,.49f,.84f,Cedar,0);
            Plate(m,Y*.416f+Z*(.412f*s),1.42f,.486f,.076f,Dark,0);
            for(int j=0;j<3;j++)
                Plate(m,Y*(.265f+j*.14f)+Z*(.449f*s),1.38f,.13f,.033f,
                    Color.Lerp(Cedar,Light,j*.118f),0);
            Plate(m,Y*.63f+Z*(.436f*s),1.54f,.089f,.096f,enamel,2);
            Plate(m,Y*.669f+Z*(.439f*s),1.53f,.016f,.10f,Gold);
            Plate(m,Y*.63f+X*(s*.707f),.105f,.087f,.81f,enamel,2);
            Plate(m,Y*.668f+X*(s*.705f),.112f,.016f,.80f,Gold);
            // Side pulls, small raised trim and feet.
            var pull=X*(s*.746f)+Y*.424f;
            m.Hoop(pull,Y,Z,.116f,.021f,Brass,1,16);
            m.Oval(pull+Y*.094f,V(.057f,.052f,.079f),Gold,1);
            for(int u=-1;u<=1;u+=2){
                Plate(m,V(s*.608f,.066f,u*.364f),.184f,.14f,.17f,Brass);
                Plate(m,V(s*.688f,.403f,u*.431f),.114f,.477f,.11f,Brass);
                Plate(m,V(s*.497f,.413f,u*.465f),.101f,.48f,.06f,enamel,2);
                for(int v=-1;v<=1;v+=2){
                    Plate(m,V(s*.497f+v*.045f,.41f,u*.492f),.014f,.47f,.013f,Gold);
                    Rivet(m,V(s*.498f,.407f+v*.145f,u*.499f),.024f);
                }
            }
            var shaft=V(s*.499f,.687f,-.458f);
            m.Tube(shaft-X*.115f,shaft+X*.115f,.046f,.046f,Brass,12,1,false);
            var o=V(s*.10f,.391f,.474f);
            for(int j=0;j<2;j++){
                var a=o+Y*(j*.055f);
                var p=a;
                for(int k=1;k<=9;k++){
                    float f=k/9f;
                    var q=a+X*(s*.313f*f)+Y*(Sin(PI*f)*(.10f-j*.025f)+.033f*f);
                    m.Tube(p,q,.009f,.009f,Gold,5,1,false);
                    p=q;
                }
            }
            if(fine){
                for(int j=0;j<3;j++)m.Oval(o+X*(s*(.10f+j*.064f))-Y*(.059f+.027f*Sin(j*PI*.5f)),
                    V(.031f,.062f,.016f),enamel,2,8,5);
            }
        }
        var catchAt=V(0,.516f,.486f);
        m.Hoop(catchAt,X,Y,.108f,.022f,Gold,1,22);
        m.Oval(catchAt,V(.105f,.11f,.035f),Black,2);
    }
    internal static void Lid(ForestMesh m,int island,bool fine){
        var tone=Lacquer(island);
        Vector3 Arc(float f,float x=0,float outwards=0){
            float a=PI*f;
            return V(x,.049f+(.338f+outwards)*Sin(a),.458f-(.46f+outwards)*Cos(a));
        }
        Plate(m,V(0,.019f,.458f),1.534f,.064f,.956f,Dark,0);
        Plate(m,V(0,.04f,.458f),1.542f,.036f,.968f,Gold);
        // Barrel staves, chased bands, and closed end-grain cheeks.
        const int N=18;
        for(int j=0;j<N;j++){
            float a=j/(float)N,b=(j+1f)/N;
            void Strip(float left,float right,float r,Color color,int kind){
                m.Quad(Arc(a,left,r),Arc(b,left,r),Arc(b,right,r),Arc(a,right,r),color,kind);
            }
            Strip(-.737f,.737f,0,Color.Lerp(tone,fine?Jade:Cedar,.11f+.085f*(j%3)),2);
            for(int s=-1;s<=1;s+=2){
                float x=.735f*s;
                m.Quad(Arc(a,x),Arc(b,x),V(x,.043f,Arc(b).z),V(x,.043f,Arc(a).z),Cedar,0);
                foreach(float band in new[]{.496f,.708f}){
                    float w=band>.6f?.03f:.052f;
                    Strip(s*band-w,s*band+w,.007f,Brass,1);
                    Strip(s*band-w*.67f,s*band+w*.67f,.014f,band>.6f?Gold:Dark,band>.6f?1:0);
                    if(j%4==1 && band<.6f)m.Oval(Arc(a,s*band,.017f),Vector3.one*.028f,Gold,1,7,4);
                }
                if(fine)Strip(s*.065f-.009f,s*.065f+.009f,.009f,Gold,1);
            }
        }
        Plate(m,V(0,-.068f,.955f),.113f,.223f,.048f,Brass);
        var o=V(0,-.157f,.978f);
        m.Hoop(o,X,Y,.113f,.015f,Gold,1,22);
        m.Oval(o,V(.119f,.123f,.036f),tone,2,12,6);
        for(int j=0;j<6;j++){
            var a=PI*j/3;
            var v=X*Sin(a)+Y*Cos(a);
            m.Tube(o+Z*.036f+v*.014f,o+Z*.037f+v*.081f,.011f,.021f,Gold,7,1,false);
        }
        // Gold frame around red silk on the underside of the opened lid.
        Plate(m,V(0,-.018f,.46f),1.28f,.017f,.745f,Brass);
        Plate(m,V(0,-.029f,.46f),1.236f,.013f,.698f,C(0x643137),0);
        m.Hoop(V(0,-.04f,.46f),X,Z,.154f,.011f,Brass,1,24);
        for(int j=0;j<7;j++){
            var r=Rad(j*2*PI/7);
            m.Tube(V(0,-.039f,.46f)+r*.029f,V(0,-.039f,.46f)+r*.117f,.012f,.023f,Gold,7,1,false);
        }
    }
    internal static void Seal(ForestMesh m,int island){
        var p=V(0,.53f,.568f);
        m.Oval(p,V(.049f,.056f,.031f),Gem(island),3,10,6);
        for(int i=0;i<2;i++){
            var start=p+X*(i==0?-.014f:.014f);
            var end=start+V(i==0?-.015f:.04f,i==0?-.217f:-.167f,.018f);
            m.Tube(start,end,.009f,.009f,C(0xf4bd65),7,1,false);
            m.Oval(end,V(.023f,.045f,.023f),Gem(island),3,8,5);
        }
    }
    internal static void Coin(ForestMesh m){
        const float face=CoinHeight*.5f-.008f;
        m.Tube(-Z*face,Z*face,.111f,.111f,Brass,18,1,false);
        for(int i=-1;i<=1;i+=2){
            var o=Z*(i*face);
            m.Hoop(o,X,Y,.086f,.008f,Gold,3,16);
            m.Oval(o-Y*.018f,V(.036f,.043f,.007f),Gold,3);
            var basePt=o+Z*(i*.003f);
            var tip=basePt+Y*.061f;
            m.Quad(basePt-X*(i*.032f),basePt+X*(i*.032f),tip+X*(i*.002f),tip-X*(i*.002f),Gold,3);
        }
    }
    internal static void Spark(ForestMesh m){
        for(int j=0;j<4;j++){
            float a=PI*.5f*j;
            var v=X*Sin(a)+Y*Cos(a);
            var u=Vector3.Cross(v,Z);
            m.Quad(-u*.165f,v*(j%2==0?1:.68f),u*.165f,-v*.14f,C(0xffed9c),7);
        }
    }
}
