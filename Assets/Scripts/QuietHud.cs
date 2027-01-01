using UnityEngine;
using static UnityEngine.Mathf;

// The world view has one destination, one context action and transient feedback.
// Alt exposes the original interactive controls without changing any bindings.
public sealed partial class IslandGame {
    const string GuideMapKey="Tab";
    bool HudDetails=>TravelKey(KeyCode.LeftAlt) || TravelKey(KeyCode.RightAlt);
    float fieldHudBottom;
    string FieldRegion(){
        if(deep.Active)return DeepSea.Names[deep.Isle];
        if(AtBellStage)return "落泉岛";
        if(aloft){
            int garden=ride.Active?-1:SkyIslands.Nearby(p);
            if(garden>=0)return SkyIslands.Name(garden);
            return haven>=0?CloudHavens.Names[haven]:"风眠云海";
        }
        if(current>=0)return NameOf(current);
        int rim=RimSurface.Near(meadow.chart,p,.63f);
        return rim>=0?RimSurface.Names[rim]:"云海";
    }

    // A dot in the centre means the destination has been reached. For a winding
    // path, point to the next turn but report the total remaining path length.
    void FieldNeedle(Vector2 c,bool steer,float degrees){
        if(Event.current.type!=EventType.Repaint)return;
        var old=GUI.matrix;
        try{
            GUI.matrix=old*Matrix4x4.TRS(c,Quaternion.Euler(0,0,steer?degrees:0),Vector3.one);
            void Disc(float radius,Color color,float line=0){
                GUI.DrawTexture(new Rect(-radius,-radius,2*radius,2*radius),Texture2D.whiteTexture,
                    ScaleMode.StretchToFill,true,0,color,line,radius);
            }
            Disc(18,WithAlpha(UiMistDeep,.72f));
            Disc(18,WithAlpha(UiGold,.56f),1);
            if(!steer){
                DiamondDot(0,0,7,UiGold,false);
                DiamondDot(0,0,3,UiIvory,true);
                return;
            }
            Disc(14,WithAlpha(UiCeladon,.20f),1);
            var pole=GUI.matrix;
            for(int side=-1;side<=1;side+=2){
                GUI.matrix=pole*Matrix4x4.TRS(new Vector3(0,-9,0),Quaternion.Euler(0,0,side*25),Vector3.one);
                GUI.DrawTexture(new Rect(-1.8f,-1.5f,3.6f,18.2f),Texture2D.whiteTexture,
                    ScaleMode.StretchToFill,true,0,side<0?UiGold:UiIvory,0,1.6f);
            }
            GUI.matrix=pole;
            DiamondDot(0,6,1.7f,UiJade,true);
        }finally{GUI.matrix=old;}
    }

    string TravelGoal(string target,out int notes){
        notes=-1;
        if(InStorm)return "穿过风暴  "+Min(stormStep+1,3)+"/3";
        if(FindingResident || MailRun || WildWalk || GuidedSide || deep.Charting || traceReturn && OnHealedShore)
            return target;
        if(ritual.Raising)return ritual.Holding?"提起红绳":"踏上升降台";
        if(ride.Active)return null;
        if(!deep.Active && !aloft && pinned>=0 && pinned!=current && rain.Open(pinned))return "前往"+NameOf(pinned);
        if(HomePending)return "回雾杉岛敲门";
        if(deep.Active && rain.Free(deep.Isle))return null;
        if(!deep.Active && WantsFinale)return narrator.LetterComplete?"前往雨钟":"去雾杉岛读信";
        int island=deep.Active?deep.Isle:current;
        if(rain.LocalGoal(island) && !aloft){
            int next=route.Island==island && deep.Active==route.Sea?route.Target(rain,chosenNote):-1;
            if(next>=0){
                notes=rain.Notes(island,deep.Active);
                return RainRoute.Goal(route.Task(next),deep.Active);
            }
            if(deep.Active)return "斩断墨链";
            if(rain.CanDive(island))return "前往深潭";
            if(!rain.StageReady(island))return "去风车旁穿环";
            return "净化守护者";
        }
        if(!aloft && rain.Wander && !rain.FullRain && !rain.LocalGoal(current))
            return HudDetails || !Learned(ReadMap) && !Learned(MuteLessons)?GuideMapKey+"  选一座岛":null;
        return target;
    }

    float DrawFieldGuide(float w,float h,float top){
        bool details=HudDetails;
        bool guide=(compass || ritual.Raising || aloft && HeadingToBell) && !Surfacing && !PauseWay &&
            !ride.Active && !(CanForage && (tracking>=0 || MarkedHere && Seeking)) && houseGuide==null;
        Vector3 q=default;
        string destination=null;
        bool path=guide && LocalTrail && Destination(out q,out destination);
        int notes=-1;
        string goal=guide?TravelGoal(destination,out notes):null;
        if(!details && string.IsNullOrEmpty(goal))return top;
        if(goal==null)goal="已净化  "+rain.Count+" / 7";
        bool routed=path && footpath.For(q);
        var swim=deep.Guidance;
        bool diving=path && swim!=null && swim.Ready;
        var v=(diving?swim.Aim:routed?footpath.Aim:q)-p;
        float range=!path?0:diving?swim.Distance:routed?footpath.Distance:swim!=null?0:v.magnitude;
        bool steer=range>(ritual.Raising?1.1f:2.3f);
        float turn=DeltaAngle(yaw,Atan2(v.x,v.z)*Rad2Deg);
        string rangeText=steer?(!routed && Abs(v.y)>4?(v.y>0?"↑ ":"↓ "):"")+RoundToInt(range)+" 米":"";
        string region=FieldRegion();
        if(deep.Active)region+="   "+RoundToInt(DeepSea.Depth(p))+" 米深";
        float info=Mathf.Max(MeasureWidth(region,textLeft,13)+(notes>=0?55:0),
            MeasureWidth(goal,textLeft,17)+MeasureWidth(rangeText,text,14)+20);
        float width=Clamp(info+72,228,346);
        if(notes>=0 && !steer && path && ResonancePrompt(out _,out bool interact) && interact){
            goal=RainRoute.Title(route.Island,deep.Active);
            width=Max(width,MeasureWidth(goal,textLeft,17)+84);
        }
        var rect=new Rect(24,top,width,62);
        Card(rect,.81f,12,WithAlpha(UiGold,.41f),UiMistDeep);
        FieldNeedle(new Vector2(rect.x+29,rect.center.y),steer,turn);
        DrawStyledText(new Rect(rect.x+58,top+5,width-72,21),region,textLeft,13,UiCeladon,1);
        if(FirstWalk && !details)
            DrawStyledText(new Rect(rect.xMax-112,top+4,104,23),"Esc  新手教程",text,12,UiGold,1);
        else if(notes>=0)for(int j=0;j<3;j++)
            DiamondDot(rect.xMax-46+14*j,top+16,3.5f,j<notes?UiGold:UiMuted,j<notes,j<notes?1:.66f);
        float span=MeasureWidth(rangeText,text,14)+6;
        DrawStyledText(new Rect(rect.x+58,top+25,width-74-span,30),goal,textLeft,17,UiIvory,1);
        if(steer){
            DrawStyledText(new Rect(rect.xMax-12-span,top+26,span,28),rangeText,text,14,UiGold,1);
            if(range>5.2f && Event.current.type==EventType.Repaint){
                var point=view.WorldToViewportPoint(diving?swim.Sample(p,Min(range,7.6f))+Vector3.up:
                    routed?footpath.Sample(p+Vector3.up,Min(range,7.6f)):q);
                if(point.z>0 && point.x>.08f && point.x<.92f && point.y>.22f && point.y<.82f){
                    float bx=point.x*w,by=(1-point.y)*h;
                    GlowDot(bx,by,11+1.5f*Sin(Time.unscaledTime*2.4f),WithAlpha(UiGold,.34f));
                    DiamondDot(bx,by,5,UiGold,false);
                    DiamondDot(bx,by,2,UiIvory,true);
                }
            }
        }
        if(details && CanOpenJournal && GUI.Button(rect,GUIContent.none,GUIStyle.none))
            ShowJournal(BookPage.Map);
        return rect.yMax+9;
    }

    float DrawFieldVitals(float y){
        if(!DewReady)return y;
        if(HudDetails){DrawVitals();return y+VitalOffset;}
        bool combat=duel.Active;
        int maximum=vitals.MaxLife(duel,dew),life=vitals.Life(duel,dew);
        // The combat banner already includes hearts.
        bool hurt=!combat && life<maximum;
        bool stamina=combat || vitals.energy<99.5f,magic=combat || vitals.mana<99.5f;
        int rows=(hurt?1:0)+(stamina?1:0)+(magic?1:0);
        if(rows==0)return y;
        var slab=new Rect(24,y,218,10+22*rows);
        Card(slab,.78f,10,UiBorderSoft,UiMistDeep);
        float at=y+5;
        void Line(string name,float value,float total,Color c){
            DrawStyledText(new Rect(36,at,38,21),name,textLeft,13,c,1);
            ProgressBar(new Rect(74,at+7,115,6),value/total,c);
            string amount=CeilToInt(value).ToString();
            DrawStyledText(new Rect(191,at,46,21),amount,text,13,c,1);
            at+=22;
        }
        if(hurt)Line("生命",life,maximum,UiCoral);
        if(stamina)Line("体力",vitals.energy,100,UiJade);
        if(magic)Line("法力",vitals.mana,100,new Color(.53f,.83f,1));
        return slab.yMax+8;
    }

    void DrawFieldHud(float w,float h){
        bool details=HudDetails;
        fieldHudBottom=22;
        if(details || duel.Active)fieldHudBottom=DrawFieldVitals(fieldHudBottom);
        if(duel.Active)return;
        if(foundAnim>.01f){DrawTopBanners(w,h);return;}
        fieldHudBottom=DrawFieldGuide(w,h,fieldHudBottom);
        if(!details)fieldHudBottom=DrawFieldVitals(fieldHudBottom);
        if(details || room.Online)DrawHudTopRight(w);
        DrawVillageLife(w);
        if(details){
            DrawParcelBadge(w);
            StudyBadge(w);
        }
        if(CanForage && (sailing || details || !(LocalPrompt || visitShore.Site>=0 ||
            offer!=null && CanVisit || ResonancePrompt(out _,out bool useKey) && useKey))){
            DewHud(w,h);
            DrawSeaHarvest();
        }
        DrawTopBanners(w,h);
    }

    // Keyboard actions never depend on an IMGUI Layout event. The player
    // deliberately skips Layout, and cameras can repaint twice in one frame.
    string fieldAction;
    float fieldActionStart;
    void DrawFieldAction(float w,float h,string hint){
        if(Event.current.type!=EventType.Repaint)return;
        if(string.IsNullOrEmpty(hint)){fieldAction=null;return;}
        if(hint!=fieldAction){fieldAction=hint;fieldActionStart=Time.unscaledTime;}
        float a=SmoothStep(.89f,1,Clamp01((Time.unscaledTime-fieldActionStart)/.14f));
        int split=hint.IndexOf("  ",System.StringComparison.Ordinal);
        string key=null;
        if(split>0 && split<=9){
            key=hint.Substring(0,split).Trim();
            hint=hint.Substring(split).Trim();
        }
        float lead=key==null?0:MeasureKeycap(key,"")+12;
        float width=Clamp(Ceil(MeasureWidth(hint,text,17))+lead+40,126,w-190);
        var box=new Rect((w-width)*.5f,h-72+(1-a)*11,width,44);
        Pill(box,.90f*a,UiMistDeep,WithAlpha(UiGold,.65f));
        if(key!=null)Keycap(box.x+16,box.y+8,key,"",a,true,28);
        DrawStyledText(new Rect(box.x+16+lead,box.y,width-lead-32,44),hint,text,17,UiIvory,a);
    }

    string FieldHint(){
        if(rest)return "Home   起身";
        if(ride.Active)return ride.Seated?null:"G   取消骑乘";
        if(ShoreHover && motor.Wings && RiseKey && p.y>=GroundForFlight(p)+FlightRules.Height(rain)-.075f)
            return "已到 "+FlightRules.Height(rain)+" 米，松开空格悬停";
        if(deep.Active){
            if(deep.Story.InReach || deep.Story.Released)return null;
            if(rain.Free(deep.Isle) && !deep.Charting)return "R   回到水面";
        }else if(swimming && !aloft){
            var pool=meadow.pools.At(p);
            if(pool!=null && !pool.shallow)
                return rain.CanDive(pool.isle)?"按住 Shift   潜入深潭":"净化守护者后可下潜";
            return "空格   上浮";
        }
        if(StudyNearby()>=0 && !HudDetails)return "按住 T   仔细看";
        return LessonHint();
    }
}
