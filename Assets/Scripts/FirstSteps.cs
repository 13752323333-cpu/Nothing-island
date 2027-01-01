using UnityEngine;

// A guide for the player's own save. It observes travel and story events,
// never moves the traveller, awards items, or advances an unfinished puzzle.
public sealed partial class IslandGame {
    const string LessonPref="isle.lesson.1";
    const int Walked=1,Flew=2,ReadMap=4,SawSea=8,MuteLessons=16,StartedGuide=32;
    int lessonFlags,lessonPage;
    Vector3 lessonFoot;
    bool lessonLoaded,lessonTracking;
    bool Learned(int mask)=>(lessonFlags&mask)!=0;
    void Learn(int flags){
        if(lessonFlags==flags)return;
        lessonFlags=flags;
        PlayerPrefs.SetInt(LessonPref,lessonFlags);
    }
    void StepLessons(){
        if(rain==null)return;
        if(!lessonLoaded){
            lessonLoaded=true;
            lessonFlags=PlayerPrefs.GetInt(LessonPref,0);
            // Don't interrupt returning players with the controls for a new game.
            if(rain.Wander && !Learned(StartedGuide))Learn(lessonFlags|Walked|Flew|ReadMap|SawSea);
        }
        if(Learned(MuteLessons))return;
        if(bookPage==BookPage.Map && rain.Wander)Learn(lessonFlags|ReadMap);
        if(rain.Wander || menu || hidden || !HandsFree || wheel.Open || HudDetails ||
            duel.Active || sailing || ride.Active || current!=0 && !deep.Active){
            lessonTracking=false;
            return;
        }
        int flags=lessonFlags|StartedGuide;
        if(deep.Active)flags|=SawSea;
        if(!lessonTracking){lessonFoot=p;lessonTracking=true;}
        if((p-lessonFoot).sqrMagnitude>1.44f && (TravelKey(KeyCode.W) || TravelKey(KeyCode.A) ||
            TravelKey(KeyCode.S) || TravelKey(KeyCode.D)))flags|=Walked;
        if(motor.Wings && !grounded && !swimming && !deep.Active && RiseKey)flags|=Flew;
        if(rain.Chord(0)!=0)flags|=Walked;
        if((rain.Chord(0)&2)!=0)flags|=Flew;
        Learn(flags);
    }

    bool FirstWalk=>!Learned(MuteLessons|Walked) && !rain.Wander && current==0 && rain.Chord(0)==0;
    string LessonHint(){
        if(!lessonLoaded || Learned(MuteLessons) || !compass || !HandsFree || HudDetails || !LocalTrail ||
            FindingResident || WildWalk || GuidedSide || MailRun || houseGuide!=null || tracking>=0)return null;
        if(rain.Wander)return null;
        if(deep.Active){
            if(deep.Isle!=0 || !Learned(SawSea) || deep.Charting || deep.Story.Reading)return null;
            return !deep.Story.InReach && !rain.Free(0)?"沿金光游向贝壳":null;
        }
        if(current!=0 || aloft || route.Island!=0 || route.Sea)return null;
        int slot=route.Target(rain,chosenNote);
        if(FirstWalk)return "W A S D   走向金色风铃";
        if(slot<0){
            if(rain.CanDive(0))return "Shift   在深潭按住下潜";
            if(rain.StageReady(0))return "去小兔身边，风会学你的脚步";
            return null;
        }
        var gap=route.Spot(slot,windClock)-p-Vector3.up;
        switch(route.Task(slot)){
            case RainRoute.Action.Through:
                if(!motor.Wings || grounded)return Learned(Flew)?"空格   飞向风环":"按住空格   飞起来";
                if(gap.y>1.5f)return "空格   再飞高一点";
                if(gap.y< -1.5f)return "Shift   降低一点";
                return "W A S D   飞过风环中心";
            case RainRoute.Action.Strike:
                if(gap.sqrMagnitude>81)return "按住 Q   加速靠近墨晶";
                return "鼠标   对准墨晶";
            default:
                if(gap.y>3)return "空格   飞近风铃";
                return "鼠标   转动视角，跟着金光走";
        }
    }

    static readonly string[] GuideTopics={"第一座岛","飞行与潜水","战斗","探索","背包与家园"};
    static readonly (string key,string text)[][] GuideLines={
        new[]{
            ("W A S D","沿着金光找风铃，按 E 唤醒风。一处就够了。"),
            ("E","在小兔身边留下脚步。风会慢一拍跟你走。"),
            ("走几步","停下等风，照亮归路。折回金点，把光留在脚边。"),
            ("Shift","走到深潭，按住下潜。空格上浮，也能在岸上起飞。"),
            ("E","顺着光路找到贝壳，轻敲一下。按 R 回到岸上。")
        },new[]{
            ("鼠标","转动视角。看不到方向时，按 J 打开光路。"),
            ("空格","按住上升，松开悬停。在水里可以上浮。"),
            ("Shift","按住下降。在已开启的深潭里可以下潜。"),
            ("Q","在岸上或空中按住加速，会消耗体力。"),
            ("R","从水下回潭口，或从空中回岛。")
        },new[]{
            ("左键","按住连续攻击。按 X 转向魔影。"),
            ("右键","按住选技能，松开施放。移回中心松开就取消。"),
            ("F","按住格挡，不耗体力。精准挡住后点左键全反击。"),
            ("V","消耗体力闪避。闪避时有一小段无敌时间。"),
            ("长按 B","不想打时，按住 B 安抚魔影。")
        },new[]{
            (GuideMapKey,"查看地图。净化雾杉岛后选岛，按 C 前往。"),
            ("按住 Alt","查看详细状态，显示鼠标。松开回到游戏。"),
            ("Z","寻找宝箱。走到箱子正面再按 Z 打开。"),
            ("I","寻找附近建筑。按 O 切换目标。"),
            ("H","隐藏或显示界面。按 F8 拍照。")
        },new[]{
            ("B","轻按打开背包，长按打开快捷轮盘。"),
            ("E 再按 K","和村民交谈，按 K 用草药或雨露换卷轴。"),
            (GuideMapKey+" 再按 Q","选择已学技能，装入右键轮盘。"),
            ("F1 / F2 / F3","用背包里的草药恢复生命、体力或法力。"),
            ("B","净化雾杉岛后，买图纸、备好材料，就能建家园。")
        }
    };
    bool LessonDone(int row)=>row switch {
        0=>rain.StageReady(0),
        1=>visitShore.Drawing && current==0 || rain.CanDive(0),
        2=>rain.CanDive(0),
        3=>Learned(SawSea) || rain.Wander,
        _=>rain.Wander
    };
    void DrawLessons(float x,float y,float w,float a){
        float step=(w+6)/GuideTopics.Length;
        for(int j=0;j<GuideTopics.Length;j++){
            if(ActionButton(new Rect(x+step*j,y,step-6,33),GuideTopics[j],false,lessonPage==j,a,14))
                lessonPage=j;
        }
        var lines=GuideLines[lessonPage];
        for(int i=0;i<lines.Length;i++){
            float top=y+46+39*i;
            bool mark=lessonPage==0,done=mark && LessonDone(i);
            if(mark)DiamondDot(x+9,top+16,4,done?UiGold:UiMuted,done,a);
            Keycap(x+24,top+3,lines[i].key,"",a,done,26);
            DrawStyledText(new Rect(x+155,top,w-156,32),lines[i].text,textLeft,15,done?UiCeladon:UiIvory,a);
        }
        Hairline(x,y+246,w);
        bool muted=Learned(MuteLessons);
        int doneCount=0;
        for(int i=0;i<5;i++)if(LessonDone(i))doneCount++;
        string status=muted?"已关闭新手提示":rain.Wander?"已完成雾杉岛教程":
            lessonPage==0?"雾杉岛    "+doneCount+" / 5":lessonPage==2?"敌人快击中你时按 F，就能精准格挡。":
            lessonPage==3?"在物件旁按住 T，可以仔细看。":"按住 Alt 查看详细状态。";
        DrawStyledText(new Rect(x+4,y+256,w-178,36),status,textLeft,14,UiCeladon,a);
        if(ActionButton(new Rect(x+w-158,y+256,158,36),muted?"开启新手提示":"关闭新手提示",false,!muted,a,14)){
            Learn(lessonFlags^MuteLessons);
            PlayerPrefs.Save();
        }
    }
}
