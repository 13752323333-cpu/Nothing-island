#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor.SceneManagement;
using UnityEngine;

// Batch only. Check the actual shared meshes, two camera levels, collision
// proxies and the trigger history for both local and visiting players.
public static class BeaconChecks {
    static void Need(bool valid,string message){
        if(!valid)throw new InvalidOperationException("Trail instrument "+message);
    }
    public static void Run(){
        Need(Application.isBatchMode,"requires an isolated scene");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var world=new Meadow();
        using var coast=new HiddenCove(world.pools);
        Physics.SyncTransforms();
        Check(world);
        var motor=new SpiritMotor(new GameObject("Walk").transform,world.pools);
        world.CheckApproaches(motor);
        world.beacons.Dispose();
        Need(!GameObject.Find("远岸环径"),"cleanup");
        Debug.Log("Beacon routes passed");
    }
    internal static void Check(Meadow world){
        var sites=world.beacons;
        var root=GameObject.Find("远岸环径").transform;
        var meshes=new HashSet<Mesh>();var hulls=new HashSet<Mesh>();
        int[] triangles=new int[2];
        var wake=world.wake;
        Need(root.childCount==28,"count");
        var away=Vector3.up*400;
        for(int i=0;i<root.childCount;i++){
            var body=root.GetChild(i);var q=sites.Point(i);
            Need(body.position==q && body.name==sites.Name(i),"identity "+i);
            var hull=body.GetComponent<MeshCollider>();
            Need(hull && hull.sharedMesh && hull.sharedMesh.vertexCount<430 && body.gameObject.layer==IslandContact.Layer,"hull "+i);
            hulls.Add(hull.sharedMesh);
            var lod=body.GetComponent<LODGroup>().GetLODs();
            Need(lod.Length==2,"levels");
            var props=new MaterialPropertyBlock();
            float time=40+i*2;
            wake.Clear();
            sites.Step(time,away,wake);
            Need(!sites.Seen(i),"early trigger");
            bool guest=i%2!=0;
            wake.Tick(time+.1f,.02f,guest?away:q,guest,q);
            sites.Step(time+.1f,guest?away:q,wake);
            sites.Step(time+.5f,guest?away:q,wake);
            Need(sites.Seen(i) && sites.Nearby(i/4,q)!=null,"visit "+i);
            for(int level=0;level<2;level++){
                Need(lod[level].renderers.Length==2,"renderer pair");
                foreach(var r in lod[level].renderers){
                    Need(r.sharedMaterial.shader.name=="Kongling/TrailRelic","finish");
                    r.GetPropertyBlock(props);
                    var center=props.GetVector("_Center");
                    Need(Mathf.Abs(center.w-time-.1f)<.001f,"retrigger "+i);
                    var mesh=r.GetComponent<MeshFilter>().sharedMesh;
                    if(!meshes.Add(mesh))continue;
                    var uv=new List<Vector4>();mesh.GetUVs(1,uv);
                    Need(uv.Count==mesh.vertexCount,"hinges");
                    var n=mesh.normals;
                    for(int j=0;j<n.Length;j++){
                        float magnitude=n[j].sqrMagnitude;
                        if(!(magnitude>.98f && magnitude<1.02f))
                            throw new InvalidOperationException(mesh.name+" invalid normal "+j);
                    }
                    triangles[level]+=(int)mesh.GetIndexCount(0)/3;
                }
            }
        }
        wake.Clear();sites.Step(112,away,wake);
        Need(meshes.Count==16 && hulls.Count==4 && triangles[1]<triangles[0]/3,"sharing");
        Debug.Log($"Beacon checks passed: 28 sites, 16 shared meshes, 4 hulls, triangles per island {triangles[0]} / {triangles[1]}");
    }
}
#endif
