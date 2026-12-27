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
                foreach(int slot in order){
                    d.cachePin=island*5+slot+1;
                    Need(d.Suggested(island)==slot,"chosen site");
                    if(d.NeedsHerbs(island,slot)){
                        int a=DewLedger.CacheHerb(island,slot,0),b=DewLedger.CacheHerb(island,slot,1);
                        d.herbs[a]++;
                        Need(a!=b && d.Unseal(island,slot)==0 && d.herbs[a]==1 && d.MissingHerb(island,slot)==b,"partial seal");
                        d.herbs[b]++;
                    }
                    int before=d.dew;
                    int prize=d.Unseal(island,slot);
                    Need(prize>0 && d.cachePin==0 && d.Unseal(island,slot)==0 && d.dew==before+prize,"double collection");
                }
                Need(d.Surveyed==5 && d.Spring(island) && d.dew==54,"first survey amount");
                if(trials%24==0)d=DewLedger.Decode(JsonUtility.ToJson(d));
                int visited=0;
                for(int j=0;j<5;j++){
                    int n=d.Suggested(island);
                    Need(d.CacheAvailable(island,n) && d.Unseal(island,n)==0,"no free repeats");
                    for(int k=0;k<2;k++)d.herbs[DewLedger.CacheHerb(island,n,k)]++;
                    Need(d.Unseal(island,n)==6 && d.Unseal(island,n)==0,"single spring chest");
                    visited|=1<<n;
                }
                Need(visited==31 && d.Surveyed==5 && d.springHarvest==5 && d.dew==84,"all five renewed");
                foreach(int n in d.herbs)Need(n==0,"exact costs");
                Need(d.Purchase(0) && d.dew==84-DewLedger.Cost(0),"spend in original workshop");
            }
            Permute(0,0);
        }
        var full=new DewLedger{dew=999999,herbs=new[]{1,1,1,1}};
        Need(full.Unseal(0,4)==0 && full.Surveyed==0 && full.herbs[0]==1 && full.herbs[3]==1,"full wallet");
        Need(full.Unseal(-1,0)==0 && full.Unseal(7,0)==0 && full.Unseal(0,-1)==0 && full.Unseal(0,5)==0,"invalid site");
        Debug.Log("Cache economy passed "+trials+" orders, renewal, old saves, wallet and workshop");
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
        var lens=new GameObject("Hollow visibility").AddComponent<Camera>();
        lens.enabled=false;
        lens.aspect=16f/9f;
        var garden=new HerbGarden();
        var d=new DewLedger();
        var motor=new SpiritMotor(new GameObject("Treasure seeker").transform,world.pools){branches=world.canopy};
        int routes=0;
        for(int i=0;i<7;i++){
            shore.Bind(world,i,new RainStory(false,255,memory:4));
            Physics.SyncTransforms();
            garden.Step(craft,d,world,shore,i);
            field.Bind(world,craft,d,i);
            for(int j=0;j<field.boxes.Length;j++){
                var box=field.boxes[j];
                string key=i+"/"+j;
                var foot=box.Foot;
                var f=box.root.forward;
                Need(!box.Faces(foot-f*1.43f) && !box.SwingClear(foot-f*.71f),"hinge safety "+key);
                Need(world.pools.At(foot)==null && !Physics.CheckSphere(box.Mouth+Vector3.up*1.42f,
                    .19f,IslandContact.Obstacles,QueryTriggerInteraction.Ignore),"submerged site or obstructed mouth "+key);
                for(int h=0;h<DewLedger.Patches;h++){
                    var herb=garden.At(h);
                    Need((herb-foot).sqrMagnitude>7 && !Physics.CheckCapsule(herb+Vector3.up*.87f,herb+Vector3.up*1.91f,
                        .62f,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore),"covered herb "+key+"/"+h);
                }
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
                Need(field.Discover(d,pos,lens)==j && field.Discover(d,pos,lens)<0,"first sight "+key);
                var visited=DewLedger.Decode(JsonUtility.ToJson(d));
                Need((visited.seenBoxes[i]&(1<<j))!=0 && visited.CacheAvailable(i,j),"seen before claim "+key);
                d.herbs=new[]{2,2,2,2};
                Need(d.Unseal(i,j)>0,"payment "+key);
                field.Open(j);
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
            var rock=field.boxes[4].solid;
            field.Bind(world,craft,d,-1);
            Need(Shader.GetGlobalVector("_CacheFoot").w==0,"grass after leaving "+i);
            Need(!field.boxes[4].root.gameObject.activeInHierarchy && field.Island<0,"parked collision "+i);
            var timer=System.Diagnostics.Stopwatch.StartNew();
            field.Bind(world,craft,d,i);
            timer.Stop();
            Need(field.boxes[4].solid==rock && field.boxes[4].root.gameObject.activeInHierarchy,"return to hollow "+i);
            Debug.Log($"Cache return {i}: {timer.Elapsed.TotalMilliseconds:F2}ms");
            Need(d.Spring(i) && d.dew==(i+1)*54,"save after shore "+i);
            for(int j=0;j<field.boxes.Length;j++)
                Need(d.CacheAvailable(i,j)==(field.boxes[j].angle==0),"reload "+i+"/"+j);
            field.Bind(world,craft,d,-1);
        }
        UnityEngine.Object.DestroyImmediate(lens.gameObject);
        Debug.Log($"Treasure sites passed {routes} round trips, 35 sightings and lids, 14 hollows, 84 herbs and seven reloads");
    }
}
#endif
