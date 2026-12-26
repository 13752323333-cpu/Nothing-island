using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CloudStudy {
    [MenuItem("Kongling/Check Cloud Sea")]
    public static void Capture(){
        if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("Use Edit mode for cloud checks.");
        var previous=SceneManager.GetActiveScene();
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        bool asyncShaders=ShaderUtil.allowAsyncCompilation;
        var original=RenderTexture.active;
        try{
            SceneManager.SetActiveScene(scene);
            ShaderUtil.allowAsyncCompilation=false;
            string path=Path.GetFullPath("Build/Photos/Clouds-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
            Directory.CreateDirectory(path);
            var eye=new GameObject("Sea of clouds").AddComponent<Camera>();
            eye.enabled=false;eye.clearFlags=CameraClearFlags.Skybox;
            eye.nearClipPlane=.066f;eye.farClipPlane=1160;eye.fieldOfView=65;
            for(int k=0;k<CloudFlight.Harps.Length;k++){
                var center=CloudFlight.Harps[k];
                var n=CloudFlight.Normal(k);
                var side=Vector3.Cross(n,Vector3.up).normalized;
                var test=new CloudFlight();
                if(test.Cross(center+side*15-n*2,center+side*15+n*2,.05f) ||
                   !test.Cross(center+n*2,center-n*2,.05f) || test.Cross(center-n,center+n,.05f))
                    throw new InvalidOperationException("Wind gate mismatch "+k);
            }
            var world=new Meadow();
            CrossingCheck.Run(world);
            var hero=new Spirit(world);
            var sea=eye.gameObject.AddComponent<CloudSea>();
            using var garden=new WindGarden();
            const int w=1600,h=900;
            void Shot(string name,Vector3 pos,float yaw,float pitch,float time,float zoom=9){
                var rotation=Quaternion.Euler(pitch,yaw,0);
                var focus=pos+Vector3.up*1.47f;
                var camera=focus-rotation*Vector3.forward*zoom;
                eye.transform.SetPositionAndRotation(camera,rotation);
                hero.Put(pos,yaw,27,1,time,-100);
                world.Step(time,eye.transform,pos,0,-1);
                sea.SetHeight(camera.y,time);
                garden.Step(time,pos,yaw,27);
                var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
                var tex=new Texture2D(w,h,TextureFormat.RGB24,false,true);
                try{
                    eye.targetTexture=rt;eye.Render();eye.Render();
                    RenderTexture.active=rt;
                    tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
                    File.WriteAllBytes(Path.Combine(path,name+".png"),tex.EncodeToPNG());
                }finally{
                    eye.targetTexture=null;RenderTexture.active=original;
                    RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(tex);
                }
            }
            // Between islands at low altitude, before volumetric traversal.
            Shot("channel",new Vector3(23,15,84),-17,-24,19);
            Shot("redwoods",new Vector3(66,22,-52),130,6,19);
            Shot("birch",new Vector3(-77,29,68),-53,10,19);
            Shot("first",CloudFlight.Arrival,0,5,9);
            Shot("gate",new Vector3(1,211,8),4,3,12);
            Shot("wings",new Vector3(-59,225,110),36,9,7);
            Shot("sunrise",new Vector3(-64,224,115),24,7,7,7);
            Shot("soar",new Vector3(-59,225,110),21,8,7,7.2f);
            Shot("arc",new Vector3(11,216,17),-9,5,13,7);
            Shot("pod",new Vector3(-95,221,137),18,5,5);
            Shot("dawn",new Vector3(-36,196,34),17,2,14);
            Shot("loft",new Vector3(0,289,-135),23,13,43);
            Shot("sea",new Vector3(33,239,101),-53,18,21,12);
            Shot("through",new Vector3(0,136,-43),0,-8,8);
            Shot("low",new Vector3(0,74,-43),0,-12,6);
            Shot("far",new Vector3(654,200,470),113,11,33,10);
            sea.SetHeight(9,43);
            if(sea.enabled || eye.depthTextureMode!=DepthTextureMode.None)
                throw new InvalidOperationException("Cloud rendering leaked into the forest.");
            Debug.Log("Cloud check passed "+path);
        }finally{
            ShaderUtil.allowAsyncCompilation=asyncShaders;
            RenderTexture.active=original;
            SceneManager.SetActiveScene(previous);
            EditorSceneManager.CloseScene(scene,true);
            EditorUtility.UnloadUnusedAssetsImmediate();
        }
    }
}
