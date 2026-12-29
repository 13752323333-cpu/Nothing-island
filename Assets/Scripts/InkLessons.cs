using UnityEngine;

public sealed partial class IslandGame {
    int lessonHost=-1;
    bool lessonRequest,lessonSequel;
    int LessonPage=>lessonSequel?InkManual.Sequel(lessonHost):InkManual.Lesson(lessonHost);
    bool CanStudy=>dew!=null && !duel.Active && TalkingToLocal && !tradeOpen &&
        villagers.Index==lessonHost && lessonHost>=0 && lessonHost<7;
    void CloseLesson(){lessonHost=-1;lessonRequest=lessonSequel=false;}
    bool LessonInput(){
        if(!TalkingToLocal || tradeOpen || dew==null || duel.Active){CloseLesson();return false;}
        if(lessonHost<0){
            if(!lessonRequest && !Input.GetKeyDown(KeyCode.K))return false;
            lessonRequest=false;lessonHost=villagers.Index;
            lessonSequel=dew.Studied(InkManual.Lesson(lessonHost));
            villageClick=IslandFolk.Choice.None;
            PlayUiTone(.11f,1.15f);
        }else if(!CanStudy || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.B))CloseLesson();
        else if(Input.GetKeyDown(KeyCode.LeftArrow))lessonSequel=false;
        else if(Input.GetKeyDown(KeyCode.RightArrow))lessonSequel=true;
        else if(Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))CopyScroll();
        return true;
    }
    void CopyScroll(){
        if(!CanStudy)return;
        int id=LessonPage;
        if(!dew.Study(lessonHost,id))return;
        signs.Sync(new InkArts(dew));
        dew.Save();
        signs.echoes.Start(InkEchoes.Kind.Lesson,p+Vector3.up,Vector3.forward,id,life:1.41f);
        CloseSound(IslandSound.Fx.Paper,.32f);
        PlayUiTone(.18f,1.42f);
    }
    void ScrollSeal(Rect r,int id,float a){
        Color c=id==InkManual.Bloom?UiGold:SignColor(id);
        Card(r,.91f*a,9,WithAlpha(c,.65f),UiMistDeep);
        if(id==InkManual.Bloom)InkFlower(r.center.x,r.center.y,16,c,a);
        else SignSeal(r.center.x,r.center.y,id,a,r.width*.31f);
    }
    string TechniqueInfo(int id,InkArts arts)=>id==InkManual.Bloom?
        "G    "+arts.Petals+" 瓣莲光  ·  "+TravelerVitals.BloomCost+" 法力":arts.Stats(id).Timing;
    void DrawLesson(float w,float h){
        if(!CanStudy)return;
        int id=LessonPage;
        var arts=new InkArts(dew);
        bool learned=dew.Studied(id);
        bool locked=lessonSequel && !dew.Studied(InkManual.Lesson(lessonHost));
        float x=(w-764)*.5f,y=(h-442)*.5f;
        Card(new Rect(x,y,764,442),.985f,13,UiBorderGold,UiMistDeep);
        if(TabButton(new Rect(x+36,y+14,186,38),"←    正卷",!lessonSequel))lessonSequel=false;
        if(TabButton(new Rect(x+228,y+14,186,38),"续卷    →",lessonSequel))lessonSequel=true;
        DrawStyledText(new Rect(x+455,y+16,272,34),"先习正卷，再向同一位师傅请教续卷",text,15,UiCeladon,1);
        Hairline(x+34,y+59,696);
        y+=58;
        void Line(float l,float t,float width,string value,int size,Color tint)=>
            DrawStyledText(new Rect(x+l,y+t,width,34),value,textLeft,size,tint,1);
        ScrollSeal(new Rect(x+38,y+29,66,66),id,1);
        Line(126,24,375,InkManual.Name(id)+"卷",27,UiGold);
        Line(126,61,397,InkManual.Teacher(id)+"  ·  "+IslandFolk.Roles[lessonHost],16,UiCeladon);
        Line(492,42,250,TechniqueInfo(id,arts),16,UiIvory);
        Hairline(x+34,y+114,696);
        Line(38,121,690,"「"+InkManual.Verse[id]+"」",17,UiIvory);
        Line(38,163,690,InkManual.Detail[id],17,UiCeladon);
        string note=InkPairs.Note(id);
        if(note!=null)Line(38,202,690,"三秒内连用    ·    "+note,16,UiIvory);
        int key=arts.Key(id);
        string status=locked?"先向这位师傅请教「"+InkManual.Name(InkManual.Lesson(lessonHost))+"」，即可拓印续卷。":
            !learned?"亲手拓印，永久习得。无需雨露或首饰。":
            id==InkManual.Bloom?"已习得    ·    交锋中积满莲光，按 G 施展。":
            key>0?"已习得    ·    已装入 "+key+" 号位，按 "+key+" 施展。":"已收录    ·    在风的手记按 Q，选择招式栏后装入。";
        Line(38,243,689,status,17,UiGold);
        Hairline(x+34,y+289,696);
        if(ActionButton(new Rect(x+36,y+311,185,45),"B    返回")){CloseLesson();return;}
        if(!lessonSequel && learned && !dew.Studied(InkManual.Sequel(lessonHost))){
            if(ActionButton(new Rect(x+440,y+311,282,45),"→    继续请教续卷",true,false,1,17))lessonSequel=true;
        }else if(ActionButton(new Rect(x+440,y+311,282,45),locked?"尚未习得正卷":learned?"已收入卷册":"回车    拓印并习得",
            true,false,1,17,!learned && !locked))CopyScroll();
    }
    int scrollChoice=1;
    void FocusSign(int slot){
        signSlot=slot;
        if(dew!=null && dew.Bound(slot)>0)scrollChoice=dew.Bound(slot);
    }
    void TurnVolume(bool next){
        int who=InkManual.Instructor(scrollChoice);
        scrollChoice=next?InkManual.Sequel(who):InkManual.Lesson(who);
    }
    void SetScroll(int id){
        if(dew==null || duel.Active || !dew.BindScroll(signSlot,id))return;
        signs.Sync(new InkArts(dew));dew.Save();
        CloseSound(IslandSound.Fx.Paper,.23f);
    }
    bool SignKeys(){
        if(bookPage!=BookPage.Signs)return false;
        int slot=NumberKey();
        if(slot>=0)FocusSign(slot);
        if(Input.GetKeyDown(KeyCode.LeftArrow))TurnVolume(false);
        if(Input.GetKeyDown(KeyCode.RightArrow))TurnVolume(true);
        int start=scrollChoice>InkManual.Bloom?8:1;
        if(Input.GetKeyDown(KeyCode.UpArrow))scrollChoice=start+(scrollChoice-start+6)%7;
        if(Input.GetKeyDown(KeyCode.DownArrow))scrollChoice=start+(scrollChoice-start+1)%7;
        if(Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))SetScroll(scrollChoice);
        if(Input.GetKeyDown(KeyCode.Backspace) || Input.GetKeyDown(KeyCode.Delete))SetScroll(0);
        return true;
    }
}
