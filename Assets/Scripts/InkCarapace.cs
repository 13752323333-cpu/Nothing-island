using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class IslandGame {
    string HuntingGrounds(){
        string place=null;
        foreach(var host in dew.inkLives){
            if(!dew.ThreatFor(host.key,host.mood).Giant)continue;
            place=place==null?NameOf(host.Island):place+"、"+NameOf(host.Island);
        }
        return place!=null?"巨墨出没于"+place:"循着墨丝，去找需要帮助的动物";
    }
    void DrawCarapace(float w,Rect header){
        var beast=duel.Foes[0];
        var box=new Rect(w*.5f-229,header.yMax+4,458,48);
        Card(box,.94f,10,UiBorderSoft,UiMistDeep);
        Color blood=duel.Raging?new Color(1,.41f,.23f):ForestMesh.C(duel.Threat.Hue);
        bool open=duel.Broken>0;
        string mark=duel.Raging?"狂怒":"墨心";
        DrawStyledText(new Rect(box.x+11,box.y+1,100,23),mark+"  "+beast.Hearts+" / "+beast.MaxHearts,textLeft,13,blood,1);
        ProgressBar(new Rect(box.x+116,box.y+9,326,7),beast.Hearts/(float)beast.MaxHearts,blood,1);
        DrawStyledText(new Rect(box.x+11,box.y+22,103,22),
            open?"破绽  "+duel.Broken.ToString("0.0")+" 秒":"墨甲  "+duel.Shell+" / "+duel.Threat.Hide,
            textLeft,13,open?UiGold:UiCeladon,1);
        if(duel.Resisting){
            string tag=duel.Lull>0?"定身中":"抗定身 "+duel.ResolveSeconds+"秒";
            DrawStyledText(new Rect(box.x+371,box.y+21,81,23),tag,textLeft,13,UiGold,1);
        }
        ProgressBar(new Rect(box.x+116,box.y+30,duel.Resisting?242:326,6),
            open?duel.Broken/InkDuel.Exposed:duel.Shell/(float)duel.Threat.Hide,open?UiGold:UiCeladon,1);
    }
}
