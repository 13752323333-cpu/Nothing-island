using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// Local space is the pool's waterline. The six original surfaces, portals
// and story locations keep their authored coordinates.
internal sealed partial class WaterGarden {
    static readonly string[] Names={"守灯叠瀑","金叶水车","榕根灯廊","垂樱石灯","红杉守夜塔","月帆舟"};
    static readonly int[] Leaves={0x66a86d,0xd5a33d,0x70a653,0xd6899b,0x819844,0x699cae};
    static readonly int[] Blooms={0xffefad,0xffdd7b,0xffae58,0xffcede,0xff9255,0xa7f4ff};
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    const float Tau=2*PI;
    static readonly Color Stone=C(0x485261),Brass=C(0xd89447),Wood=C(0x734535),Bark=C(0x5c4032);
    readonly Color leaf,flower;
    readonly Vector3 origin;
    readonly int id;
    readonly Transform detail;
    readonly MeshRenderer shell;
    readonly Material paint;
    Transform wheel,guard;
    Vector3 beacon;
    public Vector3 Center=>origin;
    public Vector3 Light=>origin+beacon;

    public WaterGarden(Meadow world,int index,MeshCollider field){
        id=index;
        var lake=world.pools.all.Find(l=>l.isle==index && !l.shallow && !l.spring);
        origin=V(lake.x,lake.level,lake.z);
        leaf=C(Leaves[id]);flower=C(Blooms[id]);
        paint=new Material(Resources.Load<Shader>("VeiledShore")){name=Names[id]};
        paint.SetVector("_ShoreOrigin",new Vector4(origin.x,origin.y,origin.z,id+1));
        paint.SetVector("_ShoreSun",IslandWeather.SunDirection(id));
        paint.SetColor("_ShoreHue",flower);
        paint.SetColor("_ShoreMist",IslandWeather.Tint(id));
        var main=new ForestMesh(876+id);
        var fine=new ForestMesh(504+id);
        switch(id){
            case 0: Falls(main,fine);break;
            case 1: Mill(main,fine);break;
            case 2: Banyan(main,fine);break;
            case 3: WeepingCherry(main,fine);break;
            case 4: Watchtower(main,fine);break;
            case 5: Moonship(main,fine);break;
        }
        paint.SetVector("_ShoreLamp",Light);
        Banks(world,field,lake,main,fine);
        var root=main.Place(Names[id],paint,origin);
        shell=root.GetComponent<MeshRenderer>();
        if(main.limbs.Count>0)world.canopy.Register(root.GetComponent<MeshCollider>(),main.limbs);
        if(wheel){wheel.SetParent(root,true);guard.SetParent(root,true);}
        detail=fine.Place(Names[id]+" · 岸花与流萤",paint,origin,false);
        detail.SetParent(root,true);
        detail.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        detail.gameObject.SetActive(false);
    }

    public void Step(Vector3 feet,Vector3 eye,float time){
        float d=Min((feet-origin).sqrMagnitude,(eye-origin).sqrMagnitude);
        bool show=d<(detail.gameObject.activeSelf?89*89:79*79);
        if(detail.gameObject.activeSelf!=show)detail.gameObject.SetActive(show);
        if(wheel)wheel.localRotation=Quaternion.AngleAxis(-time*5,Z);
        paint.SetFloat("_T",time);
    }
#if UNITY_EDITOR
    public void Validate(){
        int triangles=(int)(shell.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)+
            detail.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0))/3;
        if(wheel)triangles+=(int)wheel.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3;
        var collider=shell.GetComponent<MeshCollider>();
        if(!collider || !shell.bounds.Contains(Light) || triangles<1500 || triangles>95000)
            throw new System.Exception("Check waterside geometry "+Names[id]+" "+triangles);
        Debug.Log(Names[id]+" · "+triangles+" triangles");
    }
#endif

    // Lathed silk lamps, with caps, ribs, a finial and a separate tassel.
    void Lantern(ForestMesh m,Vector3 top,float hang,float r,bool key=false){
        var center=top-Y*(hang+r*1.5f);
        if(key)beacon=center;
        m.Tube(top,center+Y*r,.029f,.024f,Brass,5,6,false);
        var axis=new[]{center+Y*(1.22f*r),center+Y*(.86f*r),center,center-Y*(.86f*r),center-Y*(1.22f*r)};
        m.Sweep(axis,new[]{.51f*r,.85f*r,r,.85f*r,.51f*r},flower,12,4,false,0);
        for(int j=-1;j<=1;j+=2){
            var p=center+Y*(j*1.17f*r);
            m.Tube(p,p+Y*(j*r*.27f),r*.76f,r*.49f,Brass,12,6,false);
        }
        for(int j=0;j<6;j++){
            var offset=Rad(j*Tau/6)*r;
            m.Sweep(new[]{axis[0]+offset*.57f,axis[1]+offset*.91f,center+offset*1.024f,
                axis[3]+offset*.91f,axis[4]+offset*.57f},new[]{.019f,.019f,.019f,.019f,.019f},Wood,4,5);
        }
        m.Tube(center-Y*1.4f*r,center-Y*2.25f*r,r*.05f,r*.16f,C(0xad4934),7,5,false);
    }
    static void Cord(ForestMesh m,Vector3 a,Vector3 b,float sag,float r,Color tint){
        var path=new Vector3[13];var widths=new float[13];
        for(int i=0;i<13;i++){
            float t=i/12f;
            path[i]=Vector3.Lerp(a,b,t)-Y*(4*sag*t*(1-t));widths[i]=r;
        }
        m.Sweep(path,widths,tint,5,5);
    }
    static void Leaf(ForestMesh m,Vector3 p,Vector3 length,Vector3 side,Color color,int type=3){
        var mid=p+length*.46f;
        var ridge=mid+Y*(side.magnitude*.43f);
        m.Quad(p,mid+side,p+length,ridge,color,type);
        m.Quad(p,ridge,p+length,mid-side,color*.76f,type);
    }
    static void Drop(ForestMesh m,Vector3 p,float length,Color color,float width=.14f){
        var bend=Rad(p.x+p.z)*.21f;
        var b=p-Y*(.55f*length)+bend;
        var end=p-Y*length-bend*.36f;
        m.Sweep(new[]{p,b,end},new[]{.034f,.023f,.01f},color*.6f,4,3);
        int count=Clamp((int)(length*5),6,34);
        for(int j=0;j<count;j++){
            float t=j/(float)count;
            var q=t<.55f?Vector3.Lerp(p,b,t/.55f):Vector3.Lerp(b,end,(t-.55f)/.45f);
            var dir=Rad(j*2.41f+q.x);
            float w=width*(1-.48f*t);
            Leaf(m,q,(dir*1.49f-Y*2.1f)*w,Vector3.Cross(dir,Y)*w*.59f,color*m.Range(.71f,1.19f));
        }
    }
}
