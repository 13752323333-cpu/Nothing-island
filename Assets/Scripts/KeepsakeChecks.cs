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

    // Check from the free space in front of each object. This also cycles
    // through scene materials and periodic sky copies using the same pool.
    public void Verify(CloudHavens havens){
        int count=0;
        float t=0;
        var visited=new HashSet<int>();
        foreach(var patch in patches){
            var center=patch.origin;
            if(patch.area==Area.Sea)sea.Open(patch.id);else sea.Close();
            havens.Step(center,t);
            Step(center,t,true);
            if(patch.sites.Count==0)throw new System.Exception("Empty region "+patch.area+" "+patch.id);
            foreach(var site in patch.sites){
                var at=center+site.offset;
                var player=at-Up-Vector3.forward*1.4f;
                t+=5;
                Step(player,t,true);
                if(patch.area==Area.Outlier && world.chart.NeedsRescue(player))
                    throw new System.Exception("Premature rescue at "+at);
                if(focus!=site || Listen(player,t)!=Stories[site.index].line)
                    throw new System.Exception("Unreachable or mismatched keepsake at "+at);
                Step(player,t+.8f,true);
                if(Reply!=Stories[site.index].line || Caption!=Stories[site.index].title ||
                    site.view==null || site.view.root.GetComponentInChildren<Collider>())
                    throw new System.Exception("Broken response at "+at);
                if(visited.Add(site.index)){
                    var art=site.view.model;
                    if(art.body.vertexCount<3 || art.detail.vertexCount<3)
                        throw new System.Exception("Incomplete mesh "+Caption);
                }
                count++;
            }
            if(patch.Sky){
                var at=center+patch.sites[0].offset+Vector3.right*CloudFlight.Tile-Up;
                havens.Step(at,t);Step(at,t,true);
                if(focus!=patch.sites[0])throw new System.Exception("Lost sky keepsake across seam");
            }
            Step(Up*400,t,false);
            if(Caption!=null || Reply!=null || focus!=null || root.childCount!=pool.Count)
                throw new System.Exception("Keepsake leaked between regions");
        }
        if(visited.Count!=Stories.Length)throw new System.Exception("Missing story");
        Debug.Log("Keepsakes passed "+count+" sites, "+visited.Count+" stories, "+patches.Count+" regions");
    }
}
#endif
