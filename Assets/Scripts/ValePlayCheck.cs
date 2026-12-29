// An opt-in Windows integration test. The fixture only exists in a special
// build with isolated PlayerPrefs. Production players get no test entry point.
#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class ValePlayCheck {
    public static void Build()=>Inspection("FieldInspection","VALE_REVIEW");
    public static void BuildSky()=>Inspection("CloudInspection","SKY_REVIEW");
    static void Inspection(string name,string define){
        if(!Application.isBatchMode)throw new InvalidOperationException("Batch mode only");
        string company=PlayerSettings.companyName,product=PlayerSettings.productName;
        var screen=PlayerSettings.fullScreenMode;
        bool background=PlayerSettings.runInBackground;
        try{
            PlayerSettings.companyName="KonglingReview";
            PlayerSettings.productName=name;
            PlayerSettings.runInBackground=true;
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
            System.IO.Directory.CreateDirectory("Build/"+name);
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
                scenes=new[]{"Assets/Scenes/Meadow.unity"},target=BuildTarget.StandaloneWindows64,
                locationPathName="Build/"+name+"/Review.exe",options=BuildOptions.None,
                extraScriptingDefines=new[]{define}
            });
            if(report.summary.result!=BuildResult.Succeeded)throw new InvalidOperationException("Review "+report.summary.result);
        }finally{
            PlayerSettings.companyName=company;PlayerSettings.productName=product;
            PlayerSettings.fullScreenMode=screen;PlayerSettings.runInBackground=background;
        }
    }
}
#elif VALE_REVIEW || SKY_REVIEW
using System;
using System.IO;
using System.Collections;
using UnityEngine;

public sealed partial class IslandGame {
#if SKY_REVIEW
    const string InspectionName="CloudInspection";
#else
    const string InspectionName="FieldInspection";
#endif
    static void FieldNeed(bool pass,string note){
        if(!pass){Debug.LogError("VALE FAIL "+note);Application.Quit(42);throw new InvalidOperationException(note);}
        Debug.Log("VALE "+note);
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void FieldSetup(){
        FieldNeed(Application.companyName=="KonglingReview" && Application.productName==InspectionName,"isolated review player");
        Application.runInBackground=true;
        PlayerPrefs.SetInt("isle.rain.1",255);
        PlayerPrefs.SetInt("isle.first-light.1",4);
        PlayerPrefs.SetInt("isle.prologue.third-knock.1",1);
        new DewLedger().Save();
        AudioListener.pause=true;
        Time.captureFramerate=30;
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void FieldBoot(){
        var g=FindAnyObjectByType<IslandGame>();
        g.StartCoroutine(g.FieldTest());
    }
    void RenderProof(string target){
        var prev=RenderTexture.active;
        var orig=view.targetTexture;
        var rt=RenderTexture.GetTemporary(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
        var photo=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
        try{
            view.targetTexture=rt;
            view.Render();
            view.targetTexture=orig;
            RenderTexture.active=rt;
            photo.ReadPixels(new Rect(0,0,photo.width,photo.height),0,0);photo.Apply();
            var bytes=photo.EncodeToPNG();
            FieldNeed(bytes.Length>65000,"render "+Path.GetFileName(target)+" "+bytes.Length+" bytes");
            File.WriteAllBytes(target,bytes);
        }finally{
            view.targetTexture=orig;RenderTexture.active=prev;
            RenderTexture.ReleaseTemporary(rt);Destroy(photo);
        }
    }
    IEnumerator FieldTest(){
        string root=Path.GetFullPath(Path.Combine(Application.dataPath,"..","Views"));
        Directory.CreateDirectory(root);
        IEnumerator Frames(int n){for(int i=0;i<n;i++)yield return null;}
        IEnumerator Still(string name){
            yield return new WaitForEndOfFrame();
            RenderProof(Path.Combine(root,name+".png"));
        }
        yield return Frames(8);
        var entrance=FindAnyObjectByType<TravelerEntrance>();
        FieldNeed(entrance && !enabled,"single entrance");
        entrance.Select(Array.IndexOf(Environment.GetCommandLineArgs(),"-male")>=0);
        entrance.Confirm();
        for(int i=0;i<720 && (!enabled || !CanDescend);i++)yield return null;
        FieldNeed(enabled && DewReady && CanDescend,"arrived on a healed shore");
        yield return Frames(42);
#if SKY_REVIEW
        yield return CloudInspection(root);
#else
        yield return Still("Shore");
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-survey")>=0){
            var home=p;
            float angle=yaw,tilt=pitch;
            // Fly one section of the shore, crossing the old detail and
            // cloud switches in both directions. Use the normal world camera.
            var axis=Quaternion.Euler(0,yaw,0)*Vector3.forward;
            float previous=0;
            foreach(float height in new[]{14f,36f,52f,60.8f,61.2f,70f,85.8f,86.2f,100f,118f,129f,137.5f,157f,194f,223f,160f,106f,85.6f,60.6f,22f}){
                pitch=37;face=yaw=angle;
                int steps=Mathf.Max(5,Mathf.CeilToInt(Mathf.Abs(height-previous)*.75f));
                for(int f=1;f<=steps;f++){
                    float level=Mathf.Lerp(previous,height,(float)f/steps);
                    var next=home-axis*(12+.38f*level);next.y=level;
                    p=motor.Reset(next,false);up=0;velocity=Vector3.zero;
                    yield return null;
                }
                previous=height;
                FieldNeed(Mathf.Abs(view.transform.position.y-height)<13,"track shore at "+height);
                yield return Still("Sky"+Mathf.RoundToInt(height*10));
            }
            Return(0);face=yaw=angle;pitch=tilt;
            yield return Frames(45);
            for(int i=0;i<240 && !CanDescend;i++)yield return null;
            FieldNeed(CanDescend,"landed after survey");
        }
        FieldNeed(BookKey(KeyCode.M),"open rain journal");
        if(!dewOpen)ShowJournal(BookPage.Rain);
        FieldNeed(dewOpen,"rain chapter accessible");
        SwitchDew(CachePage);SelectCacheShore(0);bookBox=3;
        yield return Frames(18);
        FieldNeed(dewOpen && dewTab==CachePage && bookBox==3 && bookIsland==0,"map selects first entrance");
        yield return Still("Atlas");
        CloseDew();
        yield return Frames(12);
        for(int slot=3;slot<5;slot++){
            var box=caches.boxes[slot];
            int id=EchoPassage.Id(0,slot);
            p=motor.Reset(box.Foot+box.root.forward*1.68f);
            boom=up=travelSpeed=0;velocity=Vector3.zero;
            yaw=face=box.root.eulerAngles.y+180;pitch=6;
            yield return Frames(10);
            FieldNeed(NearbyBox==slot && VaultDoor()<0 && CanUnseal(slot),"door protected "+slot);
            yield return Still("Before"+slot);
            CollectCache(slot);
            yield return Frames(65);
            FieldNeed(VaultDoor()==id,"unsealed entrance "+slot);
            yield return Still("Mouth"+slot);
            var door=p;
            RequestEcho(id);
            yield return Frames(33);
            var v=echoVisit;
            FieldNeed(v!=null && v.pilot!=null && v.veil<=0 && v.plan.id==id,"entered "+slot);
            yield return Still("Entrance"+slot);
            for(int i=0;i<=EchoPassage.Chambers;i++){
                var lamp=v.plan.stones[v.plan.Answer(i)];
                v.pilot.motor.Reset(EchoGrotto.Origin+lamp+Vector3.up*.56f-Vector3.forward*2.96f,false);
                v.pilot.yaw=v.pilot.face=0;v.pilot.pitch=5;
                yield return Frames(9);
                if(i==0)yield return Still("Lamp"+slot);
                v.press=true;
                yield return Frames(12);
                FieldNeed(v.plan.Stage==i+1,"lit "+slot+"/"+i);
            }
            yield return Frames(39);
            yield return Still("Heart"+slot);
            FieldNeed(DewLedger.Load().VaultClear(id),"reward saved "+slot);
            v.leave=true;
            yield return Frames(32);
            FieldNeed(echoVisit==null && (p-door).magnitude<.7f && (view.transform.position-p).magnitude<12,"returned to door");
            int before=dew.dew;
            FieldNeed(BookKey(KeyCode.M),"book available on return");
            if(!dewOpen)ShowJournal(BookPage.Rain);
            FieldNeed(dewOpen,"rain chapter on return");
            SwitchDew(CachePage);SelectCacheShore(0);bookBox=slot;
            yield return Frames(12);
            yield return Still("Return"+slot);
            RequestEcho(id);yield return Frames(35);
            FieldNeed(echoVisit?.pilot!=null && !dewOpen,"journal replay");
            echoVisit.leave=true;yield return Frames(31);
            FieldNeed(dew.dew==before && echoVisit==null && !view.orthographic,"no reward on abandonment");
        }
        Debug.Log("VALE PLAYER PASS "+Screen.width+"x"+Screen.height);
        Application.Quit();
#endif
    }
}
#endif
