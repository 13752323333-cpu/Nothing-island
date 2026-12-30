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
    public readonly TravelerWardrobe wardrobe;
    public readonly Transform model;
    public readonly Vector3 hip;
    public readonly Joint head,chest,neck;
    public readonly Side[] sides;
    readonly SkinnedMeshRenderer face,eyes,hair,skinBase;
    readonly Vector3 irisAnchor;
    internal Vector3 Eyes=>head.bone.TransformPoint(irisAnchor);
    readonly int hairLift,bowLift;
    float lifted;
    readonly int eyelid,cornea,smile,brow,right,left;
    static readonly Material[][] paints=new Material[2][];

    // Treat the forearm and cupped palm as a single lever. Aiming the
    // wrist at a point, then rotating it back, can fold the hand through
    // the held object. Here the actual pad is the end effector.
    internal static void Hold(Side arm,Vector3 goal,Vector3 pole,float weight,float dt){
        if(weight<=.0001f)return;
        var shoulder=arm.arm.bone;
        var elbow=arm.forearm.bone;
        var upper=elbow.position-shoulder.position;
        var lower=arm.Hand-elbow.position;
        float a=upper.magnitude,b=lower.magnitude;
        var reach=goal-shoulder.position;
        if(reach.sqrMagnitude<.0001f)return;
        float distance=Mathf.Clamp(reach.magnitude,
            Mathf.Sqrt(a*a+b*b+2*a*b*Mathf.Cos(119*Mathf.Deg2Rad)),
            Mathf.Sqrt(a*a+b*b+2*a*b*Mathf.Cos(17*Mathf.Deg2Rad)));
        var axis=reach.normalized;
        var outward=Vector3.ProjectOnPlane(pole,axis);
        if(outward.sqrMagnitude<.0001f)outward=Vector3.ProjectOnPlane(upper,axis);
        float along=(a*a-b*b+distance*distance)/(2*distance);
        var target=axis*along+outward.normalized*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
        var armGoal=Quaternion.FromToRotation(upper,target)*shoulder.rotation;
        var forearmGoal=Quaternion.FromToRotation(lower,axis*distance-target)*elbow.rotation;
        // Limit the complete pose from the previous frame, before the
        // normal FK pass. Two competing local speed limits could leave
        // the hands suspended above a prop even at full weight.
        var from=shoulder.localRotation;
        var lowerFrom=elbow.localRotation;
        shoulder.rotation=armGoal;
        var lowerTo=Quaternion.Inverse(elbow.parent.rotation)*forearmGoal;
        float w=1-Mathf.Pow(1-Mathf.Clamp01(weight),60*dt);
        float limit=dt>=1?180:dt*342;
        var upperTo=Quaternion.Slerp(from,shoulder.localRotation,w);
        shoulder.localRotation=Quaternion.RotateTowards(arm.upperStart,upperTo,limit);
        elbow.localRotation=Quaternion.RotateTowards(arm.lowerStart,Quaternion.Slerp(lowerFrom,lowerTo,w),limit);
        // The wrist contributes to the pad length. Interpolation at a
        // change of task can still straighten the actual elbow even when
        // the target lies on the allowed arc. Keep a little flexion.
        var humerus=elbow.position-shoulder.position;
        var radius=arm.palm.bone.position-elbow.position;
        float bend=Vector3.Angle(humerus,radius);
        if(bend<7 || bend>127){
            var normal=Vector3.Cross(humerus,radius);
            if(normal.sqrMagnitude<1e-9f)normal=Vector3.Cross(humerus,-pole);
            elbow.rotation=Quaternion.AngleAxis(Mathf.Clamp(bend,7,127)-bend,normal)*elbow.rotation;
        }
    }

    internal sealed class Joint {
        public readonly Transform bone;
        readonly Quaternion basis,inverse,rest;
        internal Quaternion Frame=>bone.rotation*Quaternion.Inverse(basis*rest);
        public Joint(Transform root,Transform t){
            bone=t;rest=t.localRotation;
            basis=Quaternion.Inverse(root.rotation)*t.parent.rotation;
            inverse=Quaternion.Inverse(basis);
        }
        internal void SetFrame(Quaternion q)=>bone.rotation=q*basis*rest;
        public void Rotate(Quaternion q)=>bone.localRotation=inverse*q*basis*rest;
        public void Follow(Quaternion q,float dt,float rate,float speed){
            var target=inverse*q*basis*rest;
            if(dt>=1){bone.localRotation=target;return;}
            var from=bone.localRotation;
            var eased=Quaternion.Slerp(from,target,1-Mathf.Exp(-dt*rate));
            bone.localRotation=Quaternion.RotateTowards(from,eased,dt*speed);
        }
    }
    internal sealed class Side {
        internal readonly FootTravel.Leg leg;
        internal readonly Vector3 humerus,radius,handPad;
        public readonly Joint thigh,calf,foot,toes,clavicle,arm,forearm,palm,forewing,hindwing,petal;
        public readonly Vector3 forearmAxis,handAxis,knuckleAxis,fanAxis;
        public readonly Joint[] fingers,knuckles,tips,digits;
        readonly Vector3 toePad,heelPad,handCentre;
        public float extension=1;
        internal Quaternion upperStart,lowerStart;
        public Vector3 Tip=>digits[0].bone.TransformPoint(toePad);
        public Vector3 Heel=>foot.bone.TransformPoint(heelPad);
        public Vector3 Hand=>palm.bone.TransformPoint(handCentre);
        public Side(Transform model,Dictionary<string,Transform> bones,int index){
            string suffix=index==0?".L":".R";
            Joint Bone(string name)=>new Joint(model,bones[name+suffix]);
            thigh=Bone("Thigh");calf=Bone("Shin");foot=Bone("Foot");toes=Bone("Toes");
            clavicle=Bone("Clavicle");
            arm=Bone("UpperArm");forearm=Bone("Forearm");palm=Bone("Hand");
            forewing=Bone("Forewing");hindwing=Bone("Hindwing");petal=Bone("Petal");
            fingers=new[]{Bone("Index"),Bone("Middle"),Bone("Ring"),Bone("Little"),Bone("Thumb")};
            knuckles=new[]{Bone("IndexMid"),Bone("MiddleMid"),Bone("RingMid"),Bone("LittleMid")};
            tips=new[]{Bone("IndexTip"),Bone("MiddleTip"),Bone("RingTip"),Bone("LittleTip"),Bone("ThumbTip")};
            digits=new[]{Bone("Hallux"),Bone("Second"),Bone("Third"),Bone("Fourth"),Bone("Fifth")};
            // Turn around the rest limb itself so the wrist stays on its arc.
            Vector3 Axis(Joint a,Joint b)=>model.InverseTransformDirection(a.bone.position-b.bone.position).normalized;
            forearmAxis=Axis(forearm,palm);
            handAxis=Axis(palm,fingers[1]);
            // The palm is rolled and the fingers are already curved at rest.
            // Use the fitted knuckles to locate the hinge and the fan plane.
            float side=index==0?-1:1;
            knuckleAxis=side*Vector3.ProjectOnPlane(Axis(fingers[3],fingers[0]),handAxis).normalized;
            fanAxis=side*Vector3.Cross(knuckleAxis,handAxis).normalized;
            var toe=model.InverseTransformPoint(digits[0].bone.position);
            var heel=model.InverseTransformPoint(foot.bone.position);
            toePad=digits[0].bone.InverseTransformPoint(model.TransformPoint(new Vector3(toe.x,0,toe.z+.024f)));
            heelPad=foot.bone.InverseTransformPoint(model.TransformPoint(new Vector3(heel.x,0,heel.z-.031f)));
            handCentre=palm.bone.InverseTransformPoint(Vector3.Lerp(palm.bone.position,fingers[1].bone.position,.83f));
            Vector3 Local(Transform bone)=>model.parent.InverseTransformPoint(bone.position);
            humerus=Local(forearm.bone)-Local(arm.bone);
            radius=Local(palm.bone)-Local(forearm.bone);
            handPad=model.parent.InverseTransformPoint(Hand)-Local(palm.bone);
            leg=new FootTravel.Leg((int)side,Local(thigh.bone),Local(calf.bone),Local(foot.bone),
                model.parent.InverseTransformPoint(Heel),Local(toes.bone),model.parent.InverseTransformPoint(Tip));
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
        // Fit both longer rest poses into the island controller and the entrance frame.
        model.localScale=Vector3.one*(male?1.187f:1.153f);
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
            case "Hair": hair=skin;skin.sharedMaterial=palette[2];break;
            case "Body": skinBase=skin;skin.sharedMaterial=palette[3];break;
            case "Wings": skin.sharedMaterials=new[]{palette[4],palette[5]};break;
            default: throw new InvalidOperationException("Unexpected character mesh "+skin.name);
            }
            skin.quality=SkinQuality.Bone4;
            skin.shadowCastingMode=skin.name=="Wings"?ShadowCastingMode.Off:ShadowCastingMode.TwoSided;
            skin.receiveShadows=false;
            skin.localBounds=new Bounds(skin.localBounds.center,Vector3.one*2.9f);
        }
        wardrobe=new TravelerWardrobe(path,skinBase,palette[3]);
        hip=anchor.InverseTransformPoint(bones["Hips"].position);
        head=new Joint(model,bones["Head"]);
        // Record the centre between the two irises in the bind pose once.
        // Blink keys must not pull focus, and no per-frame mesh bake is needed.
        irisAnchor=head.bone.InverseTransformPoint(eyes.transform.TransformPoint(eyes.sharedMesh.bounds.center));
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
        hairLift=male?-1:hair.sharedMesh.GetBlendShapeIndex("Gather locks");
        bowLift=male?-1:skinBase.sharedMesh.GetBlendShapeIndex("Gather locks");
    }

    public void GatherHair(float amount,float dt){
        if(hairLift<0 || bowLift<0)return;
        // Get clear before the raised elbow arrives. Drape more slowly
        // when the arm drops. The ribbon and plait share one envelope.
        float w=100*Mathf.Clamp01(amount);
        lifted=dt>=1?w:Mathf.Lerp(lifted,w,1-Mathf.Exp(-dt*(w>lifted?31:7)));
        hair.SetBlendShapeWeight(hairLift,lifted);
        skinBase.SetBlendShapeWeight(bowLift,lifted);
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
