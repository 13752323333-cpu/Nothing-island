using UnityEngine;

// All dimensions are in IslandGame's 1280 x 720 reference space.
public sealed partial class IslandGame {
    void GlowDot(float x,float y,float r,Color color){
        GUI.DrawTexture(new Rect(x-r,y-r,2*r,2*r),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,r);
    }
    void Hairline(float x,float y,float length){
        GUI.DrawTexture(new Rect(x,y,length,1),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,
            new Color(.62f,.91f,.92f,.24f),0,0);
    }
    void Verse(Rect area,string words,int size,bool inward=false){
        bool wrap=text.wordWrap;
        text.wordWrap=true;
        Label(area,words,size,1,inward);
        text.wordWrap=wrap;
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
            float reply=RainFinale.Beat(i)+1.07f;
            Line(reply,reply+(i==6?1.4f:.88f),RainFinale.Reply(i));
        }
        Line(18.76f,21.61f,"峰，你也把手伸出来。是雨。");
        if(t<3.38f || ritual.Skip>0)
            Label(new Rect(w-242,6,224,30),"长按空格跳过",15,ritual.Skip>0?1:.76f);
        if(ritual.Skip>0)Hairline(w-202,37,142*ritual.Skip);
    }
    void DrawRitual(float w,float h){
        if(ritual.Performing){DrawSkyfall(w,h);return;}
        var r=new Rect(w*.5f-381,h-211,762,180);
        Box(r,.91f);
        Label(new Rect(r.x,r.y+10,r.width,30),ritual.Speaker,18,.97f,true);
        Verse(new Rect(r.x+30,r.y+37,r.width-60,82),ritual.Words,21,ritual.Speaker=="我");
        Hairline(r.x+64,r.y+123,r.width-128);
        Label(new Rect(r.x,r.y+130,r.width,39),ritual.Prompt,17,.9f);
    }
    void DrawKeepsakes(float x,float y){
        Label(new Rect(x,y+10,341,36),"留在手边的光",20,1,true);
        int shown=0;
        for(int i=0;i<5;i++){
            string note=RainLines.Keepsake(rain,i);
            if(note==null)continue;
            float top=y+52+shown*73;
            Hairline(x+20,top,301);
            GlowDot(x+22,top+36,4,ForestMesh.C(RainBell.Pigment(i==0?0:i==1?2:i==2?3:i==3?5:6)));
            Verse(new Rect(x+36,top+2,285,68),note,15);
            shown++;
        }
        if(shown==0)Verse(new Rect(x+23,y+145,295,110),"纸上只有一对湿漉漉的爪印。\n风替你把这一页留了下来。",17);
        Label(new Rect(x,y+416,341,34),"松开 E 回到手记",15,.84f);
    }
    void DrawJournal(float w,float h){
        Box(new Rect(0,0,w,h),.37f);
        IslandMap(w,h);
        float l=w*.5f-615,r=w*.5f+274,y=(h-462)*.5f-12;
        Box(new Rect(l,y,341,462),.92f);Box(new Rect(r,y,341,462),.92f);
        Label(new Rect(l,y+12,341,39),RainLines.Title,21);
        Label(new Rect(l,y+50,341,26),"听完的话     "+rain.Count+"  /  7",16,.95f,true);
        int id=pinned>=0?pinned:rain.Clear || foundTime>0?Mathf.Max(0,lastSea):Selected();
        for(int i=0;i<7;i++){
            float top=y+85+i*45;
            Color tint=ForestMesh.C(RainBell.Pigment(i));
            if(i==id)Box(new Rect(l+9,top+1,323,42),.94f);
            GlowDot(l+32,top+21,8,tint);
            if(!rain.Free(i))GlowDot(l+32,top+21,6,new Color(.07f,.15f,.22f));
            Label(new Rect(l+48,top,25,43),(i+1).ToString(),15,.72f);
            Label(new Rect(l+77,top,87,43),NameOf(i),17);
            Label(new Rect(l+165,top,80,43),DeepSea.Themes[i],16,.92f,true);
            Label(new Rect(l+243,top,76,43),rain.Free(i)?"已归还":rain.Open(i)?rain.Helped(i)+" / 9":"未开放",15,rain.Free(i)?1:.58f);
        }
        Hairline(l+25,y+409,291);
        Label(new Rect(l,y+415,341,38),"1 至 7 选已开岛屿    ·    再按取消",15,.78f);
        if(Input.GetKey(KeyCode.E)){DrawKeepsakes(r,y);return;}
        Label(new Rect(r,y+15,341,34),DeepSea.Names[id]+"   ·   "+TideMoment.Titles[id],20);
        Verse(new Rect(r+18,y+54,305,70),"「"+(rain.Free(id)?RainLines.Whole[id]:RainLines.Stuck[id])+"」",17,true);
        string clue=rain.Free(id)?RainLines.Evidence[id]:"潜入"+NameOf(id)+"的深潭，找到"+TideMoment.Titles[id]+"。";
        if(!rain.CanDive(id)){
            if(current==id && landTarget>=0)
                clue="↑ ↓  选择岸上的相遇    ·    "+ShoreVoice.Name(landTarget)+"\n"+
                    (landTarget==ShoreVisit.Heart(id)?"这里藏着一段很深的记忆。":"靠近它，听听峰怎么说。");
            else clue="岸上  "+rain.Helped(id)+" / 9    ·    生灵、草木与旧物";
        }else if(id==0 && !rain.Free(id) && rain.FirstLight>0)clue=RainLines.First(rain.FirstLight);
        Verse(new Rect(r+22,y+120,297,66),clue,16);
        Hairline(r+25,y+199,291);
        bool last=rain.Healed && reread<0;
        int page=reread<0?rain.Count:reread;
        Label(new Rect(r,y+209,341,30),last?"雨后    ←  回看":"←    峰的来信   "+(page+1)+" / "+(rain.Count+1)+"    →",17,.93f,true);
        Verse(new Rect(r+22,y+241,297,96),last?(rain.Ending==1?RainLines.Alone[2]:RainLines.Together[2]):
            RainLines.Thread[page],16);
        Hairline(r+25,y+351,291);
        Verse(new Rect(r+18,y+364,305,79),Objective(),17,true);
        Label(new Rect(w*.5f-380,y+483,760,41),
            (OnHealedShore?"按住 E 看回忆   ·   K 回访   ·   ":"按住 E 看回忆   ·   J 切换指引   ·   ")+(WindPort()>=0?"C 随风去"+NameOf(WindPort()):rain.Clear?"C 上云":"逐岛净化后上云")+"     ·     R 回岛",16);
    }
    void DrawRain(float w,float h){
        if(foundTime>0 && lastSea>=0){
            Box(new Rect(w/2-263,166,526,127),.85f);
            Label(new Rect(w/2-257,170,514,33),DeepSea.Themes[lastSea]+"   ·   "+rain.Count+" / 7",17,1,true);
            Verse(new Rect(w/2-253,199,506,42),RainLines.Whole[lastSea],17);
            Hairline(w/2-201,243,402);
            Verse(new Rect(w/2-253,245,506,42),deep.Active?RainLines.Evidence[lastSea]:
                "峰    "+RainLines.Thread[rain.Count],15,true);
        }
        if(!rain.Healed && (rainAge>12 || deep.Active)){
            Box(new Rect(30,131,226,38),.67f);
            Label(new Rect(30,131,226,38),"Tab  风的手记      "+rain.Count+" / 7",15,.94f);
        }
        bool guide=compass || ritual.Raising || (rain.Clear && aloft && !rain.Healed);
        if(!guide && traceTime<=0)return;
        if((!rain.Healed || HomePending || traceReturn) && !ritual.Raising && !Surfacing){
            Box(new Rect(30,174,302,61),.79f);
            Verse(new Rect(42,175,278,58),Objective(),16,true);
        }
        if(!guide || ride.Active || visitShore.Active || Surfacing || !Destination(out var q,out string name))return;
        var v=q-p;
        float range=v.magnitude;
        if(range<(ritual.Raising?1.1f:5.2f))return;
        if(PauseWay)return;
        int turn=Mathf.RoundToInt(Mathf.DeltaAngle(yaw,Mathf.Atan2(v.x,v.z)*Mathf.Rad2Deg));
        string heading=Mathf.Abs(turn)<10?"前方":(turn<0?"左转 ":"右转 ")+Mathf.Abs(turn)+"°";
        string shift=Mathf.Abs(v.y)<4?"":(v.y>0?"   上升 ":"   下降 ")+Mathf.RoundToInt(Mathf.Abs(v.y))+"m";
        Box(new Rect(w/2-208,28,416,51),.77f);
        Label(new Rect(w/2-206,28,412,51),name+"    "+Mathf.RoundToInt(range)+"m    "+heading+shift,16);
        var point=view.WorldToViewportPoint(q);
        if(point.z>0 && point.x>.08f && point.x<.92f && point.y>.24f && point.y<.81f){
            float x=point.x*w,y=(1-point.y)*h;
            GlowDot(x,y,10+Mathf.Sin(Time.unscaledTime*2),new Color(1,.88f,.42f,.35f));
            GlowDot(x,y,4,new Color(1,.88f,.46f));
        }
    }
}
