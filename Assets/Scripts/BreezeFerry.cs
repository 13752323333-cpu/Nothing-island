using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;

// Two shows on existing ponds. All prop positions are in local metres;
// the water, bank, tree canopy and surface reflections belong to the island.
internal sealed partial class BreezeStage {
    Part target,wake,helper;
    public Vector3 Pond {get;private set;}
    public bool WaterSet=>game.Island==2 || game.Island==3;
    float waterline,unit;
    void SetWater(Meadow world){
        bool ferry=game.Island==2;
        var lake=world.pools.all.Find(l=>l.isle==game.Island && (ferry?!l.shallow:l.mirror));
        Pond=lake.At(0,0);
        unit=ferry?1.38f:1;
        waterline=ferry?-.95f:-1.61f;
        var frame=root.transform;
        frame.position=Pond-Y*(waterline*unit);
        frame.localScale=Vector3.one*unit;
        frame.rotation=Quaternion.Euler(0,ferry?12:0,0);
    }
    public float OverWater(float aspect,ref Vector3 eye,ref Vector3 focus){
        bool ferry=game.Island==2;
        var frame=root.transform;
        float t=game.Age+game.FinishAge;
        float span=Max(6.6f,10.45f/Max(.52f,aspect));
        float angle=ferry?54:58;
        float distance=span*.5f/Tan(angle*Deg2Rad*.5f);
        var tilt=Quaternion.Euler(ferry?11.5f:9.2f,(ferry?4:2)*Sin(t*.38f),0);
        focus=frame.TransformPoint(P(0,ferry?-.36f:-.19f));
        eye=focus+frame.rotation*tilt*Vector3.back*(unit*distance);
        return angle;
    }
    static void Ripple(ForestMesh m){
        for(int row=0;row<4;row++){
            Vector3 At(float a){
                var dir=Rad(a);
                return new Vector3(dir.x*(.95f+row*.122f),.011f*Sin(5*a+row),dir.z*(.31f+row*.138f));
            }
            for(int k=0;k<64;k++)if(Sin(k*.47f+row*2.17f)+.86f*Cos(k*1.7f)>-.13f)
                Rod(m,At(k*Tau/64),At((k+1)*Tau/64),.014f-row*.002f,row==0?Ice:Sky,3);
        }
    }
    void Ferry(float t){
        float x=game.Boat(t);
        float lift=.031f*Sin(4.41f*t);
        float roll=2.45f*Sin(3.9f*t);
        token.Put(new Vector2(x,-.703f+lift),roll);
        token.tr.localRotation*=Quaternion.Euler(0,8*Cos(t*.84f+.28f),0);
        void OnBoard(Part part,Vector3 joint,float tilt,float size=1){
            part.tr.localPosition=token.tr.localPosition+token.tr.localRotation*joint;
            part.tr.localRotation=token.tr.localRotation*Quaternion.Euler(0,0,tilt);
            part.tr.localScale=Vector3.one*size;
        }
        OnBoard(outline,P(-.65f,.137f,.285f),-14+21*Sin(t*3.3f));
        wake.Put(new Vector2(x,waterline+.058f),0,1+.067f*Sin(t*4),.19f);
        Light(wake,.69f+.17f*Sin(t*4));
        for(int i=0;i<3;i++){
            bool on=i<game.Score || game.Assisted;
            float fire=on && i==game.Score-1?game.Pulse:0;
            OnBoard(lights[i],P((i-1)*.292f,.262f,.28f),2.8f*Sin(3.7f*t+i),.94f+.18f*fire);
            Light(lights[i],on?1.33f+fire*.76f:.34f);
        }
        for(int j=3;j<20;j++){
            lights[j].Visible(!game.Done);
            float u=(j-2f)/18f;
            lights[j].Put(game.Ember(u),0,(.183f+.103f*Pow(u,2))*(game.Aligned?1.2f:1),.46f);
            Light(lights[j],game.Aligned?1.56f:.87f);
        }
        focus.Visible(!game.Done);
        focus.Put(game.Ember(Max(0,game.ThrowAge)/BreezeTrial.FlightTime),0,1.06f,.49f);
        target.Visible(!game.Done);
        target.Put(game.Ember(1),t*43,.55f,.566f);
        Light(target,game.Aligned?1.68f:.67f);
    }
    static void Lantern(ForestMesh m){
        Rod(m,Y*.115f,Y*.257f,.01f,Bark,0);
        m.Oval(Vector3.zero,new Vector3(.116f,.148f,.116f),C(0xff9946),3,16,12);
        for(int s=-1;s<=1;s+=2){
            m.Tube(Y*(s*.122f),Y*(s*.147f),.073f,.065f,Gold,14,1,false);
            m.Hoop(Y*(s*.087f),X,Z,.096f,.007f,Gold,1,18);
        }
        for(int i=0;i<8;i++){
            var d=Rad(i*Tau/8);
            m.StemArc(Y*.128f+d*.057f,d*.183f,d*.057f-Y*.128f,.006f,.006f,Bark,6);
        }
        Dot(m,P(0,0,.107f),.04f,Milk);
        Rod(m,-Y*.146f,-Y*.201f,.012f,Red,2);
    }
    static void Paddle(ForestMesh m){
        Rod(m,P(-.084f,.168f),P(.167f,-.419f),.018f,Bark,0);
        Rod(m,P(-.093f,.189f),P(-.06f,.118f),.026f,Gold);
        m.Vane(P(.123f,-.311f),P(.117f,-.342f),X*.075f,Z*.023f,C(0xc58749),Jade,0);
        for(int i=0;i<3;i++)Band(m,P(.013f,-.025f),.048f+i*.013f,.004f,Gold,1,13);
    }
    static void Boat(ForestMesh m){
        // Planked hull with turned-up tips and an overhanging tiled roof.
        Vector3 Hull(float u,float v,int side)=>
            P(.965f*u,.237f*u*u-.348f+v*.345f,side*(.176f+.126f*v)*(.17f+.83f*Pow(Max(0,1-u*u),.7f)));
        for(int i=0;i<28;i++){
            float a=-1+i/14f,b=a+1/14f;
            for(int side=-1;side<=1;side+=2){
                for(int j=0;j<4;j++){
                    float v=j*.25f;
                    var from=Hull(a,v,side);
                    var to=Hull(b,v,side);
                    m.Quad(from,to,Hull(b,v+.25f,side),Hull(a,v+.25f,side),j%2==0?C(0x9a5233):Bark,0);
                    if(j==2)Rod(m,from,to,.014f,Jade);
                }
                Rod(m,Hull(a,1,side),Hull(b,1,side),.019f,Gold);
                if(i%3==0){
                    Rod(m,Hull(a,.2f,side),Hull(a,1,side),.013f,Dark,0);
                    Dot(m,Hull(a,.77f,side),.018f,Gold,1);
                }
            }
            m.Quad(Hull(a,.94f,-1),Hull(a,.94f,1),Hull(b,.94f,1),Hull(b,.94f,-1),C(0xb86941),0);
        }
        for(int s=-1;s<=1;s+=2){
            for(int k=-1;k<=1;k+=2){
                var q=P(.431f*s,.02f,.22f*k);
                Rod(m,q,q+Y*.536f,.024f,C(0x97362a),0);
                Rod(m,q+Y*.452f,q+Y*.52f,.036f,Gold);
                m.StemArc(q+Y*.288f,q+Y*.47f,q+Y*.511f-X*(s*.195f),.019f,.012f,Bark,6,0);
            }
            Vector3 Ridge(float u,float v)=>P(u*(.573f+.051f*v),.72f-v*.263f+.10f*v*v+
                (.055f+.089f*v)*Pow(Abs(u),5.4f),.366f*v*s);
            for(int j=0;j<18;j++){
                float a=j/9f-1,b=(j+1)/9f-1;
                for(int k=0;k<6;k++){
                    float v=k/6f,w=(k+1)/6f;
                    m.Quad(Ridge(a,v),Ridge(b,v),Ridge(b,w),Ridge(a,w),k%2==0?Jade:Blue,4);
                    Rod(m,Ridge(a,v),Ridge(a,w),.011f,C(0x224d52),4);
                }
                Rod(m,Ridge(a,1),Ridge(b,1),.024f,Gold);
                Rod(m,Ridge(a,0),Ridge(b,0),.019f,Gold);
                Dot(m,Ridge(a,1),.02f,Jade,4);
            }
            Dot(m,P(.57f*s,.808f),.044f,Gold,1);
            var fin=Hull(s,1,1);
            m.Vane(fin,X*(s*.105f)+Y*.19f,Y*.067f,Z*.047f,Gold,Jade,1);
            Rod(m,P(-.49f,.527f,s*.216f),P(.49f,.527f,s*.216f),.036f,Bark,0);
        }
        // A rolled bamboo curtain in the shade, behind the three lamps.
        for(int k=0;k<15;k++){
            float x=.051f*(k-7);
            Rod(m,P(x,.04f,-.193f),P(x,.52f,-.193f),.024f,k%3==0?Bark:C(0xae8157),0);
        }
    }
    static void Pier(ForestMesh m){
        for(int i=0;i<10;i++){
            var point=P(-.57f+i*.114f,-.052f+.009f*Sin(i),.137f);
            m.Box(point,P(.106f,.092f,-.98f),i%3==1?C(0x996243):Bark,0,false);
            Dot(m,point+P(0,.047f,.401f),.011f,Gold,1);
        }
        for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2){
            var post=P(.42f*i-.084f,0,.386f*j+.137f);
            float h=i<0?.91f:.144f;
            m.Tube(post-Y*.91f,post+Y*h,.068f,.054f,Bark,12,0,false);
            for(int r=1;r<=3;r++)m.Hoop(post+Y*(h-r*.029f),X,Z,.059f,.011f,Gold,1,14);
            if(i<0){
                var end=post+Y*h;
                Rod(m,end,end+X*.296f,.023f,Gold);
                m.Oval(end+P(.238f,-.173f),P(.083f,.122f,-.082f),C(0xe7732b),3,12,7);
                Rod(m,end+X*.238f,end+P(.238f,-.306f),.011f,Gold);
            }
        }
        m.Tube(P(.075f,-.027f,.43f),P(.075f,.068f,.43f),.16f,.107f,Blue,16,4,false);
        m.Hoop(P(.075f,.074f,.43f),X,Z,.11f,.018f,Gold,1,19);
    }
}
