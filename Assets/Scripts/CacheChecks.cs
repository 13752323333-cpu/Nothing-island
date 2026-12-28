#if UNITY_EDITOR
using System;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

// Run the complete field inspection with -batchmode -executeMethod CacheChecks.Run.
// The economy tests also run in DewChecks without loading a scene or touching saves.
public static class CacheChecks {
    static void Need(bool ok,string note){
        if(!ok)throw new InvalidOperationException("Treasure: "+note);
    }
    internal static void Ledger(){
        var old=DewLedger.Decode("{\"dew\":61,\"orders\":2,\"follow\":4,\"herbs\":[2,1,0,5]}");
        Need(old.Surveyed==0 && old.dew==61 && old.follow==4 && old.orders==2 && old.herbs[3]==5,"legacy book");
        old=DewLedger.Decode("{\"foundBoxes\":[32,31],\"seenBoxes\":[-1],\"springBoxes\":[1,99],\"cachePin\":999,\"springHarvest\":-8}");
        Need(old.Surveyed==5 && old.cachePin==0 && old.springHarvest==0 && old.CacheAvailable(1,4),"repair partial data");
        int trials=0;
        for(int island=0;island<7;island++){
            var order=new int[DewLedger.CacheCount];
            void Permute(int used,int depth){
                if(depth<order.Length){
                    for(int j=0;j<order.Length;j++){
                        if((used&(1<<j))!=0)continue;
                        order[depth]=j;
                        Permute(used|(1<<j),depth+1);
                    }
                    return;
                }
                trials++;
                var d=new DewLedger();
                int stock=trials%2==0?0:7;
                for(int k=0;k<d.herbs.Length;k++)d.herbs[k]=stock;
                foreach(int slot in order){
                    d.cachePin=island*5+slot+1;
                    Need(d.Suggested(island)==slot,"chosen site");
                    int before=d.dew;
                    int prize=d.Unseal(island,slot);
                    Need(prize>0 && d.cachePin==0 && d.Unseal(island,slot)==0 && d.dew==before+prize,"double collection");
                }
                Need(d.Surveyed==5 && d.Spring(island) && d.dew==54,"first survey amount");
                if(trials%24==0)d=DewLedger.Decode(JsonUtility.ToJson(d));
                int visited=0;
                for(int j=0;j<5;j++){
                    int n=d.Suggested(island);
                    Need(d.CacheAvailable(island,n),"renewed site");
                    Need(d.Unseal(island,n)==6 && d.Unseal(island,n)==0,"single spring chest");
                    visited|=1<<n;
                }
                Need(visited==31 && d.Surveyed==5 && d.springHarvest==5 && d.dew==84,"all five renewed");
                foreach(int n in d.herbs)Need(n==stock,"currency only, even on renewal");
                Need(d.Exchange(VillageMarket.Seller(IslandItems.Wear),IslandItems.Wear,false)==null && d.dew==84-DewLedger.Cost(0),"spend with a villager");
            }
            Permute(0,0);
        }
        var full=new DewLedger{dew=999999,herbs=new[]{1,1,1,1}};
        Need(full.Unseal(0,4)==0 && full.Surveyed==0 && full.herbs[0]==1 && full.herbs[3]==1,"full wallet");
        Need(full.Unseal(-1,0)==0 && full.Unseal(7,0)==0 && full.Unseal(0,-1)==0 && full.Unseal(0,5)==0,"invalid site");
        Debug.Log("Cache economy passed "+trials+" orders, renewal, old saves, wallet and workshop");
    }
    // Start at the landing once per tour. Follow the real capsule and the
    // same ground route as the light trail. A cave's last stretch is on foot.
    static void Tour(Meadow world,SpiritMotor motor,WalkRoute route,CacheField field,int isle,bool reverse,bool fast){
        var home=isle==HiddenCove.Index?HiddenCove.Spawn:world.chart.Home(isle);
        var book=new DewLedger();
        var pos=motor.Reset(home);
        float lift=0,length=0;
        bool landed=true;
        int legs=0;
        float dt=reverse?1f/60:1f/30;
        var y=Vector3.up;
        void Travel(Vector3 target,float radius,string label,bool lit=true){
            route.Hide();
            for(int frame=0;frame<6200;frame++){
                var delta=Vector3.ProjectOnPlane(target-pos,y);
                if(delta.sqrMagnitude<=radius*radius && Mathf.Abs(target.y-pos.y)<1.49f){legs++;return;}
                if(lit){
                    field.ExitStep(pos,target,out var next);
                    route.Guide(world,isle,pos,next+y);
                    if(route.Searching)continue;
                    Need(route.Ready,"route not found "+isle+" "+label+" at "+pos+" toward "+target);
                    delta=Vector3.ProjectOnPlane(route.Aim-pos,y);
                }
                float speed=lit && fast?TravelPace.Quick:TravelPace.Walk;
                // A fixed-step test pilot should brake at a waypoint instead of
                // alternating either side of a tight corner at sprint speed.
                var p=motor.Glide(Vector3.ClampMagnitude(delta/dt,speed),dt,false,false,ref landed,ref lift);
                length+=Vector3.Distance(pos,p);
                pos=p;
            }
            Need(false,"stalled "+isle+" "+label+" at "+pos+" heading to "+route.Aim+" goal "+target);
        }
        for(int ix=0;ix<5;ix++){
            int slot=reverse?4-ix:ix;
            var box=field.boxes[slot];
            Travel(box.TrailEnd,.76f,"trail "+slot);
            if(box.Cave)Travel(box.Foot+box.root.forward*1.68f,.31f,"interior "+slot,false);
            if(field.Nearby(book,pos)!=slot || !box.Faces(pos) || !box.SwingClear(pos))
                Travel(box.Foot+box.root.forward*1.68f,.28f,"latch "+slot,false);
            Need(field.Nearby(book,pos)==slot && box.Faces(pos) && box.SwingClear(pos) && book.Unseal(isle,slot)>0,
                "reach latch "+isle+"/"+slot+" at "+pos);
        }
        Travel(home,2.45f,"return");
        Need(book.Spring(isle) && book.dew==54,"complete tour");
        Debug.Log($"Hunt tour {isle} reverse={reverse} fast={fast} legs={legs} length={length:F1}m");
    }
    public static void Run(){
        if(!Application.isBatchMode)throw new InvalidOperationException("Use batch mode");
        Ledger();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var shader=Resources.Load<Shader>("MountainCache");
        Need(shader && shader.isSupported && !ShaderUtil.ShaderHasError(shader),"treasure shader");
        var world=new Meadow();
        using var cove=new HiddenCove(world.pools,world.canopy);
        using var shore=new ShoreKin();
        using var craft=new DewCraft();
        using var field=new CacheField();
        field.Survey(world,craft);
        var lens=new GameObject("Hollow visibility").AddComponent<Camera>();
        lens.enabled=false;
        lens.aspect=16f/9f;
        var garden=new HerbGarden();
        var d=new DewLedger();
        var motor=new SpiritMotor(new GameObject("Treasure seeker").transform,world.pools){branches=world.canopy};
        int routes=0;
        int failedTours=0;
        var route=new WalkRoute();
        for(int i=0;i<7;i++){
            shore.Bind(world,i,new RainStory(false,255,memory:4));
            Physics.SyncTransforms();
            garden.Step(craft,d,world,shore,i);
            Need(garden.Count==DewLedger.FieldSlots,"wild flowers from arrival "+i+" "+garden.Count);
            var sample=garden.At(garden.Count-1);
            field.Bind(world,craft,d,i);
            var sectors=new int[8];
            var coast=world.wild.atlas.regions[i];
            var bag=new DewLedger();
            for(int h=0;h<garden.Count;h++){
                int kind=DewLedger.Species(h);
                var herb=garden.At(h);
                string plant=i+"/"+h;
                Need(Mathf.Abs(IslandContact.Surface(herb,1.42f)-herb.y)<.15f && world.pools.At(herb)==null &&
                    !Physics.CheckCapsule(herb+Vector3.up*.87f,herb+Vector3.up*1.91f,.62f,
                        1<<IslandContact.Layer,QueryTriggerInteraction.Ignore),"blocked plant "+plant);
                Vector3 standing;
                if(h>=DewLedger.TrailSlots){
                    var v=herb-coast.origin;
                    sectors[Mathf.FloorToInt((Mathf.Atan2(v.z,v.x)+Mathf.PI)*4/Mathf.PI)%8]++;
                    standing=motor.Reset(herb);
                    Need(field.Nearby(d,standing)<0 && coast.Edge(herb)>2.9f,"separate from chest and water "+plant);
                    for(int k=0;k<h;k++)Need(WildAtlas.Region.Distance2(garden.At(k),herb)>30,"wild spacing "+plant);
                }else if(h<DewLedger.Patches)standing=motor.Reset(herb);
                else{
                    int path=(kind+2-i+8)%DewLedger.Varieties;
                    var box=field.boxes[path];
                    var start=box.Mouth+box.root.forward*(box.Cave?.46f:2.45f);
                    standing=motor.Reset(start);
                    float rise=0;bool grounded=true;
                    for(int step=0;step<215;step++){
                        var dir=herb-standing;
                        dir.y=0;
                        if(dir.sqrMagnitude<1.9f*1.9f)break;
                        standing=motor.Move(dir.normalized*4,1f/60,false,false,ref grounded,ref rise);
                    }
                    Need((standing-herb).sqrMagnitude<5 && field.Nearby(d,standing)<0,"walk from chest to plant "+plant);
                    for(int k=0;k<h;k++)Need((garden.At(k)-herb).sqrMagnitude>11,"plant spacing "+plant);
                }
                Need(garden.Nearest(bag,standing)==h && garden.Nearest(bag,standing,kind)==h &&
                    garden.Guide(bag,standing,DewLedger.PickTrail+kind,-1)==h &&
                    bag.Pick(garden.Patch(h)),"stand and harvest "+plant);
            }
            foreach(int amount in sectors)Need(amount>=4,"unplanted sector "+i);
            Debug.Log("Forage "+i+" plants="+garden.Count+" by sector="+string.Join(",",sectors));
            garden.Step(craft,d,world,shore,-1);
            garden.Step(craft,d,world,shore,i,sample);
            Need(garden.Count==DewLedger.FieldSlots && garden.At(garden.Count-1)==sample,"stable after return "+i);
            foreach(bool reverse in new[]{false,true})foreach(bool fast in new[]{false,true}){
                try{Tour(world,motor,route,field,i,reverse,fast);}
                catch(InvalidOperationException e){Debug.LogError($"Hunt tour {i} reverse={reverse} fast={fast} {e.Message}");failedTours++;}
            }
            for(int j=0;j<field.boxes.Length;j++){
                var box=field.boxes[j];
                string key=i+"/"+j;
                var foot=box.Foot;
                var f=box.root.forward;
                Need(!box.Faces(foot-f*1.43f) && !box.SwingClear(foot-f*.71f),"hinge safety "+key);
                foreach(int side in new[]{-1,1}){
                    var edge=foot+box.root.right*(side*1.68f);
                    Need(box.Faces(edge) && box.SwingClear(edge) && !box.Faces(edge-f*.65f),"side reach "+key);
                }
                var hover=foot+f*1.72f+Vector3.up*1.48f;
                Need(box.Faces(hover) && field.Nearby(d,hover)==j,"low glide at latch "+key);
                Need(!box.Faces(hover+Vector3.up*.7f) && field.Nearby(d,hover+Vector3.up*.7f)<0 &&
                    field.Nearby(d,foot+f*2.65f+Vector3.up*1.4f)<0,"height or reach bypass "+key);
                Need(world.pools.At(foot)==null && !Physics.CheckSphere(box.Mouth+Vector3.up*1.42f,
                    .19f,IslandContact.Obstacles,QueryTriggerInteraction.Ignore),"submerged site or obstructed mouth "+key);
                for(int h=0;h<garden.Count;h++)
                    Need((garden.At(h)-foot).sqrMagnitude>7,"covered herb "+key+"/"+h);
                Vector3 pos=default;
                foreach(int hz in new[]{30,75})foreach(float lateral in new[]{-.38f,0,.38f}){
                    var start=box.Mouth+f*(box.Cave?.42f:4.2f);
                    pos=motor.Reset(start+box.root.right*lateral);
                    float rise=0;bool onGround=true;
                    for(int k=0;k<3*hz && Vector3.Dot(pos-foot,f)>1.82f;k++)
                        pos=motor.Move(-f*4,1f/hz,false,false,ref onGround,ref rise);
                    Need(field.Nearby(d,pos)==j && box.Faces(pos) && box.SwingClear(pos),"reach "+key+" from "+start+" got "+pos);
                    float boom=0;
                    var target=pos+Vector3.up*1.08f;
                    var eye=IslandContact.CameraPosition(target,(f+Vector3.up*.2f).normalized,3.25f,1f/hz,ref boom);
                    Need((eye-target).sqrMagnitude>.55f*.55f && !Physics.CheckSphere(eye,.12f,IslandContact.Obstacles,
                        QueryTriggerInteraction.Ignore),"sightline "+key);
                    var back=pos;
                    float reach=box.Cave?7.65f:4;
                    for(int k=0;k<3*hz && Vector3.Dot(back-foot,f)<reach;k++)
                        back=motor.Move(f*4,1f/hz,false,false,ref onGround,ref rise);
                    Need(Vector3.Dot(back-foot,f)>reach-.24f,"return "+key+" stopped at "+back);
                    routes++;
                }
                lens.transform.SetPositionAndRotation(pos+Vector3.up*1.36f,Quaternion.LookRotation(f));
                Need(field.Discover(d,pos,lens)<0,"behind the camera "+key);
                lens.transform.LookAt(foot+Vector3.up*1.38f);
                if(box.Cave){
                    var rear=foot-f*6;
                    Need(field.Discover(d,rear,lens)<0,"rock between traveler and light "+key);
                    lens.transform.position=rear+Vector3.up*1.34f;
                    lens.transform.LookAt(foot+Vector3.up*1.38f);
                    Need(field.Discover(d,pos,lens)<0,"rock between camera and light "+key);
                    lens.transform.position=pos+Vector3.up*1.36f;
                    lens.transform.LookAt(foot+Vector3.up*1.38f);
                }
                Need(field.Discover(d,pos,lens)==j && field.Discover(d,pos,lens)<0,"first sight "+key);
                var visited=DewLedger.Decode(JsonUtility.ToJson(d));
                Need((visited.seenBoxes[i]&(1<<j))!=0 && visited.CacheAvailable(i,j),"seen before claim "+key);
                int paid=d.Unseal(i,j);
                Need(paid>0,"payment "+key);
                field.Open(j,paid);
                int contents=0;
                Vector3[] disc=null;
                foreach(Transform child in box.root.parent){
                    if(child.name!="金雨露" || !child.gameObject.activeSelf)continue;
                    disc??=child.GetComponent<MeshFilter>().sharedMesh.vertices;
                    var toBox=box.root.worldToLocalMatrix*child.localToWorldMatrix;
                    foreach(var vertex in disc){
                        var v=toBox.MultiplyPoint3x4(vertex);
                        if(Mathf.Abs(v.x)>.58f || Mathf.Abs(v.z)>.33f ||
                            v.y<CacheArt.BodyLift+CacheArt.InsertTop-.0005f || v.y>.71f)
                            Need(false,"coin clipping "+key+" "+v.ToString("F5"));
                    }
                    contents++;
                }
                Need(contents==paid,"one coin per dew "+key);
                // A companion may move into the lid after the payment.
                field.Tick(d,0,.1f,pos,pos+Vector3.up,foot-f*.62f);
                Need(box.angle==0 && field.Animating && !d.CacheAvailable(i,j),"blocked lid "+key);
                if(j<4){
                    var other=field.boxes[j+1];
                    var second=other.Foot+other.root.forward*1.83f;
                    Need(!field.ShowingReward(second) && field.Nearby(d,second)==j+1,"guest trapped search "+key);
                }
                for(int k=0;k<100;k++)field.Tick(d,k/60f,1/60f,pos,pos+Vector3.up,null);
                Need(!field.Animating && box.angle==1 && !box.seal.gameObject.activeSelf && field.Nearby(d,pos)<0,
                    "lid or double trigger "+key);
            }
            d=DewLedger.Decode(JsonUtility.ToJson(d));
            var rock=field.Cliff(i,4).solid;
            field.Bind(world,craft,d,-1);
            Need(Shader.GetGlobalVector("_CacheFoot").w==0,"grass after leaving "+i);
            Need(!field.boxes[4].root.gameObject.activeInHierarchy && field.Island<0,"parked collision "+i);
            Need(field.Cliff(i,4).root.gameObject.activeInHierarchy &&
                field.Cliff(i,4).root.GetComponent<MeshCollider>().sharedMesh==rock,"persistent vault "+i);
            var timer=System.Diagnostics.Stopwatch.StartNew();
            field.Bind(world,craft,d,i);
            timer.Stop();
            Need(rock && field.Cliff(i,4).solid==rock && field.boxes[4].root.gameObject.activeInHierarchy,"return to hollow "+i);
            Debug.Log($"Cache return {i}: {timer.Elapsed.TotalMilliseconds:F2}ms");
            Need(d.Spring(i) && d.dew==(i+1)*54,"save after shore "+i);
            for(int j=0;j<field.boxes.Length;j++)
                Need(d.CacheAvailable(i,j)==(field.boxes[j].angle==0),"reload "+i+"/"+j);
            field.Bind(world,craft,d,-1);
        }
        UnityEngine.Object.DestroyImmediate(lens.gameObject);
        Need(failedTours==0,"unreachable treasure routes "+failedTours);
        Debug.Log($"Treasure sites passed {routes} round trips, 35 sightings and lids, 14 hollows, {DewLedger.ShootCount} herbs and seven reloads");
    }
}
#endif
