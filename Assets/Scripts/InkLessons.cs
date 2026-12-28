using UnityEngine;

public sealed partial class IslandGame {
    int lessonHost=-1;
    bool lessonRequest;
    bool CanStudy=>dew!=null && !duel.Active && TalkingToLocal && !tradeOpen &&
        villagers.Index==lessonHost && lessonHost>=0 && lessonHost<7;
    void CloseLesson(){lessonHost=-1;lessonRequest=false;}
    bool LessonInput(){
        if(!TalkingToLocal || tradeOpen || dew==null || duel.Active){CloseLesson();return false;}
        if(lessonHost<0){
            if(!lessonRequest && !Input.GetKeyDown(KeyCode.K))return false;
            lessonRequest=false;lessonHost=villagers.Index;
            villageClick=IslandFolk.Choice.None;
            PlayUiTone(.11f,1.15f);
        }else if(!CanStudy || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.B))CloseLesson();
        else if(Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))CopyScroll();
        return true;
    }
    void CopyScroll(){
        if(!CanStudy)return;
        int id=InkManual.Lesson(lessonHost);
        if(!dew.Study(lessonHost,id))return;
        signs.Sync(new InkArts(dew));
        dew.Save();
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
        int id=InkManual.Lesson(lessonHost);
        var arts=new InkArts(dew);
        bool learned=dew.Studied(id);
        float x=(w-764)*.5f,y=(h-384)*.5f;
        Card(new Rect(x,y,764,384),.985f,13,UiBorderGold,UiMistDeep);
        void Line(float l,float t,float width,string value,int size,Color tint)=>
            DrawStyledText(new Rect(x+l,y+t,width,34),value,textLeft,size,tint,1);
        ScrollSeal(new Rect(x+38,y+29,66,66),id,1);
        Line(126,24,375,InkManual.Name(id)+"卷",27,UiGold);
        Line(126,61,397,InkManual.Teacher(id)+"  ·  "+IslandFolk.Roles[lessonHost],16,UiCeladon);
        Line(492,42,250,TechniqueInfo(id,arts),16,UiIvory);
        Hairline(x+34,y+114,696);
        Line(38,134,690,"「"+InkManual.Verse[id]+"」",17,UiIvory);
        Line(38,182,690,InkManual.Detail[id],17,UiCeladon);
        int key=arts.Key(id);
        string status=!learned?"亲手拓印，永久习得。无需雨露或首饰。":
            id==InkManual.Bloom?"已习得    ·    交锋中积满莲光，按 G 施展。":
            key>0?"已习得    ·    已装入 "+key+" 号位，按 "+key+" 施展。":"已收录    ·    在风的手记按 Q，选择招式栏后装入。";
        Line(38,235,689,status,17,UiGold);
        Hairline(x+34,y+289,696);
        if(ActionButton(new Rect(x+36,y+311,185,45),"B    返回")){CloseLesson();return;}
        if(ActionButton(new Rect(x+440,y+311,282,45),learned?"已收入卷册":"回车    拓印并习得",true,false,1,17,!learned))CopyScroll();
    }
    int scrollChoice=1;
    void FocusSign(int slot){
        signSlot=slot;
        if(dew!=null && dew.Bound(slot)>0)scrollChoice=dew.Bound(slot);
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
        if(Input.GetKeyDown(KeyCode.UpArrow))scrollChoice=(scrollChoice+InkManual.Bloom-2)%InkManual.Bloom+1;
        if(Input.GetKeyDown(KeyCode.DownArrow))scrollChoice=scrollChoice%InkManual.Bloom+1;
        if(Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))SetScroll(scrollChoice);
        if(Input.GetKeyDown(KeyCode.Backspace) || Input.GetKeyDown(KeyCode.Delete))SetScroll(0);
        return true;
    }
}
