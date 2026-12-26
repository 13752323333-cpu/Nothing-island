using UnityEngine;

// Hold E for consecutive light strikes, time F to return a thorn.
// B is a full, deliberately quiet resolution of the same encounter.
public sealed partial class IslandGame {
    readonly InkDuel duel=new InkDuel();
    InkMasks shadows;
    void BeginClash(int chapter,Vector3 origin){
        if(shadows==null)shadows=new InkMasks();
        visitShore.Reset();rest=hidden=false;
        duel.Begin(chapter,origin,p,view.transform.forward);
        narrator.Listen(duel.Warning);
        velocity=Vector3.zero;travelSpeed=up=0;
        self.Cue(SpiritGestures.Gesture.Listen);
    }
    bool PlayClash(float dt){
        if(journalOpen)return true;
        if(Input.GetKeyDown(KeyCode.R)){Return(home);return true;}
        if(Input.GetKeyDown(KeyCode.F) && duel.Rest<=0)self.Cue(SpiritGestures.Gesture.Stretch);
        var state=duel.Step(dt,p,view.transform.forward,Input.GetKey(KeyCode.E),
            Input.GetKeyDown(KeyCode.F),Input.GetKey(KeyCode.B));
        if(duel.Shot){bell.PlayOneShot(chime,.25f);pulseTime=Time.time;}
        if(duel.Parried){Ring();self.Cue(SpiritGestures.Gesture.CatchLight);}
        if(duel.Hit)bell.PlayOneShot(meadow.stories.BronzeVoice,.16f);
        if(state==InkDuel.End.Playing)return false;
        bool skyFight=duel.Sky;
        int chapter=duel.Chapter;
        duel.Stop();
        if(state==InkDuel.End.Retreat){
            if(skyFight)ritual.Cancel();
            Say("峰    没关系，想好了再回来。");
        }else if(skyFight){
            rain.SootheBell(state==InkDuel.End.Soothed?RainStory.Manner.Listen:RainStory.Manner.Bell);Ring();
            narrator.Listen(state==InkDuel.End.Soothed?"你看它手上的印子。跟我的一样。我们一起松手吧。":
                "两边的翅膀散开了。里面那个一直拽着绳子的人……是我。");
        }else{
            GrantShore(chapter,ShoreVisit.Heart(chapter),0,state==InkDuel.End.Soothed);
        }
        return true;
    }
    void DrawClash(float w,float h){
        bool danger=false;
        for(int i=0;i<duel.Count;i++)if(duel.Foes[i].Hearts>0 && duel.Foes[i].Charging){danger=true;break;}
        bool showBar=duel.Peace>0 || duel.Guard>0 || duel.Rest>0;
        float bh=showBar?98:86;
        var r=new Rect(w*.5f-276,20,552,bh);
        Color border=danger?UiBorderAlert:duel.Peace>0?UiBorderGold:duel.Guard>0?new Color(.52f,.96f,.90f,.82f):UiBorderSoft;
        Card(r,.88f,16,border,UiMistDeep);

        // Title + 3 glowing heart-light diamonds
        DrawStyledText(new Rect(r.x+24,r.y+10,276,30),duel.Title,textLeft,19,UiIvory,1);
        DrawStyledText(new Rect(r.xMax-176,r.y+12,72,26),"心光",text,14,UiMuted,.92f);
        for(int hIdx=0;hIdx<3;hIdx++){
            DiamondDot(r.xMax-92+hIdx*26,r.y+25,7,UiGold,hIdx<duel.Hearts,1);
        }
        Hairline(r.x+24,r.y+44,r.width-48);

        string help=duel.Retry>0?"峰在替你挡风，等一等我们再来":
            duel.Peace>0?"收起铃声，静静听它把话说完    "+Mathf.RoundToInt(100*duel.Peace)+"%":
            duel.Protected?"先松开两侧的墨翼":
            duel.Guard>0?"护翼正在反响":
            duel.Rest>0?"护翼恢复中":
            danger?"红光袭来！立刻按 F 护翼回击":"红光靠近时按 F 回击，或长按 B 安抚";
        Color helpCol=danger?UiCoral:duel.Peace>0?UiGold:duel.Guard>0?UiCeladon:UiIvory;
        DrawStyledText(new Rect(r.x+20,r.y+48,r.width-40,30),help,text,15,helpCol,1);

        if(duel.Peace>0)ProgressBar(new Rect(r.x+28,r.yMax-14,r.width-56,6),duel.Peace,UiGold,1);
        else if(duel.Guard>0)ProgressBar(new Rect(r.x+28,r.yMax-14,r.width-56,6),Mathf.Clamp01(duel.Guard/.55f),UiCeladon,1);
        else if(duel.Rest>0)ProgressBar(new Rect(r.x+28,r.yMax-14,r.width-56,6),1-Mathf.Clamp01(duel.Rest/.9f),UiMuted,.7f);

        // Enemy overhead diamonds (visible dark outline instead of invisible pure black)
        for(int i=0;i<duel.Count;i++){
            var f=duel.Foes[i];if(f.Hearts==0)continue;
            var pt=view.WorldToViewportPoint(f.Position);
            if(pt.z<=0 || pt.x<.04f || pt.x>.96f || pt.y<.22f || pt.y>.82f)continue;
            float x=w*pt.x,y=h*(1-pt.y);
            Color c=f.Charging?UiCoral:duel.Target==i?UiGold:UiIvory;
            for(int j=0;j<f.MaxHearts;j++)
                DiamondDot(x+(j-(f.MaxHearts-1)*.5f)*16,y-46,4.6f,c,j<f.Hearts,1);
        }

        // Compact keycap bar
        var keys=new[]{("按住 E","铃光"),("F","护翼反击"),("WASD/空格","闪避"),("长按 B","安抚"),("R","离开")};
        float total=0;
        for(int i=0;i<keys.Length;i++){total+=MeasureKeycap(keys[i].Item1,keys[i].Item2);if(i<keys.Length-1)total+=16;}
        var bar=new Rect((w-total-38)*.5f,h-64,total+38,40);
        Pill(bar,.82f,UiMistDeep,danger?UiBorderAlert:UiBorderSoft);
        float cx=bar.x+19;
        for(int i=0;i<keys.Length;i++)cx+=Keycap(cx,bar.y+7,keys[i].Item1,keys[i].Item2,1,i==1 && danger,26)+16;
    }
}
