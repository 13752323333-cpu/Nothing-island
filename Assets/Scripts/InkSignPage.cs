using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class IslandGame {
    bool signPage;
    int signSlot,signChoice;
    static Rect SignTab(float x,float y)=>new Rect(x+756,y-50,184,36);
    void TurnSigns(){
        signPage=!signPage;showDays=false;
        if(signPage)FocusSign(signSlot);
        PlayUiTone(.105f,signPage?1.28f:.89f);
    }
    void FocusSign(int index){
        signSlot=index;
        signChoice=dew!=null && dew.worn[index]>=0?dew.worn[index]%3:0;
    }
    void ToggleJewel(int style){
        if(dew==null || duel.Active || !dew.Wear(style))return;
        signChoice=style%3;
        signs.Sync(new InkArts(dew));
        dew.Save();
        PlayUiTone(.14f,1.24f);
    }
    bool SignKeys(){
        if(Input.GetKeyDown(KeyCode.Q)){TurnSigns();return true;}
        if(!signPage)return false;
        if(Input.GetKeyDown(KeyCode.V)){signPage=false;TurnDayPage();return true;}
        int slot=NumberKey();
        if(slot>=0)FocusSign(slot);
        if(Input.GetKeyDown(KeyCode.UpArrow))signChoice=(signChoice+2)%3;
        if(Input.GetKeyDown(KeyCode.DownArrow))signChoice=(signChoice+1)%3;
        if(Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))ToggleJewel(signSlot*3+signChoice);
        if((Input.GetKeyDown(KeyCode.Backspace) || Input.GetKeyDown(KeyCode.Delete)) && dew!=null)
            ToggleJewel(dew.worn[signSlot]);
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
        if(ActionButton(SignTab(x,y),signPage?"Q    返回手记":"Q    首饰技能",false,signPage,a,16))TurnSigns();
        if(!signPage || dew==null)return false;
        if(ActionButton(DayTab(x,y),DayPlan.Hour((int)villageTime)+"     V   村民作息",false,false,a,16)){
            signPage=false;TurnDayPage();return true;
        }
        void Line(float l,float top,float w,string s,int size,Color c)=>
            DrawStyledText(new Rect(x+l,y+top,w,28),s,textLeft,size,c,a);
        Card(new Rect(x,y,428,464),.97f*a,15,UiBorderGold,UiMistDeep);
        Card(new Rect(x+442,y,778,464),.97f*a,15,UiBorderSoft,UiMistDeep);
        Line(26,18,177,"首饰与技能",23,UiGold);
        Line(214,20,193,"数字 1–4 选择位置",16,UiCeladon);
        Hairline(x+23,y+61,382);
        Line(27,74,383,"左键普攻。戴上首饰后可用 F 护翼、G 施法。",16,UiIvory);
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
            Line(252,top+13,143,id==0?DewLedger.Slots[i]+" · 未佩戴":DewLedger.Clothes[dew.worn[i]],15,current?UiGold:UiMuted);
            if(GUI.Button(r,GUIContent.none,GUIStyle.none)){
                FocusSign(i);PlayUiTone(.083f,1.1f);
            }
        }
        Hairline(x+23,y+377,382);
        if(ActionButton(new Rect(x+22,y+396,387,44),"退格    取下"+DewLedger.Slots[signSlot],false,false,a,16,dew.worn[signSlot]>=0))
            ToggleJewel(dew.worn[signSlot]);
        Line(469,18,235,SignNumbers[signSlot]+"   "+DewLedger.Slots[signSlot],23,UiGold);
        Line(752,20,449,"与村民对话按 J 兑换   ·   同一部位同时佩戴一件",16,UiCeladon);
        Hairline(x+467,y+61,726);
        for(int j=0;j<3;j++){
            int style=signSlot*3+j,item=IslandItems.Wear+style,id=InkArts.Sign(style);
            bool own=dew.Has(style),worn=dew.worn[signSlot]==style;
            float top=74+j*108;
            var r=new Rect(x+459,y+top,744,99);
            bool hot=r.Contains(Event.current.mousePosition);
            Card(r,.90f*a,9,hot || j==signChoice?UiBorderGold:UiBorderSoft,UiMistCard);
            PackIcon(item,new Rect(r.x+10,r.y+15,67,67));
            Line(547,top+4,154,DewLedger.Clothes[style],19,UiIvory);
            Line(707,top+4,338,InkSigns.Names[id]+"    ·    冷却 "+InkSigns.Seconds[id]+" 秒",16,SignColor(id));
            Line(1081,top+4,109,worn?"取下":own?"佩戴":"未兑换",16,own?UiGold:UiMuted);
            Line(547,top+32,649,InkSigns.Details[id]+"   "+InkArts.Effects[style],13,UiCeladon);
            Line(547,top+61,640,own?worn?"佩戴中    ·    取下后技能消失":"已拥有    ·    点此佩戴":
                Vendor(item)+"    ·    "+VillageMarket.Cost(item),15,worn?UiGold:UiIvory);
            if(GUI.Button(r,GUIContent.none,GUIStyle.none)){
                signChoice=j;
                if(own)ToggleJewel(style);
            }
        }
        Hairline(x+467,y+405,726);
        Line(470,416,715,"↑ ↓  选首饰      回车  佩戴或取下      Q  返回手记      Tab  合上     ·     换装保留冷却",15,UiMuted);
        return true;
    }
}
