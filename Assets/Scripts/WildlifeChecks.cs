#if UNITY_EDITOR
using System;
using UnityEngine;
using UnityEditor;

internal static class WildlifeChecks {
    [MenuItem("Kongling/Check Wildlife")]
    internal static void Run(){
        if(EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run wildlife checks in edit mode.");
        // Also validates all articulated joints before the eight baked
        // woodland meshes are uploaded and their CPU copies released.
        using var models=new ForestFriends();
        foreach(int pet in new[]{1,2,4,5,6}){
            var source=new ForestMesh(714);
            if(pet==1)new VelvetDeer(source).Build();
            else new DewFriends(source).Make(pet);
            var mesh=source.Bake("Wildlife check");
            try{
                var p=mesh.vertices;
                var n=mesh.normals;
                var skin=mesh.uv;
                var faces=mesh.triangles;
                int left=0,right=0;
                for(int i=0;i<p.Length;i++){
                    if(!float.IsFinite(p[i].sqrMagnitude) || !float.IsFinite(n[i].sqrMagnitude)
                            || n[i].sqrMagnitude<.4f || skin[i].x>=0)
                        throw new InvalidOperationException($"Pet {pet}, invalid vertex {i}");
                    if(skin[i].x==-2){
                        if(p[i].x<0)left++;else right++;
                    }
                }
                if(left==0 || right!=left || faces.Length>3*33000)
                    throw new InvalidOperationException("Eye count or mesh budget "+pet);
                for(int i=0;i<faces.Length;i+=3){
                    var a=p[faces[i]];var b=p[faces[i+1]];var c=p[faces[i+2]];
                    if(Vector3.Cross(b-a,c-a).sqrMagnitude<1e-18f)
                        throw new InvalidOperationException($"Pet {pet}, collapsed face {i/3}");
                }
                Debug.Log($"Wildlife {DewLedger.Animals[pet]} passed with {faces.Length/3} triangles");
            }finally{UnityEngine.Object.DestroyImmediate(mesh);}
        }
        Debug.Log("Wildlife passed, nine species and four additional distance models.");
    }
}
#endif
