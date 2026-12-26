#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

internal sealed partial class Keepsakes {
    [MenuItem("Kongling/Check Keepsakes")]
    static void Check(){
        if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new System.InvalidOperationException("Use Edit mode");
        var prior=SceneManager.GetActiveScene();
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        try{
            SceneManager.SetActiveScene(scene);
            var meadow=new Meadow();
            using var cove=new HiddenCove(meadow.pools);
            using var deep=new DeepSea(false);
            using var havens=new CloudHavens();
            using var memories=new Keepsakes(meadow,deep);
            memories.Verify(havens);
        }finally{
            SceneManager.SetActiveScene(prior);
            EditorSceneManager.CloseScene(scene,true);
            EditorUtility.UnloadUnusedAssetsImmediate();
        }
    }

    public void Verify(CloudHavens havens){
        var camera=new GameObject("Keepsake sight check").AddComponent<Camera>();
        camera.enabled=false;
        try{VerifySight(havens,camera);}
        finally{Release(camera.gameObject);}
    }
    void VerifySight(CloudHavens havens,Camera camera){
        float t=1;
        var ids=new HashSet<int>();
        var lines=new HashSet<string>();
        var titles=new HashSet<string>();
        int failures=0;
        foreach(var patch in patches){
            var center=patch.origin;
            if(patch.area==Area.Sea)sea.Open(patch.id);else sea.Close();
            havens.Step(center,t);Physics.SyncTransforms();
            Step(center,t,true);Physics.SyncTransforms();
            if(patch.sites.Count!=PerChapter)throw new System.Exception("Incomplete chapter "+patch.chapter);
            foreach(var site in patch.sites){
                if(site==null){failures++;continue;}
                var v=site.view;
                var tale=Stories[site.index];
                if(!ids.Add(site.index)||!lines.Add(tale.letter)||!titles.Add(tale.title)||
                    v==null||!v.collider.enabled||v.body.gameObject.layer!=IslandContact.Layer)
                    throw new System.Exception("Missing or repeated object "+tale.title);
                var before=v.body.position;
                var facing=v.body.rotation;
                var scale=v.body.lossyScale;
                bool found=false;
                for(int j=0;j<16&&!found;j++){
                    var q=v.Center+ForestMesh.Rad(j*.3926991f)*1.67f;
                    if(patch.area!=Area.Sea)q.y=v.root.position.y+(site.mount==Mount.Hanging?-2.9f:1.25f);
                    if(Physics.CheckSphere(q,.21f,Solid,QueryTriggerInteraction.Ignore))continue;
                    var player=q-Up;
                    camera.transform.SetPositionAndRotation(q,Quaternion.LookRotation(v.Center-q));
                    Step(player,t+=.15f,true,camera);
                    if(focus!=site||Caption!=tale.title||Story!=tale.line||Reply!=tale.letter||Opacity<.1f)continue;
                    if(Narration!=tale.line+"\n「"+tale.letter+"」" || Listen(player,t)!=Narration)
                        throw new System.Exception("Mismatched wind story "+tale.title);
                    camera.transform.rotation=Quaternion.LookRotation(q-v.Center);
                    Step(player,t,true,camera);
                    if(focus==site)throw new System.Exception("Behind camera "+tale.title);
                    found=true;
                    Step(player+Vector3.right*.23f,t+=.8f,true);
                    if(before!=v.body.position||facing!=v.body.rotation||scale!=v.body.lossyScale)
                        throw new System.Exception("Unstable pose "+Caption);
                }
                if(!found){Debug.LogError("MISS "+site.index+" "+tale.title+" "+before);failures++;}
                Step(before+Up*8,t+=6,true);
                if(Caption!=null)throw new System.Exception("Stuck caption "+Caption);
            }
        }
        sea.Close();
        if(ids.Count!=Stories.Length||failures>0)throw new System.Exception("FAIL "+failures+" of "+Stories.Length);
        Debug.Log("Keepsakes passed "+ids.Count+" unique, physical, readable, fixed poses");
    }
}
#endif
