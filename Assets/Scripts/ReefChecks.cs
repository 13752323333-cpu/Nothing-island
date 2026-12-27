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

    // Measure the actual skin before a stroke. Mesh.bounds is inflated
    // for moving tails, so it cannot serve as a ruler.
    void MeasureResidents(List<Mesh> retire){
        int i=isle;
        var limits=new[]{(.08f,.125f),(.019f,.032f),(.84f,1.16f),(.22f,.31f),
            (.236f,.316f),(.197f,.313f),(.276f,.368f)};
        var wild=new[]{(.28f,.39f),(.174f,.201f),(.128f,.151f),(3.6f,4.3f),
            (1.05f,1.37f),(15f,18f),(.194f,.261f)};
        Bounds bounds=default;
        for(int j=0;j<residents.Length;j++){
            var renderer=dockViews[j];
            ReefNeed(renderer.Length==(i==1?2:1),"quay draw count");
            for(int r=0;r<renderer.Length;r++){
                var skin=renderer[r].GetComponent<MeshFilter>().sharedMesh;
                if(j!=0){
                    ReefNeed(skin==dockViews[0][r].GetComponent<MeshFilter>().sharedMesh,"unshared quay model");
                    continue;
                }
                retire.Add(skin);
                var p=skin.vertices;var n=skin.normals;var uv=skin.uv;var faces=skin.triangles;
                if(r==0)bounds=new Bounds(p[0],Vector3.zero);
                float reach=0;
                int errors=0,iris=0;
                for(int k=0;k<p.Length;k++){
                    int band=RoundToInt(-uv[k].y)-32-8*(7+i);
                    if(band==2)iris++;
                    if(band<0 || band>6 || !float.IsFinite(p[k].sqrMagnitude) ||
                        !float.IsFinite(n[k].sqrMagnitude) || n[k].sqrMagnitude<.83f)errors++;
                    reach=Max(reach,(p[k]-DockCentre(i)).magnitude);
                    bounds.Encapsulate(p[k]);
                }
                for(int k=0;k<faces.Length;k+=3){
                    var a=p[faces[k]];
                    if(Vector3.Cross(p[faces[k+1]]-a,p[faces[k+2]]-a).sqrMagnitude<1e-20f)errors++;
                }
                Debug.Log($"Harbor {skin.name}, {faces.Length/3} triangles, invalid {errors}, reach {reach:F3}, eyes {iris}");
                ReefNeed(errors==0 && faces.Length/3<30000 && (i==1 || iris>150),"quay anatomy "+skin.name);
                ReefNeed(reach<=DockRadius[i],"quay radius "+skin.name);
            }
        }
        var school=animals[0];
        var size=new Bounds(Vector3.zero,Vector3.zero);
        foreach(var part in school.GetComponentsInChildren<MeshFilter>()){
            if(part.name.Contains("远景"))continue;
            foreach(var point in part.sharedMesh.vertices)size.Encapsulate(point);
        }
        Vector3 aSize=size.size*school.localScale.x;
        Vector3 bSize=bounds.size*residents[0].localScale.x;
        Debug.Log($"Water size {Fauna[i]} {aSize.ToString("F4")} m, {Neighbors[i]} {bSize.ToString("F4")} m");
        float aLen=i==0 || i==3?aSize.x:i==2?aSize.y:aSize.z;
        float bLen=i==1 || i==5?bSize.y:bSize.z;
        ReefNeed(aLen>=wild[i].Item1 && aLen<=wild[i].Item2,"school size "+Fauna[i]);
        ReefNeed(bLen>=limits[i].Item1 && bLen<=limits[i].Item2,"dock size "+Neighbors[i]);
    }

    // Exercise the actual pair, including the delayed arrival. Verify the
    // surfaces used by the controller, not just the pivots of the two actors.
    void CheckDuet(){
        WelcomeAnswer();
        var mother=animals[0];
        var parent=mother.GetComponents<SphereCollider>();
        var calf=companion.GetComponents<SphereCollider>();
        var skin=mother.GetComponent<MeshFilter>().sharedMesh;
        var feet=Arrival(isle);
        var guest=feet+X*5;
        var ledger=new DewLedger{inkSeed=921};
        Habits=new AnimalDays(ledger);
        float minSpace=float.PositiveInfinity,minDiver=minSpace;
        for(int j=0;j<420;j++){
            if(j==70)feet=mother.TransformPoint(-Z*.682f)-Y;
            if(j==220)guest=companion.TransformPoint(-Z*.682f)-Y;
            Habits.Begin(1/60f,feet);
            Step(16+j/60f,feet,guest);
            var lane=mother.rotation*new Vector3(-.91f,.41461f,0);
            float Extent(Transform actor,SphereCollider[] spheres,Vector3 normal){
                float extent=0,scale=actor.localScale.x;
                foreach(var sphere in spheres){
                    float r=sphere.radius*scale;
                    var offset=actor.rotation*(sphere.center*scale);
                    extent=Max(extent,Vector3.Dot(offset,normal)+r);
                    var q=actor.position+offset;
                    float Gap(Vector3 diver){
                        var d=q-diver;
                        d.y-=Clamp(d.y,.43f,1.54f);
                        return d.magnitude-r;
                    }
                    minDiver=Min(minDiver,Min(Gap(feet),Gap(guest)));
                }
                return extent;
            }
            float gap=Vector3.Dot(companion.position-mother.position,lane)
                -Extent(mother,parent,lane)-Extent(companion,calf,-lane);
            minSpace=Min(minSpace,gap);
        }
        // Bounds may include animated padding. Measure the REST surface.
        var vertices=skin.vertices;
        var bounds=new Bounds(vertices[0],Vector3.zero);
        foreach(var v in vertices)bounds.Encapsulate(v);
        float calfLength=bounds.size.z*companion.localScale.x;
        Debug.Log($"Whale duet: {calfLength:F3} m calf, minimum separation {minSpace:F3} m, diver axis {minDiver:F3} m");
        ReefNeed(parent.Length>0 && parent.Length==calf.Length && minSpace>.13f && minDiver>.53f,"whale clearance");
        ReefNeed(calfLength>4 && calfLength<7.7f && ledger.days.Exists(d=>d.key==InkId.Of(InkId.Ocean,isle,512)),"calf size and identity");
        Habits=null;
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
            sea.MeasureResidents(old);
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
            if(i==TideMoment.Whale)sea.CheckDuet();
            sea.Close();
        }
        sea.Dispose();
        foreach(var mesh in old)ReefNeed(!mesh,"retained last dive");
        Debug.Log($"Reef checks passed. {models} shared pairs, {bodies} swimmers, {frames} two-diver frames, all released.");
    }
}
#endif
