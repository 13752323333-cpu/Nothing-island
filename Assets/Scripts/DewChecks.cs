#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

// Exercises the persisted state through JSON without consulting PlayerPrefs.
// Play checks and artwork previews never need to unlock a user's real save.
internal static class DewChecks {
    static void Require(bool ok,string label){
        if(!ok)throw new InvalidOperationException("After rain · "+label);
    }
    static DewLedger RoundTrip(DewLedger d)=>DewLedger.Decode(JsonUtility.ToJson(d));
    static bool Buy(DewLedger data,int id)=>data.Exchange(VillageMarket.Seller(id),id,false)==null;
    static void CheckFlowers(){
        var d=RoundTrip(new DewLedger());
        Require(!d.Pick(-1) && !d.Pick(d.shoots.Length) && !d.ApplyMakeup(0) && d.Deliver(0)==0,"empty herb bag");
        d.follow=1+DewLedger.PickTrail;
        Require(d.Pick(0) && d.follow==0 && !d.Pick(0) && d.herbs[0]==1,"picked once");
        d.Grow(63);d=RoundTrip(d);
        Require(!d.Pick(0) && d.shoots[0]==57 && !d.ApplyMakeup(0) && d.herbs[0]==1,"partial ingredients and reload");
        d.Grow(57);
        Require(d.Pick(0) && d.Pick(1) && !d.ApplyMakeup(0),"no crafting bypass");
        d.dew=VillageMarket.Price(IslandItems.Flower);
        Require(d.Exchange(VillageMarket.Seller(IslandItems.Flower),IslandItems.Flower,false)==null &&
            d.ApplyMakeup(0) && d.makeup==1 && d.herbs[0]==2 && d.herbs[1]==1 && d.dew==0,"first exchange");
        Require(d.ApplyMakeup(0) && d.makeup==0 && d.ApplyMakeup(0) && d.herbs[0]==2 && !d.ApplyMakeup(3),"reusable and locked");
        d=RoundTrip(d);
        Require(d.Made(0) && d.makeup==1 && d.shoots[0]>0 && d.Deliver(0)==0 && d.herbs[0]==2,"retained cosmetic");
        d.herbs[0]=99;Require(!d.Pick(4) && d.shoots[4]==0,"full bag");
        d=RoundTrip(new DewLedger());
        for(int island=0;island<7;island++){
            for(int j=0;j<DewLedger.Patches;j++)Require(d.Pick(island*DewLedger.Patches+j),"local supply");
            d.follow=1+DewLedger.HerbTrail+island;
            Require(d.Deliver(island)==14 && d.Deliver(island)==0 && d.follow==0,"one handover");
            d=RoundTrip(d);
            Require(!d.Made(3),"no free cosmetic");
            Array.Clear(d.herbs,0,d.herbs.Length);
        }
        Require(d.dew==98+84 && Buy(d,IslandItems.Flower+3) && d.ApplyMakeup(3) && d.makeup==4 && DewLedger.Count(d.outer)==28,"all herb gifts");
        d.Grow(120);d.follow=1+DewLedger.RimTrail;
        Require(d.Pick(0) && d.follow!=0 && d.Pick(8) && d.follow==0 && d.dew==174,"outer patrol does not repay");
        d=DewLedger.Decode("{\"orders\":1,\"makeup\":4,\"follow\":27,\"herbs\":[-4,428],\"shoots\":[-1,140]}");
        Require(d.makeup==0 && d.follow==0 && d.herbs[0]==0 && d.herbs[1]==99 && d.shoots[1]==0 && d.shoots.Length==DewLedger.ShootCount,"herb migration");
        foreach(int stride in new[]{8,12,16}){
            var old=new DewLedger{shoots=new float[7*stride],outer=0x54321};
            for(int j=0;j<old.shoots.Length;j++)old.shoots[j]=j+.25f;
            var next=RoundTrip(old);
            Require(next.shoots.Length==DewLedger.ShootCount && next.outer==old.outer,"vintage plant migration "+stride);
            for(int isle=0;isle<7;isle++)for(int j=0;j<DewLedger.FieldSlots;j++){
                int patch=DewLedger.PatchIndex(isle,j);
                int legacyIndex=stride==16?patch:isle*stride+j;
                Require(next.shoots[patch]==(j<stride?old.shoots[legacyIndex]:0),"preserve original timer");
            }
        }
        var trail=new DewLedger{bloomSeed=73};
        for(int isle=0;isle<7;isle++){
            Array.Clear(trail.herbs,0,trail.herbs.Length);
            int extra=trail.doublePicks;
            for(int j=DewLedger.Patches;j<DewLedger.FieldSlots;j++){
                int patch=DewLedger.PatchIndex(isle,j),id=DewLedger.Species(j);
                trail.follow=1+DewLedger.RimTrail+id;
                Require(DewLedger.Species(patch)==id && !trail.FirstSprig(patch) && trail.Pick(patch) &&
                    !trail.Pick(patch) && trail.follow!=0 && trail.outer==0 && trail.dew==24*isle,"independent wild plant");
            }
            Require(trail.Unseal(isle,2)==8 && trail.Unseal(isle,4)==16,"currency chests");
            trail=RoundTrip(trail);
            for(int k=0;k<trail.herbs.Length;k++)
                Require(trail.herbs[k]==(DewLedger.FieldSlots-DewLedger.Patches)/4+(extra+3-k)/4,"base herbs plus dew");
        }
        trail.Grow(119);
        trail=RoundTrip(trail);
        for(int patch=84;patch<trail.shoots.Length;patch++)Require(trail.shoots[patch]==1 && !trail.Pick(patch),"new shoot reload");
        trail.Grow(1);
        for(int patch=84;patch<trail.shoots.Length;patch++){
            if(patch%120==0)Array.Clear(trail.herbs,0,trail.herbs.Length);
            Require(trail.Pick(patch),"new shoot regrowth");
        }
    }
    internal static void CheckBlooms(){
        var book=DewLedger.Decode("{\"doublePicks\":-6,\"emptyBlooms\":100}");
        Require(book.doublePicks==0 && book.emptyBlooms==29,"repair shoot bonus");
        book.dew=999999;
        Require(book.Unseal(0,0)==0 && book.emptyBlooms==29 && book.doublePicks==0,"full wallet");
        book.dew=0;
        Require(book.Unseal(0,0)==4 && book.emptyBlooms==0 && book.doublePicks==3 &&
            book.Unseal(0,0)==0 && book.doublePicks==3 && book.emptyBlooms==0,"guarantee once");
        book.herbs[0]=98;
        Require(book.Pick(0) && book.herbs[0]==99 && !book.Pick(4) && book.doublePicks==3,"save the extra");
        book=RoundTrip(book);
        Require(book.Pick(1) && !book.Pick(1) && book.doublePicks==2 && book.herbs[1]==2,"no duplicate picks");
        Require(book.Pick(2) && book.Pick(3) && book.doublePicks==0 && book.Pick(5) && book.herbs[1]==3,"back to one");
        int early=0,limit=0;
        for(int i=1;i<=96;i++){
            book=new DewLedger{bloomSeed=i};
            for(int n=0;n<30;n++){
                int shore=n/5,slot=n%5;
                if(n==14){
                    var resumed=RoundTrip(book);
                    int result=book.Unseal(shore,slot);
                    Require(result==resumed.Unseal(shore,slot) && book.bloomSeed==resumed.bloomSeed &&
                        book.emptyBlooms==resumed.emptyBlooms && book.doublePicks==resumed.doublePicks,"keep roll on reload");
                    book=resumed;
                }else Require(book.Unseal(shore,slot)>0,"thirty openings");
                if(book.doublePicks>0){
                    if(n<29)early++;else limit++;
                    break;
                }
            }
            Require(book.doublePicks==3 && book.emptyBlooms==0,"one gift within 30");
        }
        Require(early>0 && limit>0,"natural and guaranteed drops");
        Debug.Log($"PASS treasure bloom: 96 saves, {early} early, {limit} guaranteed, restarts and full bags.");
    }
    static void CheckButterflies(){
        // The old active recipe and purchase bit must resolve without
        // taking another plant, even in a save with an empty herb bag.
        var b=DewLedger.Decode("{\"pigments\":2,\"makeup\":2}");
        Require(b.Made(1) && b.makeup==2 && b.herbs[1]==0 && b.herbs[2]==0,"retained gold butterfly");
        Require(b.ApplyMakeup(1) && b.makeup==0 && b.ApplyMakeup(1) && b.makeup==2,"free reuse");
        var sites=new Vector3[DewLedger.Patches];
        for(int i=0;i<sites.Length;i++)sites[i]=Vector3.forward*31;
        sites[0]=Vector3.right*4;sites[1]=Vector3.right*7;
        sites[8]=Vector3.forward*16;sites[11]=Vector3.forward*24;
        int Seek(int trail=-1,int last=-1)=>HerbGarden.Guide(b,Vector3.zero,trail,last,0,sites);
        Require(Seek()==0 && Seek(DewLedger.PickTrail+1)==1 && Seek(DewLedger.RimTrail)==8,"specific sprig and outer path");
        Require(Seek(0)<0 && Seek(DewLedger.HerbTrail+1)<0,"do not override other destinations");
        Require(Seek(DewLedger.HerbTrail)==0 && b.Pick(0) && Seek(-1,0)==1,"guide leaves a harvested flower");
        Require(Seek(DewLedger.HerbTrail)<0,"missing ingredient too far");
        b.herbs[1]=99;
        Require(Seek()==8 && Seek(DewLedger.PickTrail+1)<0,"skip full bag");
        b.shoots[8]=1;
        Require(Seek()<0 && Seek(DewLedger.RimTrail)<0,"wait for mature plant");
        b.Grow(120);
        b.orders=127;b=RoundTrip(b);b.dew=8;
        Require(!b.Made(3) && Buy(b,IslandItems.Flower+3),"buy festival ornament");
        Require(b.ApplyMakeup(3) && b.makeup==4 && Seek()==8 && Seek(DewLedger.HerbTrail)==11,"twins and order");
        Require(b.Pick(8) && Seek()==11 && b.Pick(11) && Seek()==0,"unvisited outer priority");
        Array.Resize(ref sites,DewLedger.FieldSlots);
        for(int i=DewLedger.Patches;i<sites.Length;i++)sites[i]=Vector3.forward*(i==12?1:31);
        Require(Seek(DewLedger.PickTrail)==12 && Seek(DewLedger.RimTrail)<0 && b.Pick(84) &&
            Seek(DewLedger.PickTrail)==0,"new plants never impersonate an outer trail");
        Require(Seek(DewLedger.HerbTrail)<0,"ready to deliver");
        b=RoundTrip(b);
        Require(b.makeup==4 && b.Made(3) && b.Made(1),"festival gift reload");
    }
    static void CheckOrnaments(){
        Require(Resources.Load<Shader>("DewJewel"),"missing jewel shader");
        // Test the same recipes used by both levels of detail. Include
        // the second shoulder fit and the two pins arranged for display.
        int Build(int id,bool detailed,bool male=false,bool pair=false){
            var pattern=new ForestMesh(714);
            DewCraft.CarveOrnament(pattern,id,detailed,male,pair);
            var shape=pattern.Bake("Jewellery check "+id);
            try{
                var p=shape.vertices;var n=shape.normals;var uv=shape.uv;var ids=shape.triangles;
                Require(p.Length>0 && n.Length==p.Length && uv.Length==p.Length && shape.subMeshCount==1,"jewel data");
                for(int j=0;j<p.Length;j++){
                    Require(p[j].sqrMagnitude<1 && n[j].sqrMagnitude>.95f && uv[j].x>=1 && uv[j].x<=5,"invalid setting");
                }
                for(int i=0;i<ids.Length;i+=3){
                    var point=p[ids[i]];
                    var cross=Vector3.Cross(p[ids[i+1]]-point,p[ids[i+2]]-point);
                    if(!(cross.sqrMagnitude>1e-24f))throw new InvalidOperationException("Degenerate facet "+id+"/"+i);
                }
                return ids.Length/3;
            }finally{IslandResources.Free(shape);}
        }
        foreach(int id in new[]{0,1,2,3,4,5,6,7,8,9,11,12}){
            int live=Build(id,false);
            Require(live>0 && live<Build(id,true),"lighter world mesh");
            if(id>=6 && id<9)Build(id,false,true);
        }
        Build(5,true,false,true);
        Debug.Log("Jewellery passed: 28 meshes, both fits, settings, ornament mirror and world detail.");
    }
    [MenuItem("Kongling/Check After Rain")]
    internal static void Run(){
        CacheChecks.Ledger();
        CheckBlooms();
        CheckFlowers();
        CheckButterflies();
        CheckOrnaments();
        foreach(int ending in new[]{0,1,2}){
            for(int seas=0;seas<128;seas++)foreach(int answer in new[]{0,4}){
                var record=new RainStory(false,seas|(ending<<7),memory:answer);
                Require(FlightRules.Free(record)==((seas&17)==17) && record.HomeAnswered==(seas==127 && ending!=0 && answer==4),"redwood and coda are independent");
            }
        }
        var d=RoundTrip(new DewLedger());
        d.follow=7;Require(RoundTrip(d).follow==7,"resume tracking");
        Require(!Buy(d,IslandItems.Wear) && !d.Wear(0) && !d.Call(0) && d.dew==0 && d.active==-1,"empty purse");
        Require(!Buy(d,-1) && !Buy(d,102) && !d.Wear(15) && d.Arrange(8,1,0)<0,"bounds");
        Require(d.Explore(0)==18 && d.Explore(0)==0 && !d.CanCall(0) && Buy(d,IslandItems.Pet) && d.Call(0) && d.Befriend()==6 && d.Befriend()<0,"first ruin");
        Require(Buy(d,IslandItems.Wear) && d.Wear(0) && !Buy(d,IslandItems.Wear) && d.dew==0,"single debit");
        d=RoundTrip(d);
        Require(d.worn[0]==0 && d.Has(0) && d.Wear(0) && d.worn[0]==-1 && d.dew==0,"unwear");
        Require(d.Explore(1)==12 && d.Explore(14)==24 && d.circuit==0 && d.circuits==1,"sea and sky circuit");
        Require(d.Explore(14)==0 && d.Explore(0)==0 && d.Explore(1)==12 && d.circuits==2,"repeat tour");
        for(int i=2;i<18;i++)d.Explore(i);
        Require(DewLedger.Count(d.chart)==18 && d.Explore(-1)==0 && d.Explore(18)==0,"eighteen destinations");
        int saved=d.dew;
        for(int i=6;i>=0;i--){
            for(int step=0;step<DewLedger.Steps(i);step++){
                Require(d.Advance(i,step+1)==0 && d.story[i]==step,"no skipped chapter");
                int photo=i==6?d.NextPage:-1;
                if(i==6 && step==2)Require(d.Advance(6,2,0)==0 && d.story[6]==2,"duplicate landscape");
                d.Advance(i,step,photo);d=RoundTrip(d);
                Require(d.story[i]==step+1 && d.Advance(i,step,photo)==0,"single chapter credit");
            }
            Require(d.Finished(i) && d.CanCall(i)==(i==0),"chapters no longer give companions");
        }
        Require(d.Chapters==7 && d.dew==saved+7*DewLedger.ChapterGift && d.album==63,"all letters");
        Require(d.follow==0,"completed trail clears on reload");
        saved=d.dew;
        for(int i=0;i<7;i++){
            Require(d.weather==i && d.Gather()==0,"event begins");
            d=RoundTrip(d);
            Require(d.Gather()==0 && d.Gather()==16 && d.Gather()==0,"event once");
            Require(!d.Tick(119) && d.Tick(61) && d.gathered==0,"event rotation");
        }
        Require(d.dew==saved+112 && d.attended==127 && d.weather==0,"full season");
        d.Gather();d.Gather();Require(d.Gather()==8,"return event");
        Require(d.Arrange(0,1,5)<0 && Buy(d,IslandItems.Home) && d.Arrange(0,1,5)==3 && d.Arrange(0,1,1)==0 && d.turn[0]==1,"one-time gardening");
        Require(d.Water()==3 && d.Water()<0,"watering cadence");
        d.Tick(60);Require(d.Water()==3,"bud");
        d.Tick(60);Require(d.Water()==10 && d.Water()<0,"flower");
        for(int i=0;i<12;i++){
            if(!d.Has(i))Require(Buy(d,IslandItems.Wear+i),"reachable wardrobe");
            Require(d.Wear(i),"equip");
        }
        for(int i=1;i<12;i++){
            if(!d.Has(i+12))Require(Buy(d,IslandItems.Home+i-1),"reachable garden");
            Require(d.Arrange(i%8,i,3)>=0,"layout");
        }
        d=RoundTrip(d);
        for(int i=0;i<4;i++)Require(d.worn[i]==i*3+2,"four independent slots");
        for(int i=0;i<7;i++){
            if(!d.CanCall(i))Require(Buy(d,IslandItems.Pet+i),"buy companion");
            if(d.active!=i)Require(d.Call(i),"adopt");
            for(int j=d.bond[i];j<6;j++){
                d.Adventure();Require(d.Befriend()>=0 && d.Befriend()<0,"bond needs activity");
            }
            d.Adventure();Require(d.Befriend()<0 && d.Level(i)==3,"bond limit");
        }
        var old=DewLedger.Decode("{\"dew\":-22,\"weather\":-1,\"story\":[100],\"active\":73,\"garden\":[89],\"worn\":[0,1,2,3]}");
        Require(old.dew==0 && old.active==-1 && old.weather==0 && old.worn[0]==-1 && old.garden[0]==0,"safe migration");
        Debug.Log("After rain passed: 768 unlocks, 18 sites, 7 chapters, 7 events, 7 companions, 12 looks, 8 plots, 84 sprigs, 7 commissions, 4 cosmetics, butterfly guidance, reload and duplicate guards.");
    }
}
#endif
