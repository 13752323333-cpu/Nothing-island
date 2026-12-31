using System;
using UnityEngine;

// Shared visual language, animated widgets, settings persistence and the Esc menu.
// All dimensions are authored in IslandGame's 1280 x 720 reference space.
public sealed partial class IslandGame {
    // Pine ink, unbleached silk and muted brass. Small labels stay in the UI face.
    static readonly Color UiMistDeep=new Color(.089f,.148f,.142f,1);
    static readonly Color UiMistCard=new Color(.146f,.212f,.194f,1);
    static readonly Color UiBorderSoft=new Color(.817f,.784f,.58f,.354f);
    static readonly Color UiBorderGold=new Color(.901f,.746f,.471f,.74f);
    static readonly Color UiBorderAlert=new Color(.935f,.531f,.423f,.82f);
    static readonly Color UiIvory=new Color(.951f,.895f,.771f,1);
    static readonly Color UiCeladon=new Color(.801f,.877f,.778f,1);
    static readonly Color UiMuted=new Color(.745f,.803f,.727f,1);
    static readonly Color UiGold=new Color(.936f,.772f,.484f,1);
    static readonly Color UiCoral=new Color(.946f,.534f,.409f,1);
    static readonly Color UiJade=new Color(.55f,.825f,.671f,1);

    // Cached styles (created lazily in Styles()).
    GUIStyle textLeft,prose,proseCenter,keycapStyle,smallLabel;
    readonly GUIContent measureContent=new GUIContent();

    // Smooth UI transition state (unscaled time so pauses stay fluid).
    bool journalKeepsakes;
    bool CanOpenJournal=>trial==null && transfer<0 && !ritual.Performing;
    int menuTab; // 0: 旅途, 1: 设置, 2: 双人同行
    float menuAnim,journalAnim,toastStart=-10,objectiveTimer,foundAnim;
    string lastObjective="";
    bool uiClickE,uiClickF,uiWantCross,uiWantReturn;
    int uiSliderId;

    // Persisted player preferences.
    float masterVolume=1,ambientVolume=1,mouseSensitivity=1;
    bool invertY;
    int aaLevel=4;
    IslandOptics.Effects picture=IslandOptics.Effects.All;
    bool picturePage;
    // Session-only counter. Use real frame time even when the skill wheel
    // slows the simulation. No allocations per frame while it is hidden.
    bool showRate;
    int rateFrames;
    float rateSeconds;
    string frameRateText;
    void StepFrameRate(float seconds){
        if(!showRate || seconds<=0)return;
        rateFrames++;rateSeconds+=seconds;
        if(rateSeconds<.5f)return;
        frameRateText=$"{rateFrames/rateSeconds:F0} FPS   ·   {1000*rateSeconds/rateFrames:F1} ms";
        rateFrames=0;rateSeconds=0;
    }
    void DrawFrameRate(float w,float h){
        if(!showRate || frameRateText==null || hidden && !menu || takingPhoto)return;
        var badge=new Rect(w-178,h-32,168,26);
        Pill(badge,.86f,UiMistDeep,UiBorderSoft);
        DrawStyledText(badge,frameRateText,text,14,UiIvory,1);
    }

    void LoadPreferences(){
        quiet=PlayerPrefs.GetInt("isle.quiet",0)!=0;
        masterVolume=Mathf.Clamp01(PlayerPrefs.GetFloat("isle.vol.master",1));
        ambientVolume=Mathf.Clamp01(PlayerPrefs.GetFloat("isle.vol.ambient",1));
        musicVolume=Mathf.Clamp01(PlayerPrefs.GetFloat("isle.vol.music",ambientVolume));
        mouseSensitivity=Mathf.Clamp(PlayerPrefs.GetFloat("isle.sens",1),.4f,2.2f);
        invertY=PlayerPrefs.GetInt("isle.inverty",0)!=0;
        picture=(IslandOptics.Effects)PlayerPrefs.GetInt("isle.optics",(int)IslandOptics.Effects.All)&IslandOptics.Effects.All;
        if(mirrors!=null)mirrors.Features=picture;
        aaLevel=PlayerPrefs.GetInt("isle.aa",4);
        if(aaLevel!=0 && aaLevel!=2 && aaLevel!=4)aaLevel=4;
        ApplyAudioSettings();
        QualitySettings.antiAliasing=aaLevel;
    }
    void SavePreferences(){
        PlayerPrefs.SetInt("isle.quiet",quiet?1:0);
        PlayerPrefs.SetFloat("isle.vol.master",masterVolume);
        PlayerPrefs.SetFloat("isle.vol.ambient",ambientVolume);
        PlayerPrefs.SetFloat("isle.vol.music",musicVolume);
        PlayerPrefs.SetFloat("isle.sens",mouseSensitivity);
        PlayerPrefs.SetInt("isle.inverty",invertY?1:0);
        PlayerPrefs.SetInt("isle.aa",aaLevel);
        PlayerPrefs.SetInt("isle.optics",(int)picture);
        PlayerPrefs.Save();
    }
    void ApplyAudioSettings(){
        AudioListener.volume=quiet?0:masterVolume;
        if(bell)bell.volume=ambientVolume;
        deep.EffectsVolume=ambientVolume;
    }
    void PlayUiTone(float volume=.14f,float pitch=1.18f){
        if(!bell || !chime || quiet)return;
        float prev=bell.pitch;
        bell.pitch=pitch;
        bell.PlayOneShot(chime,volume);
        bell.pitch=prev;
    }
    void StepUI(float udt){
        menuAnim=Mathf.MoveTowards(menuAnim,menu?1:0,udt*6.5f);
        if(menuTab!=1 || menuAnim<=.002f)picturePage=false;
        journalAnim=Mathf.MoveTowards(journalAnim,journalOpen && !menu?1:0,udt*7.5f);
        foundAnim=Mathf.MoveTowards(foundAnim,foundTime>0 && lastSea>=0?1:0,udt*4.5f);
        string obj=rain!=null?Objective()??"":"";
        if(obj!=lastObjective){
            lastObjective=obj;
            if(obj.Length>0)objectiveTimer=7.5f;
        }
        if(objectiveTimer>0 && !menu && !journalOpen)objectiveTimer=Mathf.Max(0,objectiveTimer-udt);
    }
    void Styles(){
        Font font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Microsoft YaHei","SimHei","PingFang SC","Noto Sans CJK SC","Arial"},36);
        text=new GUIStyle(GUI.skin.label){font=font,alignment=TextAnchor.MiddleCenter,richText=false};
        textLeft=new GUIStyle(text){alignment=TextAnchor.MiddleLeft};
        var title=Font.CreateDynamicFontFromOSFont(new[]{"KaiTi","STKaiti","Kaiti SC","SimSun","Songti SC","Microsoft YaHei"},36);
        brushLeft=new GUIStyle(textLeft){font=title?title:font};
        brushCenter=new GUIStyle(text){font=title?title:font};
        prose=new GUIStyle(text){alignment=TextAnchor.UpperLeft,wordWrap=true};
        proseCenter=new GUIStyle(text){alignment=TextAnchor.MiddleCenter,wordWrap=true};
        keycapStyle=new GUIStyle(text){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
        smallLabel=new GUIStyle(text){alignment=TextAnchor.MiddleLeft,fontSize=14};
        field=new GUIStyle(GUI.skin.textField){font=font,fontSize=16,alignment=TextAnchor.MiddleCenter};
        panel=new Texture2D(49,49,TextureFormat.RGBA32,false);
        for(int x=0;x<49;x++)for(int y=0;y<49;y++)
            panel.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(24.5f-Vector2.Distance(new Vector2(x,y),new Vector2(24,24)))));
        panel.Apply();
        var fieldBg=new GUIStyleState{background=panel,textColor=UiIvory};
        field.normal=field.focused=field.hover=fieldBg;
        field.border=new RectOffset(22,22,22,22);field.padding=new RectOffset(10,10,6,6);
    }
    static Color WithAlpha(Color c,float a)=>new Color(c.r,c.g,c.b,c.a*Mathf.Clamp01(a));
    void Card(Rect r,float opacity=.78f,float radius=14f,Color? border=null,Color? fill=null){
        if(opacity<=.002f)return;
        bool page=r.width>=288 && r.height>=196;
        float rad=Mathf.Min(page?8:radius,Mathf.Min(r.width,r.height)*.5f);
        // Subtle drop halo keeps translucent cards legible over bright clouds and snow.
        GUI.DrawTexture(new Rect(r.x-1,r.y+2,r.width+2,r.height+2),Texture2D.whiteTexture,
            ScaleMode.StretchToFill,true,0,new Color(.046f,.039f,.024f,.29f*opacity),0,rad+1);
        Color bg=fill??UiMistDeep;
        bg.a*=opacity;
        GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,bg,0,rad);
        // Subtle top luminous rim.
        if(r.height>=28 && r.width>=40){
            GUI.DrawTexture(new Rect(r.x+rad,r.y+1,Mathf.Max(0,r.width-rad*2),1),Texture2D.whiteTexture,
                ScaleMode.StretchToFill,true,0,new Color(.901f,.803f,.619f,.1f*opacity),0,0);
        }
        if(page)CornerScroll(r,opacity);
        Color rim=border??UiBorderSoft;
        if(rim.a>.001f){
            rim.a*=Mathf.Clamp01(opacity*1.25f);
            GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,rim,1.2f,rad);
        }
    }
    void Pill(Rect r,float opacity=.72f,Color? fill=null,Color? border=null){
        Card(r,opacity,r.height*.5f,border??UiBorderSoft,fill??UiMistCard);
    }
    void Label(Rect r,string s,int size=17,float alpha=1,bool inward=false){
        DrawStyledText(r,s,text,size,inward?UiCeladon:UiIvory,alpha);
    }
    void LabelColored(Rect r,string s,int size,Color color,float alpha=1,GUIStyle style=null){
        DrawStyledText(r,s,style??text,size,color,alpha);
    }
    void DrawStyledText(Rect r,string s,GUIStyle style,int size,Color color,float alpha){
        if(alpha<=.002f || string.IsNullOrEmpty(s))return;
        if(size>=19 && (style==textLeft || style==text))style=style==textLeft?brushLeft:brushCenter;
        style.fontSize=size;
        style.normal.textColor=new Color(.056f,.052f,.042f,.53f*alpha);
        GUI.Label(new Rect(r.x,r.y+1.2f,r.width,r.height),s,style);
        style.normal.textColor=WithAlpha(color,alpha);
        GUI.Label(r,s,style);
    }
    float MeasureWidth(string s,GUIStyle style,int size){
        if(string.IsNullOrEmpty(s))return 0;
        if(size>=19 && (style==textLeft || style==text))style=style==textLeft?brushLeft:brushCenter;
        style.fontSize=size;
        measureContent.text=s;
        return style.CalcSize(measureContent).x;
    }
    float Keycap(float x,float y,string key,string label,float alpha=1,bool accent=false,float height=26){
        if(alpha<=.002f)return 0;
        float kw=Mathf.Max(26,MeasureWidth(key,keycapStyle,13)+16);
        var cap=new Rect(x,y,kw,height);
        Color capBg=accent?new Color(.613f,.369f,.153f,.92f*alpha):new Color(.196f,.32f,.286f,.875f*alpha);
        Color capRim=accent?WithAlpha(UiGold,.95f*alpha):new Color(.747f,.863f,.75f,.463f*alpha);
        GUI.DrawTexture(cap,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,capBg,0,7);
        GUI.DrawTexture(cap,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,capRim,1.1f,7);
        DrawStyledText(cap,key,keycapStyle,13,accent?UiIvory:UiCeladon,alpha);
        float consumed=kw;
        if(!string.IsNullOrEmpty(label)){
            float lw=MeasureWidth(label,textLeft,14)+6;
            DrawStyledText(new Rect(x+kw+7,y-1,lw,height+2),label,textLeft,14,accent?UiIvory:UiMuted,alpha);
            consumed+=7+lw;
        }
        return consumed;
    }
    float MeasureKeycap(string key,string label){
        float kw=Mathf.Max(26,MeasureWidth(key,keycapStyle,13)+16);
        if(string.IsNullOrEmpty(label))return kw;
        return kw+7+MeasureWidth(label,textLeft,14)+6;
    }
    bool ActionButton(Rect r,string s,bool primary=false,bool active=false,float alpha=1,int fontSize=16,bool available=true){
        bool hover=available && r.Contains(Event.current.mousePosition);
        if(!available)alpha*=.45f;
        Color bg=primary?(hover?new Color(.687f,.397f,.195f,.971f):new Color(.554f,.338f,.163f,.937f)):
            active?(hover?new Color(.254f,.461f,.401f,.94f):new Color(.183f,.362f,.322f,.944f)):
            (hover?new Color(.247f,.382f,.326f,.92f):new Color(.168f,.263f,.235f,.864f));
        Color rim=primary||hover?UiBorderGold:active?new Color(.679f,.834f,.649f,.62f):UiBorderSoft;
        Card(r,alpha,Mathf.Min(12,r.height*.5f),rim,bg);
        DrawStyledText(r,s,text,fontSize,primary||hover||active?UiIvory:UiMuted,alpha);
        bool hit=available && GUI.Button(r,GUIContent.none,GUIStyle.none);
        if(hit)PlayUiTone(.13f,primary?1.24f:1.12f);
        return hit;
    }
    bool TabButton(Rect r,string label,bool selected,float alpha=1){
        bool hover=r.Contains(Event.current.mousePosition);
        if(selected || hover){
            Color bg=selected?new Color(.216f,.367f,.32f,.72f*alpha):new Color(.179f,.286f,.254f,.45f*alpha);
            GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,bg,0,9);
        }
        DrawStyledText(r,label,text,16,selected?UiIvory:hover?UiCeladon:UiMuted,alpha);
        if(selected){
            GUI.DrawTexture(new Rect(r.x+16,r.yMax-2.5f,r.width-32,2.5f),Texture2D.whiteTexture,
                ScaleMode.StretchToFill,true,0,WithAlpha(UiGold,alpha),0,1.2f);
        }
        bool hit=GUI.Button(r,GUIContent.none,GUIStyle.none);
        if(hit && !selected)PlayUiTone(.11f,1.22f);
        return hit;
    }
    void ProgressBar(Rect r,float value,Color fill,float alpha=1){
        value=Mathf.Clamp01(value);
        float rad=r.height*.5f;
        GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,new Color(.04f,.12f,.16f,.72f*alpha),0,rad);
        GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,WithAlpha(UiBorderSoft,alpha),1,rad);
        if(value>.002f){
            float fillW=Mathf.Max(r.height,r.width*value);
            GUI.DrawTexture(new Rect(r.x,r.y,Mathf.Min(r.width,fillW),r.height),Texture2D.whiteTexture,
                ScaleMode.StretchToFill,true,0,WithAlpha(fill,alpha),0,rad);
        }
    }
    bool SliderRow(int id,Rect r,string title,float value,float min,float max,string readout,float alpha,out float next){
        next=value;
        DrawStyledText(new Rect(r.x,r.y,146,r.height),title,textLeft,16,UiIvory,alpha);
        DrawStyledText(new Rect(r.xMax-64,r.y,64,r.height),readout,text,15,UiCeladon,alpha);
        var track=new Rect(r.x+152,r.y+r.height*.5f-3,r.width-224,6);
        var hitArea=new Rect(track.x-8,r.y+2,track.width+16,r.height-4);
        float t=Mathf.InverseLerp(min,max,value);
        ProgressBar(track,t,UiGold,alpha);
        float knobX=track.x+track.width*t;
        bool hover=hitArea.Contains(Event.current.mousePosition);
        GlowDot(knobX,track.y+3,hover||uiSliderId==id?8:6.5f,WithAlpha(UiIvory,alpha));
        GlowDot(knobX,track.y+3,4,WithAlpha(UiGold,alpha));
        var ev=Event.current;
        bool changed=false;
        if(ev.type==EventType.MouseDown && ev.button==0 && hitArea.Contains(ev.mousePosition)){
            uiSliderId=id;
            float u=Mathf.Clamp01((ev.mousePosition.x-track.x)/Mathf.Max(1,track.width));
            next=Mathf.Lerp(min,max,u);changed=true;ev.Use();
        }else if(ev.type==EventType.MouseDrag && uiSliderId==id){
            float u=Mathf.Clamp01((ev.mousePosition.x-track.x)/Mathf.Max(1,track.width));
            next=Mathf.Lerp(min,max,u);changed=true;ev.Use();
        }else if(ev.type==EventType.MouseUp && uiSliderId==id){
            uiSliderId=0;ev.Use();
        }
        return changed;
    }
    void DiamondDot(float cx,float cy,float r,Color color,bool filled,float alpha=1){
        if(alpha<=.002f)return;
        Matrix4x4 prev=GUI.matrix;
        GUIUtility.RotateAroundPivot(45,new Vector2(cx,cy));
        var rect=new Rect(cx-r,cy-r,r*2,r*2);
        if(filled){
            GUI.DrawTexture(new Rect(cx-r-2,cy-r-2,(r+2)*2,(r+2)*2),Texture2D.whiteTexture,
                ScaleMode.StretchToFill,true,0,WithAlpha(color,.25f*alpha),0,2);
            GUI.DrawTexture(rect,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,WithAlpha(color,alpha),0,1.5f);
        }else{
            GUI.DrawTexture(rect,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,new Color(.04f,.10f,.14f,.55f*alpha),0,1.5f);
            GUI.DrawTexture(rect,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,WithAlpha(color,.58f*alpha),1.4f,1.5f);
        }
        GUI.matrix=prev;
    }
    int TotalShoreEncounters(){
        int sum=0;
        if(rain!=null)for(int i=0;i<7;i++)sum+=rain.Helped(i);
        return sum;
    }
    void DrawHudTopLeft(float w,float h){
        string region=deep.Active?DeepSea.Names[deep.Isle]:AtBellStage?"落泉岛":aloft?(haven>=0?CloudHavens.Names[haven]:"风眠云海"):current<0?"云海":NameOf(current);
        string theme=AtBellStage?"雨钟":aloft?(haven>=0?CloudHavens.Themes[haven]:"自由"):deep.Active?DeepSea.Themes[deep.Isle]:current>=0?IslandWoods.Themes[current]:"无垠";
        int garden=aloft && !ride.Active?SkyIslands.Nearby(p):-1;
        if(garden>=0){region=SkyIslands.Name(garden);theme="花庭";}
        int rim=current<0 && !aloft && !deep.Active?RimSurface.Near(meadow.chart,p,.63f):-1;
        if(rim>=0){region=RimSurface.Names[rim];theme=RimLetters.Crafts[rim%6];}
        // Use the existing badge while the player is choosing an altitude.
        // No recurring warning or extra overlay over a witness's face.
        bool low=ShoreHover && motor.Wings && !rest;
        bool free=!motor.Gliding && !grounded && !swimming && !deep.Active && !ride.Active && FlightRules.Free(rain);
        float floor=low?GroundForFlight(p):(free || aloft)?meadow.pools.AirFloor(p):-100;
        bool flying=(low || free && !aloft) && floor>-90;
        float height=IslandPools.AirHeight(p.y,floor);
        bool atLimit=low && flying && height>FlightRules.Height(rain)-.075f;
        if(flying)theme=atLimit?"限高 "+FlightRules.Height(rain)+" 米":"离地 "+height.ToString("0.0")+" 米";
        string stat=rim>=0?"远屿来信 "+rimMail.Total+" / "+RimSurface.Count:
            deep.Active?"水深 "+Mathf.RoundToInt(DeepSea.Depth(p))+" m":
            aloft?(floor>-90?"离地 "+Mathf.RoundToInt(height)+" 米":"云海"):
            !rain.FullRain?"雨声 "+rain.Count+"/7"+(rain.LocalGoal(current)?rain.Notes(current)<3?"  ·  风铃 "+rain.Notes(current)+"/3":rain.CanDive(current)?"  ·  深潭已开":rain.StageReady(current)?"  ·  守护者":"  ·  穿林逐风":""):
            "光种 "+Count()+" / 18";

        // Single unified Wind Crest card instead of four stacked blocks.
        float nameW=MeasureWidth(region,textLeft,22);
        float themeW=flying?96:MeasureWidth(theme,text,13)+18;
        float statW=MeasureWidth(stat,smallLabel,14);
        float cardW=Mathf.Clamp(Mathf.Max(nameW+themeW+46,statW+98),248,332);
        var card=new Rect(26,22+VitalOffset,cardW,66);
        Card(card,.72f,15,UiBorderSoft);
        DrawStyledText(new Rect(card.x+16,card.y+7,nameW+8,30),region,textLeft,22,UiIvory,1);
        var badge=new Rect(card.x+24+nameW,card.y+11,themeW,22);
        Pill(badge,.78f,new Color(.205f,.339f,.301f,.781f),new Color(.807f,.886f,.748f,.42f));
        DrawStyledText(badge,theme,text,13,atLimit?UiGold:UiCeladon,1);
        Hairline(card.x+16,card.y+41,card.width-32);
        if(flying && low){
            float progress=Mathf.Clamp01(height/FlightRules.Height(rain));
            var level=new Rect(card.x+16,card.y+40,(card.width-32)*progress,2);
            GUI.DrawTexture(level,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,
                WithAlpha(atLimit?UiGold:UiCeladon,.86f),0,1);
        }
        DrawStyledText(new Rect(card.x+16,card.y+43,card.width-96,20),stat,smallLabel,14,UiMuted,.95f);
        // Open the map from the HUD.
        var tabHint=new Rect(card.xMax-80,card.y+43,68,20);
        bool tabHover=tabHint.Contains(Event.current.mousePosition);
        DrawStyledText(tabHint,"Tab  地图",text,13,tabHover?UiGold:UiCeladon,.9f);
        if(!menu && CanOpenJournal && GUI.Button(tabHint,GUIContent.none,GUIStyle.none)){
            journalOpen=true;PlayUiTone(.12f,1.2f);
        }

        // Collapsible objective strip: shown when compass is active or right after an update.
        bool showObj=(compass || objectiveTimer>0 || traceTime>0 || (aloft && HeadingToBell)) &&
            (!rain.FullRain || HomePending || traceReturn || WildWalk || MailRun || deep.Charting) && !ritual.Raising && !Surfacing;
        if(showObj){
            string obj=Objective();
            if(!string.IsNullOrEmpty(obj)){
                float alpha=(compass || traceTime>0)?1:Mathf.Clamp01(objectiveTimer*1.2f);
                float objW=Mathf.Clamp(MeasureWidth(obj,prose,15)+38,248,332);
                var objRect=new Rect(26,95+VitalOffset,objW,46);
                Card(objRect,.70f*alpha,12,new Color(1,.84f,.50f,.38f));
                GlowDot(objRect.x+14,objRect.y+23,3.5f,WithAlpha(UiGold,alpha));
                DrawStyledText(new Rect(objRect.x+24,objRect.y+5,objRect.width-34,36),obj,prose,14,UiCeladon,alpha);
            }
        }
    }
    void DrawHudTopRight(float w){
        string label=room.Status;
        float lw=MeasureWidth(label,textLeft,14);
        float pillW=Mathf.Max(164,lw+94);
        var pill=new Rect(w-pillW-26,22,pillW,38);
        bool hover=pill.Contains(Event.current.mousePosition);
        Pill(pill,.70f,hover?new Color(.196f,.303f,.269f,.85f):UiMistDeep,hover?UiBorderGold:UiBorderSoft);
        Color dot=room.Paired?UiJade:room.Online?UiGold:new Color(.695f,.803f,.682f,.8f);
        GlowDot(pill.x+18,pill.y+19,4,dot);
        DrawStyledText(new Rect(pill.x+30,pill.y,lw+8,38),label,textLeft,14,UiIvory,.94f);
        Keycap(pill.xMax-56,pill.y+6,"Esc","",.92f,hover,25);
        if(GUI.Button(pill,GUIContent.none,GUIStyle.none))ToggleMenu();
        if(!WantsCursorFree && !MouseLookCaptured){
            const string tip="左键进入专注   ·   Alt 显示光标";
            float tw=MeasureWidth(tip,smallLabel,13)+26;
            var tipRect=new Rect(w-tw-26,StudyNearby()<0?108:153,tw,26);
            Pill(tipRect,.82f,UiMistDeep,UiBorderGold);
            DrawStyledText(tipRect,tip,text,13,UiGold,.94f);
        }
    }
    void DrawTopBanners(float w,float h){
        float nextY=22;
        bool guide=compass || ritual.Raising || (aloft && HeadingToBell);
        if(guide && !ride.Active && LocalTrail && !Surfacing && !PauseWay &&
            Destination(out var q,out string name)){
            bool routed=footpath.For(q);
            var swim=deep.Guidance;
            bool diving=swim!=null && swim.Ready;
            var v=(diving?swim.Aim:routed?footpath.Aim:q)-p;
            float range=diving?swim.Distance:routed?footpath.Distance:swim!=null?0:v.magnitude;
            if(range>=(ritual.Raising?1.1f:ApproachDoor?1.7f:5.2f)){
                int turn=Mathf.RoundToInt(Mathf.DeltaAngle(yaw,Mathf.Atan2(v.x,v.z)*Mathf.Rad2Deg));
                string arrow=Mathf.Abs(turn)<10?"↑ 前方":(turn<0?"← 左转 ":"→ 右转 ")+Mathf.Abs(turn)+"°";
                string shift=routed || Mathf.Abs(v.y)<4?"":(v.y>0?"  ↑ ":"  ↓ ")+Mathf.RoundToInt(Mathf.Abs(v.y))+"m";
                string info=name+"   ·   "+Mathf.RoundToInt(range)+"m   ·   "+arrow+shift;
                float bw=Mathf.Clamp(MeasureWidth(info,text,15)+44,240,480);
                var bar=new Rect((w-bw)*.5f,nextY,bw,38);
                Pill(bar,.74f,UiMistDeep,new Color(1,.84f,.50f,.42f));
                DrawStyledText(bar,info,text,15,UiIvory,.96f);
                nextY=bar.yMax+10;

                // World-space beacon dot.
                var point=view.WorldToViewportPoint(diving?swim.Sample(p,Mathf.Min(range,7.6f))+Vector3.up:
                    routed?footpath.Sample(p+Vector3.up,Mathf.Min(range,7.6f)):q);
                if(point.z>0 && point.x>.08f && point.x<.92f && point.y>.22f && point.y<.82f){
                    float bx=point.x*w,by=(1-point.y)*h;
                    GlowDot(bx,by,10+1.5f*Mathf.Sin(Time.unscaledTime*2.4f),new Color(1,.88f,.42f,.30f));
                    GlowDot(bx,by,4,new Color(1,.88f,.46f,.95f));
                }
            }
        }
        // Single top notification slot: Sea-healed banner takes priority over Toast.
        if(foundAnim>.01f && lastSea>=0){
            float a=Mathf.SmoothStep(0,1,foundAnim);
            float bw=548,bh=174;
            var card=new Rect((w-bw)*.5f,nextY+(1-a)*-8,bw,bh);
            Card(card,.86f*a,16,UiBorderGold,UiMistDeep);
            DrawStyledText(new Rect(card.x+20,card.y+8,bw-40,28),
                DeepSea.Names[lastSea]+"   ·   "+DeepSea.Themes[lastSea]+"   ("+rain.Count+" / 7)",text,16,UiGold,a);
            DrawStyledText(new Rect(card.x+26,card.y+36,bw-52,36),RainLines.Whole[lastSea],proseCenter,17,UiIvory,a);
            Hairline(card.x+72,card.y+78,bw-144);
            DrawStyledText(new Rect(card.x+26,card.y+82,bw-52,36),
                deep.Active?RainLines.Evidence[lastSea]:"风："+RainLines.Thread[rain.Count],proseCenter,15,UiCeladon,a);
            DrawStyledText(new Rect(card.x+14,card.y+117,bw-28,25),RainGifts.Power(lastSea),text,16,UiGold,a);
            DrawStyledText(new Rect(card.x+14,card.y+143,bw-28,24),
                tideReceipt+"    ·    "+(deep.Active?"R 浮上水面":"Tab 自选海岛"),text,14,UiIvory,a);
            return;
        }
        float toastAlpha=ToastAlpha();
        if(toastAlpha>.01f && !string.IsNullOrEmpty(toast)){
            float tw=Mathf.Clamp(MeasureWidth(toast,text,16)+56,220,Mathf.Min(680,w-120));
            float th=tw>=Mathf.Min(680,w-120)?58:40;
            var pill=new Rect((w-tw)*.5f,nextY+(1-toastAlpha)*-6,tw,th);
            Pill(pill,.80f*toastAlpha,UiMistCard,new Color(1,.84f,.50f,.45f));
            GlowDot(pill.x+18,pill.y+th*.5f,3.5f,WithAlpha(UiGold,toastAlpha));
            DrawStyledText(new Rect(pill.x+28,pill.y,tw-42,th),toast,proseCenter,16,UiIvory,toastAlpha);
        }
    }
    float ToastAlpha(){
        if(string.IsNullOrEmpty(toast) || Time.time>=toastEnd)return 0;
        float fadeIn=Mathf.Clamp01((Time.time-toastStart)/.18f);
        float fadeOut=Mathf.Clamp01((toastEnd-Time.time)/.35f);
        return Mathf.SmoothStep(0,1,Mathf.Min(fadeIn,fadeOut));
    }
    void DrawBottomBar(float w,float h,string prompt){
        if(!string.IsNullOrEmpty(prompt)){
            // Split leading keycap if formatted as "<Key>   <Label>".
            int split=prompt.IndexOf("  ",StringComparison.Ordinal);
            float pad=22;
            if(split>0 && split<=6){
                string k=prompt.Substring(0,split).Trim();
                string lbl=prompt.Substring(split).Trim();
                float contentW=MeasureKeycap(k,lbl);
                float bw=Mathf.Clamp(contentW+pad*2,200,720);
                var bar=new Rect((w-bw)*.5f,h-66,bw,44);
                Pill(bar,.82f,UiMistCard,UiBorderGold);
                Keycap(bar.x+(bw-contentW)*.5f,bar.y+9,k,lbl,1,true,26);
                return;
            }
            float pw=Mathf.Clamp(MeasureWidth(prompt,text,17)+48,220,740);
            var pbar=new Rect((w-pw)*.5f,h-66,pw,44);
            Pill(pbar,.82f,UiMistCard,UiBorderGold);
            DrawStyledText(pbar,prompt,text,17,UiIvory,1);
            return;
        }
        if(ShoreHover && !rest && motor.Wings && RiseKey &&
            p.y>=GroundForFlight(p)+FlightRules.Height(rain)-.075f){
            DrawKeyStrip(w,h,HeightKeys);
            return;
        }
        if(Seeking && !rest && !swimming)return;
        if(clock>=40 && !aloft && !rest && !swimming && !deep.Active)return;
        var keys=rest?RestKeys:ride.Active?(ride.Seated?RideKeys:MountKeys):
            haven>=0 || aloft && grounded && SkyIslands.Nearby(p)>=0?HavenKeys:
            AtBellStage?(HomePending?HomeKeys:BellKeys):aloft?FlightKeys:
            deep.Active?(deep.Story.InReach?ReturnKeys:DiveKeys):swimming?SwimKeys():
            !grounded?LowAirKeys:FlightRules.Free(rain)?FreeKeys:GlideKeys;
        DrawKeyStrip(w,h,keys);
    }
    static readonly (string key,string label)[]
        RestKeys={("Home","起身"),("E","摇铃")},
        RideKeys={("WASD","驾驭"),("空格/Shift","升降"),("Q","加速"),("E","回应"),("K","行记"),("G","离鞍")},
        MountKeys={("G","取消"),("R","回岛")},
        HavenKeys={("WASD","步行"),("按住 Q","跑步"),("E","共鸣"),("Home","坐下"),("空格","起飞"),("G","骑乘"),("K","行记")},
        HomeKeys={("R","回雾杉岛寻旧门"),("Tab","地图")},
        BellKeys={("WASD","移动"),("E","靠近红绳"),("空格","提绳"),("R","回岛")},
        FlightKeys={("Q","乘风"),("空格/Shift","升降"),("G","骑乘"),("K","行记"),("R","回岛")},
        ReturnKeys={("Shift/空格","潜浮"),("Tab","海图"),("R","回潭口")},
        DiveKeys={("Shift/空格","潜浮"),("E","共鸣"),("Tab","海图"),("R","回潭口")},
        SpringKeys={("长按 Shift","下潜"),("空格","上浮")},
        SealedKeys={("提示","净化后可下潜"),("空格","上浮")},
        RiseKeys={("空格","上浮"),("E","摇铃")},
        LiftKeys={("空格","飞起"),("E","摇铃")},
        HeightKeys={("松开升空键","悬停"),("Shift","下降")},
        LowAirKeys={("WASD","飞行"),("按住 Q","加速"),("空格","上升"),("Shift","下降"),("E","互动")},
        FreeKeys={("WASD","步行"),("按住 Q","跑步"),("空格","起飞"),("Shift","下降"),("E","回应"),("Tab","地图")},
        GlideKeys={("WASD","步行"),("按住 Q","跑步"),("空格","起飞"),("Shift","下降"),("E","互动"),("J","光路")},
        CombatKeys={("左键","普攻"),("按住右键","选招"),("按住 F","格挡"),("V","闪避"),("X","转向"),("长按 B","静听"),("R","离开")};
    (string key,string label)[] SwimKeys(){
        var pool=meadow.pools.At(p);
        if(pool!=null && !pool.shallow)return rain.CanDive(pool.isle)?SpringKeys:SealedKeys;
        return FlightRules.Free(rain)?LiftKeys:RiseKeys;
    }
    void DrawKeyStrip(float w,float h,(string key,string label)[] keys,bool combat=false,bool danger=false){
        const float gap=16;
        float width=0;
        for(int i=0;i<keys.Length;i++){
            width+=MeasureKeycap(keys[i].key,keys[i].label);
            if(i+1<keys.Length)width+=gap;
        }
        float size=combat?width+38:Mathf.Min(w-40,width+36);
        var strip=new Rect((combat?w-width-38:w-size)*.5f,h-(combat?64:60),size,combat?40:38);
        Pill(strip,combat?.82f:.62f,UiMistDeep,danger?UiBorderAlert:UiBorderSoft);
        float x=strip.x+(combat?19:(size-width)*.5f);
        for(int i=0;i<keys.Length;i++)
            x+=Keycap(x,strip.y+(combat?7:6),keys[i].key,keys[i].label,combat?1:.92f,danger && keys[i].key=="F")+gap;
    }
    void DrawMenu(float w,float h){
        if(menuAnim<=.002f)return;
        float a=Mathf.SmoothStep(0,1,menuAnim);
        GUI.DrawTexture(new Rect(0,0,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,
            new Color(.063f,.079f,.066f,.52f*a),0,0);
        float mw=656,mh=528;
        float mx=(w-mw)*.5f,my=(h-mh)*.5f+(1-a)*14;
        var panelRect=new Rect(mx,my,mw,mh);
        Card(panelRect,.94f*a,18,UiBorderGold,UiMistDeep);

        // Header
        DrawStyledText(new Rect(mx,my+18,mw,42),"空  灵  岛",text,30,UiIvory,a);
        if(ActionButton(new Rect(mx+36,my+24,148,34),self.Male?"换成铃兰":"换成花楸",false,false,a,15)){
            self.SetAppearance(!self.Male);
            TravelerEntrance.Remember(self.Male);
        }
        if(cinema && CanWatchOpening && ActionButton(new Rect(mx+mw-184,my+24,148,34),
            "重看序章   F9",false,false,a,15))cinema.Begin();
        string sub=(deep.Active?DeepSea.Names[deep.Isle]:aloft?"风眠云海":current>=0?NameOf(current):"云海")+
            "   ·   "+room.Status;
        DrawStyledText(new Rect(mx,my+58,mw,24),sub,text,14,UiCeladon,.9f*a);

        // 3 Navigation Tabs
        float tabY=my+92,tabW=(mw-72)/3f;
        if(TabButton(new Rect(mx+36,tabY,tabW,36),"旅 途",menuTab==0,a))menuTab=0;
        if(TabButton(new Rect(mx+36+tabW,tabY,tabW,36),"设 置",menuTab==1,a))menuTab=1;
        if(TabButton(new Rect(mx+36+tabW*2,tabY,tabW,36),"双人同行 · 键位",menuTab==2,a))menuTab=2;
        Hairline(mx+36,tabY+38,mw-72);

        float bodyY=tabY+50;
        if(menuTab==0)DrawMenuJourney(mx+36,bodyY,mw-72,a);
        else if(menuTab==1)DrawMenuSettings(mx+36,bodyY,mw-72,a);
        else DrawMenuCoop(mx+36,bodyY,mw-72,a);

        // Bottom primary resume bar
        Hairline(mx+36,my+mh-74,mw-72);
        if(ActionButton(new Rect(mx+36,my+mh-60,mw-72,44),"继 续 漫 游",true,false,a,17))menu=false;
    }
    void DrawMenuJourney(float x,float y,float w,float a){
        // 3 Progress Stat Cards
        float cw=(w-24)/3f;
        void StatCard(int idx,string title,string value,Color tint){
            var r=new Rect(x+idx*(cw+12),y,cw,74);
            Card(r,.72f*a,12,UiBorderSoft,UiMistCard);
            DrawStyledText(new Rect(r.x,r.y+10,r.width,22),title,text,14,UiMuted,a);
            DrawStyledText(new Rect(r.x,r.y+34,r.width,30),value,text,22,tint,a);
        }
        StatCard(0,"听完的话",rain.Count+" / 7",UiGold);
        StatCard(1,"岸上相遇",TotalShoreEncounters()+" / 63",UiCeladon);
        StatCard(2,"收集光种",Count()+" / 18",UiIvory);

        // Current objective card
        var objCard=new Rect(x,y+90,w,92);
        Card(objCard,.66f*a,12,new Color(1,.84f,.50f,.32f),UiMistCard);
        DrawStyledText(new Rect(objCard.x+18,objCard.y+10,objCard.width-36,24),"当前所向",textLeft,14,UiGold,a);
        DrawStyledText(new Rect(objCard.x+18,objCard.y+38,objCard.width-36,46),Objective()??"顺风而行，随处可栖。",prose,16,UiIvory,a);

        // Quick action row
        float bw=(w-14)*.5f;
        if(ActionButton(new Rect(x,y+198,bw,44),"风的手记 · 地图 (Tab)",false,true,a,available:CanOpenJournal)){
            menu=false;journalOpen=true;
        }
        if(ActionButton(new Rect(x+bw+14,y+198,bw,44),"回到雾杉岛",false,false,a)){
            Return(0);menu=false;
        }
        if(ActionButton(new Rect(x,y+252,bw,40),quiet?"已静音 · 点击开启":"声音已开 · 点击静音",false,!quiet,a,15)){
            quiet=!quiet;ApplyAudioSettings();SavePreferences();
        }
        if(ActionButton(new Rect(x+bw+14,y+252,bw,40),narrator.Setting,false,false,a,15)){
            narrator.Cycle();
        }
#if !UNITY_EDITOR
        if(ActionButton(new Rect(x+w-132,y+298,132,30),"退出空灵岛",false,false,a*.85f,14)){
            Application.Quit();
        }
#endif
    }
    void DrawPictureSettings(float x,float y,float w,float a){
        var before=picture;
        void Row(int index,IslandOptics.Effects flag,string title,string note){
            float top=y+index*46;
            DrawStyledText(new Rect(x,top,w*.21f,36),title,textLeft,16,UiIvory,a);
            DrawStyledText(new Rect(x+w*.213f,top,w*.59f,36),note,textLeft,14,UiCeladon,a);
            bool on=(picture&flag)!=0;
            bool available=IslandOptics.Available(flag);
            if(ActionButton(new Rect(x+w-96,top,96,35),!available?"当前不可用":on?"开启":"关闭",
                false,on && available,a,15,available))picture^=flag;
            if(index!=4)Hairline(x,top+40,w);
        }
        Row(0,IslandOptics.Effects.Sun,"林间体积光","枝叶和屋檐在薄雾里投下光影");
        Row(1,IslandOptics.Effects.Surfaces,"材质细节","近看金属磨痕、皮纹、石面和木纹");
        Row(2,IslandOptics.Effects.Ponds,"水面倒影","额外渲染近处水面，关闭可减轻负担");
        Row(3,IslandOptics.Effects.Air,"空气透视","远处的山林逐渐融入蓝灰色薄雾");
        Row(4,IslandOptics.Effects.Portrait,"人像景深","对话或近距离看向正脸时对焦双眼");
        float col=(w-36)/4;
        if(ActionButton(new Rect(x,y+250,col,38),"返回设置",false,false,a,15))picturePage=false;
        if(ActionButton(new Rect(x+2*(col+12),y+250,col,38),"全部关闭",false,picture==0,a,15))picture=0;
        if(ActionButton(new Rect(x+col+12,y+250,col,38),showRate?"隐藏帧率":"显示帧率",false,showRate,a,15)){
            showRate=!showRate;
            rateFrames=0;rateSeconds=0;frameRateText=null;
        }
        if(ActionButton(new Rect(x+w-col,y+250,col,38),"全部开启",false,picture==IslandOptics.Effects.All,a,15))
            picture=IslandOptics.Effects.All;
        if(before!=picture){
            if(mirrors!=null)mirrors.Features=picture;
            SavePreferences();
        }
    }
    void DrawMenuSettings(float x,float y,float w,float a){
        if(picturePage){DrawPictureSettings(x,y,w,a);return;}
        bool dirty=false;
        if(SliderRow(101,new Rect(x,y,w,30),"主音量",quiet?0:masterVolume,0,1,quiet?"静音":Mathf.RoundToInt(masterVolume*100)+"%",a,out float nextMaster)){
            masterVolume=nextMaster;quiet=masterVolume<.005f;ApplyAudioSettings();dirty=true;
        }
        if(SliderRow(102,new Rect(x,y+32,w,30),"环境与动作声",ambientVolume,0,1,Mathf.RoundToInt(ambientVolume*100)+"%",a,out float nextAmb)){
            ambientVolume=nextAmb;ApplyAudioSettings();dirty=true;
        }
        if(SliderRow(104,new Rect(x,y+64,w,30),"岛屿配乐",musicVolume,0,1,Mathf.RoundToInt(musicVolume*100)+"%",a,out float nextMusic)){
            musicVolume=nextMusic;dirty=true;
        }
        if(SliderRow(103,new Rect(x,y+96,w,30),"镜头灵敏度",mouseSensitivity,.4f,2.2f,mouseSensitivity.ToString("0.0")+"x",a,out float nextSens)){
            mouseSensitivity=nextSens;dirty=true;
        }
        Hairline(x,y+132,w);

        float bw=(w-14)*.5f;
        if(ActionButton(new Rect(x,y+146,bw,40),"旁白："+narrator.Setting,false,false,a,15)){
            narrator.Cycle();
        }
        if(ActionButton(new Rect(x+bw+14,y+146,bw,40),"垂直视角反转："+(invertY?"开":"关"),false,invertY,a,15)){
            invertY=!invertY;dirty=true;
        }
        bool full=Screen.fullScreen;
        if(ActionButton(new Rect(x,y+198,bw,40),"显示模式："+(full?"全屏":"窗口"),false,full,a,15)){
            if(full){
                Screen.fullScreenMode=FullScreenMode.Windowed;
                Screen.SetResolution(1440,810,false);
            }else{
                var res=Screen.currentResolution;
                Screen.SetResolution(res.width,res.height,FullScreenMode.FullScreenWindow);
            }
        }
        string aaText=aaLevel==0?"关":aaLevel+"× MSAA";
        if(ActionButton(new Rect(x+bw+14,y+198,bw,40),"抗锯齿："+aaText,false,aaLevel>0,a,15)){
            aaLevel=aaLevel==4?2:aaLevel==2?0:4;
            QualitySettings.antiAliasing=aaLevel;dirty=true;
        }
        float col=(w-24)/3;
        if(ActionButton(new Rect(x,y+250,col,38),"画面效果",false,true,a,15))picturePage=true;
        if(ActionButton(new Rect(x+col+12,y+250,col,38),"光路指引："+(compass?"开启":"关闭"),false,compass,a,15)){
            compass=!compass;
        }
        if(ActionButton(new Rect(x+w-col,y+250,col,38),"恢复默认设置",false,false,a,15)){
            picture=IslandOptics.Effects.All;showRate=false;
            if(mirrors!=null)mirrors.Features=picture;
            quiet=false;masterVolume=1;ambientVolume=musicVolume=1;mouseSensitivity=1;invertY=false;aaLevel=4;
            ApplyAudioSettings();QualitySettings.antiAliasing=aaLevel;dirty=true;
        }
        if(dirty)SavePreferences();
    }
    void DrawMenuCoop(float x,float y,float w,float a){
        var coopCard=new Rect(x,y,w,128);
        Card(coopCard,.68f*a,12,UiBorderSoft,UiMistCard);
        DrawStyledText(new Rect(x+16,y+8,w-32,24),"局域网双人同行   ·   共享光种与旅途",textLeft,15,UiCeladon,a);
        if(!room.Online){
            if(ActionButton(new Rect(x+16,y+38,w-32,36),"创建双人房间",false,true,a,15))
                room.Open(null,Time.realtimeSinceStartupAsDouble);
            var ipRect=new Rect(x+16,y+82,w-212,34);
            GUI.backgroundColor=new Color(.08f,.22f,.28f,.95f);
            address=GUI.TextField(ipRect,address,15,field);
            GUI.backgroundColor=Color.white;
            if(ActionButton(new Rect(x+w-188,y+82,172,34),"加入房主 IP",false,false,a,15))
                room.Open(address,Time.realtimeSinceStartupAsDouble);
        }else{
            string info=room.Host?"本机地址："+(string.IsNullOrEmpty(localAddress)?"127.0.0.1":localAddress):"房主地址："+address;
            DrawStyledText(new Rect(x+16,y+38,w-142,36),info,textLeft,15,UiIvory,a);
            if(room.Host && ActionButton(new Rect(x+w-118,y+40,102,32),"复制地址",false,true,a,14)){
                string firstIp=string.IsNullOrEmpty(localAddress)?"127.0.0.1":localAddress.Trim().Split(' ')[0];
                GUIUtility.systemCopyBuffer=firstIp;
                Say("已复制本机地址   ·   "+firstIp);
            }
            if(ActionButton(new Rect(x+16,y+82,w-32,34),"离开房间，回到单机",false,false,a,15))
                room.Dispose();
        }

        // Compact 2-column control sheet
        float ky=y+142;
        DrawStyledText(new Rect(x,ky,w,22),"操作速查",textLeft,14,UiGold,a);
        var leftKeys=duel.Active?new[]{
            ("左键","普攻 · 精准格挡后全反击"),("右键","按住选招 · 松开施展"),
            ("F","按住格挡 · 不耗体力"),("V","闪避 · "+duel.Arts.EvadeCost+" 体力")
        }:new[]{
            ("WASD / Q","步行 / 按住跑步"),
            ("空格 / Shift",AtBellStage?"升台 / 降台":FlightRules.Free(rain)?"上升 / 下降与下潜":"升降，松开悬停"),
            ("E / Home","互动摇铃 / 静坐"),
            ("B","轻按背包 / 长按轮盘")
        };
        var rightKeys=duel.Active?new[]{
            ("X","面向墨影"),("长按 B",duel.Wild?"静听八秒":"静听四秒"),
            ("R",duel.Wild?"原地收手":"回岛"),("Esc","继续净化")
        }:new[]{
            ("鼠标 / 方向键","环视 · 按住 Alt 显示光标"),
            ("Tab / M / J","地图 / 雨后篇 / 光路指引"),
            ("Q / G",FlightRules.Rider(rain)?"乘风 / 呼唤云鳐":"低飞加速 / 面向光路"),
            ("C / R / F8",deep.Active?"随风 / 回潭口 / 留影":"随风 / 回岛 / 留影")
        };
        for(int i=0;i<leftKeys.Length;i++){
            float rowY=ky+28+i*32;
            Keycap(x,rowY,leftKeys[i].Item1,leftKeys[i].Item2,a,false,24);
            Keycap(x+w*.52f,rowY,rightKeys[i].Item1,rightKeys[i].Item2,a,false,24);
        }
    }
}
