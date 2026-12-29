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
        if(id>InkManual.Bloom){SequelSeal(x,y,id,a,size,c);return;}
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
    // The same tiny copper seals are used at the teacher, in the book and in combat.
    void SequelSeal(float x,float y,int id,float alpha,float size,Color tint){
        var ink=WithAlpha(tint,alpha);
        void Pen(float x0,float y0,float x1,float y1,float width=.14f){
            var from=new Vector2(x+x0*size,y+y0*size);
            var d=new Vector2(x1-x0,y1-y0)*size;
            float h=Max(1.24f,width*size);
            var matrix=GUI.matrix;
            GUIUtility.RotateAroundPivot(Atan2(d.y,d.x)*Rad2Deg,from);
            GUI.DrawTexture(new Rect(from.x-h*.32f,from.y-h*.5f,d.magnitude+h*.64f,h),
                Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,ink,0,h*.5f);
            GUI.matrix=matrix;
        }
        if(id==InkSigns.Thunder){
            Pen(.35f,-1,-.44f,.08f,.29f);Pen(-.42f,.08f,.38f,-.08f,.21f);Pen(.38f,-.08f,-.34f,1,.23f);
        }else if(id==InkSigns.Crane){
            Pen(-.86f,.11f,0,.46f);Pen(0,.46f,.82f,-.46f);Pen(-.78f,-.82f,0,.4f,.23f);
            Pen(-.8f,-.83f,.28f,.09f);Pen(.83f,-.46f,1,-.27f);
        }else if(id==InkSigns.Tide){
            Pen(-.93f,.41f,-.32f,-.38f);Pen(-.32f,-.38f,.17f,-.6f);
            Pen(.17f,-.6f,.61f,-.31f,.21f);Pen(.46f,-.37f,.05f,.04f);
            Pen(.05f,.04f,.55f,.42f,.21f);Pen(.55f,.42f,1,.29f);Pen(-.71f,.7f,.61f,.7f);
        }else if(id==InkSigns.Dream){
            for(int side=-1;side<=1;side+=2){
                Pen(0,.24f,side*.74f,-.61f,.51f);Pen(.16f*side,.22f,.51f*side,.63f,.4f);
                Pen(0,0,side*.22f,-.79f,.08f);
            }
        }else if(id==InkSigns.Ember){
            Pen(-.56f,.34f,0,.84f);Pen(0,.84f,.59f,.32f);
            Pen(.59f,.32f,.42f,-.45f);Pen(.42f,-.45f,.12f,-.06f);
            Pen(.12f,-.06f,-.16f,-.87f,.26f);Pen(-.16f,-.87f,-.56f,.34f);Pen(0,.27f,0,.76f,.22f);
        }else if(id==InkSigns.Comet){
            Pen(-.4f,.37f,.75f,-.78f);Pen(.16f,.55f,.8f,-.09f);Pen(-.66f,-.12f,-.04f,-.79f);
            GlowDot(x-size*.44f,y+size*.44f,size*.37f,ink);
        }else{
            Pen(-.43f,.81f,-.13f,-.87f,.23f);Pen(.17f,.74f,.5f,-.6f);
            Pen(-.26f,-.1f,-.84f,-.57f,.22f);Pen(-.38f,.26f,.24f,-.11f);Pen(.31f,.36f,.88f,-.06f,.23f);
        }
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
        string link=InkPairs.Note(scrollChoice);
        Line(28,359,384,link??"B 背包换首饰。换装不改变已学招式。",15,link==null?UiCeladon:UiGold);
        if(ActionButton(new Rect(x+23,y+400,382,41),"退格    卸下第 "+(signSlot+1)+" 式",false,false,a,16,arts.At(signSlot)>0))SetScroll(0);
        Line(469,16,195,"七岛武学卷册",21,UiGold);
        bool second=scrollChoice>InkManual.Bloom;
        if(TabButton(new Rect(x+637,y+10,126,38),"←  正卷",!second,a))TurnVolume(false);
        if(TabButton(new Rect(x+769,y+10,126,38),"续卷  →",second,a))TurnVolume(true);
        Line(916,16,280,"K   拜师     ·     已习得  "+DewLedger.Count(dew.learnedScrolls)+" / 14",16,UiCeladon);
        Hairline(x+466,y+57,730);
        for(int rowIndex=0;rowIndex<7;rowIndex++){
            int id=(second?8:1)+rowIndex;
            float top=66+rowIndex*43;
            var row=new Rect(x+459,y+top,744,40);
            bool own=dew.Studied(id),chosen=id==scrollChoice;
            if(chosen || row.Contains(Event.current.mousePosition))
                Card(row,.92f*a,7,chosen?UiBorderGold:UiBorderSoft,UiMistCard);
            ScrollSeal(new Rect(row.x+7,row.y+3,34,34),id,a);
            Line(512,top+6,96,InkManual.Name(id)+"卷",17,own?UiGold:UiIvory);
            Line(612,top+6,222,InkManual.Teacher(id),15,UiCeladon);
            Line(844,top+6,225,TechniqueInfo(id,arts),15,UiIvory);
            int key=arts.Key(id);
            Line(1081,top+6,110,!own?(second && !dew.Studied(InkManual.Lesson(InkManual.Instructor(id)))?"先学正卷":"未请教"):id==InkManual.Bloom?"G 终式":key==0?"可装入":key+" 号位",15,own?UiGold:UiMuted);
            if(GUI.Button(row,GUIContent.none,GUIStyle.none)){
                scrollChoice=id;
                if(own && id!=InkManual.Bloom)SetScroll(id);
            }
        }
        Hairline(x+467,y+374,726);
        Line(470,383,716,InkManual.Detail[scrollChoice],16,UiIvory);
        Line(470,420,718,"← →  翻卷    ↑ ↓  选招    回车装入或交换    ·    合式须在 3 秒内连用    ·    G 净莲",15,UiMuted);
        return true;
    }
}
