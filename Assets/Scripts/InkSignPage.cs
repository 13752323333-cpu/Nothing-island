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
        if(id==InkManual.Bloom){InkFlower(x,y,size,c,a);DiamondDot(x,y,size*.34f,c,true,a);return;}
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
    static string WeaponTiming(InkWeapon item)=>"精准 "+item.Window.ToString("0.00")+" 秒    ·    全反击 "+item.Counter+" 层    ·    "+
        (item.Tempo<.9f?"疾速":item.Tempo<=1?"轻快":item.Tempo<1.25f?"稳健":"沉重");
    void WeaponSeal(Rect r,int id,float alpha){
        Color color=Color.Lerp(ForestMesh.C(InkWeapon.Rack[id].Hue),UiIvory,.17f);
        Card(r,.93f*alpha,7,WithAlpha(color,.62f),UiMistDeep);
        if(Event.current.type!=EventType.Repaint)return;
        float size=r.width*.32f;
        var origin=r.center;
        void Pen(float x0,float y0,float x1,float y1,float width=.13f){
            Vector2 from=origin+new Vector2(x0,y0)*size;
            Vector2 line=new Vector2(x1-x0,y1-y0)*size;
            var matrix=GUI.matrix;
            GUIUtility.RotateAroundPivot(Atan2(line.y,line.x)*Rad2Deg,from);
            float h=Max(1.2f,width*size);
            GUI.DrawTexture(new Rect(from.x-h*.5f,from.y-h*.5f,line.magnitude+h,h),Texture2D.whiteTexture,
                ScaleMode.StretchToFill,true,0,WithAlpha(color,alpha),0,h*.5f);
            GUI.matrix=matrix;
        }
        if(id==0){InkFlower(origin.x,origin.y,size*.88f,color,alpha);return;}
        if(id==InkWeapon.Fan){
            for(int i=-2;i<=2;i++)Pen(0,.82f,.47f*i,-.85f+.13f*i*i,.11f);
            for(int i=-2;i<2;i++)Pen(.47f*i,-.85f+.13f*i*i,.47f*(i+1),-.85f+.13f*(i+1)*(i+1),.23f);
        }else if(id==InkWeapon.Bow){
            Pen(-.67f,-.95f,-.67f,.95f,.06f);Pen(-.67f,-.95f,.18f,-.54f);
            Pen(-.67f,.95f,.18f,.54f);Pen(.18f,.54f,.46f,0);Pen(.18f,-.54f,.46f,0);
            Pen(-.89f,0,1,0);Pen(.78f,-.15f,1,0);Pen(.78f,.15f,1,0);
        }else{
            Pen(-.84f,.84f,.76f,-.76f);
            switch(id){
                case InkWeapon.Sword:
                    Pen(-.32f,.32f,.72f,-.72f,.28f);Pen(-.79f,-.04f,.04f,.79f);break;
                case InkWeapon.Hammer:Pen(.07f,-.96f,.96f,-.07f,.57f);break;
                case InkWeapon.Spear:
                    Pen(.37f,-.18f,.9f,-.9f,.23f);Pen(.18f,-.37f,.9f,-.9f,.23f);
                    Pen(.29f,-.32f,.48f,.33f);break;
                case InkWeapon.Twins:
                    Pen(.84f,.84f,-.76f,-.76f,.16f);Pen(-.84f,.23f,-.23f,.84f);Pen(.84f,.23f,.23f,.84f);break;
                case InkWeapon.Staff:
                    WheelCircle(origin+new Vector2(.58f,-.58f)*size,size*.42f,WithAlpha(color,alpha),1.7f);
                    Pen(-.04f,.57f,.54f,.12f);break;
            }
        }
    }
    void WeaponBook(float x,float y,float a,InkArts arts){
        void Line(float l,float top,float w,string s,int size,Color c)=>
            DrawStyledText(new Rect(x+l,y+top,w,28),s,textLeft,size,c,a);
        for(int i=0;i<=InkWeapon.Count;i++){
            var item=InkWeapon.Rack[i];
            var top=62+i*38;
            var row=new Rect(x+459,y+top,744,36);
            bool owned=dew.OwnWeapon(i);
            if(weaponChoice==i || row.Contains(Event.current.mousePosition))
                Card(row,.9f*a,6,weaponChoice==i?UiBorderGold:UiBorderSoft,UiMistCard);
            WeaponSeal(new Rect(row.x+6,row.y+2,32,32),i,a);
            Line(510,top+4,145,item.Name+" · "+item.Style,16,owned?UiGold:UiIvory);
            Line(665,top+4,215,InkReach.Style(i),15,UiCeladon);
            Line(885,top+4,169,"普攻  "+item.Pattern,15,UiIvory);
            Line(1078,top+4,118,arts.Weapon==i?"已装备":owned?duel.Active?"已拥有":"可装备":item.Price+" 雨露",15,owned?UiGold:UiMuted);
            if(GUI.Button(row,GUIContent.none,GUIStyle.none)){weaponChoice=i;ChooseWeapon(i);}
        }
        var chosen=InkWeapon.Rack[weaponChoice];
        Hairline(x+467,y+371,726);
        Line(470,378,714,chosen.Attack+"  "+chosen.Block,15,UiIvory);
        Line(470,413,730,WeaponTiming(chosen)+(!dew.OwnWeapon(weaponChoice)?"    ·    购买于 "+InkManual.Teacher(InkManual.Lesson(weaponChoice-1)):duel.Active?"    ·    交锋结束后可换装":"    ·    回车装备    退格换回徒手"),15,UiCeladon);
    }
    bool SignPage(float x,float y,float a){
        if(bookPage!=BookPage.Signs || dew==null)return false;
        void Line(float l,float top,float w,string s,int size,Color c)=>
            DrawStyledText(new Rect(x+l,y+top,w,28),s,textLeft,size,c,a);
        Card(new Rect(x,y,428,464),.97f*a,15,UiBorderGold,UiMistDeep);
        Card(new Rect(x+442,y,778,464),.97f*a,15,UiBorderSoft,UiMistDeep);
        var arts=new InkArts(dew);
        Line(26,17,195,"四式轮盘",23,UiGold);
        Line(213,19,187,duel.Active?"交锋中   仅供查看":"1–4   选择装配位置",16,UiCeladon);
        Hairline(x+23,y+60,382);
        for(int i=0;i<4;i++){
            float top=75+i*62;
            int id=arts.At(i);
            bool chosen=i==signSlot;
            var r=new Rect(x+20,y+top,388,54);
            Card(r,.9f*a,8,chosen?UiBorderGold:UiBorderSoft,UiMistCard);
            Line(34,top+12,52,SignNumbers[i]+" "+InkWheel.Sides[i],15,chosen?UiGold:UiMuted);
            SignSeal(x+106,y+top+27,id,a,17);
            Line(137,top+12,98,InkSigns.Names[id],19,id>0?SignColor(id):UiMuted);
            Line(252,top+12,138,id==0?"待装入":InkRoles.Function(id),15,chosen?UiGold:UiCeladon);
            if(GUI.Button(r,GUIContent.none,GUIStyle.none))FocusSign(i);
        }
        Line(28,326,370,"左键普攻    右键轮盘    V 闪避    F 格挡",16,UiIvory);
        string link=InkPairs.Note(scrollChoice);
        Line(28,359,384,weaponPage?(weaponChoice==0?"":"全反击   ·   ")+InkDuel.Reply(weaponChoice):link??"B 背包换法器    ·    法器只提供被动增益",15,UiCeladon);
        if(duel.Active){
            Line(28,405,375,"交锋结束后，可更换武器和四格卷轴。",16,UiGold);
        }else if(weaponPage){
            if(ActionButton(new Rect(x+23,y+400,382,41),"退格   收起"+arts.Arm.Name+"，换回徒手",false,false,a,16,arts.Weapon!=0)){
                weaponChoice=0;ChooseWeapon(0);
            }
        }else if(ActionButton(new Rect(x+23,y+400,382,41),"退格    卸下"+InkWheel.Sides[signSlot]+"方招式",false,false,a,16,arts.At(signSlot)>0))SetScroll(0);
        bool second=scrollChoice>InkManual.Bloom;
        if(TabButton(new Rect(x+464,y+10,112,38),"正卷",!second && !weaponPage,a))TurnVolume(false);
        if(TabButton(new Rect(x+583,y+10,112,38),"续卷",second && !weaponPage,a))TurnVolume(true);
        if(TabButton(new Rect(x+702,y+10,112,38),"武器",weaponPage,a))OpenWeapons();
        Line(837,16,363,"武器  "+arts.Arm.Name+"    ·    已学 "+DewLedger.Count(dew.learnedScrolls)+"/14    ·    村民 K 购买",16,UiCeladon);
        Hairline(x+466,y+57,730);
        if(weaponPage){WeaponBook(x,y,a,arts);return true;}
        second=scrollChoice>InkManual.Bloom;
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
            Line(1081,top+6,110,!own?(second && !dew.Studied(InkManual.Lesson(InkManual.Instructor(id)))?"先购正卷":InkManual.Price(id)+" 雨露"):key==0?duel.Active?"已习得":"可装入":InkWheel.Sides[key-1]+"方",15,own?UiGold:UiMuted);
            if(GUI.Button(row,GUIContent.none,GUIStyle.none)){
                scrollChoice=id;
                if(own)SetScroll(id);
            }
        }
        Hairline(x+467,y+374,726);
        Line(470,383,716,InkRoles.Function(scrollChoice)+"    "+InkManual.Detail[scrollChoice],16,UiIvory);
        Line(470,420,718,duel.Active?"← →  切页    ↑ ↓  查看招式    ·    退出手记后，按住右键选招":"← →  切页    ↑ ↓  选招    回车装入或交换    ·    右键选招，松开释放，回中取消",15,UiMuted);
        return true;
    }
}
