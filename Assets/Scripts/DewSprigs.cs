using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;

// Each blade has a turned rim, a centre crease and its own colour ramp.
// A single shared mesh carries the foliage, stems, petals and ripe marker.
internal sealed partial class ForestMesh {
    internal void HerbBlade(Vector3 at,Vector3 span,Vector3 side,Vector3 bow,Color baseColor,Color tipColor,bool petal=false){
        var axis=side.normalized;
        float width=side.magnitude;
        for(int row=0;row<=4;row++){
            float t=row*.25f;
            float s=4*t*(1-t);
            var mid=at+span*t+bow*s;
            var normal=FacetNormal(span+bow*(4-8*t),side);
            if(Vector3.Dot(normal,Vector3.Cross(span,side))<0)normal=-normal;
            float breadth=petal?(row switch{0=>.14f,1=>.52f,2=>.91f,3=>1,_=>.43f}):
                (row switch{0=>.1f,1=>.78f,2=>1,3=>.62f,_=>.025f});
            for(int col=-1;col<=1;col++){
                float edge=Abs(col);
                var q=mid+side*(col*breadth)+normal*(edge*width*breadth*(petal?.32f:.19f));
                if(petal && row==4)q-=span*(edge*.114f);
                var n=(normal-axis*(col*.31f)).normalized;
                Color c=Color.Lerp(baseColor,tipColor,t)*(1+edge*(petal?.07f:-.09f));
                int v=Point(q,n,c,petal?4:1);
                grain[v]=new Vector2(col,t);
                if(row==0 || col<0)continue;
                Face(v-4,v-1,v,false);Face(v-4,v,v-3,false);
            }
        }
    }
}

internal sealed partial class DewCraft {
    Material sprigPaint;
    public Transform GrowSprig(int id){
        if(!sprigPaint)sprigPaint=new Material(Resources.Load<Shader>("DewSprig"));
        return Make("药草 · "+DewLedger.Herbs[id],root,m=>{
            var pigment=C(DewLedger.Petal[id]);
            float height=id==1?.86f:id==2?1.13f:id==3?.78f:.77f;
            for(int j=0;j<15;j++){
                var d=Rad(j*2.399963f);
                float size=m.Range(.81f,1.06f);
                var tip=(d*Lerp(.51f,.16f,j/14f)+Y*Lerp(.14f,.48f,j/14f))*size;
                var normal=Vector3.Cross(Y,d)*m.Range(.052f,.113f);
                m.HerbBlade(-Y*.066f,tip,normal,Y*.084f-d*.054f,C(0x194331),Color.Lerp(Leaf,Mint,m.Range(.03f,.56f)));
            }
            for(int i=0;i<4;i++){
                var side=Rad(i*2.399963f+.7f);
                var cross=Vector3.Cross(Y,side);
                float size=1-.084f*i;
                var cap=side*(i==0?.042f:id==3?.35f:.244f)+Y*height*(1-i*.121f);
                var before=-Y*.077f;
                int count=id==3?11:6;
                for(int seg=1;seg<=count;seg++){
                    float t=(float)seg/count;
                    var joint=cap*t+side*((id==3?-.052f:.056f)*Sin(t*PI));
                    m.Tube(before,joint,.015f,.012f,Color.Lerp(Tile,Leaf,t),7,2,false);
                    if(id==3 && seg>=3){
                        // Feathering alternates on the curved rib. Keep a
                        // few beads at the tips instead of a continuous bar.
                        float edge=Sin((t-.17f)*PI/.91f);
                        for(int k=-1;k<=1;k+=2){
                            var root=k<0?joint:Vector3.Lerp(before,joint,.45f);
                            var span=cross*(k*(.054f+.166f*edge)*size)+Y*(.068f+edge*.045f)+side*.067f;
                            var width=Vector3.Cross(Y,span).normalized*(.032f+edge*.023f);
                            m.HerbBlade(root,span,width,Y*.027f,C(0x116960),Color.Lerp(pigment,C(0xc5fff0),t*.49f));
                            if((seg+2*i+k)%6==0)m.Oval(root+span,Y*.006f+Vector3.one*.017f,C(0xbffff6),5,7,4);
                        }
                    }else if(id!=3 && (seg==2 || seg==3)){
                        var across=cross*(seg==2?1:-1);
                        var span=across*.195f+side*.079f+Y*.117f;
                        m.HerbBlade(joint,span,Vector3.Cross(Y,span).normalized*.073f,Y*.042f,Tile,Mint);
                    }
                    before=joint;
                }
                if(id==0){
                    for(int ring=0;ring<2;ring++){
                        int petals=ring==0?8:6;
                        for(int j=0;j<petals;j++){
                            var d=Rad(2*PI*j/petals+.38f*ring+i*.34f);
                            var span=d*(ring==0?.168f:.108f)+Y*((ring==0?.032f:.092f)+.014f*Sin(3.3f*j));
                            var half=Vector3.Cross(Y,d)*(ring==0?.081f:.058f);
                            m.HerbBlade(cap,size*span,half*size,-Y*(ring==0?.015f:.026f),
                                ring==0?C(0x9b204f):C(0xd53962),ring==0?pigment:C(0xffbfb4),true);
                        }
                    }
                    var heart=cap+Y*.049f*size;
                    m.Oval(heart,V(.051f,.036f,.051f)*size,Gold,3,10,5);
                    for(int j=0;j<7;j++){
                        var tip=heart+(Rad(j*.898f)*.046f+Y*.041f)*size;
                        m.Tube(heart,tip,.005f,.003f,Gold,5,2,false);
                        m.Oval(tip,Vector3.one*.011f,Pale,3,6,3);
                    }
                }else if(id==1){
                    for(int j=0;j<3;j++){
                        var d=Rad(j*2.0944f+i);
                        var bend=cap+d*.088f+Y*.049f;
                        var top=cap+d*.147f-Y*(.022f+.028f*j);
                        m.Tube(cap,bend,.013f,.009f,Leaf,6,2,false);
                        m.Tube(bend,top,.01f,.008f,Mint,6,2,false);
                        m.Tube(top,top-Y*.098f,.026f,.074f,pigment,12,2,false);
                        for(int k=0;k<6;k++){
                            var outwards=Rad(k*PI/3);
                            m.HerbBlade(top+outwards*.052f-Y*.058f,outwards*.047f-Y*.071f,
                                Vector3.Cross(Y,outwards)*.047f,-outwards*.013f,C(0xf9dfa4),pigment,true);
                        }
                        var bell=top-Y*.156f;
                        m.Tube(top,bell,.005f,.004f,Gold,5,2,false);
                        m.Oval(bell,Vector3.one*.019f,Gold,3,8,4);
                    }
                }else if(id==2){
                    for(int j=0;j<16;j++){
                        var d=Rad(j*2.399963f);
                        float off=.029f+.041f*Sin(j*.2f);
                        var root=cap-Y*(j*.022f);
                        var q=root+d*off;
                        m.HerbBlade(root-Y*.044f,d*(off+.015f)+Y*.096f,Vector3.Cross(Y,d)*.036f,
                            d*.012f,C(0xa65718),pigment,true);
                        m.Oval(q,V(.03f,.049f,.03f),j%4==0?Pale:pigment,2,7,4);
                        m.Tube(q+Y*.02f,q+d*.04f+Y*.108f,.006f,.001f,Gold,5,3,false);
                    }
                }
            }
            var light=Y*(height+.29f);
            m.Oval(light,Vector3.one*.039f,pigment,6,9,6);
            m.Tube(light,light+Y*.088f,.034f,.002f,Pale,7,6,false);
            for(int i=0;i<5;i++)m.Oval(light+Rad(i*2.4f)*.112f-Y*(.047f+.063f*Cos(i*2.4f)),Vector3.one*.012f,Pale,6,6,4);
        },finish:sprigPaint);
    }
}

internal sealed class HerbGarden {
    static readonly int SprigA=Shader.PropertyToID("_SprigA"),SprigB=Shader.PropertyToID("_SprigB");
    public static void ClearShade(){
        Shader.SetGlobalVector(SprigA,Vector4.zero);
        Shader.SetGlobalVector(SprigB,Vector4.zero);
    }
    // Two contacts cover an entire cluster within picking distance.
    // Fade with growth and distance. No separate shadow renderer per plant.
    public void Shade(Vector3 feet){
        float closest=18*18,second=closest;
        Vector4 a=default,b=default;
        for(int j=0;j<Count;j++){
            var q=points[j];
            float d=(q-feet).sqrMagnitude;
            if(d>=second || !visible[j])continue;
            var contact=new Vector4(q.x,q.y,q.z,sprigs[j].localScale.x*(1-InverseLerp(81,324,d)));
            if(d<closest){second=closest;b=a;closest=d;a=contact;}
            else{second=d;b=contact;}
        }
        Shader.SetGlobalVector(SprigA,a);
        Shader.SetGlobalVector(SprigB,b);
    }
    MaterialPropertyBlock beacon;
    readonly float[] shine=new float[DewLedger.FieldSlots];
    readonly MeshRenderer[] views=new MeshRenderer[DewLedger.FieldSlots];
    readonly Transform[] sprigs=new Transform[DewLedger.FieldSlots];
    readonly bool[] visible=new bool[DewLedger.FieldSlots];
    readonly Vector3[][] plots=new Vector3[7][];
    Vector3[] points=new Vector3[DewLedger.FieldSlots];
    internal int Count {get;private set;}
    public int Island {get;private set;}=-1;
    public Vector3 At(int j)=>points[j];
    public int Patch(int j)=>DewLedger.PatchIndex(Island,j);
    // These are fixed in island space so a player can return to a shoot
    // after a flight or a reload. Re-survey via CacheSurvey.Herbs.
    internal static bool OnTrail(int island,Vector3 relative){
        var here=new Vector2(relative.x,relative.z);
        for(int i=0;i<DewLedger.Varieties;i++)
            if((here-Trail[island*DewLedger.Varieties+i]).sqrMagnitude<2.35f*2.35f)return true;
        return false;
    }
    static readonly Vector2[] Trail={
        new Vector2(-37.321f,128.417f),
        new Vector2(146.642f,14.040f),
        new Vector2(-7.502f,-4.677f),
        new Vector2(-53.006f,-128.170f),
        new Vector2(-45.494f,-17.030f),
        new Vector2(67.709f,64.944f),
        new Vector2(-41.435f,-116.518f),
        new Vector2(-3.530f,-34.742f),
        new Vector2(-5.644f,-15.023f),
        new Vector2(-104.822f,33.890f),
        new Vector2(-96.893f,-110.874f),
        new Vector2(107.667f,2.584f),
        new Vector2(6.574f,-64.111f),
        new Vector2(-3.780f,-36.991f),
        new Vector2(-81.254f,-50.168f),
        new Vector2(-56.214f,69.239f),
        new Vector2(-13.257f,-90.769f),
        new Vector2(43.778f,-40.724f),
        new Vector2(2.794f,-30.095f),
        new Vector2(-52.407f,-48.269f),
        new Vector2(44.716f,43.824f),
        new Vector2(-80.981f,-45.651f),
        new Vector2(-24.673f,74.614f),
        new Vector2(-6.557f,-16.796f),
        new Vector2(-10.416f,-15.869f),
        new Vector2(59.502f,-13.347f),
        new Vector2(-72.142f,20.943f),
        new Vector2(58.291f,6.362f),
    };
    Vector3 TrailPlant(Meadow world,int type){
        var region=world.wild.atlas.regions[Island];
        var offset=Trail[Island*DewLedger.Varieties+type];
        var q=region.origin+new Vector3(offset.x,0,offset.y);
        q.y=region.Surface(q);
        float y=IslandContact.Surface(q,1.42f);
        if(Abs(y-q.y)<.72f)q.y=y;
        return q;
    }
    Vector3 Find(Meadow world,Vector3[] sites,int index){
        bool cove=Island==HiddenCove.Index;
        var landing=cove?HiddenCove.Spawn:world.chart.Home(Island);
        bool outer=index>=DewLedger.NearbyPatches;
        var start=landing;
        if(outer){
            var land=cove?null:world.chart.islands[Island];
            var basePoint=cove?HiddenCove.Center:land.P;
            start=basePoint+FarTrails.Point(Island,cove?HiddenCove.Size:land.s,index-DewLedger.NearbyPatches);
        }else if(index>=2)start=sites[index-2];
        const int mask=1<<IslandContact.Layer;
        for(int step=0;step<140;step++){
            float angle=(index==0?1.19f:index==1?1.96f:index*2.73f)+step*2.399963f;
            float radius=outer?2.32f+.23f*(step%13):(index<2?4.3f:3.62f)+.51f*Sqrt(step);
            var q=start+Rad(angle)*radius;
            if(outer && Vector3.Dot(q-start,(start-(cove?HiddenCove.Center:world.chart.islands[Island].P)).normalized)>1.84f)continue;
            if(ShoreVisit.Margin(world.chart,q,Island)>-2.4f || world.pools.At(q)!=null)continue;
            q.y=cove?HiddenCove.Floor(q):world.chart.islands[Island].Floor(q);
            if(!Physics.Raycast(q+Vector3.up*1.42f,Vector3.down,out var hit,3,mask,QueryTriggerInteraction.Ignore) ||
                hit.normal.y<.82f || Abs(hit.point.y-q.y)>.72f)continue;
            q=hit.point;
            if(outer && world.beacons.Nearby(Island,q)==null)continue;
            bool occupied=(q-landing).sqrMagnitude<6.25f;
            for(int j=0;j<index;j++)if((points[j]-q).sqrMagnitude<8.41f)occupied=true;
            for(int j=0;j<sites.Length;j++)if((sites[j]-q).sqrMagnitude<9)occupied=true;
            if(occupied || Physics.CheckCapsule(q+Vector3.up*.87f,q+Vector3.up*1.91f,.65f,mask,QueryTriggerInteraction.Ignore))continue;
            return q;
        }
        // Fall back to the walkable junction if the coast is unusually steep.
        if(outer){
            start.y=cove?HiddenCove.Floor(start):world.chart.islands[Island].Floor(start);
            start.y=IslandContact.Surface(start,1.42f);return start;
        }
        return sites[index];
    }
#if UNITY_EDITOR
    internal static void CheckSpots(Meadow world,int isle,Vector3[] sites){
        var plot=new HerbGarden{Island=isle};
        for(int j=0;j<DewLedger.Patches;j++){
            var q=plot.points[j]=plot.Find(world,sites,j);
            bool outer=j>=DewLedger.NearbyPatches;
            bool blocked=Abs(IslandContact.Surface(q,1.42f)-q.y)>.24f || q.y< -60 || world.pools.At(q)!=null ||
                Physics.CheckCapsule(q+Vector3.up*.87f,q+Vector3.up*1.91f,.65f,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore);
            foreach(var site in sites)if((site-q).sqrMagnitude<8.96f)blocked=true;
            for(int k=0;k<j;k++)if((plot.points[k]-q).sqrMagnitude<8)blocked=true;
            if(blocked || outer && world.beacons.Nearby(isle,q)==null)
                throw new System.InvalidOperationException("Herb patch "+isle+"/"+j+" at "+q+" is obstructed or away from its trail.");
        }
    }
#endif
    // Jitter the paths first, then cover the whole shore. Each island has
    // its own stream and cached layout. Neither harvesting nor the frame
    // order advances Unity's global RNG or moves a regrowing shoot.
    int Scatter(Meadow world,Vector3[] sites){
        var area=world.wild.atlas.regions[Island];
        var rng=new System.Random(57103+Island*7409);
        var boxes=new Vector3[DewLedger.CacheCount];
        for(int k=0;k<boxes.Length;k++)boxes[k]=CacheField.Site(world,Island,k);
        var landing=Island==HiddenCove.Index?HiddenCove.Spawn:world.chart.Home(Island);
        const int mask=1<<IslandContact.Layer;
        float gap=Clamp(area.radius*.074f,6.2f,11.6f);
        bool Clear(Vector3 q,int used,float spacing){
            if(area.Edge(q)<3 || area.Wet(q) || area.Tree(q,1.22f) ||
                WildAtlas.Region.Distance2(q,landing)<25)return false;
            for(int k=0;k<used;k++)
                if(WildAtlas.Region.Distance2(q,points[k])<spacing*spacing)return false;
            for(int k=0;k<boxes.Length;k++)
                if(WildAtlas.Region.Distance2(q,boxes[k])<(k>=3?121:49))return false;
            foreach(var site in sites)if(WildAtlas.Region.Distance2(q,site)<16)return false;
            if(area.Nearest(q)<4.1f || HearthMap.LotDistance(Island,q.x,q.z)<8.5f ||
               area.AlongPath(q,-1.65f))return false;
            foreach(var place in area.sites)
                if(WildAtlas.Region.Distance2(q,place.Door)<9)return false;
            return true;
        }
        bool Crowded(Vector3 q){
            foreach(var cell in area.cells){
                if(cell.bounds.SqrDistance(q)>9)continue;
                foreach(var bush in cell.plants){
                    float clearance=bush.kind switch{
                        WildAtlas.Cover.Grass=>.37f,WildAtlas.Cover.Sapling=>1.95f,
                        WildAtlas.Cover.Deadwood=>1.7f,_=>1.1f
                    };
                    if(WildAtlas.Region.Distance2(q,bush.foot)<clearance*clearance)return true;
                }
            }
            return false;
        }
        int count=DewLedger.TrailSlots;
        for(int patch=0;patch<DewLedger.WildPatches;patch++){
            for(int attempt=0;attempt<160;attempt++){
                float angle=(float)rng.NextDouble()*PI*2;
                float r=(float)rng.NextDouble();
                bool nearPath=patch<32 && attempt<20;
                var origin=nearPath?area.existing[patch%area.existing.Count]:area.origin;
                var q=origin+Rad(angle)*(nearPath?6+12*r:area.radius*1.25f*Sqrt(r));
                if(!Clear(q,count,attempt<60?gap:5.8f))continue;
                q.y=area.Surface(q);
                if(!Physics.Raycast(q+Vector3.up*1.42f,Vector3.down,out var hit,3,mask,QueryTriggerInteraction.Ignore) ||
                    hit.normal.y<.88f || Abs(hit.point.y-q.y)>.5f)continue;
                q=hit.point;
                if(Crowded(q) || Physics.CheckCapsule(q+Vector3.up*.87f,q+Vector3.up*1.91f,
                    .69f,mask,QueryTriggerInteraction.Ignore))continue;
                points[count++]=q;
                break;
            }
        }
        ShoreGrowth.Arrange(area,points,count);
        return count;
    }
    void Bind(Meadow world,ShoreKin company,int shore){
        for(int j=0;j<Count;j++)if(visible[j]){
            sprigs[j].gameObject.SetActive(false);
            visible[j]=false;
        }
        Island=shore;
        if(shore<0){Count=0;return;}
        if(plots[shore]==null){
            var stops=company.Sites;
            if(shore!=company.Island){
                stops=new Vector3[9];
                for(int i=0;i<stops.Length;i++)stops[i]=world.wild.ShoreSite(shore,i);
            }
            points=new Vector3[DewLedger.FieldSlots];
            for(int j=0;j<DewLedger.TrailSlots;j++)
                points[j]=j<DewLedger.Patches?Find(world,stops,j):TrailPlant(world,DewLedger.Species(j));
            int used=Scatter(world,stops);
            if(used<points.Length)System.Array.Resize(ref points,used);
            plots[shore]=points;
        }
        points=plots[shore];
        Count=points.Length;
    }
    public void Step(DewCraft art,DewLedger book,Meadow world,ShoreKin company,int shore,Vector3? viewer=null){
        if(shore!=Island)Bind(world,company,shore);
        // Only the current neighbourhood needs meshes. Every flower,
        // including distant ones, still has its own position and timer.
        for(int j=0;j<Count;j++){
            float range=viewer.HasValue?(points[j]-viewer.Value).sqrMagnitude:0;
            if(range>=60*60 || !viewer.HasValue && j>=DewLedger.TrailSlots){
                if(visible[j]){sprigs[j].gameObject.SetActive(false);visible[j]=false;}
                continue;
            }
            bool arrived=!visible[j];
            var sprig=sprigs[j];
            if(!visible[j]){
                if(!sprig)sprig=sprigs[j]=art.GrowSprig(DewLedger.Species(j));
                sprig.SetPositionAndRotation(points[j],Quaternion.Euler(0,24+131*j,0));
                sprig.gameObject.SetActive(true);visible[j]=true;
            }
            float left=book.shoots[Patch(j)];
            // A mature marker is never tied to a mesh scale threshold.
            // Reveal it after the timer, then fade before pooling the plant.
            float target=left>0?0:ShoreGrowth.Gleam(range);
            if(arrived || shine[j]!=target){
                shine[j]=arrived?target:MoveTowards(shine[j],target,Time.deltaTime*4);
                beacon??=new MaterialPropertyBlock();
                VistaFade.Set(beacon,0,shine[j]);
                if(!views[j])views[j]=sprig.GetComponent<MeshRenderer>();
                views[j].SetPropertyBlock(beacon);
            }
            float size=ShoreGrowth.Size(left);
            if(range>44*44)size*=1-SmoothStep(0,1,InverseLerp(44*44,60*60,range));
            if(Abs(sprig.localScale.x-size)>.0001f)sprig.localScale=Vector3.one*size;
        }
    }
    public int Guide(DewLedger book,Vector3 p,int trail,int last){
        return Guide(book,p,trail,last,Island,points,Count);
    }
    internal static int Guide(DewLedger book,Vector3 p,int trail,int last,int shore,Vector3[] sites,int count=-1){
        if(shore<0 || trail>=0 && trail<DewLedger.HerbTrail)return -1;
        int type=-1;
        if(trail>=DewLedger.PickTrail)type=DewLedger.Species(trail-DewLedger.PickTrail);
        else if(trail>=DewLedger.HerbTrail){
            if(trail-DewLedger.HerbTrail!=shore)return -1;
            type=book.Missing(shore+3);
            if(type<0)return -1;
        }
        int found=-1;
        float best=float.PositiveInfinity;
        bool pair=book.makeup==4;
        if(count<0)count=sites.Length;
        for(int i=0;i<count;i++){
            int patch=DewLedger.PatchIndex(shore,i),kind=DewLedger.Species(i);
            if(type>=0 && kind!=type || book.shoots[patch]>0 || book.herbs[kind]>=99)continue;
            if(trail>=DewLedger.RimTrail && (i<DewLedger.NearbyPatches || i>=DewLedger.Patches))continue;
            float d=(sites[i]-p).sqrMagnitude;
            if(d>(pair?26*26:18*18))continue;
            // A chosen trail takes priority. Otherwise keep the current
            // bloom across small steps near the midpoint of two patches.
            float rank=d;
            if(type<0 && d>2.68f*2.68f){
                if(pair && !book.FirstSprig(patch))rank+=26*26;
                if(i==last)rank=Max(rank-2,2.68f*2.68f+.01f);
            }
            if(rank<best){best=rank;found=i;}
        }
        return found;
    }
    public int Nearest(DewLedger book,Vector3 p,int type=-1){
        if(Island<0)return -1;
        int found=-1;
        float best=float.PositiveInfinity;
        for(int i=0;i<Count;i++){
            if(type>=0 && type!=DewLedger.Species(i))continue;
            float left=book.shoots[Patch(i)];
            float distance=(points[i]-p).sqrMagnitude;
            if(type<0 && distance>2.68f*2.68f)continue;
            float rank=left>0?1e6f+left*1e3f:distance;
            if(rank<best){best=rank;found=i;}
        }
        return found;
    }
}
