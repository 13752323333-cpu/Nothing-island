using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;

internal sealed partial class BreezeStage {
    static void Boat(ForestMesh m){
        // Curved gunwales, covered cabin, oar and the three lamp hooks.
        Vector3 Hull(float u,float row)=>P(u*.87f,row*.28f+.26f*u*u-.291f,.02f+row*.01f);
        for(int i=0;i<20;i++){
            float a=-1+i*.1f,b=a+.1f;
            m.Quad(Hull(a,0),Hull(b,0),Hull(b,1),Hull(a,1),i%2==0?Bark:C(0x82523b),0);
            for(int j=0;j<=1;j++)Rod(m,Hull(a,j),Hull(b,j),.022f,j==0?Jade:Gold);
        }
        for(int i=0;i<3;i++)Rod(m,P(i*.29f-.29f,.013f),P(i*.29f-.29f,.536f),.017f,Bark,0);
        Rod(m,P(-.54f,.533f),P(.54f,.533f),.031f,Bark,0);
        for(int j=0;j<2;j++){
            var a=P(-.61f,.53f+.048f*j);
            var b=P(.61f,.53f+.048f*j);
            m.StemArc(a,P(0,.82f),b,.055f,.055f,j==0?Gold:Jade,8,1);
        }
        Rod(m,P(-.72f,.41f,.11f),P(-.42f,-.49f,.11f),.021f,Gold);
        m.Vane(P(-.485f,-.287f,.115f),P(.128f,-.254f),X*.076f,Z*.044f,Gold,Bark,1);
    }
    static void Pier(ForestMesh m){
        for(int s=0;s<2;s++){
            float x=s*.289f;
            Bar(m,x,-.35f,0,.083f,.79f,Bark,0);
            Bar(m,x,.02f,.022f,.101f,.049f,Gold,1);
            m.StemArc(P(x-.063f,.097f),P(x,.338f),P(x+.063f,.097f),.023f,.015f,Gold);
        }
        Bar(m,.089f,-.078f,.052f,.854f,.102f,Gold,1);
        Dot(m,P(.117f,.153f,.051f),.143f,Red,4);
        Dot(m,P(.117f,.153f,.103f),.097f,Milk);
    }
    static void River(ForestMesh m){
        for(int i=0;i<5;i++){
            Vector3 Wave(int k)=>P((k-30)*.126f,-1.04f-.122f*i+.042f*Sin(k*.55f+i*3.98f));
            for(int j=0;j<60;j++)if(j%14!=i*3)
                Rod(m,Wave(j),Wave(j+1),.011f,i==0?Sky:Blue,2);
        }
    }
    static void Flower(ForestMesh m,bool ink){
        for(int i=0;i<5;i++){
            var d=Ray(i*Tau/5);
            var side=Vector3.Cross(d,Z);
            m.Vane(Vector3.zero,d*.23f,side*.09f,Z*.049f,ink?C(0x41163f):Pink,ink?Dark:Red,2);
            if(!ink)Dot(m,d*.162f,.077f,Pink,2);
            m.Tube(d*.038f-Z*.046f,d*.161f-Z*.044f,.013f,.002f,ink?Red:Milk,6,3,false);
        }
        Dot(m,-Z*.045f,.072f,ink?Dark:Gold,4);
        if(ink){
            Rod(m,P(-.119f,-.119f,.078f),P(.119f,.119f,.078f),.024f,Red,3);
            Rod(m,P(.119f,-.119f,.078f),P(-.119f,.119f,.078f),.024f,Red,3);
        }
    }
    static void Basket(ForestMesh m){
        for(int j=0;j<5;j++){
            float width=.32f+.048f*j;
            Bar(m,0,j*.059f-.193f,.018f,width*2,.055f,j%2==0?Gold:Bark,1);
        }
        for(int i=-4;i<=4;i++)
            Rod(m,P(i*.11f,.038f,.057f),P(i*.071f,-.196f,.057f),.013f,Jade,2);
        Bar(m,0,.078f,.105f,1.12f,.061f,Milk,3);
        for(int i=-1;i<=1;i++)Dot(m,P(i*.174f,-.058f,.091f),.056f,Red,4);
    }
    static void Chime(ForestMesh m,int id){
        var body=id==0?Red:id==1?Sky:Gold;
        Rod(m,P(0,.688f),P(0,1.69f),.022f,Gold);
        Band(m,P(0,.65f),.117f,.028f,Gold);
        Dot(m,P(0,-.52f),.108f,Milk,3);
        m.Vane(P(0,-.58f),P(.09f,-.65f),X*.131f,Z*.048f,body,Gold,2);
        // Bell, raindrop and beehive are distinct even without colour.
        float R(float y){
            if(id==0)return .18f+.25f*y+.24f*y*y;
            if(id==1)return .06f+.486f*Sin(PI*Pow(y,1.38f));
            return .11f+.43f*Pow(Sin(y*PI),.47f);
        }
        for(int i=0;i<17;i++){
            float a=i/17f,b=(i+1)/17f;
            m.Tube(P(0,.568f-1.026f*a),P(0,.568f-1.026f*b),R(a),R(b),
                i%6==2?Gold:body,26,i%6==2?1:4,false);
        }
        for(int j=-1;j<=1;j++){
            float x=.23f*j;
            Dot(m,P(x,-.065f,.483f),.042f,Milk,3);
        }
    }
    static void Whale(ForestMesh m){
        m.Oval(P(.084f,.062f),P(1.64f,.652f,-.172f),Blue,4,25,10);
        m.Oval(P(.396f,-.176f,.036f),P(1.293f,.403f,-.177f),C(0x40888d),2,25,9);
        var tip=P(-1.55f,.14f,.014f);
        for(int s=-1;s<=1;s+=2)m.Vane(tip,-X*.65f+Y*(s*.48f),Y*.277f,Z*.1f,Jade,Sky,4);
        m.Vane(P(.545f,.072f,.221f),P(-.572f,-.733f),P(.347f,-.083f),Z*.07f,Blue,Jade,4);
        Dot(m,P(1.16f,.127f,.222f),.075f,Milk,3);
        for(int i=0;i<9;i++)Dot(m,P(-1.1f+i*.16f,.163f+.066f*Sin(i),.184f),.021f,Ice);
    }
    static Vector2 Tile(int cell,bool right)=>new Vector2((right?2.01f:-2.01f)+(cell%4-1.5f)*.832f,(cell/4-1.5f)*.832f);
    static void Maze(ForestMesh m){
        for(int side=0;side<2;side++)for(int i=0;i<16;i++){
            bool right=side==1;
            var p=Tile(i,right);
            bool wall=BreezeTrial.Wall(i,right);
            bool end=i==(right?12:15);
            Color tint=right?Sky:Gold;
            Bar(m,p.x,p.y,.026f,.802f,.802f,wall?Bark:(right?C(0x225268):C(0x574437)),0);
            if(wall){
                for(int k=0;k<3;k++){
                    var tile=P(p.x,p.y+.212f*(k-1),.082f);
                    m.Box(tile,new Vector3(.73f,.195f,.083f),k==1?C(0x984e33):C(0x80513a),0,false);
                    Rod(m,tile-X*.278f-Z*.043f,tile+X*.278f-Z*.043f,.012f,Gold,1);
                }
            }else if(end){
                for(int s=-1;s<=1;s+=2)
                    Bar(m,p.x+s*.205f,p.y,.106f,.042f,.543f,tint,3);
                Bar(m,p.x,p.y+.276f,.126f,.56f,.056f,tint,3);
                Band(m,P(p.x,p.y,.147f),.112f,.021f,tint,3,24);
            }else Dot(m,P(p.x,p.y,.069f),.034f,tint,1);
        }
        Rod(m,P(0,-1.6f),P(0,1.6f),.018f,Gold);
        Dot(m,Vector3.zero,.071f,Milk);
    }
    static void Traveller(ForestMesh m,Color c){
        Dot(m,P(0,.122f),.149f,c,3);
        m.Tube(P(0,.023f),P(0,-.203f),.073f,.195f,c,17,4,false);
        for(int s=-1;s<=1;s+=2){
            Dot(m,P(s*.054f,.132f,.064f),.024f,Dark,2);
            m.Vane(P(s*.064f,.034f),P(s*.213f,.159f),Y*.075f,Z*.021f,Milk,c,3);
        }
    }
}
