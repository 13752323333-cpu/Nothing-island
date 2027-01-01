// Opt-in Windows fixture. Moves to the landmarks, then uses the same contact,
// choice, combat resolution, dive, wind crossing and ending code as the player.
#if FREE_SEAS_REVIEW && !UNITY_EDITOR
using System;
using System.IO;
using System.Collections;
using UnityEngine;
using static UnityEngine.Vector3;

public sealed partial class IslandGame {
    const float StepDt=1f/30;
    static void VerifySeas(bool ok,string note){
        if(!ok){Debug.LogError("SEAS FAIL "+note);Application.Quit(41);throw new InvalidOperationException(note);}
        Debug.Log("SEAS "+note);
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void TestProfile(){
        VerifySeas(Application.companyName=="KonglingReview" && Application.productName=="SeasInspection","isolated save");
        Application.logMessageReceived+=(line,trace,type)=>{
            if(type==LogType.Exception || type==LogType.Assert)Application.Quit(42);
        };
        Application.runInBackground=true;
        AudioListener.pause=true;Time.captureFramerate=30;
        foreach(var id in new[]{"isle.rain.1","isle.rain.bells.1","isle.rain.reefs.1","isle.first-light.1"})
            PlayerPrefs.SetInt(id,0);
        for(int i=0;i<7;i++)PlayerPrefs.SetInt("isle.embers.1."+i,0);
        PlayerPrefs.SetInt("isle.rain.last",-1);
        PlayerPrefs.SetString("isle.feng.letter.1","");
        new DewLedger().Save();
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void SeasBoot(){
        var g=FindAnyObjectByType<IslandGame>();
        VerifySeas(g!=null,"scene");
        g.StartCoroutine(g.SeasTrip());
    }
    void CheckPhoto(string name){
        string root=Path.GetFullPath(Path.Combine(Application.dataPath,"..","Views"));
        Directory.CreateDirectory(root);
        var old=RenderTexture.active;
        var before=view.targetTexture;
        var rt=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,2);
        var shot=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        try{
            view.targetTexture=rt;view.Render();
            RenderTexture.active=rt;shot.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0,false);
            File.WriteAllBytes(Path.Combine(root,name+".png"),shot.EncodeToPNG());
        }finally{
            view.targetTexture=before;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);Destroy(shot);
        }
    }
    void AtMark(Vector3 at){
        p=motor.Reset(at,false);travelSpeed=up=opening=0;velocity=zero;grounded=rest=false;
    }
    void CheckLift(bool open){
        var saved=p;
        Vector3 at=meadow.chart.Home(0);
        float floor=GroundForFlight(at);
        at.y=floor+1;
        AtMark(at);
        motor.GlideHeight=FlightRules.Height(rain);
        for(int k=0;k<350;k++)p=motor.Glide(zero,StepDt,true,false,ref grounded,ref up);
        float height=p.y-GroundForFlight(p);
        VerifySeas(Mathf.Abs(height-(open?15:5))<.14f,"held rise clearance "+height.ToString("F2"));
        VerifySeas(ShoreVisit.Allowed(rain,meadow.chart,meadow.chart.Home(1))==open,"airspace "+open);
        AtMark(saved);
    }
    void CheckNotes(int i,bool sea){
        LocateNotes();
        VerifySeas(route.Island==i && route.Sea==sea,"route "+i+" underwater "+sea);
        for(int k=0;k<3;k++){
            if(!sea && k!=i%3)continue;
            for(int m=0;m<50 && !RainRoute.Pulse(windClock,k);m++)windClock+=StepDt;
            var at=route.Spot(k,windClock)-Vector3.up;
            var task=route.Task(k);
            if(task==RainRoute.Action.Echo){
                float offBeat=Mathf.PI/3.8f-k*.29f;
                VerifySeas(!route.Contact(k,offBeat,route.Spot(k,offBeat),forward,true,false,false,false),
                    "missed beat cannot pay "+k);
            }
            if(task==RainRoute.Action.Reflect){
                VerifySeas(!route.Contact(k,windClock,route.Centre(k),forward,true,false,false,false) &&
                    !route.Contact(k,windClock,route.Spot(k,windClock),forward,false,false,false,false),
                    "reflection needs spot and press "+k);
            }
            if(task==RainRoute.Action.Catch)
                VerifySeas(!route.Contact(k,windClock,route.Centre(k),forward,false,false,false,false),
                    "idle at the centre cannot catch light "+k);
            if(task==RainRoute.Action.Through || task==RainRoute.Action.Rise){
                var axis=task==RainRoute.Action.Rise?Vector3.up:forward;
                AtMark(at-axis*1.35f);
                up=1;
                WindInput(false);
                VerifySeas((rain.Chord(i,sea)&(1<<k))==0,"no credit before crossing "+k);
                windClock+=StepDt;
                AtMark(at+axis*.48f);
            }else AtMark(at);
            up=1;
            if(i==0 && !sea && task==RainRoute.Action.Strike){
                var look=view.transform.rotation;
                AtMark(at-forward*1.88f);
                view.transform.rotation=Quaternion.identity;
                PlayHands(-1,true);
                VerifySeas(primaryFire && TargetingSeal(),"strike crystal with basic attack");
                WindInput(false);
                primaryFire=false;view.transform.rotation=look;
            }else WindInput(true);
            VerifySeas((rain.Chord(i,sea)&(1<<k))!=0,"contact "+route.Task(k)+" "+k);
        }
    }
    void CheckGuardian(int i){
        VerifySeas(duel.Active && duel.Guardian && duel.Chapter==i,"awakened "+i);
        InkDuel.End state=InkDuel.End.Playing;
        for(int q=0;q<160 && state==InkDuel.End.Playing;q++)state=duel.Step(StepDt,p,view.transform.forward,false,false,true);
        VerifySeas(state==InkDuel.End.Soothed && FinishClash(state),"gentle resolution "+i);
    }
    void CheckPeacefulPassage(){
        // A known stain at the end of a complete save, entirely inside the
        // inspection player. Move through its invitation radius and wait.
        var host=kin.Witness(0);
        var ledger=dew;
        try{
            dew=new DewLedger{nextInkUtc=DewLedger.InkNow+3600};
            dew.inkLives.Add(new DewLedger.InkFate{key=host.Key,mood=InkMood.Fear});
            dew.StartInk();wash.Leave(0);
            AtMark(kin.Heart+new Vector3(-2.72f,.35f,.63f));
            for(int n=0;n<90;n++)StepWash(StepDt);
            VerifySeas(!duel.Active && wash.Revealed && wash.Host.Key==host.Key && inkSearch.Threat.Live &&
                dew.purifications==0,"standing near a stain stays peaceful");
            VerifySeas(SeekInk() && duel.Active && duel.Wild && wash.Host.Key==host.Key,"explicit invite starts a wild encounter");
        }finally{dew=ledger;duel.Stop();wash.Leave(0);}
    }
    void CheckPool(int i){
        var pool=meadow.pools.At(Spring(i));
        VerifySeas(pool!=null && pool.isle==i && !pool.shallow,"spring "+i);
        AtMark(pool.At(0,0)-Vector3.up*2.3f);
        VerifySeas(DeepSea.CanDive(pool,p),"deep enough "+i);
        DiveThrough(pool);
        VerifySeas(deep.Active && deep.Isle==i && !aloft && current<0,"dive "+i);
    }
    void CheckCache(int i){
        Vector3 at=ReefAt;
        AtMark(at-Vector3.up-forward*3);
        var look=view.transform.rotation;
        view.transform.rotation=Quaternion.identity;
        Physics.SyncTransforms();
        bool Aim()=>Physics.Raycast(at-forward*3,forward,4,1<<IslandContact.MovingLayer,QueryTriggerInteraction.Ignore);
        VerifySeas(ReefSide && !ReefSplit && Aim(),"reef blocks before hit "+i);
        if(i==0){
            primaryFire=true;VerifySeas(!TideCache(false) && !ReefSplit,"unearned shatter blocked");
        }else{
            int before=dew.dew;
            PlayHands(-1,true);
            VerifySeas(primaryFire && TargetingSeal() && WindInput(false) && ReefSplit && !Aim(),"left click opens reef");
            AtMark(at-Vector3.up+forward*3.3f);
            VerifySeas(WindInput(true) && !ReefSide && dew.dew==before+10 && !TideCache(true),"loot only once");
        }
        primaryFire=false;view.transform.rotation=look;
    }
    void CheckRelease(int i){
        var at=deep.Encounter;
        var spacing=i==TideMoment.Whale?7:i==TideMoment.Ship?1:3.1f;
        AtMark(at-forward*spacing);
        float t=clock;
        deep.Step(t,p);
        if(i==TideMoment.Whale){
            for(int f=0;f<520 && !deep.EchoWindow;f++){
                t+=StepDt;
                if((deep.Encounter-p).sqrMagnitude>11*11)AtMark(deep.Encounter-forward*7);
                deep.Step(t,p);
            }
            VerifySeas(deep.EchoWindow,"whale answers");
        }
        if(i==0){
            var look=view.transform.rotation;
            view.transform.forward=(at-p-Vector3.up).normalized;
            PlayHands(-1,true);
            VerifySeas(primaryFire,"primary triggered");
            VerifySeas(SealReady,"chain ready");
            if(!TargetingSeal() && Physics.Linecast(p+Vector3.up,at,out var hit,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore))
                Debug.Log("SEAS obstructed by "+hit.collider.name+" / "+hit.collider.transform.parent?.name);
            VerifySeas(TargetingSeal(),"aiming at sealed shell");
            VerifySeas(WindInput(false),"left click cuts shell chain");
            primaryFire=false;view.transform.rotation=look;
        }else VerifySeas(deep.Story.InReach && EchoBell(),"hit chain "+i);
        if(i==TideMoment.Letter)VerifySeas(deep.Story.Reading && EchoBell(),"close letter");
        for(int f=0;f<320 && !rain.Free(i);f++){
            t+=StepDt;deep.Step(t,p);TideChanged(false);
            if(i==TideMoment.Door && deep.Story.Opening>.96f && deep.Story.DoorOpen)EchoBell();
            if(ritual.AtKey){uiClickE=true;RainInput(StepDt);}
        }
        VerifySeas(rain.Free(i) && new RainStory(true).Free(i) && dew.Owns(RainGifts.Plan(i)),"tide and receipt "+i);
        Resurface();
    }
    void ReadOut(){
        for(int k=0;k<130 && ritual.Talking && !duel.Active;k++){
            bool battle=ritual.AtKeeper && Array.IndexOf(Environment.GetCommandLineArgs(),"-guardians")>=0;
            uiClickE=!battle;uiClickF=battle;RainInput(.64f);
        }
    }
    void CheckStorm(){
        EnterSky();
        VerifySeas(InStorm && !FlightRules.Free(rain),"borrowed lift for the fourth sea");
        for(int t=0;t<840 && InStorm;t++){
            var d=BellStorm.Gate(p,stormStep)-p;
            var m=new Vector3(d.x,0,d.z).normalized;
            windClock+=StepDt;
            SailStorm(m,d.y>.37f,d.y<-.37f,StepDt);
        }
        VerifySeas(!InStorm && ByRainBell,"three physical wind gates reached "+p);
        uiClickE=true;RainInput(.1f);ReadOut();
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-guardians")>=0)CheckGuardian(InkDuel.Bell);
        VerifySeas(ritual.Raising && !duel.Active && rain.Keeper==RainStory.Manner.Listen,"bell receives the strokes");
        for(int k=0;k<240 && ritual.Raising;k++){
            MoveAtBell(ritual.Holding?zero:forward,StepDt,true,false);
            RainInput(StepDt);
        }
        VerifySeas(ritual.Stage==RainRitual.Act.Listen,"raised bell");
        ReadOut();
        VerifySeas(rain.Healed && !rain.FullRain && !rain.HomeAnswered,"four-sea ending");
    }
    // Position the traveller beside each witness only once. The real input,
    // motor and terrain resolve every footfall until the spring opens.
    static KeyCode walkKey;
    IEnumerator WalkChapter(int i,bool replay=false){
        var facing=kin.Front(ShoreVisit.Heart(i));facing.y=0;facing.Normalize();
        // A witness can face water or stand beside a boulder. Find a strip
        // of open terrain like the one a traveller arrives on from the bridge.
        var outward=facing;
        float best=float.MaxValue;
        for(int k=0;k<24;k++){
            var dir=Quaternion.Euler(0,15*k,0)*facing;
            float cost=(dir-facing).sqrMagnitude*.1f;
            float y=kin.Heart.y;
            for(int n=0;n<10;n++){
                var foot=kin.Heart+dir*(2.5f+n*.41f);
                foot.y=IslandContact.Surface(foot,2.2f);
                var pond=meadow.pools.At(foot);
                if(foot.y< -78 || pond!=null && foot.y<pond.level+.18f ||
                    Physics.CheckSphere(foot+Vector3.up*.64f,.36f,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore)){
                    cost=float.MaxValue;break;
                }
                cost+=Mathf.Abs(foot.y-y);y=foot.y;
            }
            if(cost<best){best=cost;outward=dir;}
        }
        if(i==0)outward=new Vector3(-2.72f,0,.63f).normalized;
        var entry=kin.Heart+outward*2.77f;
        p=motor.Reset(entry);velocity=zero;up=opening=travelSpeed=0;rest=false;grounded=true;
        void Face(Vector3 d){yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;}
        Face(-outward);pitch=16;
        walkKey=KeyCode.None;
        for(int n=0;n<14;n++)yield return null;
        // Transitions can run on unscaled time while the motor uses capture
        // time. Wait for input once, never retry or queue a missed press.
        for(int frame=0;frame<240 && WantsCursorFree;frame++)yield return null;
        VerifySeas(!WantsCursorFree,"ready for movement "+i);
        VerifySeas(grounded && (replay?NearReturn:kin.Nearest(rain,p,4.25f)==ShoreVisit.Heart(i)),
            $"on foot beside witness {i} at {p} ground {grounded} swim {swimming} near {visitShore.Site} offset {p-kin.Heart}");
        uiClickE=!replay;uiClickF=replay;
        yield return null;
        VerifySeas(visitShore.Drawing && !duel.Active,"draw with wind "+i);
        Vector3 start=p;
        int last=-1;
        for(int n=0;n<240 && visitShore.Drawing;n++){
            var scene=visitShore;
            if(!scene.Drawing)break;
            int beat=scene.Trace.Phase;
            var radial=p-start;radial.y=0;
            if(beat!=last){
                Debug.Log($"SEAS steps {i} phase {beat} frame {n} at {p-start:F2}");
                if(beat>0 && !replay)CheckPhoto("stroke"+i+"-"+beat);
                last=beat;
            }
            walkKey=KeyCode.None;
            if(i==3)walkKey=beat==0?KeyCode.Space:KeyCode.LeftShift;
            else if(beat==0)walkKey=KeyCode.S;
            else if(i==1 || i==2 && beat==2){
                Face(-radial);walkKey=KeyCode.W;
            }else if(i==4){
                Face(Vector3.Cross(Vector3.up,radial).normalized+radial.normalized*(3.1f-radial.magnitude));
                walkKey=KeyCode.W;
            }else if(i==6)Face(outward);
            if(i==2 && beat==1 || i==5 && beat==2)uiClickE=true;
            yield return null;
        }
        walkKey=KeyCode.None;
        VerifySeas(!visitShore.Drawing && rain.CanDive(i) && rain.Imprint(i)!=null,
            "movement solved chapter "+i+" displacement "+(p-start));
    }
    IEnumerator SeasTrip(){
        IEnumerator Frames(int count){for(int n=0;n<count;n++)yield return null;}
        yield return Frames(6);
        var entrance=FindAnyObjectByType<TravelerEntrance>();
        VerifySeas(entrance && !enabled,"entrance");
        entrance.Select(false);entrance.Confirm();
        for(int n=0;n<420 && !enabled;n++)yield return null;
        yield return Frames(9);
        VerifySeas(enabled && current==0 && rain.Count==0 && DewReady,"opening");
        var basin=Spring(0);
        var inlet=Spring(0,inlet:true);
        VerifySeas(Place.Deck(basin.x,basin.z)>basin.y && Place.Deck(inlet.x,inlet.z)<inlet.y &&
            RainBell.VeilScale(false,0,basin,p,null).y<.12f,"separate spring and inlet");
        CheckPhoto("arrival");
        CheckLift(false);
        foreach(int i in new[]{0,2,6,5,1,3,4}){
            if(i!=0){
                pinned=i;
                VerifySeas(CrossInput(StepDt,true) && transfer==i,"pin and cross "+i);
                for(int m=0;m<64 && transfer>=0;m++)CrossInput(StepDt);
                yield return Frames(4);
            }
            VerifySeas(current==i && kin.Island==i && !deep.Active && !duel.Active,"shore "+i);
            CheckNotes(i,false);
            VerifySeas(rain.Notes(i)==1 && rain.StageReady(i) && rain.NextMain(i)==ShoreVisit.Heart(i),"one invitation "+i);
            bool fight=Array.IndexOf(Environment.GetCommandLineArgs(),"-guardians")>=0;
            if(i==0 && fight){
                AtMark(kin.Sites[BreezeTrial.Site(i)]+Vector3.up);
                ShoreInput(StepDt,true,false);
                VerifySeas(trial!=null && trial.ForestRun,"forest windmill");
                for(int k=0;k<4;k++){
                    AtMark(trial.Gates[trial.Gate]-Vector3.up);
                    PlayTrial(StepDt);
                }
                VerifySeas(trial.Done,"four hoops");
                LeaveTrial(true);
            }
            if(fight){
                AtMark(kin.Heart+Vector3.up-forward*2.65f);
                ShoreInput(StepDt,false,true);
                if(i==0)ShoreInput(StepDt,true,false);
                VerifySeas(duel.Active && duel.Chapter==i,"cage "+i+" "+visitShore.Site);
                yield return Frames(55);
                CheckPhoto("guardian"+i);
                CheckGuardian(i);
            }else{
                yield return WalkChapter(i);
                var memory=new RainStory(true);
                VerifySeas(rain.CanDive(i) && memory.Imprint(i)!=null && !duel.Active,"stroke persisted "+i);
                VerifySeas(memory.Extras(i)==0 && !memory.Restored(i,BreezeTrial.Site(i)),"trial remains optional "+i);
            }
            VerifySeas(rain.CanDive(i) && dew.Owns(RainGifts.Jewel(i)),"shore prize "+i);
            CheckPool(i);
            yield return Frames(4);
            if(i==0 || i==3)CheckCache(i);
            if(fight)CheckNotes(i,true);
            else VerifySeas(rain.Chord(i,true)==0,"direct route to relic "+i);
            if(i==0){
                AtMark(deep.Encounter-forward*9);
                pitch=6;yaw=face=0;
                yield return Frames(3);
                CheckPhoto("vault");
            }
            CheckRelease(i);
            if(!fight){
                var saved=new RainStory(true);
                VerifySeas(saved.Imprint(i)!=null && saved.Notes(i)==1 && saved.Extras(i)==0,"preserve free shore "+i);
            }
            if(i==3)VerifySeas(deep.Swift,"swim power acquired");
            yield return Frames(3);
            VerifySeas(craft.terrace && rain.Wander && current==i,"home and return "+i);
            if(i==0){yield return Frames(26);CheckPhoto("sunrise");}
            flareAge=5.98f;
            yield return Frames(2);
            if(i==0){
                CheckLift(true);
                var print=rain.Imprint(0);
                int choices=rain.Memory,money=dew.dew;
                yield return WalkChapter(0,true);
                var again=new RainStory(true);
                VerifySeas(again.Memory==choices && dew.dew==money && again.Imprint(0)!=null &&
                    (print==null || rain.Imprint(0)==print),"revisit keeps gifts and choices");
                GoTerrace();
                VerifySeas(OnDeck && dew.Arrange(6,1,2)>=0,"place gift on plot after first island");
                craft.Layout(dew);
                AtMark(craft.Home+craft.Plot(6)+Vector3.up*.28f);
                VerifySeas(NearestPlot()==6,"near new pot");
                AtHome();ShineMementos();
                VerifySeas(dew.seedlings[6]==3 && dew.GrowAtHome(60),"garden crop grows");
                yield return Frames(2);
                int before=dew.herbs[2];
                AtHome();
                VerifySeas(DewLedger.Load().herbs[2]==before+1,"harvest persisted");
                Return(0);
                yield return Frames(3);
            }
            if(i==2){
                AtMark(SkiffDock+Vector3.up*.27f);
                StepSkiffs(true,StepDt);
                VerifySeas(NearSkiff && skiff!=null && !dew.Finished(2),"skiff before island letter");
                BoardSkiff();StepSkiffs(true,StepDt);
                VerifySeas(sailing,"sailing");
                LeaveSkiff();
                AtMark(meadow.chart.Home(i)+Vector3.up*5);swimming=false;
                CallYoungRay();VerifySeas(ride.Active && !FlightRules.Free(rain),"mount before redwood");
                for(int n=0;n<70;n++)RideFrame(StepDt,new SkyReins.Input{vertical=1},false);
                ReleaseRay();
                VerifySeas(p.y-GroundForFlight(p)<15.1f && !aloft,"dismount height");
                Return(2);
            }
            if(rain.Count==4){
                Return(0);yield return Frames(3);
                AtMark(meadow.stories.spots[0]+Vector3.up);
                uiClickE=true;RainInput(.12f);ReadOut();
                VerifySeas(narrator.LetterComplete,"return to the old door");
                CheckStorm();
                Return(0);yield return Frames(3);
            }
        }
        VerifySeas(FlightRules.Free(rain) && rain.FullRain,"seventh shore");
        EnterSky(true);
        VerifySeas(aloft && !InStorm && !bellLanding,"free flight at the redwood");
        Return(0);yield return Frames(4);
        AtMark(meadow.stories.spots[0]+Vector3.up);
        uiClickE=true;RainInput(.12f);ReadOut();
        VerifySeas(rain.HomeAnswered && new RainStory(true).HomeAnswered,"saved seven-sea coda");
        CheckPeacefulPassage();
        Debug.Log("SEAS PLAYER PASS");
        Application.Quit(0);
    }
}
#endif
