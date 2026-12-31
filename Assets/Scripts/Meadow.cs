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
        float h=y+Terrain(a,b,d)+(relief?.Rise(a,b)??0)+(relief?.Foothills(p.x-x,p.z-z)??0);
        if(x==0 && z==0){
            float v=Mathf.Abs(a),w=Mathf.Abs(b+13);
            if(v<8.35f&&w<9.35f)h=Mathf.Max(-.697f,h);
            h=Mathf.Max(h,Deck(a,b));
        }
        return h;
    }
    internal static float Deck(float x,float z)=>
        Mathf.Abs(x)<=6.74f && Mathf.Abs(z+13)<(1.29f+.014f*x*x)*IslandPaths.SpanScale(x)
            ?1.16f+.087f*Mathf.Cos(1.1f*x)-.019f*x*x:-100;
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
    [NonSerialized] internal RimSurface[] rim;
    // Keep the complete outer mail run above the rescue plane. A low
    // departure from the north or west islet must not send a player home.
    internal bool NeedsRescue(Vector3 p){
        if(p.y>=45 || (p.y>=-12 && Mathf.Abs(p.x)<=450*IslandRelief.Scale && Mathf.Abs(p.z)<=450*IslandRelief.Scale))return false;
        int i=RimSurface.Near(this,p,7);
        return i<0 || p.y<rim[i].Center.y-4;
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
public sealed partial class Meadow {
    readonly Dictionary<string,Mesh> shapes=new Dictionary<string,Mesh>();
    readonly Material[] ink=new Material[13];
    readonly Material soil,stone,timber,fern;
    internal readonly OldElder forest;
    // Only ground props enter the reuse pool. Crowns keep their own renderer.
    internal void BindDetail(Transform o,Place a){
        int kind=OldElder.Kind(a.n);
        if(kind<0)return;
        if(a.n=="Fern")o.GetComponent<MeshFilter>().sharedMesh=forest.Fronds(a);
        o.GetComponent<MeshRenderer>().sharedMaterial=a.isle==0?forest.Surface(kind):
            a.n=="Fern"?fern:ink[a.n.StartsWith("Grass")?1:a.n=="Mistcap"||a.n=="Honeycap"?7:0];
    }
    readonly List<Transform> mills=new List<Transform>();
    readonly List<Transform> clouds=new List<Transform>();
    readonly Transform[] petals=new Transform[90];
    internal readonly ForestFriends friends=new ForestFriends();
    readonly ForestFriends.Body[] birds=new ForestFriends.Body[14];
    readonly Transform[] seeds,halos;
    public readonly Chart chart;
    readonly Mesh quad;
    readonly Material glow,shadow;
    readonly WoodLife life;
    internal IslandSound Sound {get=>life.Sound; set=>life.Sound=value;}
    GroveLighting grove;
    readonly IslandDetail detail;
    int shownSeeds=-1;
    bool petalsVisible=true;
    readonly WaterGarden[] gardens;
    internal readonly MeshCollider[] groundHulls;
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
                    if(budget<=0)throw new InvalidOperationException("Blocked trail "+island+"/"+j+
                        " near "+pos+" heading to "+sites[j]+" with range "+range);
                    var direction=sites[j]-pos;direction.y=0;
                    motor.pilot=direction.normalized;
                    pos=motor.Glide(motor.pilot*6,.05f,false,false,ref grounded,ref up);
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
                    for(int n=0;n<20;n++)p=motor.Glide(d*6,.05f,false,false,ref grounded,ref up);
                    if(Vector3.Dot(p-start,d)>5.4f && p.y>-80)exits++;
                    var ray=(d+Vector3.up*.24f).normalized;
                    if(IslandContact.Reach(q+Vector3.up*1.6f,ray,11,.21f)>=6)views++;
                }
            }
            HerbGarden.CheckSpots(this,i,used);
            CheckTrail(motor,i,used);
            Debug.Log("Shore "+i+" open exits "+exits+"/144, camera "+views+"/144");
            if(exits<115 || views<115)throw new InvalidOperationException("Crowded shore "+i);
        }
        // The bare terrain can be clear while a wide, furnished instrument
        // traps a player turning away from it at the interaction boundary.
        using var shore=new ShoreKin();
        foreach(var story in new[]{new RainStory(),new RainStory(false,255,memory:4)}){
            for(int i=0;i<=HiddenCove.Index;i++){
                shore.Bind(this,i,story);
                Physics.SyncTransforms();
                CheckTrail(motor,i,shore.Sites);
            }
        }
        Debug.Log("Shore furnishings passed: 7 islands before and after restoration at both interaction ranges");
    }
    public void CheckGardens(){
        foreach(var garden in gardens)garden.Validate();
    }
#endif
    public Vector3 GardenCenter(int index)=>gardens[index].Center;
    public readonly MeadowWake wake=new MeadowWake();
    public readonly IslandPools pools;
    internal readonly BranchFlight canopy=new BranchFlight();
    internal readonly IslandWoods trees;
    internal readonly TrailBeacons beacons;
    internal readonly WildPlaces wild;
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
        chart.rim=RimSurface.Layout(chart);
        foreach(var rim in chart.rim)rim.Bake(shapes,contact);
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
                if(ForestFriends.Species(name)>=0)continue;
                if(name=="Cloud"){
                    shapes.Add(name,LowCloud.Shape(p));
                    continue;
                }
                if(name.StartsWith("Grass",StringComparison.Ordinal)){
                    grass.Add((name,p,c,t));continue;
                }
                // Mainland cliff meshes retain the exported seam.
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
            if(i==3){
                ink[i]=new Material(Resources.Load<Shader>("LowCloud")){enableInstancing=true};
                continue;
            }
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
        trees.RootRims(chart);
        contact.Build(chart.props,null,a=>trees.Owns(a)?trees.Collision(a):
            a.n=="Elder"&&a.isle==0?forest.Solid(a):null,(a,c)=>trees.Register(a,c,canopy),trees.paths.Blocked);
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
            if(a.isle<0)trees.BindRim(a,o);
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
            if(a.n=="Cloud"){
                WildAtlas.CloudShelf(chart,a,o);
                clouds.Add(o);cloudOrigins.Add(a);
            }
        }
        int l=chart.seeds.Length;seeds=new Transform[l];halos=new Transform[l];
        for(int k=0;k<l;k++) {
            seeds[k]=Part("Seed",null,chart.seeds[k].P);
            halos[k]=Panel(false);halos[k].localScale=Vector3.one*(k<3?1.9f:3.8f);
        }
        life=new WoodLife(this);
        sky=new SkyIslands();
        beacons=new TrailBeacons(chart);
        Physics.SyncTransforms();
        stories=new IslandStories(this);
        gardens=new WaterGarden[chart.islands.Length];
        groundHulls=new MeshCollider[gardens.Length];
        for(int i=0;i<gardens.Length;i++){
            groundHulls[i]=contact.Field(i);
            gardens[i]=new WaterGarden(this,i,groundHulls[i]);
        }
        Physics.SyncTransforms();
        wild=new WildPlaces(this);
        wild.residents=life.Settle(wild.atlas);
        for(int j=0;j<birds.Length;j++)birds[j]=friends.Spawn(3,Vector3.zero);
        for(int j=0;j<petals.Length;j++)petals[j]=Part("Petal",null,Vector3.zero);
    }
    public Transform Part(string n,Transform parent,Vector3 pos){
        int species=ForestFriends.Species(n);
        if(species>=0){
            var tr=friends.Spawn(species,pos).root;tr.SetParent(parent,false);return tr;
        }
        int kind=n.StartsWith("Grass")?1:n=="Elder"?2:n=="Cloud"?3:n=="Seed"?4:
            n=="Lumen"||n=="BreezeHead"||n=="Petals"||n=="Folded"||n.StartsWith("Sleeve")||
            n.StartsWith("Elbow")||n.StartsWith("Palm")||n.StartsWith("Step")||n.StartsWith("Calf")||n.StartsWith("Bare")?5:n.StartsWith("Veil")?6:
            n=="Honeycap"||n=="Mistcap"?7:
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
            n=="Honeycap" || n=="Mistcap";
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
    internal readonly SkyIslands sky;
    internal float? villageDusk;
    public void Step(float t,Transform cam,Vector3 p,int mask,int onIsland) {
        // The seventh shore uses HiddenCove terrain. Echo cave transitions
        // can pass its story index, which has no mainland wildlife bank.
        if(onIsland>=chart.islands.Length)onIsland=-1;
        sky.Follow(p);
        sky.TurnMill(p,t,wake.Guest(out var visitorFeet)?visitorFeet:(Vector3?)null);
        int visible=IslandWeather.Nearby(chart,p,onIsland);
        detail.Tick(p,visible,cam.position);
        foreach(var rim in chart.rim)foreach(var tree in rim.grove)tree.Show(trees,cam.position);
        beacons.Step(t,p,wake,Sound);
        wild.Step(cam,p,wake,t,Sound);
        Shader.SetGlobalFloat("_SkyClock",t);
        Shader.SetGlobalFloat("_Dusk",villageDusk??(.5f-.5f*Mathf.Cos(t*.021f)));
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
        if(!grove){
            grove=cam.gameObject.AddComponent<GroveLighting>();
            SilkFinish.Attach(cam.gameObject);
        }
        grove.Illuminate(visible,woods,presence);
        // The wildlife still belongs to its island. Fade it out before the
        // movement state changes; never allow a flight to trigger a story.
        float wildlife=onIsland<0?0:Mathf.SmoothStep(0,1,Mathf.InverseLerp(14,6,p.y-chart.islands[onIsland].Floor(p)));
        life.Tick(t,cam,p,presence*wildlife,onIsland,vista);
        foreach(var m in mills){
            m.localRotation=Quaternion.Euler(0,m.position.x<0?-12:0,t*13);
            if((m.position-p).sqrMagnitude<400)Sound?.Play(IslandSound.Fx.Axle,m.position,.087f,24,6.92f,.78f);
        }
        int idx=0;
        foreach(var a in cloudOrigins){
            clouds[idx++].position=a.P+Vector3.right*(5*Mathf.Sin(.031f*t+a.z));
        }
        for(int k=0;k<seeds.Length;k++) {
            bool live=(mask&(1<<k))==0;
            if(mask!=shownSeeds){
                seeds[k].gameObject.SetActive(live);halos[k].gameObject.SetActive(live);
            }
            if(!live)continue;
            var q=chart.seeds[k].P+Vector3.up*(.18f*Mathf.Sin(2*t+k));
            seeds[k].SetPositionAndRotation(q,Quaternion.Euler(0,t*53,0));
            halos[k].SetPositionAndRotation(q,cam.rotation);
        }
        shownSeeds=mask;
        for(int i=0;i<birds.Length;i++) {
            var day=Habits?.Get(InkId.Of(InkId.Flight,0,i),AnimalKind.Swift);
            float flight=day?.travel??t;
            float angle=flight*.14f+i*.093f+i/5*2.3f;
            float radius=30+(i%5)*2.3f;
            var q=new Vector3(radius*Mathf.Sin(angle),13+i%5+1.7f*Mathf.Sin(2*angle),18+radius*Mathf.Cos(angle));
            var velocity=new Vector3(radius*Mathf.Cos(angle),3.4f*Mathf.Cos(2*angle),-radius*Mathf.Sin(angle));
            if(day!=null)q=day.Drift(q,p,1.11f);
            var bank=Quaternion.Euler(day?.Nod??0,0,9+8*Mathf.Sin(flight+i)+(day?.Tilt??0));
            birds[i].root.SetPositionAndRotation(q,Quaternion.LookRotation(velocity)*bank);
            birds[i].Pose(flight+i*.419f,0,0,(q-cam.position).sqrMagnitude,day?.Shape??default);
            day?.Show(Habits,birds[i].root,0,.221f,"雨燕");
            if((q-p).sqrMagnitude<900){
                Sound?.Play(IslandSound.Fx.Swift,q,.2f,35,7.5f);
                if((q-p).sqrMagnitude<56)Sound?.Play(IslandSound.Fx.Flap,q,.18f,13,1.42f);
            }
        }
        float shower=visible==1 || visible==3?VistaFade.Coast(this,visible,p):0;
        bool falling=shower>0;
        if(falling!=petalsVisible){
            foreach(var petal in petals)petal.gameObject.SetActive(falling);
            petalsVisible=falling;
        }
        if(!falling)return;
        var lens=cam.position;
        var axis=cam.forward;
        for(int i=0;i<petals.Length;i++) {
            float x=Mathf.Repeat(37.21f*i+t*1.05f-p.x,26)-13+p.x;
            float z=Mathf.Repeat(53.77f*i-p.z+.6f*Mathf.Sin(t+i),26)-13+p.z;
            float y=Mathf.Repeat(17.21f*i-.72f*t-p.y,12)-3+p.y;
            var point=new Vector3(x,y,z);
            petals[i].SetPositionAndRotation(point,Quaternion.Euler(43*i,60*t+i,54*t));
            // Ease foreground petals out of a close portrait. Keep the
            // surrounding fall and each petal's original flight path intact.
            var delta=point-lens;
            float along=Mathf.Max(0,Vector3.Dot(delta,axis));
            float gap=(delta-axis*along).sqrMagnitude;
            float open=Mathf.Max(Mathf.InverseLerp(.16f,.57f,gap),Mathf.InverseLerp(2.41f,3.39f,along));
            // Retire a petal before its periodic coordinate wraps. A
            // circling player sees a continuous shower, even from above.
            var q=point-p;
            float fringe=Mathf.Max(Mathf.Abs(q.x),Mathf.Abs(q.z));
            float wrap=(1-VistaFade.Rise(10,13,fringe))*(1-VistaFade.Rise(4.75f,6,Mathf.Abs(q.y-3)));
            float size=Mathf.Max(.001f,shower*wrap*Mathf.SmoothStep(0,1,open));
            if(size<1 || petals[i].localScale.x<1)petals[i].localScale=Vector3.one*size;
        }
    }
}
