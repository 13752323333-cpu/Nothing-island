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
            uiClickE=true;RainInput(.64f);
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
        uiClickE=true;RainInput(.1f);ReadOut();CheckGuardian(InkDuel.Bell);
        for(int k=0;k<240 && ritual.Raising;k++){
            MoveAtBell(ritual.Holding?zero:forward,StepDt,true,false);
            RainInput(StepDt);
        }
        VerifySeas(ritual.Stage==RainRitual.Act.Listen,"raised bell");
        ReadOut();
        VerifySeas(rain.Healed && !rain.FullRain && !rain.HomeAnswered,"four-sea ending");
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
            if(i==0){
                StartTrial(0,false);
                VerifySeas(trial==null,"forest waits for three bells");
            }
            CheckNotes(i,false);
            if(i==0){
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
            AtMark(kin.Heart+Vector3.up-forward*2.65f);
            ShoreInput(StepDt,true,false);
            if(!duel.Active)ShoreInput(StepDt,true,false);
            VerifySeas(duel.Active && duel.Chapter==i,"cage "+i+" "+visitShore.Site);
            yield return Frames(55);
            CheckPhoto("guardian"+i);
            CheckGuardian(i);
            VerifySeas(rain.CanDive(i) && dew.Owns(RainGifts.Jewel(i)),"shore prize "+i);
            CheckPool(i);
            yield return Frames(4);
            if(i==0 || i==3)CheckCache(i);
            CheckNotes(i,true);
            if(i==0){
                AtMark(deep.Encounter-forward*9);
                pitch=6;yaw=face=0;
                yield return Frames(3);
                CheckPhoto("vault");
            }
            CheckRelease(i);
            if(i==3)VerifySeas(deep.Swift,"swim power acquired");
            yield return Frames(3);
            VerifySeas(craft.terrace && rain.Wander && current==i,"home and return "+i);
            if(i==0){yield return Frames(26);CheckPhoto("sunrise");}
            flareAge=5.98f;
            yield return Frames(2);
            if(i==0){
                CheckLift(true);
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
        Debug.Log("SEAS PLAYER PASS");
        Application.Quit(0);
    }
}
#endif
