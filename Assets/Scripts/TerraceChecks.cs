#if UNITY_EDITOR
using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

// Run in a clean scene. Cover both the high flight line and the approach
// from the spring. A visual opening must also fit the player's collision body.
public static class TerraceChecks {
    static void Need(bool valid,int i,string what){
        if(!valid)throw new InvalidOperationException($"Hanging garden {i} {what}");
    }

    static void CheckWheel(SkyIslands islands){
        var wheel=GameObject.Find("Windmill vanes").transform;
        var vanes=wheel.GetComponent<MeshCollider>();
        var gauge=GameObject.Find("Gate tracery").GetComponent<CapsuleCollider>();
        var safe=SkyIslands.Ledges[5]+back*2;
        float t=5;
        islands.TurnMill(safe,t,null);
        foreach(int hz in new[]{24,60,120})foreach(bool guest in new[]{false,true}){
            float dt=1f/hz;
            var start=wheel.rotation;
            var local=new Vector3(Cos(.96f)*5.84f,Sin(.96f)*5.84f,-.52f);
            var feet=wheel.TransformPoint(local)-up*1.015f;
            int stopped=0;
            for(int j=0;j<3*hz;j++){
                var before=wheel.rotation;
                islands.TurnMill(guest?safe:feet,t+=dt,guest?feet:(Vector3?)null);
                if(Quaternion.Angle(before,wheel.rotation)<.04f)stopped++;
                bool hit=Physics.ComputePenetration(gauge,feet,Quaternion.identity,vanes,wheel.position,
                    wheel.rotation,out _,out float depth);
                Need(!hit || depth<.0003f,5,"rotor entered a player");
            }
            float turn=Quaternion.Angle(start,wheel.rotation);
            Need(turn>1.5f && turn<26 && stopped>hz/2,5,$"failed pause at {hz}, guest={guest}, {turn:F2} degrees");
            start=wheel.rotation;
            for(int j=0;j<hz;j++)islands.TurnMill(safe,t+=dt,null);
            turn=Quaternion.Angle(start,wheel.rotation);
            Need(turn>10 && turn<18,5,"failed gentle restart");
        }
    }

    public static void Run(){
        var islands=new SkyIslands();
        int stops=0,lanes=0,doors=0,overflights=0,solid=0,trim=0;
        try{
            Physics.SyncTransforms();
            Need(!islands.Ring(SkyIslands.Ledges[0],4),0,"low island claimed a garden chime");
            CheckWheel(islands);
            var block=new MaterialPropertyBlock();
            foreach(var tile in new[]{zero,(right-back)*CloudFlight.Tile,(left*2+back)*CloudFlight.Tile}){
                for(int i=tile==zero?0:SkyIslands.HighGardens;i<SkyIslands.Ledges.Length;i++){
                    var p=SkyIslands.Ledges[i]+tile;
                    bool high=i>=SkyIslands.HighGardens;
                    if(high)islands.Follow(p);
                    float r=SkyIslands.Radii[i];
                    var root=GameObject.Find(high?"Upper garden "+i:"The sky gate and hanging gardens");
                    var moss=GameObject.Find("Garden tracery and ivy "+i);
                    Need(root && moss,i,"missing ledge");
                    var stone=root.GetComponent<MeshCollider>();
                    var mesh=root.GetComponent<MeshFilter>().sharedMesh;
                    Need(stone.sharedMesh==mesh,i,"different shell");
                    solid=Max(solid,(int)mesh.GetIndexCount(0)/3);
                    trim=Max(trim,(int)moss.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3);
                    for(int j=0;j<=8;j++)for(int k=-1;k<=1;k++){
                        var q=p+right*(k*.73f)+back*(j*.093f*r);
                        Need(stone.Raycast(new Ray(q+up*45,down),out var hit,46),i,"landing hole");
                        Need(Abs(hit.point.y-p.y)<.02f && hit.normal.y>.97f,i,"obstructed approach "+hit.point);
                        if(j==8 && k==0)Need(islands.Footing(i,hit)==IslandSound.Fx.Ripple,i,"spring contact");
                        lanes++;
                    }
                    const int mask=1<<IslandContact.Layer;
                    Need(!Physics.CheckCapsule(p+up*1.04f+back*r*.68f,p+up*1.04f,.94f,mask,
                        QueryTriggerInteraction.Ignore),i,"not enough room to reach centre");
                    if(i==3 || i==12 || i==13){
                        var fly=p+up*((i==3?.239f:.342f)*r);
                        Need(!Physics.CheckCapsule(fly,fly+forward*(r*.833f),.98f,mask,QueryTriggerInteraction.Ignore),
                            i,"blocked arch");
                        doors++;
                    }
                    if(high){
                        var surface=root.GetComponent<MeshRenderer>();
                        surface.GetPropertyBlock(block);
                        var shade=block.GetVectorArray("_Pillars");
                        Need(shade!=null && shade.Length==6 && Abs(shade[0].w)>.03f &&
                            block.GetFloat("_GardenID")==i,i,"missing footprint");
                        Need(islands.Ring(p,7+i),i,"missed E interaction");
                        var chime=surface.sharedMaterial.GetVector("_GardenChime");
                        Need(chime.y==i && new Vector2(chime.x,chime.z).sqrMagnitude<.0001f,i,"displaced chime");
                        var returnPoint=p+up*Min(42,1.54f*r+9);
                        Need(!Physics.CheckSphere(returnPoint,3,mask,QueryTriggerInteraction.Ignore),i,"blocked return");
                        int id=CloudSaddle.Upper+i-SkyIslands.HighGardens;
                        for(int n=0;n<60;n++){
                            var frame=CloudSaddle.Orbit(id,n,p);
                            Need(!Physics.CheckSphere(frame.center,3.5f,mask,QueryTriggerInteraction.Ignore),
                                i,"blocked orbit "+n);
                            overflights++;
                        }
                    }
                    stops++;
                }
            }
        }finally{islands.Dispose();}
        Debug.Log($"Terrace checks passed, {stops} visits, {lanes} approaches, {doors} arches, {overflights} koi positions, largest batches {solid}/{trim} triangles");
    }
}
#endif
