using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;

internal sealed partial class DewCraft {
    public Vector3 Home {get;private set;}
    public Transform terrace,highlight;
    readonly Transform[] furnishings=new Transform[DewLedger.Plots];
    readonly Transform[] visitors=new Transform[7];
    static readonly Vector3[] Perches={
        V(2.77f,.02f,-1.16f),V(-2.99f,0,2.29f),V(-2.11f,0,-1.64f),V(1.28f,2.47f,1.27f),
        V(-3.89f,1.47f,1.12f),V(-6.84f,1.49f,-2.61f),V(4.23f,1.45f,-1.96f)
    };
    public void HomeFriends(DewLedger data,float t){
        for(int i=0;i<7;i++){
            bool home=data.CanCall(i) && data.active!=i;
            if(home && !visitors[i])visitors[i]=Pet(i,terrace);
            var guest=visitors[i];
            if(!guest)continue;
            if(guest.gameObject.activeSelf!=home)guest.gameObject.SetActive(home);
            if(!home)continue;
            if(Habits!=null){
                var day=Habits.Get(InkId.Of(InkId.Buddy,0,i),(AnimalKind)i);
                day.AtHome(Habits,guest,terrace.TransformPoint(Perches[i]),i<3?.86f:1.12f,DewLedger.Animals[i]);
                continue;
            }
            float wave=Sin(t*1.83f+i);
            guest.localPosition=Perches[i]+Y*(i>=3?.19f*wave:.032f*Abs(wave));
            guest.localRotation=Quaternion.Euler(0,180+22*wave+i*9,0);
        }
    }
    readonly int[] types=new int[DewLedger.Plots];
    int flowers=-1;
    public static Vector3 Plot(int i)=>V((i%2==0?-1:1)*(i>=6?2.2f:4.93f),0,i==6 || i==7?4.58f:i/2*3.35f-3.71f);
    public void BuildHome(Vector3 door,DewLedger data){
        Home=door+V(-14,52,7);
        terrace=Make("雾杉 · 树冠小屋",root,BuildTerrace,Home,true);
        void Solid(Vector3 center,Vector3 size){
            var box=terrace.gameObject.AddComponent<BoxCollider>();box.center=center;box.size=size;
        }
        terrace.gameObject.layer=IslandContact.Layer;
        Solid(-Y*.26f,V(13.65f,.52f,12.29f));
        Solid(V(0,1.55f,5.95f),V(7,3.1f,.16f));
        Solid(V(0,3.8f,3.56f),V(7.61f,1.13f,5.14f));
        for(int i=-1;i<=1;i+=2)Solid(V(i*3.39f,1.61f,1.57f),V(.28f,3.22f,.28f));
        highlight=Make("金线 · 布置",terrace,m=>{
            m.Hoop(Vector3.zero,X,Z,1.35f,.038f,Gold,3,48);
            for(int i=0;i<4;i++)m.Oval(Rad(i*PI/2)*1.35f,Vector3.one*.093f,Mint,3);
        });
        Layout(data);highlight.gameObject.SetActive(false);
        Physics.SyncTransforms();
    }
    public void Layout(DewLedger data,int slot=-1,int sample=0,int angle=0){
        highlight.gameObject.SetActive(slot>=0);
        if(slot>=0)highlight.localPosition=Plot(slot)+Y*.06f;
        for(int i=0;i<types.Length;i++){
            int type=i==slot?sample:data.garden[i];
            if(types[i]!=type || type==1 && flowers!=data.harvest){
                Release(furnishings[i]);types[i]=type;
                furnishings[i]=Piece(type,terrace,Plot(i),0,data.harvest);
            }
            if(furnishings[i])furnishings[i].localRotation=Quaternion.Euler(0,(i==slot?angle:data.turn[i])*90,0);
        }
        flowers=data.harvest;
    }
    // The deck carries collision. Movable pieces never alter a saved landing,
    // hit a player trying a different layout, or obstruct an old door scene.
    static void BuildTerrace(ForestMesh m){
        for(int i=-15;i<=15;i++){
            var tone=Color.Lerp(Oak,Beam,m.Range(.13f,.58f));
            m.Box(V(0,-.132f,i*.4f),V(13.81f,.26f,.393f),tone);
            for(int s=-1;s<=1;s+=2){
                m.Oval(V(6.66f*s,0,i*.4f),V(.037f,.016f,.037f),Bark,1,5,3);
            }
        }
        for(int i=-3;i<=3;i++)m.Box(V(i*2.11f,-.398f,0),V(.43f,.34f,12.74f),Bark);
        for(int i=-6;i<=6;i++)m.Box(V(i*.54f,1.57f,5.96f),V(.528f,3.14f,.15f),i%2==0?Oak:Bark);
        m.Hoop(V(0,1.92f,5.8f),X,Y,1.12f,.086f,Beam,1,48);
        m.Oval(V(0,1.92f,5.83f),V(1.08f,1.08f,.047f),C(0xffb564),3,30,20);
        for(int i=-1;i<=1;i++)m.Box(V(i*.52f,1.92f,5.74f),V(.065f,i==0?2.14f:1.88f,.1f),Bark);
        m.Box(V(0,1.92f,5.74f),V(2.16f,.065f,.11f),Bark);
        m.Tube(V(0,-.3f,6.97f),V(.4f,-12.7f,7.63f),1.31f,.74f,Bark,16);
        for(int i=0;i<9;i++){
            var root=V(.39f,-10.12f,7.16f)+Rad(i*2.4f)*.37f;
            var bend=root+Rad(i*2.4f)*1.58f-Y*3.03f;
            m.Tube(root,bend,.43f,.242f,Bark);
            m.Tube(bend,bend-Y*(2.1f+.75f*Sin(i)),.25f,.002f,Oak);
            m.Crown(bend,V(1.75f,.63f,1.45f),Tile);
        }
        for(int s=-1;s<=1;s+=2){
            var side=X*s;
            var root=V(0,-11,7.3f);
            m.Tube(root,V(5.8f*s,-.42f,-3.32f),.89f,.31f,Bark,12);
            m.Tube(root,V(6.93f*s,6.35f,5.8f),.84f,.46f,Bark,14);
            for(int j=0;j<12;j++){
                var basePoint=V(6.43f*s,4.87f,5.57f);
                var at=basePoint+Rad(j*2.4f)*(2+.16f*j)+Y*m.Range(.5f,3.8f);
                m.Tube(basePoint-Y*2.15f,at,.276f,.068f,Bark);
                var tint=Color.Lerp(Tile,Leaf,m.Range(.09f,.77f));
                m.Crown(at,V(2.92f,1.29f,2.56f),tint);
                m.Crown(at+Y*.86f+side*.32f,V(2.32f,.78f,1.92f),Color.Lerp(tint,Mint,.24f));
                for(int k=0;k<11;k++){
                    var d=Rad(k*2.4f);
                    var q=at+d*2.32f;
                    m.Crown(q,V(1.03f,.59f,.91f),Color.Lerp(tint,Leaf,m.Range(.08f,.62f)),7);
                    if(k%3==1)Blossom(m,q-Y*.43f,.29f,k%2==0?Rose:Pale);
                }
            }
            for(int i=0;i<6;i++){
                var a=side*6.73f+Z*(i*2.38f-5.95f);
                m.Tube(a,a+Y*.93f,.095f,.066f,Bark);
                m.Oval(a+Y*.94f,Vector3.one*.127f,Gold,3);
                if(i<5){
                    var b=a+Z*1.19f;
                    m.Tube(a+Y*.83f,b+Y*.55f,.035f,.032f,Pale);
                    m.Tube(b+Y*.55f,b+Z*1.19f+Y*.83f,.032f,.035f,Pale);
                }
            }
            for(int i=0;i<2;i++){
                Vector3 foot=V(3.39f*s,0,1.57f+i*4.33f);
                m.Tube(foot,foot+Y*3.59f,.16f,.139f,Bark,12);
                m.Tube(foot+Y*.12f,foot+Y*.32f,.21f,.18f,Beam,12);
                m.Tube(foot+Y*2.86f,foot+Y*3.19f-side*.53f,.118f,.08f,Oak);
            }
            for(int k=0;k<14;k++){
                float i=k/14f,j=(k+1)/14f;
                Vector3 Line(float f)=>side*(4.14f*f)+Y*(4.91f-1.78f*f+.39f*Pow(f,5));
                var a=Line(i);var b=Line(j);
                var z=Z*.92f;var back=Z*6.31f;
                m.Quad(a+z,b+z,b+back,a+back,k%2==0?Tile:C(0x1e5754),1);
                m.Tube(b+z,b+back,.04f,.05f,Tile);
                m.Tube(a+z,b+z,.095f,.095f,Beam);
            }
            var hook=V(2.63f*s,3.69f,1.23f);
            m.Tube(hook,hook-Y*.53f,.018f,.019f,Gold);
            Lantern(m,hook-Y*.81f,.29f);
        }
        m.Tube(V(0,4.94f,.86f),V(0,4.94f,6.42f),.123f,.126f,Beam);
        m.Tube(V(-3.58f,3.28f,1.57f),V(3.58f,3.28f,1.57f),.163f,.16f,Bark);
        for(int i=0;i<3;i++)m.Hoop(V(0,.026f,-1.66f),X,Z,1.38f+.12f*i,.02f,i==1?Pale:Gold,1,54);
        for(int i=0;i<10;i++)m.Oval(V(0,.024f,-1.66f)+Rad(i*.62832f)*1.09f,V(.09f,.015f,.09f),Pale,1,7,4);
    }
}
