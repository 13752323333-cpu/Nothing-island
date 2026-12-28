#if UNITY_EDITOR
using System;
using UnityEngine;

// This inactive probe only uses in-memory story and inventory data.
public sealed partial class IslandGame {
    public static void CheckJournal(){
        var probe=new GameObject("Wind journal checks");
        probe.SetActive(false);
        try{
            using var art=new DewCraft();
            var g=probe.AddComponent<IslandGame>();
            g.craft=art;g.dress=new DewDress();g.dew=new DewLedger();
            g.current=g.home=2;g.pinned=1;g.tracking=3;
            g.TestBookPages();
            g.craft=null;g.dew=null;
        }finally{DestroyImmediate(probe);}
    }
    void TestBookPages(){
        void Check(bool ok,string what){
            if(!ok)throw new InvalidOperationException("Journal: "+what);
        }
        void Key(KeyCode key,BookPage expected){
            Check(BookKey(key) && bookPage==expected,key+" expected "+expected+", got "+bookPage);
            Check(!(journalOpen && dewOpen) && (journalOpen || dewOpen)==(expected!=BookPage.Closed),"exclusive page");
        }
        rain=new RainStory();
        ritual=new RainRitual(rain);
        Check(!BookKey(KeyCode.Q) && !BookKey(KeyCode.V) && !BookKey(KeyCode.Escape),"world keys");
        Key(KeyCode.M,BookPage.Map);
        Check(!CanReadRain && CanReadHerbs && !CanForage,"story gate");
        OpenDew(0);
        Check(bookPage==BookPage.Map,"locked chapter");
        OpenIslandLetter(6);
        Check(bookPage==BookPage.Map,"locked letters");
        Key(KeyCode.V,BookPage.Days);
        Check(dayFocus==current,"local timetable");
        Key(KeyCode.Q,BookPage.Signs);
        Key(KeyCode.U,BookPage.Herbs);
        Key(KeyCode.Tab,BookPage.Map);
        Key(KeyCode.Tab,BookPage.Closed);
        transfer=1;
        Check(!BookKey(KeyCode.Tab) && !BookKey(KeyCode.M),"transfer");
        transfer=-1;
        rain=new RainStory(false,255,memory:4);
        ritual=new RainRitual(rain);
        craft.BuildHome(dew);
        Check(!craft.terrace.GetComponent<Renderer>() && !craft.terrace.GetComponent<Collider>(),
            "the garden does not create a deck or an invisible floor");
        Check(CanReadRain,"post-story gate");
        Key(KeyCode.M,BookPage.Rain);
        Key(KeyCode.Tab,BookPage.Map);
        for(int i=0;i<7;i++){
            OpenIslandLetter(i);
            Check(dewOpen && dewTab==0 && chapter==i && !readingAlbum,"letter "+i);
            Key(KeyCode.Tab,BookPage.Map);
        }
        journalKeepsakes=true;
        Key(KeyCode.M,BookPage.Rain);
        for(int i=0;i<DewTabs.Length;i++){
            SwitchDew(i);
            Check(dewOpen && dewTab==i && (bookPage==BookPage.Herbs)==(i==HerbTab),"rain tab "+i);
        }
        SwitchDew(CachePage);
        Check(bookIsland==current,"treasure map");
        SwitchDew(WorkshopTab);
        SelectStyle(8);
        Key(KeyCode.Q,BookPage.Signs);
        Check(styleChoice==8 && signSlot>=0 && signSlot<4,"workshop leaves bindings alone");
        FocusSign(1);
        Key(KeyCode.M,BookPage.Rain);
        Check(dewTab==WorkshopTab && styleChoice==8,"scrolls leave preview alone");
        Key(KeyCode.U,BookPage.Herbs);
        Key(KeyCode.V,BookPage.Days);
        Key(KeyCode.Q,BookPage.Signs);
        Key(KeyCode.Q,BookPage.Map);
        Key(KeyCode.Escape,BookPage.Closed);
        Key(KeyCode.M,BookPage.Rain);
        Key(KeyCode.M,BookPage.Closed);
        Key(KeyCode.U,BookPage.Herbs);
        Key(KeyCode.U,BookPage.Closed);
        p=craft.Home;
        OpenDew(1);
        Check(craft.highlight.gameObject.activeSelf,"live layout preview");
        Key(KeyCode.Tab,BookPage.Map);
        Check(!craft.highlight.gameObject.activeSelf,"restore layout");
        Key(KeyCode.Escape,BookPage.Closed);
        sailing=true;
        Key(KeyCode.M,BookPage.Map);
        Check(!BookKey(KeyCode.U) && !CanReadRain,"boat gate");
        Key(KeyCode.V,BookPage.Days);
        Key(KeyCode.Tab,BookPage.Map);
        Key(KeyCode.Escape,BookPage.Closed);
        Check(sailing && journalKeepsakes && pinned==1 && tracking==3 && dew.dew==0,"reading changed progress");
        foreach(var size in new[]{new Vector2(1280,720),new Vector2(1280,960),new Vector2(1680,720)}){
            var bar=BookBar(size.x,size.y);
            Check(bar.y>=0 && bar.x>=0 && bar.xMax<=size.x && bar.yMax+12+552<=size.y,"page bounds");
        }
        Debug.Log("Journal passed: gates, map, schedule, equipment, all rain pages, herbs, home, boat, tracking and layout");
    }
}
#endif
