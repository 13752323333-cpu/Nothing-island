using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Animation angles are expressed in the traveler's frame. Blender's bone roll
// and the FBX axis conversion are accounted for once, when the rig is attached.
// Palettes are shared by the entrance, the island, and both reflections.
// Unity can unload the native assets between sessions, so recheck the
// cached materials in Palette even with domain reload disabled.
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
internal sealed class TravelerRig {
    public const string Preference="isle.traveler.rowan";
    const float Scale=1.49f;
    public readonly Transform model;
    public readonly Vector3 hip;
    public readonly Joint head,chest,neck;
    public readonly Side[] sides;
    readonly SkinnedMeshRenderer face,eyes;
    readonly int eyelid,cornea,smile,brow,right,left;
    static readonly Material[][] paints=new Material[2][];

    internal sealed class Joint {
        public readonly Transform bone;
        readonly Quaternion basis,inverse,rest;
        internal Quaternion Frame=>bone.rotation*Quaternion.Inverse(basis*rest);
        public Joint(Transform root,Transform t){
            bone=t;rest=t.localRotation;
            basis=Quaternion.Inverse(root.rotation)*t.parent.rotation;
            inverse=Quaternion.Inverse(basis);
        }
        public void Rotate(Quaternion q,float step=360){
            var target=inverse*q*basis*rest;
            bone.localRotation=step>=360?target:Quaternion.RotateTowards(bone.localRotation,target,step);
        }
    }
    internal sealed class Side {
        public readonly Joint thigh,calf,foot,toes,arm,forearm,palm,forewing,hindwing,petal;
        public readonly Joint[] fingers;
        readonly Vector3 toePad,heelPad,handCentre;
        public float extension=1;
        public Vector3 Tip=>toes.bone.TransformPoint(toePad);
        public Vector3 Heel=>foot.bone.TransformPoint(heelPad);
        public Vector3 Hand=>palm.bone.TransformPoint(handCentre);
        public Side(Transform model,Dictionary<string,Transform> bones,int index){
            string suffix=index==0?".L":".R";
            Joint Bone(string name)=>new Joint(model,bones[name+suffix]);
            thigh=Bone("Thigh");calf=Bone("Shin");foot=Bone("Foot");toes=Bone("Toes");
            arm=Bone("UpperArm");forearm=Bone("Forearm");palm=Bone("Hand");
            forewing=Bone("Forewing");hindwing=Bone("Hindwing");petal=Bone("Petal");
            fingers=new[]{Bone("Index"),Bone("Middle"),Bone("Ring"),Bone("Little"),Bone("Thumb")};
            var toe=model.InverseTransformPoint(toes.bone.position);
            var heel=model.InverseTransformPoint(foot.bone.position);
            toePad=toes.bone.InverseTransformPoint(model.TransformPoint(new Vector3(toe.x,0,toe.z+.042f)));
            heelPad=foot.bone.InverseTransformPoint(model.TransformPoint(new Vector3(heel.x,0,heel.z-.042f)));
            handCentre=palm.bone.InverseTransformPoint(Vector3.Lerp(palm.bone.position,fingers[1].bone.position,.83f));
        }
    }

    static Material[] Palette(string path,bool male){
        int id=male?1:0;
        if(paints[id]!=null && paints[id][0])return paints[id];
        var shader=Resources.Load<Shader>("Traveler");
        if(!shader)throw new InvalidOperationException("Missing Traveler shader");
        var maps=new[]{"Face","Iris","Hair","Body","Wing","Veins"};
        var materials=new Material[maps.Length];
        for(int i=0;i<maps.Length;i++){
            string key=maps[i];
            var m=new Material(shader){name=key,hideFlags=HideFlags.DontSaveInEditor|HideFlags.DontSaveInBuild};
            if(i<5){
                m.mainTexture=Resources.Load<Texture2D>(path+key);
                if(!m.mainTexture)throw new InvalidOperationException("Missing "+path+key);
            }
            m.SetFloat("_Surface",i);
            if(i==4){
                m.SetInt("_Source",(int)BlendMode.SrcAlpha);
                m.SetInt("_Destination",(int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_Depth",0);
                m.SetOverrideTag("RenderType","Transparent");
                m.renderQueue=(int)RenderQueue.Transparent;
            }
            materials[i]=m;
        }
        return paints[id]=materials;
    }

    public TravelerRig(Transform anchor,bool male){
        string name=male?"Rowan":"Muguet";
        string path="Travelers/"+name+"/";
        var prefab=Resources.Load<GameObject>(path+"Figure");
        if(!prefab)throw new InvalidOperationException("Missing "+path+"Figure");
        model=UnityEngine.Object.Instantiate(prefab,anchor,false).transform;
        model.name=name;
        model.localScale=Vector3.one*Scale;
        var bones=new Dictionary<string,Transform>();
        foreach(var t in model.GetComponentsInChildren<Transform>(true)){
            t.gameObject.layer=anchor.parent.gameObject.layer;
            bones.Add(t.name,t);
        }
        var palette=Palette(path,male);
        foreach(var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
            switch(skin.name){
            case "Face": face=skin;skin.sharedMaterial=palette[0];break;
            case "Iris": eyes=skin;skin.sharedMaterial=palette[1];break;
            case "Hair": skin.sharedMaterial=palette[2];break;
            case "Body": skin.sharedMaterial=palette[3];break;
            case "Wings": skin.sharedMaterials=new[]{palette[4],palette[5]};break;
            default: throw new InvalidOperationException("Unexpected character mesh "+skin.name);
            }
            skin.quality=SkinQuality.Bone4;
            skin.shadowCastingMode=skin.name=="Wings"?ShadowCastingMode.Off:ShadowCastingMode.TwoSided;
            skin.receiveShadows=false;
            skin.localBounds=new Bounds(skin.localBounds.center,Vector3.one*2.9f);
        }
        hip=anchor.InverseTransformPoint(bones["Hips"].position);
        head=new Joint(model,bones["Head"]);
        neck=new Joint(model,bones["Neck"]);
        chest=new Joint(model,bones["Chest"]);
        sides=new[]{new Side(model,bones,0),new Side(model,bones,1)};
        int Key(SkinnedMeshRenderer renderer,string key){
            int index=renderer.sharedMesh.GetBlendShapeIndex(key);
            if(index<0)throw new InvalidOperationException(name+" expression "+key);
            return index;
        }
        eyelid=Key(face,"Blink");cornea=Key(eyes,"Blink");
        smile=Key(face,"Open smile");brow=Key(face,"Curious");
        right=Key(eyes,"Side glance");left=Key(eyes,"Other glance");
    }

    public void Expression(float close,float happy,float curiosity,float glance){
        float blink=100*Mathf.Clamp01(close);
        face.SetBlendShapeWeight(eyelid,blink);
        eyes.SetBlendShapeWeight(cornea,blink);
        face.SetBlendShapeWeight(smile,100*Mathf.Clamp01(happy));
        face.SetBlendShapeWeight(brow,100*Mathf.Clamp01(curiosity));
        float look=Mathf.Clamp(glance,-1,1)*(100-blink);
        eyes.SetBlendShapeWeight(right,Mathf.Max(0,look));
        eyes.SetBlendShapeWeight(left,Mathf.Max(0,-look));
    }
}
