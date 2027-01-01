using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using Use=HearthMap.Use;

public sealed partial class IslandGame {
    Texture2D hearthPlate;
    int printedVolume=-1;
    void VisitChip(float x,float y,float width,string key,string label,VisitKey input,bool gold=false){
        var r=new Rect(x,y,width,39);
        bool hover=r.Contains(Event.current.mousePosition);
        if(hover)Pill(r,.75f,UiMistDeep,UiBorderGold);
        float size=MeasureKeycap(key,label);
        Keycap(x+Max(3,(width-size)*.5f),y+6,key,label,1,hover || gold,26);
        if(GUI.Button(r,GUIContent.none,GUIStyle.none))houseKey=input;
    }
    void WorldPearl(Vector3 point,float w,float h,bool guide,string label){
        var a=view.WorldToViewportPoint(point);
        if(!guide && (a.z<.01f || a.x<.04f || a.x>.96f || a.y<.18f || a.y>.89f))return;
        if(a.z<0){a.x=a.x>.5f?-1:2;a.y=.47f;}
        float x=Clamp(a.x*w,guide?135:20,w-(guide?135:20));
        float y=Clamp((1-a.y)*h,148,h-174);
        y+=Sin(clock*3.27f)*3;
        DiamondDot(x,y,10,UiMistDeep,true,.87f);
        DiamondDot(x,y,8,UiGold,false,.96f);
        DiamondDot(x,y,3.5f,UiIvory,true);
        if(guide){
            float wide=Max(113,MeasureWidth(label,text,15)+32);
            var area=new Rect(x-wide*.5f,y-53,wide,35);
            Pill(area,.9f,UiMistCard,UiBorderGold);
            DrawStyledText(area,label,text,15,UiIvory,1);
        }
    }
    bool VisitPrompt(float w,float h,string prompt){
        if(!CanVisit || Visiting)return false;
        if(houseGuide!=null && offer==null){
            int distance=RoundToInt((houseGuide.at-p).magnitude);
            var target=houseGuide.house.name+(houseGuide.Stairs?" · 木梯":"");
            WorldPearl(houseGuide.at+Vector3.up*1.58f,w,h,true,target+"    "+distance+" 米");
        }
        if(offer==null){
            if(houseGuide==null && (!HudDetails || !guideNear) || rest || travelSpeed>10 || duel.Active)return false;
            // Keep story instructions and the ordinary controls in their own
            // strip. The compact route tab uses the right margin.
            bool change=houseGuide!=null && choiceCount>1;
            float span=change?309:164;
            var tab=new Rect(w-span-27,h-68,span,43);
            Pill(tab,.88f,UiMistCard,houseGuide!=null?UiBorderGold:UiBorderSoft);
            VisitChip(tab.x+7,tab.y+2,150,"I",houseGuide!=null?"收起指引":"附近建筑",VisitKey.Use,true);
            if(change)VisitChip(tab.x+148,tab.y+2,151,"O","下一处",VisitKey.Cycle);
            return false;
        }
        WorldPearl(offer.mark+Vector3.up*.14f,w,h,false,null);
        var label=offer.verb;
        bool switchable=offerCount>1;
        float use=MeasureKeycap("I",label)+26,cycle=switchable?MeasureKeycap("O","换一个")+27:0;
        float name=MeasureWidth(offer.house.name,text,15)+23;
        bool task=!string.IsNullOrEmpty(prompt);
        float more=task?Min(w-name-use-cycle-86,MeasureWidth(prompt,text,15)+36):0;
        float total=name+use+cycle+more+38,x=(w-total)*.5f,y=h-72;
        Pill(new Rect(x,y,total,49),.96f,UiMistDeep,UiBorderGold);
        x+=12;
        if(task){
            DrawStyledText(new Rect(x,y,more-22,49),prompt,text,15,UiIvory,.93f);
            DiamondDot(x+more-8,y+24,3,UiGold,true);
            x+=more;
        }
        DrawStyledText(new Rect(x,y,name,49),offer.house.name,text,15,UiCeladon,1);
        x+=name;
        VisitChip(x,y+5,use,"I",label,VisitKey.Use,true);
        if(switchable)VisitChip(x+use,y+5,cycle,"O","换一个",VisitKey.Cycle);
        return true;
    }
    void DrawVisit(float w,float h){
        if(hidden)return;
        var s=houseSpot;
        if(readingHere){ReadingDesk(w,h);return;}
        if(s.Lens && houseStep==VisitStep.Busy){
            float cross=w*.5f,mid=h*.5f;
            DiamondDot(cross,mid,6,UiIvory,false,.8f);
            for(int j=-1;j<=1;j+=2){
                PaperStrip(new Rect(cross+j*29-14,mid,28,1.5f),UiIvory,.78f);
                PaperStrip(new Rect(cross,mid+j*29-14,1.5f,28),UiIvory,.78f);
            }
            var lens=new Rect(w*.5f-247,h-83,494,54);
            Pill(lens,.921f,UiMistDeep,UiBorderGold);
            DrawStyledText(new Rect(lens.x+9,lens.y,331,54),"拖动环视    ·    滚轮或 W / S 变焦",text,16,UiIvory,1);
            VisitChip(lens.x+342,lens.y+7,133,"I","放下",VisitKey.Done,true);
            return;
        }
        if(houseStep==VisitStep.Stand)return;
        if(s.Stairs){
            var bar=new Rect(w*.5f-290,h-92,580,67);
            Card(bar,.929f,12,UiBorderGold,UiMistDeep);
            float progress=InverseLerp(s.ladder.foot.y,s.ladder.lip.y,p.y);
            float step=(bar.width-66)/s.ladder.steps;
            for(int k=0;k<s.ladder.steps;k++)
                PaperStrip(new Rect(bar.x+33+step*k,bar.y+11,step-4,3.5f),k+.49f<=progress*s.ladder.steps?UiGold:UiMuted,
                    k+.49f<=progress*s.ladder.steps?1:.37f);
            VisitChip(bar.x+17,bar.y+19,111,"W","向上",VisitKey.Up,true);
            VisitChip(bar.x+125,bar.y+19,115,"S","向下",VisitKey.Down);
            VisitChip(bar.x+236,bar.y+19,174,"空格",autoClimb==0?"自动攀爬":"停在这里",VisitKey.Auto);
            VisitChip(bar.x+406,bar.y+19,157,"Esc","松手",VisitKey.Done);
            return;
        }
        if(s.Passage || houseStep==VisitStep.Approach){
            var r=new Rect(w*.5f-124,h-82,248,47);
            Pill(r,.88f,UiMistDeep,UiBorderGold);
            DrawStyledText(r,s.verb+"    ·    "+s.house.name,brushCenter,18,UiIvory,1);
            return;
        }
        if(s.Sitting){
            var seat=new Rect(w*.5f-258,h-85,516,56);
            Pill(seat,.94f,UiMistDeep,UiBorderGold);
            DrawStyledText(new Rect(seat.x+19,seat.y,169,56),s.house.name,brushCenter,17,UiGold,1);
            if(s.volume>=0)VisitChip(seat.x+179,seat.y+8,186,"空格","取书来读",VisitKey.Action,true);
            else if(s.use==Use.Row)VisitChip(seat.x+179,seat.y+8,186,"空格","划一桨",VisitKey.Action,true);
            else DrawStyledText(new Rect(seat.x+179,seat.y,186,56),s.swing?"W / S   荡秋千":"拖动环视",text,15,UiMuted,1);
            VisitChip(seat.x+363,seat.y+8,133,"I","起身",VisitKey.Done);
            return;
        }
        var task=TaskAt(s.use);
        var tray=new Rect(w*.5f-313,h-129,626,102);
        Card(tray,.946f,9,UiBorderGold,UiMistDeep);
        string title=houseBeat==3?task.answer:s.house.name+"    ·    "+(houseBeat==1?task.name:task.second);
        DrawStyledText(new Rect(tray.x+15,tray.y+8,tray.width-30,37),title,proseCenter,19,UiIvory,1);
        float left=tray.x+72;
        for(int i=0;i<3;i++)DiamondDot(left+25*i,tray.y+68,i==houseBeat-1?7:5,UiGold,i<houseBeat,i<houseBeat?1:.66f);
        VisitChip(left+77,tray.y+49,235,"空格",houseBeat==1?task.second:houseBeat==2?task.last:"再来一次",VisitKey.Action,true);
        VisitChip(left+318,tray.y+49,139,"I","离开",VisitKey.Done);
    }
    static void PaperStrip(Rect r,Color color,float opacity=1,float radius=0){
        GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,
            new Color(color.r,color.g,color.b,opacity),0,radius);
    }
    static void PrintedText(Rect r,string words,GUIStyle font,int size,Color color){
        font.fontSize=size;
        font.normal.textColor=color;
        GUI.Label(r,words,font);
    }
    void ReadingDesk(float w,float h){
        var book=HearthBooks.Shelf[volume];
        if(printedVolume!=volume || !hearthPlate){
            HearthPrint.Draw(ref hearthPlate,volume);printedVolume=volume;
        }
        Color stock=C(0xf5ebcf),paper=C(0xfcf2dc),ink=C(0x233d36),light=C(0x7e6548),gold=C(0xb8945a);
        float spine=w*.5f,top=(h-548)*.5f-19;
        float left=spine-488;
        PaperStrip(new Rect(0,0,w,h),UiMistDeep,.65f);
        var r=new Rect(left-13,top-12,1002,577);
        PaperStrip(new Rect(r.x+4,r.y+12,r.width,r.height),Color.black,.29f,12);
        PaperStrip(r,C(0x244f47),1,9);
        PaperStrip(new Rect(r.x+5,r.y+5,r.width-10,r.height-10),gold,.85f,6);
        PaperStrip(new Rect(r.x+7,r.y+7,r.width-14,r.height-14),C(0x17362e),1,5);
        for(int j=3;j>=0;j--){
            float inset=j*1.83f;
            PaperStrip(new Rect(left-inset,top+inset,976+2*inset,548+inset*.46f),
                Color.Lerp(stock,light,.18f*j),1,6);
        }
        PaperStrip(new Rect(spine,top,488,548),paper,1,4);
        for(int i=0;i<30;i++){
            float y=top+13+17.8f*i;
            PaperStrip(new Rect(left+18,y,940,1),gold,.034f);
        }
        for(int j=0;j<13;j++){
            float gap=2.18f*j;
            PaperStrip(new Rect(spine-gap,top,2.35f,548),light,.043f*(1-j/13f));
            PaperStrip(new Rect(spine+gap,top,2.35f,548),light,.101f*(1-j/13f));
        }
        PaperStrip(new Rect(spine-.8f,top,1.6f,548),light,.46f);
        for(int j=0;j<6;j++){
            float y=top+53+j*88;
            PaperStrip(new Rect(spine-6,y,12,3),light,.56f,1.5f);
            PaperStrip(new Rect(spine-4,y,8,2),stock,.98f,1);
        }
        float center=left+241;
        PrintedText(new Rect(left+33,top+43,418,29),book.author,proseCenter,17,light);
        PrintedText(new Rect(left+23,top+84,438,61),book.title,brushCenter,37,ink);
        PaperStrip(new Rect(center-57,top+168,114,1.4f),gold,.78f);
        DiamondDot(center,top+168,4,gold,true);
        GUI.DrawTexture(new Rect(left+41,top+201,400,235),hearthPlate);
        PrintedText(new Rect(left+20,top+467,440,34),"空 灵 岛    ·    檐 下 藏 书",text,15,light);
        float sx=spine+56;
        float alpha=1-Clamp01(turnInk/.24f);
        float shift=18*(1-alpha)*(readBack?-1:1);
        PaperStrip(new Rect(spine+400,top-8,27,82),C(0xa34132),.966f);
        PaperStrip(new Rect(spine+405,top,1.3f,69),stock,.56f);
        PaperStrip(new Rect(spine+421,top,1.3f,69),stock,.56f);
        PrintedText(new Rect(sx,top+45,288,29),"第 "+(housePage==0?"一":housePage==1?"二":"三")+" 叶",prose,16,light);
        PrintedText(new Rect(sx+shift,top+83,363,52),book.headings[housePage],brushLeft,30,ink);
        PaperStrip(new Rect(sx,top+152,373,1),gold,.52f);
        PrintedText(new Rect(sx+shift,top+186,373,254),book.pages[housePage],prose,22,ink);
        var stamp=new Rect(spine+371,top+450,55,42);
        PaperStrip(stamp,C(0xa94233),.97f,3);
        GUI.DrawTexture(new Rect(stamp.x+3,stamp.y+3,49,36),Texture2D.whiteTexture,
            ScaleMode.StretchToFill,true,0,stock,1,2);
        PrintedText(stamp,housePage==2?"卷终":"藏书",brushCenter,17,stock);
        for(int j=0;j<3;j++)DiamondDot(sx+8+23*j,top+483,5.6f,j==housePage?ink:light,j==housePage);
        if(turnInk>0){
            float band=88*Sin(alpha*PI);
            PaperStrip(new Rect(readBack?spine:spine+488-band,top,band,548),light,.137f);
            PaperStrip(new Rect(readBack?spine+band:spine+488-band,top,1,548),gold,.65f);
        }
        if(GUI.Button(new Rect(left,top,479,548),GUIContent.none,GUIStyle.none))houseKey=VisitKey.Previous;
        if(GUI.Button(new Rect(spine,top,488,548),GUIContent.none,GUIStyle.none))houseKey=VisitKey.Next;
        float by=top+589;
        if(ActionButton(new Rect(left-4,by,147,45),"A   上一页",available:housePage>0))houseKey=VisitKey.Previous;
        if(ActionButton(new Rect(left+157,by,147,45),"D   下一页",available:housePage<2))houseKey=VisitKey.Next;
        DrawStyledText(new Rect(left+307,by,464,45),"已夹书签    ·    "+(housePage+1)+" / 3      H   看人物",text,16,UiIvory,1);
        if(ActionButton(new Rect(spine+300,by,191,45),"Esc   合上书",true))houseKey=VisitKey.Done;
    }
}
