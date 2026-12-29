#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using Feature=WildAtlas.Feature;

// A visibility change is not a respawn. Exercise the exact cover curves,
// stream across empty water, then check ownership and collision at every gate.
public static class ValeChecks {
    static void Need(bool good,string detail){
        if(!good)throw new InvalidOperationException("Field: "+detail);
    }
    static void Curves(){
        float prior=ShoreGrowth.Size(0);
        Need(Abs(prior-1)<.00001f && Abs(ShoreGrowth.Size(DewLedger.Regrow)-prior)<.0001f,"harvest seam");
        for(int frame=0;frame<=120*120;frame++){
            float t=frame/120f;
            float size=ShoreGrowth.Size(DewLedger.Regrow-t);
            Need(size>=.14f && size<=1.0001f && Abs(size-prior)<.044f,"crop jump "+t);
            if(t>.28f)Need(size+.0001f>=prior,"growth reversed "+t);
            prior=size;
        }
        Need(ShoreGrowth.Gleam(23*23)==1 && ShoreGrowth.Gleam(42*42)==0,"glint range");
        for(int y=-8;y<160;y++){
            float a=VistaFade.Range(y,false),b=VistaFade.Range(y+.125f,false);
            Need(Abs(a-b)<.381f && Abs(VistaFade.Cover(a,y,a))<.001f,"altitude step "+y);
        }
        for(float d=0;d<630;d+=.25f){
            Need(Abs(VistaFade.Vessel(d,30)-VistaFade.Vessel(d+.25f,30))<.004f,"vessel pop");
            Need(Abs(VistaFade.Fine(d,false)-VistaFade.Fine(d+.25f,false))<.021f,"wayside pop");
        }
        Need(VistaFade.Vessel(585,67)==0 && VistaFade.Vessel(48,-29)==0,"vessel retirement");
        Need(VistaFade.Station(0,5)==0 && VistaFade.Station(14,135)==0,"island retirement");
        foreach(bool instanced in new[]{false,true})
        for(int k=0;k<(int)WildAtlas.Cover.Count;k++)
        for(int h=0;h<=10;h++){
            var kind=(WildAtlas.Cover)k;
            int count=instanced || kind==WildAtlas.Cover.Sapling?3:2;
            var bands=new Vector4[count];
            for(int tier=0;tier<count;tier++)bands[tier]=VistaFade.Stand(kind,tier,h*.1f,instanced);
            var last=bands[count-1];
            for(float d=0;d<=last.w+1;d+=.125f){
                float sum=0;
                foreach(var band in bands){
                    float a=1-VistaFade.Rise(band.x,band.y,d),b=1-VistaFade.Rise(band.z,band.w,d);
                    if(b<a-.00001f)throw new InvalidOperationException("Inverted band "+kind);
                    sum+=b-a;
                }
                if(Abs(sum-1+VistaFade.Rise(last.z,last.w,d))>.00002f)
                    throw new InvalidOperationException("Inconsistent visibility "+d);
            }
        }
    }
    static void Sites(Meadow world){
        int boats=0,decisions=0,coast=0;
        foreach(var region in world.wild.atlas.regions){
            int tea=0,apiary=0,conch=0;
            foreach(var site in region.sites){
                var p=site.point;
                switch(site.feature){
                    case Feature.Tidal:
                        boats++;
                        Need(region.Waterline(p),"boat without water at "+p);break;
                    case Feature.StoneGate:
                        Need(region.AlongPath(p,8),"gate off path");break;
                    case Feature.Tea:case Feature.Apiary:
                        Need(region.AlongPath(p,8) && region.Edge(p)>=10,"workshop outside clearing");
                        if(site.feature==Feature.Tea)tea++;else apiary++;
                        break;
                    case Feature.Birdhouse:
                        Need(region.Tree(p,8) && region.Edge(p)>=10,"birdhouse without tree");break;
                    case Feature.Conch:
                        Need((region.id==5 || region.id==HiddenCove.Index) && region.Edge(p)<10,"inland shell");conch++;break;
                }
                decisions++;
            }
            Need(tea<=2 && apiary<=2 && conch<=2,"decoration density");
            for(int j=0;j<64;j++){
                var dir=Rad(j*PI/32);
                float radius=region.radius+region.Edge(region.origin+dir*region.radius);
                var q=region.origin+dir*(radius+82);
                int near=ShoreGrowth.Neighbour(world,-1,q,q,-1);
                if(near==region.id){
                    var linger=q+dir*16;
                    int after=ShoreGrowth.Neighbour(world,-1,linger,linger,near);
                    if(after==near)coast++;
                }
            }
        }
        int outskirts=0;
        foreach(var rim in world.wild.atlas.rims){
            int fixtures=0;
            foreach(var s in rim.sites){
                outskirts++;
                Need(s.feature!=Feature.Tidal && s.feature!=Feature.Conch,"dry islet");
                if(s.feature is Feature.Tea or Feature.Apiary or Feature.Nursery)
                    Need((s.point-rim.lodge).sqrMagnitude<256,"isolated outbuilding");
                if(s.feature is Feature.Birdhouse or Feature.MossLog)
                    Need(rim.grove.Exists(tree=>(tree.prop.P-s.point).sqrMagnitude<81),"missing shelter");
                if(s.feature is Feature.Tea or Feature.Apiary or Feature.Birdhouse or Feature.Nursery or
                    Feature.Kites or Feature.Pipes or Feature.StoneGate or Feature.Dial){
                    Need(rim.Lane(s.point-rim.Center)<5.6f,"rim path");fixtures++;
                }
            }
            Need(fixtures<=1,"overfilled wind post");
        }
        Need(boats==2 && coast>112,"survey ramps or preload zone");
        Debug.Log($"VALE {decisions} island sites, {outskirts} rim sites, {boats} natural ramps, {coast} coastal hold samples");
    }
    public static void Run(){
        EchoReview.Setup();Curves();
        var world=new Meadow();
        using var cove=new HiddenCove(world.pools,world.canopy);
        using var kin=new ShoreKin();
        using var craft=new DewCraft();
        using var field=new CacheField();
        field.Survey(world,craft);
        Sites(world);
        var d=new DewLedger();
        var garden=new HerbGarden();
        int mouths=0,puffs=0,plants=0;
        var ids=new HashSet<Transform>();
        for(int i=0;i<7;i++){
            var region=world.wild.atlas.regions[i];
            // Fly in before the story machinery remaps a single resident.
            garden.Step(craft,d,world,kin,i,region.origin);
            var ground=new Vector3[garden.Count];
            for(int j=0;j<ground.Length;j++){
                var plant=ground[j]=garden.At(j);
                if(j>=DewLedger.TrailSlots){
                    Need(HearthMap.LotDistance(i,plant.x,plant.z)>=8.5f &&
                        !region.AlongPath(plant,-1.65f) && !region.Tree(plant,1.22f),"lot or path "+i+"/"+j);
                }
                plants++;
            }
            Need(ground.Length==DewLedger.FieldSlots,"all herbs reserved");
            kin.Bind(world,i,new RainStory(false,255,memory:4));
            field.Bind(world,craft,d,i);
            for(int slot=3;slot<5;slot++){
                var cliff=field.Cliff(i,slot);
                var item=field.boxes[slot];
                Need(ids.Add(cliff.root) && item.Foot==cliff.Foot && item.Mouth==cliff.Mouth,"moved entrance");
                // Test in entrance space, independently of the planting
                // filter. A sapling used to grow through two of the portals.
                float length=item.root.InverseTransformPoint(item.Mouth).z;
                foreach(var patch in region.cells){
                    if(patch.bounds.SqrDistance(item.Foot)>225)continue;
                    foreach(var plant in patch.plants){
                        var local=item.root.InverseTransformPoint(plant.foot);
                        if(local.z<-.52f || local.z>length+1)continue;
                        float span=plant.kind==WildAtlas.Cover.Sapling?2.32f:1.12f;
                        Need(Abs(local.x)>span,"growth blocks cave "+i+"/"+slot+" "+plant.kind+" at "+local);
                    }
                }
                var p=item.Foot+item.root.forward*1.68f;
                Need(item.Inside(p) && item.CanSee(p) && !item.Inside(item.Foot+Vector3.up*12),"gate approach "+i+"/"+slot);
                for(int j=0;j<32;j++){
                    var cam=item.Foot+Rad(PI*j/16)*58+Vector3.up*10;
                    var q=cam-Rad(PI*j/16)*4;
                    int near=ShoreGrowth.Neighbour(world,-1,q,cam,i);
                    Need(near==i,"cache switched at visible range "+i+"/"+slot+" -> "+near);
                    puffs++;
                }
                mouths++;
            }
            field.Bind(world,craft,d,-1);
            garden.Step(craft,d,world,kin,-1);
            Need(field.Island<0 && garden.Island<0,"old shore interactive");
            for(int slot=3;slot<5;slot++)Need(field.Cliff(i,slot).root.gameObject.activeInHierarchy,"mountain blink");
            garden.Step(craft,d,world,kin,i,region.origin);
            for(int j=0;j<ground.Length;j++)Need(ground[j]==garden.At(j),"teleport displaced a herb");
        }
        Debug.Log($"VALE PASS {plants} rooted plants, {mouths} entrances, {puffs} viewing directions, growth and LOD curves");
    }
}
#endif
