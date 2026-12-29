#if UNITY_EDITOR
using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

// Run in an empty editor scene. Exercise the rendered mesh, its real collision
// hull and its own material state on both sides of a sky tile boundary.
public static class HavenChecks {
    static void Need(bool ok,string reason){
        if(!ok)throw new InvalidOperationException("Haven "+reason);
    }

    // At high rates Quaternion.Angle rounds small increments down to zero.
    static float Increment(Quaternion a,Quaternion b){
        var d=Quaternion.Inverse(b)*a;
        return Rad2Deg*2*Atan2(Sqrt(d.x*d.x+d.y*d.y+d.z*d.z),Abs(d.w));
    }

    public static void Run(){
        int steps=0,strikes=0,stations=0,largest=0,hull=0;
        float peak=0,clock=9;
        using var gardens=new CloudHavens();
        foreach(int hz in new[]{24,60,120}){
            float dt=1f/hz;
            for(int i=0;i<CloudHavens.Places.Length;i++){
                clock+=10;
                var baseAt=CloudHavens.Places[i];
                var shift=hz==24?zero:hz==60?right*CloudFlight.Tile:(left-forward)*CloudFlight.Tile;
                var p=baseAt+shift;
                var hero=p+forward*.32f+up*.114f;
                var guest=p+right*2+back*1.93f+up*.16f;
                gardens.Step(hero,clock,guest);
                var root=GameObject.Find(CloudHavens.Names[i]).transform;
                var mobile=root.Find("Breeze");
                var land=root.GetComponent<MeshCollider>();
                var material=mobile.GetComponent<MeshRenderer>().sharedMaterial;
                var gauge=root.GetComponent<CapsuleCollider>();
                var obstacle=mobile.GetComponent<MeshCollider>();
                Need(root.position==p && CloudHavens.Nearby(hero)==i,"tile "+i);
                Need(!gardens.Play(p+back*8,clock),"trigger too far "+i);
                Need(root.GetComponent<MeshRenderer>().sharedMaterial==material,"unexpected material copy");
                Need(i==1?!obstacle:obstacle!=null,"instrument collider "+i);
                int faces=0,solid=0;
                foreach(var part in root.GetComponentsInChildren<MeshFilter>()){
                    var mesh=part.sharedMesh;
                    faces+=(int)mesh.GetIndexCount(0)/3;
                    if(part.TryGetComponent<MeshCollider>(out var shape))solid+=(int)shape.sharedMesh.GetIndexCount(0)/3;
                }
                largest=Max(largest,faces);hull=Max(hull,solid);
                if(hz==24)Debug.Log($"Haven {i} {faces} triangles, {solid} solid");
                for(int side=-1;side<=1;side++){
                    var eye=p+right*(side*.85f)+back*10+up*2.3f;
                    var to=p+forward*1.44f+up*3.1f-eye;
                    Need(!land.Raycast(new Ray(eye,to),out _,to.magnitude),"obstructed arrival "+i+"/"+side);
                }
                if(i==2){
                    for(int k=0;k<4;k++){
                        var brink=ForestMesh.Rad(k*1.53f+.072f)*(CloudHavens.Radius[2]*.9f);
                        float near=30;
                        Vector3 point=default;
                        gardens.NearestFall(p+brink-up*7,ref near,ref point);
                        Need(near<12 && Abs(point.y-p.y+7)<.001f,"silent falls "+k);
                        float previous=1;
                        for(int j=1;j<=24;j++){
                            var q=CloudHavens.WaterLine(k,j/25f);
                            Need(q.y<previous,"uphill channel "+k);
                            previous=q.y;
                            Need(land.Raycast(new Ray(p+q+up*3,down),out var hit,7),"empty stream "+k);
                            bool water=gardens.Footing(i,hit)==IslandSound.Fx.Ripple;
                            Need(water && Abs(hit.point.y-p.y-q.y)<.035f,"dry channel "+k+" at "+j+" "+hit.point);
                        }
                    }
                }
                float last=material.GetVector("_Lift")[i];
                float travelled=0;
                for(int j=0;j<4*hz;j++){
                    var before=mobile.rotation;
                    var was=mobile.position;
                    if(j==0 || j==hz/3 || j==hz || j==2*hz || j==2*hz+1){
                        Need(gardens.Play(hero,clock),"unreachable "+i);
                        gardens.Step(hero,clock,guest);
                        Need(Increment(mobile.rotation,before)<.08f,"jump on strike "+i);
                        Need(Abs(material.GetVector("_Lift")[i]-last)<.0001f,"flower jump "+i);
                        strikes++;
                    }
                    clock+=dt;
                    gardens.Step(hero,clock,guest);
                    float speed=Increment(before,mobile.rotation)*hz;
                    peak=Max(peak,speed);
                    travelled+=speed*dt;
                    Need(speed<139 && Distance(was,mobile.position)<dt*2.04f,"instrument step "+i+" "+speed);
                    float pulse=material.GetVector("_Lift")[i];
                    Need(Abs(pulse-last)<7*dt && pulse>=0 && pulse<1.2f,"pulse "+i);
                    last=pulse;
                    if(obstacle){
                        bool Overlap(Vector3 feet)=>Physics.ComputePenetration(gauge,feet,Quaternion.identity,
                            obstacle,mobile.position,mobile.rotation,out _,out float depth) && depth>.0003f;
                        Need(!Overlap(hero) && !Overlap(guest),"obstructed feet "+i);
                    }
                    steps++;
                }
                if(i==0)Debug.Log($"Haven bell at {hz} Hz, {travelled:F3} degrees");
                Need(travelled>12,"stuck "+i+" at "+hz+" Hz, "+travelled);
                stations++;
            }
        }
        // A guest ringing another bell must not cancel the previous pulse.
        var a=CloudHavens.Places[0];var b=CloudHavens.Places[1];
        gardens.Step(a,clock,b);
        gardens.Play(a,clock);gardens.Play(b,clock+.12f);
        gardens.Step(a,clock+.2f,b);
        var light=GameObject.Find(CloudHavens.Names[0]).GetComponent<MeshRenderer>().sharedMaterial.GetVector("_Lift");
        Need(light.x>.2f && light.y>.2f,"lost concurrent strike");
        Debug.Log($"Haven checks passed, {stations} landings, {strikes} strikes, {steps} frames, {peak:F2} deg/s peak, max {largest}/{hull} render/solid");
    }
}
#endif
