#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

// Build the same rig used in play, in its unanimated bind pose. The small
// binary interchange is consumed by Blender/villagers.py in background mode.
public static class VillagerExport {
    public static void Models(){
        if(!Application.isBatchMode)throw new InvalidOperationException("Use Unity batch mode.");
        const string folder="Build/Villagers/Source";
        Directory.CreateDirectory(folder);
        var mat=new Material(Resources.Load<Shader>("Islanders"));
        VillageMesh.exporting=true;
        try{
            for(int i=0;i<IslandFolk.Names.Length;i++){
                using var actor=new Islander(i,mat);
                var name=(i+1).ToString("00")+"-"+IslandFolk.Names[i];
                File.WriteAllBytes(Path.Combine(folder,name+".png"),actor.facePaint.EncodeToPNG());
                using var stream=new BinaryWriter(File.Create(Path.Combine(folder,name+".rig")));
                Write(stream,actor);
                Debug.Log($"Villager rig {name} {stream.BaseStream.Length} bytes");
            }
        }finally{
            VillageMesh.exporting=false;
            UnityEngine.Object.DestroyImmediate(mat);
        }
    }

    static void Write(BinaryWriter file,Islander actor){
        void Name(string s){
            var bytes=Encoding.UTF8.GetBytes(s);
            file.Write(bytes.Length);file.Write(bytes);
        }
        void Vector(Vector3 v){
            file.Write(v.x);file.Write(v.y);file.Write(v.z);
        }
        file.Write(Encoding.ASCII.GetBytes("ISLE-R01"));
        var nodes=actor.root.GetComponentsInChildren<Transform>(true);
        file.Write(nodes.Length);
        foreach(var node in nodes){
            Name(node.name);
            file.Write(Array.IndexOf(nodes,node.parent));
            Vector(node.position);
        }
        foreach(var node in nodes){
            var skin=node.GetComponent<SkinnedMeshRenderer>();
            var part=node.GetComponent<MeshFilter>();
            var mesh=skin?skin.sharedMesh:part?part.sharedMesh:null;
            if(!mesh){file.Write(0);continue;}
            file.Write(mesh.vertexCount);
            var vertices=mesh.vertices;
            var normals=mesh.normals;
            var colors=mesh.colors32;
            var uv=new List<Vector3>(vertices.Length);
            mesh.GetUVs(0,uv);
            var bones=skin?Array.ConvertAll(skin.bones,b=>Array.IndexOf(nodes,b)):null;
            var weights=skin?mesh.boneWeights:null;
            int rigid=Array.IndexOf(nodes,node);
            for(int i=0;i<vertices.Length;i++){
                Vector(node.TransformPoint(vertices[i]));
                Vector(node.TransformDirection(normals[i]));
                var c=colors[i];
                file.Write(c.r);file.Write(c.g);file.Write(c.b);
                file.Write((byte)Mathf.RoundToInt(uv[i].z));
                file.Write(uv[i].x);file.Write(uv[i].y);
                if(skin){
                    var weight=weights[i];
                    if(weight.weight2>0 || weight.weight3>0)
                        throw new InvalidDataException("Expected two bone weights per vertex");
                    file.Write(bones[weight.boneIndex0]);
                    file.Write(bones[weight.boneIndex1]);
                    file.Write(weight.weight1);
                }else{
                    file.Write(rigid);file.Write(rigid);file.Write(0f);
                }
            }
            var triangles=mesh.triangles;
            file.Write(triangles.Length);
            foreach(int x in triangles)file.Write(x);
            file.Write(mesh.blendShapeCount);
            for(int j=0;j<mesh.blendShapeCount;j++){
                Name(mesh.GetBlendShapeName(j));
                var delta=new Vector3[vertices.Length];
                mesh.GetBlendShapeFrameVertices(j,0,delta,null,null);
                foreach(var d in delta)Vector(node.TransformVector(d));
            }
        }
    }
}
#endif
