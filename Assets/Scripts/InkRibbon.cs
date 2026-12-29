using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class IslandGame {
    static readonly string[] SecondMarks={"","1","2","3","4","5","6","7","8","9","10","11","12","13","14","15","16"};
    void HandBar(float w,float h,bool fighting){
        if(!HandsFree || Event.current.type!=EventType.Repaint)return;
        float a=fighting || signs.hold.Held || wash.Revealed || clock<16?1:Clamp01(signs.Show*3);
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
        const float width=158;
        float l=w-width-25,top=h-301;
        var r=new Rect(l,top,width,208);
        Card(r,.83f*a,12,UiBorderSoft,UiMistDeep);
        var boon=fighting?duel.blessings:signs.blessings;
        int pending=boon.pair.Next;
        bool available=pending>0 && signs.Remaining(pending)<=0 && vitals.mana>=signs.ManaCost(pending);
        bool counter=fighting && duel.Counter>0;
        string title=counter?"右键   反击":signs.hold.Held?(signs.hold.Fill>=1?"松开右键   破势":"蓄力中"):
            signs.Pulse>0 && signs.Last==0?signs.Beat switch{1=>"一式   起涟",2=>"二式   回澜",3=>"三式   合流",_=>"重击   破势"}:"左轻击   右蓄力";
        DrawStyledText(new Rect(l+8,top+6,width-16,24),title,text,14,counter || signs.hold.Held?UiGold:UiIvory,a);
        if(counter || signs.hold.Held)ProgressBar(new Rect(l+13,top+30,width-26,4),counter?duel.Counter/1.1f:signs.hold.Fill,UiGold,a);
        else Hairline(l+13,top+33,width-26);
        for(int i=0;i<4;i++){
            int id=signs[i];
            float y=top+37+i*34;
            float wait=signs.Remaining(id);
            bool no=signs.Note>0 && signs.Miss==i;
            var color=no?UiCoral:id==0?UiMuted:SignColor(id);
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
            DrawStyledText(key,SignNumbers[i],text,14,no?UiCoral:join?UiGold:UiIvory,a);
            SignSeal(l+57,y+16,id,a*(wait>0?.58f:1),11);
            DrawStyledText(new Rect(l+76,y+3,51,26),InkSigns.Names[id],textLeft,16,color,a);
            if(wait>0){
                DrawStyledText(new Rect(l+116,y+3,34,26),SecondMarks[Clamp(CeilToInt(wait),1,SecondMarks.Length-1)],text,14,UiGold,a);
                ProgressBar(new Rect(l+45,y+29,95,2),1-wait/signs.CooldownLength(id),color,a);
            }
        }
        Hairline(l+13,top+174,width-26);
        string hint=signs.Note>0 && signs[signs.Miss]==0?"空位 · 找村民按 K":
            signs.Note>0?"技能冷却中":boon.pair.Joined>0?InkPairs.Name(boon.pair.Joined):
            available?InkPairs.Name(pending):boon.fire>0?"烛羽   ·   右键破势":
            boon.screen>0?(boon.leaves==3?"青篱   ·   三叶":boon.leaves==2?"竹屏   ·   两叶":"竹屏   ·   一叶"):
            boon.dream>0?"蝶眠   ·   当心飞刺":"手记    Q   配置卷轴";
        DrawStyledText(new Rect(l+4,top+179,width-8,22),hint,text,13,signs.Note>0?UiCoral:available || boon.pair.Joined>0?UiGold:UiCeladon,a);
    }
}
