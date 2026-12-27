using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class IslandGame {
    static readonly string[] CacheClue={
        "从落脚处向林子里走。第一只木匣不远，花扣朝着你来时的方向。",
        "离开小路，看看蕨叶和灌木的背面。铜包角上方偶尔闪过星光。",
        "沿外环找一处被药草围住的石座。采齐两味药，就能解开花锁。",
        "山坡下长着一排发光菌。顺着它们走进岩洞，别错过最里面的铜匣。",
        "找到山脚的彩色晶簇，从迎风的一侧进入。深处的宝匣要用两味药打开。"
    };
    readonly Vector2[] cacheMarks=new Vector2[DewLedger.CacheCount];
    WildChart huntMap;
    string CacheTask(){
        if(dew.Spring(current))return "雨后寻珍    ·    "+NameOf(current)+"已寻齐    ·    回春匣换了位置";
        return "雨后寻珍    ·    "+NameOf(current)+"  "+dew.Finds(current)+" / 5    ·    M 看藏宝图";
    }
    bool CacheHud(float top){
        if(!ByCaches || dewOpen || !FreeToVisit || sailing)return false;
        int near=NearbyBox;
        if(tracking>=DewLedger.HerbTrail && Within(HerbGoal(tracking)))return false;
        if(near<0 && (!Seeking || NearSkiff && dew.Finished(2) || caches.ShowingReward(p)))return false;
        int slot=near>=0?near:dew.Suggested(current);
        bool seal=dew.NeedsHerbs(current,slot);
        int missing=dew.MissingHerb(current,slot);
        string first,next;
        if(near>=0){
            first=dew.CacheName(current,slot)+"    ·    雨露 +"+dew.CacheValue(current,slot);
            if(!CanUnseal(near))next=caches.boxes[near].SwingClear(OtherScout)?"请站到花扣正前方":"等旅伴让开箱盖";
            else if(!dew.WalletFits(current,slot))next="M 先去工坊花些雨露";
            else if(!seal)next="Z  打开宝箱";
            else if(missing>=0)next="缺"+DewLedger.Herbs[missing]+(Seeking?"    Z 标记    Y 找药":"    U 花草笺");
            else next="按住 Z   消耗"+dew.CachePair(current,slot)+"各 1";
        }else if(FollowButterfly){
            int plant=DewLedger.Species(flowerGuide);
            first="引蝶寻药    ·    Y 转向";
            next=DewLedger.Herbs[plant]+"   "+CeilToInt(Vector3.Distance(grove.At(flowerGuide),p))+" 米    ·    M 选宝箱";
        }else{
            Vector3 aim=HintPoint(slot,out var hint,out bool leaving);
            bool routed=CacheRouted;
            var d=(routed?footpath.Aim:aim)-p;
            int turn=RoundToInt(DeltaAngle(yaw,Atan2(d.x,d.z)*Rad2Deg));
            string side=Abs(turn)<16?"前方":Abs(turn)>145?"身后":turn>0?"右侧":"左侧";
            first=(dew.Spring(current)?"回春寻珍":("山野寻珍   "+dew.Finds(current)+" / 5"))+"     Y 转向"+
                (MarkedHere?(compass?"    J 收起光路":"    J 引路"):"");
            if(newFind==current*DewLedger.CacheCount+slot && clock-foundAt<2.6f)
                first="已发现"+DewLedger.CacheTitles[slot]+"    ·    已记入藏宝图";
            next=leaving?hint+"    ·    "+side:hint+"   "+side+" "+CeilToInt(routed?footpath.Distance:d.magnitude)+" 米";
        }
        float width=Max(MeasureWidth(first,textLeft,15),MeasureWidth(next,textLeft,14));
        var r=new Rect(26,top+43,Max(269,width+37),67);
        Card(r,.85f,10,UiBorderGold);
        LabelColored(new Rect(r.x+15,r.y+4,r.width-26,30),first,15,UiGold,1,textLeft);
        LabelColored(new Rect(r.x+15,r.y+30,r.width-26,28),next,14,UiCeladon,1,textLeft);
        if(unsealing>=0)ProgressBar(new Rect(r.x+10,r.yMax-8,r.width-20,4),unsealTime/.62f,UiGold);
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
        DewText(x+3,y,191,"七岛寻珍    "+dew.Surveyed+" / 35",18,UiGold);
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
        DewText(frame.x+18,y+10,323,NameOf(bookIsland)+"  ·  藏宝图",17,UiGold);
        LabelColored(new Rect(frame.xMax-54,y+10,46,29),"北",16,UiCeladon);
        bool present=ByCaches && current==bookIsland;
        var you=page+huntMap.Project(p);
        for(int j=0;j<cacheMarks.Length;j++){
            bool seen=(dew.seenBoxes[bookIsland]&(1<<j))!=0;
            var pin=page+huntMap.Project(CacheField.Site(meadow,bookIsland,j));
            if(!seen)pin+=new Vector2(Sin(j*5+bookIsland),Cos(j*5+bookIsland))*7;
            var actual=pin;
            // Spread close pins just enough to preserve individual hit targets.
            for(int loop=0;loop<12;loop++){
                bool free=!present || (pin-you).sqrMagnitude>30*30;
                for(int k=0;k<j;k++)if((pin-cacheMarks[k]).sqrMagnitude<34*34){free=false;break;}
                if(free)break;
                float angle=loop*2.4f;
                pin=actual+new Vector2(Cos(angle),Sin(angle))*(26+loop*2);
                pin.x=Clamp(pin.x,frame.x+20,frame.xMax-20);pin.y=Clamp(pin.y,frame.y+54,frame.yMax-52);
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
        bool herb=dew.NeedsHerbs(bookIsland,bookBox);
        string legend="?  传闻范围      宝箱  已发现      青点  你的位置";
        // One bloom, for the missing ingredient only. It has no button
        // and never changes the positions of the selectable treasure pins.
        int patch=present && live && herb?MissingPatch(bookIsland,bookBox):-1;
        if(patch>=0){
            int species=DewLedger.Species(patch);
            var root=page+huntMap.Project(grove.At(patch));
            var flower=root;
            for(int n=0;n<24;n++){
                bool free=(flower-you).sqrMagnitude>21*21;
                foreach(var spot in cacheMarks)if((spot-flower).sqrMagnitude<35*35)free=false;
                if(free)break;
                flower=root+new Vector2(Cos(n*2.4f),Sin(n*2.4f))*(25+n*1.36f);
                flower.x=Clamp(flower.x,frame.x+17,frame.xMax-17);flower.y=Clamp(flower.y,frame.y+49,frame.yMax-52);
            }
            Color petal=ForestMesh.C(DewLedger.Petal[species]);
            float left=dew.shoots[grove.Patch(patch)];
            if(left>0)petal=UiMuted;
            if(flower!=root)for(int i=1;i<6;i++){
                var dot=Vector2.Lerp(root,flower,i*.15f);
                GlowDot(dot.x,dot.y,1.3f,petal);
            }
            GlowDot(flower.x,flower.y,12,UiMistDeep);
            for(int i=0;i<5;i++){
                float r=i*PI*.4f;
                GlowDot(flower.x+Sin(r)*5.4f,flower.y-Cos(r)*5.4f,3.45f,petal);
            }
            GlowDot(flower.x,flower.y,2.35f,UiGold);
            legend="?  传闻    宝箱  已发现    青点  你    花朵  "+DewLedger.Herbs[species]+
                (left>0?" · "+CeilToInt(left)+" 秒":"");
        }
        if(present){
            GlowDot(you.x,you.y,6,new Color(.17f,.94f,.87f));
            RingAt(you,8,1.5f,UiIvory);
        }
        DewText(frame.x+16,y+371,447,legend,14,UiCeladon);
        float a=x+690;
        CacheIcon(new Vector2(a+22,y+25),1.34f,!live,true);
        LabelColored(new Rect(a+52,y+5,255,38),dew.CacheName(bookIsland,bookBox),23,UiIvory,1,brushLeft);
        string price=live?"雨露  +"+dew.CacheValue(bookIsland,bookBox):"已开启";
        if(live && !again && dew.Finds(bookIsland)==4)price+="    含齐集奖 8";
        DewText(a,y+56,304,price,17,UiGold);
        Hairline(a,y+96,307);
        DewCopy(a,y+109,301,83,CacheClue[bookBox],16);
        if(live && herb){
            DewText(a,y+194,305,"花锁   ·   按住 Z 各消耗 1 株",15,UiGold);
            for(int i=0;i<2;i++){
                int type=DewLedger.CacheHerb(bookIsland,bookBox,i);
                int n=dew.herbs[type];
                GlowDot(a+10+151*i,y+242,5,ForestMesh.C(DewLedger.Petal[type]));
                DewText(a+23+151*i,y+226,132,DewLedger.Herbs[type]+" ×"+n,15,n>0?UiIvory:UiGold);
            }
        }else{
            string action=live?"走到花扣正面，按 Z 开启。雨露可在工坊换取装扮和摆件。":
                again?"这处已经寻过。回春匣现在藏在「"+DewLedger.CacheTitles[dew.springBoxes[bookIsland]]+"」的位置。":
                "这处已经寻过。本岛还剩 "+(5-dew.Finds(bookIsland))+" 处，集齐后另得 8 雨露。";
            DewCopy(a,y+195,304,64,action,16);
        }
        string guidance=again?"七岛已开 "+dew.springHarvest+" 只回春匣。每次得 6 雨露，开匣后换到本岛另一处。":
            !live?"选择下一处传闻，或在左侧换岛继续寻找。":
            herb?"选中追踪后，按 Y 转向、J 引路。缺药时先去采摘，再回来开锁。":
            "追踪后按 Y 转向、J 引路。路边的药草可以留着解花锁。";
        DewCopy(a,y+271,305,62,guidance,15);
        var go=new Rect(a,y+348,307,52);
        string follow=current==bookIsland && ByCaches?"追踪这只宝箱":"前往"+NameOf(bookIsland)+"寻找";
        if(ActionButton(go,live?follow:again?"查看回春匣":"查看下一只",true))CacheAction();
    }
    void CacheAction(){
        if(!dew.CacheAvailable(bookIsland,bookBox)){bookBox=dew.Suggested(bookIsland);return;}
        BeginSearch();
    }
}
