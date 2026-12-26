#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

internal sealed partial class ForestMesh {
    [MenuItem("Kongling/Check Model Detail")]
    internal static void CheckDetail(){
        void Check(ForestMesh m,int hullTriangles,bool convex){
            int count=m.p.Count;
            if(count==0 || count!=m.normals.Count || count!=m.colors.Count ||
               count!=m.uv.Count || count!=m.grain.Count || m.hard.Count!=3*hullTriangles)
                throw new System.Exception("Invalid model attributes or collision density");
            for(int j=0;j<m.ids.Count;j+=3){
                var a=m.p[m.ids[j]];var b=m.p[m.ids[j+1]];var c=m.p[m.ids[j+2]];
                var cross=Vector3.Cross(b-a,c-a);
                if(!(cross.sqrMagnitude>1e-20f) || (convex && !(Vector3.Dot(a,cross)>0)))
                    throw new System.Exception("Degenerate or reversed model face "+j/3);
                for(int k=j;k<j+3;k++)
                    if(!(Mathf.Abs(m.normals[m.ids[k]].sqrMagnitude-1)<.002f))
                        throw new System.Exception("Invalid model normal");
            }
        }
        var up=Vector3.up;
        foreach(var mode in new[]{Detail.Distant,Detail.World,Detail.Close}){
            var m=new ForestMesh(23,mode);
            m.Box(Vector3.zero,new Vector3(3,.18f,.72f),Color.white);
            Check(m,12,true);
            m=new ForestMesh(23,mode);
            m.Tube(-up,up,.24f,.133f,Color.white,9,5);
            Check(m,32,true);
            m=new ForestMesh(23,mode);
            m.Oval(Vector3.zero,new Vector3(.37f,.041f,.191f),Color.white,1);
            Check(m,0,true);
            m=new ForestMesh(23,mode);
            m.Hoop(Vector3.zero,Vector3.right,up,.7f,.02f,Color.white,5);
            m.Vane(Vector3.zero,up,Vector3.right*.19f,Vector3.back*.17f,Color.white,Color.yellow,5);
            m.Iris(Vector3.zero,Vector3.one*.057f,Color.black,Color.cyan,Color.white,1,3);
            Check(m,0,false);
        }
        Debug.Log("Mesh detail checks passed. Three tiers, original hulls and non-solid ornament.");
    }
}

internal sealed partial class Keepsakes {
    [MenuItem("Kongling/Check Keepsakes")]
    static void Check(){
        if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new System.InvalidOperationException("Use Edit mode");
        ForestMesh.CheckDetail();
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
        finally{IslandResources.Free(camera.gameObject);}
    }
    void VerifySight(CloudHavens havens,Camera camera){
        float t=1;
        var ids=new HashSet<int>();
        var lines=new HashSet<string>();
        var titles=new HashSet<string>();
        int failures=0;
        foreach(var patch in patches){
            var center=patch.origin;
            if(patch.area==Area.Sea){
                sea.Open(patch.id);
                sea.VerifyHarbors();
            }else sea.Close();
            havens.Step(center,t);Physics.SyncTransforms();
            Step(center,t,true);Physics.SyncTransforms();
            int count=patch.area==Area.Sea?PerChapter+2:PerChapter;
            if(patch.sites.Count!=count)throw new System.Exception("Incomplete chapter "+patch.chapter);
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

public sealed partial class DeepSea {
    internal void VerifyHarbors(){
        if(DockAt(Arrival(isle))!=-1 || DockAt(Ruin)!=-1 || DockAt(Pearl)!=-1)
            throw new System.Exception("Harbor overlaps passage "+Names[isle]);
        for(int end=0;end<2;end++){
            var from=Dock(end)+Y*2-Z*9;
            var visitor=Dock(end)+Y*2-Z*3;
            string where=Names[isle]+" "+DockName(end);
            if(IslandContact.Reach(from,Z,6,.42f)<6 ||
                Mathf.Abs(IslandContact.Surface(Relic(end)+Y*.75f)-Dock(end).y)>.12f)
                throw new System.Exception("Blocked waterfront or missing deck "+where);
            if(DockAt(Relic(end))!=end || WindStory.Detail(WindStory.Sea+isle,visitor,null,this)!=HarborStory(end))
                throw new System.Exception("Wrong harbor story "+where);
            // Same instant and observer, with and without the bell. Only this pair may react.
            float t=14+end*6;
            VisitNeighbors(t,visitor-Origin);
            var pose=new Matrix4x4[residents.Length];
            for(int j=0;j<pose.Length;j++)pose[j]=residents[j].localToWorldMatrix;
            int progress=Progress;
            if(Call(visitor,t-1.35f)==null || Progress!=progress)
                throw new System.Exception("Harbor changed a ruin or cave "+where);
            VisitNeighbors(t,visitor-Origin);
            for(int j=0;j<pose.Length;j++)
                if((pose[j]!=residents[j].localToWorldMatrix)!=(j/2==end))
                    throw new System.Exception("Wrong response to bell "+where+" "+j);
        }
    }
}
#endif
