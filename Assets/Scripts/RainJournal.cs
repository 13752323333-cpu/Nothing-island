using UnityEngine;

// Journal, dialogue ritual cards, keepsake pages and skyfall presentation.
// All dimensions are in IslandGame's 1280 x 720 reference space.
public sealed partial class IslandGame {
    void GlowDot(float x,float y,float r,Color color){
        GUI.DrawTexture(new Rect(x-r,y-r,2*r,2*r),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,r);
    }
    void Hairline(float x,float y,float length){
        GUI.DrawTexture(new Rect(x,y,length,1),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,
            new Color(.898f,.782f,.542f,.279f),0,0);
    }
    void SelectJournalIsland(int i){
        if(!rain.Open(i)){Say("墨雨未散   ·   先去"+NameOf(rain.Frontier));PlayUiTone(.10f,.82f);return;}
        EndMail();fieldIsland=-1;meadow.wild.circuit.End();
        traceReturn=false;optional=-1;
        pinned=pinned==i?-1:i;
        compass=true;
        PlayUiTone(.12f,1.22f);
    }
    void DrawWindSeal(Vector3[] path,Vector2 center,int id){
        if(Event.current.type!=EventType.Repaint)return;
        GUI.DrawTexture(new Rect(center.x-21,center.y-21,42,42),Texture2D.whiteTexture,
            ScaleMode.StretchToFill,true,0,WithAlpha(UiGold,.48f),1,21);
        float phase=Mathf.Repeat(Time.unscaledTime*.38f,1);
        for(int n=0;n<path.Length;n++){
            var v=path[n];
            var mark=center+new Vector2(v.x,id==3?-v.y:-v.z)*16;
            float u=n/(float)(path.Length-1);
            GlowDot(mark.x,mark.y,1.45f,WithAlpha(Color.Lerp(UiGold,UiCeladon,u),.84f));
            if(n==Mathf.RoundToInt(phase*(path.Length-1)))DiamondDot(mark.x,mark.y,3.5f,UiIvory,true);
        }
        DiamondDot(center.x,center.y,3,UiGold,false);
    }
    string SeaProgress(){
        if(!rain.Wander)return "先让雾杉岛放晴    ·    四岛唤钟";
        if(!rain.Awake)return "还差 "+(4-rain.Count)+" 岛唤钟    ·    自选下一座岛";
        string goal=!rain.Healed?"雨钟已醒":!rain.Clear?"初雨已落":rain.HomeAnswered?"七海归家":"旧门尾声";
        return goal+"    ·    七海 "+rain.Count+" / 7";
    }
    void StepLetterPage(int delta){
        int end=rain.Healed?rain.Count+1:rain.Count;
        int page=reread<0?end:reread;
        page=Mathf.Clamp(page+delta,0,end);
        reread=page==end?-1:page;
        PlayUiTone(.10f,delta>0?1.24f:1.08f);
    }
    void StepShoreTarget(int sign){
        if(route.Island<0 || route.Target(rain,chosenNote)<0)return;
        int k=route.Target(rain,chosenNote);
        for(int n=1;n<=3;n++){
            int candidate=(k+sign*n+6)%3;
            if((rain.Chord(route.Island,route.Sea)&(1<<candidate))!=0)continue;
            meadow.wild.circuit.End();chosenNote=candidate;
            pinned=optional=-1;compass=true;
            PlayUiTone(.11f,1.18f);break;
        }
    }
    void DrawSkyfall(float w,float h){
        float t=ritual.PageAge;
        float bars=45*RainFinale.Ease(t,0,1.22f)*(1-RainFinale.Ease(t,20.2f,RainFinale.Duration));
        void Shade(float y,float height,float alpha){
            GUI.DrawTexture(new Rect(0,y,w,height),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,
                new Color(.018f,.033f,.063f,alpha),0,0);
        }
        Shade(0,bars,1);Shade(h-bars,bars,1);
        Shade(0,h,RainFinale.Blink(t));
        if(hidden)return;
        // No instruction panel across the sky. Allow time to read the echo
        // even with voices disabled, then leave the first drop in silence.
        void Line(float a,float b,string words){
            if(t<=a || t>=b)return;
            float fade=RainFinale.Ease(t,a,a+Mathf.Min(.44f,(b-a)*.18f))-
                RainFinale.Ease(t,b-Mathf.Min(.61f,(b-a)*.23f),b);
            Label(new Rect(0,h-47,w,43),words,20,fade);
        }
        Line(1.54f,4.9f,rain.Ending==1?"我在。":"我在。我们都在。");
        for(int i=0;i<7;i++){
            float start=RainFinale.Beat(rain,i);
            if(start<0)continue;
            float reply=start+1.07f;
            Line(reply,reply+(start>=RainFinale.Beat(6)-.01f?1.4f:RainFinale.Spacing(rain)),RainFinale.Reply(i));
        }
        Line(18.76f,21.61f,"风，你也把手伸出来。是雨。");
        if(t<3.38f || ritual.Skip>0){
            float skipA=ritual.Skip>0?1:.76f;
            LabelColored(new Rect(w-212,7,188,24),"长按空格跳过",14,UiMuted,skipA);
            if(ritual.Skip>0)ProgressBar(new Rect(w-196,34,156,5),ritual.Skip,UiGold,1);
        }
    }
    void DrawRitual(float w,float h){
        if(ritual.Performing){DrawSkyfall(w,h);return;}
        bool isChoice=ritual.AtKeeper || ritual.LetterKnocks || ritual.AtKeyChoice || ritual.Stage==RainRitual.Act.Choice || ritual.WindowChoice;
        float boxH=isChoice?206:182;
        var r=new Rect(w*.5f-392,h-boxH-26,784,boxH);
        Card(r,.92f,18,isChoice?UiBorderGold:UiBorderSoft,UiMistDeep);

        // Speaker pill at top-left
        string speaker=ritual.Speaker??"";
        bool isSelf=speaker=="我";
        bool isFeng=speaker=="风";
        Color spColor=isFeng?UiGold:isSelf?UiCeladon:UiIvory;
        float spW=Mathf.Max(78,MeasureWidth(speaker,text,15)+28);
        var spRect=new Rect(r.x+26,r.y+14,spW,28);
        Pill(spRect,.82f,isFeng?new Color(.24f,.21f,.12f,.82f):new Color(.09f,.27f,.33f,.82f),
            WithAlpha(spColor,.52f));
        DrawStyledText(spRect,speaker,text,15,spColor,1);
        if(ritual.AtWindow){
            var span=new Rect(spRect.xMax+14,spRect.y,r.width-spW-68,28);
            int id=ritual.VisitIsland;
            DrawStyledText(span,DeepSea.Names[id]+"  ·  "+RainWindows.At(id).title+"     B  离开",textLeft,14,UiMuted,1);
        }

        if(ritual.Visiting)
            DrawStyledText(new Rect(spRect.xMax+16,spRect.y,r.width-160,28),RainLines.ReturnTitles[ritual.VisitIsland]+"     B  离开",textLeft,14,UiMuted,1);
        if(ritual.ReadingAgain)
            DrawStyledText(new Rect(spRect.xMax+16,spRect.y,r.width-160,28),"重读旧信      B  收起",textLeft,14,UiMuted,1);
        // Prose dialogue body (left-aligned for effortless reading)
        DrawStyledText(new Rect(r.x+28,r.y+52,r.width-56,74),ritual.Words,prose,20,isSelf?UiCeladon:UiIvory,1);
        Hairline(r.x+28,r.yMax-(isChoice?72:52),r.width-56);

        if(isChoice){
            if(ritual.LetterKnocks && ritual.PageAge<ritual.ReadDelay){
                DrawStyledText(new Rect(r.x+28,r.yMax-59,r.width-56,40),"听一听",text,17,UiCeladon,1);
                return;
            }
            // Side-by-side interactive choice cards prevent accidental E mashing.
            float ready=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.42f,ritual.PageAge));
            string optE=ritual.AtKeeper?ritual.KeeperReply:ritual.LetterKnocks?"回答门里的孩子":ritual.AtWindow?(ritual.WindowStart?"听窗里":"收起小窗"):ritual.AtKeyChoice?"轻轻摇一下铃":"把铃交给风";
            string optF=ritual.AtKeeper?"挑战缚钟者":ritual.LetterKnocks?"亲手写下最后一横":ritual.AtWindow?(ritual.WindowStart?"听窗外":ritual.Outside?"再听窗里":"再听窗外"):ritual.AtKeyChoice?"摊开手，等风回应":"陪他一起回答";
            float cw=(r.width-72)*.5f;
            float cy=r.yMax-60;
            var leftCard=new Rect(r.x+28,cy,cw,46);
            var rightCard=new Rect(r.x+44+cw,cy,cw,46);
            bool hoverL=leftCard.Contains(Event.current.mousePosition);
            bool hoverR=rightCard.Contains(Event.current.mousePosition);
            Card(leftCard,.86f*ready,12,hoverL?UiBorderGold:new Color(1,.84f,.50f,.46f),
                hoverL?new Color(.26f,.32f,.24f,.92f):new Color(.11f,.24f,.28f,.84f));
            Card(rightCard,.86f*ready,12,hoverR?new Color(.64f,.96f,.93f,.92f):new Color(.64f,.95f,.93f,.42f),
                hoverR?new Color(.14f,.37f,.41f,.92f):new Color(.08f,.23f,.30f,.84f));
            float lw=MeasureKeycap("E",optE);
            float rw=MeasureKeycap("F",optF);
            Keycap(leftCard.x+(cw-lw)*.5f,leftCard.y+10,"E",optE,ready,true,26);
            Keycap(rightCard.x+(cw-rw)*.5f,rightCard.y+10,"F",optF,ready,false,26);
            if(ritual.PageAge>=ritual.ReadDelay){
                if(GUI.Button(leftCard,GUIContent.none,GUIStyle.none)){uiClickE=true;PlayUiTone(.14f,1.22f);}
                if(GUI.Button(rightCard,GUIContent.none,GUIStyle.none)){uiClickF=true;PlayUiTone(.14f,1.08f);}
            }
            return;
        }
        string prompt=ritual.Prompt??"";
        if(prompt.StartsWith("E")){
            string act=prompt.Substring(1).Trim();
            float pw=MeasureKeycap("E",act)+28;
            var btn=new Rect(r.xMax-pw-28,r.yMax-44,pw,34);
            bool ready=ritual.PageAge>=ritual.ReadDelay && (!ritual.BrushDone || ritual.Dry>=.46f);
            bool hover=ready && btn.Contains(Event.current.mousePosition);
            float strength=ready?1:.42f;
            Pill(btn,.82f*strength,hover?new Color(.20f,.44f,.46f,.9f):UiMistCard,hover?UiBorderGold:UiBorderSoft);
            float contentW=MeasureKeycap("E",act);
            Keycap(btn.x+(pw-contentW)*.5f,btn.y+4,"E",act,strength,hover,26);
            if(ready && GUI.Button(btn,GUIContent.none,GUIStyle.none)){uiClickE=true;PlayUiTone(.12f,1.18f);}
            if(ritual.Writing && !ritual.BrushDone){
                string guide=ready?"按住 D 或向右拖动，写完「在」的最后一横":"等笔尖落到纸上";
                DrawStyledText(new Rect(r.x+28,r.yMax-44,r.width-pw-72,34),guide,textLeft,16,UiGold,1);
            }else if(ready)DrawStyledText(new Rect(r.x+28,r.yMax-44,r.width-pw-72,34),"按 E 或点击继续",textLeft,13,UiMuted,.75f);
        }else{
            DrawStyledText(new Rect(r.x+28,r.yMax-44,r.width-56,34),prompt,text,16,UiCeladon,.9f);
        }
    }
    void DrawKeepsakes(float x,float y,float rw,float rh,float alpha){
        int shown=0;
        for(int i=0;i<5;i++){
            string note=RainLines.Keepsake(rain,i);
            if(note==null)continue;
            float top=y+54+shown*76;
            if(shown>0)Hairline(x+18,top-4,rw-36);
            Color dot=ForestMesh.C(RainBell.Pigment(i==0?0:i==1?2:i==2?3:i==3?5:6));
            GlowDot(x+24,top+22,4.5f,WithAlpha(dot,alpha));
            DrawStyledText(new Rect(x+38,top+4,rw-54,66),note,prose,15,UiIvory,alpha);
            shown++;
        }
        if(shown==0){
            DrawStyledText(new Rect(x+28,y+154,rw-56,96),"纸上只有一对湿漉漉的爪印。\n风替你把这一页留了下来。",proseCenter,16,UiMuted,.92f*alpha);
        }
        Hairline(x+20,y+rh-46,rw-40);
        DrawStyledText(new Rect(x+18,y+rh-38,rw-36,28),"按 E 或点击上方标签切换回岛屿手记",text,13,UiMuted,.86f*alpha);
    }
    void DrawJournal(float w,float h){
        if(!dewOpen && journalAnim<=.002f)return;
        float a=dewOpen?1:Mathf.SmoothStep(0,1,journalAnim);
        bool live=dewOpen && dewTab==1 && OnDeck;
        if(!live)GUI.DrawTexture(new Rect(0,0,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,
            new Color(.061f,.077f,.067f,.56f*a),0,0);
        var barRect=BookBar(w,h);
        const float totalW=1220;
        float ox=(w-totalW)*.5f,oy=barRect.yMax+12+(1-a)*12;
        var panel=dewOpen?new Rect(live?w-490:barRect.x,oy,live?462:barRect.width,552):
            new Rect(ox,oy,totalW,528);
        if(bookPage!=BookPage.Closed && Event.current.type==EventType.MouseDown && Event.current.button==0 &&
           !panel.Contains(Event.current.mousePosition) && !barRect.Contains(Event.current.mousePosition)){
            ShowJournal(BookPage.Closed);PlayUiTone(.10f,.95f);Event.current.Use();return;
        }
        if(bookPage==BookPage.Closed && Event.current.isMouse)return;
        if(DrawBookBar(barRect,a))return;
        if(dewOpen){DrawDewBook(panel,live);return;}
        if(SignPage(ox,oy,a) || DayPage(ox,oy,a))return;
        const float lw=328,mw=500,rw=364,gap=14,ch=468;
        float lx=ox,mx=lx+lw+gap,rx=mx+mw+gap;

        // --- Left Column: 7 Shores List ---
        Card(new Rect(lx,oy,lw,ch),.92f*a,16,UiBorderSoft,UiMistDeep);
        DrawStyledText(new Rect(lx+20,oy+12,lw-40,30),RainLines.Title,textLeft,21,UiIvory,a);
        DrawStyledText(new Rect(lx+20,oy+42,lw-40,22),SeaProgress(),textLeft,13,UiCeladon,.92f*a);
        ProgressBar(new Rect(lx+20,oy+69,lw-40,5),rain.Count/7f,UiGold,a);

        int id=ReadingField?current:pinned>=0?pinned:deep.Active?deep.Isle:
            rain.Clear || foundTime>0?Mathf.Max(0,lastSea):Selected();
        for(int i=0;i<7;i++){
            float top=oy+86+i*47;
            var row=new Rect(lx+12,top,lw-24,42);
            bool selected=i==id;
            bool isPinned=i==pinned;
            bool open=rain.Open(i);
            bool free=rain.Free(i);
            bool hover=row.Contains(Event.current.mousePosition);
            if(selected || hover){
                Card(row,(selected?.92f:.62f)*a,10,
                    isPinned?UiBorderGold:selected?new Color(.69f,.821f,.731f,.573f):UiBorderSoft,
                    selected?new Color(.211f,.362f,.319f,.92f):new Color(.173f,.301f,.262f,.72f));
            }
            Color tint=ForestMesh.C(RainBell.Pigment(i));
            GlowDot(row.x+18,row.y+21,7,WithAlpha(tint,open?a:.35f*a));
            if(!free)GlowDot(row.x+18,row.y+21,4.5f,new Color(.05f,.13f,.18f,a));
            DrawStyledText(new Rect(row.x+32,row.y,20,42),(i+1).ToString(),text,13,UiMuted,.78f*a);
            DrawStyledText(new Rect(row.x+54,row.y,86,42),NameOf(i),textLeft,16,open?UiIvory:UiMuted,(open?1:.62f)*a);
            DrawStyledText(new Rect(row.x+140,row.y,68,42),RainGifts.Short(i),textLeft,13,UiCeladon,(open?.9f:.45f)*a);
            string status=free?"已归还":!open?"封岸":rain.CanDive(i)?"赴深潭":rain.StageReady(i)?"留脚步":"唤风";
            var badge=new Rect(row.xMax-72,row.y+9,64,24);
            Pill(badge,.72f*a,free?new Color(.34f,.27f,.12f,.82f):open?new Color(.172f,.303f,.249f,.812f):new Color(.133f,.202f,.176f,.62f),
                free?new Color(1,.84f,.50f,.55f):UiBorderSoft);
            DrawStyledText(badge,status,text,12,free?UiGold:open?UiCeladon:UiMuted,a);
            if(GUI.Button(row,GUIContent.none,GUIStyle.none))SelectJournalIsland(i);
        }
        Hairline(lx+20,oy+ch-44,lw-40);
        DrawStyledText(new Rect(lx+16,oy+ch-36,lw-32,26),
            deep.Active && deep.GardenChart?"点击左栏选岛    ·    1–6 选择海庭":"点击或按 1–7 选岛   ·   再点取消锁定",text,13,UiMuted,.86f*a);

        // --- Center Column: Interactive Map ---
        IslandMap(a,new ChartRect(mx,oy));

        // --- Right Column: Island Detail & Feng's Letters / Keepsakes ---
        Card(new Rect(rx,oy,rw,ch),.92f*a,16,UiBorderSoft,UiMistDeep);
        float rTabW=(rw-28)*.5f;
        if(TabButton(new Rect(rx+14,oy+10,rTabW,32),ReadingRim?"远屿信册":"岛屿与来信",!journalKeepsakes,a))journalKeepsakes=false;
        if(TabButton(new Rect(rx+14+rTabW,oy+10,rTabW,32),"留在手边的光 (E)",journalKeepsakes,a))journalKeepsakes=true;
        Hairline(rx+16,oy+44,rw-32);

        if(journalKeepsakes){
            DrawKeepsakes(rx,oy,rw,ch,a);
        }else if(ReadingRim){
            MailAlbum(rx,oy,rw,a);
        }else{
            DrawStyledText(new Rect(rx+20,oy+52,rw-40,28),DeepSea.Names[id]+"   ·   "+TideMoment.Titles[id],textLeft,18,UiIvory,a);
            var quoteBox=new Rect(rx+18,oy+84,rw-36,58);
            Card(quoteBox,.62f*a,10,UiBorderSoft,UiMistCard);
            var print=rain.Imprint(id);
            if(print!=null)DrawWindSeal(print,new Vector2(quoteBox.xMax-30,quoteBox.center.y),id);
            DrawStyledText(new Rect(quoteBox.x+12,quoteBox.y+6,quoteBox.width-(print==null?24:67),46),
                "「"+(rain.Free(id)?RainLines.Whole[id]:RainLines.Stuck[id])+"」",prose,15,UiCeladon,a);

            string clue=rain.Free(id)?RainLines.Evidence[id]:"潜入"+NameOf(id)+"的深潭，找到"+TideMoment.Titles[id]+"。";
            bool inSea=deep.Active && id==deep.Isle;
            bool canCycleShore=route.Island==id && !inSea && !rain.StageReady(id);
            if(!rain.Open(id))clue="净化雾杉岛后即可前往。\n"+RainGifts.Power(id);
            else if(rain.Free(id))clue=RainGifts.Power(id)+"\n"+RainGifts.Souvenir(id);
            else if(inSea)clue=rain.Hint(deep.Story,deep.EchoWindow);
            else if(!rain.StageReady(id))clue=RainRoute.Title(id,false)+"    ·    任选一处唤风\n"+WindTrace.Title(id);
            else if(!rain.CanDive(id))clue=WindTrace.Title(id)+"    ·    按 E 留下脚步\n"+WindTrace.Lesson(id);
            else clue+="\n"+RainGifts.Power(id);

            DrawStyledText(new Rect(rx+20,oy+150,rw-(canCycleShore?92:40),56),clue,prose,14,UiMuted,.96f*a);
            if(canCycleShore){
                if(ActionButton(new Rect(rx+rw-68,oy+154,24,24),"↑",false,false,a,13))StepShoreTarget(-1);
                if(ActionButton(new Rect(rx+rw-40,oy+154,24,24),"↓",false,false,a,13))StepShoreTarget(1);
            }

            Hairline(rx+20,oy+210,rw-40);
            bool last=rain.Healed && reread<0;
            int totalPages=rain.Healed?rain.Count+2:rain.Count+1;
            int page=reread<0?(rain.Healed?totalPages-1:rain.Count):reread;
            DrawStyledText(new Rect(rx+20,oy+218,176,26),last?"雨后来信":"风的来信   "+(page+1)+" / "+totalPages,textLeft,15,UiGold,a);
            if(ActionButton(new Rect(rx+rw-78,oy+218,26,24),"‹",false,false,a,16))StepLetterPage(-1);
            if(ActionButton(new Rect(rx+rw-46,oy+218,26,24),"›",false,false,a,16))StepLetterPage(1);

            string letterText=last?(rain.Ending==1?RainLines.Alone[2]:RainLines.Together[2]):RainLines.Thread[Mathf.Clamp(page,0,RainLines.Thread.Length-1)];
            DrawStyledText(new Rect(rx+20,oy+250,rw-40,94),letterText,prose,15,UiIvory,.96f*a);

            // Subtle page indicator dots
            float dotSpan=Mathf.Min(rw-60,(totalPages-1)*14);
            float dotStart=rx+(rw-dotSpan)*.5f;
            for(int pIdx=0;pIdx<totalPages;pIdx++){
                float dx=totalPages<=1?rx+rw*.5f:dotStart+pIdx*(dotSpan/Mathf.Max(1,totalPages-1));
                GlowDot(dx,oy+354,pIdx==page?3.8f:2.4f,WithAlpha(pIdx==page?UiGold:UiMuted,pIdx==page?a:.45f*a));
            }

            Hairline(rx+20,oy+368,rw-40);
            var objBox=new Rect(rx+18,oy+378,rw-36,74);
            Card(objBox,.62f*a,10,new Color(1,.84f,.50f,.32f),UiMistCard);
            DrawStyledText(new Rect(objBox.x+12,objBox.y+6,objBox.width-24,18),"当前所向",textLeft,12,UiGold,a);
            DrawStyledText(new Rect(objBox.x+12,objBox.y+26,objBox.width-24,42),Objective()??"",prose,14,UiCeladon,a);
        }

        // --- Bottom Unified Action Bar (Clickable + Keyboard Synced) ---
        var bar=new Rect(ox,oy+ch+12,totalW,46);
        Pill(bar,.86f*a,UiMistDeep,UiBorderSoft);
        float bx=ox+18;
        if(ActionButton(new Rect(bx,bar.y+7,148,32),compass?"J  光路指引：开":"J  光路指引：关",false,compass,a,14)){
            compass=!compass;
        }
        bx+=158;
        if(OnHealedShore && !ritual.Talking){
            if(ActionButton(new Rect(bx,bar.y+7,148,32),traceReturn?"K  取消雨后回访":"K  开启雨后回访",false,traceReturn,a,14)){
                traceReturn=!traceReturn;if(traceReturn){EndMail();compass=true;pinned=optional=-1;}
            }
            bx+=158;
        }
        if(JournalRoute(out int port)){
            string label=port>=0?"C  随风去"+NameOf(port):HeadingToBell?"C  随风前往雨钟":"C  前往风眠云海";
            float width=port>=0?182:172;
            if(ActionButton(new Rect(bx,bar.y+7,width,32),label,true,false,a,14)){
                journalOpen=false;uiWantCross=true;
            }
            bx+=width+10;
        }
        if(CanReplayTrial){
            if(ActionButton(new Rect(bx,bar.y+7,152,32),"X  重玩"+BreezeTrial.Name(current),false,false,a,14))StartTrial(current,true);
            bx+=162;
        }
        if(CanGuideSide){
            string label=GuidedSide?"L  换一处支线":"L  支线 "+rain.Extras(current)+" / 8";
            if(ActionButton(new Rect(bx,bar.y+7,128,32),label,false,GuidedSide,a,14))GuideSide();
            bx+=138;
        }
        if(ActionButton(new Rect(bx,bar.y+7,118,32),"R  回岛起点",false,false,a,14)){
            journalOpen=false;uiWantReturn=true;
        }
        if(CanReadRain && ActionButton(new Rect(ox+totalW-209,bar.y+7,191,32),
            NameOf(id)+" · 雨后来信",false,false,a,14))OpenIslandLetter(id);
    }
}
