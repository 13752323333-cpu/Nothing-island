using System;
using UnityEngine;
using static ForestMesh;
using Pool=IslandPools.Pool;

// Each island has a stable water cell, including when two peers enter
// different springs of the same island. Only one cell is built per camera.
public sealed partial class DeepSea : IDisposable {
    public const float Surface=-160, Radius=106;
    public static readonly string[] Themes={"害怕","遗憾","思念","释怀","期待","孤独","秘密"};
    internal bool Swift {get;private set;}
    internal void ClearSight(bool enabled){
        Swift=enabled;
        mat.SetFloat("_ClearSight",enabled?1:0);
    }
    internal Material WaterMaterial=>mat;
    public static readonly string[] Names={"候潮海","回声阶海","双生海沟","落英海","长灯海","镜渊","深苇海"};
    public static readonly string[] Sites={"望潮月门","沉没书库","连心拱桥","离岸神社","守望灯塔","倒影星盘","沉苇廊"};
    public static readonly string[] Caves={"藏珠洞","年轮岩廊","牵丝洞","花雨窟","暖灯洞","棱镜洞","藏叶窟"};
    static readonly int[] Haze={0x184064,0x547675,0x234c5a,0x625985,0x257b83,0x132756,0x0e5346};
    static readonly int[] Leaf={0x679470,0x9b9c4a,0x54856c,0x91727e,0x819342,0x57868a,0x259f73};
    static readonly int[] Bloom={0xa6d8fd,0xf9ac46,0xfa694e,0xfb90b5,0xef9e39,0x869afa,0x7bdd88};
    static readonly int[] Glow={0x98dbff,0xffca75,0xff8f6a,0xffcced,0xffed93,0x84bcff,0xafff86};
    static readonly int[] Rock={0x706e60,0x877966,0x565d50,0x897672,0x756451,0x555962,0x646956};
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    const float Tau=Mathf.PI*2;
    public static Vector3 Center(int i)=>new Vector3(300*(i-2.5f),Surface,870);
    public static int Region(Vector3 p){
        if(p.y>Surface+14 || p.y<Surface-110 || Mathf.Abs(p.z-870)>130)return -1;
        int i=Mathf.RoundToInt(p.x/300+2.5f);
        return i>=0 && i<Names.Length && Mathf.Abs(p.x-Center(i).x)<130?i:-1;
    }
    // Allow for both the root mesh and the swimmer's half-metre radius.
    // The centre of this basin is underneath the bridge.
    internal static Vector3 Inlet(Pool lake)=>lake.spring && lake.isle==0?
        lake.At(-Mathf.PI*.5f,.53f):lake.At(0,0);
    public static bool CanDive(Pool pool,Vector3 p)=>pool!=null&&!pool.shallow && pool.level-p.y>2.05f;
    public static Vector3 Arrival(int i)=>Center(i)+new Vector3(0,-9,-45);
    public bool Active=>isle>=0;
    public int Isle=>isle;
    public Vector3 Origin=>Center(isle);
    public Vector3 Exit {get;private set;}
    public Vector3 Ruin=>Origin+altar;
    public Vector3 Passage(float t)=>Origin+Route(t)+Y*4;
    public Vector3 Pearl=>Passage(.54f);
    public int Progress=>lit[isle];
    public int Count=>((Progress&1)!=0?1:0)+((Progress&2)!=0?1:0);
    public static float Depth(Vector3 p)=>Surface-p.y;
    int isle=-1,built=-1;
    readonly int[] lit=new int[Names.Length];
    readonly bool saveProgress;
    public DeepSea(bool saveProgress=true){this.saveProgress=saveProgress;}
    Transform root;
    Material mat;
    Color mist,stone,green,bud,light;
    Vector3 altar;
    float echo=-100;
    public Vector3 Enter(Pool lake,Vector3 feet){
        bool beneath=lake.spring && Place.Deck(feet.x,feet.z)>lake.level;
        Exit=new Vector3(feet.x,lake.level-(beneath?.96f:.61f),feet.z);
        Open(lake.isle);
        return Arrival(isle);
    }
    public void Open(int index){
        ClearChart();
        if(index!=built){
            Clear();
            built=isle=index;
            mist=C(Haze[isle]);stone=C(Rock[isle]);green=C(Leaf[isle]);
            bud=C(Bloom[isle]);light=C(Glow[isle]);
            mat=new Material(Resources.Load<Shader>("Undersea"));
            mat.SetColor("_Mist",mist);mat.SetColor("_Lamp",light);mat.SetColor("_Petal",bud);
            mat.SetVector("_Origin",Origin);
            root=new GameObject(Names[isle]).transform;
            root.position=Origin;
            altar=new Vector3(0,Ground(0,-5),-5);
            blades.Clear();
            var rock=new ForestMesh(1983+isle).TrackHulls().InCurrent(blades);
            guideLights.Clear();
            Array.Clear(fires,0,fires.Length);
            Basin(rock);Tunnel(rock);
            var ruin=new ForestMesh(913+isle).TrackHulls().InCurrent(blades);
            Sanctuary(ruin,rock);
            Harbors(ruin,rock);
            LandingSite(ruin,rock);
            SeaGardens(ruin,rock);
            Grow(rock);
            rock.LightPools(guideLights);
            ruin.LightPools(guideLights);
            rock.SolidSkin(0,ForestMesh.Skin.Seabed);
            ruin.SolidSkin(0,ForestMesh.Skin.Seabed);
            Add(rock,"海床与洞窟",true);
            Add(ruin,Sites[isle],true);
            Populate();
            var fittings=BuildStory();
            BindMotion();
            BakeLight(rock,ruin,fittings);
            TraceSand(rock,ruin,fittings);
            SpawnNeighbors();
            mat.SetVector("_Ruin",Ruin);mat.SetVector("_Core",Pearl);
        }
        isle=index;
        root.gameObject.SetActive(true);
        BindWaterLight();
        ResetStory();
        echo=-100;answering=-1;
        Array.Clear(routes,0,routes.Length);
        Array.Clear(berths,0,berths.Length);
        VisitNeighbors(0,Arrival(isle)-Origin);
        mat.SetVector("_Echo",new Vector4(0,0,0,echo));
        Physics.SyncTransforms();
    }
    public void Close(){
        ClearChart();
        UnbindWaterLight();
        if(root)root.gameObject.SetActive(false);
        isle=-1;
    }
    Transform Add(ForestMesh m,string label,bool collide=false){
        var a=m.Place(label,mat,Origin,collide);a.SetParent(root,true);
        var renderer=a.GetComponent<MeshRenderer>();
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return a;
    }
    public string Nearby(Vector3 p){
        if((p-Pearl).sqrMagnitude<72)return Caves[isle];
        if((p-Ruin-Y*4).sqrMagnitude<134)return Sites[isle];
        return null;
    }
    public string Call(Vector3 p,float t){
        CallPoint=p;echo=t;mat.SetVector("_Echo",new Vector4(p.x,p.y,p.z,t));
        answering=DockAt(p);
        if(answering>=0)return DockName(answering)+"    ·    "+Neighbors[isle];
        string place=Nearby(p);
        if(place==null)return GardenReply(p);
        lit[isle]|=place==Sites[isle]?1:2;
        return place+"    ·    回响  "+Count+" / 2";
    }
    public void Step(float t,Vector3 p,Vector3? guest=null){
        if(!Active)return;
        PlaceSwimmers(p,guest);
        mat.SetFloat("_T",t);mat.SetFloat("_Lit",Progress);
        School(t,p-Origin);
        VisitNeighbors(t,p-Origin);
        AdvanceStory(t,p);
        // Both the collision-aware camera and the next movement tick use
        // the same poses. The project's automatic transform sync is off.
        Physics.SyncTransforms();
    }
    public static Vector3 Swim(SpiritMotor motor,Vector3 move,bool up,bool down,bool fast,
        float dt,ref Vector3 drift,DeepSea water=null){
        move.y=up?1:down?-1:move.y;
        float drag=water!=null && water.Active?water.Resistance(motor.Feet):0;
        float rate=(fast?TravelPace.DiveQuick:TravelPace.Dive)*(1-.29f*drag);
        if(water!=null && water.Swift)rate*=fast?1.52f:1.26f;
        if(drag>0)drift*=Mathf.Exp(-1.11f*drag*dt);
        drift=Vector3.MoveTowards(drift,Vector3.ClampMagnitude(move,1)*rate,dt*(fast?29:22));
        return motor.Dive(ref drift,dt);
    }
    void Clear(){
        UnbindWaterLight();
        ferryLights.Clear();
        IslandResources.FreeMeshes(root,true);
        IslandResources.Free(glass);glass=null;
        IslandResources.Free(veil);veil=null;
        IslandResources.FreeRuntimeFont(letterInk);letterInk=null;
        IslandResources.Free(whaleCall);whaleCall=null;voice=answer=null;
        IslandResources.Free(sediment);sediment=null;
        IslandResources.Free(lightMap);IslandResources.Free(mat);built=-1;
    }
    public void Dispose(){Clear();isle=-1;}
}
