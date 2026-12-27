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
                day.AtHome(Habits,guest,terrace.TransformPoint(resting[i]),i<3?.86f:1.12f,DewLedger.Animals[i]);
                continue;
            }
            float wave=Sin(t*1.83f+i);
            guest.localPosition=resting[i]+Y*(i>=3?.19f*wave:.032f*Abs(wave));
            guest.localRotation=Quaternion.Euler(0,180+22*wave+i*9,0);
        }
    }
    readonly int[] types=new int[DewLedger.Plots];
    int flowers=-1;
    readonly Vector3[] plots=new Vector3[DewLedger.Plots];
    readonly Vector3[] resting=new Vector3[Perches.Length];
    public Vector3 Plot(int i)=>plots[i];
    public Vector3 Landing {get;private set;}
    // Use the existing clearing on the north-east side of Mist Fir. Its
    // terrain owns all ground contacts, including those under the furniture.
    public Vector3 OnGrass(Vector3 offset){
        var point=Home+V(offset.x,0,offset.z);
        float height=IslandContact.Surface(point,1.15f);
        if(Abs(height-Home.y)<1)offset.y+=height-Home.y;
        return offset;
    }
    public void BuildHome(DewLedger data){
        Physics.SyncTransforms();
        Home=V(51,2,48);
        Home+=OnGrass(Vector3.zero);
        Landing=Home+OnGrass(-Z*3.58f);
        terrace=new GameObject("雾杉 · 林间花园").transform;
        terrace.SetParent(root,false);
        terrace.position=Home;
        for(int i=0;i<plots.Length;i++)
            plots[i]=OnGrass(V((i%2==0?-1:1)*(i>=6?2.2f:4.93f),0,i>=6?4.58f:i/2*3.35f-3.71f));
        for(int i=0;i<resting.Length;i++)resting[i]=OnGrass(Perches[i]);
        highlight=Make("金线 · 布置",terrace,m=>{
            m.Hoop(Vector3.zero,X,Z,1.35f,.038f,Gold,3,48);
            for(int i=0;i<4;i++)m.Oval(Rad(i*PI/2)*1.35f,Vector3.one*.093f,Mint,3);
        });
        Layout(data);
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
}
