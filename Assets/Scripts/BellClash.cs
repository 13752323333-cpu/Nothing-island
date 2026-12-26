using UnityEngine;

// Hold E for consecutive light strikes, time F to return a thorn.
// B is a full, deliberately quiet resolution of the same encounter.
public sealed partial class IslandGame {
    readonly InkDuel duel=new InkDuel();
    InkMasks shadows;
    void BeginClash(int chapter,Vector3 origin){
        if(shadows==null)shadows=new InkMasks();
        visitShore.Reset();rest=hidden=wide=false;
        duel.Begin(chapter,origin,p,view.transform.forward);
        narrator.Listen(duel.Warning);
        velocity=Vector3.zero;travelSpeed=up=0;
        self.Cue(SpiritGestures.Gesture.Listen);
    }
    bool PlayClash(float dt){
        if(Input.GetKey(KeyCode.Tab))return true;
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
        var r=new Rect(w*.5f-271,19,542,82);
        Box(r,.84f);
        string help=duel.Retry>0?"峰在替你挡风。等一等，我们再来。":
            duel.Peace>0?"收起铃，听它把话说完    "+Mathf.RoundToInt(100*duel.Peace)+"%":
            duel.Protected?"先松开两侧的墨翼":duel.Guard>0?"护翼正在反响":duel.Rest>0?"护翼恢复中":"红光靠近时按 F 回击";
        Label(new Rect(r.x,r.y+2,r.width,40),duel.Title+"    ·    心光 "+duel.Hearts+" / 3",19,1,true);
        Label(new Rect(r.x,r.y+39,r.width,33),help,16);
        for(int i=0;i<duel.Count;i++){
            var f=duel.Foes[i];if(f.Hearts==0)continue;
            var pt=view.WorldToViewportPoint(f.Position);
            if(pt.z<=0 || pt.x<.04f || pt.x>.96f || pt.y<.22f || pt.y>.82f)continue;
            float x=w*pt.x,y=h*(1-pt.y);
            Color c=f.Charging?new Color(1,.34f,.39f):duel.Target==i?new Color(1,.87f,.45f):Color.white;
            for(int j=0;j<f.MaxHearts;j++)
                GlowDot(x+(j-(f.MaxHearts-1)*.5f)*12,y-45,4,j<f.Hearts?c:Color.black);
        }
        Box(new Rect(w/2-366,h-78,732,47),.82f);
        Label(new Rect(w/2-366,h-78,732,47),"按住 E 铃光     F 护翼反击     移动或飞起闪避     长按 B 安抚     R 离开",17);
    }
}
