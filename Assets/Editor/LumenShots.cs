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
        readonly bool[] hidden;
        public PosePreview(Transform player){
            skins=player.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            displays=new MeshFilter[skins.Length];
            hidden=new bool[skins.Length];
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
                hidden[i]=source.forceRenderingOff;
                source.forceRenderingOff=true;
            }
        }
        public MeshFilter Display(SkinnedMeshRenderer source)=>displays[Array.IndexOf(skins,source)];
        public void Sample(){
            for(int i=0;i<skins.Length;i++){
                bool visible=skins[i].enabled && skins[i].gameObject.activeInHierarchy && !hidden[i];
                if(displays[i].gameObject.activeSelf!=visible)displays[i].gameObject.SetActive(visible);
                if(!visible)continue;
                // Displays are children of each skin and inherit its scale.
                skins[i].BakeMesh(displays[i].sharedMesh,true);
            }
        }
        public void Dispose(){
            for(int i=0;i<skins.Length;i++){
                skins[i].forceRenderingOff=hidden[i];
                UnityEngine.Object.DestroyImmediate(displays[i].sharedMesh);
                UnityEngine.Object.DestroyImmediate(displays[i].gameObject);
            }
        }
    }


    public static void VerifyMotion(Spirit actor)=>TravelerChecks.VerifyMotion(actor);

    [MenuItem("Kongling/Player/Render Three Views",true)]
    static bool Enabled()=>!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling;
    [MenuItem("Kongling/Player/Render Three Views")]
    public static void Render()=>RenderSet(false);

    [MenuItem("Kongling/Player/Render gesture studies")]
    public static void Gestures()=>RenderSet(true);

    internal static IslandPools PreviewWater(float center){
        var water=new IslandPools(JsonUtility.FromJson<Chart>(Resources.Load<TextAsset>("Isles").text));
        var spring=water.all[0];
        water.all.Clear();water.all.Add(spring);
        spring.x=spring.z=center;spring.level=0;
        return water;
    }

    static void RenderSet(bool gestures){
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
            // Sample the spring away from the gesture test track.
            var water=gestures?PreviewWater(300):null;
            foreach(bool male in new[]{false,true}){
                string name=male?"Rowan":"Muguet";
                var hero=new Spirit(male,water);
                SceneManager.MoveGameObjectToScene(hero.root.gameObject,scene);
                using(var preview=new PosePreview(hero.root)){
                    var body=Array.Find(hero.root.GetComponentsInChildren<SkinnedMeshRenderer>(),s=>s.name=="Body");
                    var joints=body.bones;
                    Vector3 Joint(string key)=>Array.Find(joints,t=>t.name==key).position;
                    void Frame(string caption,Vector3 point,Vector3 side,float radius,Vector3 up){
                        cam.orthographicSize=radius;
                        cam.transform.SetPositionAndRotation(point+side.normalized*6,Quaternion.LookRotation(-side,up));
                        preview.Sample();cam.Render();RenderTexture.active=rt;
                        picture.ReadPixels(new Rect(0,0,1080,1080),0,0);picture.Apply();
                        File.WriteAllBytes(Path.Combine(dir,name+"-"+caption+".png"),picture.EncodeToPNG());
                    }
                    void Shot(string caption,float angle=0,float depth=-.12f,float elevation=.98f,float radius=1.075f){
                        var point=hero.root.TransformPoint(new Vector3(0,elevation,depth));
                        var side=hero.root.rotation*Quaternion.Euler(0,angle,0)*Vector3.forward;
                        Frame(caption,point,side,radius,Vector3.up);
                    }
                    // The fingers and bare feet stay on the actual animated
                    // body. Move only the review camera, relative to the pose.
                    void Hand(string caption,bool wave){
                        var wrist=Joint("Hand.L");
                        var reach=(Joint("Middle.L")-wrist).normalized;
                        var span=(Joint("Little.L")-Joint("Index.L")).normalized;
                        var palm=Vector3.Cross(reach,span).normalized;
                        var center=Vector3.Lerp(wrist,Joint("MiddleTip.L"),.58f)-.01f*span;
                        var side=(wave?palm:-palm)-(wave?.36f:.78f)*span+.15f*reach;
                        Frame(caption,center,side,male?.111f:.104f,wave?reach:-reach);
                    }
                    void Feet(string caption,float angle){
                        var center=(Joint("Foot.L")+Joint("Foot.R")+Joint("Second.L")+Joint("Second.R"))*.25f;
                        var side=hero.root.rotation*Quaternion.Euler(-10,angle,0)*Vector3.forward;
                        Frame(caption,center,side,male?.238f:.224f,Vector3.up);
                    }
                    if(gestures){
                        SpiritGestureChecks.Verify(hero,(tag,actor)=>{
                            bool seated=tag=="Sit"||tag=="Drowse";
                            Shot(tag,0,-.12f,seated?.72f:.98f);
                            Shot(tag+"Angle",seated?80:47,-.12f,seated?.72f:.98f);
                        });
                        foreach(bool together in new[]{false,true}){
                            hero.Put(Vector3.zero,0,0,0,together?121:120,0,16.6f,together);
                            Shot(together?"Together":"Solo",26);
                        }
                        hero.Put(Vector3.zero,0,0,0,123,0,19.9f,true);
                        Shot("Open",17);
                        var p=water.all[0].At(0,0)-Vector3.up*2;
                        for(int k=0;k<4;k++){
                            hero.Put(p,0,3,1,124+.655f*k,-100);
                            Shot("Swim"+k,31,-.14f,1.06f,1.25f);
                            Shot("Stroke"+k,90,-.14f,1.06f,1.25f);
                        }
                    }else{
                        // The exact player prefab in its bind pose. Keep the same
                        // camera throughout to make the two independent layers visible.
                        var wing=Array.Find(hero.root.GetComponentsInChildren<SkinnedMeshRenderer>(),s=>s.name=="Wings");
                        wing.enabled=false;
                        hero.Wardrobe.SetVisible(TravelerSlot.Top,false);
                        hero.Wardrobe.SetVisible(TravelerSlot.Bottom,false);
                        Shot("Base",0,0,.87f,.975f);
                        hero.Wardrobe.SetVisible(TravelerSlot.Top,true);
                        Shot("Top",0,0,.87f,.975f);
                        hero.Wardrobe.SetVisible(TravelerSlot.Bottom,true);
                        hero.Wardrobe.SetVisible(TravelerSlot.Top,false);
                        Shot("Bottom",0,0,.87f,.975f);
                        hero.Wardrobe.SetVisible(TravelerSlot.Top,true);
                        Shot("Dressed",0,0,.87f,.975f);
                        wing.enabled=true;
                        hero.Put(Vector3.zero,0,0,0,0,0);
                        Shot("Front");Shot("Side",90,-.37f);Shot("Back",180);
                        Hand("IdleHand",false);Feet("HoverFeet",male?23:-23);
                        float eyes=male?1.659f:1.565f;
                        Shot("FaceFront",0,0,eyes,.389f);
                        Shot("FaceAngle",32,0,eyes,.397f);
                        Shot("FaceSide",90,-.022f,eyes,.398f);
                        hero.Put(Vector3.zero,0,0,3,.47f,0);Shot("Reach",-39);
                        Hand("GreetingHand",true);
                        hero.Put(Vector3.zero,0,0,2,3.4f,0);Shot("Rest",52,-.18f,.72f,1.03f);
                        Shot("RestSide",90,-.22f,.72f,1.03f);
                        hero.Put(Vector3.up,0,12,1,.44f,0);
                        Shot("Flight",72,-.1f,.93f,1.24f);
                        Feet("FlightFeet",male?-53:53);
                        Shot("FlightBack",180);Shot("FlightSide",90,-.22f,.86f,1.23f);
                        hero.Put(Vector3.up,0,4,1,1.12f,0);
                        Shot("Soar",32);Shot("SoarBack",180);
                        hero.Put(Vector3.zero,0,0,0,0,0);
                        for(int i=1;i<=72;i++){
                            float t=i/60f;
                            hero.Put(Vector3.forward*6*t,0,6,0,t,0);
                            if(i==10)Shot("Push",0,.11f,eyes,.377f);
                            if(i==72){Feet("GlideFeet",male?37:-37);Shot("Skim",26);Shot("SkimSide",90,-.38f);Shot("SkimBack",180);}
                        }
                        // Follow the actual eyelid and cornea keys through the
                        // first idle blink. Keep the lens on the moving eyes.
                        var iris=Array.Find(hero.root.GetComponentsInChildren<SkinnedMeshRenderer>(),s=>s.name=="Iris");
                        var eyeMesh=preview.Display(iris);
                        void EyeFrame(string caption,float offset,float yaw=0){
                            hero.Put(Vector3.zero,0,0,0,(male?.8f:2.53f)+offset,0);
                            iris.BakeMesh(eyeMesh.sharedMesh,true);
                            eyeMesh.sharedMesh.RecalculateBounds();
                            var focus=eyeMesh.transform.TransformPoint(eyeMesh.sharedMesh.bounds.center);
                            var toward=hero.root.rotation*Quaternion.Euler(0,yaw,0)*Vector3.forward;
                            Frame(caption,focus,toward,male?.121f:.118f,Vector3.up);
                        }
                        EyeFrame("EyesOpen",-.19f);
                        EyeFrame("EyesHalf",-.0525f);
                        EyeFrame("EyesClosed",0);
                        Shot("Blink",0,0,eyes,.398f);
                        EyeFrame("EyesAngle",.193f,31);
                    }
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
