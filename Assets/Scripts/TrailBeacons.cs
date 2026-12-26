using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;

// The old footpaths lead to four instruments per island. Their feet sit
// outside the junction so all four approaches remain clear. Only their
// lightweight moving parts turn, with the same response for both travellers.
internal sealed class TrailBeacons : System.IDisposable {
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    static readonly Color Slate=C(0x59616e),Ivory=C(0xffe6b7),Gold=C(0xe9aa54),
        Bronze=C(0x8c5535),Jade=C(0x217578),Wood=C(0x7c4937),Night=C(0x33304a);
    static readonly string[] Names={"回风车","悬月弦","萤花灯","小星仪"};
    static readonly string[] Lines={
        "看，风车又转起来了。你一靠近，它就知道风从哪儿来。",
        "月亮缺了一小块，正好能挂上这几根弦。",
        "原来萤火虫睡着了，花会替它们守一盏灯。",
        "最小的那颗星也有自己的路。我们再陪它转一圈吧。"
    };
    const float Tau=PI*2;
    const int Count=(HiddenCove.Index+1)*FarTrails.Spokes;
    static readonly int Call=Shader.PropertyToID("_Call");
    readonly Transform root=new GameObject("远岸环径").transform;
    readonly Material paint=new Material(Resources.Load<Shader>("Haven"));
    readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
    readonly Transform[] dials=new Transform[Count];
    readonly Renderer[] rims=new Renderer[Count];
    readonly Vector3[] sites=new Vector3[Count];
    readonly bool[] within=new bool[Count],visited=new bool[Count];
    internal Vector3 Point(int index)=>sites[index];
    internal string Name(int index)=>Names[index%FarTrails.Spokes];
    internal bool Seen(int index)=>visited[index];
    internal void Mark(int index)=>visited[index]=true;
    readonly float[] wakeAt=new float[Count];
    internal TrailBeacons(Chart map){
        for(int i=0;i<Count;i++){
            int id=i/4,arm=i%4;
            bool cove=id==HiddenCove.Index;
            var land=cove?null:map.islands[id];
            var center=cove?HiddenCove.Center:land.P;
            float radius=cove?HiddenCove.Size:land.s;
            var offset=FarTrails.Instrument(id,radius,arm);
            var site=center+offset;
            site.y=cove?HiddenCove.Floor(site):land.Floor(site);
            sites[i]=site;wakeAt[i]=-100;
            var stone=new ForestMesh(672+i);
            var mobile=new ForestMesh(378+i);
            var shade=Color.Lerp(C(RainBell.Pigment(id)),Jade,.23f);
            var light=Color.Lerp(C(RainBell.Pigment(id)),Ivory,.47f);
            Plinth(stone,shade,arm);
            float h=arm==0?3.9f:arm==1?2.47f:arm==2?2.68f:2.87f;
            if(arm==0)Sails(stone,mobile,shade,light,h);
            if(arm==1)Moon(stone,mobile,shade,light,h);
            if(arm==2)Flower(stone,mobile,shade,light,h);
            if(arm==3)Orrery(stone,mobile,shade,light,h);
            var body=stone.Place(Names[arm],paint,site);
            body.SetParent(root,false);body.rotation=Quaternion.LookRotation(-offset,Y);
            rims[i]=body.GetComponent<Renderer>();
            dials[i]=mobile.Place("转芯",paint,Y*h+Z*(arm==0?.43f:0),false);
            dials[i].SetParent(body,false);
        }
    }
    internal string Nearby(int region,Vector3 player){
        if(region<0 || region>HiddenCove.Index)return null;
        for(int j=0;j<4;j++)if((sites[region*4+j]-player).sqrMagnitude<81)return Lines[j];
        return null;
    }
    internal void Step(float t,Vector3 player,MeadowWake wake,IslandSound sound=null){
        paint.SetFloat("_T",t);
        for(int i=0;i<Count;i++){
            var q=sites[i];
            bool near=(q-wake.Nearest(q,player,out _)).sqrMagnitude<81;
            if(near && !within[i]){
                Mark(i);
                wakeAt[i]=t;
                var voice=(i%4) switch {
                    0=>IslandSound.Fx.Axle,1=>IslandSound.Fx.String,
                    2=>IslandSound.Fx.Chimes,_=>IslandSound.Fx.Clock
                };
                sound?.Play(voice,q+Y*1.6f,.204f,19,.6f);
                block.SetVector(Call,new Vector4(q.x,1,q.z,t));
                rims[i].SetPropertyBlock(block);
            }
            within[i]=near;
            float impulse=Exp(-Max(0,t-wakeAt[i])*.84f);
            int type=i%4;
            if(type==0)dials[i].localRotation=Quaternion.Euler(0,0,t*23-360*impulse);
            else if(type==1)dials[i].localRotation=Quaternion.Euler(0,0,(3+15*impulse)*Sin(2.27f*t+i));
            else dials[i].localRotation=Quaternion.Euler(0,t*(type==2?12:21)-360*impulse,0);
        }
    }
    public void Dispose(){IslandResources.FreeMeshes(root,true);IslandResources.Free(paint);}

    static void Plinth(ForestMesh m,Color hue,int type){
        void Foot(float lo,float hi,float a,float b,Color tint)=>m.Tube(Y*lo,Y*hi,a,b,tint,12,1);
        Foot(-1.56f,.18f,1.1f,1,Slate);Foot(.18f,.29f,1.06f,1.03f,Ivory);
        Foot(.29f,.46f,.87f,.83f,Jade);Foot(.46f,.53f,.87f,.84f,Gold);
        Foot(.53f,.58f,.79f,.77f,Slate);
        if(type!=1){
            Foot(.56f,.97f,.51f,.27f,Bronze);Foot(.96f,1.07f,.33f,.33f,Gold);
            Foot(1.06f,1.36f,.28f,.192f,hue);
        }
        for(int k=0;k<12;k++){
            var d=Rad(Tau*(k+.5f)/12);
            var w=Vector3.Cross(d,Y);
            var p=d*.825f+Y*.378f;
            m.Facet(p+Y*.072f,p-w*.121f,p-Y*.072f,Gold,1);
            m.Facet(p+Y*.072f,p-Y*.072f,p+w*.121f,hue,1);
            for(int n=-1;n<=1;n++){
                var basePoint=d*(.81f+m.Range(.01f,.21f));
                m.BankLeaf(basePoint-Y*.14f,d*m.Range(.25f,.61f)+Y*m.Range(.24f,.64f)+w*n*.26f,
                    w*.086f,Color.Lerp(Jade,C(0xa3b94e),m.Range(0,1)),2,true);
            }
        }
    }
    static void Sails(ForestMesh m,ForestMesh dial,Color shade,Color light,float h){
        m.Tube(Y*1.28f,Y*(h+.24f),.192f,.124f,Wood,12,5);
        m.Tube(Y*h-Z*.4f,Y*h+Z*.48f,.148f,.168f,Gold,12,1,false);
        m.Hoop(Y*h+Z*.17f,X,Y,1.82f,.037f,Bronze,1,48);
        for(int j=0;j<8;j++){
            float a=Tau*j/8;
            var d=X*Cos(a)+Y*Sin(a);var w=Vector3.Cross(Z,d);
            dial.Tube(d*.12f,d*1.82f,.052f,.031f,Gold,7,1,false);
            for(int k=0;k<8;k++){
                Vector3 Sheet(int i,float edge){
                    float s=i/8f;
                    return d*(.43f+1.29f*s-.22f*edge)+w*edge*(.081f+.49f*s)+Z*(.12f*edge*Sin(s*PI));
                }
                Color tint=Color.Lerp(shade,light,(k+j%2)/10f);
                dial.Quad(Sheet(k,0),Sheet(k+1,0),Sheet(k+1,1),Sheet(k,1),tint,1);
                dial.Tube(Sheet(k,1),Sheet(k+1,1),.016f,.016f,Ivory,5,1,false);
            }
            dial.Oval(d*1.82f,Vector3.one*.066f,light,3);
        }
        dial.Oval(Z*.07f,new Vector3(.27f,.27f,.19f),Gold,1,14,8);
        dial.Oval(Z*.19f,Vector3.one*.124f,light,3);
    }
    static void Moon(ForestMesh m,ForestMesh mobile,Color shade,Color light,float h){
        var center=Y*h;
        for(int j=-1;j<=1;j+=2){
            var a=X*(j*.55f)+Y*.56f;
            m.Tube(a,a+Y*.89f,.19f,.131f,Bronze,9,1);
            m.Tube(a+Y*.79f,a+Y*.91f,.175f,.14f,Gold,9,1,false);
        }
        m.Hoop(center,X,Y,1.29f,.096f,Jade,1,56);
        m.Hoop(center+Z*.028f,X,Y,1.419f,.027f,Gold,1,56);
        for(int k=-4;k<=4;k++){
            float x=k*.214f,b=Sqrt(1.28f*1.28f-x*x);
            var from=X*x+Y*b;var foot=from-Y*(1.38f+.32f*Cos(k*1.43f));
            mobile.Tube(from,foot,.012f,.012f,Ivory,5,1,false);
            mobile.Tube(foot+Y*.47f,foot,.047f,.076f,k%2==0?shade:Gold,9,1,false);
            mobile.Tube(foot+Y*.05f,foot,.081f,.079f,Gold,9,1,false);
            mobile.Oval(foot-Y*.087f,Vector3.one*.057f,light,3);
        }
        for(int k=0;k<7;k++){
            var d=Quaternion.Euler(0,0,(k-3)*15)*Y;
            m.Vane(center+d*1.33f,d*(.66f-.13f*Abs(k-3)),Vector3.Cross(d,Z)*.135f,Z*.12f,shade,Ivory,1);
        }
    }
    static void Flower(ForestMesh m,ForestMesh mobile,Color shade,Color light,float h){
        m.Tube(Y*1.28f,Y*(h-.48f),.188f,.125f,Jade,12,1);
        m.Tube(Y*(h-.69f),Y*(h-.47f),.2f,.61f,Gold,14,1,false);
        for(int i=0;i<10;i++){
            var d=Rad(i*Tau/10);
            var w=Vector3.Cross(d,Y);
            m.Vane(Y*(1.22f+i%3*.12f),d*1.14f+Y*.32f,w*.31f,Y*.41f,Jade,shade,1);
            var a=Y*(h-.61f)+d*.16f;
            m.StemArc(a,a+d*1.41f-Y*.31f,a+d*1.25f+Y*.51f,.054f,.019f,Gold,7,1);
            mobile.Vane(-Y*.53f+d*.072f,d*(i%2==0?1.17f:.72f)+Y*(i%2==0?1.29f:1.72f),
                w*.44f,d*.53f,shade,light,1);
            var q=d*1.31f+Y*.15f;
            mobile.Tube(q,q-Y*.88f,.013f,.013f,Gold,5,1,false);
            mobile.Oval(q-Y*.96f,new Vector3(.061f,.156f,.061f),light,3);
        }
        mobile.Oval(Y*.28f,new Vector3(.51f,.79f,.51f),light,3,17,12);
        mobile.Oval(Y*1.25f,Vector3.one*.117f,Gold,1);
    }
    static void Orrery(ForestMesh m,ForestMesh mobile,Color shade,Color light,float h){
        m.Tube(Y*1.18f,Y*(h-1.39f),.22f,.43f,Night,12,1);
        m.Hoop(Y*h,X,Y,1.49f,.089f,Bronze,1,54);
        m.Hoop(Y*h,X,Y,1.62f,.026f,Gold,1,54);
        for(int i=0;i<24;i++){
            var d=Quaternion.Euler(0,0,i*15)*Y;
            m.Tube(Y*h+d*1.47f,Y*h+d*(i%3==0?1.81f:1.63f),.022f,.018f,Gold,5,1,false);
        }
        for(int j=0;j<3;j++){
            float r=1.32f-.326f*j;
            var a=Quaternion.Euler(12,64*j,51-43*j);
            mobile.Hoop(Vector3.zero,a*X,a*Z,r,.027f,j==1?Ivory:Gold,1,48);
            for(int k=0;k<5;k++){
                var at=a*Rad(k*Tau/5+j)*r;
                mobile.Oval(at,Vector3.one*(k==0?.129f:.047f),k==0?shade:light,k==0?1:3);
            }
        }
        mobile.Oval(Vector3.zero,Vector3.one*.386f,light,3,18,12);
    }
}
