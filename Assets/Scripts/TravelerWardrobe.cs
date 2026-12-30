using System;
using System.Collections.Generic;
using UnityEngine;

public enum TravelerSlot {Top, Bottom}

// The character owns the only animated skeleton. Garment prefabs are a source
// of mesh, bind poses and bone names, never additional animated hierarchies.
public sealed class TravelerWardrobe {
    readonly SkinnedMeshRenderer body;
    readonly Dictionary<string,int> byName=new Dictionary<string,int>(StringComparer.Ordinal);
    readonly Transform[] joints;
    readonly Matrix4x4[] rest;
    readonly Material fabric;
    readonly int hips;
    readonly Garment upper,lower;
    float seated,kneeLift;

    sealed class Garment {
        public readonly SkinnedMeshRenderer skin;
        public readonly GameObject original;
        public int lap,half;
        public bool fitted;
        public void Drape(float t,float lift=0){
            if(lap<0)return;
            if(half>=0){
                t=Mathf.Max(t,lift);
                skin.SetBlendShapeWeight(half,100*(1-Mathf.Abs(t*2-1)));
                t=Mathf.Max(0,t*2-1);
            }
            if(fitted)t*=t;
            skin.SetBlendShapeWeight(lap,t*100);
        }
        public Garment(TravelerSlot slot,SkinnedMeshRenderer body,string folder){
            original=Resources.Load<GameObject>(folder+slot);
            if(!original)throw new InvalidOperationException("Missing "+folder+slot);
            var o=new GameObject(slot.ToString()){layer=body.gameObject.layer};
            var t=o.transform;
            t.SetParent(body.transform.parent,false);
            t.SetLocalPositionAndRotation(body.transform.localPosition,body.transform.localRotation);
            t.localScale=body.transform.localScale;
            skin=o.AddComponent<SkinnedMeshRenderer>();
            skin.quality=body.quality;
            skin.shadowCastingMode=body.shadowCastingMode;
            skin.receiveShadows=body.receiveShadows;
            skin.rootBone=body.rootBone;
        }
    }

    internal TravelerWardrobe(string path,SkinnedMeshRenderer skin,Material material){
        body=skin;
        fabric=material;
        hips=body.sharedMesh.GetBlendShapeIndex("Seated hips");
        joints=body.bones;
        rest=body.sharedMesh.bindposes;
        for(int i=0;i<joints.Length;i++)byName.Add(joints[i].name,i);
        upper=new Garment(TravelerSlot.Top,body,path);
        lower=new Garment(TravelerSlot.Bottom,body,path);
        Restore(TravelerSlot.Top);
        Restore(TravelerSlot.Bottom);
    }

    Garment Item(TravelerSlot slot)=>slot switch {
        TravelerSlot.Top=>upper,
        TravelerSlot.Bottom=>lower,
        _=>throw new ArgumentOutOfRangeException(nameof(slot))
    };

    internal void Drape(float sit,float lift=0){
        if(seated==sit && kneeLift==lift)return;
        if(seated!=sit){
            seated=sit;
            if(hips>=0)body.SetBlendShapeWeight(hips,sit*sit*100);
            upper.Drape(sit);
        }
        kneeLift=lift;
        lower.Drape(sit,lift);
    }

    // Property blocks belong to the two pieces of this particular
    // traveler. The body, the other player and the preview share materials.
    MaterialPropertyBlock dye;
    internal void Dress(int id,bool male){
        var style=TravelOutfit.All[id];
        if(id!=0){
            dye??=new MaterialPropertyBlock();
            dye.SetVector("_SilkGround",style.ground);
            dye.SetVector("_SilkPanel",style.panel);
            dye.SetVector("_SilkThread",style.thread);
            dye.SetVector("_SilkCut",new Vector4(id,male?1:0,0,0));
        }
        upper.skin.SetPropertyBlock(id==0?null:dye);
        lower.skin.SetPropertyBlock(id==0?null:dye);
    }

    public bool Visible(TravelerSlot slot)=>Item(slot).skin.enabled;
    public void SetVisible(TravelerSlot slot,bool visible)=>Item(slot).skin.enabled=visible;
    public void Restore(TravelerSlot slot){
        var source=Item(slot).original;
        if(!TryEquip(slot,source))throw new InvalidOperationException("Incompatible "+slot+" on "+body.transform.parent.name);
    }

    // Accept reordered bones, but reject mismatched sizes or rest poses before
    // changing anything on the current outfit. A new UV layout can bring its
    // own material. The initial two pieces share the figure's fabric atlas.
    public bool TryEquip(TravelerSlot slot,GameObject prefab,Material material=null){
        if(!prefab)return false;
        var garment=Item(slot);
        var sources=prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        if(sources.Length!=1)return false;
        var source=sources[0];
        var mesh=source.sharedMesh;
        if(source.name!=garment.skin.name || !mesh || mesh.subMeshCount!=1 ||
           !source.rootBone || source.rootBone.name!=body.rootBone.name)return false;
        var names=source.bones;
        var poses=mesh.bindposes;
        if(names.Length!=joints.Length || poses.Length!=joints.Length)return false;
        var live=new Transform[joints.Length];
        var used=new bool[joints.Length];
        for(int i=0;i<live.Length;i++){
            if(!names[i] || !byName.TryGetValue(names[i].name,out int j) || used[j])return false;
            for(int k=0;k<16;k++)
                if(!(Mathf.Abs(poses[i][k]-rest[j][k])<.0001f))return false;
            used[j]=true;
            live[i]=joints[j];
        }
        var target=garment.skin;
        target.sharedMesh=mesh;
        target.bones=live;
        target.localBounds=body.localBounds;
        target.sharedMaterial=material?material:fabric;
        garment.lap=mesh.GetBlendShapeIndex("Lap fold");
        garment.half=mesh.GetBlendShapeIndex("Half fold");
        int fit=mesh.GetBlendShapeIndex("Seated hips");
        garment.fitted=garment.lap<0 && fit>=0;
        if(garment.fitted)garment.lap=fit;
        garment.Drape(seated,slot==TravelerSlot.Bottom?kneeLift:0);
        target.enabled=true;
        return true;
    }
}
