using System;
using UnityEngine;
using static UnityEngine.Mathf;

// Fixed local coordinates measured on the collision mesh by CacheSurvey.
// X/Z are metres relative to each island, Y is the yaw of the uphill niche.
internal sealed class CacheField : IDisposable {
    static readonly Vector3[] Marks={
        new Vector3(-14.791f,127.829f,-3.402f),
        new Vector3(-46.377f,-140.131f,-124.881f),
        new Vector3(-44.558f,78.287f,129.959f),
        new Vector3(158.271f,-113.231f,16.789f),
        new Vector3(-121.145f,-159.854f,62.964f),
        new Vector3(-9.850f,34.907f,-38.592f),
        new Vector3(-52.862f,60.954f,-17.714f),
        new Vector3(71.554f,-3.395f,58.621f),
        new Vector3(-29.108f,-87.880f,-119.880f),
        new Vector3(-105.123f,-11.487f,-0.651f),
        new Vector3(-11.965f,148.048f,-10.731f),
        new Vector3(-108.176f,3.212f,27.294f),
        new Vector3(-94.469f,-137.647f,-103.629f),
        new Vector3(105.901f,159.425f,14.300f),
        new Vector3(-12.738f,-100.102f,-147.523f),
        new Vector3(-9.211f,29.315f,-40.880f),
        new Vector3(-75.347f,-76.711f,-54.625f),
        new Vector3(-53.766f,175.576f,76.222f),
        new Vector3(13.561f,-24.254f,-73.690f),
        new Vector3(111.639f,150.712f,33.994f),
        new Vector3(9.684f,-39.757f,-33.397f),
        new Vector3(-47.788f,-13.331f,-54.354f),
        new Vector3(-20.426f,93.639f,-93.411f),
        new Vector3(53.987f,-106.581f,-35.556f),
        new Vector3(13.724f,-90.680f,105.538f),
        new Vector3(-13.682f,125.466f,-16.089f),
        new Vector3(49.531f,-163.152f,49.443f),
        new Vector3(-86.494f,70.062f,-50.940f),
        new Vector3(-36.933f,86.176f,76.259f),
        new Vector3(16.452f,-5.626f,-99.332f),
        new Vector3(-15.014f,117.838f,-10.071f),
        new Vector3(60.038f,18.515f,-19.765f),
        new Vector3(-74.836f,7.502f,14.830f),
        new Vector3(67.522f,-105.729f,11.104f),
        new Vector3(-80.891f,-109.215f,-58.120f),
    };
    internal static Vector3 Site(Meadow world,int island,int slot){
        var row=Marks[island*DewLedger.CacheCount+slot];
        var area=world.wild.atlas.regions[island];
        var q=area.origin+new Vector3(row.x,0,row.z);
        q.y=area.Surface(q);
        return q;
    }
    internal static Quaternion Facing(int island,int slot)=>
        Quaternion.Euler(0,Marks[island*DewLedger.CacheCount+slot].y,0);
    // Slots 3 and 4 are permanent. Consume the vegetation rolls first and
    // reserve their approach in both the visual atlas and the collision atlas.
    internal static bool InEntrance(int island,Vector3 local,bool tall){
        for(int slot=3;slot<=4;slot++){
            var mark=Marks[island*DewLedger.CacheCount+slot];
            float dx=local.x-mark.x,dz=local.z-mark.z;
            if(dx*dx+dz*dz>225)continue;
            float yaw=mark.y*Deg2Rad,c=Cos(yaw),s=Sin(yaw);
            float x=dx*c-dz*s,z=dx*s+dz*c;
            float length=(slot==3?6.65f:7.75f)+(tall?3.25f:1.24f);
            float r=tall?2.94f:1.43f;
            z-=Clamp(z,-.94f,length);
            if(x*x+z*z<r*r)return true;
        }
        return false;
    }
    internal sealed class Box {
        internal Transform root,lid,seal,glint;
        internal Vector3 Foot=>root.position;
        internal Vector3 Latch=>root.TransformPoint(new Vector3(0,.61f,.59f));
        internal bool Cave;
        internal Vector3 Mouth;
        internal Vector3 TrailEnd=>Cave?Mouth:Foot+root.forward*2.05f;
        internal bool Inside(Vector3 feet){
            var q=root.InverseTransformPoint(feet);
            return q.z>=-1.95f && q.z<=(Mouth-Foot).magnitude && Abs(q.x)<2.6f && Abs(q.y)<3 && CanSee(feet);
        }
        internal Mesh display,solid;
        internal float angle;
        // The idle glide retains up to 1.06 m above the local soil. On a
        // sloping doorstep that soil may sit above the centre of the chest.
        internal const float HoverLimit=1.72f;
        internal bool Faces(Vector3 p){
            var q=root.InverseTransformPoint(p);
            // A side approach is safe outside the lid sweep, up to the hinge line.
            return (q.z>=.78f || q.z>=-.15f && Abs(q.x)>=1.3f) && q.y>=-1.15f && q.y<=HoverLimit;
        }
        internal bool SwingClear(Vector3? guest){
            if(!guest.HasValue)return true;
            var q=root.InverseTransformPoint(guest.Value);
            return Abs(q.x)>1.24f || q.z< -1.64f || q.z>.915f || q.y>1.86f || q.y< -1.55f;
        }
        internal bool CanSee(Vector3 p){
            var head=p+Vector3.up*1.04f;
            var to=Latch-head;
            return to.sqrMagnitude<.001f || !Physics.Raycast(head,to.normalized,to.magnitude-.064f,
                IslandContact.Obstacles,QueryTriggerInteraction.Ignore);
        }
        internal void SetLid(float f){
            angle=f;
            lid.localRotation=Quaternion.Euler(-103*f,0,0);
        }
        internal void Release(){
            DewCraft.Release(root);
            IslandResources.Free(display);
            IslandResources.Free(solid);
        }
    }
    internal int Island {get;private set;}=-1;
    internal readonly Box[] boxes=new Box[DewLedger.CacheCount];
    // A hollow is narrower than two columns of the outdoor path grid.
    // Leave along its surveyed aisle before planning across the island.
    internal bool ExitStep(Vector3 feet,Vector3 destination,out Vector3 step){
        step=destination;
        for(int j=3;j<boxes.Length;j++){
            var box=boxes[j];
            if((feet-box.Foot).sqrMagnitude>110 || (destination-box.Mouth).sqrMagnitude<.25f ||
                !box.Inside(feet))continue;
            var exit=box.Mouth+box.root.forward*.65f;
            var d=exit-feet;
            d.y=0;
            if(d.sqrMagnitude<1.18f*1.18f)continue;
            step=Vector3.Lerp(feet,exit,Min(1,2.9f/d.magnitude));
            return true;
        }
        return false;
    }
    // The largest payout is the 16-coin cave plus the final 8-coin bonus.
    readonly Transform[] drops=new Transform[24];
    int coins;
    Material finish,rock;
    readonly Box[] cliffs=new Box[14];
    internal Box Cliff(int island,int slot)=>cliffs[island*2+slot-3];
    // Permanent geography. Bake at loading time, before any shot of land.
    // Only a small set of lids, coins and pickups is pooled by shore.
    internal void Survey(Meadow world,DewCraft art){
        if(rock)return;
        rock=new Material(Resources.Load<Shader>("MountainCache"));
        rock.SetFloat("_Cliff",1);
        for(int island=0;island<world.wild.atlas.regions.Length;island++)
        for(int slot=3;slot<=4;slot++){
            var site=Site(world,island,slot);
            float floor=IslandContact.Surface(site,1.34f);
            if(Abs(site.y-floor)<.84f)site.y=floor;
            var root=new GameObject((slot==3?"菌岩洞":"晶岩洞")+" · "+island).transform;
            root.SetParent(art.root,false);
            root.SetPositionAndRotation(site,Facing(island,slot));
            var cave=cliffs[island*2+slot-3]=new Box{root=root,Cave=true};
            BuildBed(cave,world.wild.atlas.regions[island],island,slot);
        }
        Physics.SyncTransforms();
    }
    void BuildBed(Box item,WildAtlas.Region region,int island,int slot){
        var root=item.root;
        var site=item.Foot;
        var spin=root.rotation;
        Vector3 Above(float x,float z){
            var p=site+spin*new Vector3(x,0,z);
            p.y=region.Surface(p);
            return p;
        }
        item.Mouth=item.Cave?Above(0,slot==3?6.65f:7.75f):site;
        var ground=new ForestMesh(2059+131*island+slot);
        var lamps=item.Cave?new MaterialPropertyBlock():null;
        if(item.Cave)MountainHollow.Shape(ground,island,slot,(x,z)=>Above(x,z).y-site.y,lamps);
        MountainHollow.Bed(ground,island,slot);
        var go=root.gameObject;
        go.layer=IslandContact.Layer;
        item.solid=ground.Bake("山岩与托座",true);
        item.display=ground.Bake("岩龛与草木");
        go.AddComponent<MeshCollider>().sharedMesh=item.solid;
        go.AddComponent<MeshFilter>().sharedMesh=item.display;
        var stone=go.AddComponent<MeshRenderer>();
        stone.sharedMaterial=item.Cave?rock:finish;
        if(lamps!=null)stone.SetPropertyBlock(lamps);
    }
    BriarField cover;
    Transform group;
    WildAtlas.Region built;
    int opening=-1;
    float age;
    internal bool Animating=>opening>=0;
    internal bool ShowingReward(Vector3 feet)=>Animating && (boxes[opening].Foot-feet).sqrMagnitude<36;
    internal int InFrame(DewLedger book,Vector3 feet){
        int slot=ShowingReward(feet)?opening:Nearby(book,feet);
        if(slot<0)return -1;
        var box=boxes[slot];
        return box.Faces(feet) && (box.Foot-feet).sqrMagnitude<3.2f*3.2f?slot:-1;
    }
    static readonly Vector3 Y=Vector3.up;
    static readonly int CacheFoot=Shader.PropertyToID("_CacheFoot"),CacheAxis=Shader.PropertyToID("_CacheAxis");
    int lit=-1;
    void BedLight(Vector3 feet){
        int nearest=-1;
        float d2=36*36;
        for(int i=0;i<boxes.Length;i++){
            float d=(boxes[i].Foot-feet).sqrMagnitude;
            if(d>=d2)continue;
            d2=d;nearest=i;
        }
        if(nearest<0){
            if(lit>=0)Shader.SetGlobalVector(CacheFoot,Vector4.zero);
            lit=-1;
            return;
        }
        var box=boxes[nearest];
        var p=box.Foot;
        if(lit!=nearest){
            var v=box.Mouth-p;
            float span=Sqrt(v.x*v.x+v.z*v.z);
            Shader.SetGlobalVector(CacheAxis,span<.01f?Vector4.zero:new Vector4(v.x/span,v.y/span,v.z/span,span));
            lit=nearest;
        }
        Shader.SetGlobalVector(CacheFoot,new Vector4(p.x,p.y,p.z,1-InverseLerp(25*25,36*36,d2)));
    }
    internal void Bind(Meadow world,DewCraft art,DewLedger ledger,int island){
        if(Island==island)return;
        if(island<0 || island>HiddenCove.Index){
            if(Island>=0)Hide();
            return;
        }
        var region=world.wild.atlas.regions[island];
        // A dive or a cloud crossing can return to this very shore. Keep
        // one inactive field and its cooked colliders, never two islands.
        if(group && group.parent==art.root && built==region){
            Island=island;
            for(int i=0;i<boxes.Length;i++)ResetBox(ledger,i);
            group.gameObject.SetActive(true);
            cover=world.wild.field;
            cover.MakeRoom(region,boxes);
            Physics.SyncTransforms();
            return;
        }
        Clear();
        Survey(world,art);
        Island=island;
        built=region;
        if(!finish)finish=new Material(Resources.Load<Shader>("MountainCache"));
        group=new GameObject("雨后寻珍").transform;
        group.SetParent(art.root,false);
        for(int slot=0;slot<boxes.Length;slot++){
            var site=Site(world,island,slot);
            float y=IslandContact.Surface(site,1.34f);
            if(Abs(site.y-y)<.84f)site.y=y;
            var spin=Facing(island,slot);
            var root=new GameObject(DewLedger.CacheTitles[slot]).transform;
            root.SetParent(group,false);
            root.SetPositionAndRotation(site,spin);
            var item=boxes[slot]=new Box{root=root,Cave=slot>=3};
            if(item.Cave){
                // The treasure may sleep, but it cannot take the mountainside with it.
                var door=Cliff(island,slot);
                root.SetPositionAndRotation(door.Foot,door.root.rotation);
                item.Mouth=door.Mouth;
            }else BuildBed(item,region,island,slot);
            bool fine=slot==2 || slot==4;
            string key="匣 "+island+(fine?" 锦":" 松");
            Transform Piece(string name,Action<ForestMesh> build,Vector3 at,bool solid){
                var tr=art.Make(name,root,build,at,finish:finish);
                if(solid){
                    tr.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.TwoSided;
                    tr.gameObject.layer=IslandContact.Layer;
                }
                return tr;
            }
            var body=Piece(key,m=>CacheArt.Base(m,island,fine),Y*CacheArt.BodyLift,true);
            var bottom=body.gameObject.AddComponent<BoxCollider>();
            bottom.size=new Vector3(1.52f,.68f,.978f);bottom.center=Y*.34f;
            item.lid=Piece(key+" 盖",m=>CacheArt.Lid(m,island,fine),new Vector3(0,.773f,-.458f),true);
            // Step the collider to match the barrel instead of blocking
            // the space between the curved lid and the open chest.
            var rim=item.lid.gameObject.AddComponent<BoxCollider>();
            rim.size=new Vector3(1.53f,.208f,.95f);
            rim.center=new Vector3(0,.087f,.458f);
            var crown=item.lid.gameObject.AddComponent<BoxCollider>();
            crown.size=new Vector3(1.48f,.18f,.715f);
            crown.center=new Vector3(0,.28f,.458f);
            item.seal=Piece("花扣 "+island,m=>CacheArt.Seal(m,island),Y*CacheArt.BodyLift,false);
            item.glint=Piece("雨露星光",CacheArt.Spark,Y*1.38f,false);
            ResetBox(ledger,slot);
        }
        cover=world.wild.field;
        cover.MakeRoom(region,boxes);
        for(int i=0;i<drops.Length;i++){
            drops[i]=art.Make("金雨露",group,CacheArt.Coin,finish:finish);
            drops[i].gameObject.SetActive(false);
        }
        Physics.SyncTransforms();
    }
    void ResetBox(DewLedger ledger,int slot){
        var item=boxes[slot];
        bool fresh=ledger.CacheAvailable(Island,slot);
        item.SetLid(fresh?0:1);
        item.seal.gameObject.SetActive(fresh);
        item.glint.gameObject.SetActive(false);
    }
    internal void Open(int slot,int paid){
        if(opening>=0)foreach(var drop in drops)drop.gameObject.SetActive(false);
        opening=slot;age=0;coins=Min(paid,drops.Length);
        var item=boxes[slot];
        item.seal.gameObject.SetActive(false);
        item.glint.gameObject.SetActive(false);
        Pour(item,item.Foot);
    }
    // Two rows, up to three layers. Lift the top coins first and keep
    // the others on the insert until their turn to leave the chest.
    void Pour(Box box,Vector3 feet){
        int columns=Min(4,(coins+1)/2);
        for(int j=0;j<coins;j++){
            var tr=drops[j];
            float u=Clamp01((age-.38f-.35f*j/Max(1,coins-1))/.76f);
            bool lit=u<1;
            if(lit!=tr.gameObject.activeSelf)tr.gameObject.SetActive(lit);
            if(!lit)continue;
            int k=coins-1-j;
            float height=CacheArt.BodyLift+CacheArt.InsertTop+CacheArt.CoinHeight*(.5f+k/8);
            var seat=new Vector3((k/2%columns-(columns-1)*.5f)*.287f,height,k%2==0?-.151f:.151f);
            var start=box.root.TransformPoint(seat);
            var lift=new Vector3(.56f*Sin(j*2.4f),1.19f+.13f*(j%3),.25f+.19f*Cos(j*2.4f));
            tr.position=Vector3.Lerp(start,feet+Y*1.19f,u*u)+box.root.rotation*lift*Sin(u*PI);
            tr.rotation=box.root.rotation*Quaternion.Euler(SmoothStep(-90,-17,u*4),540*u+53*j,26*Sin(PI*u));
            tr.localScale=Vector3.one*SmoothStep(0,1,(1-u)*4);
        }
    }
    internal int Nearby(DewLedger ledger,Vector3 feet){
        if(Island<0)return -1;
        for(int i=0;i<boxes.Length;i++){
            var d=feet-boxes[i].Foot;
            if(d.sqrMagnitude<=2.78f*2.78f && boxes[i].angle==0 && ledger.CacheAvailable(Island,i) &&
               d.y>=-1.42f && d.y<=Box.HoverLimit && boxes[i].CanSee(feet))return i;
        }
        return -1;
    }
    internal int Discover(DewLedger book,Vector3 feet,Camera lens){
        if(Island<0 || book.seenBoxes[Island]==DewLedger.FullShore)return -1;
        for(int slot=0;slot<boxes.Length;slot++){
            int bit=1<<slot;
            if((book.seenBoxes[Island]&bit)!=0)continue;
            var at=boxes[slot].Foot;
            if((at-feet).sqrMagnitude>16*16)continue;
            var glow=at+Y*1.38f;
            var v=lens.WorldToViewportPoint(glow);
            if(v.z<=lens.nearClipPlane || v.x<.02f || v.x>.98f || v.y<.03f || v.y>.97f)continue;
            // An orbit can look over a ledge which is opaque at head level.
            // The player and the camera both need a line to the star.
            if(Physics.Linecast(feet+Y*1.12f,glow,IslandContact.Obstacles,QueryTriggerInteraction.Ignore) ||
               Physics.Linecast(lens.transform.position,glow,IslandContact.Obstacles,QueryTriggerInteraction.Ignore))continue;
            book.seenBoxes[Island]|=bit;
            return slot;
        }
        return -1;
    }
    internal void Tick(DewLedger ledger,float t,float dt,Vector3 feet,Vector3 eye,Vector3? guest){
        if(Island<0)return;
        BedLight(feet);
        bool moved=false;
        for(int i=0;i<boxes.Length;i++){
            var box=boxes[i];
            if(opening==i)continue;
            bool live=ledger.CacheAvailable(Island,i);
            // Reloading another site is always distant, but a companion
            // may be sitting on it. Do not close the lid through anyone.
            // A blocked lid can finish later, even if the player has
            // already gone on to open another box on this island.
            float goal=live?0:1;
            if(box.angle!=goal && box.SwingClear(guest) && box.SwingClear(feet)){
                box.SetLid(MoveTowards(box.angle,goal,dt*1.9f));
                moved=true;
            }
            live&=box.angle==0;
            if(live!=box.seal.gameObject.activeSelf)box.seal.gameObject.SetActive(live);
            float distance=(box.Foot-feet).sqrMagnitude;
            float gleam=live?ShoreGrowth.Gleam(distance):0;
            bool shine=gleam>0;
            if(shine!=box.glint.gameObject.activeSelf)box.glint.gameObject.SetActive(shine);
            if(!shine)continue;
            float pulse=.5f+.5f*Cos(3.1f*t+3.33f*i);
            var star=box.glint;
            star.localPosition=Y*(1.47f+.124f*pulse);
            var axis=eye-star.position;
            if(axis.sqrMagnitude>.0001f)star.rotation=Quaternion.LookRotation(axis)*Quaternion.Euler(0,0,t*48);
            star.localScale=Vector3.one*(gleam*(.079f+.117f*pulse*pulse)*Clamp(Sqrt(distance)*.129f,1,2.46f));
        }
        if(opening>=0){
            var box=boxes[opening];
            // Simulate the lid, the settling of its hinge and the reward
            // separately. Close the ledger transaction before any animation.
            if(age>.68f || box.SwingClear(guest) && box.SwingClear(feet))age+=dt;
            if(box.angle!=1 || age<.76f){
                float f=Clamp01(age/.56f);
                box.SetLid(1-Pow(1-f,3)+.055f*Sin(PI*Clamp01((age-.38f)/.37f)));
                moved=true;
            }
            Pour(box,feet);
            if(age>1.52f){box.SetLid(1);opening=-1;moved=true;}
        }
        if(moved)Physics.SyncTransforms();
    }
    void Hide(){
        if(lit>=0)Shader.SetGlobalVector(CacheFoot,Vector4.zero);
        lit=-1;
        cover?.MakeRoom(null,null);cover=null;
        if(group)group.gameObject.SetActive(false);
        if(opening>=0)foreach(var drop in drops)if(drop)drop.gameObject.SetActive(false);
        opening=Island=-1;
    }
    void Clear(){
        Hide();
        if(built==null)return;
        foreach(var box in boxes)box?.Release();
        DewCraft.Release(group);group=null;built=null;
        Array.Clear(boxes,0,boxes.Length);
        Array.Clear(drops,0,drops.Length);
    }
    public void Dispose(){
        Clear();
        for(int j=0;j<cliffs.Length;j++){cliffs[j]?.Release();cliffs[j]=null;}
        IslandResources.Free(rock);rock=null;
        IslandResources.Free(finish);finish=null;
    }
}
