using System.Collections.Generic;
using UnityEngine;
using static ForestMesh;

internal sealed partial class Keepsakes {
    enum Area { Island, Sea, Haven, Ledge, Outlier, Harp }
    sealed class Patch {
        public readonly Area area;
        public readonly int id,chapter;
        public readonly Vector3 origin;
        public readonly float radius;
        public readonly List<Site> sites=new List<Site>();
        public bool ready,visible;
        public Patch(Area area,int id,int chapter,Vector3 origin,float radius){
            this.area=area;this.id=id;this.chapter=chapter;this.origin=origin;this.radius=radius;
        }
        public bool Sky=>area==Area.Haven||area==Area.Harp;
        public Vector3 Center(Vector3 p)=>Sky?CloudFlight.Nearest(origin,p):origin;
    }

    readonly List<Patch> patches=new List<Patch>();
    void ChartWorld(){
        var map=world.chart;
        for(int i=0;i<map.islands.Length;i++){
            var a=map.islands[i];
            patches.Add(new Patch(Area.Island,i,i,a.P,a.s));
        }
        patches.Add(new Patch(Area.Island,HiddenCove.Index,HiddenCove.Index,HiddenCove.Center,HiddenCove.Size));
        for(int i=0;i<DeepSea.Names.Length;i++)
            patches.Add(new Patch(Area.Sea,i,SeaStart+i,DeepSea.Center(i),DeepSea.Radius));
        for(int i=0;i<CloudHavens.Places.Length;i++)
            patches.Add(new Patch(Area.Haven,i,SkyStart+i,CloudHavens.Places[i],CloudHavens.Radius[i]));
        for(int i=0;i<CloudFlight.Harps.Length;i++)
            patches.Add(new Patch(Area.Harp,i,SkyStart+i%4,CloudFlight.Harps[i],CloudFlight.Radius+6));
        for(int i=0;i<SkyIslands.Ledges.Length;i++)
            patches.Add(new Patch(Area.Ledge,i,SkyStart+i%4,SkyIslands.Ledges[i],SkyIslands.Radii[i]));
        // Each outer rock carries a little of its nearest home island.
        int n=0;
        foreach(var a in map.outliers){
            int near=0;
            for(int i=1;i<map.islands.Length;i++)
                if((a.P-map.islands[i].P).sqrMagnitude<(a.P-map.islands[near].P).sqrMagnitude)near=i;
            patches.Add(new Patch(Area.Outlier,n++,near,a.P,a.s*map.islands[1].s));
        }
    }

    const int Solid=1<<IslandContact.Layer;
    static readonly Vector3 Up=Vector3.up;
    // Positions are stored relative to the patch so a cloud-sea wrap never
    // rerolls its objects. Spots have no physics, like the existing light seeds.
    static bool Add(Patch patch,Vector3 center,Vector3 q,float spacing,float size=1){
        if(Physics.CheckSphere(q,size*.79f,Solid,QueryTriggerInteraction.Ignore) ||
               Physics.CheckCapsule(q-Up*.5f-Vector3.forward*1.4f,q+Up*.52f-Vector3.forward*1.4f,
                   .51f,Solid,QueryTriggerInteraction.Ignore) ||
               Physics.Linecast(q-Vector3.forward*1.4f,q,Solid,QueryTriggerInteraction.Ignore))return false;
        Vector3 local=q-center;
        foreach(var other in patch.sites)if((other.offset-local).sqrMagnitude<spacing*spacing)return false;
        // Space repeated designs as far apart as possible, even across rings.
        int first=(patch.sites.Count+patch.id*5)%PerChapter,which=first;
        float best=-1;
        for(int i=0;i<PerChapter;i++){
            int test=(first+i)%PerChapter;
            float gap=float.MaxValue;
            foreach(var other in patch.sites)if(other.index%PerChapter==test)
                gap=Mathf.Min(gap,(other.offset-local).sqrMagnitude);
            if(gap>best){best=gap;which=test;}
            if(best==float.MaxValue)break;
        }
        patch.sites.Add(new Site(local,patch.chapter*PerChapter+which,size));
        return true;
    }
    static bool FloorAt(Vector3 from,float span,out RaycastHit hit)=>
        Physics.Raycast(from,Vector3.down,out hit,span,Solid,QueryTriggerInteraction.Ignore);

    void Scatter(Patch patch,Vector3 center){
        patch.ready=true;
        int id=patch.id;
        var rng=new System.Random(377+id*7919+(int)patch.area*103);
        float Roll()=>(float)rng.NextDouble();
        if(patch.area==Area.Sea){AtSea(patch,center,Roll);return;}
        if(patch.area==Area.Harp){
            var side=Vector3.Cross(Up,CloudFlight.Normal(id)).normalized;
            for(int j=-1;j<=1;j+=2)
                Add(patch,center,center+j*side*17+Up*(2*j),7,1.46f);
            return;
        }
        bool island=patch.area==Area.Island;
        bool cove=island&&id==HiddenCove.Index;
        bool home=island&&!cove;
        float radius=patch.radius;
        bool Ground(Vector3 q,float gap){
            if(home){
                if(world.trees.paths.LowCover(id,q)||world.pools.At(q)!=null)return false;
                if((q-world.stories.spots[id]).sqrMagnitude<49)return false;
            }
            if(cove && (q-center).sqrMagnitude<14*14)return false;
            if(patch.area==Area.Haven && (q-center-Vector3.forward*5).sqrMagnitude<90)return false;
            if(!FloorAt(q+Up*5,10,out var hit) || hit.normal.y<.71f)return false;
            if(home && hit.collider.name!="Field"+id)return false;
            if(patch.area==Area.Outlier && (hit.collider.name!="FieldFar" || world.chart.NeedsRescue(hit.point)))return false;
            if(patch.area==Area.Ledge && Mathf.Abs(hit.point.y-center.y)>.12f)return false;
            if(patch.area==Area.Haven && Mathf.Abs(hit.point.y-center.y)>2.4f)return false;
            var spot=hit.point+Up*(1.24f+.28f*Roll());
            return Add(patch,center,spot,gap,.87f+.26f*Roll());
        }
        if(island){
            var spawn=home?world.chart.Home(id):HiddenCove.Spawn;
            spawn.y=center.y;
            for(int i=0;i<16;i++){
                var q=spawn+Rad(.31f+i*.165f)*9.84f;
                if(Ground(q,6))break;
            }
            foreach(var pool in world.pools.all){
                if(id!=pool.isle || pool.shallow)continue;
                // Stay to the sides of the plunge and clear of the garden relic.
                for(int side=-1;side<=1;side+=2)for(int k=0;k<8;k++){
                    var p=pool.At(side*(.43f+k*.33f),.58f);
                    if(pool.spring && Mathf.Abs(p.z-pool.z)<3.1f)continue;
                    if(FloorAt(p-Up*.03f,8,out var bed) && bed.point.y<p.y-1.36f &&
                       Add(patch,center,p-Up*.71f,4,.69f))break;
                }
            }
        }
        // Stratified bearings leave small surprises on every side of the rim.
        int rings=home?4:island||patch.area==Area.Haven?2:1;
        for(int band=1;band<=rings;band++){
            float dist=radius*(rings==1?.59f:rings==2?.24f+.29f*band:.05f+.21f*band);
            int count=Mathf.Max(rings==1?4:5,Mathf.RoundToInt(6.283f*dist/(home?21:15)));
            for(int n=0;n<count;n++)for(int attempt=0;attempt<12;attempt++){
                float a=(n+Roll())*6.283185f/count+band*1.98f;
                var q=center+Rad(a)*Mathf.Min(radius*.93f,dist*(.83f+Roll()*.31f));
                if(Ground(q,home?10:rings==1?4:7))break;
            }
        }
    }

    void AtSea(Patch patch,Vector3 center,System.Func<float> roll){
        // Lantern side niches, above the line used by the swimming capsule.
        for(int k=0;k<6;k++){
            float t=k<3?.055f+.14f*k:.752f+.1f*(k-3);
            var q=sea.Passage(t)+Vector3.right*((k%2==0?-1:1)*5.95f)+Up*.86f;
            Add(patch,center,q,6,1.17f);
        }
        // The descent, middle water and seafloor are separate habitats.
        for(int j=-1;j<=1;j+=2)Add(patch,center,DeepSea.Arrival(patch.id)+new Vector3(6*j,-3,6),6,1.27f);
        for(int band=0;band<4;band++){
            int count=band==0?12:band==1?11:band==2?16:21;
            for(int n=0;n<count;n++)for(int attempt=0;attempt<12;attempt++){
                var d=Rad((n+roll())*6.283185f/count+band*1.58f);
                var q=center+d*(band==0?32+roll()*44:band*22+roll()*15);
                if(!FloorAt(q-Up,90,out var hit))continue;
                if(band==0){
                    q.y-=7+roll()*19;
                    if(q.y<hit.point.y+4)continue;
                }else{
                    if(hit.normal.y<.51f)continue;
                    q=hit.point+Up*(2.18f+roll()*1.47f);
                }
                var local=q-center;
                if(local.y> -4 || (Mathf.Abs(local.x)<16 && local.z> -48 && local.z<16))continue;
                if(local.z>=16 && local.z<75 &&
                   Mathf.Abs(q.x-sea.Passage(Mathf.Clamp01((local.z-18)/54)).x)<19)continue;
                if(Add(patch,center,q,13,1.18f+roll()*.34f))break;
            }
        }
    }
}
