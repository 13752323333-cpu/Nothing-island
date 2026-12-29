#if UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
using UnityEditor;

// Invoke the game's own IMGUI in an isolated editor. A background Windows
// player can render the world but omit its normal overlay pass entirely.
internal sealed class EchoPanels : EditorWindow {
    RenderTexture canvas;
    Texture2D shot;
    string path;
    Action draw;
    Exception exception;

    string directory;
    public static void Run()=>Review("Build/Vale",IslandGame.CheckEchoPanels);
    public static void Sky()=>Review("Build/CloudPreview",IslandGame.CheckSkyPanels);
    static void Review(string directory,Action<EchoPanels> review){
        EchoReview.Setup();
        var panel=Open(directory);
        try{review(panel);}
        finally{panel.Finish();}
    }
    internal static EchoPanels Open(string directory){
        Directory.CreateDirectory(directory);
        var panel=CreateInstance<EchoPanels>();
        panel.position=new Rect(0,0,1280,720);
        float dpi=EditorGUIUtility.pixelsPerPoint;
        int w=Mathf.RoundToInt(1280*dpi),h=Mathf.RoundToInt(720*dpi);
        panel.canvas=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32);
        panel.shot=new Texture2D(w,h,TextureFormat.RGB24,false);
        try{
            panel.canvas.Create();
            panel.ShowUtility();
            panel.directory=directory;
            return panel;
        }catch{panel.Finish();throw;}
    }
    internal void Finish(){
        draw=null;
        var rt=canvas;var pixels=shot;
        Close();rt.Release();DestroyImmediate(rt);DestroyImmediate(pixels);
    }
    internal void Capture(string label,Camera scene,Action frame,bool jpeg=false){
        path=Path.Combine(directory,label+(jpeg?".jpg":".png"));
        var prev=RenderTexture.active;
        try{
            if(scene){
                var old=scene.targetTexture;
                try{scene.targetTexture=canvas;scene.Render();}
                finally{scene.targetTexture=old;}
            }else{
                RenderTexture.active=canvas;
                GL.Clear(true,true,new Color(.082f,.19f,.18f));
            }
            draw=frame;
            SendEvent(new Event{type=EventType.Repaint});
            if(exception!=null)throw exception;
            if(draw!=null)throw new InvalidOperationException("No IMGUI repaint for "+label);
        }finally{RenderTexture.active=prev;draw=null;}
    }
    void OnGUI(){
        if(draw==null || Event.current.type!=EventType.Repaint)return;
        var prev=RenderTexture.active;var baseMatrix=GUI.matrix;
        var action=draw;draw=null;
        GL.PushMatrix();
        try{
            RenderTexture.active=canvas;
            GL.LoadPixelMatrix(0,canvas.width,canvas.height,0);
            GUI.matrix=Matrix4x4.identity;
            action();
            RenderTexture.active=canvas;
            shot.ReadPixels(new Rect(0,0,canvas.width,canvas.height),0,0);shot.Apply();
            var bytes=path.EndsWith(".jpg",StringComparison.Ordinal)?shot.EncodeToJPG(94):shot.EncodeToPNG();
            if(bytes.Length<shot.width*shot.height/38 && path.EndsWith(".jpg",StringComparison.Ordinal))
                throw new InvalidOperationException("Empty arrival frame "+path);
            File.WriteAllBytes(path,bytes);
        }catch(Exception ex){exception=ex;}
        finally{GL.PopMatrix();GUI.matrix=baseMatrix;RenderTexture.active=prev;}
    }
}

public sealed partial class IslandGame {
    internal static void CheckEchoPanels(EchoPanels panel){
        var test=new GameObject("Hollow interface review");
        test.SetActive(false);
        var g=test.AddComponent<IslandGame>();
        g.rain=new RainStory(false,255,0,4);
        g.ritual=new RainRitual(g.rain);
        g.meadow=new Meadow();
        using var cove=new HiddenCove(g.meadow.pools,g.meadow.canopy);
        g.cove=cove;
        using var craft=new DewCraft();
        g.craft=craft;g.dew=new DewLedger();g.dress=new DewDress();
        craft.BuildHome(g.dew);
        using var kin=new ShoreKin();
        g.kin=kin;
        g.self=new Spirit(g.meadow,false);
        g.view=new GameObject("Hollow lens").AddComponent<Camera>();
        g.view.enabled=false;g.view.nearClipPlane=.068f;g.view.farClipPlane=205;
        g.view.clearFlags=CameraClearFlags.SolidColor;
        g.view.backgroundColor=new Color(.04f,.08f,.16f);
        try{
            g.clock=4;g.current=0;
            g.caches.Survey(g.meadow,craft);
            g.caches.Bind(g.meadow,craft,g.dew,0);
            g.p=g.caches.boxes[3].Foot+g.caches.boxes[3].root.forward*1.64f;
            g.SwitchDew(CachePage);
            if(!g.FreeToVisit || !g.dewOpen)throw new InvalidOperationException("Missing field journal");
            void Book(){
                if(g.text==null)g.Styles();
                g.DrawJournal(1280,720);
            }
            int id=EchoPassage.Featured(EchoPassage.Now);
            for(int i=0;i<7;i++){
                g.SelectCacheShore(i);
                g.bookBox=i==id/2?3+id%2:3;
                panel.Capture("Visit"+i,null,Book);
            }
            g.SelectCacheShore(0);g.bookBox=3;
            g.dew.foundBoxes[0]|=8;g.dew.seenBoxes[0]|=8;
            panel.Capture("VisitAgain",null,Book);
            g.bookPage=BookPage.Closed;
            var plan=new EchoPassage(0,EchoPassage.Now);
            using var room=new EchoGrotto(plan);
            var pilot=new EchoPilot(room,g.meadow.pools);
            g.echoVisit=new EchoVisit{plan=plan,pilot=pilot,cave=room};
            void Guide(string label){
                room.Step(g.clock,.03f);
                pilot.Compose(g.view,g.self,g.clock,.03f);
                panel.Capture(label,g.view,()=>g.EchoUI(1280,720));
            }
            Guide("FindLamp");
            pilot.motor.Reset(EchoGrotto.Origin+plan.stones[plan.Answer(0)]+Vector3.up*.53f-Vector3.forward*3,false);
            pilot.yaw=pilot.face=0;
            g.echoVisit.Tell("数一数环里的光籽，寻找"+EchoPassage.Stars(plan.Wanted(0))+"灯");
            Guide("TouchLamp");
            Debug.Log("VALE IMGUI 7 shores, replay and lamp prompts passed");
        }finally{
            g.echoVisit=null;
            g.caches.Dispose();
            DestroyImmediate(g.view.gameObject);
        }
    }
}
#endif
