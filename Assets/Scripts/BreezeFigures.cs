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
        var body=id==0?Red:id==1?IslandPigments.Jade:IslandPigments.Brass;
        // A doubled braid is tied through the loop, under a short ferrule.
        for(int s=-1;s<=1;s+=2){
            Vector3 Twist(float v)=>P(s*.013f*Cos(21*v),.718f+.961f*v,s*.013f*Sin(21*v));
            for(int j=0;j<22;j++)
                Rod(m,Twist(j/22f),Twist((j+1)/22f),.014f,s<0?IslandPigments.Patina:Red,8);
        }
        for(int i=0;i<2;i++){
            float at=i==0?.731f:1.564f;
            m.Tube(Y*at,Y*(at+.12f),.047f,.039f,Gold,12,1,false);
            m.Hoop(Y*(at+.073f),X,Z,.046f,.012f,Jade,4,15);
        }
        Band(m,P(0,.65f),.117f,.028f,Gold);
        m.Tube(-Y*.43f,-Y*.651f,.044f,.027f,Gold,12,1,false);
        Dot(m,P(0,-.52f),.091f,Milk,4);
        for(int i=0;i<3;i++)m.Hoop(-Y*(.587f+.024f*i),X,Z,.056f-.008f*i,.011f,Gold,1,16);
        m.Vane(P(0,-.58f),P(.09f,-.65f),X*.131f,Z*.048f,body,Gold,2);
        // Bell, raindrop and beehive are distinct even without colour.
        float R(float y){
            if(id==0)return .18f+.25f*y+.24f*y*y;
            if(id==1)return .06f+.486f*Sin(PI*Pow(y,1.38f));
            return .11f+.43f*Pow(Max(0,Sin(y*PI)),.47f);
        }
        // Continuous raised body under the chasing. No internal discs or
        // ridges at the old ring seams. A thin return closes the flared lip.
        m.Enamel(27,42,(u,v)=>{
            float a=Tau*v;
            float f=RoundToInt(27*u)/27f;
            float flute=1-.016f*Sin(PI*f)*Cos((id==0?8:id==1?12:10)*a);
            return Y*(.568f-1.026f*f)+Rad(a)*(R(f)*flute);
        },(u,v)=>{
            float fluting=.052f*Cos(v*Tau*(id==0?8:id==1?12:10));
            var baseColor=Color.Lerp(body,IslandPigments.Patina,.169f*(1-Cos(4*PI*u)));
            return baseColor*(.81f+.18f*Sin(u*PI)+fluting);
        },id==2?7:4,true);
        m.Tube(Y*.551f,Y*.587f,R(0)+.012f,.069f,Gold,30,1,false);
        m.Tube(Y*-.434f,Y*-.468f,R(1)+.018f,R(1)*.91f,IslandPigments.Brass,39,7,false);
        m.Tube(Y*-.46f,Y*-.469f,R(1)*.839f,R(1)*.836f,Dark,39,4,false);
        for(int i=0;i<3;i++){
            float f=(2.5f+6*i)/17;
            m.Hoop(Y*(.568f-1.026f*f),X,Z,R(f)+.005f,i==1?.022f:.016f,Gold,1,47);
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
        // A pair of pocket-sized lanterns cut from enamel and brass. Leave
        // room between adjacent tiles and keep the two silhouettes different.
        var glaze=breeze?C(0x67dcd8):C(0xffbd51);
        var skin=breeze?C(0x9be9fb):C(0xffe4b6);
        var mask=P(0,.103f,.036f);
        m.Oval(mask,new Vector3(.156f,.136f,.127f),skin,2,19,13);
        m.Oval(P(0,-.106f),new Vector3(.138f,.136f,.122f),glaze,4,17,12);
        m.SeaRing(P(0,-.033f),X,Z,.117f,.013f,Gold,1,25,6);
        m.SeaRing(P(0,-.21f),X,Z,.092f,.014f,Gold,1,24,6);
        for(int s=-1;s<=1;s+=2){
            var side=X*s;
            var eye=P(.067f*s,.121f,.15f);
            m.Oval(eye,new Vector3(.027f,.037f,.019f),Dark,2,13,8);
            m.Oval(eye+P(-.006f,.011f,.016f),Vector3.one*.009f,Milk,3,9,6);
            m.Oval(eye+P(.031f*s,-.038f,-.019f),new Vector3(.027f,.013f,.009f),Pink,2,13,7);
            m.Oval(P(.067f*s,-.232f,.061f),new Vector3(.047f,.026f,.06f),skin,2,11,7);
            if(breeze){
                var at=P(s*.084f,.017f);
                for(int j=0;j<2;j++){
                    var d=P(s*(.197f-.041f*j),.167f-.273f*j);
                    var edge=at+d;
                    m.Vane(at,d,Y*(j==0?.099f:.068f),-Z*.037f,Milk,c,4);
                    m.StemArc(at,at+d*.47f-Z*.029f,edge,.009f,.003f,Ice,6,1);
                    Dot(m,at+d*.749f-Z*.029f,.024f,Milk,3);
                }
                var tip=mask+P(.133f*s,.186f,.04f);
                m.StemArc(mask+side*.044f,mask+Y*.245f+Z*.016f,tip,.012f,.007f,Gold,6,1);
                Dot(m,tip,.023f,Ice);
            }else{
                var ear=mask+P(.082f*s,.142f,.016f);
                m.Oval(ear,new Vector3(.047f,.109f,.041f),c,1,13,11);
                m.Oval(ear-Z*.029f,new Vector3(.026f,.083f,.019f),Pink,2,12,8);
                m.Oval(mask+P(s*.027f,-.04f,.117f),new Vector3(.039f,.028f,.023f),Milk,2,11,7);
            }
            m.Oval(P(s*.112f,-.074f,.086f),new Vector3(.037f,.069f,.036f),skin,2,11,8);
        }
        Dot(m,mask+P(0,-.021f,.14f),.019f,breeze?Blue:Bark,2);
        Dot(m,P(0,-.099f,.123f),.046f,Milk);
        Band(m,P(0,-.099f,.129f),.049f,.011f,Gold,1,19);
    }
}
