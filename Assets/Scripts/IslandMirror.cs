using System;
using UnityEngine;

// One oblique view for the most visible nearby water plane. Co-planar
// creek and lake share a capture, with story-only layers kept independent.
public sealed class IslandMirror : IDisposable {
    public const int WaterLayer=29,BlossomLayer=28;
    // The moon pool replaces only the viewer with the delayed story echo.
    // A travelling companion keeps their own live pose in the reflection.
    const int EchoLayer=27,PlayerLayer=26,GuestLayer=25;
    readonly Camera viewer;
    readonly IslandOptics optics;
    internal IslandOptics.Effects Features {set=>optics.Features=value;}
    bool portraits=true;
    Vector3? speaker;
    public void Compose(bool allowPortrait,Vector3? talkingTo=null){
        portraits=allowPortrait;speaker=talkingTo;
    }
    readonly Meadow world;
    readonly Spirit player;
    readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
    readonly int originalMask;
    readonly Plane[] frustum=new Plane[6];
    Camera mirror;
    RenderTexture texture;
    Spirit echo;
    internal Action<Spirit> DressEcho;
    IslandPools.Pool active,confluence;
    readonly float[] limits=new float[32];
    static readonly int PondID=Shader.PropertyToID("_PondStrength");
    static readonly int ViewID=Shader.PropertyToID("_PondView");
    static readonly int WindowID=Shader.PropertyToID("_PondWindow");
    readonly Vector3[] bank=new Vector3[16],clip=new Vector3[16];
    Matrix4x4 captured;
    Vector4 window;
    float age,field,aspect;
    Vector3 position;
    Quaternion rotation;
    int mask;
    IslandOptics.Effects previous;
#if UNITY_EDITOR
    public int Exposures {get;private set;}
    public bool Continuous {get;set;}
    public IslandPools.Pool Focus=>active;
#endif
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
        optics=viewer.gameObject.AddComponent<IslandOptics>();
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
    // Preserve other per-renderer overrides, including future pond colours.
    void Bind(IslandPools.Pool pond,float gain,bool clear=false){
        if(pond==null || !pond.renderer)return;
        pond.renderer.GetPropertyBlock(block);
        if(clear)block.SetTexture("_Mirror",Texture2D.blackTexture);
        else block.SetTexture("_Mirror",texture);
        block.SetFloat("_Silver",clear||!pond.mirror?0:pond.isle==5?1:.88f);
        block.SetFloat(PondID,clear||pond.mirror?0:gain);
        if(!clear && !pond.mirror){
            block.SetMatrix(ViewID,captured);
            block.SetVector(WindowID,window);
        }
        pond.renderer.SetPropertyBlock(block);
    }
    void SelectPool(IslandPools.Pool next){
        if(active==next)return;
        Bind(active,0,true);Bind(confluence,0,true);
        age=1;active=next;confluence=null;
        if(next==null||next.mirror)return;
        foreach(var adjacent in world.pools.all){
            if(adjacent!=next && adjacent.isle==next.isle && !adjacent.mirror &&
               Mathf.Abs(adjacent.level-next.level)<.001f){
                confluence=adjacent;break;
            }
        }
    }
    bool InView(IslandPools.Pool pond,Vector3 eye){
        if(!pond.renderer || !pond.renderer.enabled || !pond.renderer.gameObject.activeInHierarchy ||
           eye.y<=pond.level+.045f)return false;
        return GeometryUtility.TestPlanesAABB(frustum,pond.renderer.bounds);
    }
    // Clip the horizontal footprint against the camera frustum before
    // projection. A pond under the camera may have all four corners offscreen.
    Rect Footprint(Bounds b){
        var lo=b.min;var hi=b.max;
        bank[0]=lo;bank[1]=new Vector3(lo.x,lo.y,hi.z);
        bank[2]=hi;bank[3]=new Vector3(hi.x,lo.y,lo.z);
        int count=4;
        var input=bank;var output=clip;
        foreach(var plane in frustum){
            if(count==0)return default;
            int after=0;
            var a=input[count-1];
            float da=plane.GetDistanceToPoint(a);
            for(int k=0;k<count;k++){
                var v=input[k];
                float d=plane.GetDistanceToPoint(v);
                if((da<0)!=(d<0))output[after++]=Vector3.LerpUnclamped(a,v,da/(da-d));
                if(d>=0)output[after++]=v;
                a=v;da=d;
            }
            count=after;
            var swap=input;input=output;output=swap;
        }
        if(count<3)return default;
        float x=1,y=1,right=0,top=0;
        for(int k=0;k<count;k++){
            var point=viewer.WorldToViewportPoint(input[k]);
            x=Mathf.Min(x,point.x);y=Mathf.Min(y,point.y);
            right=Mathf.Max(right,point.x);top=Mathf.Max(top,point.y);
        }
        return Rect.MinMaxRect(x,y,right,top);
    }
    IslandPools.Pool Nearby(Vector3 eye,int quality,out float gain){
        gain=0;
        if(quality<2 || !optics.Has(IslandOptics.Effects.Ponds) || viewer.orthographic ||
           (viewer.cullingMask&(1<<WaterLayer))==0 || Shader.GetGlobalFloat("_WaterView")>.05f)return null;
        float reach=quality>=4?38:25,best=0;
        IslandPools.Pool choice=null;
        var pools=world.pools.all;
        for(int i=0;i<=pools.Count;i++){
            var lake=i==pools.Count?world.pools.secret:pools[i];
            if(lake.mirror || !lake.renderer || (eye-lake.At(0,0)).sqrMagnitude>8100 || !InView(lake,eye))continue;
            var bounds=lake.renderer.bounds;
            float near=Mathf.Sqrt(bounds.SqrDistance(eye));
            if(near>=reach)continue;
            Vector3 ray=bounds.center-eye;
            float facing=Mathf.Clamp01(Vector3.Dot(viewer.transform.forward,ray.normalized));
            Rect rect=Footprint(bounds);
            float area=rect.width*rect.height;
            if(area<.019f)continue;
            float weight=area*(.37f+.63f*facing)/(1+.003f*ray.sqrMagnitude);
            if(active==lake)weight*=1.21f; // hysteresis when turning between pools
            if(weight<=best)continue;
            best=weight;choice=lake;
            gain=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.019f,.113f,area))*
                 Mathf.SmoothStep(0,1,Mathf.InverseLerp(reach,reach*.53f,near))*
                 Mathf.SmoothStep(0,1,Mathf.InverseLerp(.045f,.4f,eye.y-lake.level));
        }
        return choice;
    }
    public void Step(int isle,Vector3 p,float heading,float speed,int mode,float clock,float dt,bool hopping=false){
        optics.Frame(player,portraits,speaker,speed,mode,dt);
        var eye=viewer.transform.position;
        int quality=QualitySettings.GetQualityLevel();
        GeometryUtility.CalculateFrustumPlanes(viewer,frustum);
        IslandPools.Pool story=null;
        if(isle==3||isle==5){
            foreach(var lake in world.pools.all){
                if(lake.mirror && lake.isle==isle && eye.y>lake.level+.04f &&
                   (p-lake.At(0,0)).sqrMagnitude<Mathf.Pow(lake.rx+27,2)){story=lake;break;}
            }
        }
        // Keep history advancing when the moon pool passes behind the player
        // or the player is looking into a neighbouring ordinary lake.
        if(story!=null && isle==5){
            if(echo==null){
                echo=new Spirit(world,false,player.Male);echo.root.name="The other spirit";
                Assign(echo.root,EchoLayer);
                DisableEchoShadows();
            }
            echo.root.gameObject.SetActive(true);
            Pose(p,heading,speed,mode,clock,dt,hopping);
        }
        else{
            count=0;
            if(echo!=null && echo.root && echo.root.gameObject.activeSelf)echo.root.gameObject.SetActive(false);
        }
        float gain=0;
        var near=Nearby(eye,quality,out gain);
        // An adjacent cherry puddle can fill the lens while just the corner
        // of the story mirror remains in the frustum.
        if(story!=null && InView(story,eye)){
            var rect=Footprint(story.renderer.bounds);
            bool bank=near!=null && near.Radius(eye.x,eye.z)<1.15f && story.Radius(eye.x,eye.z)>1.27f;
            if(!bank && (near==null || rect.width*rect.height>.061f))near=story;
        }
        SelectPool(near);
        if(active==null)return;
        bool ritual=active.mirror;
        if(!mirror)mirror=new GameObject("Surface reflection").AddComponent<Camera>();
        int divisor=ritual||quality>=4?2:3;
        int width=Mathf.Clamp(viewer.pixelWidth/divisor,256,ritual?1024:736);
        int height=Mathf.Clamp(Mathf.RoundToInt(width*(ritual?1:.62f)/Mathf.Max(.3f,viewer.aspect)),128,1152);
        age+=Mathf.Max(0,dt);
        // Reproject the last capture onto the water during small changes in
        // viewpoint. Parallax, quick turns and cuts force a fresh view.
        bool reuse=!ritual && age<1f/28 && texture && texture.IsCreated() &&
            texture.width==width && texture.height==height && mask==viewer.cullingMask &&
            field==viewer.fieldOfView && aspect==viewer.aspect && previous==optics.Features &&
            (position-eye).sqrMagnitude<.0016f &&
            Mathf.Abs(Quaternion.Dot(rotation,viewer.transform.rotation))>.99994f;
#if UNITY_EDITOR
        reuse&=!Continuous;
#endif
        if(reuse)return;
        if(!texture || texture.width!=width || texture.height!=height){
            Release();
            texture=new RenderTexture(width,height,24,RenderTextureFormat.Default){
                name="Pond reflection",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            texture.Create();
        }
        mirror.CopyFrom(viewer);mirror.enabled=false;mirror.targetTexture=texture;
        mirror.allowMSAA=false;mirror.allowHDR=false;
        mirror.depthTextureMode=DepthTextureMode.None;
        float reach=ritual?260:quality>=4?108:72;
        for(int i=0;i<limits.Length;i++)limits[i]=Mathf.Min(reach,viewer.farClipPlane);
        mirror.layerCullDistances=limits;mirror.layerCullSpherical=true;
        mirror.cullingMask=viewer.cullingMask&~(1<<WaterLayer);
        if(ritual && isle==3)mirror.cullingMask|=1<<BlossomLayer;
        if(ritual && isle==5)mirror.cullingMask=(mirror.cullingMask&~(1<<PlayerLayer))|(1<<EchoLayer);
        float h=active.level;
        var reflection=Matrix4x4.identity;reflection.m11=-1;reflection.m13=2*h;
        var t=viewer.transform;
        mirror.transform.SetPositionAndRotation(reflection.MultiplyPoint(t.position),
            Quaternion.LookRotation(reflection.MultiplyVector(t.forward),reflection.MultiplyVector(t.up)));
        var view=viewer.worldToCameraMatrix*reflection;
        mirror.worldToCameraMatrix=view;
        var normal=view.MultiplyVector(Vector3.up).normalized;
        float offset=-Vector3.Dot(normal,view.MultiplyPoint(Vector3.up*(h+.012f)));
        var projection=viewer.CalculateObliqueMatrix(new Vector4(normal.x,normal.y,normal.z,offset));
        if(!ritual){
            var bounds=active.renderer.bounds;
            if(confluence!=null && confluence.renderer)bounds.Encapsulate(confluence.renderer.bounds);
            var rect=Footprint(bounds);
            float pad=.041f+.052f/Mathf.Max(.81f,eye.y-h);
            float x=Mathf.Max(0,rect.xMin-pad),y=Mathf.Max(0,rect.yMin-pad);
            float sx=1/Mathf.Max(.02f,Mathf.Min(1,rect.xMax+pad)-x);
            float sy=1/Mathf.Max(.02f,Mathf.Min(1,rect.yMax+pad)-y);
            var crop=Matrix4x4.identity;
            crop.m00=sx;crop.m11=sy;crop.m03=(1-2*x)*sx-1;crop.m13=(1-2*y)*sy-1;
            projection=crop*projection;
            window=new Vector4(x,y,sx,sy);
            captured=viewer.projectionMatrix*viewer.worldToCameraMatrix;
        }
        mirror.projectionMatrix=projection;
        bool invert=GL.invertCulling;
        var key=ritual?null:RenderSettings.sun;
        var shadows=key?key.shadows:LightShadows.None;
        try{
            GL.invertCulling=!invert;
            if(key)key.shadows=LightShadows.None; // do not redraw the cascade atlas for a pond
            mirror.Render();
        }finally{
            if(key)key.shadows=shadows;
            GL.invertCulling=invert;
        }
        Bind(active,gain);Bind(confluence,gain);
        age=0;field=viewer.fieldOfView;aspect=viewer.aspect;mask=viewer.cullingMask;
        position=eye;rotation=t.rotation;previous=optics.Features;
#if UNITY_EDITOR
        Exposures++;
#endif
    }
    void Release(){
        if(mirror)mirror.targetTexture=null;
        if(texture){texture.Release();IslandResources.Free(texture);texture=null;}
    }
    public void Dispose(){
        if(optics){optics.enabled=false;IslandResources.Free(optics);}
        if(viewer)viewer.cullingMask=originalMask;
        SelectPool(null);
        if(echo!=null && echo.root)IslandResources.Free(echo.root.gameObject);
        Release();
        if(mirror)IslandResources.Free(mirror.gameObject);
    }
}
