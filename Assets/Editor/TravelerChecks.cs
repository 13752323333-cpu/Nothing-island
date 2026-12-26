using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// These checks also run in batch mode without the islands or a user save.
public static class TravelerChecks {
    internal static void RequireResources(){
        foreach(var shader in new[]{"Traveler","TravelerDawn"}){
            var s=Resources.Load<Shader>(shader);
            if(!s || ShaderUtil.ShaderHasError(s))throw new InvalidDataException("Check shader "+shader);
        }
        if(!Resources.Load<Texture2D>("Travelers/Glade"))throw new FileNotFoundException("Travelers/Glade");
        foreach(string name in new[]{"Muguet","Rowan"}){
            string folder="Travelers/"+name+"/";
            if(!Resources.Load<GameObject>(folder+"Figure"))throw new FileNotFoundException(folder+"Figure.fbx");
            foreach(string paint in new[]{"Face","Iris","Hair","Body","Wing"}){
                var map=Resources.Load<Texture2D>(folder+paint);
                if(!map)throw new FileNotFoundException(folder+paint);
            }
        }
    }

    [MenuItem("Kongling/Player/Verify traveler assets")]
    public static void VerifyAssets(){
        RequireResources();
        foreach(string name in new[]{"Muguet","Rowan"}){
            string folder="Travelers/"+name+"/";
            var prefab=Resources.Load<GameObject>(folder+"Figure");
            if(!prefab)throw new InvalidDataException(name);
            var skins=prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if(skins.Length!=5 || skins.Any(s=>s.bones.Length!=48 || s.bones.Any(b=>!b)))
                throw new InvalidDataException("Incomplete skeleton "+name);
            int count=0;
            foreach(var r in skins){
                var mesh=r.sharedMesh;
                for(int i=0;i<mesh.subMeshCount;i++)count+=(int)mesh.GetIndexCount(i)/3;
            }
            if(count!=(name=="Muguet"?197356:165994))throw new InvalidDataException("Geometry "+name+" "+count);
            if(skins.Single(s=>s.name=="Wings").sharedMesh.subMeshCount!=2)
                throw new InvalidDataException("Missing wing veins");
            foreach(string paint in new[]{"Face","Iris","Hair","Body","Wing"}){
                var map=Resources.Load<Texture2D>(folder+paint);
                if(!map || map.width<1024)throw new InvalidDataException(folder+paint);
            }
            Debug.Log(name+" verified. "+count+" triangles, 48 bones, 5 textures.");
        }
    }

    static void TestHover(Spirit actor,int hz,float speed){
        var origin=Vector3.zero;
        float min=100,max=0;
        int frames=hz*5;
        var previous=new Vector3[2];
        float travel=0;
        int lead=actor.Male?0:1;
        for(int i=0;i<=frames;i++){
            float t=12+(float)i/hz;
            origin.z=speed*i/hz;
            actor.Put(origin,0,speed,0,t,0);
            var front=actor.Sole(lead)-origin;
            var back=actor.Sole(1-lead)-origin;
            min=Mathf.Min(min,Mathf.Min(front.y,back.y));max=Mathf.Max(max,Mathf.Min(front.y,back.y));
            if(front.z<back.z+.027f)throw new InvalidDataException("Legs exchanged on glide "+front+" "+back);
            for(int side=0;side<2;side++){
                var foot=actor.Sole(side);
                if(i!=0 && speed>0){
                    float v=(foot.z-previous[side].z)*hz;
                    travel=Mathf.Max(travel,Mathf.Abs(speed-v));
                    if(v<speed*.68f)throw new InvalidDataException("Foot pinned during glide "+v);
                }
                previous[side]=foot;
            }
            if((actor.root.position-origin).sqrMagnitude>1e-9f)throw new InvalidDataException("Motor interfered");
        }
        if(min<.079f || max>.225f || max-min<.02f)
            throw new InvalidDataException("Hover height "+min+".."+max);
        Debug.Log($"Hover {hz} Hz at {speed} m/s, sole clearance {min:F3}..{max:F3}, speed deviation {travel:F3}");
    }

    public static void VerifyMotion(Spirit actor){
        foreach(int hz in new[]{30,60,120}){
            TestHover(actor,hz,0);TestHover(actor,hz,3.7f);TestHover(actor,hz,6.1f);TestHover(actor,hz,8.65f);
        }
        var skins=actor.root.GetComponentsInChildren<SkinnedMeshRenderer>();
        var eyes=skins.Single(r=>r.name=="Iris");
        var face=skins.Single(r=>r.name=="Face");
        float Shape(SkinnedMeshRenderer r,string key)=>r.GetBlendShapeWeight(r.sharedMesh.GetBlendShapeIndex(key));
        float smile=0,blink=0,brow=0,right=0,left=0;
        int frames=0;
        var mesh=new Mesh();
        try{
            for(int k=0;k<=660;k++){
                float t=k/60f;
                float speed=k<60||k>=420?0:6;
                float turn=k<=60?0:k<120?(k-60)*1.2f:k<240?72-(k-120)*.9f:-36;
                var pos=Vector3.forward*Mathf.Clamp((t-1)*6,0,36);
                actor.Put(pos,turn,speed,0,t,0);
                float close=Shape(face,"Blink");
                if(Mathf.Abs(close-Shape(eyes,"Blink"))>.01f)throw new InvalidDataException("Blink mismatch");
                blink=Mathf.Max(blink,close);
                if(k>=60 && k<=445){
                    right=Mathf.Max(right,Shape(eyes,"Side glance"));
                    left=Mathf.Max(left,Shape(eyes,"Other glance"));
                    smile=Mathf.Max(smile,Shape(face,"Open smile"));
                    brow=Mathf.Max(brow,Shape(face,"Curious"));
                }
                if(k%80!=0)continue;
                foreach(var r in skins){
                    r.BakeMesh(mesh,true);
                    if(mesh.vertexCount!=r.sharedMesh.vertexCount || !(mesh.bounds.size.sqrMagnitude<12))
                        throw new InvalidDataException("Invalid skin "+r.name);
                    if(r.name=="Body"){
                        float y=float.PositiveInfinity;
                        var matrix=r.transform.localToWorldMatrix;
                        foreach(var vertex in mesh.vertices)y=Mathf.Min(y,matrix.MultiplyPoint3x4(vertex).y);
                        if(y<.062f || y>.231f)throw new InvalidDataException("Actual skin height "+y);
                    }
                }
                frames++;
            }
        }finally{UnityEngine.Object.DestroyImmediate(mesh);}
        Debug.Log($"Expression peaks {blink:F1} blink, {smile:F1} smile, {brow:F1} brow, {left:F1}/{right:F1} gaze, {frames} poses baked");
        if(blink<99 || smile<35 || brow<25 || right<20 || left<20)throw new InvalidDataException("Missing facial motion");
        SpiritGestureChecks.Verify(actor);
    }

    [MenuItem("Kongling/Player/Verify both hovering travelers")]
    public static void Run(){
        VerifyAssets();
        foreach(bool male in new[]{false,true}){
            var actor=new Spirit(male);
            try{
                VerifyMotion(actor);
                actor.SetAppearance(!male);actor.Put(Vector3.zero,0,0,0,1,0);
                if(actor.Male==male || actor.root.GetComponentsInChildren<SkinnedMeshRenderer>().Length!=5)
                    throw new InvalidDataException("Traveler switch");
            }finally{UnityEngine.Object.DestroyImmediate(actor.root.gameObject);}
        }
        Debug.Log("Both traveler rigs passed");
    }
}
