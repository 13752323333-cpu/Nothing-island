using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Character-only review, with no scene changes, player save or scene lighting.
public static class LumenShots {
    // Camera.Render can reuse the first skinning pass when an editor command
    // renders several poses within one frame. Sample the bones explicitly.
    internal sealed class PosePreview : IDisposable {
        readonly SkinnedMeshRenderer[] skins;
        readonly MeshFilter[] displays;
        public PosePreview(Transform player){
            skins=player.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            displays=new MeshFilter[skins.Length];
            for(int i=0;i<skins.Length;i++){
                var source=skins[i];
                var obj=new GameObject("Pose preview");
                obj.transform.SetParent(source.transform,false);
                displays[i]=obj.AddComponent<MeshFilter>();
                displays[i].sharedMesh=new Mesh();
                obj.AddComponent<MeshRenderer>().sharedMaterial=source.sharedMaterial;
                source.enabled=false;
            }
        }
        public void Sample(){
            for(int i=0;i<skins.Length;i++){
                if(!skins[i].gameObject.activeInHierarchy)continue;
                skins[i].BakeMesh(displays[i].sharedMesh);
            }
        }
        public void Dispose(){
            for(int i=0;i<skins.Length;i++){
                skins[i].enabled=true;
                UnityEngine.Object.DestroyImmediate(displays[i].sharedMesh);
                UnityEngine.Object.DestroyImmediate(displays[i].gameObject);
            }
        }
    }


    // Exercise both wardrobe variants, acceleration, turns, braking and a warp.
    public static void VerifyMotion(Spirit hero){
        var all=hero.root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        var baked=new Mesh();
        try {
            foreach(string group in new[]{"BreezeHead","Lumen","Petals","Folded","VeilL","VeilR"}){
                var r=Array.Find(all,o=>o.sharedMesh.name==group);
                if(!r||r.bones.Length<3)throw new InvalidDataException("Missing motion: "+group);
                int pose=group=="Folded"?2:0;
                var bones=r.bones;
                var before=new Quaternion[bones.Length];
                var pins=new Vector3[bones.Length];
                var peaks=new float[bones.Length];
                hero.Put(Vector3.zero,0,0,pose,0,0);
                for(int j=1;j<bones.Length;j++){
                    before[j]=bones[j].localRotation;
                    pins[j]=bones[j].localPosition;
                }
                float peak=0,settled=0;
                for(int frame=1;frame<=150;frame++){
                    float t=frame/60f;
                    float u=Mathf.Min(.35f,t);
                    hero.Put(Vector3.right*(u*9),t<.35f?Mathf.Sin(t*18)*57:0,t<.35f?9:0,pose,t,0);
                    for(int j=1;j<bones.Length;j++){
                        if((pins[j]-bones[j].localPosition).sqrMagnitude>1e-10f)
                            throw new InvalidDataException("Drifting attachment: "+group);
                        float swing=Quaternion.Angle(before[j],bones[j].localRotation);
                        if(float.IsNaN(swing) || swing>55)throw new InvalidDataException("Swing limit: "+group);
                        peaks[j]=Mathf.Max(peaks[j],swing);
                        peak=Mathf.Max(peak,swing);
                        if(frame==150)settled=Mathf.Max(settled,swing);
                    }
                    if(frame==18||frame==150){
                        r.BakeMesh(baked);
                        if(baked.vertexCount!=r.sharedMesh.vertexCount||!(baked.bounds.size.magnitude<3.5f))
                            throw new InvalidDataException("Invalid cloth mesh: "+group);
                    }
                }
                for(int j=2;j<bones.Length;j+=2)if(peaks[j]<.08f)
                    throw new InvalidDataException("Static tip: "+group+" "+j);
                if(peak<.8f||settled>peak*.65f)throw new InvalidDataException("Unsettled: "+group);
                Debug.Log(group+" groups "+((bones.Length-1)/2)+" peak "+peak+" settled "+settled);
                hero.Put(new Vector3(36,0,24),0,0,pose,2.52f,0);
                hero.Put(Vector3.zero,0,0,pose,2.54f,0);
            }
        }finally{UnityEngine.Object.DestroyImmediate(baked);}
    }
    // Exercise the runtime gait at different render rates on level ground.
    static void VerifyStride(Spirit hero){
        foreach(int hz in new[]{30,60,120}){
            float slip=0;
            for(int k=0;k<4;k++){
                const float step=.586f;
                int foot=k%2;
                Vector3 contact=default;
                for(int j=0;j<hz/3;j++){
                    float t=(k+j*3f/hz)/3f;
                    hero.Put(Vector3.forward*(t*3*step),0,3*step,0,t,0);
                    Vector3 now=hero.Sole(foot);
                    if(j==0)contact=now;
                    else slip=Mathf.Max(slip,Vector3.Distance(now,contact));
                }
            }
            Debug.Log("Planted foot at "+hz+" Hz, maximum drift in metres "+slip);
            if(!(slip<.003f))throw new InvalidDataException("Foot drift "+hz+" Hz: "+slip);
        }
        // Check the shorter stance window at the full ground speed as well.
        const float maxSpeed=6.1f;
        for(int k=0;k<4;k++){
            Vector3 initial=default;
            for(int frame=0;frame<26;frame++){
                float t=(k*26+frame)*(.218f/26);
                hero.Put(Vector3.forward*(maxSpeed*t),0,maxSpeed,0,t,0);
                Vector3 point=hero.Sole(k%2);
                if(frame==1)initial=point;
                if(frame>1&&frame<=11&&Vector3.Distance(initial,point)>.003f)
                    throw new InvalidDataException("Running foot drift: "+k+" / "+frame+" / "+Vector3.Distance(initial,point));
            }
        }
        Transform pelvis=hero.root.Find("Lumen");
        Vector3 hip=new Vector3(0,.714f,-.012f);
        hero.Put(Vector3.zero,0,0,0,0,0);
        float standing=pelvis.TransformPoint(hip).y;
        for(int i=1;i<=72;i++){
            float t=i/60f;
            float altitude=Mathf.Min(1.2f,6*Mathf.Min(t,1-t));
            hero.Put(Vector3.up*Mathf.Max(0,altitude),Mathf.Sin(t*3.14f)*47,0,i<60?1:0,t,0);
            float y=pelvis.TransformPoint(hip).y;
            if((i==5||i==65)&&y>standing-.025f)throw new InvalidDataException("No crouch at "+i+" height "+y);
            if(i==26&&y<standing+1)throw new InvalidDataException("Flight did not clear ground");
        }
    }
    [MenuItem("Kongling/Player/Render Three Views",true)]
    static bool Enabled()=>!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling;
    [MenuItem("Kongling/Player/Render Three Views")]
    public static void Render(){
        if(!Enabled())throw new InvalidOperationException("Stop Play before rendering.");
        foreach(string graph in new[]{"LumenIvory","LumenVeil","LumenFace"}){
            var shader=Resources.Load<Shader>(graph);
            if(!shader||!shader.isSupported||ShaderUtil.ShaderHasError(shader))
                throw new InvalidOperationException("Check Shader Graph import: "+graph);
        }
        var previous=SceneManager.GetActiveScene();
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        var oldTarget=RenderTexture.active;
        var async=ShaderUtil.allowAsyncCompilation;
        var dir=Path.GetFullPath("Build/Photos/Lumen-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
        RenderTexture rt=null;Texture2D picture=null;Mesh baked=null;
        try{
            ShaderUtil.allowAsyncCompilation=false;
            SceneManager.SetActiveScene(scene);
            var model=LumenModel.Load()??throw new InvalidOperationException("Generate LumenSkin.bytes first.");
            var hero=new Spirit(model);
            VerifyMotion(hero);
            VerifyStride(hero);
            var skin=Array.Find(hero.root.GetComponentsInChildren<SkinnedMeshRenderer>(),o=>o.sharedMesh.name=="Skin");
            if(!skin || skin.bones.Length!=21)throw new InvalidDataException("Player rig missing");
            var gaze=Array.Find(skin.bones,b=>b.name=="Gaze");
            if(!gaze)throw new InvalidDataException("Eyelid pivot missing");
            hero.Put(Vector3.zero,0,0,0,2.53f,0);
            if(gaze.localScale.y>.08f)throw new InvalidDataException("Blink missing");
            baked=new Mesh();
            for(int i=0;i<8;i++){
                int mode=i==4?3:i==7?2:i>4?1:0;
                hero.Put(mode==1?Vector3.up:Vector3.zero,0,i==3||i==6?12:0,mode,.31f*i,0);
                skin.BakeMesh(baked);
                if(gaze.localScale.y<.99f && mode!=2)throw new InvalidDataException("Eye failed to reopen");
                if(float.IsNaN(baked.bounds.size.sqrMagnitude) || baked.bounds.size.magnitude>4)
                    throw new InvalidDataException("Invalid deformation "+i);
            }
            hero.Put(Vector3.zero,0,0,0,0,0);
            var cam=new GameObject("Character orthographic").AddComponent<Camera>();
            cam.enabled=false;cam.scene=scene;cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=new Color(.075f,.231f,.26f);cam.orthographic=true;cam.orthographicSize=1.175f;
            cam.nearClipPlane=.05f;cam.farClipPlane=16f;
            rt=RenderTexture.GetTemporary(1800,1800,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
            cam.targetTexture=rt;
            picture=new Texture2D(1800,1800,TextureFormat.RGB24,false);
            Directory.CreateDirectory(dir);
            using var preview=new PosePreview(hero.root);
            void Shot(string view,Vector3 side,float z,float elevation=.879f,float radius=1.052f){
                cam.orthographicSize=radius;
                var center=new Vector3(0,elevation,z);
                cam.transform.SetPositionAndRotation(center+side*6,Quaternion.LookRotation(-side));
                preview.Sample();cam.Render();RenderTexture.active=rt;
                picture.ReadPixels(new Rect(0,0,1800,1800),0,0);picture.Apply();
                File.WriteAllBytes(Path.Combine(dir,"Lumen-"+view+".png"),picture.EncodeToPNG());
            }
            // Align the three lenses with the SAME frozen head pose, including
            // its idle nod. Only the camera moves between portrait views.
            Transform face=gaze.parent;
            void Portrait(string name,float angle,float depth,float radius){
                Vector3 direction=Quaternion.AngleAxis(angle,Vector3.up)*Vector3.forward;
                Vector3 center=face.TransformPoint(new Vector3(0,.171f,depth));
                cam.orthographicSize=radius;
                cam.transform.SetPositionAndRotation(center+face.TransformDirection(direction)*6,
                    face.rotation*Quaternion.LookRotation(-direction));
                preview.Sample();cam.Render();RenderTexture.active=rt;
                picture.ReadPixels(new Rect(0,0,1800,1800),0,0);picture.Apply();
                File.WriteAllBytes(Path.Combine(dir,"Lumen-"+name+".png"),picture.EncodeToPNG());
            }
            Shot("Front",Vector3.forward,0);
            Portrait("FaceFront",0,0,.321f);
            Portrait("FaceAngle",42,-.184f,.394f);
            Portrait("FaceSide",90,-.115f,.369f);
            Shot("Side",Vector3.right,-.446f);
            Shot("Back",Vector3.back,0);
            Shot("Pearl",new Vector3(.48f,0,1).normalized,.05f,1.474f,.388f);
            hero.Put(Vector3.zero,0,0,3,.45f,0);
            Shot("Reach",new Vector3(-.59f,0,1).normalized,-.04f,.96f,1.28f);
            hero.Put(Vector3.zero,0,0,2,3.4f,0);
            Shot("Rest",new Vector3(1,.16f,.71f).normalized,-.24f,.61f,1.08f);
            hero.Put(Vector3.up,0,12,1,.44f,0);
            Shot("Glide",new Vector3(.86f,.27f,.52f).normalized,0,1.81f,1.4f);
            // Reproduce the profile contact sheet from the actual runtime rig.
            // A separate square target keeps the same scale on all eight poses.
            var tile=RenderTexture.GetTemporary(512,512,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
            var sheet=new Texture2D(2048,1024,TextureFormat.RGB24,false);
            try{
                cam.targetTexture=tile;cam.orthographicSize=1.175f;
                float[] times={0,1/6f,2/6f,3/6f,.52f,.71f,.31f,3.61f};
                for(int i=0;i<8;i++){
                    int state=i<4?0:i==4?3:i==7?2:1;
                    float t=times[i];
                    Vector3 origin=state==1?Vector3.up:Vector3.zero;
                    // Settle the same state before sampling, and carry through
                    // the four successive phases of the ground stride.
                    int warm=i==0?0:i<4?9:20;
                    if(i<4)origin=Vector3.forward*(t*1.758f);
                    for(int n=warm;n>=0;n--){
                        var pos=i<4?origin-Vector3.forward*(n*1.758f/60):origin;
                        hero.Put(pos,0,i<4?1.758f:i==6?12:0,state,t-n/60f,0);
                    }
                    var target=origin+new Vector3(0,i==6?.81f:.93f,i==4?-.25f:i==6?0:i==7?-.25f:-.38f);
                    cam.transform.SetPositionAndRotation(target+Vector3.right*6,Quaternion.LookRotation(Vector3.left));
                    preview.Sample();cam.Render();RenderTexture.active=tile;
                    sheet.ReadPixels(new Rect(0,0,512,512),512*(i%4),512*(1-i/4),false);
                }
                sheet.Apply(false);
                File.WriteAllBytes(Path.Combine(dir,"Lumen-Eight.png"),sheet.EncodeToPNG());
            }finally{
                cam.targetTexture=null;RenderTexture.active=oldTarget;
                RenderTexture.ReleaseTemporary(tile);UnityEngine.Object.DestroyImmediate(sheet);
            }


            Debug.Log("Lumen verified. "+dir);
        }finally{
            ShaderUtil.allowAsyncCompilation=async;
            RenderTexture.active=oldTarget;
            SceneManager.SetActiveScene(previous);
            EditorSceneManager.CloseScene(scene,true);
            if(rt)RenderTexture.ReleaseTemporary(rt);
            if(picture)UnityEngine.Object.DestroyImmediate(picture);
            if(baked)UnityEngine.Object.DestroyImmediate(baked);
            EditorUtility.UnloadUnusedAssetsImmediate();
        }
    }
}
