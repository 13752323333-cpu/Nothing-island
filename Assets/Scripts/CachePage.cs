using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class IslandGame {
    static readonly string[] CacheClue={
        "落脚处 · 林边","小径旁 · 蕨丛","外环 · 花台","山洞 · 发光菌","山洞 · 晶簇"
    };
    readonly Vector2[] cacheMarks=new Vector2[DewLedger.CacheCount];
    WildChart huntMap;
    string CacheTask()=>dew.Spring(current)?"回春匣":"山野寻珍";
    bool CacheHud(float top,bool full){
        var action=HuntAction();
        if(action.use==HuntUse.None || !HudDetails && action.use==HuntUse.Lead)return false;
        int id=action.id;
        string label,detail="";
        bool enabled=true;
        switch(action.use){
            case HuntUse.Pick:
                int kind=DewLedger.Species(id);
                label="采"+DewLedger.Herbs[kind];
                if(dew.herbs[kind]>=99){enabled=false;detail="已满";}
                else if(dew.FirstSprig(grove.Patch(id)))detail="雨露 +3";
                break;
            case HuntUse.Lead:label=dew.Spring(current)?"找回春匣":"寻宝";break;
            case HuntUse.Move:label="绕到箱前";enabled=false;break;
            case HuntUse.Wait:label="等旅伴让开";enabled=false;break;
            case HuntUse.Full:label="雨露已满，先去商店";enabled=false;break;
            case HuntUse.Open:
                label="开箱";
                detail="雨露 +"+dew.CacheValue(current,id);
                break;
            default:
                var target=HintPoint(id,out label,out bool leaving);
                bool routed=CacheRouted;
                var d=(routed?footpath.Aim:target)-p;
                int turn=RoundToInt(DeltaAngle(yaw,Atan2(d.x,d.z)*Rad2Deg));
                string arrow=Abs(turn)<16?"↑":Abs(turn)>145?"↓":turn>0?"→":"←";
                detail=leaving?arrow:arrow+" "+CeilToInt(routed?footpath.Distance:d.magnitude)+" 米";
                if(!leaving && newFind==current*DewLedger.CacheCount+id && clock-foundAt<2.1f)label="发现"+DewLedger.CacheTitles[id];
                break;
        }
        float detailWidth=MeasureWidth(detail,text,14);
        float width=Max(248,MeasureWidth(label,textLeft,16)+detailWidth+82);
        var map=new Rect(26,top,width,36);
        var btn=new Rect(26,top+(HudDetails?39:0),width,43);
        diveHudTop=btn.yMax+8;
        var cursor=Event.current.mousePosition;
        if(HudDetails){
            Card(map,map.Contains(cursor)?.94f:.78f,11,UiBorderSoft);
            if(full){
                Keycap(map.x+10,map.y+6,"M","",1,false,24);
                CacheIcon(new Vector2(map.x+57,map.center.y),.78f,false,true);
                DrawStyledText(new Rect(map.x+76,map.y,61,map.height),dew.Finds(current)+"/5",textLeft,15,UiIvory,1);
            }else Keycap(map.x+10,map.y+6,"U","花草",1,false,24);
            DrawStyledText(new Rect(map.xMax-110,map.y,101,map.height),"雨露 "+dew.dew,text,15,UiGold,1);
            if(GUI.Button(map,GUIContent.none,GUIStyle.none)){OpenDew(full?CachePage:5);return true;}
        }
        Card(btn,btn.Contains(cursor)?.98f:.86f,11,enabled?UiBorderGold:UiBorderSoft);
        if(enabled)Keycap(btn.x+10,btn.y+9,"Z","",1,true,25);
        DrawStyledText(new Rect(btn.x+(enabled?47:14),btn.y,width-detailWidth-60,btn.height),label,textLeft,16,UiIvory,1);
        if(detail.Length>0)DrawStyledText(new Rect(btn.xMax-detailWidth-18,btn.y,detailWidth+8,btn.height),detail,text,14,UiCeladon,1);
        if(Event.current.type==EventType.MouseDown && btn.Contains(cursor))pressedHunt=enabled?action:default;
        if(GUI.Button(btn,GUIContent.none,GUIStyle.none) && enabled && pressedHunt==action){
            clickedHunt=action;huntClickFrame=Time.frameCount;pressedHunt=default;
        }
        return true;
    }

    void SelectCacheShore(int island){
        bookIsland=(island+7)%7;bookBox=dew.Suggested(bookIsland);
    }
    void OpenCachePage(){
        int island=current>=0 && current<7?current:Clamp(home,0,6);
        SelectCacheShore(island);
    }
    static Color CacheGold=>new Color(1,.821f,.428f);
    void CacheIcon(Vector2 center,float scale,bool opened,bool active){
        Color gold=active?CacheGold:opened?UiMuted:UiIvory;
        void Tile(float x,float y,float w,float h,float r,Color c){
            var b=new Rect(center.x+x*scale,center.y+y*scale,w*scale,h*scale);
            GUI.DrawTexture(b,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,0,r*scale);
        }
        Tile(-15,-14,30,29,8,UiMistDeep);
        Tile(-11,-8,22,17,3,gold);
        Tile(-9,-6,18,13,2,opened?UiMistDeep:new Color(.53f,.251f,.116f));
        Tile(-11,-2,22,2,0,gold);
        Tile(-7,-8,1.6f,16,0,gold);Tile(5,-8,1.6f,16,0,gold);
        if(opened)Tile(-12,-9,24,7,0,UiMistDeep);
        else Tile(-2,-2,4,5,1,gold);
    }
    void DrawCachePage(float x,float y){
        var area=meadow.wild.atlas.regions[bookIsland];
        if(huntMap==null || huntMap.coast!=area)huntMap=new WildChart(meadow,bookIsland);
        DewText(x+3,y,191,"七岛    "+dew.Surveyed+" / 35",18,UiGold);
        for(int i=0;i<7;i++){
            string title=NameOf(i)+"     "+(dew.Spring(i)?"寻齐":dew.Finds(i)+" / 5");
            if(ActionButton(new Rect(x,y+43+i*53,180,44),title,false,i==bookIsland)){
                SelectCacheShore(i);return;
            }
        }
        var page=new Vector2(x+183,y-5);
        var frame=new Rect(page.x+9,y+2,480,408);
        Card(frame,.71f,10,UiBorderSoft);
        shores.Draw(area.land,bookIsland,page+huntMap.center,false,huntMap.scale,area);
        void RingAt(Vector2 q,float r,float width,Color c){
            GUI.DrawTexture(new Rect(q.x-r,q.y-r,2*r,2*r),Texture2D.whiteTexture,
                ScaleMode.StretchToFill,true,0,c,width,r);
        }
        DewText(frame.x+18,y+10,323,NameOf(bookIsland),17,UiGold);
        LabelColored(new Rect(frame.xMax-54,y+10,46,29),"北",16,UiCeladon);
        if(EchoWeek(frame))return;
        bool present=ByCaches && current==bookIsland;
        var you=page+huntMap.Project(p);
        for(int j=0;j<cacheMarks.Length;j++){
            bool seen=(dew.seenBoxes[bookIsland]&(1<<j))!=0;
            var pin=page+huntMap.Project(CacheField.Site(meadow,bookIsland,j));
            if(!seen)pin+=new Vector2(Sin(j*5+bookIsland),Cos(j*5+bookIsland))*7;
            var actual=pin;
            pin.y=Clamp(pin.y,frame.y+64,frame.yMax-52);
            // Spread close pins just enough to preserve individual hit targets.
            for(int loop=0;loop<12;loop++){
                bool free=!present || (pin-you).sqrMagnitude>30*30;
                for(int k=0;k<j;k++)if((pin-cacheMarks[k]).sqrMagnitude<34*34){free=false;break;}
                if(free)break;
                float angle=loop*2.4f;
                pin=actual+new Vector2(Cos(angle),Sin(angle))*(26+loop*2);
                pin.x=Clamp(pin.x,frame.x+20,frame.xMax-20);pin.y=Clamp(pin.y,frame.y+64,frame.yMax-52);
            }
            cacheMarks[j]=pin;
            if((pin-actual).sqrMagnitude>21*21){
                for(int s=0;s<6;s++){
                    var end=Vector2.Lerp(actual,pin,s*.128f);
                    GlowDot(end.x,end.y,1.33f,UiIvory);
                }
            }
            bool done=!dew.CacheAvailable(bookIsland,j);
            bool selected=j==bookBox;
            if(selected)RingAt(pin,21,2,CacheGold);
            if(!seen){
                GlowDot(pin.x,pin.y,15,UiMistDeep);
                RingAt(pin,15,1.4f,selected?CacheGold:UiCeladon);
                LabelColored(new Rect(pin.x-15,pin.y-16,30,30),"?",18,selected?CacheGold:UiIvory);
            }else CacheIcon(pin,.93f,done,selected);
            if(GUI.Button(new Rect(pin.x-16,pin.y-16,32,32),GUIContent.none,GUIStyle.none)){
                bookBox=j;PlayUiTone(.09f);return;
            }
        }
        bool live=dew.CacheAvailable(bookIsland,bookBox);
        bool again=dew.Spring(bookIsland);
        string legend="?  线索"+(present?"      青点  你":"");
        if(present){
            GlowDot(you.x,you.y,6,new Color(.17f,.94f,.87f));
            RingAt(you,8,1.5f,UiIvory);
        }
        DewText(frame.x+16,y+371,447,legend,14,UiCeladon);
        float a=x+690;
        CacheIcon(new Vector2(a+26,y+31),1.65f,!live,true);
        LabelColored(new Rect(a+62,y+9,243,40),dew.CacheName(bookIsland,bookBox),23,UiIvory,1,brushLeft);
        DewText(a+64,y+47,238,CacheClue[bookBox],16,UiCeladon);
        Hairline(a,y+96,307);
        string price=live?"雨露 +"+dew.CacheValue(bookIsland,bookBox):"已开启";
        DewText(a+4,y+115,116,price,19,live?UiGold:UiMuted);
        int left=DewLedger.BloomLimit-dew.emptyBlooms;
        string bud=left==1?"下匣必得双生露":"双生露 5%  ·  最多 "+left+" 匣";
        DewText(a+124,y+115,182,bud,14,left==1?UiGold:UiCeladon);
        if(bookBox>=3)EchoGuide(a,y);
        else{
            string progress=again?"回春匣 · "+DewLedger.CacheTitles[dew.springBoxes[bookIsland]]:
                "还剩 "+(5-dew.Finds(bookIsland))+" 只";
            DewText(a+4,y+174,299,progress,17,UiCeladon);
            DewText(a+4,y+214,299,again?"回春 "+dew.springHarvest+" 次":
                live && dew.Finds(bookIsland)==4?"已含集齐奖励 +8":"集齐 +8 雨露",15,UiMuted);
        }
        for(int i=0;i<cacheMarks.Length;i++){
            var at=new Vector2(a+31+i*61,y+297);
            bool selected=i==bookBox;
            if(selected)RingAt(at,23,2,CacheGold);
            CacheIcon(at,1.15f,!dew.CacheAvailable(bookIsland,i),selected);
            if(GUI.Button(new Rect(at.x-25,at.y-24,50,48),GUIContent.none,GUIStyle.none)){
                bookBox=i;PlayUiTone(.09f);return;
            }
        }
        var go=new Rect(a,y+348,307,52);
        string follow=current==bookIsland && ByCaches?"引路":"前往"+NameOf(bookIsland);
        if(ActionButton(go,"Z    "+(live?follow:again?"回春匣":"下一只"),true))CacheAction();
    }
    void CacheAction(){
        if(!dew.CacheAvailable(bookIsland,bookBox)){bookBox=dew.Suggested(bookIsland);return;}
        BeginSearch();
    }
}
