// An opt-in Windows integration test. The fixture only exists in a special
// build with isolated PlayerPrefs. Production players get no test entry point.
#if UNITY_EDITOR && !VALE_REVIEW
using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class ValePlayCheck {
    public static void Build()=>Inspection("FieldInspection","VALE_REVIEW");
    public static void BuildWheel()=>Inspection("WheelInspection","VALE_REVIEW","WHEEL_REVIEW");
    public static void BuildFreeSeas()=>Inspection("SeasInspection","FREE_SEAS_REVIEW");
    public static void BuildSky()=>Inspection("CloudInspection","SKY_REVIEW");
    static void Inspection(string name,params string[] defines){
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
                extraScriptingDefines=defines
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
#if WHEEL_REVIEW
    const string InspectionName="WheelInspection";
#elif SKY_REVIEW
    const string InspectionName="CloudInspection";
#else
    const string InspectionName="FieldInspection";
#endif
#if UNITY_EDITOR
    // Only an opt-in, separately named batch project can touch review saves.
    static bool PreviewEnabled=>Application.isBatchMode && Application.companyName=="KonglingReview" &&
        Application.productName==InspectionName && (Array.IndexOf(Environment.GetCommandLineArgs(),"-arrival")>=0 ||
        Array.IndexOf(Environment.GetCommandLineArgs(),"-windplay")>=0 ||
        Array.IndexOf(Environment.GetCommandLineArgs(),"-costumes")>=0);
    public static void ArrivalPreview(){
        if(!PreviewEnabled)throw new InvalidOperationException("Use the isolated FieldInspection project in batch mode");
        // Let the editor finish its startup search-index callbacks before
        // play mode resets static state. The review owns the eventual exit.
        UnityEditor.EditorApplication.delayCall+=()=>{
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Meadow.unity");
            UnityEditor.EditorApplication.EnterPlaymode();
        };
    }
    void DrawGameUIForFilm()=>DrawViewport(1280,720);
#endif
    static void FinishReview(int result){
#if UNITY_EDITOR
        UnityEditor.EditorApplication.delayCall+=()=>UnityEditor.EditorApplication.Exit(result);
#else
        Application.Quit(result);
#endif
    }
    static void FieldNeed(bool pass,string note){
        if(!pass){Debug.LogError("VALE FAIL "+note);FinishReview(42);throw new InvalidOperationException(note);}
        Debug.Log("VALE "+note);
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void FieldSetup(){
#if UNITY_EDITOR
        if(!PreviewEnabled)return;
#endif
        FieldNeed(Application.companyName=="KonglingReview" && Application.productName==InspectionName,"isolated review player");
        Application.runInBackground=true;
        bool first=false;
#if VALE_REVIEW
        first=Array.IndexOf(Environment.GetCommandLineArgs(),"-arrival")>=0;
        if(first){
            PlayerPrefs.SetFloat(DaySave,Array.IndexOf(Environment.GetCommandLineArgs(),"-midnight")>=0?
                21*60:DayPlan.First);
            PlayerPrefs.SetInt("isle.rain.bells.1",0);
            PlayerPrefs.SetInt("isle.rain.reefs.1",0);
            for(int i=0;i<7;i++)PlayerPrefs.SetInt("isle.embers.1."+i,0);
            PlayerPrefs.SetInt("isle.rain.last",-1);
            PlayerPrefs.SetString("isle.feng.letter.1","");
            FieldNeed(new FengLetter(true).Fresh,"first morning");
        }
#endif
        PlayerPrefs.SetInt("isle.rain.1",first?0:255);
        PlayerPrefs.SetInt("isle.first-light.1",first?0:4);
        PlayerPrefs.SetInt("isle.prologue.third-knock.1",1);
        new DewLedger().Save();
        AudioListener.pause=true;
        Time.captureFramerate=30;
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void FieldBoot(){
#if UNITY_EDITOR
        if(!PreviewEnabled)return;
#endif
        var g=FindAnyObjectByType<IslandGame>();
        g.StartCoroutine(g.FieldTest());
    }
    void RenderProof(string target){
#if VALE_REVIEW
        if(reelFrames>0)Debug.Log($"VALE frame {reelFrames} {Path.GetFileName(target)}");
#endif
#if UNITY_EDITOR
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-hudShots")>=0){
            var hud=EchoPanels.Open(Path.GetDirectoryName(target));
            var display=RenderTexture.GetTemporary(1280,720,24);
            var original=view.targetTexture;
            try{
                view.targetTexture=display;
                hud.Capture(Path.GetFileNameWithoutExtension(target)+"-HUD",view,DrawGameUIForFilm);
            }finally{
                view.targetTexture=original;
                RenderTexture.ReleaseTemporary(display);
                hud.Finish();
            }
        }
#endif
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
#if VALE_REVIEW
    static bool checkingSteps;
    static KeyCode stepKey,stepModifier;

    // A headless player has no screen backbuffer. Render the actual camera.
    // In batch Play Mode, EchoPanels can also repaint IMGUI onto that image.
    bool wrapReel;
    int reelFrames;
    IEnumerator ArrivalFilm(string root){
        var dir=Path.Combine(root,"Arrival-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"));
        Directory.CreateDirectory(dir);
        int first=Time.frameCount;
        reelFrames=0;wrapReel=false;
#if UNITY_EDITOR
        var panel=EchoPanels.Open(dir);
        var display=RenderTexture.GetTemporary(1280,720,24);
        var old=view.targetTexture;
        try{
            // Match world-space prompt coordinates to the logical HUD size,
            // independent of editor DPI and the hidden Game view's size.
            view.targetTexture=display;
            while(!wrapReel){
                yield return null;
                if(Time.frameCount-first!=reelFrames+1)FieldNeed(false,"missing HUD frame "+reelFrames);
                panel.Capture($"{reelFrames:D5}",view,DrawGameUIForFilm,true);
                reelFrames++;
            }
        }finally{
            view.targetTexture=old;
            RenderTexture.ReleaseTemporary(display);
            panel.Finish();
        }
#else
        var screen=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
        var end=new WaitForEndOfFrame();
        var reel=RenderTexture.GetTemporary(screen.width,screen.height,24,RenderTextureFormat.ARGB32);
        try{
            while(!wrapReel){
                yield return end;
                if(Time.frameCount-first!=reelFrames)FieldNeed(false,"missing recorded frame "+reelFrames);
                var prev=RenderTexture.active;
                var original=view.targetTexture;
                try{
                    view.targetTexture=reel;
                    view.Render();
                    RenderTexture.active=reel;
                    screen.ReadPixels(new Rect(0,0,screen.width,screen.height),0,0,false);
                }finally{view.targetTexture=original;RenderTexture.active=prev;}
                var bytes=screen.EncodeToJPG(94);
                if(bytes.Length<screen.width*screen.height/38)FieldNeed(false,"empty recorded frame "+reelFrames);
                File.WriteAllBytes(Path.Combine(dir,$"{reelFrames:D5}.jpg"),bytes);
                reelFrames++;
            }
        }finally{RenderTexture.ReleaseTemporary(reel);Destroy(screen);}
#endif
    }

    // Keep W down long enough to observe several complete cycles through
    // Update, the contact solver, the character and the gameplay camera.
    IEnumerator SteadyWalk(string root){
        var r=meadow.chart.rim[5];
        var rig=self.CostumeRig;
        checkingSteps=true;
        try{
            for(int pass=0;pass<3;pass++){
                bool bridge=pass==2;
                // Include the crown, the plank seams and the descent.
                int hz=pass==0?30:60,frames=bridge?Mathf.RoundToInt(6.8f*hz):3*hz;
                Time.captureFramerate=hz;
                var forward=bridge?Vector3.right:-r.facing;
                var mark=bridge?new Vector3(-4.5f,.8f,-13):r.OnGround(r.lodge+r.facing*10);
                p=motor.Reset(mark);
                face=yaw=Quaternion.LookRotation(forward).eulerAngles.y;pitch=11;
                opening=travelSpeed=boom=up=0;velocity=Vector3.zero;
                rest=swimming=aloft=false;grounded=true;current=-1;
                meadow.wake.Clear();
                stepKey=stepModifier=KeyCode.None;
                for(int i=0;i<hz;i++)yield return null;
                var film=pass==1 && Array.IndexOf(Environment.GetCommandLineArgs(),"-film")>=0?
                    StartCoroutine(ArrivalFilm(root)):null;
                stepKey=KeyCode.W;
                for(int i=0;i<hz;i++)yield return null;
                var start=p;
                float head=0,screen=0,boomChange=0,slip=0,knee=0;
                var prior=new Vector3[3];
                var delta=new Vector3[3];
                var bend=new float[2];
                var turn=new float[2];
                var anchors=new Vector3[2];
                int[] contact={-1,-1};
                int steps=0;
                float factor=hz*hz/3600f;
                float Change(int index,Vector3 pos){
                    var shift=pos-prior[index];
                    float value=(shift-delta[index]).magnitude*factor;
                    delta[index]=shift;prior[index]=pos;
                    return value;
                }
                for(int i=0;i<frames;i++){
                    yield return null;
                    var point=rig.head.bone.position;
                    float h=Change(0,point-p);
                    float pixel=Change(1,view.WorldToScreenPoint(point));
                    float eye=Change(2,view.transform.position-p);
                    if(i>1){
                        head=Mathf.Max(head,h);screen=Mathf.Max(screen,pixel);boomChange=Mathf.Max(boomChange,eye);
                    }
                    for(int side=0;side<2;side++){
                        var a=rig.sides[side];
                        float angle=Vector3.Angle(a.calf.bone.position-a.thigh.bone.position,
                            a.foot.bone.position-a.calf.bone.position);
                        float speed=angle-bend[side];
                        if(i>1)knee=Mathf.Max(knee,Mathf.Abs(speed-turn[side])*factor);
                        turn[side]=speed;bend[side]=angle;
                        int part=a.leg.Contact;
                        var at=part==0?a.Heel:a.Tip;
                        if(part>=0 && contact[side]==part)
                            slip=Mathf.Max(slip,Vector3.Distance(at,anchors[side]));
                        else{
                            anchors[side]=at;
                            if(part==0)steps++;
                        }
                        contact[side]=part;
                    }
                    if(i==hz)RenderProof(Path.Combine(root,bridge?"StrideBridge.png":"Stride"+hz+".png"));
                }
                float travel=Vector3.Dot(p-start,forward)*hz/frames;
                string info=$"held W {rig.model.name} {hz} Hz{(bridge?" bridge":"")} | {travel:F3} m/s, {steps} contacts, drift {1000*slip:F3} mm, change per 60 Hz frame head {1000*head:F3} mm, knee {knee:F2} deg, lens {1000*boomChange:F3} mm, screen {screen:F3} px";
                bool smooth=bridge ? steps>=13 && steps<=20 && head<.016f && knee<11
                    : steps>=6 && steps<=8 && head<.0045f && knee<5.6f;
                FieldNeed(grounded && self.Walking && Mathf.Abs(travel-FootTravel.WalkSpeed)<.03f &&
                    slip<.003f && smooth &&
                    !float.IsNaN(screen) && !float.IsNaN(boomChange),info);
                stepKey=KeyCode.None;
                for(int i=0;i<hz;i++)yield return null;
                FieldNeed(rig.sides[0].leg.planted && rig.sides[1].leg.planted && self.stride.Move<.01f,
                    "both feet settled after W at "+hz+" Hz");
                if(film!=null){
                    wrapReel=true;
                    yield return film;
                    FieldNeed(reelFrames>=5*hz,$"held W continuous recording {reelFrames} frames");
                }
            }
        }finally{
            Time.captureFramerate=30;stepKey=stepModifier=KeyCode.None;checkingSteps=false;
        }
    }

    // Simulate held keys, one-shot choices and camera yaw. Sample the normal
    // Update, capsule, terrain and rendered joints in the standalone player.
    IEnumerator FootInspection(string root,bool first=false){
        IEnumerator Hold(int frames,KeyCode key=KeyCode.None,KeyCode modifier=KeyCode.None){
            stepKey=key;stepModifier=modifier;
            for(int i=0;i<frames;i++)yield return null;
        }
        var r=meadow.chart.rim[5];
        var forward=first?Quaternion.Euler(0,yaw,0)*Vector3.forward:-r.facing;
        var left=Vector3.Cross(forward,Vector3.up);
        var gait=self.stride;
        IEnumerator Track(bool run){
            var speed=run?FootTravel.RunSpeed:FootTravel.WalkSpeed;
            var modifier=run?KeyCode.Q:KeyCode.None;
            string name=run?"Run":"Walk";
            yield return Hold(12,KeyCode.W,modifier);
            var from=p;
            var anchors=new Vector3[2];
            int[] contact={-1,-1};
            float drift=0;
            int pairs=0;
            const int count=19;
            for(int i=0;i<count;i++){
                yield return null;
                for(int foot=0;foot<2;foot++){
                    var a=self.CostumeRig.sides[foot];
                    var leg=a.leg;
                    int part=leg.Contact;
                    var at=part==0?a.Heel:a.Tip;
                    if(part>=0 && part==contact[foot]){
                        pairs++;
                        drift=Mathf.Max(drift,Vector3.Distance(at,anchors[foot]));
                    }else anchors[foot]=at;
                    contact[foot]=part;
                }
                if(i==11)RenderProof(Path.Combine(root,name+".png"));
            }
            float actual=Vector3.Dot(p-from,forward)*Time.captureFramerate/count;
            FieldNeed(grounded && self.Walking && gait.Move>.97f && (run?gait.Run>.97f:gait.Run<.03f)
                && Mathf.Abs(actual-speed)<.06f && Mathf.Abs(travelSpeed-speed)<.06f,
                $"{name} controller {actual:F3} m/s, animation {travelSpeed:F3} m/s, {gait.CycleRate*120:F1} steps/min");
            FieldNeed(pairs>=5 && drift<.003f,$"{name} planted drift {drift*1000:F3} mm over {pairs} samples");
        }
        try{
            checkingSteps=true;
            if(!first){
                p=motor.Reset(r.OnGround(r.lodge+r.facing*10));
                face=yaw=Quaternion.LookRotation(forward).eulerAngles.y;pitch=11;
                opening=travelSpeed=boom=up=0;velocity=Vector3.zero;
                rest=swimming=aloft=false;grounded=true;current=-1;
                meadow.wake.Clear();
            }
            yield return Hold(18);
            FieldNeed(grounded && self.Walking && gait.Move<.01f,"waiting on the landing");
            yield return Track(false);
            yield return Track(true);
            yield return Hold(18);
            var stopped=p;yield return Hold(12);
            FieldNeed(grounded && (p-stopped).magnitude<.002f && travelSpeed<.01f && gait.Move<.01f,"stop and settle");
            foreach(var key in new[]{KeyCode.S,KeyCode.A,KeyCode.D}){
                var before=p;
                yield return Hold(18,key);
                var axis=key==KeyCode.S?-forward:key==KeyCode.A?left:-left;
                FieldNeed(grounded && Vector3.Dot(p-before,axis)>.6f,"direction "+key);
                yield return Hold(14);
            }
            var floor=p;
            yield return Hold(first?26:17,KeyCode.Space);
            yield return Hold(12);
            FieldNeed(!grounded && gait.Mix<.01f && p.y>floor.y+2,"Space takes off");
            RenderProof(Path.Combine(root,"Rise.png"));
            yield return Hold(42,KeyCode.LeftShift);
            yield return Hold(15);
            FieldNeed(grounded && self.Walking && Mathf.Abs(p.y-floor.y)<.08f,"Shift lands and recovers both feet");
            RenderProof(Path.Combine(root,"Touchdown.png"));
            if(first){
                // Steer the existing player with the same keys as a traveller.
                // No resets, direct progression writes or synthetic contacts.
                IEnumerator Follow(string label,Func<Vector3> point,Func<bool> done,bool walk=false){
                    for(int n=0;n<780 && !done();n++){
                        Vector3 q=point();
                        var delta=q-p-Vector3.up;
                        float d=new Vector2(delta.x,delta.z).magnitude;
                        var guide=footpath.For(q) && d>4?footpath.Aim:q;
                        var heading=guide-p;
                        if(d>.36f)yaw=Mathf.Atan2(heading.x,heading.z)*Mathf.Rad2Deg;
                        if(!walk)pitch=12;
                        stepKey=d>.18f?KeyCode.W:KeyCode.None;
                        float lift=d>4?Mathf.Max(guide.y-p.y-1,GroundForFlight(p)+2.8f-p.y):delta.y;
                        stepModifier=walk?KeyCode.None:lift>.36f?KeyCode.Space:lift<-.57f?KeyCode.LeftShift:KeyCode.None;
                        if(n%150==0)Debug.Log($"VALE route {label} at {p:F2} to {q:F2} via {guide:F2}");
                        yield return null;
                    }
                    stepModifier=stepKey=KeyCode.None;
                    if(!done())RenderProof(Path.Combine(root,"Stalled.png"));
                    FieldNeed(done(),label+" reached at "+p);
                }
                bool filming=Array.IndexOf(Environment.GetCommandLineArgs(),"-film")>=0;
                Vector3 Note(int k)=>route.Spot(k,windClock);
                Vector3 Site(int id)=>kin.Sites[id]+Vector3.up*1.18f;
                FieldNeed(route.Island==0 && !route.Sea && rain.Chord(0)==0 &&
                    Destination(out var firstGoal,out _) && (firstGoal-Note(0)).sqrMagnitude<.1f,"first bell marked");
                yield return Follow("walk to the bell",()=>Note(0),()=>(Note(0)-p-Vector3.up).sqrMagnitude<7.4f,true);
                yield return Hold(10);
                FieldNeed(grounded && self.Walking,"bell reachable on foot");
                RenderProof(Path.Combine(root,"FirstBell.png"));
                if(filming)yield return Hold(32);
                uiClickE=true;
                yield return Hold(5);
                FieldNeed(rain.Chord(0)==1 && rain.StageReady(0) && !rain.CanDive(0),"first chime leads to hare");
                bool fight=Array.IndexOf(Environment.GetCommandLineArgs(),"-guardians")>=0;
                if(fight){
                    int mill=BreezeTrial.Site(0);
                    yield return Follow("optional mill",()=>Site(mill),()=>kin.Nearest(rain,p,3.24f)==mill);
                    yield return Hold(10);
                    uiClickE=true;yield return Hold(4);
                    FieldNeed(trial!=null && trial.ForestRun,"start the forest flight");
                    for(int k=0;k<4;k++){
                        yield return Follow("fly through ring "+k,()=>trial.Gates[k],
                            ()=>trial==null || trial.Done || trial.Gate>k);
                        FieldNeed(trial!=null,"still flying");
                    }
                    yield return Hold(48);
                }
                int site=ShoreVisit.Heart(0);
                FieldNeed(trial==null && rain.StageReady(0) && rain.NextMain(0)==site,"cage available");
                yield return Follow("return to the hare",()=>Site(site),()=>kin.Nearest(rain,p,3.35f)==site);
                yield return Hold(36,KeyCode.LeftShift);
                yield return Hold(15);
                FieldNeed(grounded && self.Walking && kin.Nearest(rain,p,4.25f)==site,"first witness in reach");
                RenderProof(Path.Combine(root,"Witness.png"));
                uiClickE=!fight;uiClickF=fight;
                yield return Hold(24);
                FieldNeed(visitShore.Site==site && (fight?visitShore.Choosing:visitShore.Drawing) && grounded,"beside the hare");
                var hare=kin.Witness(site).Point;
                var frame=view.WorldToViewportPoint(hare);
                var eye=view.transform.position;
                bool hidden=Physics.Linecast(eye,hare,out var obstruction,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore);
                Debug.Log($"VALE stopped {p:F3} eye {eye:F3} hare {hare:F3} screen {frame:F3} obstacle {obstruction.collider?.name}");
                RenderProof(Path.Combine(root,"Wait.png"));
                FieldNeed(!hidden && frame.z>0 && frame.x>.1f && frame.x<.9f && frame.y>.18f && frame.y<.88f,
                    "hare visible in the clearing");
                if(filming)yield return Hold(39);
                bool homeLight=Array.IndexOf(Environment.GetCommandLineArgs(),"-homeLight")>=0;
                if(!fight){
                    Vector3 origin=p;
                    var towards=kin.Heart-p;
                    yaw=Mathf.Atan2(towards.x,towards.z)*Mathf.Rad2Deg;
                    bool curve=Array.IndexOf(Environment.GetCommandLineArgs(),"-curve")>=0;
                    for(int n=0;n<120 && visitShore.Drawing && visitShore.Trace.Phase==0;n++){
                        // Change direction twice to make the delayed turn easy
                        // to recognise on land, then on the recovered page.
                        stepKey=curve && n>=42?KeyCode.A:KeyCode.S;
                        stepModifier=curve && n>=21 && n<42?KeyCode.A:KeyCode.None;
                        yield return null;
                    }
                    yield return Hold(6);
                    RenderProof(Path.Combine(root,"Footsteps.png"));
                    FieldNeed(visitShore.Drawing && visitShore.Trace.Phase==1,"own footsteps recorded");
                    if(!homeLight)yield return Follow("return the light to the hare",()=>origin+Vector3.up,()=>rain.CanDive(0),true);
                    yield return Hold(80);
                    FieldNeed(rain.CanDive(0) && !duel.Active && rain.Imprint(0)!=null &&
                        !rain.Restored(0,BreezeTrial.Site(0)),"quiet route across the clearing");
                }else{
                uiClickE=!homeLight;uiClickF=homeLight;
                yield return Hold(13);
                FieldNeed(duel.Active && duel.Chapter==0 && !rain.Restored(0,site),"ink separated, reward pending");
                RenderProof(Path.Combine(root,"Ink.png"));
                int casts=0,blocks=0,counters=0,fightFrames=0;
                bool early=Array.IndexOf(Environment.GetCommandLineArgs(),"-earlyGuard")>=0;
                bool Incoming(){
                    if(early)return duel.InDanger(p);
                    foreach(var shot in duel.Sparks){
                        if(shot.Friendly || shot.Life<=0 || shot.Delay>0)continue;
                        var gap=p+Vector3.up-shot.At;
                        if(Vector3.Dot(gap,shot.Velocity)>0 && gap.magnitude<.89f+.125f*shot.Velocity.magnitude)return true;
                    }
                    return false;
                }
                for(int i=0;i<3600 && duel.Active;i++){
                    // Blocking and being knocked down both cancel the trigger.
                    // Release and re-press it rather than leaving a held button latched.
                    bool guard=duel.Counter<=0 && Incoming();
                    bool swing=!guard && duel.Retry<=0 && i%29!=28;
                    ReviewControls.Frame(guard?KeyCode.F:KeyCode.None,left:swing);
                    yield return null;
                    if(duel.Shot && ++casts==1)RenderProof(Path.Combine(root,"Cast.png"));
                    if(duel.Parried)blocks++;
                    if(duel.Countered && ++counters==1)RenderProof(Path.Combine(root,"Riposte.png"));
                    fightFrames++;
                    if(i%300==0 && duel.Active)Debug.Log($"VALE fight frame {i} casts {casts} blocks {blocks} health {duel.Hearts} target {duel.Foes[0].Hearts}");
                }
                ReviewControls.Frame();
                yield return Hold(26);
                FieldNeed(casts>0 && !duel.Active && grounded && rain.Restored(0,site) && rain.CanDive(0),
                    $"first purification in {casts} casts, {blocks} blocks and {counters} ripostes, {fightFrames/30f:F2}s at simulated 30 Hz");
                FieldNeed(early || counters>0,"full counter in the forest");
                }
                var saved=new RainStory(true);
                FieldNeed(saved.Shore(0)==rain.Shore(0) && saved.FirstLight==(homeLight?2:1)
                    && saved.NextMain(0)<0 && saved.CanDive(0) && saved.Chord(0)==1 && (fight || saved.Imprint(0)!=null),"first choice and diving saved");
                RenderProof(Path.Combine(root,"Clear.png"));
                if(Array.IndexOf(Environment.GetCommandLineArgs(),"-firstSea")>=0){
                    bool fromBridge=Array.IndexOf(Environment.GetCommandLineArgs(),"-bridgeDive")>=0;
                    if(fromBridge){
                        var bridge=meadow.chart.Home(0);
                        yield return Follow("return to root bridge",()=>bridge+Vector3.up,()=>
                            new Vector2(bridge.x-p.x,bridge.z-p.z).sqrMagnitude<2.25f);
                    }
                    var spring=Spring(0,inlet:true);
                    var basin=meadow.pools.At(spring);
                    FieldNeed(basin!=null && !basin.shallow && (!fromBridge || basin.spring),"find deep water");
                    var center=Spring(0);
                    FieldNeed(center==basin.At(0,0) && Place.Deck(spring.x,spring.z)<spring.y &&
                        (basin.spring?Place.Deck(center.x,center.z)>center.y &&
                            RainBell.VeilScale(false,0,center,p,null).y<.12f:center==spring),
                        "guide targets open water in the same basin");
                    yield return Follow("find the inlet",()=>spring+Vector3.up*2,()=>
                        new Vector2(spring.x-p.x,spring.z-p.z).sqrMagnitude<.96f);
                    yield return Hold(8);
                    for(int n=0;n<210 && !deep.Active;n++){
                        stepKey=KeyCode.LeftShift;yield return null;
                    }
                    yield return Hold(17);
                    FieldNeed(deep.Active && deep.Isle==0 && !passage.Returning,$"dive from the bank at {p:F2} toward {spring:F2}");
                    IEnumerator SwimTo(string name,Func<Vector3> spot,Func<bool> ready){
                        for(int n=0;n<780 && !ready() && deep.Active;n++){
                            var flow=deep.Guidance;
                            var dest=flow!=null && flow.Ready?flow.Aim+Vector3.up:spot();
                            Vector3 delta=dest-p-Vector3.up;
                            float along=new Vector2(delta.x,delta.z).magnitude;
                            if(along>.1f)yaw=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
                            pitch=-Mathf.Clamp(Mathf.Atan2(delta.y,along)*Mathf.Rad2Deg,-65,55);
                            stepKey=along>.08f?KeyCode.W:KeyCode.None;
                            stepModifier=along>.08f || Mathf.Abs(delta.y)<.1f?KeyCode.None:
                                delta.y>0?KeyCode.Space:KeyCode.LeftShift;
                            if(n%150==0)Debug.Log($"VALE swim {name} at {p:F2} to {spot():F2} via {dest:F2}");
                            yield return null;
                        }
                        stepModifier=stepKey=KeyCode.None;
                        if(!ready())RenderProof(Path.Combine(root,"Reef.png"));
                        FieldNeed(deep.Active && ready(),name+" at "+p);
                    }
                    yield return SwimTo("return to the shell",()=>deep.Encounter,()=>SealReady);
                    yield return Hold(6);
                    RenderProof(Path.Combine(root,"Shell.png"));
                    if(filming)yield return Hold(63);
                    if(fight)ReviewControls.Frame(left:true);
                    else uiClickE=true;
                    yield return Hold(4);ReviewControls.Frame();
                    FieldNeed(rain.Free(0) && dew.Owns(RainGifts.Plan(0)) && dew.Owns(RainGifts.Jewel(0)),"cut chain and collect both receipts");
                    yield return Hold(33);
                    RenderProof(Path.Combine(root,"Answer.png"));
                    if(filming)yield return Hold(53);
#if UNITY_EDITOR
                    if(Array.IndexOf(Environment.GetCommandLineArgs(),"-hudShots")>=0){
                        ShowJournal(BookPage.Map);yield return Hold(24);
                        RenderProof(Path.Combine(root,"FootprintPage.png"));
                        if(filming)yield return Hold(46);
                        ShowJournal(BookPage.Closed);yield return Hold(12);
                    }
#endif
                    for(int n=0;n<600 && deep.Active;n++){
                        stepKey=KeyCode.Space;yield return null;
                    }
                    yield return Hold(63);
                    FieldNeed(!deep.Active && rain.Wander && FlightRules.Height(rain)==15,"swim to daylight");
                    FieldNeed(Sunbreak>.74f && Shader.GetGlobalVector(Daylight).x<.28f,"golden break through the night");
                    RenderProof(Path.Combine(root,"Homecoming.png"));
                    yield return Hold(145);
                    FieldNeed(!Surfacing && Sunbreak==0 && dawnView==0,"regular daylight and camera restored");
                    if(Array.IndexOf(Environment.GetCommandLineArgs(),"-midnight")>=0){
                        FieldNeed(Shader.GetGlobalVector(Daylight).x>.75f,"local midnight restored");
                        RenderProof(Path.Combine(root,"Night.png"));
                    }
                }
            }
        }finally{
            ReviewControls.Stop();
            stepKey=stepModifier=KeyCode.None;checkingSteps=false;
        }
        if(first)yield break;
        Return(0);
        for(int i=0;i<240 && (i<45 || !CanDescend);i++)yield return null;
        FieldNeed(CanDescend,"back from the outer landing");
    }
#endif
    IEnumerator FieldTest(){
        string root=Path.GetFullPath(Path.Combine(Application.dataPath,"..","Views"));
        Directory.CreateDirectory(root);
        IEnumerator Frames(int n){for(int i=0;i<n;i++)yield return null;}
        yield return Frames(8);
        var entrance=FindAnyObjectByType<TravelerEntrance>();
        FieldNeed(entrance && !enabled,"single entrance");
        entrance.Select(Array.IndexOf(Environment.GetCommandLineArgs(),"-male")>=0);
        entrance.Confirm();
#if VALE_REVIEW
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-arrival")>=0){
            for(int i=0;i<720 && !enabled;i++)yield return null;
            yield return Frames(42);
            FieldNeed(enabled && current==0 && rain.Count==0 && !rain.Healed,"fresh start on the first island");
            RenderProof(Path.Combine(root,"Arrival.png"));
            var film=Array.IndexOf(Environment.GetCommandLineArgs(),"-film")>=0?StartCoroutine(ArrivalFilm(root)):null;
            yield return FootInspection(root,true);
            if(film!=null){
                yield return Frames(32);
                wrapReel=true;
                yield return film;
                FieldNeed(reelFrames>300,$"continuous recording {reelFrames} frames");
            }
            Debug.Log("VALE ARRIVAL PASS");
            FinishReview(0);
            yield break;
        }
#endif
        for(int i=0;i<720 && (!enabled || !CanDescend);i++)yield return null;
        FieldNeed(enabled && DewReady && CanDescend,"arrived on a healed shore");
        yield return Frames(42);
#if WHEEL_REVIEW
        yield return BattleCheck(root);
        Debug.Log("WHEEL PLAYER PASS");
        FinishReview(0);
        yield break;
#elif SKY_REVIEW
        yield return CloudInspection(root);
#else
        IEnumerator Still(string name){
            yield return new WaitForEndOfFrame();
            RenderProof(Path.Combine(root,name+".png"));
        }
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-windplay")>=0){
            yield return WindVisit();
            Debug.Log("VALE WIND PASS");
            FinishReview(0);
            yield break;
        }
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-costumes")>=0){
            yield return OutfitVisit();
            Debug.Log("VALE OUTFIT PASS");
            FinishReview(0);
            yield break;
        }
        yield return Still("Shore");
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-steadyWalk")>=0){
            yield return SteadyWalk(root);
            Debug.Log("VALE STEADY WALK PASS");
            FinishReview(0);
            yield break;
        }
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-walk")>=0)yield return FootInspection(root);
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
        FinishReview(0);
#endif
    }
}
#endif
