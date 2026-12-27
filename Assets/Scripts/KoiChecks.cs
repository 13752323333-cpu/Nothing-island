#if UNITY_EDITOR
using System;
using UnityEngine;
using UnityEditor.SceneManagement;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

public static class KoiChecks {
    static void Need(bool ok,string why){
        if(!ok)throw new InvalidOperationException("Cloud koi: "+why);
    }
    public static void Run(){
        Need(Application.isBatchMode,"use an isolated scene");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        for(int k=0;k<4;k++){
            var model=CloudKoi.Make(k%2==1,k>=2);
            try{
                var positions=model.vertices;
                var normals=model.normals;
                var faces=model.triangles;
                int left=0,rightEye=0;
                var uv=model.uv;
                for(int j=0;j<positions.Length;j++){
                    Need(float.IsFinite(positions[j].sqrMagnitude) && Abs(normals[j].sqrMagnitude-1)<.07f,
                        $"mesh {k} bad vertex {j}");
                    if(uv[j].x==7){
                        if(positions[j].x<0)left++;else rightEye++;
                    }
                }
                Need(left>0 && rightEye==left,"eyes "+k);
                for(int j=0;j<faces.Length;j+=3){
                    var a=positions[faces[j]];var b=positions[faces[j+1]];var c=positions[faces[j+2]];
                    if(Cross(b-a,c-a).sqrMagnitude<1e-18f)
                        throw new InvalidOperationException($"Cloud koi {k}, collapsed {j/3}");
                }
                Debug.Log($"KOI mesh {k} {positions.Length} verts, {faces.Length/3} triangles");
            }finally{UnityEngine.Object.DestroyImmediate(model);}
        }
        var world=new Meadow();
        var ports=world.wild.ports;
        var school=ports.shoal;
        int frames=0,peak=0,visits=0,collected=0;
        float t=4;
        foreach(var r in school.routes){
            float dt=1f/30;
            var awake=r.home+r.along*4;
            for(int k=0;k<98;k++){
                bool two=k<72;
                var local=k<23?r.home+up*81:r.home-r.along*(17.6f*Cos(k*dt*1.41f));
                var other=awake+r.across*3.46f;
                t+=dt;
                var eye=r.home-r.along*13+up*3;
                world.wake.Tick(t,dt,local,two,other);
                ports.Step(eye,local,world.wake,t,null);
                ports.wakeArt.Check();
                peak=Max(peak,ports.wakeArt.Count);
                var together=school.Flock(r.number,out int a,out int b,out int following);
                Need(together==6 && a+b==6,"empty lane "+r.number);
                if(k==21)Need(a==0 && b==6,"guest "+r.number);
                if(k==68){
                    Need(a==3 && b==3,"shared "+r.number);
                    collected+=following;
                }
                if(k==97)Need(a==6 && b==0,"release "+r.number);
                frames++;
            }
            visits++;
        }
        Need(collected>=visits*5,"companions did not catch up "+collected);
        Debug.Log($"KOI {visits} routes shared by two visitors, {collected} companions, {frames} frames, peak {peak}");
    }
}
internal sealed partial class SkyShoal {
    internal int Flock(int id,out int local,out int guest,out int following){
        local=guest=following=0;
        foreach(var family in active){
            if(family.route!=id)continue;
            foreach(var f in family.fish){
                if(!f.view.enabled || !float.IsFinite(f.position.sqrMagnitude) || !f.mesh.sharedMesh)
                    throw new InvalidOperationException("Missing swimmer "+id);
                if(f.pilot==0)local++;
                if(f.pilot==1)guest++;
                if((f.position-f.seek).sqrMagnitude<23*23)following++;
                int port=routes[id].port;
                if(port<0)continue;
                var q=ports.docks[port].Local(f.position);
                if(q.y>-7 && q.y<34 && q.x*q.x+q.z*q.z<18.6f*18.6f)
                    throw new InvalidOperationException("Rig collision "+id);
            }
            return family.fish.Length;
        }
        return 0;
    }
}
#endif
