using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;

internal sealed partial class BreezeStage {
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
            return .11f+.43f*Pow(Max(0,Sin(y*PI)),.47f);
        }
        for(int i=0;i<17;i++){
            float a=i/17f,b=(i+1)/17f;
            m.Tube(P(0,.568f-1.026f*a),P(0,.568f-1.026f*b),R(a),R(b),
                i%6==2?Gold:body,26,i%6==2?1:4,false);
        }
        for(int i=0;i<20;i++){
            float a=i*Tau/20;
            var dir=Rad(a);
            Vector3 At(float f)=>Y*(.568f-1.026f*f)+dir*(R(f)+.02f);
            var tip=At(.584f);
            var across=Vector3.Cross(dir,Y);
            m.Vane(At(.385f),tip-At(.385f),across*.042f,dir*.018f,Gold,Milk,1);
            Dot(m,tip,.031f,i%5==0?Milk:Gold,i%5==0?3:1);
            m.StemArc(tip,At(.67f)+across*.067f,At(.77f),.009f,.007f,Gold,6,1);
        }
        for(int i=0;i<4;i++){
            float f=i==0?.225f:i==1?.332f:i==2?.836f:.916f;
            m.Hoop(Y*(.568f-1.026f*f),X,Z,R(f)+.016f,.014f,Gold,1,32);
        }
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
                m.Box(P(p.x,p.y,.076f),P(.751f,.754f,-.058f),C(0x38252c),0,false);
                for(int k=0;k<6;k++){
                    var at=P(p.x+.115f*(k-2.5f),p.y,.116f);
                    m.Box(at,P(.103f,.68f,-.08f),k%2==0?C(0x955237):C(0x76402f),0,false);
                }
                for(int s=-1;s<=1;s+=2){
                    var at=P(p.x,p.y+s*.235f,.158f);
                    Bar(m,at.x,at.y,.164f,.74f,.102f,C(0x3c3233),1);
                    for(int j=-1;j<=1;j++)Dot(m,at+X*(j*.26f)-Z*.033f,.021f,Gold,1);
                }
                var center=P(p.x,p.y,.201f);
                for(int s=0;s<4;s++){
                    float a=s*PI*.5f;
                    Rod(m,center+.125f*Ray(a),center+.125f*Ray(a+PI*.5f),.014f,C(0xbe894c));
                }
            }else if(end){
                for(int s=-1;s<=1;s+=2){
                    Bar(m,p.x+s*.228f,p.y-.022f,.092f,.075f,.499f,Bark,0);
                    Rod(m,P(p.x+s*.225f,p.y-.265f,.137f),P(p.x+s*.225f,p.y+.211f,.137f),.017f,tint,3);
                    Bar(m,p.x+s*.226f,p.y-.244f,.138f,.116f,.087f,Gold,1);
                    m.StemArc(P(p.x,p.y+.288f,.122f),P(p.x+s*.195f,p.y+.18f,.122f),
                        P(p.x+s*.346f,p.y+.22f,.122f),.044f,.016f,tint,7,3);
                }
                Band(m,P(p.x,p.y-.012f,.132f),.113f,.018f,tint,3,24);
                Bar(m,p.x,p.y-.29f,.125f,.638f,.043f,Gold,1);
            }else{
                for(int k=0;k<4;k++){
                    var dir=Ray(k*PI*.5f);
                    m.Vane(P(p.x,p.y,.067f),dir*.084f,Vector3.Cross(dir,Z)*.026f,-Z*.021f,tint,Blue,1);
                }
            }
        }
        Rod(m,P(0,-1.83f),P(0,1.83f),.039f,Gold);
        for(int j=-2;j<=2;j++){
            var q=P(0,j*.706f,.044f);
            m.Box(q,P(.331f,.161f,-.114f),C(0x354248),1,false);
            Rod(m,q-Y*.11f-Z*.069f,q+Y*.11f-Z*.069f,.046f,Gold);
            for(int s=-1;s<=1;s+=2)Dot(m,q+X*(.117f*s)-Z*.066f,.017f,Milk);
        }
    }
    static void Traveller(ForestMesh m,Color c,bool breeze){
        Dot(m,P(0,.122f),.149f,c,3);
        m.Tube(P(0,.023f),P(0,-.203f),.073f,.195f,c,17,4,false);
        for(int s=-1;s<=1;s+=2){
            Dot(m,P(s*.054f,.132f,.064f),.024f,Dark,2);
            if(breeze){
                m.Vane(P(s*.064f,.034f),P(s*.216f,.188f),Y*.075f,Z*.021f,Milk,c,3);
                m.Vane(P(s*.064f,.032f),P(s*.218f,-.096f),Y*.052f,Z*.012f,Milk,Ice,4);
            }else{
                m.Vane(P(s*.068f,.223f),P(s*.118f,.127f),X*.05f,Z*.033f,Gold,Milk,3);
                m.Vane(P(s*.016f,-.011f,.053f),P(s*.163f,-.176f,.021f),X*.069f,Z*.037f,Milk,c,4);
            }
        }
        Band(m,P(0,-.045f,.149f),.031f,.009f,breeze?Ice:Gold,3,14);
    }
}
