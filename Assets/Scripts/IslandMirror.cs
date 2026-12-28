using System;
using UnityEngine;

// One half-resolution planar reflection, shared by the cherry puddle and
// flooded grove. Reflection-only layers never appear above the waterline.
public sealed class IslandMirror : IDisposable {
    public const int WaterLayer=29,BlossomLayer=28;
    // The moon pool replaces only the viewer with the delayed story echo.
    // A travelling companion keeps their own live pose in the reflection.
    const int EchoLayer=27,PlayerLayer=26,GuestLayer=25;
    readonly Camera viewer;
    readonly Meadow world;
    readonly Spirit player;
    readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
    readonly int originalMask;
    readonly Plane[] frustum=new Plane[6];
    Camera mirror;
    RenderTexture texture;
    Spirit echo;
    internal Action<Spirit> DressEcho;
    IslandPools.Pool active;
    struct Sample {
        public Vector3 p;
        public float time,heading,speed;
        public int mode;
        public bool hopping;
    }
    readonly Sample[] history=new Sample[128];
    int first,count;
    float now;
    bool insert;
    // A close insert can be inside either avatar. Keep both still visible
    // to the partner and to the simulation, only change this camera.
    public void Insert(bool close){
        if(close==insert)return;
        insert=close;
        int player=(1<<PlayerLayer)|(1<<GuestLayer);
        viewer.cullingMask=(viewer.cullingMask&~player)|(close?0:originalMask&player);
    }
    static void Assign(Transform parent,int layer){
        parent.gameObject.layer=layer;
        for(int i=0;i<parent.childCount;i++)Assign(parent.GetChild(i),layer);
    }
    public IslandMirror(Meadow m,Camera view,Spirit self,Spirit friend){
        world=m;viewer=view;player=self;originalMask=view.cullingMask;
        viewer.cullingMask=originalMask&~((1<<EchoLayer)|(1<<BlossomLayer));
        Assign(self.root,PlayerLayer);Assign(friend.root,GuestLayer);
    }
    void Pose(Vector3 p,float heading,float speed,int mode,float clock,float dt,bool hopping){
        now+=dt;
        var last=history[(first+count+127)%128];
        if(count>0&&(p-last.p).sqrMagnitude>12)count=0;
        if(count==128){first=(first+1)%128;count--;}
        var current=new Sample{p=p,heading=heading,speed=speed,mode=mode,time=now,hopping=hopping};
        history[(first+count++)%128]=current;
        float target=now-.52f;
        while(count>2&&history[(first+1)%128].time<=target){first=(first+1)%128;count--;}
        var a=history[first];var b=count>1?history[(first+1)%128]:a;
        float u=Mathf.InverseLerp(a.time,b.time,target);
        var q=Vector3.Lerp(a.p,b.p,u);
        float motion=Mathf.Lerp(a.speed,b.speed,u);
        if(echo.Male!=player.Male){
            echo.SetAppearance(player.Male);
            DisableEchoShadows();
        }
        float support=IslandContact.Surface(q);
        echo.Put(q,Mathf.LerpAngle(a.heading,b.heading,u),motion,a.mode,clock-.52f,support,
            hopping:a.hopping,onFoot:Mathf.Abs(q.y-support)<.20f);
        DressEcho?.Invoke(echo);
    }
    void DisableEchoShadows(){
        foreach(var r in echo.root.GetComponentsInChildren<Renderer>(true))
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    void SelectPool(IslandPools.Pool next){
        if(active==next)return;
        if(active!=null && active.renderer)active.renderer.SetPropertyBlock(null);
        if(echo!=null && echo.root)echo.root.gameObject.SetActive(false);
        count=0;active=next;
    }
    public void Step(int isle,Vector3 p,float heading,float speed,int mode,float clock,float dt,bool hopping=false){
        IslandPools.Pool found=null;
        if(isle==3||isle==5){
            foreach(var lake in world.pools.all){
                if(lake.mirror && lake.isle==isle && viewer.transform.position.y>lake.level+.04f &&
                   (p-lake.At(0,0)).sqrMagnitude<Mathf.Pow(lake.rx+27,2)){found=lake;break;}
            }
        }
        SelectPool(found);
        if(active==null)return;
        if(isle==5){
            if(echo==null){
                echo=new Spirit(world,false,player.Male);echo.root.name="The other spirit";
                Assign(echo.root,EchoLayer);
                DisableEchoShadows();
            }
            echo.root.gameObject.SetActive(true);
            Pose(p,heading,speed,mode,clock,dt,hopping);
        }
        // Keep the delayed pose advancing even while the pond is behind us.
        // Use this frame's camera, including close inserts and rapid turns.
        GeometryUtility.CalculateFrustumPlanes(viewer,frustum);
        if(!GeometryUtility.TestPlanesAABB(frustum,active.renderer.bounds))return;
        if(!mirror)mirror=new GameObject("Surface reflection").AddComponent<Camera>();
        int width=Mathf.Clamp(viewer.pixelWidth/2,384,1024);
        int height=Mathf.Max(192,Mathf.RoundToInt(width/Mathf.Max(.3f,viewer.aspect)));
        if(!texture || texture.width!=width || texture.height!=height){
            Release();
            texture=new RenderTexture(width,height,24,RenderTextureFormat.Default){name="Pond reflection"};
            texture.Create();
        }
        mirror.CopyFrom(viewer);mirror.enabled=false;mirror.targetTexture=texture;
        mirror.allowMSAA=false;
        mirror.cullingMask=viewer.cullingMask&~(1<<WaterLayer);
        if(isle==3)mirror.cullingMask|=1<<BlossomLayer;
        else mirror.cullingMask=(mirror.cullingMask&~(1<<PlayerLayer))|(1<<EchoLayer);
        float h=active.level;
        var reflection=Matrix4x4.identity;reflection.m11=-1;reflection.m13=2*h;
        var t=viewer.transform;
        mirror.transform.SetPositionAndRotation(reflection.MultiplyPoint(t.position),
            Quaternion.LookRotation(reflection.MultiplyVector(t.forward),reflection.MultiplyVector(t.up)));
        var view=viewer.worldToCameraMatrix*reflection;
        mirror.worldToCameraMatrix=view;
        var normal=view.MultiplyVector(Vector3.up).normalized;
        float offset=-Vector3.Dot(normal,view.MultiplyPoint(Vector3.up*(h+.012f)));
        mirror.projectionMatrix=viewer.CalculateObliqueMatrix(new Vector4(normal.x,normal.y,normal.z,offset));
        bool invert=GL.invertCulling;
        try{GL.invertCulling=!invert;mirror.Render();}
        finally{GL.invertCulling=invert;}
        block.SetTexture("_Mirror",texture);
        block.SetFloat("_Silver",isle==5?1:.88f);
        active.renderer.SetPropertyBlock(block);
    }
    void Release(){
        if(mirror)mirror.targetTexture=null;
        if(texture){texture.Release();IslandResources.Free(texture);texture=null;}
    }
    public void Dispose(){
        if(viewer)viewer.cullingMask=originalMask;
        SelectPool(null);
        if(echo!=null && echo.root)IslandResources.Free(echo.root.gameObject);
        Release();
        if(mirror)IslandResources.Free(mirror.gameObject);
    }
}
