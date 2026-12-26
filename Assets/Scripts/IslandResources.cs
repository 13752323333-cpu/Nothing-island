using UnityEngine;
using System.Collections.Generic;

internal static class IslandResources {
    internal static void Free(Object item){
        if(!item)return;
        if(Application.isPlaying)Object.Destroy(item);
        else Object.DestroyImmediate(item);
    }

    // Only for hierarchies which own their generated meshes. A shoal or a
    // collision hull can reference the same mesh from several components.
    internal static void FreeMeshes(Transform root,bool colliders=false){
        if(!root)return;
        root.gameObject.SetActive(false);
        var used=new HashSet<Mesh>();
        foreach(var f in root.GetComponentsInChildren<MeshFilter>(true))used.Add(f.sharedMesh);
        if(colliders)foreach(var c in root.GetComponentsInChildren<MeshCollider>(true))used.Add(c.sharedMesh);
        foreach(var mesh in used)Free(mesh);
        Free(root.gameObject);
    }
}
