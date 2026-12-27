using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class IslandGame {
    static readonly string[] SecondMarks={"","1","2","3","4","5","6","7","8","9","10","11","12","13","14","15","16"};
    void HandBar(float w,float h,bool fighting){
        if(!HandsFree || Event.current.type!=EventType.Repaint)return;
        float a=fighting || wash.Revealed || clock<16?1:Clamp01(signs.Show*3);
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
        DrawStyledText(new Rect(l+8,top+6,width-16,24),"左键    普攻连发",text,14,UiIvory,a);
        Hairline(l+13,top+33,width-26);
        for(int i=0;i<4;i++){
            int id=signs[i];
            float y=top+37+i*34;
            float wait=signs.Remaining(id);
            bool no=signs.Note>0 && signs.Miss==i;
            var color=no?UiCoral:id==0?UiMuted:SignColor(id);
            float pulse=id>0 && signs.Last==id?signs.Pulse:0;
            if(pulse>0 || no)
                Card(new Rect(l+6,y+1,width-12,30),a*(no?.65f:pulse),7,WithAlpha(color,.65f),UiMistCard);
            var key=new Rect(l+12,y+5,24,23);
            Card(key,.84f*a,5,no?UiBorderAlert:UiBorderSoft,UiMistCard);
            DrawStyledText(key,SignNumbers[i],text,14,no?UiCoral:UiIvory,a);
            SignSeal(l+57,y+16,id,a*(wait>0?.58f:1),11);
            DrawStyledText(new Rect(l+76,y+3,51,26),InkSigns.Names[id],textLeft,16,color,a);
            if(wait>0){
                DrawStyledText(new Rect(l+116,y+3,34,26),SecondMarks[Clamp(CeilToInt(wait),1,SecondMarks.Length-1)],text,14,UiGold,a);
                ProgressBar(new Rect(l+45,y+29,95,2),1-wait/signs.CooldownLength(id),color,a);
            }
        }
        Hairline(l+13,top+174,width-26);
        string hint=signs.Note>0 && signs[signs.Miss]==0?"未佩戴 · Tab 再按 Q":
            signs.Note>0?"技能冷却中":"Tab   Q    佩戴首饰";
        DrawStyledText(new Rect(l+4,top+179,width-8,22),hint,text,13,signs.Note>0?UiCoral:UiCeladon,a);
    }
}
