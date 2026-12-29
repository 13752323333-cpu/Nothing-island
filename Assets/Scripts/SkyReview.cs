#if UNITY_EDITOR
using UnityEngine;

// Capture the runtime meshes, materials, camera and IMGUI at game scale.
public sealed partial class IslandGame {
    internal static void CheckSkyPanels(EchoPanels panel){
        var owner=new GameObject("Cloud inspection");
        owner.SetActive(false);
        var g=owner.AddComponent<IslandGame>();
        g.rain=new RainStory(false,255,0,4);
        g.ritual=new RainRitual(g.rain);
        g.meadow=new Meadow();
        using var winds=new WindGarden();
        g.winds=winds;
        g.dew=new DewLedger();
        g.self=new Spirit(g.meadow,false);
        g.motor=new SpiritMotor(owner.transform,g.meadow.pools);
        using var narrator=new IslandNarrator(owner);
        g.narrator=narrator;
        using var craft=new DewCraft();
        g.craft=craft;g.dress=new DewDress();
        using var kin=new ShoreKin();
        g.kin=kin;
        g.PrepareHands();
        g.haven=g.resident=g.current=-1;
        g.view=new GameObject("Observer").AddComponent<Camera>();
        var cam=g.view;
        cam.enabled=false;cam.nearClipPlane=.066f;cam.farClipPlane=1160;
        cam.clearFlags=CameraClearFlags.Skybox;
        g.sea=cam.gameObject.AddComponent<CloudSea>();
        g.aloft=true;g.p=CloudFlight.Arrival;g.clock=11;
        winds.Step(g.clock,g.p,0,0);
        using var caravan=new SkyCaravan(g.meadow.wild.ports.shoal,winds);
        g.caravan=caravan;
        try{
            void Frame(int id,Vector3 p,float yaw,float turn,float pitch){
                g.clock+=1.5f;
                g.ride.Board(id,CloudSaddle.Orbit(id,g.clock,p));
                var seat=CloudSaddle.Seat(id,g.ride.Saddle,false);
                g.ride.Step(g.clock,.03f,false,ref seat,ref g.face);
                if(!g.ride.Seated)throw new System.InvalidOperationException("Boarding failed");
                g.ride.Lead(false,seat,yaw);
                g.face=g.yaw=yaw;
                g.ride.reins.momentum=Quaternion.Euler(0,yaw,0)*Vector3.forward*35;
                g.p=p;
                g.travelSpeed=35;
                g.ride.reins.Take(id,CloudSaddle.FromSeat(id,p,Quaternion.Euler(0,yaw,-6),false),p,yaw,false);
                g.ride.SetSeat(p,false);
                var rot=Quaternion.Euler(pitch,turn+yaw,0);
                var focus=p+Vector3.up*.91f;
                var zoom=g.SkyBoom(1,62,7);
                cam.transform.SetPositionAndRotation(focus+rot*Vector3.back*zoom,rot);
                g.sea.SetHeight(cam.transform.position.y,g.clock);
                g.meadow.Step(g.clock,cam.transform,g.p,0,-1);
                winds.Step(g.clock,p,yaw,35);
                for(int i=0;i<12;i++){
                    float t=g.clock+(i-11)*.03f;
                    CloudSaddle.Dress(g.self,g.ride.Saddle,p,t);
                    caravan.Pad(0,g.self.root,true);
                    caravan.Step(p,t,.03f,g.ride,-1,default,0,-1,g.skyTrip,g.dew,g.ride.reins.momentum,false);
                }
            }
            void Page(string name,int tab,int pick){
                g.TurnSkyPage(tab);g.skyPick=pick;
                panel.Capture(name,cam,()=>{
                    if(g.text==null)g.Styles();
                    g.DrawSkyPage(1280,720);
                });
            }
            void Helm(string name){
                panel.Capture(name,cam,()=>{
                    g.DrawViewport(1280,720);
                });
            }
            void CloseUp(string name,float angle){
                var rot=Quaternion.Euler(9,angle,0);
                cam.transform.SetPositionAndRotation(g.p+Vector3.up*.58f+rot*Vector3.back*2.2f,rot);
                panel.Capture(name,cam,()=>{});
            }
            Frame(0,CloudFlight.Arrival,0,125,22);
            CloseUp("RayPose",105);
            Frame(0,CloudFlight.Arrival,0,125,22);
            Page("Ray",0,0);Page("Koi",0,1);
            Page("Courses",1,1);Page("Gardens",2,3);
            g.skyTrip.Start(0);
            Frame(0,CloudFlight.Harps[0]-Vector3.forward*60,0,0,12);
            Helm("FirstGate");
            g.skyTrip.Start(4);
            g.skyTrip.Advance(g.p,g.p,1,g.clock,false,g.dew);
            int fish=CloudSaddle.Upper+1;
            var goal=g.skyTrip.Goal(Vector3.zero,g.clock);
            Frame(fish,goal-Vector3.forward*17,0,0,15);
            Helm("Calling");
            CloseUp("KoiPose",105);
            CloseUp("KoiFront",160);
            var companion=new Spirit(g.meadow,true,true);
            var side=CloudSaddle.Seat(fish,g.ride.Saddle,true);
            CloudSaddle.Dress(companion,g.ride.Saddle,side,g.clock);
            caravan.Pad(1,companion.root,true);
            var focus=(side+g.p)*.5f+Vector3.up*.64f;
            void Shared(string name,float angle,float tilt){
                var look=Quaternion.Euler(tilt,angle,0);
                cam.transform.SetPositionAndRotation(focus+look*Vector3.back*3.15f,look);
                panel.Capture(name,cam,()=>{});
            }
            Shared("Tandem",139,16);
            Shared("TandemSide",95,38);
            companion.root.gameObject.SetActive(false);caravan.Pad(1,null,false);
            for(int i=0;i<3;i++)g.skyTrip.Advance(g.p,g.skyTrip.Goal(g.p,g.clock),.03f,g.clock,true,g.dew);
            var home=g.skyTrip.Goal(g.p,g.clock);
            Frame(fish,home-Vector3.forward*52,0,0,11);
            Helm("Returning");
            Frame(fish,home-Vector3.forward*13,0,146,24);
            g.skyTrip.Advance(g.p,g.p,.03f,g.clock,true,g.dew);
            g.skyResultUntil=g.clock+8;
            Frame(fish,home-Vector3.forward*13,0,146,24);
            Helm("Home");
            Debug.Log("SKY panels: four field pages, course, encounter, return and settlement");
        }finally{DestroyImmediate(cam.gameObject);}
    }
}
#elif SKY_REVIEW
using System.Collections;
using System.IO;
using UnityEngine;

// Only compiled into the opt-in, separate CloudInspection Windows build.
// The actual player update loop consumes the stick, lift, help and bell.
public sealed partial class IslandGame {
    SkyReins.Input testStick;
    bool testHands,testCall;
    // Optional 30 Hz replay. Render the game camera explicitly, as a hidden
    // Windows player may not present a back buffer. See EchoPanels.Sky for HUD.
    // Capture into a new directory on every run, never into a player's save.
    bool filming;
    int filmFrame;
    IEnumerator FlightReel(string root){
        var folder=Path.Combine(root,"Flight-"+System.DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff"));
        Directory.CreateDirectory(folder);
        var shot=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
        var target=RenderTexture.GetTemporary(shot.width,shot.height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
        var finish=new WaitForEndOfFrame();
        try{
            while(filming){
                yield return finish;
                var prev=RenderTexture.active;
                var old=view.targetTexture;
                try{
                    view.targetTexture=target;
                    view.Render();
                    RenderTexture.active=target;
                    shot.ReadPixels(new Rect(0,0,shot.width,shot.height),0,0,false);
                }finally{
                    view.targetTexture=old;RenderTexture.active=prev;
                }
                File.WriteAllBytes(Path.Combine(folder,filmFrame.ToString("D5")+".jpg"),shot.EncodeToJPG(95));
                filmFrame++;
            }
        }finally{RenderTexture.ReleaseTemporary(target);Destroy(shot);}
    }
    IEnumerator CloudInspection(string root){
        filming=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-reel")>=0;
        IEnumerator OrbitView(bool fish){
            for(int i=0;i<174;i++){
                float k=Mathf.SmoothStep(0,1,Mathf.Clamp01(Mathf.Min(i,173-i)/77f));
                yaw=face+(fish?124:144)*k;
                pitch=Mathf.Lerp(12,fish?17:24,k);
                skyZoomTarget=Mathf.Lerp(1,fish?.265f:.165f,k);
                yield return null;
            }
        }
        IEnumerator Frames(int n){for(int i=0;i<n;i++)yield return null;}
        IEnumerator Still(string name){
            yield return new WaitForEndOfFrame();
            RenderProof(Path.Combine(root,name+".png"));
            if(filming)Debug.Log("SKY frame "+filmFrame+" "+name);
        }
        IEnumerator Choose(int tab,int pick){
            OpenSkyPage();
            FieldNeed(skyPanel,"open sky page "+tab);
            TurnSkyPage(tab);skyPick=pick;
            if(filming)Debug.Log("SKY frame "+filmFrame+" page "+tab);
            yield return Frames(filming?66:4);
            QueueFlight();
            yield return Frames(2);
            FieldNeed(!skyPanel && ride.Active,"open route");
            for(int i=0;i<760 && !ride.Seated && ride.Active;i++)yield return null;
            FieldNeed(ride.Seated,"seated "+ride.Index);
            yield return Frames(21);
        }
        EnterSky();yield return Frames(12);
        FieldNeed(aloft && AirBook && caravan!=null,"sky ready");
        if(filming){
            StartCoroutine(FlightReel(root));
            yield return Frames(36);
            yield return Choose(0,0);
        }else{
            FieldNeed(TakeSkySeat(-1),"nearby companion");
            Debug.Log($"SKY nearest {ride.Index} time {clock} at {p}");
            for(int i=0;i<760 && !ride.Seated && ride.Active;i++)yield return null;
            FieldNeed(ride.Seated,$"nearest rendezvous {ride.Index} at {p} t {clock} {toast}");
            if(ride.Fish){LeaveCompanion();yield return Frames(5);yield return Choose(0,0);}
        }
        FieldNeed(ride.Seated && !ride.Fish,"ray rendezvous");
        yield return Frames(34);
        yield return Still("Ray");
        if(filming)yield return OrbitView(false);
        else{
            yaw=face+144;pitch=24;
            yield return Frames(22);
            yield return Still("RaySide");
            skyZoomTarget=.165f;yield return Frames(20);yield return Still("RayClose");skyZoomTarget=1;
        }
        testHands=true;
        testStick=new SkyReins.Input{direction=Quaternion.Euler(0,face,0)*Vector3.forward,vertical=.35f,sprint=true};
        testCall=true;
        yaw=face;
        yield return Frames(28);
        FieldNeed(ride.FreeHelm && ride.reins.Speed>20 && ride.reins.Cool>1,"steering, climb and long wind");
        yield return Still("RayDrive");
        testStick=default;
        yield return Choose(1,0);
        testStick=new SkyReins.Input{guide=true,sprint=true};
        int last=-1;
        for(int i=0;i<1750 && skyTrip.Active;i++){
            if(last!=skyTrip.Step){
                last=skyTrip.Step;
                Debug.Log("SKY course "+last+" at "+p+" frame "+filmFrame);
                if(last==1 || last==2)yield return Still("Gate"+last);
            }
            yield return null;
        }
        var book=DewLedger.Load();
        FieldNeed(!skyTrip.Active && book.SkyClear(0) && book.harpTimes[0]>0,"course time persisted "+book.harpTimes[0]);
        testStick=default;testHands=false;
        if(filming)yield return Frames(72);
        LeaveCompanion();yield return Frames(filming?48:6);
        FieldNeed(!ride.Active && aloft,"midair exit");
        yield return Choose(0,1);
        FieldNeed(ride.Fish && !ride.FreeHelm,"koi passive tour");
        yield return Still("Koi");
        if(filming)yield return OrbitView(true);
        else{
            yaw=face+124;pitch=17;
            yield return Frames(20);
            yield return Still("KoiSide");
            skyZoomTarget=.265f;yield return Frames(18);yield return Still("KoiClose");skyZoomTarget=1;
        }
        testHands=testCall=true;
        testStick=new SkyReins.Input{direction=Quaternion.Euler(0,face,0)*Vector3.forward};
        yaw=face;
        yield return Frames(16);
        FieldNeed(ride.FreeHelm && ride.reins.momentum.y>5,"koi leap");
        testStick=default;
        if(filming)yield return Frames(28);
        yield return Choose(2,0);
        testStick=new SkyReins.Input{guide=true,sprint=true};
        last=-1;
        for(int i=0;i<2000 && skyTrip.Active;i++){
            if(last!=skyTrip.Step){
                last=skyTrip.Step;
                Debug.Log("SKY family "+last+" at "+p+" frame "+filmFrame);
                if(last==2 || last==3){yield return Frames(31);yield return Still("Escort"+last);}
            }
            if(skyTrip.Responds(p,clock))testCall=true;
            yield return null;
        }
        book=DewLedger.Load();
        FieldNeed(!skyTrip.Active && book.SkyClear(3) && book.SkyRaces==1 && book.SkyHomes==1 &&
            book.dew>=SkyJourney.GiftHome+SkyJourney.GiftRace,"family saved");
        testStick=default;yield return Frames(93);
        yield return Still("Garden");
        testHands=false;
        uiWantReturn=true;yield return Frames(38);
        FieldNeed(!aloft && !ride.Active && !skyTrip.Active && p.y<60 && !skyPanel,"return to shore");
        if(filming){filming=false;yield return Frames(2);Debug.Log("SKY frames "+filmFrame);}
        Debug.Log("SKY PLAYER PASS "+Screen.width+"x"+Screen.height+" male "+self.Male);
        Application.Quit();
    }
}
#endif
