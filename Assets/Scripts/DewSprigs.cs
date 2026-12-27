using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;

internal sealed partial class DewCraft {
    // Reuse one set of plants. The rosette, bells, seed head and frond have
    // different silhouettes and remain identifiable without their colors.
    public Transform GrowSprig(int id){
        return Make("药草 · "+DewLedger.Herbs[id],root,m=>{
            var pigment=C(DewLedger.Petal[id]);
            float height=id==1?.86f:id==2?1.13f:id==3?.68f:.77f;
            for(int s=0;s<15;s++){
                var outwards=Rad(s*2.4f);
                var tip=outwards*m.Range(.22f,.48f)+Y*m.Range(.12f,.38f);
                var width=Vector3.Cross(Y,outwards)*m.Range(.056f,.139f);
                var green=Color.Lerp(Tile,Leaf,m.Range(.15f,.84f));
                m.BankLeaf(-Y*.06f,tip,width,green,1);
                m.Tube(Y*.02f,tip*.86f,.016f,.006f,Mint,5,1,false);
            }
            for(int i=0;i<4;i++){
                var side=Rad(i*2.4f+.7f);
                var cap=side*(i==0?.03f:.23f)+Y*height*(1-i*.117f);
                Vector3 before=-Y*.08f;
                for(int seg=1;seg<=6;seg++){
                    var joint=cap*(seg/6f)+side*(.066f*Sin(seg*PI/6));
                    m.Tube(before,joint,.017f,.014f,Leaf,7,2,false);
                    if(seg==2 || seg==3){
                        for(int k=-1;k<=1;k+=2){
                            var length=side*k*.175f+Y*.142f;
                            m.BankLeaf(joint,length,Vector3.Cross(Y,side)*.067f,Mint,2);
                        }
                    }
                    before=joint;
                }
                if(id==0){
                    for(int j=0;j<8;j++){
                        var d=Rad(j*PI/4);
                        var a=cap+d*.087f+Y*.033f;
                        m.Oval(a,V(.073f,.054f,.077f),j%2==0?pigment:C(0xf05b7a),2,8,5);
                        m.Oval(a+Y*.031f-d*.043f,V(.047f,.038f,.046f),C(0xffcabb),2,7,4);
                    }
                    m.Oval(cap+Y*.091f,Vector3.one*.048f,Gold,3);
                }else if(id==1){
                    for(int j=0;j<3;j++){
                        var d=Rad(j*2.09f+i);
                        var tip=cap+d*.134f-Y*.061f;
                        m.Tube(cap,tip,.021f,.012f,Mint,6,2,false);
                        m.Tube(tip,tip-Y*.096f,.036f,.086f,pigment,10,1,false);
                        for(int k=0;k<5;k++)m.Oval(tip-Y*.097f+Rad(k*1.257f)*.066f,Vector3.one*.031f,pigment,3,7,4);
                        m.Oval(tip-Y*.141f,Vector3.one*.026f,Gold,3);
                    }
                }else if(id==2){
                    for(int j=0;j<15;j++){
                        var d=Rad(j*2.4f);
                        var q=cap-Y*(j*.021f)+d*(.052f-.028f*Cos(j*.34f));
                        m.Oval(q,V(.044f,.069f,.041f),j%4==0?Pale:pigment,j%3==0?3:1,7,4);
                    }
                }else{
                    for(int j=0;j<7;j++)for(int k=-1;k<=1;k+=2){
                        var q=cap-(cap+side*.027f)*(.078f*j);
                        var length=.102f+.024f*j;
                        m.BankLeaf(q,side*k*length+Y*.097f,Vector3.Cross(side,Y)*.064f,pigment,2);
                        m.Oval(q+side*k*length+Y*.098f,Vector3.one*.025f,Pale,3,6,4);
                    }
                }
            }
            var light=Y*(height+.29f);
            m.Oval(light,Vector3.one*.051f,pigment,3,8,6);
            m.Tube(light,light+Y*.112f,.04f,.004f,Pale,7,3,false);
            for(int i=0;i<6;i++)m.Oval(light+Rad(i*1.047f)*.124f-Y*(.05f+.077f*Cos(i*2.4f)),Vector3.one*.019f,Pale,3,5,3);
        });
    }
}

internal sealed class HerbGarden {
    readonly Transform[] sprigs=new Transform[DewLedger.FieldSlots];
    readonly Vector3[] points=new Vector3[DewLedger.FieldSlots];
    internal int Count {get;private set;}
    public int Island {get;private set;}=-1;
    public Vector3 At(int j)=>points[j];
    public int Patch(int j)=>DewLedger.PatchIndex(Island,j);
    // These are fixed in island space so a player can return to a shoot
    // after a flight or a reload. Re-survey via CacheSurvey.Herbs.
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
    public void Step(DewCraft art,DewLedger book,Meadow world,ShoreKin company,int shore,bool after=false){
        int count=shore<0?0:after?DewLedger.FieldSlots:DewLedger.Patches;
        if(shore!=Island || Count!=count){
            Island=shore;
            Count=count;
            for(int j=0;j<sprigs.Length;j++){
                if(j>=Count){
                    if(sprigs[j])sprigs[j].gameObject.SetActive(false);
                    continue;
                }
                var sprig=sprigs[j];
                if(!sprig)sprig=sprigs[j]=art.GrowSprig(DewLedger.Species(j));
                points[j]=j<DewLedger.Patches?Find(world,company.Sites,j):TrailPlant(world,DewLedger.Species(j));
                sprig.SetPositionAndRotation(points[j],Quaternion.Euler(0,24+131*j,0));
                sprig.gameObject.SetActive(true);
            }
        }
        if(Island<0)return;
        for(int j=0;j<Count;j++){
            float left=book.shoots[Patch(j)];
            float size=left<=0?1:.17f+.47f*SmoothStep(0,1,1-left/DewLedger.Regrow);
            if(Abs(sprigs[j].localScale.x-size)>.0001f)sprigs[j].localScale=Vector3.one*size;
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
