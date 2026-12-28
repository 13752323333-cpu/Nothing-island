using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class IslandGame {
    // Bake the two little brush marks only once. A transparent centre cut
    // makes a hollow, empty petal readable even over a light background.
    Texture2D lotusStamp,dewStamp,emptyStamp;
    static Texture2D BakeInkStamp(bool flower,bool solid){
        const int size=80;
        var art=new Texture2D(size,size,TextureFormat.RGBA32,true){
            hideFlags=HideFlags.HideAndDontSave,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear
        };
        var pixels=new Color32[size*size];
        for(int v=0;v<size;v++)for(int u=0;u<size;u++){
            float x=(2*u+1-size)/(float)size,y=(2*v+1-size)/(float)size;
            float r=Sqrt(x*x+y*y);
            float a;
            if(flower){
                float w=Atan2(x,y)*7;
                float t=Clamp01((r-.16f)/.82f);
                float edge=Pow(Max(0,Sin(t*PI)),.72f)*.41f;
                float angle=Abs(Atan2(Sin(w),Cos(w)))/7;
                a=Clamp01((edge-angle)*32+.3f)*Clamp01((r-.16f)*48);
                a*=1-.58f*Clamp01((.06f-angle)*19)*Clamp01((.81f-t)*5);
                a=Max(a,Clamp01((.13f-r)*36));
            }else{
                float t=Clamp01((y+.9f)/1.86f);
                float edge=.82f*Sqrt(Max(0,1-(2*t-1)*(2*t-1)))*(1-.92f*t);
                float d=Min(edge-Abs(x),Min(.96f-y,y+.9f));
                a=Clamp01(42*d+.4f);
                if(!solid)a*=Clamp01((.18f-d)*26+.5f);
                else a*=1-.75f*Clamp01((.145f-Vector2.Distance(new Vector2(x,y),new Vector2(-.23f,-.38f)))*34);
            }
            pixels[v*size+u]=new Color(1,1,1,a);
        }
        art.SetPixels32(pixels);art.Apply(true,true);return art;
    }
    void InkFlower(float x,float y,float radius,Color color,float alpha){
        if(Event.current.type!=EventType.Repaint)return;
        if(!lotusStamp)lotusStamp=BakeInkStamp(true,true);
        GUI.DrawTexture(new Rect(x-radius,y-radius,radius*2,radius*2),lotusStamp,
            ScaleMode.StretchToFill,true,0,WithAlpha(color,alpha),0,0);
    }
    void InkDrop(float x,float y,float radius,Color color,bool full){
        if(Event.current.type!=EventType.Repaint)return;
        if(!dewStamp)dewStamp=BakeInkStamp(false,true);
        if(!emptyStamp)emptyStamp=BakeInkStamp(false,false);
        GUI.DrawTexture(new Rect(x-radius,y-radius,radius*2,radius*2),full?dewStamp:emptyStamp,
            ScaleMode.StretchToFill,true,0,WithAlpha(color,full?1:.67f),0,0);
    }
    readonly Rect[] inkBars=new Rect[3];
    void DrawInkLayers(float w,float h,Rect header){
        int drawn=0;
        for(int i=0;i<duel.Count;i++){
            var foe=duel.Foes[i];if(foe.Hearts<=0)continue;
            var pt=view.WorldToViewportPoint(foe.Position);
            if(pt.z<=0 || pt.x<.025f || pt.x>.975f || pt.y<.14f || pt.y>.90f)continue;
            float x=Clamp(w*pt.x,85,w-85),y=h*(1-pt.y);
            bool lockCore=i==0 && duel.Protected;
            float dropHeight=duel.Count==1?1.56f:duel.Protected && i==0?1.69f:1.3f;
            float rise=Clamp(dropHeight*h/(pt.z*1.38f)+9,45,165);
            y-=rise;
            if(x>header.x-70 && x<header.xMax+70)y=Max(y,header.yMax+17);
            else y=Max(y,x<355?157:104);
            bool warning=foe.Charging && duel.Lull<=0;
            Color fill=warning?UiCoral:lockCore?UiMuted:duel.Target==i?UiGold:UiCeladon;
            float width=Clamp(foe.MaxHearts*11f,42,114);
            var chip=new Rect(x-width*.5f-17,y-9,width+34,18);
            // Three masks can still share the same opening point. Stack
            // only intersecting meters and let them part with the masks.
            for(int pass=0;pass<drawn;pass++)for(int k=0;k<drawn;k++){
                var last=inkBars[k];
                if(chip.xMax+3>last.x && chip.x<last.xMax+3 && chip.yMax+3>last.y && chip.y<last.yMax+3)
                    chip.y=last.yMax+4;
            }
            inkBars[drawn++]=chip;
            y=chip.center.y;
            Pill(chip,.93f,UiMistDeep,WithAlpha(fill,warning?.9f:.55f));
            InkDrop(chip.x+11,y,6.5f,fill,!lockCore);
            float stride=width/foe.MaxHearts;
            for(int j=0;j<foe.MaxHearts;j++){
                var r=new Rect(chip.x+22+stride*j,y-2.6f,stride-1.5f,5.2f);
                GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,
                    WithAlpha(fill,j<foe.Hearts?1:.18f),0,1.9f);
            }
        }
    }
    void ShowStain(float w,float h){
        var host=wash.Host;
        Vector3 point=host.Point;
        var d=point-p;
        Color accent=ForestMesh.C(InkMood.Hue[wash.Mood]);
        var box=new Rect(w-286,118,260,84);
        bool hover=box.Contains(Event.current.mousePosition);
        Card(box,.91f,12,hover?UiBorderGold:UiBorderSoft,UiMistDeep);
        InkFlower(box.x+26,box.y+25,14,accent,1);
        DewText(box.x+48,box.y+8,208,host.Name+"    ·    "+InkMood.Names[wash.Mood]+"之墨",16,accent);
        Hairline(box.x+18,box.y+43,224);
        float turn=DeltaAngle(yaw,Atan2(d.x,d.z)*Rad2Deg);
        string side=Abs(turn)<26?"前方":Abs(turn)>146?"身后":turn<0?"左边":"右边";
        DewText(box.x+18,box.y+46,235,"X   循墨净化       "+side+"   "+RoundToInt(d.magnitude)+" m",15);
        if(GUI.Button(box,GUIContent.none,GUIStyle.none))inkRequest=true;
        var pt=view.WorldToViewportPoint(point+Vector3.up*(host.Radius*1.54f+.52f));
        float px=pt.x*w,py=(1-pt.y)*h;
        if(pt.z>.2f && px>302 && px<w-302 && py>164 && py<h-144)
            InkDrop(px,py-29+3*Sin(clock*3),11,accent,true);
    }
    void ChargeRow(Rect area){
        var arts=duel.Arts;
        float x=area.x+174,y=area.y+25;
        if(!arts.Active){
            DrawStyledText(new Rect(x,y-15,192,30),"佩戴首饰解锁 F / G",textLeft,15,UiMuted,1);
            return;
        }
        Color color=duel.Ready?UiGold:UiCeladon;
        DrawStyledText(new Rect(x,y-15,88,30),"G   "+arts.Spell,textLeft,16,color,1);
        for(int i=0;i<arts.Petals;i++)
            InkDrop(x+97+19*i,y,duel.Ready?10+.65f*Sin(clock*5):9,color,i<duel.Petals);
    }
    string InkHelp(bool danger){
        if(duel.Retry>0)return "风在护着你，片刻后心光就会恢复";
        if(duel.Peace>0)return "静听墨里的心声    "+RoundToInt(100*duel.Peace)+"%";
        if(duel.ReactionTime>0 && !danger)return duel.Reaction switch{
            InkDuel.Combo.Gale=>"霜风    ·    所有露出的墨影各散去两层",
            InkDuel.Combo.Shatter=>"碎霜    ·    额外散去两层墨，凝出一瓣莲光",
            _=>"三响    ·    连续命中，额外散去一层墨"
        };
        if(duel.FrostReady)return duel.Arts.Grants(InkSigns.Return)?
            "凝霜    ·    左键碎霜，或按 2 回风净化多团墨":"凝霜    ·    左键命中触发碎霜";
        if(duel.Frost>0)return "凝霜已定住墨影和墨刺    ·    按住左键连发";
        if(duel.Lull>0)return "月海潮已定住墨影    ·    按住左键继续施法";
        if(duel.Guard>0)return "护翼正将墨刺化作铃光";
        if(danger && !duel.Arts.Active)return "墨刺将至    ·    侧身避开攻击";
        if(danger)return duel.Rest>0?"墨刺将至    ·    侧身避开，等待护翼恢复":"墨刺将至    ·    侧身避开，或在近身时按 F";
        if(duel.Ready)return "莲光已满    ·    按 G 施放"+duel.Arts.Spell;
        if(duel.Protected)return duel.Wild?"先解开两侧的墨团    ·    按住左键追踪施法":"先净化两侧的墨翼    ·    按住左键追踪施法";
        if(duel.Chapter==0)return "按住左键    ·    铃光只会追着墨走，小兔是安全的";
        if(duel.Wild && !duel.Arts.Active)return "左键连中同一团墨三次，额外净化一层    ·    长按 B 静听";
        if(!duel.Arts.Active)return "按住左键普攻    ·    侧身闪避    ·    长按 B 静听";
        if(duel.Wild && duel.Age<4)return InkMood.Tell[duel.Mood];
        return "左键净墨    ·    1–4 首饰技能    ·    X 转向墨影";
    }
    string InkCountdown(){
        long left=dew.nextInkUtc-DewLedger.InkNow;
        if(left<=0)return "回到野外刷新";
        return $"距刷新 {left/3600:00}:{left/60%60:00}:{left%60:00}";
    }
    // Pasture bodies are streamed. A distant field still has a stable
    // address, even when a visible shore resident is much farther away.
    DewLedger.InkFate NearestClearing(float limit){
        DewLedger.InkFate best=null;
        if(deep.Active || current<0)return null;
        foreach(var mark in dew.inkLives){
            if(mark.Island!=current || !WildPasture.Resident(mark.key))continue;
            float gap=(WildPasture.Center(meadow,mark.key)-p).sqrMagnitude;
            if(gap>=limit)continue;
            best=mark;limit=gap;
        }
        return best;
    }
    string InkDestination(bool faceTrail=false,DewLedger.InkFate clearing=null){
        if(dew.inkLives.Count==0)return "七岛已清净，本轮不会再出现墨影";
        var mark=clearing??NearestClearing(float.MaxValue);
        if(mark!=null){
            var center=WildPasture.Center(meadow,mark.key);
            var aim=center;
            if(faceTrail){
                if(WildPasture.Locate(meadow,mark.key,out var at))aim=at;
                LookAtInk(aim+Vector3.up);
            }
            return "循墨    ·    "+NameOf(mark.Island)+"草地    ·    "+InkMood.Names[mark.mood]+
                "之墨    ·    约 "+RoundToInt(Vector3.Distance(p,aim))+" m";
        }
        mark=dew.inkLives[0];
        foreach(var pending in dew.inkLives)if(pending.Island==current){mark=pending;break;}
        string place=(mark.key>>24) switch{
            InkId.Forest=>WildPasture.Resident(mark.key)?"草地":"林间",InkId.Ocean=>"水下",InkId.Pool=>"池边",_=>"岸边"
        };
        return "循墨    ·    去"+NameOf(mark.Island)+place+"寻找"+InkMood.Names[mark.mood]+"之墨";
    }
    void DrawInkPage(float x,float y){
        var resident=wash.Revealed?wash.Host:wash.Area?.Trail??default;
        int count=dew.purifications;
        int mood=resident.Live && dew.StainOf(resident.Key)==resident.Mood?resident.Mood:-1;
        var arts=new InkArts(dew);
        Color tint=mood>=0?ForestMesh.C(InkMood.Hue[mood]):UiCeladon;
        var page=new Rect(x,y,467,411);
        Card(page,.86f,15,UiBorderSoft,UiMistDeep);
        DewText(x+23,y+15,256,"净 墨 录    /    剩余 "+dew.inkLives.Count+" 只",21,UiGold);
        DewText(x+315,y+16,145,"已净化  "+count+" 次",16,UiCeladon);
        Hairline(x+23,y+61,421);
        for(int i=0;i<7;i++){
            bool done=(dew.inkSet&(1<<i))!=0,near=i==mood;
            float a=x+50+i*61;
            var color=done?UiGold:near?tint:UiMuted;
            if(near)GlowDot(a,y+103,26,WithAlpha(tint,.2f));
            if(done)InkFlower(a,y+103,near?19:14,color,1);
            else InkDrop(a,y+103,near?16:12,color,near);
            DrawStyledText(new Rect(a-29,y+125,58,26),InkMood.Names[i],text,15,color,1);
        }
        if(mood>=0){
            int gap=RoundToInt(Vector3.Distance(p,resident.Point));
            DewText(x+23,y+167,421,resident.Name+"    /    "+InkMood.Names[mood]+"之墨    "+gap+" m",20,tint);
            DewText(x+23,y+201,422,"「"+InkMood.Whisper[mood]+"」",15,UiIvory);
            DewText(x+23,y+231,422,InkMood.Tell[mood],15,UiCeladon);
        }else{
            DewText(x+23,y+167,421,dew.inkLives.Count==0?"本轮已清净":"循着墨丝，去找需要帮助的动物",19,tint);
            DewText(x+23,y+201,422,InkDestination(),15,UiIvory);
            DewText(x+23,y+231,422,"每 3 小时刷新一次，离线也计时。",15,UiCeladon);
        }
        Hairline(x+23,y+274,421);
        string reward=$"每只 {DewLedger.ClearGift} 雨露和药草";
        if(mood>=0){
            var remedy=dew.InkRemedy(mood);
            string plant=remedy.count>0?DewLedger.Herbs[remedy.kind]+" ×"+remedy.count:"药草已满";
            reward=$"本只 {DewLedger.ClearGift} 雨露 · {plant}";
        }
        DewText(x+23,y+286,421,$"{reward}    ·    集齐七绪再得 {DewLedger.CircleGift} 雨露",15,UiGold);
        string next=dew.UntilDoubleHerb==1?"下一只药草双份":$"再净化 {dew.UntilDoubleHerb} 只得双份药草";
        DewText(x+23,y+311,421,next+"    ·    "+InkCountdown(),15,UiCeladon);
        string action=wash.Revealed?"去帮"+wash.Host.Name+"净墨":mood>=0?"循墨    ·    寻找"+resident.Name:"循墨    ·    寻找沾墨的动物";
        if(dew.inkLives.Count>0){
            if(ActionButton(new Rect(x+24,y+340,419,47),action,true))DewAction();
        }else DewText(x+23,y+351,421,"去散散步吧，岛上已经安静下来了。",16,UiIvory);
        x+=496;
        DewText(x,y,500,"精灵的铃光",21,UiGold);
        DewCopy(x,y+42,491,57,"沾墨动物靠近会攻击。X 循墨，按住左键连续普攻。\n向村民兑换首饰。Tab 再按 Q 佩戴，数字 1–4 释放。",16);
        DewText(x,y+105,495,"普攻三连加净一层   ·   凝霜后点左键碎霜，或按 2 扩散",16);
        DewText(x,y+142,495,!arts.Active?"未佩戴首饰    ·    左键普攻，长按 B 静听":"心光 "+arts.Hearts+" 点     ·     命中积攒 "+arts.Petals+" 瓣莲光后按 G",16,UiGold);
        DewCopy(x,y+179,493,48,arts.Gift,16);
        Hairline(x,y+235,494);
        DewText(x,y+250,320,"穿戴中的增益",19);
        if(ActionButton(new Rect(x+331,y+246,162,37),"雨露工坊",fontSize:16))SwitchDew(4);
        for(int i=0;i<4;i++){
            int id=dew.worn[i];
            string line=id<0?DewLedger.Slots[i]+"    /    未穿戴":DewLedger.Clothes[id]+"    /    "+
                (i+1)+" 键  "+InkSigns.Names[InkArts.Sign(id)];
            DewText(x,y+291+31*i,492,line,15,id>=0?UiCeladon:UiMuted);
        }
    }
}
