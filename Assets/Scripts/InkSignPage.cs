using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class IslandGame {
    bool signPage;
    int signSlot,signChoice=1;
    static Rect SignTab(float x,float y)=>new Rect(x+756,y-50,184,36);
    void TurnSigns(){
        signPage=!signPage;showDays=false;
        if(signPage)FocusSign(signSlot);
        PlayUiTone(.105f,signPage?1.28f:.89f);
    }
    void FocusSign(int index){
        signSlot=index;
        if(signs[index]>0)signChoice=signs[index];
    }
    void SaveSigns(){
        if(Application.isPlaying){
            PlayerPrefs.SetInt(InkSigns.Preference,signs.Pack());
            PlayerPrefs.Save();
        }
        PlayUiTone(.14f,1.24f);
    }
    void BindSign(int id){
        if(id>0)signChoice=id;
        if(signs.Equip(signSlot,id))SaveSigns();
    }
    void InitialSigns(){signs.Default();FocusSign(signSlot);SaveSigns();}
    bool SignKeys(){
        if(Input.GetKeyDown(KeyCode.Q)){TurnSigns();return true;}
        if(!signPage)return false;
        if(Input.GetKeyDown(KeyCode.V)){signPage=false;TurnDayPage();return true;}
        int slot=NumberKey();
        if(slot>=0)FocusSign(slot);
        if(Input.GetKeyDown(KeyCode.UpArrow))signChoice=(signChoice+InkSigns.Count-2)%InkSigns.Count+1;
        if(Input.GetKeyDown(KeyCode.DownArrow))signChoice=signChoice%InkSigns.Count+1;
        if(Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))BindSign(signChoice);
        if(Input.GetKeyDown(KeyCode.Backspace) || Input.GetKeyDown(KeyCode.Delete))BindSign(0);
        if(Input.GetKeyDown(KeyCode.R))InitialSigns();
        return true;
    }
    static Color SignColor(int id)=>id==0?UiMuted:Color.Lerp(ForestMesh.C(InkSigns.Tints[id]),UiIvory,.21f);
    static readonly string[] SignNumbers={"1","2","3","4"};
    void SignSeal(float x,float y,int id,float a,float size){
        if(Event.current.type!=EventType.Repaint)return;
        Color c=SignColor(id);
        if(id==0){GlowDot(x,y,2.7f,WithAlpha(c,a));return;}
        if(id==InkSigns.Dew){InkDrop(x,y,size,WithAlpha(c,a),true);return;}
        if(id==InkSigns.Lotus || id==InkSigns.Rain)InkFlower(x,y,size,c,a);
        if(id==InkSigns.Lotus)return;
        int n=id==InkSigns.Stars?2:id==InkSigns.Frost?6:id==InkSigns.Rain?5:9;
        for(int i=0;i<n;i++){
            float u=i*2*PI/n+.54f;
            float d=size*(id==InkSigns.Rain?.96f:id==InkSigns.Stars?.53f:.65f);
            float r=size*(id==InkSigns.Stars?.45f:id==InkSigns.Return?.085f+.016f*i:.158f);
            GlowDot(x+d*Cos(u),y-d*Sin(u),r,WithAlpha(c,a));
        }
        if(id==InkSigns.Frost)GlowDot(x,y,size*.27f,WithAlpha(c,a));
    }
    bool SignPage(float x,float y,float a){
        if(ActionButton(SignTab(x,y),signPage?"Q    返回手记":"Q    装配手势",false,signPage,a,16))TurnSigns();
        if(!signPage)return false;
        if(ActionButton(DayTab(x,y),DayPlan.Hour((int)villageTime)+"     V   村民作息",false,false,a,16)){
            signPage=false;TurnDayPage();return true;
        }
        void Line(float l,float top,float w,string s,int size,Color c)=>
            DrawStyledText(new Rect(x+l,y+top,w,28),s,textLeft,size,c,a);
        Card(new Rect(x,y,428,464),.97f*a,15,UiBorderGold,UiMistDeep);
        Card(new Rect(x+442,y,778,464),.97f*a,15,UiBorderSoft,UiMistDeep);
        Line(26,18,177,"掌中铃光",23,UiGold);
        Line(214,20,193,"数字 1–4 选择位置",16,UiCeladon);
        Hairline(x+23,y+61,382);
        Line(27,74,383,"左键普攻，按住可连发。空位不会施法。",16,UiIvory);
        for(int i=0;i<4;i++){
            float top=117+62*i;
            var r=new Rect(x+20,y+top,388,53);
            bool current=i==signSlot;
            int id=signs[i];
            Color tint=SignColor(id);
            bool hot=r.Contains(Event.current.mousePosition);
            Card(r,(current?.98f:.67f)*a,9,current || hot?UiBorderGold:UiBorderSoft,UiMistCard);
            var square=new Rect(r.x+12,r.y+11,32,31);
            Card(square,.95f*a,6,current?UiBorderGold:UiBorderSoft,UiMistDeep);
            DrawStyledText(square,SignNumbers[i],text,17,current?UiGold:UiIvory,a);
            SignSeal(r.x+76,r.y+26,id,a,16);
            Line(122,top+12,126,InkSigns.Names[id],20,tint);
            Line(252,top+13,143,current?"正在装配":id==0?"未装配":InkSigns.Motions[id],15,current?UiGold:UiMuted);
            if(GUI.Button(r,GUIContent.none,GUIStyle.none)){
                FocusSign(i);PlayUiTone(.083f,1.1f);
            }
        }
        Hairline(x+23,y+377,382);
        if(ActionButton(new Rect(x+22,y+396,187,44),"退格    卸下",false,false,a,16,signs[signSlot]!=0))BindSign(0);
        if(ActionButton(new Rect(x+220,y+396,186,44),"R    恢复初始",false,false,a,16))InitialSigns();
        Line(469,18,206,"手势图谱",23,UiIvory);
        Line(777,20,422,"点选手势装入  "+SignNumbers[signSlot]+"  号位，重复装配会交换位置",15,UiCeladon);
        Hairline(x+467,y+61,726);
        for(int id=1;id<=InkSigns.Count;id++){
            float top=72+(id-1)*54;
            var r=new Rect(x+459,y+top,744,49);
            int slot=signs.Slot(id);
            bool choice=signChoice==id,hot=r.Contains(Event.current.mousePosition);
            if(choice || hot)Card(r,.88f*a,7,hot?UiBorderGold:UiBorderSoft,UiMistCard);
            Color tint=SignColor(id);
            SignSeal(r.x+28,r.y+24,id,a,14);
            Line(510,top+10,123,InkSigns.Motions[id]+" · "+InkSigns.Names[id],17,tint);
            Line(639,top+10,389,InkSigns.Details[id],15,UiIvory);
            Line(1037,top+10,74,(int)InkSigns.Seconds[id]+" 秒",15,UiMuted);
            Line(1110,top+10,89,slot<0?"可装配":SignNumbers[slot]+" 号位",15,slot<0?UiMuted:UiGold);
            if(GUI.Button(r,GUIContent.none,GUIStyle.none))BindSign(id);
        }
        Hairline(x+467,y+405,726);
        Line(470,416,715,"↑ ↓  选手势      回车  装配      Q  返回手记      Tab  合上     ·     换位后保留冷却时间",15,UiMuted);
        return true;
    }
}
