using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The hero archive ships separately from Meadow.bytes. Its local poses are
// exported by Blender/petal_rig.py. The two players share all geometry.
public sealed class LumenModel {
    readonly string[] names;
    readonly int[] parents;
    readonly Vector3[] offsets;
    readonly Mesh[] parts;
    readonly LumenMotion.Library dynamics;
    readonly Material ivory,veil,portrait;
    static string Label(BinaryReader r)=>Encoding.ASCII.GetString(r.ReadBytes(16)).TrimEnd('\0');
    static Vector3 V(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    static Material Paint(string resource,string fallback) {
        var graph=Resources.Load<Shader>(resource);
        if(graph==null || !graph.isSupported){
            Debug.LogWarning("Lumen shader unavailable: "+resource+". Check Shader Graph package import.");
            graph=Resources.Load<Shader>(fallback);
        }
        return new Material(graph) { name=resource };
    }
    public static LumenModel Load(){
        var asset=Resources.Load<TextAsset>("LumenSkin");
        if(asset==null)return null;
        using(var reader=new BinaryReader(new MemoryStream(asset.bytes)))return new LumenModel(reader);
    }
    LumenModel(BinaryReader r){
        if(Encoding.ASCII.GetString(r.ReadBytes(4))!="LUM2")throw new InvalidDataException("Unknown Lumen model");
        int count=r.ReadInt32(),pieces=r.ReadInt32();
        // The pearl rig adds separate eye and mouth controls.
        // Older archives remain readable during an asset refresh.
        if(!((count==18 && pieces==7) || ((count==20 && pieces==13) || (count==21 && pieces==10))))throw new InvalidDataException("Lumen joint or surface count");
        names=new string[count];parents=new int[count];offsets=new Vector3[count];
        var bind=new Matrix4x4[count];
        for(int i=0;i<count;i++){
            names[i]=Label(r);parents[i]=r.ReadInt32();offsets[i]=V(r);
            if(parents[i]>=i || parents[i]<-1)throw new InvalidDataException(names[i]);
            bind[i]=Matrix4x4.Translate(-offsets[i]);
            if(parents[i]>=0)bind[i]*=bind[parents[i]];
        }
        parts=new Mesh[pieces];
        for(int i=0;i<pieces;i++){
            string name=Label(r);
            bool skin=name=="Skin";
            int nv=r.ReadInt32(),ni=r.ReadInt32();
            if(nv<=0 || nv>250000 || ni<=0 || ni>1000000 || ni%3!=0)throw new InvalidDataException(name);
            var xyz=new Vector3[nv];var normals=new Vector3[nv];var color=new Color32[nv];
            var weights=skin?new BoneWeight[nv]:null;
            for(int k=0;k<nv;k++){
                xyz[k]=V(r);normals[k]=V(r);
                color[k]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
                if(!skin)continue;
                int a=r.ReadByte(),b=r.ReadByte();float w=r.ReadSingle();
                if(a>=count||b>=count||!(w>=0 && w<=1))throw new InvalidDataException("Skin weight");
                if(w<.5f){int temp=a;a=b;b=temp;w=1-w;}
                weights[k]=new BoneWeight {boneIndex0=a,boneIndex1=b,weight0=w,weight1=1-w};
            }
            int[] tris=new int[ni];
            Buffer.BlockCopy(r.ReadBytes(ni*4),0,tris,0,ni*4);
            Mesh mesh=new Mesh{name=name,indexFormat=nv>65534?IndexFormat.UInt32:IndexFormat.UInt16};
            mesh.vertices=xyz;mesh.normals=normals;mesh.colors32=color;mesh.triangles=tris;
            if(skin){mesh.bindposes=bind;mesh.boneWeights=weights;}
            mesh.RecalculateBounds();
            parts[i]=mesh;
        }
        if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Unexpected Lumen data");
        if(pieces==10){
            var open=Array.Find(parts,m=>m.name=="Petals");
            var closed=Array.Find(parts,m=>m.name=="Folded");
            if(!open || !closed || open.vertexCount!=closed.vertexCount)
                throw new InvalidDataException("Skirt topology");
            // Both poses are exported in matching vertex order. Only one
            // skirt renders at a time, including while folding the knees.
            var delta=closed.vertices;var normals=closed.normals;
            var a=open.vertices;var b=open.normals;
            for(int j=0;j<delta.Length;j++){delta[j]-=a[j];normals[j]-=b[j];}
            open.AddBlendShapeFrame("Gather",100,delta,normals,null);
            for(int j=0;j<delta.Length;j++){delta[j]=-delta[j];normals[j]=-normals[j];}
            closed.AddBlendShapeFrame("Spread",100,delta,normals,null);
        }
        dynamics=new LumenMotion.Library(parts);
        foreach(var part in parts)if(part.name.StartsWith("Veil",StringComparison.Ordinal) && !dynamics.TryGet(part.name,out _))part.UploadMeshData(true);
        ivory=Paint("LumenIvory","Pearl");
        portrait=Paint("LumenFace","LumenIvory");
        veil=Paint("LumenVeil","Gossamer");
    }
    public Dictionary<string,Transform> Attach(Transform root,out LumenMotion motion){
        motion=new LumenMotion(root);
        var byName=new Dictionary<string,Transform>();
        var bones=new Transform[names.Length];
        for(int i=0;i<names.Length;i++){
            var obj=new GameObject(names[i]).transform;
            obj.SetParent(parents[i]<0?root:bones[parents[i]],false);
            obj.localPosition=offsets[i];bones[i]=obj;byName.Add(names[i],obj);
        }
        foreach(Mesh mesh in parts){
            bool membrane=mesh.name.StartsWith("Veil",StringComparison.Ordinal);
            Renderer render;
            if(mesh.name=="Skin"){
                var o=new GameObject("Skin");o.transform.SetParent(root,false);
                var body=o.AddComponent<SkinnedMeshRenderer>();
                body.sharedMesh=mesh;body.bones=bones;body.rootBone=bones[0];
                body.quality=SkinQuality.Bone2;
                body.localBounds=new Bounds(new Vector3(0,.81f,0),Vector3.one*3.6f);
                render=body;
            }else if(dynamics.TryGet(mesh.name,out var pattern)){
                render=motion.Attach(pattern,byName[mesh.name],mesh);
            }else{
                GameObject o=byName[mesh.name].gameObject;
                o.AddComponent<MeshFilter>().sharedMesh=mesh;
                render=o.AddComponent<MeshRenderer>();
            }
            bool head=mesh.name=="BreezeHead" || mesh.name=="Gaze" || mesh.name=="Lids" || mesh.name=="Smile";
            render.sharedMaterial=membrane?veil:head?portrait:ivory;
            render.shadowCastingMode=membrane?ShadowCastingMode.Off:ShadowCastingMode.TwoSided;
            render.receiveShadows=false;
        }
        return byName;
    }
}
