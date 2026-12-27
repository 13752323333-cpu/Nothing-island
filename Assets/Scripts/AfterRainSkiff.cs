using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// The lagoon is small enough to turn across it in one stroke. Leave room
// for the gunwales, lamp and both blades during a full turn at the rim.
internal sealed class DewSkiff {
    public const float Reach=3.80f, Seat=.21f, Crossing=3.63f;
    public readonly Transform hull;
    readonly Transform lantern;
    Transform berth;
    readonly Transform[] blades=new Transform[2];
    readonly bool[] wet=new bool[2];
    public Vector3? Splash {get;private set;}
    float phase,stroke;
    Vector3 last;
    bool active;
    public DewSkiff(DewCraft craft){
        hull=craft.Boat();
        lantern=craft.BoatLight(hull);
        for(int i=0;i<2;i++)blades[i]=craft.Oar(hull,i*2-1);
    }
    public void Hide(){
        Splash=null;
        CastOff();
        if(hull.gameObject.activeSelf)hull.gameObject.SetActive(false);
        active=wet[0]=wet[1]=false;
        stroke=phase=0;
    }
    public void CastOff(){
        if(berth && berth.gameObject.activeSelf)berth.gameObject.SetActive(false);
    }
    // The dock stays fixed while the painted hull rocks a few centimetres.
    // Never enable a returned boat around a swimmer still in its berth.
    public static bool InsideBerth(Vector3 offset){
        if(offset.y>1.78f || offset.y< -2.37f)return false;
        return Abs(offset.x)<1.37f && Abs(offset.z)<2.47f;
    }
    public bool Moor(Vector3 dock,Vector3 feet,Vector3? other){
        if(berth && berth.gameObject.activeSelf)return true;
        if(InsideBerth(feet-dock) || other.HasValue && InsideBerth(other.Value-dock))return false;
        if(!berth){
            berth=new GameObject("榕渡 · 泊船").transform;
            berth.SetParent(hull.parent,false);
            berth.position=dock;
            berth.gameObject.layer=IslandContact.MovingLayer;
            WaterBody.Box(berth,new Vector3(0,.145f,0),new Vector3(1.45f,.76f,1.68f));
            for(int s=-1;s<=1;s+=2){
                WaterBody.Box(berth,new Vector3(0,.256f,1.09f*s),new Vector3(1.05f,.75f,.61f));
                WaterBody.Box(berth,new Vector3(0,.437f,1.58f*s),new Vector3(.54f,.747f,.52f));
            }
            WaterBody.Pill(berth,new Vector3(.265f,.985f,1.31f),.109f,1.21f);
            WaterBody.Ball(berth,new Vector3(.265f,1.48f,1.31f),.17f);
        }else berth.gameObject.SetActive(true);
        return true;
    }
    public static Vector3 Slide(Vector3 offset,Vector3 move,ref Vector3 drift,float dt){
        drift=Vector3.MoveTowards(drift,move*TravelPace.Row,dt*6.5f);
        offset+=drift*dt;
        offset.y=0;
        if(offset.sqrMagnitude>Reach*Reach){
            var outwards=offset.normalized;
            drift-=outwards*Max(0,Vector3.Dot(drift,outwards));
            offset=outwards*Reach;
        }
        return offset;
    }
    public static float Bob(float t)=>.028f*Sin(t*2);
    public static float Roll(float t)=>1.65f*Sin(1.4f*t);
    public static bool Aboard(BreezeRoom.Pose pose,Vector3 spring){
        // Sitting at this height in the middle of the deep pool is specific
        // to the skiff. Older peers use the same pose and packet format.
        if(pose.mode!=2 || Abs(pose.y-spring.y-Seat)>.012f)return false;
        var gap=new Vector2(pose.x-spring.x,pose.z-spring.z);
        return gap.sqrMagnitude<=(Reach+.02f)*(Reach+.02f);
    }
    public void Place(Vector3 at,float heading,float t,float dt,bool lit,MeadowWake wake){
        Splash=null;
        if(!active)hull.gameObject.SetActive(true);
        if(lantern.gameObject.activeSelf!=lit)lantern.gameObject.SetActive(lit);
        float distance=active?Vector3.Distance(last,at):0;
        if(distance>.8f)distance=0;
        last=at;active=true;
        hull.SetPositionAndRotation(at+Vector3.up*Bob(t),Quaternion.Euler(0,heading,Roll(t)));
        float target=dt>0?Clamp01(distance/dt*.53f):0;
        stroke=MoveTowards(stroke,target,dt*4.8f);
        phase=Repeat(phase+distance*PI/2.85f,2*PI);
        for(int i=0;i<2;i++){
            var blade=blades[i];
            float side=2*i-1;
            float turn=phase+i*PI;
            float sweep=Lerp(61,29*Sin(turn),stroke);
            float dip=Lerp(6,24+18*Cos(turn),stroke);
            blade.localRotation=Quaternion.Euler(0,side*sweep,0)*Quaternion.AngleAxis(-side*dip,Vector3.forward);
            var end=blade.TransformPoint(Vector3.right*(side*.9f));
            bool touching=end.y<at.y;
            if(touching && !wet[i] && distance>.0001f){
                Splash=end;
                wake?.Ripple(end,t,.86f);
            }
            wet[i]=touching;
        }
    }
}

public sealed partial class IslandGame {
    DewSkiff skiff,guestSkiff;
    Vector3 SkiffDock=>Spring(2)-Vector3.forward*DewSkiff.Crossing;
    Vector3 SkiffFinish=>Spring(2)+Vector3.forward*DewSkiff.Crossing;
    bool NearSkiff=>!deep.Active && current==2 && (p-SkiffDock).sqrMagnitude<16;
    void StepSkiffs(bool scene,float dt){
        bool here=scene && !deep.Active && !aloft && current==2;
        bool local=here && craft.terrace && dew.story[2]>=1;
        bool guest=here && room.Paired && DewSkiff.Aboard(room.Friend,Spring(2));
        if(lamp)lamp.gameObject.SetActive(local && dew.story[2]==3);
        var foot=Vector3.zero;
        if(local){
            foot=sailing?p-Vector3.up*DewSkiff.Seat:SkiffDock;
            skiff??=new DewSkiff(craft);
            if(!sailing)local=skiff.Moor(foot,p,room.Paired?(Vector3?)other:null);
            if(local)skiff.Place(foot,sailing?skiffAngle:0,clock,dt,dew.story[2]>=3,meadow.wake);
            else skiff.Hide();
            lamp.position=SkiffFinish+Vector3.up*.91f;
        }else skiff?.Hide();
        var near=other-Vector3.up*DewSkiff.Seat;
        if(guest && (!local || (foot-near).sqrMagnitude>1.15f)){
            guestSkiff??=new DewSkiff(craft);
            guestSkiff.Place(near,otherFace,clock,dt,true,meadow.wake);
        }else guestSkiff?.Hide();
    }
    void BoardSkiff(){
        skiff?.CastOff();
        sailing=true;rest=true;grounded=swimming=false;
        skiffAngle=yaw=face=up=travelSpeed=0;velocity=Vector3.zero;
        pitch=16;p=motor.Reset(SkiffDock+Vector3.up*DewSkiff.Seat,false);
        Say("WASD 划船    ·    V 下船");
    }
    void LeaveSkiff(){
        leftSkiff=true;
        sailing=rest=false;up=travelSpeed=0;velocity=Vector3.zero;
        Vector3 dock=SkiffDock;
        var at=p+Vector3.up*.24f;
        if(DewSkiff.InsideBerth(at-dock)){
            float side=p.x<dock.x?-1:1;
            for(int i=0;i<2;i++){
                var exit=at;
                exit.x=dock.x+side*(i==0?1.48f:-1.48f);
                if(Physics.CheckCapsule(exit+Vector3.up*.51f,exit+Vector3.up*1.43f,.54f,
                    IslandContact.Obstacles,QueryTriggerInteraction.Ignore))continue;
                at=exit;
                break;
            }
        }
        p=motor.Reset(at,false);
    }
    void MoveSkiff(float dt){
        if(Input.GetKeyDown(KeyCode.V) || Input.GetKeyDown(KeyCode.Space)){LeaveSkiff();return;}
        if(Input.GetMouseButton(1)||Input.GetMouseButton(0))yaw+=Input.GetAxisRaw("Mouse X")*3.1f*mouseSensitivity;
        var move=Quaternion.Euler(0,yaw,0)*Vector3.ClampMagnitude(new Vector3(Axis(KeyCode.D,KeyCode.A),0,Axis(KeyCode.W,KeyCode.S)),1);
        if(move.sqrMagnitude>.01f)face=skiffAngle=LerpAngle(skiffAngle,Atan2(move.x,move.z)*Rad2Deg,1-Exp(-dt*6));
        var center=Spring(2)+Vector3.up*DewSkiff.Seat;
        p=motor.Reset(center+DewSkiff.Slide(p-center,move,ref velocity,dt),false);
    }
}

internal sealed partial class DewCraft {
    static readonly Vector3 Mast=V(.265f,0,1.31f);
    public Transform Boat()=>Make("榕渡 · 叶舟",root,m=>{
        const int half=12;
        // Matching stations on the skin, planks and keel. Cap both stems
        // above and below the waterline, including the view from a dive.
        Vector3 At(int n,int side,int line){
            float k=n/(float)half;
            float curve=k*k;
            float width=.711f-.598f*curve;
            float y=.118f+.322f*curve;
            float z=1.813f*k;
            return line switch {
                0=>V(0,y-.38f,z*.95f),
                1=>V(side*width*.73f,y-.245f,z*.972f),
                2=>V(side*width,y,z),
                3=>V(side*(width+.034f),y+.32f,z*1.014f),
                _=>V(side*(width+.039f),y+.352f,z*1.014f)
            };
        }
        var teal=C(0x217a75);
        var brass=C(0xffcf79);
        for(int n=-half;n<half;n++){
            m.Quad(At(n,1,2),At(n,-1,2),At(n+1,-1,2),At(n+1,1,2),n%2==0?Beam:Oak,1);
            for(int s=-1;s<=1;s+=2){
                int a=s>0?n:n+1,b=s>0?n+1:n;
                for(int j=0;j<3;j++){
                    var paint=j==0?Bark:j==1?Oak:teal;
                    m.Quad(At(a,s,j+1),At(b,s,j+1),At(b,s,j),At(a,s,j),paint,1);
                }
                m.Tube(At(n,s,4),At(n+1,s,4),.044f,.044f,Beam,9,1);
                for(int edge=0;edge<2;edge++){
                    var trim=Y*(edge==0?.246f:.069f);
                    m.Tube(At(n,s,3)-trim,At(n+1,s,3)-trim,.014f,.014f,brass,6,1);
                }
                if(n%3==0){
                    var p=At(n,s,3)-Y*.154f;
                    m.Oval(p,V(.025f,.036f,.045f),brass,1,6,4);
                    if(Abs(n)==6 || n==0){
                        for(int k=-1;k<=1;k+=2){
                            var end=p+Z*(k*.18f)+Y*.04f;
                            end.x=Lerp(At(n,s,3).x,At(n+k,s,3).x,.87f);
                            m.Tube(p,end,.018f,.045f,Mint,6,1);
                            m.Tube(end,2*end-p-Y*.063f-X*(s*.018f),.045f,.003f,Mint,6,1);
                        }
                    }
                }
            }
        }
        for(int sign=-1;sign<=1;sign+=2){
            int end=sign*half;
            Vector3 L(int i)=>At(end,-sign,i);
            Vector3 R(int i)=>At(end,sign,i);
            for(int j=1;j<=2;j++)m.Quad(L(j),R(j),R(j+1),L(j+1),j==1?Oak:teal,1);
            m.Facet(L(1),At(end,0,0),R(1),Bark,1);
            m.Tube(L(4),R(4),.046f,.046f,Beam,9,1);
            var bow=At(end,0,4);
            m.Tube(At(end,0,0),bow,.055f,.061f,Bark,9,1);
            m.Tube(bow,bow+Y*.089f,.09f,.064f,brass,10,1);
            m.Oval(bow+Y*.122f,Vector3.one*.059f,teal,1,10);
            var lockAt=V(sign*.753f,.47f,.08f);
            m.Tube(lockAt-Y*.12f,lockAt+Y*.067f,.07f,.053f,Bark,8,1);
            m.Hoop(lockAt+Y*.019f,Y,Z,.056f,.016f,brass,1,10);
        }
        m.Box(Y*.18f,V(1.26f,.126f,.392f),Bark,1);
        m.Box(Y*.249f,V(1.4f,.066f,.432f),Tile,1);
        m.Box(Y*.279f,V(1.29f,.011f,.356f),teal,1);
        m.Tube(Mast+Y*.22f,Mast+Y*1.44f,.049f,.025f,Bark,9,1);
        for(int i=0;i<4;i++){
            var q=Mast+Y*(.345f+i*.051f);
            m.Tube(q,q+Y*.049f,.062f,.061f,i==3?Gold:Tile,9,1);
        }
        var light=Mast+Y*1.48f;
        m.Oval(light,V(.134f,.154f,.134f),Tile,1,12,7);
        for(int j=0;j<6;j++){
            var radial=Quaternion.Euler(0,60*j,0)*X;
            Vector3 Rib(int k)=>light+Y*(.171f*Sin(k*.207f))+radial*(.155f*Cos(k*.207f));
            for(int k=-5;k<5;k++)m.Tube(Rib(k),Rib(k+1),.0064f,.0064f,brass,6,1);
        }
        var top=light+Y*.148f;
        m.Tube(top,top+Y*.063f,.131f,.041f,Tile,12,1);
        m.Hoop(top+Y*.095f,X,Y,.043f,.012f,brass,1,12);
    });
    internal Transform BoatLight(Transform hull)=>Make("榕渡 · 归灯",hull,m=>{
        Lantern(m,Vector3.zero,.163f);
    },Mast+Y*1.48f);
    internal Transform Oar(Transform hull,int side)=>Make(side<0?"榕渡 · 左叶桨":"榕渡 · 右叶桨",hull,m=>{
        Vector3 u=X*side;
        m.Tube(-u*.205f,u*.766f,.033f,.023f,Beam,9,1);
        m.Tube(-u*.212f,-u*.05f,.041f,.039f,Bark,9,1);
        m.Tube(u*.493f,u*.565f,.035f,.041f,Gold,9,1);
        m.Oval(u*.818f,V(.282f,.044f,.112f),Tile,1,15,8);
        m.Tube(u*.57f+Y*.031f,u*1.06f+Y*.031f,.019f,.009f,Gold,7,1);
        for(int i=0;i<3;i++)for(int s=-1;s<=1;s+=2){
            var vein=u*(.63f+i*.112f)+Y*.04f;
            m.Tube(vein,vein+u*.091f+Z*(.082f*s)-Y*.013f,.011f,.006f,Mint,6,1);
        }
    },V(side*.753f,.489f,.08f));
}
