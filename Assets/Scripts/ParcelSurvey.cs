#if UNITY_EDITOR
using System;
using UnityEngine;
using UnityEditor.SceneManagement;
using static UnityEngine.Mathf;

// Batch-only siting tool. Runtime addresses stay fixed across machines.
// Run when editing an island's coast or relocating a landmark.
internal static class ParcelSurvey {
    public static void Run(){
        if(!Application.isBatchMode)throw new InvalidOperationException("Use batch mode.");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var world=new Meadow();
        using var cove=new HiddenCove(world.pools,world.canopy);
        using var sea=new DeepSea();
        using var relics=new Keepsakes(world,sea);
        using var map=new HearthMap(world,false);
        using var neighbors=new ShoreKin();
        Physics.SyncTransforms();
        for(int id=0;id<7;id++){
            neighbors.Bind(world,id,new RainStory(false,255,0,4));
            Physics.SyncTransforms();
            bool last=id==6;
            var spawn=last?HiddenCove.Spawn:world.chart.Home(id);
            relics.Step(spawn,0,false);
            Physics.SyncTransforms();
            var ground=last?HiddenCove.Name:"Field"+id;
            Vector3 result=default;
            float angle=0,best=9999;
            int options=0;
            for(int i=0;i<7600;i++){
                float radius=17+.49f*Sqrt(i);
                var p=spawn+ForestMesh.Rad(i*2.399963f)*radius;
                float floor=last?HiddenCove.Floor(p):world.chart.islands[id].Floor(p);
                if(floor<-70 || last && !HiddenCove.Above(p))continue;
                p.y=floor;
                if(world.trees.paths.Route(id).Wear(p)>.085f)continue;
                bool occupied=false;
                foreach(var site in neighbors.Sites)if(Vector3.ProjectOnPlane(site-p,Vector3.up).sqrMagnitude<8.6f*8.6f){occupied=true;break;}
                if(occupied)continue;
                if(Physics.CheckBox(p+Vector3.up*3.8f,new Vector3(3.25f,2.3f,3.25f),Quaternion.identity,IslandContact.Obstacles,QueryTriggerInteraction.Ignore))continue;
                var rot=Quaternion.LookRotation(Vector3.ProjectOnPlane(p-spawn,Vector3.up));
                float lo=99,hi=-99,entry=0;
                bool good=true;
                for(int j=0;j<25;j++){
                    var t=p+rot*new Vector3((j%5-2)*2.27f,0,(j/5-2)*2.2f);
                    if(!Physics.Raycast(t+Vector3.up*4,Vector3.down,out var hit,8,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore) ||
                        hit.collider.name!=ground || hit.normal.y<.825f || world.pools.At(hit.point)!=null){good=false;break;}
                    lo=Min(lo,hit.point.y);hi=Max(hi,hit.point.y);
                    if(j==2)entry=hit.point.y;
                    if(hi-lo>2.28f){good=false;break;}
                }
                if(!good || hi-entry>1.05f)continue;
                var middle=new Vector3(p.x,hi+.18f,p.z);
                if(Physics.CheckBox(middle+Vector3.up*3,new Vector3(4.6f,2.96f,4.5f),rot,IslandContact.Obstacles,QueryTriggerInteraction.Ignore))continue;
                if(Physics.CheckBox(middle+rot*Vector3.back*5.41f+Vector3.up*1.5f,new Vector3(1.67f,1.34f,1.45f),rot,IslandContact.Obstacles,QueryTriggerInteraction.Ignore))continue;
                float cost=(hi-lo)*4+(hi-entry)*4.7f+radius*.105f;
                options++;
                if(cost<best){result=middle;angle=rot.eulerAngles.y;best=cost;}
                if(options>48 && best<radius*.105f+3.5f)break;
            }
            Debug.Log($"Parcel site {id}: {result:F3} angle {angle:F3} score {best:F3} candidates {options}");
        }
    }
}
#endif
