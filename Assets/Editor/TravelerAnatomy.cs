using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Export Unity's imported triangles and final linear skinning samples for the
// BVH check in Blender/verify_travelers.py. No animation or scene is saved.
public static class TravelerAnatomy {
    [MenuItem("Kongling/Player/Sample hands and feet")]
    public static void Sample(){
        if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("Stop Play before sampling the travelers.");
        var folder=Path.GetFullPath("Build/Checks/Limbs-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
        Directory.CreateDirectory(folder);
        var scene=EditorSceneManager.NewPreviewScene();
        try{
            var spring=LumenShots.PreviewWater(0);
            foreach(var male in new[]{false,true}){
                var actor=new Spirit(male,spring);
                SceneManager.MoveGameObjectToScene(actor.root.gameObject,scene);
                string output=Path.Combine(folder,male?"Rowan.limbs":"Muguet.limbs");
                using(var stream=new BinaryWriter(File.Create(output)))SampleBody(actor,stream);
            }
            Debug.Log("Traveler limb samples "+folder);
        }finally{
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    static void SampleBody(Spirit actor,BinaryWriter stream){
        var skin=actor.root.GetComponentsInChildren<SkinnedMeshRenderer>().Single(s=>s.name=="Body");
        var bones=skin.bones;
        var roots=bones.Where(b=>b.name=="Hand.L" || b.name=="Hand.R" ||
                                 b.name=="Foot.L" || b.name=="Foot.R").ToArray();
        if(roots.Length!=4)throw new InvalidDataException("Missing wrist or ankle");
        var limb=bones.Select(b=>roots.Any(r=>b.IsChildOf(r))).ToArray();
        var source=skin.sharedMesh;
        var triangles=source.triangles;
        stream.Write(Encoding.ASCII.GetBytes("KLI2"));
        stream.Write(source.vertexCount);stream.Write(triangles.Length);
        foreach(int index in triangles)stream.Write(index);
        foreach(var w in source.boneWeights)stream.Write(limb[w.boneIndex0]);
        var mesh=new Mesh();
        int count=0;
        try{
            void Write(string tag){
                skin.BakeMesh(mesh,true);
                if(mesh.vertexCount!=source.vertexCount)throw new InvalidDataException(tag);
                var bytes=Encoding.ASCII.GetBytes(tag);
                stream.Write(bytes.Length);stream.Write(bytes);
                var frame=actor.root.worldToLocalMatrix*skin.transform.localToWorldMatrix;
                foreach(var v in mesh.vertices){
                    var p=frame.MultiplyPoint3x4(v);
                    stream.Write(p.x);stream.Write(p.y);stream.Write(p.z);
                }
                count++;
            }
            Write("RestBones");
            for(int k=0;k<6;k++){
                actor.Cue((SpiritGestures.Gesture)k);
                for(int i=0;i<=236;i++){
                    actor.Put(Vector3.zero,0,0,0,6*k+i/60f,0);
                    if(i>21&&i<215&&i%27==9)Write("idle"+k+"_"+i.ToString("000"));
                }
            }
            var p=Vector3.zero;
            for(int i=0;i<816;i++){
                float t=i/60f;
                float speed=Mathf.Min(14,t*2.24f)*Mathf.Clamp01((13-t)*.5f);
                float heading=57*Mathf.Sin(t*2.2f);
                p+=Quaternion.Euler(0,heading,0)*Vector3.forward*(speed/60f);
                p.y=3*Mathf.Clamp01(t-2)*Mathf.Clamp01(12-t);
                actor.Put(p,heading,speed,p.y>0?1:0,40+t,0);
                if(i%11==9)Write("wind"+i.ToString("000"));
            }
            for(int i=0;i<780;i++){
                float t=i/60f;
                int mode=t<2?3:t>2.4f&&t<6?2:0;
                float wet=Mathf.SmoothStep(0,1,Mathf.Clamp01(t-7))*Mathf.SmoothStep(0,1,Mathf.Clamp01(12-t));
                actor.Put(Vector3.down*wet*2,0,3*wet,mode,60+t,0);
                if(i%15==2)Write("seat"+i.ToString("000"));
            }
            for(int i=0;i<510;i++){
                actor.Put(Vector3.zero,0,0,0,80+i/60f,0,14.1f+i/60f,true);
                if(i%19==4)Write("rain"+i.ToString("000"));
            }
            // Check the gathered hands, full reach and release of each
            // cast, both while still and leaning into a turn in flight.
            for(int flight=0;flight<2;flight++){
                for(int sign=0;sign<=6;sign++){
                    int length=sign==0?29:47;
                    for(int i=-30;i<=length;i++){
                        float t=i/60f;
                        actor.PreviewCast(1f/60,i==0?sign:-1);
                        actor.Put(Vector3.up*(2*flight),flight*70*Mathf.Sin(t*1.6f),
                            flight*7,flight,100+flight*20+sign*2+t,0);
                        if(i==length/5 || i==length*2/5 || i==length*3/5 || i==length*4/5)
                            Write($"cast{flight}_{sign}_{i}");
                    }
                }
            }
            if(count!=252)throw new InvalidDataException("Check pose sampling "+count);
        }finally{
            UnityEngine.Object.DestroyImmediate(mesh);
        }
    }
}
