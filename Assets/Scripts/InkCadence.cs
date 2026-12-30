#if VALE_REVIEW
using Input=ReviewControls;
#endif
using UnityEngine;
using static UnityEngine.Mathf;

// Four beats belong to a single wild encounter. A lead hit, a well timed
// guard or an actual dodge count. Spare arrows and reflected volleys do not.
internal struct InkCadence {
    internal const int Goal=4,Primary=1,Perfect=2,Slip=3,Heavy=4,Flower=5,Scroll=6;
    internal const float Window=2,Duration=4;
    internal int Beats {get;private set;}
    internal float Left {get;private set;}
    internal float Surge {get;private set;}
    internal bool Full=>Beats==Goal;
    internal bool Gained {get;private set;}
    internal bool Switch=>repeat>=2 && !Full;
    int previous,repeat;

    internal void Tick(float dt){
        Gained=false;
        Surge=Max(0,Surge-dt);
        if(Full || Beats==0)return;
        Left=Max(0,Left-dt);
        if(Left<=0)Break();
    }
    internal void Break(){
        if(Full)return;
        previous=repeat=Beats=0;Left=0;Gained=false;
    }
    internal void Touch(int kind,bool lastHeart){
        if(Full || Surge>0 || kind==previous && repeat>=2)return;
        repeat=kind==previous?repeat+1:1;previous=kind;
        Beats=Min(Goal,Beats+(kind==Perfect || lastHeart?2:1));
        Gained=true;Left=Window;
    }
    internal void Spend(bool healing){
        if(!Full)return;
        this=default;
        if(!healing)Surge=Duration;
    }
}

internal sealed partial class InkDuel {
    internal InkCadence cadence;
    internal bool Low=>Hearts==1;
    internal float Washed {
        get{
            int total=0,left=0;
            for(int i=0;i<Count;i++){total+=Foes[i].MaxHearts;left+=Foes[i].Hearts;}
            return total<=0?0:Clamp01(1-left/(float)total);
        }
    }
    // This is an actual collision forecast at the player's current position.
    // Never light up for a retreating or frozen dart, or the safe hole of a ring.
    internal float ContactIn(Vector3 p){
        if(!Active || Retry>0)return float.PositiveInfinity;
        var chest=p+Vector3.up;
        float soon=float.PositiveInfinity;
        if(Giant && Lull<=0 && Foes[0].Charging && Forecast.Covers(chest))
            // A slow may run out partway through this windup.
            soon=Min(Foes[0].Next/EnemyRate,Foes[0].Next+Snared*(1-EnemyRate));
        if(Frost>0)return soon;
        foreach(var shot in Sparks){
            if(shot.Friendly || shot.Life<=0)continue;
            var d=chest-shot.At;
            float v2=shot.Velocity.sqrMagnitude;
            float along=Vector3.Dot(d,shot.Velocity);
            if(along<=0 || v2<=.00001f)continue;
            float discriminant=along*along-v2*(d.sqrMagnitude-HitRadius*HitRadius);
            if(discriminant<=0)continue;
            float enter=Max(0,(along-Sqrt(discriminant))/v2);
            if(enter>=soon || enter>shot.Life || enter>1.12f)continue;
            const int walls=1<<IslandContact.Layer;
            if(!Physics.Linecast(shot.At,chest,walls,QueryTriggerInteraction.Ignore) &&
                !Physics.Linecast(chest,shot.At,walls,QueryTriggerInteraction.Ignore))soon=enter;
        }
        return soon;
    }
    internal bool CanChime(float contact)=>contact>=0 && contact<=Arts.ParryWindow && !Blocking && Rest<=0;
    internal bool ReleaseChord(bool healing,Vector3 p,Vector3 aim){
        if(!Wild || Retry>0 || Peace>0 || !cadence.Full || Hearts<=0 || healing && Hearts>=Arts.Hearts)return false;
        cadence.Spend(healing);
        if(healing){Hearts++;Grace=Max(Grace,.65f);}
        echoes?.Start(healing?InkEchoes.Kind.Leaf:InkEchoes.Kind.Chime,p+Vector3.up,aim,
            healing?InkSigns.Dew:0,2,.86f);
        return true;
    }
    internal void ResumeClash(){
        if(!Active || Retry<=0)return;
        Retry=0;Hearts=Arts.Hearts;Grace=2.2f;
    }
    int ChordHit(int kind){
        if(!Wild)return 0;
        if(cadence.Surge>0)return Broken>0?2:1;
        cadence.Touch(kind,Low);
        return 0;
    }
    int ChordHit(Spark shot,bool primary){
        if(!primary || shot.Satellite || shot.Returned || shot.Sign==InkSigns.Return || (shot.Lotus?shot.Power<3:shot.Swing && shot.Sign==0))return 0;
        return ChordHit(shot.Heavy?InkCadence.Heavy:shot.Lotus?InkCadence.Flower:
            shot.Sign==0?InkCadence.Primary:InkCadence.Scroll+shot.Sign);
    }
}

public sealed partial class IslandGame {
    float chordImpact=float.PositiveInfinity;
    bool chordCue;
    void ChordKeys(){
        if(!duel.Wild || !WindowFocused || wheelFrame || signs.dodge.Active || Input.GetKey(KeyCode.B))return;
        if(duel.Retry>0){
            if(Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))duel.ResumeClash();
            return;
        }
        if(CanFight && Input.GetKeyDown(KeyCode.Z) && duel.ReleaseChord(blockHeld,p,view.transform.forward)){
            CloseSound(blockHeld?IslandSound.Fx.Drops:IslandSound.Fx.Chimes,.34f,blockHeld?1.1f:1.5f);
            Ring();
        }
    }
    void ChordReply(){
        if(!duel.Wild)return;
        chordImpact=duel.ContactIn(p);
        bool ready=duel.CanChime(chordImpact) && duel.Peace<=0 && !signs.dodge.Invulnerable;
        if(ready && !chordCue)CloseSound(IslandSound.Fx.Keys,.22f,1.62f);
        chordCue=ready;
        if(duel.cadence.Gained){
            if(duel.cadence.Full)CloseSound(IslandSound.Fx.Chimes,.29f,1.7f);
            else if(!duel.Perfect)CloseSound(IslandSound.Fx.Drops,.12f,.93f+.12f*duel.cadence.Beats);
        }
    }
    Rect ChordRow(Rect header){
        if(!duel.Wild || duel.Peace>0)return header;
        var c=duel.cadence;
        var box=new Rect(header.center.x-229,header.yMax+4,458,34);
        header.yMax=box.yMax;
        var colour=c.Full || c.Surge>0?UiGold:UiCeladon;
        Card(box,.89f,9,chordCue?UiBorderGold:UiBorderSoft,UiMistDeep);
        float x=box.x+13,y=box.y;
        if(duel.Retry>0){
            float washed=duel.Washed;
            DrawStyledText(new Rect(x,y,219,34),"已净化 "+FloorToInt(washed*100)+"%    ·    回车继续",textLeft,15,UiIvory,1);
            ProgressBar(new Rect(x+225,y+14,200,6),washed,UiGold,1);
            return header;
        }
        string name=c.Surge>0?"余响":c.Full?"和鸣已满":duel.Low?"和鸣 ×2":"和鸣";
        DrawStyledText(new Rect(x,y,76,34),name,textLeft,14,colour,1);
        if(c.Surge>0){
            ProgressBar(new Rect(x+53,y+15,96,5),c.Surge/InkCadence.Duration,UiGold,1);
        }else{
            for(int i=0;i<InkCadence.Goal;i++)InkDrop(x+82+i*20,y+15,c.Gained?7.6f:6.5f,colour,i<c.Beats);
            if(!c.Full && c.Beats>0)ProgressBar(new Rect(x+75,y+26,76,2),c.Left/InkCadence.Window,colour,1);
        }
        bool soon=chordImpact<=1.12f && !duel.Blocking && !signs.dodge.Invulnerable;
        string hint=soon?(chordCue?"现在按 F    ·    精准格挡":"来袭  "+chordImpact.ToString("0.00")+" 秒    ·    F 格挡"):
            c.Surge>0?"余响  "+c.Surge.ToString("0.0")+" 秒    ·    "+(duel.Broken>0?"破甲追加两层":"主击追加一层"):
            c.Full?(duel.Hearts>=duel.Arts.Hearts?"Z   释放余响    ·    心光已满":"Z   强化净化     F + Z   回一点心光"):
            c.Switch?"换招、精准格挡或闪避续奏":"交替命中与防守，积满可回心";
        DrawStyledText(new Rect(x+158,y,274,34),hint,text,14,soon?(chordCue?UiGold:UiCoral):UiIvory,1);
        return header;
    }
}
