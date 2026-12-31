#if VALE_REVIEW
using Input=ReviewControls;
#endif
using UnityEngine;

public sealed partial class IslandGame {
    int lessonHost=-1,lessonTab;
    bool lessonRequest;
    int LessonPage=>lessonTab==1?InkManual.Sequel(lessonHost):InkManual.Lesson(lessonHost);
    bool CanStudy=>dew!=null && !duel.Active && TalkingToLocal && !tradeOpen &&
        villagers.Index==lessonHost && lessonHost>=0 && lessonHost<7;
    void CloseLesson(){
        lessonHost=-1;lessonTab=0;lessonRequest=false;
        scrollViewer?.Dispose();scrollViewer=null;goodsId=0;
    }
    bool LessonInput(){
        if(!TalkingToLocal || tradeOpen || dew==null || duel.Active){CloseLesson();return false;}
        if(lessonHost<0){
            if(!lessonRequest && !Input.GetKeyDown(KeyCode.K))return false;
            lessonRequest=false;
            if(!rain.Wander){Say("净化雾杉岛后可向村民学习卷轴");return true;}
            lessonHost=villagers.Index;
            lessonTab=!dew.Studied(InkManual.Lesson(lessonHost))?0:
                !dew.Studied(InkManual.Sequel(lessonHost))?1:2;
            villageClick=IslandFolk.Choice.None;
            PlayUiTone(.11f,1.15f);
        }else if(!CanStudy || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.B))CloseLesson();
        else if(Input.GetKeyDown(KeyCode.LeftArrow))lessonTab=(lessonTab+2)%3;
        else if(Input.GetKeyDown(KeyCode.RightArrow))lessonTab=(lessonTab+1)%3;
        else if(Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))TradeLesson();
        return true;
    }
    void TradeLesson(){
        if(!CanStudy)return;
        int id=LessonPage,weapon=lessonHost+1;
        bool arm=lessonTab==2;
        if(arm){
            if(!dew.OwnWeapon(weapon) && !dew.BuyWeapon(lessonHost,weapon))return;
            if(!dew.EquipWeapon(weapon))return;
        }else if(!dew.Study(lessonHost,id))return;
        signs.Sync(new InkArts(dew));
        dew.Save();
        if(!arm)signs.echoes.Start(InkEchoes.Kind.Lesson,p+Vector3.up,Vector3.forward,id,life:1.41f);
        CloseSound(arm?IslandSound.Fx.Chimes:IslandSound.Fx.Paper,.32f);
        PlayUiTone(.18f,1.42f);
    }
    void ScrollSeal(Rect r,int id,float a){
        Color c=id==InkManual.Bloom?UiGold:SignColor(id);
        Card(r,.91f*a,9,WithAlpha(c,.65f),UiMistDeep);
        if(id==InkManual.Bloom)InkFlower(r.center.x,r.center.y,16,c,a);
        else SignSeal(r.center.x,r.center.y,id,a,r.width*.31f);
    }
    string TechniqueInfo(int id,InkArts arts)=>id==InkManual.Bloom?
        arts.Petals+" 瓣  ·  "+arts.Stats(id).Timing:arts.Stats(id).Timing;
    void DrawLesson(float w,float h){
        if(!CanStudy)return;
        bool inspect=w>=1058;
        float x=(w-786+(inspect?248:0))*.5f,y=(h-442)*.5f;
        Card(new Rect(x,y,786,442),.985f,13,UiBorderGold,UiMistDeep);
        if(TabButton(new Rect(x+36,y+14,134,38),"正卷",lessonTab==0))lessonTab=0;
        if(TabButton(new Rect(x+177,y+14,134,38),"续卷",lessonTab==1))lessonTab=1;
        if(TabButton(new Rect(x+318,y+14,134,38),"武器",lessonTab==2))lessonTab=2;
        DrawStyledText(new Rect(x+468,y+16,282,34),"雨露 "+dew.dew+"    ·    卷页 "+dew.scrollLeaves,text,17,UiGold,1);
        Hairline(x+34,y+59,718);
        y+=58;
        void Line(float l,float t,float width,string value,int size,Color tint)=>
            DrawStyledText(new Rect(x+l,y+t,width,34),value,textLeft,size,tint,1);
        int id=LessonPage,weapon=lessonHost+1;
        var arts=new InkArts(dew);
        var item=InkWeapon.Rack[weapon];
        bool arm=lessonTab==2;
        bool owned=arm?dew.OwnWeapon(weapon):dew.Studied(id);
        bool locked=lessonTab==1 && !dew.Studied(InkManual.Lesson(lessonHost));
        int cost=arm?item.Price:dew.Tuition(id);
        bool poor=!owned && dew.dew<cost;
        if(inspect)ShowGoods(x-248,y-58,arm?weapon:id,arm);
        if(arm)WeaponSeal(new Rect(x+38,y+29,66,66),weapon,1);
        else ScrollSeal(new Rect(x+38,y+29,66,66),id,1);
        Line(126,24,355,arm?item.Name+"  ·  "+InkReach.Style(weapon):InkManual.Name(id)+"卷  ·  "+InkRoles.Function(id),23,UiGold);
        Line(126,61,384,InkManual.Teacher(id)+"  ·  "+IslandFolk.Roles[lessonHost],16,UiCeladon);
        Line(494,41,269,arm?"普攻  "+item.Pattern:TechniqueInfo(id,arts),16,UiIvory);
        Hairline(x+34,y+114,718);
        Line(38,121,710,arm?"普攻    "+item.Attack:"「"+InkManual.Verse[id]+"」",17,UiIvory);
        Line(38,163,710,arm?"格挡    "+item.Block:InkManual.Detail[id],17,UiCeladon);
        string note=InkPairs.Note(id);
        Line(38,202,710,arm?WeaponTiming(item)+"   ·   "+InkDuel.Reply(weapon):note!=null?"三秒内连用    ·    "+note:
            "按住右键打开四式轮盘，指向招式后松开。",16,UiIvory);
        int key=arts.Key(id);
        string status=!arm && !poor && id==InkManual.Bloom && FlightRules.Star(rain)?"星辉净莲    ·    清除来袭飞刺，追加四束星光，定住群敌。":locked?"先购买「"+InkManual.Name(InkManual.Lesson(lessonHost))+"」正卷，再购买续卷。":
            poor?"还差 "+(cost-dew.dew)+" 雨露    ·    每岛首次采到一种外圈草药可得 3 雨露，也可交付草药赚取。":
            !owned?arm?"购买后立即装备。交锋外在手记按 Q 可换回徒手或已购武器。":"购买后永久习得，自动装入空位。四格已满时在手记按 Q 调换。":
            arm?arts.Weapon==weapon?"已装备    ·    法器和四式轮盘保持不变。":"已购买    ·    可免费换上。":
            key>0?"已装入轮盘"+InkWheel.Sides[key-1]+"方    ·    按住右键选招，松开施展。":
            "已收入卷册    ·    在手记中按 Q 选择位置并装入。";
        Line(38,243,711,status,17,poor || locked?UiCoral:UiGold);
        Hairline(x+34,y+289,718);
        if(ActionButton(new Rect(x+36,y+311,140,45),"B    返回")){CloseLesson();return;}
        Line(198,316,257,owned?"已购入":cost+(!arm && dew.scrollLeaves>=2?" 雨露 + 卷页 ×2 · 半价":" 雨露    ·    永久"),17,UiGold);
        string label=locked?"需先购买正卷":poor?"雨露不足":!owned?arm?"回车   购买并装备":"回车   购买并习得":
            arm?arts.Weapon==weapon?"已装备":"回车   换上武器":"已习得";
        bool enabled=!locked && !poor && (!owned || arm && arts.Weapon!=weapon);
        if(ActionButton(new Rect(x+459,y+311,289,45),label,true,false,1,17,enabled))TradeLesson();
    }
    int scrollChoice=1,weaponChoice;
    bool weaponPage;
    void FocusSign(int slot){
        signSlot=slot;weaponPage=false;
        if(dew!=null && dew.Bound(slot)>0)scrollChoice=dew.Bound(slot);
    }
    void TurnVolume(bool next){
        int who=InkManual.Instructor(scrollChoice);
        scrollChoice=next?InkManual.Sequel(who):InkManual.Lesson(who);
        weaponPage=false;
    }
    void SetScroll(int id){
        if(dew==null || duel.Active || !dew.BindScroll(signSlot,id))return;
        signs.Sync(new InkArts(dew));dew.Save();
        CloseSound(IslandSound.Fx.Paper,.23f);
    }
    void ChooseWeapon(int id){
        if(dew==null || duel.Active || !dew.EquipWeapon(id))return;
        signs.Sync(new InkArts(dew));dew.Save();
        CloseSound(IslandSound.Fx.Chimes,.22f);
    }
    void OpenWeapons(){weaponPage=true;weaponChoice=dew.weapon;}
    bool SignKeys(){
        if(bookPage!=BookPage.Signs)return false;
        int slot=NumberKey();
        if(slot>=0)FocusSign(slot);
        int page=weaponPage?2:scrollChoice>InkManual.Bloom?1:0;
        bool prev=Input.GetKeyDown(KeyCode.LeftArrow),next=Input.GetKeyDown(KeyCode.RightArrow);
        if(prev || next){
            page=(page+(prev?2:1))%3;
            if(page==2)OpenWeapons();else TurnVolume(page==1);
        }
        bool enter=Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
        bool clear=Input.GetKeyDown(KeyCode.Backspace) || Input.GetKeyDown(KeyCode.Delete);
        int dy=(Input.GetKeyDown(KeyCode.DownArrow)?1:0)-(Input.GetKeyDown(KeyCode.UpArrow)?1:0);
        if(weaponPage){
            weaponChoice=(weaponChoice+dy+8)%8;
            if(enter)ChooseWeapon(weaponChoice);
            if(clear){weaponChoice=0;ChooseWeapon(0);}
        }else{
            int start=scrollChoice>InkManual.Bloom?8:1;
            scrollChoice=start+(scrollChoice-start+dy+7)%7;
            if(enter)SetScroll(scrollChoice);
            if(clear)SetScroll(0);
        }
        return true;
    }
}
