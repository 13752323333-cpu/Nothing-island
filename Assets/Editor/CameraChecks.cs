using System;
using UnityEngine;
using UnityEditor;
using Object=UnityEngine.Object;

// Called inside the isolated additive scene of ForestSmoke. These models
// deliberately include a thin wall facing away from the swimmer.
internal static class CameraChecks {
    const float step=1/60f;
    public static void Run(){
        if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("Use Edit mode");
        var root=new GameObject("Camera clearance test");
        var target=root.transform.position=Vector3.up*970;
        var plane=new Mesh();
        const int mask=1<<IslandContact.Layer;
        const float length=3.06f;
        var back=Vector3.back;
        float boom=0;
        var last=Vector3.zero;
        GameObject Prop(Vector3 offset){
            var obj=new GameObject("Clearance prop");
            obj.layer=IslandContact.Layer;
            obj.transform.SetParent(root.transform,false);
            obj.transform.localPosition=offset;
            return obj;
        }
        Vector3 Follow(Vector3 heading){
            var eye=IslandContact.FollowPosition(target,heading,length,step,ref boom,ref last);
            var v=eye-target;
            if(float.IsNaN(v.sqrMagnitude) || v.magnitude>length+.001f || v.magnitude<.51f ||
               Physics.CheckSphere(eye,.19f,mask,QueryTriggerInteraction.Ignore) ||
               Physics.Linecast(target,eye,mask,QueryTriggerInteraction.Ignore) ||
               Physics.Linecast(eye,target,mask,QueryTriggerInteraction.Ignore))
                throw new Exception("Unsafe camera at "+v+" heading "+heading);
            return v;
        }
        try{
            var initial=Follow(back);
            if((initial-length*back).sqrMagnitude>.0001f)throw new Exception("Unexpected camera zoom");
            var feet=target-Vector3.up*1.04f;
            var close=IslandContact.NearLens(feet,target+back*.56f);
            var between=IslandContact.NearLens(feet,target+back*1.14f);
            if(close.w!=1 || between.w<.3f || between.w>.7f || IslandContact.NearLens(feet,target+initial).w!=0 ||
               IslandContact.NearLens(feet,feet+Vector3.up*3.4f).w!=0 || (Vector3)close!=target+back*.56f)
                throw new Exception("Unexpected near-camera visibility");
            var wall=Prop(back*1.58f).AddComponent<BoxCollider>();
            wall.size=new Vector3(8,6,.12f);
            var roof=Prop(Vector3.up*.76f).AddComponent<BoxCollider>();
            roof.size=new Vector3(7,.16f,6);
            Physics.SyncTransforms();
            if(Follow(back).magnitude<1.18f)throw new Exception("Camera crushed against lintel");
            var prior=Follow(back);
            for(int i=0;i<=360;i++){
                var v=Follow(Quaternion.Euler(0,i,0)*back);
                if(Vector3.Angle(prior,v)>7)throw new Exception("Camera angle jumped at "+i);
                prior=v;
            }
            wall.enabled=roof.enabled=false;
            Physics.SyncTransforms();
            var released=Follow(back);
            if(released.magnitude>=length-.1f)throw new Exception("Camera jumped on release");
            for(int i=0;i<105;i++)released=Follow(back);
            if((released-initial).magnitude>.013f)throw new Exception("Camera failed to recover");
            plane.vertices=new[]{new Vector3(-2,-3,0),new Vector3(-2,3,0),new Vector3(2,3,0),new Vector3(2,-3,0)};
            plane.triangles=new[]{0,1,2,0,2,3};
            Prop(back*1.63f).AddComponent<MeshCollider>().sharedMesh=plane;
            Physics.SyncTransforms();
            boom=0;
            if(Follow(back).z< -1.43f)throw new Exception("Missed one-sided wall");
            Debug.Log("Camera clearance passed: lintel, full orbit, smooth release and reverse face");
        }finally{
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(plane);
        }
    }
}
