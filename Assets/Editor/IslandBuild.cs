using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System.IO;
using System.Diagnostics;
using Debug = UnityEngine.Debug;

public static class IslandBuild {
    const string Scene="Assets/Scenes/Meadow.unity";
    static bool Ready => File.Exists("Assets/Resources/Meadow.bytes") && File.Exists("Assets/Resources/Isles.json") &&
        File.Exists("Assets/Resources/OldElder/Grove.bytes") && File.Exists("Assets/Resources/OldElder/Sprigs.png") &&
        File.Exists("Assets/Resources/OldElder/Elder.bytes") && File.Exists("Assets/Resources/OldElder/Canopy.png") &&
        File.Exists("Assets/Resources/Loam.png") &&
        File.Exists("Assets/Resources/OldElder/Litter.png") &&
        File.Exists("Assets/Resources/OldElder/BarkColor.png") && File.Exists("Assets/Resources/OldElder/BarkNormal.png") &&
        File.Exists("Assets/Resources/OldElder/BarkMask.png");

    [MenuItem("Kongling/Open Meadow")]
    public static void OpenMeadow(){
        if(!EditorApplication.isPlayingOrWillChangePlaymode &&
            UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene);
    }

    [MenuItem("Kongling/Generate with Blender")]
    public static void Generate(){
        if(EditorApplication.isPlayingOrWillChangePlaymode){
            EditorUtility.DisplayDialog("空灵岛","请先退出运行模式。","确定");return;
        }
        string exe=EditorUtility.OpenFilePanel("选择 Blender 5 的可执行文件","","");
        if(string.IsNullOrWhiteSpace(exe))return;
        if(Ready && !EditorUtility.DisplayDialog("重新生成群岛","将更新生成的地图、树木、树皮贴图、精灵和 Blender 文件。请先另存手工修改。","生成","取消"))return;
        var root=Directory.GetParent(Application.dataPath).FullName;
        var args="-b --factory-startup --python-exit-code 1 --python \""+Path.Combine(root,"Blender","generate.py")+"\"";
        var start=new ProcessStartInfo(exe,args){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=root};
        try{
            EditorUtility.DisplayProgressBar("空灵岛","正在生成群岛、密林和精灵…",.5f);
            using(var p=Process.Start(start)){
                if(p==null)throw new InvalidOperationException("Could not launch Blender");
                p.WaitForExit();
                if(p.ExitCode!=0||!Ready)throw new Exception("Generation failed. Check Blender 5.3, Node.js on PATH, and the generator log.");
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("空灵岛已生成。打开 Meadow 场景并按 Play。");
        }finally{EditorUtility.ClearProgressBar();}
    }
    [MenuItem("Kongling/Check Islands")]
    public static void CheckIslands(){
        var game=UnityEngine.Object.FindAnyObjectByType<IslandGame>();
        if(!EditorApplication.isPlaying||game==null)throw new InvalidOperationException("Enter Play mode in Meadow.");
        game.AuditMap();
    }

    [MenuItem("Kongling/Build Windows")]
    public static void Windows(){
        TravelerChecks.RequireResources();
        if(!Ready)throw new InvalidOperationException("Run Kongling > Generate with Blender first.");
        PlayerSettings.companyName="Kongling";
        PlayerSettings.productName="Kongling";
        PlayerSettings.runInBackground=true;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth=1440;
        PlayerSettings.defaultScreenHeight=810;
        Directory.CreateDirectory("Build/Windows");
        var report=BuildPipeline.BuildPlayer(new[]{Scene},"Build/Windows/Kongling.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Build failed: "+report.summary.totalErrors);
        File.WriteAllText("Build/Windows/HighFPS.cmd","@start \"\" \"%~dp0Kongling.exe\" -uncapped\r\n");
        Debug.Log("Built "+report.summary.outputPath);
    }
}

// Preserve linear packed channels when regenerating textures.
internal sealed class GroveMapSettings : AssetPostprocessor {
    void OnPreprocessTexture(){
        bool soil=assetPath=="Assets/Resources/Loam.png";
        if(!soil&&!assetPath.StartsWith("Assets/Resources/OldElder/",StringComparison.Ordinal))return;
        string map=Path.GetFileNameWithoutExtension(assetPath);
        if(!soil&&map!="BarkColor"&&map!="BarkMask"&&map!="BarkNormal"&&map!="Canopy"&&map!="Sprigs"&&map!="Litter")return;
        var t=(TextureImporter)assetImporter;
        t.textureType=TextureImporterType.Default;
        t.sRGBTexture=map=="BarkColor";
        if(soil){t.alphaIsTransparency=false;t.mipMapBias=-.2f;}
        t.wrapMode=TextureWrapMode.Repeat;t.filterMode=FilterMode.Trilinear;t.anisoLevel=8;
        t.mipmapEnabled=true;t.textureCompression=TextureImporterCompression.Uncompressed;
    }
}
