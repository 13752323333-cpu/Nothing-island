using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System.IO;
using System.Diagnostics;
using Debug = UnityEngine.Debug;

public static class IslandBuild {
    const string Scene="Assets/Scenes/Meadow.unity";
    static bool Ready => File.Exists("Assets/Resources/Meadow.bytes") && File.Exists("Assets/Resources/Isles.json");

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
        if(Ready && !EditorUtility.DisplayDialog("重新生成群岛","将覆盖生成的网格、岛屿布局和 Blender/Meadow.blend。请先另存手工修改。","生成","取消"))return;
        var root=Directory.GetParent(Application.dataPath).FullName;
        var args="-b --factory-startup --python-exit-code 1 --python \""+Path.Combine(root,"Blender","create.py")+"\"";
        var start=new ProcessStartInfo(exe,args){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=root};
        try{
            EditorUtility.DisplayProgressBar("空灵岛","正在生成群岛、风筝和角色…",.5f);
            using(var p=Process.Start(start)){
                if(p==null)throw new InvalidOperationException("Could not launch Blender");
                p.WaitForExit();
                if(p.ExitCode!=0||!Ready)throw new Exception("Blender did not generate the world.");
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("空灵岛已生成。打开 Meadow 场景并按 Play。");
        }finally{EditorUtility.ClearProgressBar();}
    }
    [MenuItem("Kongling/Build Windows")]
    public static void Windows(){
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
        Debug.Log("Built "+report.summary.outputPath);
    }
}
