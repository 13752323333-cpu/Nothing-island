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
                var renderer=obj.AddComponent<MeshRenderer>();
                renderer.sharedMaterials=source.sharedMaterials;
                // A freshly baked empty Mesh starts with a zero-size bound.
                // Keep even the very first close-up visible to Camera.Render.
                renderer.localBounds=new Bounds(Vector3.zero,Vector3.one*3);
                source.enabled=false;
            }
        }
        public void Sample(){
            for(int i=0;i<skins.Length;i++){
                if(!skins[i].gameObject.activeInHierarchy)continue;
                    // Displays are children of each skin and inherit its scale.
                    skins[i].BakeMesh(displays[i].sharedMesh,true);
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


    public static void VerifyMotion(Spirit actor)=>TravelerChecks.VerifyMotion(actor);

    [MenuItem("Kongling/Player/Render Three Views",true)]
    static bool Enabled()=>!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling;
    [MenuItem("Kongling/Player/Render Three Views")]
    public static void Render(){
        if(!Enabled())throw new InvalidOperationException("Stop Play before rendering.");
        var shader=Resources.Load<Shader>("Traveler");
        if(!shader||!shader.isSupported||ShaderUtil.ShaderHasError(shader))
            throw new InvalidOperationException("Check Traveler shader");
        var scene=EditorSceneManager.NewPreviewScene();
        var oldTarget=RenderTexture.active;
        var async=ShaderUtil.allowAsyncCompilation;
        var dir=Path.GetFullPath("Build/Photos/Travelers-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
        RenderTexture rt=null;Texture2D picture=null;
        try{
            ShaderUtil.allowAsyncCompilation=false;
            var cam=new GameObject("Character orthographic").AddComponent<Camera>();
            SceneManager.MoveGameObjectToScene(cam.gameObject,scene);
            cam.enabled=false;cam.scene=scene;cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=new Color(.093f,.216f,.234f);cam.orthographic=true;
            cam.nearClipPlane=.05f;cam.farClipPlane=16f;
            rt=RenderTexture.GetTemporary(1080,1080,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
            cam.targetTexture=rt;
            picture=new Texture2D(1080,1080,TextureFormat.RGB24,false);
            Directory.CreateDirectory(dir);
            foreach(bool male in new[]{false,true}){
                string name=male?"Rowan":"Muguet";
                var hero=new Spirit(male);
                SceneManager.MoveGameObjectToScene(hero.root.gameObject,scene);
                using(var preview=new PosePreview(hero.root)){
                    void Shot(string caption,float angle=0,float depth=-.12f,float elevation=.98f,float radius=1.075f){
                        cam.orthographicSize=radius;
                        var point=hero.root.position+new Vector3(0,elevation,depth);
                        var side=Quaternion.Euler(0,angle,0)*Vector3.forward;
                        cam.transform.SetPositionAndRotation(point+side*6,Quaternion.LookRotation(-side));
                        preview.Sample();cam.Render();RenderTexture.active=rt;
                        picture.ReadPixels(new Rect(0,0,1080,1080),0,0);picture.Apply();
                        File.WriteAllBytes(Path.Combine(dir,name+"-"+caption+".png"),picture.EncodeToPNG());
                    }
                    hero.Put(Vector3.zero,0,0,0,0,0);
                    Shot("Front");Shot("Side",90,-.37f);Shot("Back",180);
                    float eyes=male?1.582f:1.483f;
                    Shot("FaceFront",0,0,eyes,.457f);
                    Shot("FaceAngle",32,0,eyes,.463f);
                    Shot("FaceSide",90,-.022f,eyes,.466f);
                    hero.Put(Vector3.zero,0,0,3,.47f,0);Shot("Reach",-39);
                    hero.Put(Vector3.zero,0,0,2,3.4f,0);Shot("Rest",52,-.18f,.72f,1.03f);
                    Shot("RestSide",90,-.22f,.72f,1.03f);
                    hero.Put(Vector3.up,0,12,1,.44f,0);Shot("Flight",72,-.1f,.93f,1.24f);
                    hero.Put(Vector3.zero,0,0,0,0,0);
                    for(int i=1;i<=72;i++){
                        float t=i/60f;
                        hero.Put(Vector3.forward*6*t,0,6,0,t,0);
                        if(i==10)Shot("Push",0,.11f,eyes,.461f);
                        if(i==72){Shot("Skim",26);Shot("SkimSide",90,-.38f);}
                    }
                    hero.Put(Vector3.zero,0,0,0,male?.8f:2.53f,0);
                    Shot("Blink",0,0,eyes,.466f);
                }
                UnityEngine.Object.DestroyImmediate(hero.root.gameObject);
            }
            Debug.Log("Traveler renders "+dir);
        }finally{
            ShaderUtil.allowAsyncCompilation=async;
            RenderTexture.active=oldTarget;
            EditorSceneManager.ClosePreviewScene(scene);
            if(rt)RenderTexture.ReleaseTemporary(rt);
            if(picture)UnityEngine.Object.DestroyImmediate(picture);
            EditorUtility.UnloadUnusedAssetsImmediate();
        }
    }
}
