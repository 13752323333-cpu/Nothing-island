#if VALE_REVIEW
using Input=ReviewControls;
#endif
using UnityEngine;

// Hold F to block. A fresh left press after a precise block releases the counter.
// B is a full, deliberately quiet resolution of the same encounter.
public sealed partial class IslandGame {
    readonly InkDuel duel=new InkDuel();
    InkMasks shadows;
    void BeginClash(int chapter,Vector3 origin,int gift=0,bool keepView=false){
        if(shadows==null)shadows=new InkMasks();
        visitShore.Reset();rest=hidden=false;
        chordCue=false;chordImpact=float.PositiveInfinity;
        StartWash(chapter,origin,gift,keepView);
        self.Casting=duel;
        narrator.Listen(duel.Warning);
        if(!keepView){
            velocity=Vector3.zero;travelSpeed=up=0;
            self.Cue(SpiritGestures.Gesture.Listen);
        }
    }
    bool PlayClash(float dt){
        if(duel.Wild && (Input.GetKeyDown(KeyCode.R) || deep.Isle!=waterAtStart)){
            wash.Leave(8);duel.Stop();Say("收起铃光    ·    稍远些，按 X 可重新循墨");return true;
        }
        if(Input.GetKeyDown(KeyCode.R)){Return(home);return true;}
        if(Input.GetKeyDown(KeyCode.X))LookAtInk(duel.Target>=0?duel.Foes[duel.Target].Position:duel.Origin,true);
        ChordKeys();
        bool charged=duel.Ready;
        var state=duel.Step(dt,p,view.transform.forward,primaryFire,blockHeld,Input.GetKey(KeyCode.B),
            primaryPressed,self.Palm(pressedSign==0?signs.Palm:0),pressedSign,signs.dodge.Invulnerable,Input.GetKeyDown(KeyCode.F));
        if(state==InkDuel.End.Playing)ChordReply();
        vitals.Record(duel);
        ChaseInk();BeastSounds();
        if(duel.UsedSign>0){CommitGesture();SignSound(duel.UsedSign);}
        else if(duel.Shot)PrimaryBeat();
        if(!charged && duel.Ready && state==InkDuel.End.Playing)CloseSound(IslandSound.Fx.String,.2f,1.51f);
        if(duel.Blossomed){
            CloseSound(IslandSound.Fx.String,.41f,1.14f);Ring();
        }
        if(duel.Crushed)CloseSound(IslandSound.Fx.Chimes,.31f,duel.RiposteHit?1.18f:.76f);
        if(duel.Perfect)CloseSound(IslandSound.Fx.TrueClasp,.44f,1.09f);
        else if(duel.Parried && duel.Blocking)CloseSound(IslandSound.Fx.ShieldClasp,.32f);
        else if(duel.Parried)CloseSound(IslandSound.Fx.String,.23f,1.31f);
        if(duel.Evaded)CloseSound(IslandSound.Fx.Swoop,.15f,1.72f);
        if(duel.Wounded)sound.Play(IslandSound.Fx.Bark,p,.19f,14,.94f,.67f);
        if(duel.Parried){Ring();self.Cue(SpiritGestures.Gesture.CatchLight);}
        if(duel.Hit)bell.PlayOneShot(meadow.stories.BronzeVoice,.16f);
        if(state==InkDuel.End.Playing)return false;
        return FinishClash(state);
    }
    bool FinishClash(InkDuel.End state){
        bool skyFight=duel.Sky;
        int chapter=duel.Chapter;
        signs.defense=duel.defense;
        FreeInk(state);
        duel.Stop();
        if(state==InkDuel.End.Retreat){
            if(skyFight)ritual.Cancel();
            Say("风    没关系，想好了再回来。");
        }else if(chapter==InkDuel.Roaming){
            return true;
        }else if(skyFight){
            rain.SootheBell(state==InkDuel.End.Soothed?RainStory.Manner.Listen:RainStory.Manner.Bell);Ring();
            Say("缚钟者    ·    墨结已净化");
            narrator.Listen(state==InkDuel.End.Soothed?"你看它手上的印子。跟我的一样。我们一起松手吧。":
                "两边的翅膀散开了。里面那个一直拽着绳子的人……是我。");
        }else{
            GrantShore(chapter,ShoreVisit.Heart(chapter),firstGift,state==InkDuel.End.Soothed);
        }
        return true;
    }
    void DrawClash(float w,float h){
        bool danger=duel.InDanger(p);
        bool showBar=duel.Peace>0 || duel.Guard>0 || duel.Rest>0;
        float bh=showBar?98:86;
        float span=duel.Arts.CanBloom || HudDetails?552:450;
        var r=new Rect((w-span)*.5f,20,span,bh);
        Color border=danger?UiBorderAlert:duel.Peace>0?UiBorderGold:duel.Guard>0?new Color(.52f,.96f,.90f,.82f):UiBorderSoft;
        Card(r,.88f,16,border,UiMistDeep);

        ChargeRow(r);
        DrawStyledText(new Rect(r.x+24,r.y+10,276,30),duel.Title,textLeft,19,UiIvory,1);
        DrawStyledText(new Rect(r.xMax-202,r.y+12,52,26),"生命",text,14,UiMuted,.92f);
        for(int hIdx=0;hIdx<duel.Arts.Hearts;hIdx++){
            InkFlower(r.xMax-36+(hIdx-duel.Arts.Hearts+1)*25,r.y+25,11,UiGold,hIdx<duel.Hearts?1:.24f);
        }
        Hairline(r.x+24,r.y+44,r.width-48);

        string help=InkHelp(danger);
        Color helpCol=danger?UiCoral:duel.Peace>0?UiGold:duel.Guard>0?UiCeladon:UiIvory;
        DrawStyledText(new Rect(r.x+20,r.y+48,r.width-40,30),help,text,15,helpCol,1);

        if(duel.Peace>0)ProgressBar(new Rect(r.x+28,r.yMax-14,r.width-56,6),duel.Peace,UiGold,1);
        else if(duel.Guard>0)ProgressBar(new Rect(r.x+28,r.yMax-14,r.width-56,6),Mathf.Clamp01(duel.Guard/duel.GuardLength),UiCeladon,1);
        else if(duel.Rest>0)ProgressBar(new Rect(r.x+28,r.yMax-14,r.width-56,6),1-Mathf.Clamp01(duel.Rest/duel.Arts.GuardRecovery),UiMuted,.7f);

        DrawInkLayers(w,h,ChordRow(r));

        if(HudDetails && !wheel.Open)DrawKeyStrip(w,h,CombatKeys,true,danger);
    }
}
