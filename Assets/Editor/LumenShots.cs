using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Character-only review, with no scene changes, player save or scene lighting.
public static class LumenShots {
    // Exercise both wardrobe variants, acceleration, turns, braking and a warp.
    public static void VerifyMotion(Spirit hero){
        var all=hero.root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        var baked=new Mesh();
        try {
            foreach(string group in new[]{"BreezeHead","Lumen","Petals","Folded"}){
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
    [MenuItem("Kongling/Player/Render Three Views",true)]
    static bool Enabled()=>!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling;
    [MenuItem("Kongling/Player/Render Three Views")]
    public static void Render(){
        if(!Enabled())throw new InvalidOperationException("Stop Play before rendering.");
        foreach(string graph in new[]{"LumenIvory","LumenVeil"}){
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
            var skin=Array.Find(hero.root.GetComponentsInChildren<SkinnedMeshRenderer>(),o=>o.sharedMesh.name=="Skin");
            if(!skin || skin.bones.Length!=18)throw new InvalidDataException("Player rig missing");
            baked=new Mesh();
            for(int i=0;i<8;i++){
                int mode=i==4?3:i==7?2:i>4?1:0;
                hero.Put(mode==1?Vector3.up:Vector3.zero,0,i==3||i==6?12:0,mode,.31f*i,0);
                skin.BakeMesh(baked);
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
            void Shot(string view,Vector3 side,float z){
                var center=new Vector3(0,.964f,z);
                cam.transform.SetPositionAndRotation(center+side*6,Quaternion.LookRotation(-side));
                cam.Render();RenderTexture.active=rt;
                picture.ReadPixels(new Rect(0,0,1800,1800),0,0);picture.Apply();
                File.WriteAllBytes(Path.Combine(dir,"Lumen-"+view+".png"),picture.EncodeToPNG());
            }
            Shot("Front",Vector3.forward,0);
            Shot("Side",Vector3.right,-.269f);
            Shot("Back",Vector3.back,0);
            cam.targetTexture=null;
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
