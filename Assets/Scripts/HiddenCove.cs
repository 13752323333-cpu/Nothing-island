using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using Object=UnityEngine.Object;

// Outside the six Blender indices so the existing seeds and saves stay stable.
public sealed partial class HiddenCove : IDisposable {
    public const int Index=TideMoment.Door;
    public const string Name="藏潮岛";
    public const float Size=46*IslandRelief.Scale;
    public static readonly Vector3 Center=new Vector3(-207*IslandRelief.Scale,5,-31*IslandRelief.Scale);
    public static Vector3 Spawn=>Center+new Vector3(0,2,-18);
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    const float Tau=2*PI;
    const int Sides=144;
    readonly Transform root,close;
    readonly MeshRenderer dense,distant;
    readonly Material paint;
    readonly IslandPools.Pool lake;
    static readonly Color Slate=C(0x365465),Lichen=C(0x71905b),Jade=C(0x3f8463),
        Bark=C(0x664a40),Wood=C(0x9c6949),Brass=C(0xda9845),Gold=C(0xffdf84);
    static float Ramp(float l,float h,float v)=>SmoothStep(0,1,InverseLerp(l,h,v));
    static float Hill(float x,float z)=>Exp(-x*x-z*z);
    public static float Coast(float a)=>Size+4.8f*Sin(a)+5.1f*Cos(a*3+.77f)
        +3.1f*Sin(5*a-.91f)+1.48f*Cos(9*a)+.84f*Sin(14*a);
    public static float Floor(Vector3 p)=>Center.y+Height(p.x-Center.x,p.z-Center.z);
    public static bool Above(Vector3 p){
        var v=p-Center;
        float d=v.x*v.x+v.z*v.z;
        if(d>(Size+16)*(Size+16))return false;
        float rim=Coast(Atan2(v.z,v.x))+.12f;
        return d<=rim*rim;
    }
    public static float Height(float x,float z){
        float r=Sqrt(x*x+z*z);
        if(r<=11)return -6+6*Ramp(4,11,r);
        // Leave the south landing and the ring of keepsakes gently sloped.
        float h=Min(1.35f,(r-11)*.27f);
        float valley=18*Hill((x+26)/12,(z-23)/16)+13*Hill((x-24)/12,(z-20)/14)
            +6*Hill((x+28)/10,(z+7)/14)+5*Hill((x-33)/10,(z+4)/12);
        float folds=PerlinNoise(x*.12f+37,z*.12f+18)-.5f;
        h+=Ramp(16,29,r)*(valley+2.1f*folds+.77f*Sin(x*.34f+z*.24f));
        return h+Ramp(22,40,r)*(2.5f*Sin(.24f*z+.5f)+1.62f*Cos(x*.42f)+2.3f*Sin(Atan2(z,x)));
    }
    static Vector3 Ground(Vector3 v)=>new Vector3(v.x,Height(v.x,v.z),v.z);
    public static IslandPools.Pool NewLake()=>new IslandPools.Pool{
        isle=Index,x=Center.x,z=Center.z,level=Center.y,rx=11,rz=11,depth=6,spring=true,
        color=new Color32(35,154,126,255)
    };

    public HiddenCove(IslandPools pools):this(pools,null){}
    internal HiddenCove(IslandPools pools,BranchFlight branches){
        lake=pools.secret;
        paint=new Material(Resources.Load<Shader>("VeiledShore"));
        var body=new ForestMesh(497);
        Basin(body);
        root=body.Place(Name,paint,Center);
        void PlacePart(ForestMesh mesh,string label,bool collide){
            var t=mesh.Place(label,paint,Center,collide);
            t.SetParent(root,true);
        }
        var stone=new ForestMesh(234);
        MoonGate(stone);Bluffs(stone);
        PlacePart(stone,"缺月岩 · 崖门",true);
        var pier=new ForestMesh(128);
        Jetty(pier);
        PlacePart(pier,"避风栈桥",true);
        var grove=new ForestMesh(146);
        var fine=new ForestMesh(127);
        var far=new ForestMesh(259);
        Willows(grove,fine,far);
        PlacePart(grove,"垂柳与悬根",true);
        dense=root.Find("垂柳与悬根").GetComponent<MeshRenderer>();
        branches?.Register(dense.GetComponent<MeshCollider>(),grove.limbs);
        var canopy=far.Place("远岸柳影",paint,Center,false);
        canopy.SetParent(root,true);
        distant=canopy.GetComponent<MeshRenderer>();
        distant.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        distant.enabled=false;
        Understory(fine);
        close=fine.Place("灯草、浮叶与细柳",paint,Center,false);
        close.SetParent(root,true);
        close.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        Pond(pools);
        Physics.SyncTransforms();
    }
    void Basin(ForestMesh m){
        const int rows=70;
        var rim=new Vector3[Sides];
        var prev=new Vector3[Sides];
        var row=new Vector3[Sides];
        for(int j=1;j<=rows;j++){
            for(int i=0;i<Sides;i++){
                float a=Tau*i/Sides;
                float r=j<=16?j:Lerp(16,Coast(a),(j-16f)/(rows-16));
                row[i]=Ground(Rad(a)*r);
            }
            for(int i=0;i<Sides;i++){
                int k=(i+1)%Sides;
                var b=row[i];var c=row[k];
                float sun=.5f+.5f*Sin(b.x*.61f+Cos(b.z*.36f)*2);
                var turf=Color.Lerp(C(0x26685a),Lichen,sun*.76f);
                var tint=j<=11?C(0x287478):j<=12?C(0xb9a86f):turf;
                if(j==1)m.Facet(-Y*6,c,b,tint,0,true);
                else m.Quad(prev[i],prev[k],c,b,tint,0,true);
            }
            var swap=prev;prev=row;row=swap;
        }
        Array.Copy(prev,rim,Sides);
        // Undercuts, moss shelves and a split basalt keel below the island.
        float[] inset={.2f,.66f,.59f,1.3f,2.1f,2.45f,4.03f,4.16f,6.58f,7.43f,10.52f,15.6f,22.7f,32f,39f};
        float[] depth={.35f,1.14f,1.49f,2.4f,3.1f,4.5f,4.9f,6.7f,7.7f,9.8f,12,16,20,26,31};
        for(int j=0;j<inset.Length;j++){
            for(int i=0;i<Sides;i++){
                float a=Tau*i/Sides,f=depth[j]/31;
                float flute=Sin(11*a+.5f)+.55f*Sin(a*23)+.33f*Sin(a*37);
                float r=Coast(a)*(1-inset[j]/46)+Min(1,f*6)*(1-f)*(flute+1.3f*Cos(a*5));
                row[i]=Rad(a)*r+Y*(rim[i].y*(1-f)-depth[j]*(1+.112f*flute+.09f*Cos(3*a)));
            }
            for(int i=0;i<Sides;i++){
                int k=(i+1)%Sides;
                var tint=Color.Lerp(j<4?Lichen:Slate,C(0x172c48),j*.048f)*m.Range(.82f,1.1f);
                m.Quad(prev[i],prev[k],row[k],row[i],tint,j<3?0:1,true);
                if(j==inset.Length-1)m.Facet(row[i],row[k],-Y*37,Slate*.54f,1,true);
            }
            var swap=prev;prev=row;row=swap;
        }
    }
    void Pond(IslandPools pools){
        var water=new Mesh{name="藏潮 · 潭面"};
        var pts=new List<Vector3>();var uv=new List<Vector2>();var colors=new List<Color>();var tris=new List<int>();
        for(int k=0;k<=11;k++)for(int j=0;j<Sides;j++){
            var p=Rad(Tau*j/Sides)*k;
            pts.Add(p);colors.Add(lake.color);uv.Add(new Vector2(-Height(p.x,p.z),lake.depth));
            if(k==0)continue;
            int n=pts.Count-1,u=k*Sides+(j+1)%Sides;
            if(k>1){tris.Add(n-Sides);tris.Add(u-Sides);tris.Add(u);}
            tris.Add(n-Sides);tris.Add(u);tris.Add(n);
        }
        water.SetVertices(pts);water.SetUVs(0,uv);water.SetColors(colors);water.SetTriangles(tris,0);
        var obj=new GameObject("苇间潭"){layer=IslandMirror.WaterLayer};
        obj.transform.SetParent(root,false);
        obj.AddComponent<MeshFilter>().sharedMesh=water;
        lake.renderer=obj.AddComponent<MeshRenderer>();
        lake.renderer.sharedMaterial=pools.all[0].renderer.sharedMaterial;
        lake.renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    public void Step(float t){
        paint.SetFloat("_T",t);
        Vector3 p=Shader.GetGlobalVector("_Traveller");
        float d=(p-Center).sqrMagnitude;
        bool near=d<(close.gameObject.activeSelf?119*119:109*109);
        bool middle=d<(dense.enabled?224*224:210*210);
        if(dense.enabled!=middle){dense.enabled=middle;distant.enabled=!middle;}
        if(close.gameObject.activeSelf!=near)close.gameObject.SetActive(near);
    }
    public void Dispose(){
        void Release(Object a){
            if(!a)return;
            if(Application.isPlaying)Object.Destroy(a);else Object.DestroyImmediate(a);
        }
        if(root){
            foreach(var m in root.GetComponentsInChildren<MeshFilter>(true))Release(m.sharedMesh);
            foreach(var m in root.GetComponentsInChildren<MeshCollider>(true))Release(m.sharedMesh);
            Release(root.gameObject);
        }
        Release(paint);
    }
}
