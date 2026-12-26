using System;
using UnityEngine;
using static ForestMesh;
using Pool=IslandPools.Pool;
using Object=UnityEngine.Object;

// Each island has a stable water cell, including when two peers enter
// different springs of the same island. Only one cell is built per camera.
public sealed partial class DeepSea : IDisposable {
    public const float Surface=-160, Radius=106;
    public static readonly string[] Names={"候潮海","回声阶海","双生海沟","落英海","长灯海","镜渊","深苇海"};
    public static readonly string[] Sites={"望潮月门","沉没书库","连心拱桥","离岸神社","守望灯塔","倒影星盘","沉苇廊"};
    public static readonly string[] Caves={"藏珠洞","年轮岩廊","牵丝洞","花雨窟","暖灯洞","棱镜洞","藏叶窟"};
    static readonly int[] Haze={0x0c5266,0x164876,0x084744,0x452558,0x0a434d,0x131e50,0x063d37};
    static readonly int[] Leaf={0x28cbad,0x57b4ce,0x51cba3,0xb086dc,0x39b68e,0x447ac8,0x259f73};
    static readonly int[] Bloom={0xbffff2,0xffc663,0xff6257,0xff9dc9,0xffaa33,0xa192ff,0x6dd89a};
    static readonly int[] Glow={0xffe191,0xffeda3,0xffc098,0xffeadf,0xffe678,0x70f1ff,0xffdc7a};
    static readonly int[] Rock={0x355964,0x48617d,0x245452,0x554465,0x346263,0x263b68,0x275044};
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    const float Tau=Mathf.PI*2;
    static readonly Pool[] cells=new Pool[Names.Length];
    public static Vector3 Center(int i)=>new Vector3(300*(i-2.5f),Surface,870);
    public static int Region(Vector3 p){
        if(p.y>Surface+14 || p.y<Surface-110 || Mathf.Abs(p.z-870)>130)return -1;
        int i=Mathf.RoundToInt(p.x/300+2.5f);
        return i>=0 && i<Names.Length && Mathf.Abs(p.x-Center(i).x)<130?i:-1;
    }
    public static Pool Water(Vector3 p){
        int i=Region(p);
        if(i<0)return null;
        Vector3 q=Center(i);
        return cells[i]??(cells[i]=new Pool{isle=i,x=q.x,z=q.z,rx=Radius,rz=Radius,level=Surface,depth=88});
    }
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
        Exit=new Vector3(feet.x,lake.level-.61f,feet.z);
        Open(lake.isle);
        return Arrival(isle);
    }
    public void Open(int index){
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
            var rock=new ForestMesh(1983+isle);
            Basin(rock);Tunnel(rock);
            Add(rock,"海床与洞窟",true);
            var ruin=new ForestMesh(913+isle);
            Sanctuary(ruin);
            Add(ruin,Sites[isle],true);
            Grow();Populate();BuildStory();
            mat.SetVector("_Ruin",Ruin);mat.SetVector("_Core",Pearl);
        }
        isle=index;
        root.gameObject.SetActive(true);
        ResetStory();
        echo=-100;
        mat.SetVector("_Echo",new Vector4(0,0,0,echo));
        Physics.SyncTransforms();
    }
    public void Close(){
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
        echo=t;mat.SetVector("_Echo",new Vector4(p.x,p.y,p.z,t));
        string place=Nearby(p);
        if(place==null)return null;
        lit[isle]|=place==Sites[isle]?1:2;
        return place+"    ·    回响  "+Count+" / 2";
    }
    public void Step(float t,Vector3 p){
        if(!Active)return;
        mat.SetFloat("_T",t);mat.SetFloat("_Lit",Progress);
        mat.SetVector("_Diver",p);
        School(t,p-Origin);
        AdvanceStory(t,p);
    }
    public static Vector3 Swim(SpiritMotor motor,Vector3 move,bool up,bool down,bool fast,
        float dt,ref Vector3 drift){
        move.y=up?1:down?-1:move.y;
        float rate=fast?16:8.2f;
        drift=Vector3.MoveTowards(drift,Vector3.ClampMagnitude(move,1)*rate,dt*(fast?29:22));
        return motor.Dive(drift,dt);
    }
    static void Free(Object a){
        if(!a)return;
        if(Application.isPlaying)Object.Destroy(a);else Object.DestroyImmediate(a);
    }
    void Clear(){
        if(root){
            root.gameObject.SetActive(false);
            var used=new System.Collections.Generic.HashSet<Mesh>();
            foreach(var f in root.GetComponentsInChildren<MeshFilter>(true))used.Add(f.sharedMesh);
            foreach(var c in root.GetComponentsInChildren<MeshCollider>(true))used.Add(c.sharedMesh);
            foreach(var mesh in used)Free(mesh);
            Free(root.gameObject);
        }
        Free(whaleCall);whaleCall=null;voice=answer=null;
        Free(mat);built=-1;
    }
    public void Dispose(){Clear();isle=-1;}
}
