using UnityEngine;

public sealed partial class IslandGame {
    enum BookPage { Closed, Map, Days, Signs, Herbs, Rain }
    BookPage bookPage;
    // The map and rain pages have different world controls. They share one open page.
    bool dewOpen=>bookPage==BookPage.Rain || bookPage==BookPage.Herbs;
    bool journalOpen {
        get=>bookPage!=BookPage.Closed && !dewOpen;
        set{
            if(value)ShowJournal(BookPage.Map);
            else if(journalOpen)bookPage=BookPage.Closed;
        }
    }
    bool CanReadHerbs=>ForageContext && !sailing;
    bool CanReadRain=>CanReadHerbs && craft.terrace && FlightRules.Free(rain);
    const int WorkshopTab=4,HerbTab=5;
    int RainStart=>bookPage==BookPage.Signs?WorkshopTab:
        dewTab==HerbTab || tracking<0 && !OnDeck?CachePage:dewTab;

    void ShowJournal(BookPage page){
        if(page==bookPage)return;
        if(page==BookPage.Herbs || page==BookPage.Rain){
            OpenDew(page==BookPage.Herbs?HerbTab:RainStart);
            return;
        }
        bool fromWorkshop=dewOpen && dewTab==WorkshopTab;
        if(dewOpen){
            LeaveDew();
            journalAnim=page==BookPage.Closed?0:1;
        }
        bookPage=page;
        if(page==BookPage.Days)dayFocus=current>=0 && current<7?current:0;
        if(page==BookPage.Signs){
            if(fromWorkshop){signSlot=styleChoice/3;signChoice=styleChoice%3;}
            else FocusSign(signSlot);
        }
        if(page!=BookPage.Closed)uiClickE=uiClickF=uiWantReturn=uiWantCross=false;
    }

    void OpenIslandLetter(int island){
        if(!CanReadRain || island<0 || island>=7)return;
        OpenDew(0);
        chapter=island;
    }

    // Each key is consumed once, before the page's own number keys and world actions.
    bool BookKey(KeyCode key){
        bool open=bookPage!=BookPage.Closed;
        if(menu || !open && (!CanOpenJournal || study.Showing || takingPhoto || uiWantReturn || uiWantCross))return false;
        BookPage next;
        switch(key){
            case KeyCode.Escape when open:next=BookPage.Closed;break;
            case KeyCode.M when CanReadRain:next=BookPage.Rain;break;
            case KeyCode.M:case KeyCode.Tab:next=BookPage.Map;break;
            case KeyCode.U when CanReadHerbs:next=BookPage.Herbs;break;
            case KeyCode.V when open:next=BookPage.Days;break;
            case KeyCode.Q when open && dew!=null:next=BookPage.Signs;break;
            default:return false;
        }
        if(next==bookPage)next=next==BookPage.Days || next==BookPage.Signs?BookPage.Map:BookPage.Closed;
        if(next!=BookPage.Rain && next!=BookPage.Herbs)PlayUiTone(.12f,next==BookPage.Closed?.96f:1.2f);
        ShowJournal(next);
        return true;
    }
    bool JournalInput(){
        if(Input.GetKeyDown(KeyCode.Escape))return BookKey(KeyCode.Escape);
        if(Input.GetKeyDown(KeyCode.Tab))return BookKey(KeyCode.Tab);
        if(Input.GetKeyDown(KeyCode.M))return BookKey(KeyCode.M);
        if(Input.GetKeyDown(KeyCode.U))return BookKey(KeyCode.U);
        if(Input.GetKeyDown(KeyCode.Q))return BookKey(KeyCode.Q);
        if(Input.GetKeyDown(KeyCode.V))return BookKey(KeyCode.V);
        return false;
    }

    static Rect BookBar(float w,float h)=>new Rect((w-1060)*.5f,(h-620)*.5f,1060,54);
    bool DrawBookBar(Rect r,float a){
        Card(r,.97f*a,15,UiBorderSoft,UiMistDeep);
        float x=r.x,y=r.y;
        DrawStyledText(new Rect(x+20,y,100,54),"风的手记",textLeft,21,UiGold,a);
        DrawStyledText(new Rect(x+120,y,64,54),DayPlan.Hour((int)villageTime),textLeft,15,UiCeladon,a);
        bool Tab(float left,float width,string label,BookPage page,bool available=true){
            var rect=new Rect(x+left,y+7,width,40);
            if(!available){
                DrawStyledText(rect,label,text,15,UiMuted,a*.64f);
                return false;
            }
            if(!TabButton(rect,label,bookPage==page,a) || page==bookPage)return false;
            ShowJournal(page);
            return true;
        }
        bool rainReady=CanReadRain;
        if(Tab(184,146,rainReady?"Tab   岛屿地图":"Tab / M   地图",BookPage.Map) ||
           Tab(330,126,"V   村民作息",BookPage.Days) ||
           Tab(456,126,"Q   首饰技能",BookPage.Signs,dew!=null) ||
           Tab(582,114,dewOpen && rainReady?"U / 6   花草":"U   花草笺",BookPage.Herbs,CanReadHerbs) ||
           Tab(696,143,rainReady?(bookPage==BookPage.Signs?"M   工坊试穿":"M   雨后篇"):
               FlightRules.Free(rain)?"雨后篇 · 暂停":"雨后篇 · 通关后",BookPage.Rain,rainReady))return true;
        if(dew!=null)DrawStyledText(new Rect(x+839,y,115,54),"雨露  "+dew.dew,text,16,UiGold,a);
        if(ActionButton(new Rect(x+957,y+10,88,34),"Esc 收起",false,false,a,14)){
            ShowJournal(BookPage.Closed);
            return true;
        }
        return false;
    }
}
