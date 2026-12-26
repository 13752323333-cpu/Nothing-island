using UnityEngine;
using UnityEngine.Rendering;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;

[Serializable] public class Place {
    public string n;
    public int isle;
    public float x,y,z,s,r,h;
    public Vector3 P => new Vector3(x,y,z);
    [NonSerialized] internal IslandRelief relief;
    [NonSerialized] internal Quaternion tilt=Quaternion.identity;
    public float Floor(Vector3 p) {
        float a=p.x-x,b=p.z-z,d=Mathf.Sqrt(a*a+b*b);
        if(relief!=null){
            if(!relief.Source(ref a,ref b,ref d))return -100;
        }else if(d>s)return -100;
        float h=y+Terrain(a,b,d)+(relief?.Rise(a,b)??0);
        if(x==0 && z==0){
            float v=Mathf.Abs(a),w=Mathf.Abs(b+13);
            if(v<8.35f&&w<9.35f)h=Mathf.Max(-.697f,h);
            if(v<=6.74f && w<(1.29f+.014f*a*a)*IslandPaths.SpanScale(a))
                h=Mathf.Max(h,1.16f+.087f*Mathf.Cos(1.1f*a)-.019f*a*a);
        }
        return h;
    }
    // Local, undeformed soil. Navigation additionally sees the bridge and waterline.
    internal float Terrain(float a,float b,float d){
        float h=.56f*Mathf.Cos(a*.21f+b*.09f)+.43f*Mathf.Sin(b*.32f-a*.13f)+
            .8f*Mathf.Sin(.15f*a)*Mathf.Sin(.19f*b)-1.24f*Mathf.Pow(d/(relief?.SourceRadius??s),7);
        h+=.98f*Mathf.Sin(a*.076f)*Mathf.Cos(b*.127f)+.76f*Mathf.Sin(.081f*b-.056f*a);
        if(x==0 && z==0){
            float v=Mathf.Abs(a),w=Mathf.Abs(b+13);
            float l=Mathf.Sqrt(a*a/(7.55f*7.55f)+w*w/(9.2f*9.2f));
            h=Mathf.Lerp(h,-1.34f+.142f*Mathf.Cos(a*.51f)+.1f*Mathf.Sin(b),(1.28f-l)/.56f);
            float rim=Mathf.Clamp01((v-4)/1.91f)*Mathf.Clamp01((3.55f-w)/1.95f)*Mathf.Clamp01((10.9f-v)/3);
            h=Mathf.Lerp(h,.44f+.096f*Mathf.Sin(a),rim);
        }
        return h;
    }
}
[Serializable] public class Chart {
    public Place[] islands,props,seeds;
    [NonSerialized] public IslandPools pools;
    [NonSerialized] internal List<Place> outliers;
    // A few small islands extend beyond the normal rescue plane. Allow a
    // landing and a short approach only above those shelves, never below.
    internal bool NeedsRescue(Vector3 p){
        if(p.y>=45 || (p.y>=-12 && Mathf.Abs(p.x)<=360*IslandRelief.Scale && Mathf.Abs(p.z)<=397*IslandRelief.Scale))return false;
        foreach(var a in outliers){
            float r=islands[1].relief.SourceRadius*a.s+8;
            if(p.y>=a.y-4 && (p.x-a.x)*(p.x-a.x)+(p.z-a.z)*(p.z-a.z)<r*r)return false;
        }
        return true;
    }
    public Vector3 Home(int id){
        var island=islands[id];
        var q=island.P+(id==0?new Vector3(-2.43f,0,-13):Vector3.back*((island.relief?.SourceRadius??island.s)*.43f));
        q.y=island.Floor(q);
        return q;
    }
    public float Floor(Vector3 p,out int index) {
        index=-1;
        for(int i=0;i<islands.Length;i++) {
            float y=islands[i].Floor(p);
            if(y>-90){
                index=i;
                var lake=pools?.At(p);
                return lake!=null&&lake.shallow?lake.level:y;
            }
        }
        return -100;
    }
}
public sealed class Meadow {
    readonly Dictionary<string,Mesh> shapes=new Dictionary<string,Mesh>();
    readonly Material[] ink=new Material[13];
    readonly Material soil,stone,timber,fern;
    internal readonly OldElder forest;
    // Restore the ordinary materials when detail objects move to other islands.
    internal void BindDetail(Transform o,Place a){
        if(trees.Owns(a)){trees.Bind(o,a,false);return;}
        if(a.n=="Elder"){
            if(forest.Owns(a)){forest.Bind(o,a,1);return;}
            var r=o.GetComponent<MeshRenderer>();
            r.SetPropertyBlock(null);
            r.sharedMaterial=ink[2];
            r.shadowCastingMode=ShadowCastingMode.TwoSided;
            r.receiveShadows=true;
            o.GetComponent<MeshFilter>().sharedMesh=shapes[a.n];
        }else{
            int kind=OldElder.Kind(a.n);
            if(kind<0)return;
            if(a.n=="Fern")o.GetComponent<MeshFilter>().sharedMesh=forest.Fronds(a);
            o.GetComponent<MeshRenderer>().sharedMaterial=a.isle==0?forest.Surface(kind):
                a.n=="Fern"?fern:a.n=="Stone"?stone:ink[a.n.StartsWith("Grass")?1:a.n=="Mistcap"||a.n=="Honeycap"?7:0];
        }
    }
    readonly List<Transform> mills=new List<Transform>();
    readonly List<Transform> clouds=new List<Transform>();
    readonly Transform[] petals=new Transform[90],birds=new Transform[14];
    readonly Transform[] seeds,halos;
    public readonly Chart chart;
    public readonly LumenModel hero=LumenModel.Load();
    readonly Mesh quad;
    readonly Material glow,shadow;
    readonly WoodLife life;
    GroveLighting grove;
    readonly IslandDetail detail;
    readonly WaterGarden[] gardens;
#if UNITY_EDITOR
    void CheckTrail(SpiritMotor motor,int island,Vector3[] sites){
        var trail=trees.paths.Route(island);
        var spawn=island==HiddenCove.Index?HiddenCove.Spawn:chart.Home(island);
        var focus=motor.Reset(spawn)+Vector3.up*1.54f;
        var back=Quaternion.Euler(IslandGame.HomePitch,trail.ArrivalYaw,0)*Vector3.back;
        float boom=0;
        var eye=IslandContact.CameraPosition(focus,back,FlightRules.Close,.05f,ref boom);
        var look=sites[0]+Vector3.up*.78f-eye;
        if(Vector3.Angle(look,focus-eye)>24 ||
            Physics.Raycast(eye,look.normalized,look.magnitude-.32f,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore))
            throw new InvalidOperationException("First witness is obscured on shore "+island);

        // Do not teleport to the centre of a cleared site before testing
        // the next one. The turn at the edge of interaction range matters.
        foreach(float range in new[]{2f,4.16f}){
            var pos=motor.Reset(spawn);
            bool grounded=true;
            float up=0;
            for(int j=0;j<sites.Length;j++){
                float budget=Vector3.Distance(pos,sites[j])/5+1;
                while(Vector3.Distance(pos,sites[j])>range){
                    if(budget<=0)throw new InvalidOperationException("Blocked trail "+island+"/"+j+" near "+pos);
                    var direction=sites[j]-pos;direction.y=0;
                    motor.pilot=direction.normalized;
                    pos=motor.Walk(motor.pilot*6,.05f,false,false,false,ref grounded,ref up);
                    budget-=.05f;
                }
            }
            motor.pilot=Vector3.zero;
        }
    }
    public void CheckApproaches(SpiritMotor motor){
        BranchFlight.CheckRoutes(pools);
        WalkChecks.Check(this,motor);
        // Keep the minimap clear of its title and legend, and verify the
        // inverse used by ground contact all the way to the cliff seam.
        for(int i=0;i<=HiddenCove.Index;i++){
            bool cove=i==HiddenCove.Index;
            var land=cove?null:chart.islands[i];
            for(int j=0;j<180;j++){
                float a=j*Mathf.PI/90;
                var dir=ForestMesh.Rad(a);
                float r=cove?HiddenCove.Coast(a):land.relief.Coast(dir.x,dir.z);
                var pin=ShoreMap.Pin((cove?HiddenCove.Center:land.P)+dir*r);
                if(pin.x<10 || pin.x>490 || pin.y<47 || pin.y>421)
                    throw new InvalidOperationException("Map edge "+i);
                if(cove)continue;
                for(int k=1;k<=32;k++){
                    var v=dir*(land.relief.SourceRadius*k/32);
                    var w=land.relief.Warp(v);
                    var d=Mathf.Sqrt(w.x*w.x+w.z*w.z);
                    if(!land.relief.Source(ref w.x,ref w.z,ref d) ||
                       new Vector2(v.x-w.x,v.z-w.z).sqrMagnitude>.002f*.002f)
                        throw new InvalidOperationException("Shore projection "+i);
                }
            }
        }
        var used=new Vector3[9];
        for(int i=0;i<=HiddenCove.Index;i++){
            int exits=0,views=0;
            for(int j=0;j<used.Length;j++){
                var q=used[j]=ShoreKin.Locate(this,i,j,used);
                if(q.y< -60 || ShoreVisit.Margin(chart,q,i)>-3 || pools.At(q)!=null)
                    throw new InvalidOperationException("Invalid clearing "+i+"/"+j);
                for(int k=0;k<16;k++){
                    var d=Quaternion.Euler(0,k*22.5f,0)*Vector3.forward;
                    var start=motor.Reset(q+Vector3.up*.23f);
                    var p=start;
                    float up=0;
                    bool grounded=true;
                    for(int n=0;n<20;n++)p=motor.Walk(d*6,.05f,false,false,false,ref grounded,ref up);
                    if(Vector3.Dot(p-start,d)>5.4f && p.y>-80)exits++;
                    var ray=(d+Vector3.up*.24f).normalized;
                    if(IslandContact.Reach(q+Vector3.up*1.6f,ray,11,.21f)>=6)views++;
                }
            }
            CheckTrail(motor,i,used);
            Debug.Log("Shore "+i+" open exits "+exits+"/144, camera "+views+"/144");
            if(exits<115 || views<115)throw new InvalidOperationException("Crowded shore "+i);
        }
    }
    public void CheckGardens(){
        foreach(var garden in gardens)garden.Validate();
    }
    public Vector3 GardenCenter(int index)=>gardens[index].Center;
#endif
    public readonly MeadowWake wake=new MeadowWake();
    public readonly IslandPools pools;
    internal readonly BranchFlight canopy=new BranchFlight();
    internal readonly IslandWoods trees;
    internal readonly IslandStories stories;
    readonly List<Place> cloudOrigins=new List<Place>();
    // Blender packs little-endian XYZ and RGBA into one 16-byte record.
    // Reuse a single block instead of seven stream reads for every vertex.
    static void ReadVertices(BinaryReader reader,byte[] block,Vector3[] vertices,Color32[] colors){
        const int stride=16;
        for(int first=0;first<vertices.Length;){
            int count=Math.Min(vertices.Length-first,block.Length/stride);
            int length=count*stride;
            for(int filled=0;filled<length;){
                int n=reader.Read(block,filled,length-filled);
                if(n==0)throw new EndOfStreamException("Incomplete meadow vertex block");
                filled+=n;
            }
            for(int j=0,offset=0;j<count;j++,offset+=stride){
                vertices[first+j]=new Vector3(BitConverter.ToSingle(block,offset),
                    BitConverter.ToSingle(block,offset+4),BitConverter.ToSingle(block,offset+8));
                colors[first+j]=new Color32(block[offset+12],block[offset+13],block[offset+14],block[offset+15]);
            }
            first+=count;
        }
    }
    public Meadow() {
        // Generated by Blender/world.py. Coordinates are in Unity world space.
        chart=JsonUtility.FromJson<Chart>(Resources.Load<TextAsset>("Isles").text);
        chart.outliers=new List<Place>();
        IslandRelief.SpaceIslands(chart);
        pools=new IslandPools(chart);
        chart.pools=pools;
        IslandRelief.Apply(chart);
        foreach(var seed in chart.seeds){
            var water=pools.At(seed.P);
            if(water!=null && water.shallow)seed.y=water.level+1.06f;
        }
        trees=new IslandWoods(chart);
        var contact=new IslandContact();
        var grass=new List<(string name,Vector3[] points,Color32[] color,int[] faces)>();
        var bytes=Resources.Load<TextAsset>("Meadow").bytes;
        Stream source=new MemoryStream(bytes);
        if(bytes.Length>=2 && bytes[0]==0x1f && bytes[1]==0x8b)
            source=new BufferedStream(new GZipStream(source,CompressionMode.Decompress),65536);
        using(var r=new BinaryReader(source)) {
            int count=r.ReadInt32();
            var block=new byte[65536];
            for(int j=0;j<count;j++){
                string name=System.Text.Encoding.ASCII.GetString(r.ReadBytes(16)).TrimEnd('\0');
                int nv=r.ReadInt32(),ni=r.ReadInt32();
                var p=new Vector3[nv];var c=new Color32[nv];var t=new int[ni];
                ReadVertices(r,block,p,c);
                Buffer.BlockCopy(r.ReadBytes(ni*4),0,t,0,ni*4);
                if(name.StartsWith("Grass",StringComparison.Ordinal)){
                    grass.Add((name,p,c,t));continue;
                }
                // Peripheral islets reuse the original second-island terrain.
                if(name=="Field1" || name=="Rock1"){
                    string alias=name=="Field1"?"FieldFar":"RockFar";
                    var v=p;var color=c;var faces=t;
                    if(name=="Field1")ForestFloor.Build(chart.islands[1],ref v,ref color,ref faces,true);
                    var far=new Mesh{name=alias,indexFormat=v.Length>65534?IndexFormat.UInt32:IndexFormat.UInt16,
                        vertices=v,colors32=color,triangles=faces};
                    if(name=="Field1")far.RecalculateNormals();
                    far.UploadMeshData(true);shapes.Add(alias,far);
                    contact.Read(alias,v,faces,color);
                    foreach(var a in chart.props)if(a.isle<0&&a.n==name){
                        a.n=alias;
                        if(name=="Field1")chart.outliers.Add(a);
                    }
                }
                if(name.Length==5 && name.StartsWith("Rock",StringComparison.Ordinal)){
                    int id=name[4]-'0';
                    if(id>=0 && id<chart.islands.Length)
                        IslandCliffs.Shape(id,chart.islands[id],ref p,ref c,ref t);
                }
                // Deform once, before the renderer and physics take their copies.
                if(name=="RootSpan")
                    for(int k=0;k<p.Length;k++)p[k].z*=IslandPaths.SpanScale(p[k].x);
                Vector2[] depth=null;
                if(name.StartsWith("Field",StringComparison.Ordinal)){
                    int id=name[5]-'0';
                    var land=chart.islands[id];
                    ForestFloor.Build(land,ref p,ref c,ref t);
                    depth=pools.Shape(id,p,c,t);
                    var trail=trees.paths.Route(id);
                    for(int k=0;k<p.Length;k++)depth[k].y=trail.Wear(p[k]+land.P);
                }
                contact.Read(name,p,t,c);
                var mesh=new Mesh {name=name,indexFormat=p.Length>65534?IndexFormat.UInt32:IndexFormat.UInt16};
                mesh.vertices=p;mesh.colors32=c;mesh.triangles=t;
                if(depth!=null){mesh.uv2=depth;mesh.RecalculateNormals();}
                else MeadowWake.Prepare(name,mesh,p);
                mesh.UploadMeshData(true);
                shapes.Add(name,mesh);
            }
        }
        // Only the bridge and riverbank use the painted root detail.
        var bark=Resources.Load<Texture2D>("Grove/Roots");
        Shader.SetGlobalTexture("_BarkPaint",bark);
        Shader.SetGlobalFloat("_HasPaint",bark?1:0);
        for(int i=0;i<ink.Length;i++) {
            ink[i]=new Material(Resources.Load<Shader>(i==5?"Pearl":i==6?"Gossamer":i==10||i==11?"Stream":"Painted"));ink[i].SetFloat("_Kind",i);
        }
        Material Finish(int type){
            var material=new Material(ink[0]);
            material.SetFloat("_Finish",type);return material;
        }
        fern=new Material(ink[1]);fern.SetFloat("_Kind",19);
        soil=Finish(1);stone=Finish(2);timber=Finish(3);
        Shader.SetGlobalTexture("_ForestLitter",Resources.Load<Texture2D>("OldElder/Litter"));
        Shader.SetGlobalTexture("_Loam",Resources.Load<Texture2D>("Loam"));
        Shader.SetGlobalTexture("_OrchardCanopy",Resources.Load<Texture2D>("OldElder/Canopy"));
        Shader.SetGlobalTexture("_TrunkColor",Resources.Load<Texture2D>("OldElder/BarkColor"));
        Shader.SetGlobalTexture("_TrunkNormal",Resources.Load<Texture2D>("OldElder/BarkNormal"));
        Shader.SetGlobalTexture("_TrunkMask",Resources.Load<Texture2D>("OldElder/BarkMask"));
        forest=new OldElder(chart,soil,pools);
        trees.OpenPaths(chart,forest);
        contact.Build(chart.props,null,a=>trees.Owns(a)?trees.Collision(a):
            a.n=="Elder"&&a.isle==0?forest.Solid(a):null,(a,c)=>trees.Register(a,c,canopy));
        forest.FinishBake();
        ForestFloor.RootPlants(chart,contact);
        foreach(var batch in grass){
            int id=batch.name[5]-'0';
            var mesh=OldElder.SoftenGrass(batch.points,batch.color,batch.faces,chart.islands[id],contact.Field(id),pools);
            mesh.name=batch.name;
            shapes.Add(batch.name,mesh);
        }
        ink[10].renderQueue=(int)RenderQueue.Transparent-20;
        ink[10].SetFloat("_WriteDepth",0);
        pools.Show(ink[10]);
        wake.Bind(ink[10],pools);
        RenderSettings.skybox=new Material(Resources.Load<Shader>("Dawn"));
        quad=new Mesh();
        quad.vertices=new[]{new Vector3(-.5f,-.5f),new Vector3(.5f,-.5f),new Vector3(.5f,.5f),new Vector3(-.5f,.5f)};
        quad.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};
        quad.triangles=new[]{0,1,2,0,2,3};
        glow=new Material(Resources.Load<Shader>("Haze"));glow.SetColor("_Tint",new Color(1,.90f,.42f,.87f));
        shadow=new Material(glow);shadow.SetColor("_Tint",new Color(.06f,.14f,.29f,.89f));
        detail=new IslandDetail(this);
        foreach(var a in chart.props){
            if(a.n=="Pool" || detail.Track(a))continue;
            Transform o=Part(a.n,null,a.P);
            if(a.isle==0){
                if(a.n=="Field0")o.GetComponent<MeshRenderer>().sharedMaterial=forest.ground;
                if(a.n=="Rock0"||a.n=="Basalt")o.GetComponent<MeshRenderer>().sharedMaterial=forest.Surface(15);
            }
            if(a.isle>0 && a.n.StartsWith("Field")){
                // Bind the soil atlas to each island, even when viewed from another one.
                var land=chart.islands[a.isle];
                var block=new MaterialPropertyBlock();
                block.SetVector("_LandOrigin",new Vector4(land.x,land.y,land.z,a.isle));
                o.GetComponent<MeshRenderer>().SetPropertyBlock(block);
            }
            o.localScale=new Vector3(a.s,a.h,a.s);o.eulerAngles=new Vector3(0,a.r,0);
            if(a.n=="Sails")mills.Add(o);
            if(a.n=="Cloud"){clouds.Add(o);cloudOrigins.Add(a);}
        }
        int l=chart.seeds.Length;seeds=new Transform[l];halos=new Transform[l];
        for(int k=0;k<l;k++) {
            seeds[k]=Part("Seed",null,chart.seeds[k].P);
            halos[k]=Panel(false);halos[k].localScale=Vector3.one*(k<3?1.9f:3.8f);
        }
        life=new WoodLife(this);
        new SkyIslands();
        Physics.SyncTransforms();
        stories=new IslandStories(this);
        gardens=new WaterGarden[chart.islands.Length];
        for(int i=0;i<gardens.Length;i++)
            gardens[i]=new WaterGarden(this,i,contact.Field(i));
        Physics.SyncTransforms();
        for(int j=0;j<birds.Length;j++)birds[j]=Part("Swift",null,Vector3.zero);
        for(int j=0;j<petals.Length;j++)petals[j]=Part("Petal",null,Vector3.zero);
    }
    public Transform Part(string n,Transform parent,Vector3 pos){
        int kind=n.StartsWith("Grass")?1:n=="Elder"?2:n=="Cloud"?3:n=="Seed"?4:
            n=="Lumen"||n=="BreezeHead"||n=="Petals"||n=="Folded"||n.StartsWith("Sleeve")||
            n.StartsWith("Elbow")||n.StartsWith("Palm")||n.StartsWith("Step")||n.StartsWith("Calf")||n.StartsWith("Bare")?5:n.StartsWith("Veil")?6:
            n=="Honeycap"||n=="Mistcap"?7:n=="Bramble"||n=="MossFrog"||n=="DewSnail"?8:
            n=="RootSpan"?9:n=="Pool"?10:n=="Cascade"?11:n=="Banks"||n=="Pads"?12:0;
        var material=n.StartsWith("Field")?soil:n.StartsWith("Rock")||n=="Basalt"||n=="Stone"?stone:
            n=="Cherry"||n=="Maple"||n=="Laurel"?timber:ink[kind];
        var t=Make(n,shapes[n=="Fir"?"Thicket":n],material);t.SetParent(parent,false);t.localPosition=pos;return t;
    }
    Transform Make(string n,Mesh m,Material mat){
        var g=new GameObject(n);
        g.AddComponent<MeshFilter>().sharedMesh=m;
        var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=mat;
        bool cast=n=="Elder" || n=="RootSpan" || n=="Stone" || mat.shader==ink[5].shader ||
            n=="Banks" || n=="Fern" ||
            n=="MossFrog" || n=="Bramble" || n=="DewSnail" || n=="Honeycap" || n=="Mistcap";
        r.shadowCastingMode=cast?ShadowCastingMode.TwoSided:ShadowCastingMode.Off;
        r.receiveShadows=mat.shader==ink[0].shader;
        return g.transform;
    }
#if UNITY_EDITOR
    public Vector3 StorySpot(int index)=>stories.spots[index];
    public Place ReferenceTree {
        get {
            foreach(var a in chart.props)
                if(a.isle==0&&a.n=="Elder"&&!forest.Owns(a))throw new Exception("Incomplete grove coverage");
            return forest.reference;
        }
    }
    public void CheckForestLight(int island)=>life.ValidateLights(island);
    // Check every departure, including the old 16 m movement threshold.
    public void CheckFlightWeather(Camera eye){
        for(int index=0;index<chart.islands.Length;index++){
            var a=chart.islands[index];
            for(int leg=0;leg<2;leg++){
                float last=1;
                Vector3 previous=Vector3.zero;
                for(int step=0;step<=88;step++){
                    float t=step*.5f;
                    var p=a.P+(leg==0?Vector3.up*t:Vector3.right*(a.relief.Coast(1,0)-18+t)+Vector3.up*3);
                    int resident=t<(leg==0?16:18)?index:-1;
                    int visible=IslandWeather.Nearby(chart,p,resident);
                    float amount=IslandWeather.Set(chart,p,visible);
                    eye.transform.position=p;
                    grove.Illuminate(visible,visible==0?amount:0,amount);
                    Vector3 key=Shader.GetGlobalVector("_IslandSun");
                    if(!eye.allowHDR || !RenderSettings.sun || RenderSettings.sun.shadows!=LightShadows.Soft ||
                       Vector3.Dot(-RenderSettings.sun.transform.forward,key)<.999f ||
                       Mathf.Abs(last-amount)>.05f || (step>0 && Vector3.Angle(previous,key)>6))
                        throw new Exception("Abrupt light change over island "+index+" at "+p);
                    previous=key;last=amount;
                }
                if(last!=0)throw new Exception("Weather leaked beyond island "+index);
            }
        }
    }
    public void CheckDetail(int next,Vector3 p){
        int visible=IslandWeather.Nearby(chart,p,next);
        detail.Tick(p,visible);detail.Validate(visible);
    }
#endif
    public Transform Panel(bool dark) => Make("Mist",quad,dark?shadow:glow);
    public void Step(float t,Transform cam,Vector3 p,int mask,int onIsland) {
        int visible=IslandWeather.Nearby(chart,p,onIsland);
        detail.Tick(p,visible,cam.position);
        Shader.SetGlobalFloat("_SkyClock",t);
        Shader.SetGlobalFloat("_Dusk",.5f-.5f*Mathf.Cos(t*.021f));
        float presence=IslandWeather.Set(chart,p,visible);
        foreach(var garden in gardens)garden.Step(p,cam.position,t);
        if(visible>=0){
            var light=gardens[visible].Light;
            Shader.SetGlobalVector("_GardenBeacon",new Vector4(light.x,light.y,light.z,1));
        }else Shader.SetGlobalVector("_GardenBeacon",Vector4.zero);
        // Opening composition only controls nearby animals.
        float approach=Mathf.InverseLerp(11,1,Vector3.Distance(cam.position,new Vector3(0,2.79f,-21.53f)));
        float forward=Mathf.InverseLerp(.55f,.97f,cam.forward.z);
        float vista=onIsland==0?approach*forward:0;
        Shader.SetGlobalFloat("_Breeze",t);
        var pool=pools.At(cam.position);
        float underWater=pool==null?0:Mathf.Clamp01((pool.level-cam.position.y)*2.5f);
        Shader.SetGlobalFloat("_WaterView",underWater);
        Shader.SetGlobalFloat("_HighView",Mathf.SmoothStep(0,1,Mathf.InverseLerp(8,42,cam.position.y)));
        float woods=visible==0?presence:0;
        Shader.SetGlobalFloat("_Woods",woods);
        if(!grove)grove=cam.gameObject.AddComponent<GroveLighting>();
        grove.Illuminate(visible,woods,presence);
        // The wildlife still belongs to its island. Fade it out before the
        // movement state changes; never allow a flight to trigger a story.
        float wildlife=onIsland<0?0:Mathf.SmoothStep(0,1,Mathf.InverseLerp(14,6,p.y-chart.islands[onIsland].Floor(p)));
        life.Tick(t,cam,p,presence*wildlife,onIsland,vista);
        foreach(var m in mills)m.localRotation=Quaternion.Euler(0,m.position.x<0?-12:0,t*13);
        int idx=0;
        foreach(var a in cloudOrigins){
            clouds[idx++].position=a.P+Vector3.right*(5*Mathf.Sin(.031f*t+a.z));
        }
        for(int k=0;k<seeds.Length;k++) {
            bool live=(mask&(1<<k))==0;
            seeds[k].gameObject.SetActive(live);halos[k].gameObject.SetActive(live);
            if(!live)continue;
            var q=chart.seeds[k].P+Vector3.up*(.18f*Mathf.Sin(2*t+k));
            seeds[k].SetPositionAndRotation(q,Quaternion.Euler(0,t*53,0));
            halos[k].SetPositionAndRotation(q,cam.rotation);
        }
        for(int i=0;i<birds.Length;i++) {
            float angle=t*.14f+i*.093f+i/5*2.3f;
            float radius=30+(i%5)*2.3f;
            var q=new Vector3(radius*Mathf.Sin(angle),13+i%5+1.7f*Mathf.Sin(2*angle),18+radius*Mathf.Cos(angle));
            birds[i].SetPositionAndRotation(q,Quaternion.Euler(0,90+angle*Mathf.Rad2Deg,15*Mathf.Sin(t+i)));
        }
        for(int i=0;i<petals.Length;i++) {
            bool falling=onIsland==1||onIsland==3;
            if(petals[i].gameObject.activeSelf!=falling)petals[i].gameObject.SetActive(falling);
            if(!falling)continue;
            float x=Mathf.Repeat(37.21f*i+t*1.05f-p.x,26)-13+p.x;
            float z=Mathf.Repeat(53.77f*i-p.z+.6f*Mathf.Sin(t+i),26)-13+p.z;
            float y=Mathf.Repeat(17.21f*i-.72f*t-p.y,12)-3+p.y;
            petals[i].SetPositionAndRotation(new Vector3(x,y,z),Quaternion.Euler(43*i,60*t+i,54*t));
        }
    }
}

// Local and network players share the same mesh rig and animation clock.
// Lumen uses the same hinge locations as Blender/petal.py.
// Convert X-right, Y-forward, Z-up design coordinates to Unity's Y-up space.
public sealed class Spirit {
    const float U=.006f;
    static readonly Vector3 Hip=new Vector3(0,119,-2)*U;
    public readonly Transform root;
    readonly Transform body,head,gaze,lids,smile,petals,folded;
    readonly Vector3 eyeHome;
    readonly SkinnedMeshRenderer openSkirt,tuckedSkirt;
    readonly SpiritGestures gestures=new SpiritGestures();
    public void Cue(SpiritGestures.Gesture action)=>gestures.Cue(action);
    float lastPose=-100,lastHeading,sitPhase,handPhase,bank;
    float gait,walkPhase,wingPhase,launchAge,impactAge,launchY,flightPhase,hopPhase;
    bool airborne;
    sealed class Side {
        public Transform thigh,calf,foot,arm,forearm,palm,wing;
        public float extension=1;
        public Vector3 plant;
        public bool pinned;
    }
    readonly Side[] sides={new Side(),new Side()};
    readonly Chart chart;
    readonly bool seamless;
    readonly LumenMotion motion;
    readonly IslandPools lakes;
    float Gap(Vector3 point,float baseline,float floor,bool seated){
        if(seated||chart==null)return point.y-baseline;
        float sample=IslandContact.Surface(point);
        // Ignore cliffs and bridge edges beyond the reach of a foot.
        float slope=Mathf.Abs(sample-floor)<.18f?sample-floor:0;
        return point.y-baseline-slope;
    }
    public Spirit(Meadow world,bool guest=false) : this(world,world.hero,guest) {}
#if UNITY_EDITOR
    public Spirit(LumenModel model) : this(null,model,false) {}
#endif
    Spirit(Meadow world,LumenModel model,bool guest) {
        chart=world?.chart;
        lakes=world?.pools;
        root=new GameObject(guest?"Companion":"Lumen").transform;
        seamless=model!=null;
        if(seamless){
            var bones=model.Attach(root,out motion);
            bones.TryGetValue("Gaze",out gaze);
            bones.TryGetValue("Smile",out smile);
            bones.TryGetValue("Lids",out lids);
            if(gaze)eyeHome=gaze.localPosition;
            body=bones["Lumen"];head=bones["BreezeHead"];petals=bones["Petals"];folded=bones["Folded"];
            openSkirt=petals.GetComponentInChildren<SkinnedMeshRenderer>(true);
            tuckedSkirt=folded.GetComponentInChildren<SkinnedMeshRenderer>(true);
            for(int i=0;i<2;i++){
                var a=sides[i];string k=i==0?"L":"R";
                a.wing=bones["Veil"+k];a.thigh=bones["Step"+k];a.calf=bones["Calf"+k];
                a.foot=bones["Bare"+k];a.arm=bones["Sleeve"+k];a.forearm=bones["Elbow"+k];a.palm=bones["Palm"+k];
            }
        }else{
            body=world.Part("Lumen",root,Vector3.zero);
            head=world.Part("BreezeHead",body,new Vector3(0,215,5)*U);
            petals=world.Part("Petals",body,Vector3.up*(145*U));
            folded=world.Part("Folded",body,Vector3.up*(145*U));
            for(int i=0;i<2;i++){
                var a=sides[i];float s=i*2-1;string k=i==0?"L":"R";
                a.wing=world.Part("Veil"+k,body,new Vector3(s*11,186,-12)*U);
                a.thigh=world.Part("Step"+k,body,new Vector3(s*10,119,-2)*U);
                a.calf=world.Part("Calf"+k,a.thigh,new Vector3(0,-53,3)*U);
                a.foot=world.Part("Bare"+k,a.calf,new Vector3(0,-54,-3)*U);
                a.arm=world.Part("Sleeve"+k,body,new Vector3(s*20,188,1)*U);
                a.forearm=world.Part("Elbow"+k,a.arm,new Vector3(s*3,-39,-1)*U);
                a.palm=world.Part("Palm"+k,a.forearm,new Vector3(s,-39,1)*U);
            }
        }
        if(guest)world.Part("Seed",body,new Vector3(0,2.1f,0)).localScale=Vector3.one*.46f;
    }
    public void ReflectStep(float t,float speed){
        float stride=Mathf.Sin(t*8.2f)*Mathf.SmoothStep(0,1,speed/3.6f);
        for(int i=0;i<2;i++){
            var a=sides[i];float gait=i==0?stride:-stride;
            a.thigh.localRotation=Flex(24*gait);
            a.calf.localRotation=Flex(-23*Mathf.Max(0,-gait));
            a.arm.localRotation*=Flex(-12*gait);
        }
    }
    internal Vector3 Palm(int i)=>sides[i].palm.TransformPoint(new Vector3(0,-7,1)*U);
    public Vector3 Sole(int i)=>sides[i].foot.TransformPoint(new Vector3(0,-11,9)*U);
    internal bool Planted(int i)=>sides[i].pinned && !airborne;
    static Quaternion Flex(float a)=>Quaternion.AngleAxis(-a,Vector3.right);
    static float Ease(float start,float end,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,x));
    // A stride is measured in metres. Hold the ankle in world space while
    // the pelvis advances. At running speed the contact interval shortens.
    void Plant(Side side,float sign,float cycle,float spacing,float weight,float floor){
        const float half=.293f;
        float stance=2*half/spacing;
        float swing=Mathf.Clamp01((cycle-stance)/(2-stance));
        float arch=Mathf.Sin(swing*Mathf.PI);
        bool down=cycle<stance;
        float forward=down?half-cycle*spacing:Mathf.SmoothStep(-half,half,swing);
        if(!down)forward-=.56f*swing*(1-swing)*(1-2*swing);
        var foot=root.TransformPoint(new Vector3(sign*.062f,0,forward-.012f));
        if(!down || !side.pinned){
            side.plant=foot;
            side.pinned=down;
        }
        // Release a planted foot in a pivot turn before the knee can invert.
        Vector3 drift=side.plant-foot;drift.y=0;
        if(drift.sqrMagnitude>.0064f)side.plant=foot+drift.normalized*.08f;
        var goal=side.plant;
        float slope=chart==null?0:IslandContact.Surface(goal)-floor;
        goal.y=root.position.y+.075f+(Mathf.Abs(slope)<.16f?Mathf.Clamp(slope,-.046f,.08f):0)
            +arch*arch*(.101f+.042f*spacing);
        Vector3 delta=root.InverseTransformDirection(goal-side.thigh.position);
        float upper=side.calf.localPosition.magnitude,lower=side.foot.localPosition.magnitude;
        float d=Mathf.Clamp(delta.magnitude,Mathf.Abs(upper-lower)+.001f,upper+lower-.0001f);
        float CosAngle(float a,float b,float c)=>Mathf.Rad2Deg*Mathf.Acos(Mathf.Clamp((a*a+b*b-c*c)/(2*a*b),-1,1));
        float Rest(Transform bone)=>Mathf.Atan2(bone.localPosition.z,-bone.localPosition.y)*Mathf.Rad2Deg;
        float hip=Rest(side.calf);
        float knee=CosAngle(upper,lower,d)-180+hip-Rest(side.foot);
        Quaternion thigh=Quaternion.FromToRotation(Vector3.down,delta)*Flex(CosAngle(upper,d,lower)-hip);
        Quaternion shin=Flex(knee);
        var flat=Flex(-16*arch*arch*(1-swing));
        side.thigh.localRotation=Quaternion.Slerp(side.thigh.localRotation,Quaternion.Inverse(body.localRotation)*thigh,weight);
        side.calf.localRotation=Quaternion.Slerp(side.calf.localRotation,shin,weight);
        side.foot.localRotation=Quaternion.Slerp(side.foot.localRotation,Quaternion.Inverse(thigh*shin)*flat,weight);
    }
    internal float leafBrush;
    public void Put(Vector3 p,float heading,float speed,int mode,float t,float floor,float rainShot=-1,bool joined=false,bool hopping=false){
        bool air=mode==1,rest=mode==2,greet=mode==3;
        var pool=lakes?.At(p);
        float swim=pool==null?0:Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,1.6f,pool.level-p.y));
        float drift=Mathf.SmoothStep(0,1,speed/6.1f);
        float glide=Mathf.SmoothStep(0,1,Mathf.InverseLerp(2,10,speed));
        // Takeoff anticipation is a visual offset only. Keep the network pose,
        // controller and collision capsule at the original motor position.
        float dt=t-lastPose;
        Vector3 travel=p-root.position;
        bool cut=dt<0 || dt>.22f || travel.sqrMagnitude>9;
        float spin=cut||dt<.0001f?0:Mathf.Clamp(Mathf.DeltaAngle(lastHeading,heading)/(dt*250),-1,1);
        lastPose=t;lastHeading=heading;
        if(cut){
            launchAge=impactAge=1;gait=0;bank=0;
            wingPhase=Mathf.Repeat(t*4.25f,2*Mathf.PI);
            foreach(var side in sides)side.pinned=false;
        }else{
            if((air || hopping)!=airborne){
                launchAge=(air || hopping) && travel.y>0 && swim<.1f?0:1;
                impactAge=air||hopping||swim>.1f?1:0;
                launchY=root.position.y;
            }
            launchAge=Mathf.Min(1,launchAge+dt);
            impactAge=Mathf.Min(1,impactAge+dt);
        }
        airborne=air || hopping;
        float Approach(float value,float target,float seconds)=>cut?target:Mathf.MoveTowards(value,target,dt/seconds);
        sitPhase=Approach(sitPhase,rest?1:0,.25f);
        handPhase=Approach(handPhase,greet?1:0,.21f);
        walkPhase=Approach(walkPhase,speed>.075f&&!airborne&&!rest?1:0,.18f);
        hopPhase=Approach(hopPhase,hopping?1:0,.12f);
        float hop=Mathf.SmoothStep(0,1,hopPhase);
        float targetFlight=air?1:0;
        if(air && travel.y<0 && floor>-90)targetFlight=Mathf.Lerp(.29f,1,Ease(.04f,1.06f,p.y-floor));
        flightPhase=Approach(flightPhase,targetFlight,.22f);
        float sit=Mathf.SmoothStep(0,1,sitPhase);
        float reach=Mathf.SmoothStep(0,1,handPhase)*(1-sit);
        float depart=Ease(.076f,.246f,launchAge);
        float lift=Mathf.SmoothStep(0,1,flightPhase)*depart*(1-swim);
        float load=Ease(0,.079f,launchAge)*(1-Ease(.079f,.156f,launchAge));
        float absorb=Ease(0,.079f,impactAge)*(1-Ease(.079f,.244f,impactAge));
        float tuck=load+.89f*absorb;
        bank=Mathf.Lerp(bank,spin,cut?1:1-Mathf.Exp(-dt*10));
        float wind=Mathf.Sin(t*1.81f+p.x*.23f+p.z*.17f);
        float walk=Mathf.SmoothStep(0,1,walkPhase)*(1-lift)*(1-swim)*(1-sit)*(1-tuck)*(1-hop);
        float spacing=Mathf.Clamp(speed*.218f,.586f,1.33f);
        float vertical=cut||dt<.0001f?0:travel.y/dt;
        var acting=gestures.Step(dt,cut,speed,vertical,bank,walk,lift,swim,sit,reach,tuck,t);
        if(rainShot>=0)acting=RainFinale.Acting(rainShot,joined);
        travel.y=0;
        if(!cut && !airborne && speed>.075f)gait=Mathf.Repeat(gait+travel.magnitude/spacing,2);
        float phase=Mathf.PI*(gait+.5f*(1-.586f/spacing));
        float stride=Mathf.Cos(phase-.16f);
        float breath=Mathf.Sin(t*2.64f+.18f*Mathf.Sin(.87f*t));
        float rate=Mathf.Lerp(4.18f+2.36f*walk,12.3f-4.22f*glide,lift)+load*7.5f;
        if(!cut)wingPhase=Mathf.Repeat(wingPhase+dt*Mathf.Lerp(rate,2.41f,sit),2*Mathf.PI);
        float beat=Mathf.Sin(wingPhase+.16f*Mathf.Sin(t*1.65f));
        float tilt=Mathf.Lerp(-1.2f-5*drift+1.2f*breath,-10-37*glide,lift);
        tilt-=12*tuck;
        tilt=Mathf.Lerp(tilt,-17-19*drift+4*breath,swim);
        tilt=Mathf.Lerp(tilt,-6+1.4f*breath,sit)-7*Mathf.Sin(sit*Mathf.PI);
        root.SetPositionAndRotation(p,Quaternion.Euler(0,heading,0));
        if(!rest && chart!=null){
            float room=IslandContact.Reach(p+Vector3.up*1.36f,root.forward,1.24f,.34f);
            tilt*=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.16f,.97f,room));
        }
        float twist=5.1f*walk*stride+3.2f*reach+2*wind*(1-sit);
        float roll=(2.3f*Mathf.Sin(phase)*walk-bank*(6+13*lift))*(1-sit);
        body.localRotation=Quaternion.Euler(0,twist,roll)*Flex(tilt);
        float idle=(1-walk)*(1-lift)*(1-swim)*(1-sit);
        float shift=.016f*idle*Mathf.Sin(1.61f*t)+.012f*walk*Mathf.Sin(phase);
        float bounce=Mathf.Sin(phase);
        // Raise the pelvis over the supporting foot and yield at heel strike.
        float run=Ease(.586f,1.33f,spacing);
        float sink=walk*(.048f+.041f*run-.059f*bounce*bounce);
        body.localPosition=Hip-body.localRotation*Hip+new Vector3(shift,-sink,0);
        // The eyes look ahead of the shoulders on a turn. Pause to listen
        // between glances. Head and chest never bob in perfect synchrony.
        float pause=Mathf.Repeat(t,8.6f);
        float listen=(1-glide)*(1-swim)*(Ease(.52f,1.37f,pause)-Ease(2.26f,3.18f,pause)
            +.86f*(Ease(4.2f,5.32f,pause)-Ease(6.35f,7.28f,pause)));
        listen*=1-acting.attention;
        float turn=12*listen*Mathf.Sin(.82f*t)+bank*13-.57f*twist;
        float lean=7.8f*listen*Mathf.Sin(1.34f*t)-roll*.52f;
        float nod=1.48f*Mathf.Sin(t*2.64f-.48f)+.77f*Mathf.Sin(t*.97f);
        float look=Mathf.Lerp(2.5f-tilt+nod,12+34*glide+nod,lift);
        turn=Mathf.Lerp(Mathf.Lerp(turn,-8,reach),-5+3*breath,sit);
        lean=Mathf.Lerp(Mathf.Lerp(lean,-4,reach),5+1.76f*breath,sit);
        look=Mathf.Lerp(Mathf.Lerp(look,9-tilt+nod,reach),-3+nod,sit);
        head.localRotation=Flex(look+acting.pitch)*Quaternion.Euler(0,turn+acting.yaw,lean+acting.lean);
        if(gaze){
            float cycle=Mathf.Repeat(t,9.28f);
            float nearest=Mathf.Min(Mathf.Abs(cycle-2.53f),Mathf.Abs(cycle-6.89f));
            float blink=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.128f,.021f,nearest));
            float quiet=sit*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.36f,.78f,Mathf.Sin(t*1.14f)));
            float close=Mathf.Max(acting.close,Mathf.Max(quiet,blink));
            if(lids){lids.gameObject.SetActive(close>=.8f);gaze.gameObject.SetActive(close<.8f);}
            gaze.localScale=new Vector3(1,1-.96f*close,1);
            float glance=Ease(.36f,.52f,pause)-Ease(1.45f,1.74f,pause)
                -Ease(4.06f,4.25f,pause)+Ease(5.62f,5.9f,pause);
            glance=Mathf.Lerp(glance,0,acting.attention)+acting.focus;
            gaze.localPosition=eyeHome+new Vector3(.39f*bank+.46f*glance,
                .23f*Mathf.Abs(glance)-close*.98f,.55f*close+.09f*Mathf.Abs(glance))*U;
            if(smile)smile.localScale=new Vector3(1+.18f*reach+.046f*breath+.1f*acting.smile,1+.55f*reach+.12f*breath-.18f*sit+.42f*acting.smile,1);
        }
        // Fold progressively over rising knees, then simulate the gathered
        // mesh in its own resting pose. The hidden layer never draws.
        bool closed=sit>.62f;
        petals.gameObject.SetActive(!closed);folded.gameObject.SetActive(closed);
        var skirt=closed?tuckedSkirt:openSkirt;
        if(skirt && skirt.sharedMesh.blendShapeCount!=0)
            skirt.SetBlendShapeWeight(0,100*(closed?1-sit:sit));
        float flap=Mathf.Lerp(29-9*walk+(14-5*walk)*beat,60-25*glide+(26-10*glide)*beat,lift);
        flap=Mathf.Lerp(flap,27+10*Mathf.Sin(t*3.65f),swim);
        flap=Mathf.Lerp(flap,16,hop);
        float rake=Mathf.Lerp(-2-tilt+wind*2,-9+56*glide,lift);
        float low=float.PositiveInfinity;
        for(int i=0;i<2;i++){
            var a=sides[i];float s=i*2-1;
            float step=-s*stride;
            float hipAngle=Mathf.Lerp(3.7f-tilt+1.38f*breath+27*tuck,6-16*glide+s*5*breath,lift);
            float knee=Mathf.Lerp(-7-2.76f*breath-55*tuck,-27+9*glide-s*5*wind,lift);
            float ankle=Mathf.Lerp(-tilt-hipAngle-knee,-24-11*glide,lift);
            hipAngle=Mathf.Lerp(hipAngle,i==1?138:134,sit);
            knee=Mathf.Lerp(knee,i==1?-90:-86,sit)-18*Mathf.Sin(sit*Mathf.PI);
            ankle=Mathf.Lerp(ankle,-43,sit);
            float sway=Mathf.Sin(t*2.13f+s*.72f);
            float shoulder=Mathf.Lerp(-6+2.6f*breath+3*sway,-24+10*glide+s*5*sway,lift)-walk*(25*step+4);
            shoulder-=load*21-absorb*14;
            float elbow=10+3*s*breath+5*listen+walk*(6-5*step);
            float palm=-4+4*Mathf.Sin(t*2.13f+s*.72f-.52f)+walk*s*7*Mathf.Sin(phase-.42f);
            float spread=Mathf.Lerp(15+3*sway,20+4*sway+s*6*bank,lift);
            // A stride over a root. The leading knee lifts, the trailing leg
            // follows, then both feet reach for the ground on the way down.
            if(hop>0){
                float tuckLeg=Ease(-6,2,vertical);
                hipAngle+=hop*(9+(24+13*s)*tuckLeg);
                knee-=hop*(14+(32-8*s)*tuckLeg);
                ankle-=hop*(11+8*tuckLeg);
                spread+=hop*22;
                shoulder-=hop*(s*24+5)*tuckLeg;
            }
            float wrist=4*Mathf.Sin(t*2.13f+s*.72f-.81f);
            if(swim>0){
                float stroke=t*3.1f+s*Mathf.PI*.5f;
                shoulder=Mathf.Lerp(shoulder,36+52*Mathf.Sin(stroke),swim);
                elbow=Mathf.Lerp(elbow,33+18*Mathf.Cos(stroke),swim);
                spread=Mathf.Lerp(spread,37+14*Mathf.Cos(stroke),swim);
            }
            float wave=Mathf.Sin(t*5.48f);
            shoulder=Mathf.Lerp(shoulder,i==1?-16:94+3*breath,reach);
            elbow=Mathf.Lerp(elbow,i==1?8:10+5*wave,reach)+17*Mathf.Sin(reach*Mathf.PI);
            palm=Mathf.Lerp(palm,i==1?2:10-6*wave,reach);
            spread=Mathf.Lerp(spread,i==1?13:14+5*sway,reach);
            wrist=Mathf.Lerp(wrist,i==1?4:18*wave,reach);
            shoulder=Mathf.Lerp(shoulder,31+.85f*breath,sit);
            elbow=Mathf.Lerp(elbow,99-1.16f*breath,sit);
            palm=Mathf.Lerp(palm,-82,sit);
            spread=Mathf.Lerp(spread,4,sit)+17*Mathf.Sin(sit*Mathf.PI);
            wrist=Mathf.Lerp(wrist,-8,sit);
            a.thigh.localRotation=Flex(hipAngle);
            a.calf.localRotation=Flex(knee);
            a.foot.localRotation=Flex(ankle);
            if(walk>.001f)Plant(a,s,Mathf.Repeat(gait+i,2),spacing,walk,floor);
            else a.pinned=false;
            var gesture=i==0?acting.left:acting.right;
            shoulder+=gesture.lift;elbow+=gesture.fold;spread+=gesture.spread;
            palm+=gesture.palm;wrist+=gesture.roll;
            if(seamless)spread-=5.5f;
            // Bound angular speed during interruptions, including a fast stride
            // starting halfway through a stretch. A teleport takes the new pose.
            void Articulate(Transform joint,Quaternion target,float limit){
                joint.localRotation=cut?target:Quaternion.RotateTowards(joint.localRotation,target,limit*dt);
            }
            Articulate(a.arm,Quaternion.AngleAxis(s*spread,Vector3.forward)*Flex(shoulder),475);
            Articulate(a.forearm,Quaternion.AngleAxis(-s*21*sit,Vector3.up)*Flex(elbow),530);
            Articulate(a.palm,Flex(palm)*Quaternion.AngleAxis(s*wrist,Vector3.forward),600);
            float open=Mathf.Lerp(flap-9*leafBrush+acting.wing+s*(bank*8+1.6f*wind),21+1.7f*breath,sit);
            a.wing.localRotation=Flex(Mathf.Lerp(rake,-3,sit))*Quaternion.AngleAxis(-s*open,Vector3.up);
            if(lift<1){
                Vector3 heel=a.foot.TransformPoint(new Vector3(0,-12,-6)*U);
                Vector3 toe=a.foot.TransformPoint((seamless?new Vector3(-s*5.4f,-11,30):new Vector3(0,-11,29))*U);
                low=Mathf.Min(low,Mathf.Min(Gap(heel,p.y,floor,closed),Gap(toe,p.y,floor,closed)));
            }
        }
        float suspension=Ease(.586f/spacing,1,Mathf.Repeat(gait,1));
        float bound=Mathf.Pow(Mathf.Sin(Mathf.PI*suspension),2)*.037f*walk*run;
        float offset=lift>=1?0:(.003f+bound-low)*(1-hop);
        float hold=(1-depart)*Mathf.Clamp(p.y-launchY,0,1.4f);
        body.localPosition+=Vector3.up*(Mathf.Lerp(offset,.052f+.036f*Mathf.Sin(t*4),lift)-hold);
        motion?.Tick(t,sit,wingPhase,Mathf.Lerp(.38f,1,lift)*(1-sit),leafBrush);

        if(chart==null)return;
        foreach(var a in sides){
            // Each wing folds independently. Keep its hinge and the opposite
            // wing free, then let the span recover after passing a branch.
            float room=IslandContact.Reach(a.wing.position,-a.wing.forward,1.22f,.22f);
            float span=Mathf.Clamp(room/1.17f,.14f,1);
            a.extension=Mathf.Min(span,Mathf.MoveTowards(a.extension,1,Time.deltaTime*3.8f));
            a.wing.localScale=new Vector3(1,Mathf.Lerp(.68f,1,a.extension),a.extension);
        }
    }
}
