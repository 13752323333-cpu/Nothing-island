#if UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using static EchoPassage;

// Render real room meshes, the production traveller and the collision-aware
// camera. These captures can be reproduced without loading a player's save.
public static class EchoReview {
    internal static IslandPools Pools()=>new IslandPools(JsonUtility.FromJson<Chart>(Resources.Load<TextAsset>("Isles").text));
    internal static void Setup(){
        if(!Application.isBatchMode)throw new InvalidOperationException("Use batch mode");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        foreach(string name in new[]{"EchoStone","EchoAir","Traveler","MountainCache","Briar","Wayside","Wilding",
            "DewSprig","Haven","SkyPort","ShoreKin","Islanders","TrailSetting","DewLight","DewWood","WindSilk","MoonBell","CloudSea","Stream","SkyRivers","RainKeeper"}){
            var shader=Resources.Load<Shader>(name);
            if(!shader || !shader.isSupported || ShaderUtil.ShaderHasError(shader))throw new InvalidOperationException("Shader "+name);
        }
    }
    public static void Stills()=>RenderSet(false);
    public static void Gallery()=>RenderSet(true);
    static void RenderSet(bool all){
        Setup();
        const string folder="Build/Vale";
        Directory.CreateDirectory(folder);
        var pools=Pools();
        var cam=new GameObject("Low flight").AddComponent<Camera>();
        cam.enabled=false;cam.clearFlags=CameraClearFlags.SolidColor;
        cam.backgroundColor=new Color(.065f,.12f,.19f);cam.nearClipPlane=.066f;cam.farClipPlane=205;
        bool previous=ShaderUtil.allowAsyncCompilation;
        var old=RenderTexture.active;
        var target=new RenderTexture(1600,900,24,RenderTextureFormat.ARGB32){antiAliasing=4};
        var frame=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
        try{
            ShaderUtil.allowAsyncCompilation=false;
            cam.targetTexture=target;
            for(int id=0;id<(all?Count:2);id++){
                var plan=new EchoPassage(id,3129);
                using var cave=new EchoGrotto(plan);
                var hero=new Spirit(plan.Amethyst);
                var pilot=new EchoPilot(cave,pools);
                var book=new DewLedger();
                void Render(string name,float z,float side,float look){
                    const float t=13.15f;
                    for(int i=0;i<25;i++)cave.Step(t,.12f);
                    pilot.Reset();
                    var start=plan.Ground(side,z);
                    pilot.motor.Reset(EchoGrotto.Origin+start+Vector3.up*.55f,false);
                    var v=plan.Ground(0,look)-start;
                    pilot.face=pilot.yaw=Mathf.Atan2(v.x,v.z)*Mathf.Rad2Deg;
                    pilot.pitch=6;
                    pilot.Move(Vector3.zero,0,.016f);
                    pilot.Compose(cam,hero,t,.016f);
                    cam.Render();RenderTexture.active=target;
                    frame.ReadPixels(new Rect(0,0,frame.width,frame.height),0,0);frame.Apply();
                    File.WriteAllBytes(Path.Combine(folder,name+id+".png"),frame.EncodeToPNG());
                }
                Render("Gate",.5f,0,10);
                Render("Lights",20,-1,28);
                if(all)Render("Bank",20,4.3f,24);
                for(int i=0;i<=Chambers;i++)plan.Attune(plan.stones[plan.Answer(i)],book);
                Render("Bloom",143,-1.7f,151);
                UnityEngine.Object.DestroyImmediate(hero.root.gameObject);
                Debug.Log($"ECHO plate {id} triangles {cave.Triangles}, collidable {cave.Hulls}");
            }
        }finally{
            ShaderUtil.allowAsyncCompilation=previous;
            cam.targetTexture=null;RenderTexture.active=old;
            UnityEngine.Object.DestroyImmediate(frame);
            target.Release();UnityEngine.Object.DestroyImmediate(target);
        }
    }
}
#endif
