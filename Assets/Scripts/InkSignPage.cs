using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class IslandGame {
    int signSlot;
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
        if(bookPage!=BookPage.Signs || dew==null)return false;
        void Line(float l,float top,float w,string s,int size,Color c)=>
            DrawStyledText(new Rect(x+l,y+top,w,28),s,textLeft,size,c,a);
        Card(new Rect(x,y,428,464),.97f*a,15,UiBorderGold,UiMistDeep);
        Card(new Rect(x+442,y,778,464),.97f*a,15,UiBorderSoft,UiMistDeep);
        var arts=new InkArts(dew);
        Line(26,17,195,"掌中四式",23,UiGold);
        Line(213,19,187,"数字 1–4 选招式栏",16,UiCeladon);
        Hairline(x+23,y+60,382);
        for(int i=0;i<4;i++){
            float top=75+i*62;
            int id=arts.At(i);
            bool chosen=i==signSlot;
            var r=new Rect(x+20,y+top,388,54);
            Card(r,.9f*a,8,chosen?UiBorderGold:UiBorderSoft,UiMistCard);
            Line(38,top+12,27,SignNumbers[i],18,chosen?UiGold:UiMuted);
            SignSeal(x+96,y+top+27,id,a,17);
            Line(137,top+12,98,InkSigns.Names[id],19,id>0?SignColor(id):UiMuted);
            Line(252,top+12,138,chosen?"选中":id==0?"待装入":InkSigns.Motions[id],15,chosen?UiGold:UiCeladon);
            if(GUI.Button(r,GUIContent.none,GUIStyle.none))FocusSign(i);
        }
        Line(28,326,370,"左键三连   ·   右键蓄力   ·   F 格挡反击",16,UiIvory);
        Line(28,359,373,"B 背包换首饰。换装不改变已学招式。",15,UiCeladon);
        if(ActionButton(new Rect(x+23,y+400,382,41),"退格    卸下第 "+(signSlot+1)+" 式",false,false,a,16,arts.At(signSlot)>0))SetScroll(0);
        Line(469,16,249,"七岛武学卷册",22,UiGold);
        Line(733,18,470,"与村民交谈按 K 学招    ·    已习得 "+DewLedger.Count(dew.learnedScrolls)+" / 7",16,UiCeladon);
        Hairline(x+466,y+57,730);
        for(int id=1;id<=InkManual.Bloom;id++){
            float top=66+(id-1)*43;
            var row=new Rect(x+459,y+top,744,40);
            bool own=dew.Studied(id),chosen=id==scrollChoice;
            if(chosen || row.Contains(Event.current.mousePosition))
                Card(row,.92f*a,7,chosen?UiBorderGold:UiBorderSoft,UiMistCard);
            ScrollSeal(new Rect(row.x+7,row.y+3,34,34),id,a);
            Line(512,top+6,96,InkManual.Name(id)+"卷",17,own?UiGold:UiIvory);
            Line(612,top+6,222,InkManual.Teacher(id),15,UiCeladon);
            Line(844,top+6,225,TechniqueInfo(id,arts),15,UiIvory);
            int key=arts.Key(id);
            Line(1081,top+6,110,!own?"未请教":id==InkManual.Bloom?"G 终式":key==0?"可装入":key+" 号位",15,own?UiGold:UiMuted);
            if(GUI.Button(row,GUIContent.none,GUIStyle.none)){
                scrollChoice=id;
                if(own && id!=InkManual.Bloom)SetScroll(id);
            }
        }
        Hairline(x+467,y+374,726);
        Line(470,383,716,InkManual.Detail[scrollChoice],16,UiIvory);
        Line(470,420,718,"↑ ↓  选卷    回车  装入或交换    ·    换位保留冷却    ·    净莲单独使用 G 键",15,UiMuted);
        return true;
    }
}
