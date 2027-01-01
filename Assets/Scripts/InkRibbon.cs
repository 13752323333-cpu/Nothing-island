using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class IslandGame {
    static readonly string[] SecondMarks={"","1","2","3","4","5","6","7","8","9","10","11","12","13","14","15","16"};
    void HandBar(float w,float h,bool fighting){
        if(wheel.Open || !HandsFree || Event.current.type!=EventType.Repaint)return;
        float a=fighting || signs.hold.Held || signs.dodge.Recovery>0 || signs.defense.Held || HudDetails?1:Clamp01(signs.Show*3);
        for(int i=0;i<4;i++)a=Max(a,Clamp01(signs.Remaining(signs[i])*3));
        if(a<=0)return;
        if(fighting){
            int id=duel.Target;
            var target=id>=0?duel.Foes[id].Position:duel.Origin;
            var vp=view.WorldToViewportPoint(target);
            if(vp.z<.1f || vp.x<.04f || vp.x>.96f || vp.y<.06f || vp.y>.95f){
                var d=target-p;
                float turn=DeltaAngle(yaw,Atan2(d.x,d.z)*Rad2Deg);
                string side=Abs(turn)>130?"身后":Abs(turn)<21?(d.y>1?"上方":"下方"):turn>0?"右侧":"左侧";
                var cue=new Rect(w*.5f-113,144,226,32);
                Pill(cue,.89f,UiMistDeep,UiBorderAlert);
                DrawStyledText(cue,"墨影在"+side+"     X   转向",text,15,UiCoral,1);
            }
        }
        var boon=fighting?duel.blessings:signs.blessings;
        int pending=boon.pair.Next;
        bool available=pending>0 && (pending!=InkManual.Bloom || fighting && duel.Ready) && signs.Remaining(pending)<=0 && vitals.mana>=signs.ManaCost(pending);
        bool counter=fighting && duel.Counter>0;
        bool guard=fighting?duel.Blocking:signs.defense.Held;
        bool dodging=signs.dodge.Recovery>0;
        bool riposte=signs.Pulse>0 && signs.riposte;
        string title=!fighting && guard?"格挡中":dodging?
            signs.dodge.Invulnerable?"闪避中":"闪避恢复中":riposte?"全反击":
            signs.Note>0 && signs[signs.Miss]==0?"空位，找村民学技能":signs.Note>0?"技能冷却中":
            boon.pair.Joined>0?InkPairs.Name(boon.pair.Joined):available?InkPairs.Name(pending):
            boon.fire>0?"左键破甲":boon.screen>0?"护盾  "+boon.leaves:boon.dream>0?"小心飞刺":null;
        bool Row(int id)=>id>0 && (HudDetails || signs.Remaining(id)>0 || available && id==pending);
        int rows=0;
        for(int i=0;i<4;i++)if(Row(signs[i]))rows++;
        if(rows==0 && title==null)return;
        const float width=168;
        float l=w-width-26,height=10+rows*34+(title!=null?32:0);
        float top=h-88-height;
        Card(new Rect(l,top,width,height),.84f*a,10,UiBorderSoft,UiMistDeep);
        top+=5;
        if(title!=null){
            DrawStyledText(new Rect(l+4,top,width-8,26),title,text,14,counter || guard || riposte?UiGold:UiIvory,a);
            if(dodging)ProgressBar(new Rect(l+13,top+26,width-26,4),1-signs.dodge.Recovery/signs.dodge.Cooldown,UiCeladon,a);
            top+=32;
        }
        for(int i=0;i<4;i++){
            int id=signs[i];
            if(!Row(id))continue;
            float y=top;
            top+=34;
            float wait=signs.Remaining(id);
            bool no=signs.Note>0 && signs.Miss==i;
            var color=no?UiCoral:SignColor(id);
            float pulse=id>0 && signs.Last==id?signs.Pulse:0;
            if(pulse>0 || no)
                Card(new Rect(l+6,y+1,width-12,30),a*(no?.65f:pulse),7,WithAlpha(color,.65f),UiMistCard);
            bool join=available && pending==id;
            if(join){
                Card(new Rect(l+6,y+1,width-12,30),.84f*a,7,UiBorderGold,UiMistCard);
                ProgressBar(new Rect(l+45,y+29,105,2),boon.pair.time/InkPairs.Window,UiGold,a);
            }
            var key=new Rect(l+12,y+5,24,23);
            Card(key,.84f*a,5,no?UiBorderAlert:UiBorderSoft,UiMistCard);
            DrawStyledText(key,InkWheel.Sides[i],text,14,no?UiCoral:join?UiGold:UiIvory,a);
            SignSeal(l+57,y+16,id,a*(wait>0?.58f:1),11);
            DrawStyledText(new Rect(l+76,y+3,51,26),InkSigns.Names[id],textLeft,16,color,a);
            if(wait>0){
                DrawStyledText(new Rect(l+116,y+3,34,26),SecondMarks[Clamp(CeilToInt(wait),1,SecondMarks.Length-1)],text,14,UiGold,a);
                ProgressBar(new Rect(l+45,y+29,95,2),1-wait/signs.CooldownLength(id),color,a);
            }
        }
    }
}
