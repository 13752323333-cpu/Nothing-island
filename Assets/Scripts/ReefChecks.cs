#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class DeepSea {
    static void ReefNeed(bool value,string reason){
        if(!value)throw new InvalidOperationException("Reef: "+reason);
    }
    static int Topology(Mesh skin,int type,bool near,bool mantle=false){
        var points=skin.vertices;
        var normal=skin.normals;
        var paint=skin.uv;
        var faces=skin.triangles;
        int count=faces.Length/3,failed=0,zones=0;
        float radius=0;
        var pivot=type==0?-Y*1.19f:type==5?-Z*.11f:Z*FinOffset[type];
        for(int i=0;i<points.Length;i++){
            radius=Max(radius,(points[i]-pivot).magnitude);
            ReefNeed(float.IsFinite(points[i].sqrMagnitude) && float.IsFinite(normal[i].sqrMagnitude)
                && normal[i].sqrMagnitude>.85f,"bad normal or position "+skin.name);
            if(!mantle){
                int zone=RoundToInt(-paint[i].y)-32-type*8;
                ReefNeed(zone>=0 && zone<=6,"skin lost a motion tag");
                zones|=1<<zone;
            }
        }
        for(int i=0;i<faces.Length;i+=3){
            var a=points[faces[i]];
            var area=Vector3.Cross(points[faces[i+1]]-a,points[faces[i+2]]-a);
            if(area.sqrMagnitude<1e-19f)failed++;
        }
        Debug.Log($"REEF {skin.name} tris {count} collapsed {failed} reach {radius:F3} zones {zones}");
        if(!mantle && type!=0)ReefNeed((zones&4)!=0,"missing iris");
        ReefNeed(failed==0 && count>12 && count<(near?30000:7000),"topology "+skin.name);
        ReefNeed(radius<(type==5?.77f:FinRadius[type]),"course radius "+skin.name);
        return count;
    }

    public static void CheckShoals(){
        ReefNeed(Application.isBatchMode,"batch mode only");
        using var sea=new DeepSea(false);
        int models=0,bodies=0,frames=0;
        var block=new MaterialPropertyBlock();
        var old=new List<Mesh>();
        for(int i=0;i<7;i++){
            sea.Open(i);
            foreach(var mesh in old)ReefNeed(!mesh,"retained an old LOD");
            old.Clear();
            var seen=new HashSet<Mesh>();
            int young=i==TideMoment.Whale?1:26;
            for(int j=0;j<38;j++){
                if(i==TideMoment.Whale && j==0)continue;
                int species=j>=young?5:i;
                var actor=sea.animals[j];
                var group=actor.GetComponent<LODGroup>();
                var lod=group.GetLODs();
                ReefNeed(lod.Length==2 && group.enabled && lod[0].screenRelativeTransitionHeight>lod[1].screenRelativeTransitionHeight,"detail transition");
                int fine=0,coarse=0;
                for(int k=0;k<2;k++){
                    ReefNeed(lod[k].renderers.Length==(species==0?2:1),"body and veil");
                    foreach(var item in lod[k].renderers){
                        ReefNeed(item && item.transform.IsChildOf(actor),"shared a renderer with another swimmer");
                        var skin=item.GetComponent<MeshFilter>().sharedMesh;
                        if(!seen.Add(skin))continue;
                        bool mantle=item.sharedMaterial==sea.veil;
                        int tris=Topology(skin,species,k==0,mantle);
                        if(k==0)fine+=tris;else coarse+=tris;
                        old.Add(skin);
                    }
                }
                if(j==0 || j==young){
                    ReefNeed(fine>coarse*2 && coarse>80,"lod ratio "+actor.name);
                    models++;
                }
                bodies++;
            }
            ReefNeed(seen.Count==(i==0?6:i==TideMoment.Whale?2:4),"unshared mesh "+i);
            var at=Arrival(i);
            int pick=i==TideMoment.Whale?1:0;
            for(int j=0;j<182;j++){
                float t=12+j/60f;
                var focus=sea.animals[pick].position;
                var visitor=j>=3 && j<67?focus-Y:at+X*7;
                var player=j>=111?focus-Y:at;
                sea.Step(t,player,visitor);
                foreach(var r in sea.fishViews[pick]){
                    r.GetPropertyBlock(block);
                    var state=block.GetVector(FinBeat);
                    ReefNeed(float.IsFinite(state.sqrMagnitude) && state.w>0 && state.x==sea.beat[pick],"lost stroke");
                }
                if(j==55 || j==171)ReefNeed(sea.alarm[pick]>.55f,"did not notice a diver "+i+" frame "+j);
                if(j==102)ReefNeed(sea.alarm[pick]<.58f,"did not settle "+i);
                frames++;
            }
            sea.Close();
        }
        sea.Dispose();
        foreach(var mesh in old)ReefNeed(!mesh,"retained last dive");
        Debug.Log($"Reef checks passed. {models} shared pairs, {bodies} swimmers, {frames} two-diver frames, all released.");
    }
}
#endif
