using UnityEngine;
using static UnityEngine.Mathf;

// One etched, antialiased 90-degree inlay, reused in four orientations.
// Build this alongside the HUD so the first combat press needs no baking.
public sealed partial class IslandGame {
    Texture2D wheelInlay;
    void PrepareWheelArt(){
        if(wheelInlay)return;
        const int width=364,height=176;
        var pixels=new Color32[width*height];
        for(int row=0;row<height;row++){
            float y=row+52.5f;
            for(int col=0;col<width;col++){
                float x=Abs(col+.5f-width*.5f),r=Sqrt(x*x+y*y);
                float seam=(y-x)*.70710678f-3;
                float edge=Min(seam,Min(205-r,r-70));
                if(edge<=-1)continue;
                float a=Atan2(x,y);
                float line=Clamp01(1.7f-Abs(edge-1.3f));
                float detail=Clamp01(1.1f-Abs(edge-5.4f));
                float wave=Sin(a*23)*3.2f;
                float leaf=Clamp01(1.45f-Abs(Abs(r-191)-Abs(wave)))*
                    InverseLerp(186,191,r)*InverseLerp(.69f,.50f,a);
                float tone=.235f+.24f*InverseLerp(205,74,r)+.065f*Cos(4*a);
                float stroke=Max(line,Max(.45f*detail,.54f*leaf));
                float shade=Lerp(tone,1,stroke);
                pixels[row*width+col]=new Color(shade,shade,shade,Clamp01(edge+.5f)*.965f);
            }
        }
        wheelInlay=new Texture2D(width,height,TextureFormat.RGBA32,false){
            name="风轮 · 四方嵌玉",hideFlags=HideFlags.HideAndDontSave,wrapMode=TextureWrapMode.Clamp
        };
        wheelInlay.SetPixels32(pixels);wheelInlay.Apply(false,true);
    }
    void WheelCircle(Vector2 center,float r,Color color,float stroke=0){
        GUI.DrawTexture(new Rect(center.x-r,center.y-r,r*2,r*2),Texture2D.whiteTexture,
            ScaleMode.StretchToFill,true,0,color,stroke,r);
    }
    void DrawWheel(float w,float h){
        if(Event.current.type!=EventType.Repaint)return;
        PrepareWheelArt();
        var c=new Vector2(w*.5f,h*.5f-14);
        float t=Time.unscaledTime;
        int pick=wheel.Choice;
        int chosen=signs[pick];
        var gear=duel.Active?duel.Arts:signs.Gear;
        bool blank=signs[0]==0 && signs[1]==0 && signs[2]==0 && signs[3]==0;
        var boons=duel.Active?duel.blessings:signs.blessings;
        var saved=GUI.color;
        var matrix=GUI.matrix;
        var accent=chosen==0?UiGold:SignColor(chosen);
        void Caption(float x,float y,float width,string value,int size,Color tint)=>
            DrawStyledText(new Rect(x-width*.5f,y-16,width,32),value,text,size,tint,1);
        GUI.color=new Color(.012f,.044f,.054f,.48f);
        GUI.DrawTexture(new Rect(0,0,w,h),Texture2D.whiteTexture);
        GUI.color=saved;
        WheelCircle(c,225,new Color(.026f,.073f,.079f,.42f));
        WheelCircle(c,218,WithAlpha(UiGold,.41f),1);
        WheelCircle(c,208,WithAlpha(UiCeladon,.32f),1);
        for(int k=0;k<64;k++){
            float u=PI*k/32;
            Vector2 at=c+new Vector2(Cos(u),Sin(u))*213;
            if(k%8==0)DiamondDot(at.x,at.y,k%16==0?5:3,UiGold,true,.95f);
            else GlowDot(at.x,at.y,k%4==0?1.65f:.88f,WithAlpha(UiGold,.7f));
        }
        string verdict="",detail="";
        bool warning=false;
        for(int i=0;i<4;i++){
            var axis=Vector2.Scale(InkWheel.Axes[i],new Vector2(1,-1));
            bool focus=i==pick;
            int id=signs[i];
            var tint=id==0?UiMuted:SignColor(id);
            float wait=signs.Remaining(id);
            int mana=signs.ManaCost(id);
            bool empty=id<=0,low=vitals.mana<mana;
            bool lotus=id==InkManual.Bloom && (!duel.Active || !duel.Ready);
            bool blocked=empty || wait>0 || low || lotus;
            string status=empty?"":wait>0?CeilToInt(wait)+" 秒冷却":
                lotus?duel.Active?duel.Petals+" / "+gear.Petals+" 瓣":"交锋中可用":
                mana+" 法力";
            bool follow=!blocked && boons.pair.Next==id;
            if(focus){
                warning=blocked;
                verdict=empty?"空位":wait>0?"冷却中":lotus?duel.Active?"莲光未满":"未交锋":low?"法力不足":follow?"松开 · "+InkPairs.Name(id):"松开施展";
                detail=empty?null:InkManual.Detail[id];
            }
            var baseTint=focus?blocked?new Color(.52f,.29f,.23f):Color.Lerp(tint,UiGold,.36f):
                empty?new Color(.18f,.26f,.29f):new Color(.18f,.36f,.36f);
            GUIUtility.RotateAroundPivot(90*i,c);
            GUI.color=baseTint;
            GUI.DrawTexture(new Rect(c.x-182,c.y-228-(focus?4:0),364,176),wheelInlay);
            GUI.color=saved;
            GUI.matrix=matrix;
            Vector2 at=c+axis*(focus?143:139);
            float sy=at.y-28;
            if(focus || follow)WheelCircle(new Vector2(at.x,sy),24,WithAlpha(follow?UiGold:tint,.78f),1.2f);
            if(empty){
                WheelCircle(new Vector2(at.x,sy),15,WithAlpha(tint,.42f),1.3f);
                DiamondDot(at.x,sy,5,tint,false,.75f);
            }else SignSeal(at.x,sy,id,blocked?.55f:1,focus?18:16);
            if(!empty){
                Caption(at.x,at.y+13,124,InkSigns.Names[id],focus?22:19,empty?UiMuted:focus?UiIvory:tint);
                Caption(at.x,at.y+38,124,status,14,low || lotus || wait>0?UiCoral:focus?UiIvory:UiCeladon);
            }
            if(wait>0)ProgressBar(new Rect(at.x-30,at.y+52,60,3),1-wait/signs.CooldownLength(id),tint,1);
            if(follow)Caption(at.x+37,sy,48,InkPairs.Name(id),12,UiGold);
        }
        WheelCircle(c,65,new Color(.038f,.115f,.113f,.97f));
        WheelCircle(c,63,WithAlpha(accent,.88f),1.6f);
        WheelCircle(c,57,WithAlpha(accent,.36f),1);
        Caption(c.x,c.y-12,118,pick<0?"技  能":verdict,pick<0?23:18,warning?UiCoral:accent);
        Caption(c.x,c.y+15,112,pick<0?"松开取消":"回中取消",14,UiCeladon);
        Vector2 point=Vector2.Scale(wheel.Aim,new Vector2(1,-1));
        float cursorRadius=Min(78,point.magnitude*.77f);
        if(cursorRadius>4){
            Vector2 pos=c+point.normalized*cursorRadius;
            WheelCircle(pos,8,new Color(.028f,.11f,.11f,.94f));
            WheelCircle(pos,7,accent,1.35f);
            DiamondDot(pos.x,pos.y,3.7f+Sin(t*6)*.55f,UiIvory,true,1);
        }
        var clockTag=new Vector2(c.x+232,c.y-182);
        Pill(new Rect(clockTag.x-62,clockTag.y-16,124,32),.92f,UiMistDeep,UiBorderGold);
        Caption(clockTag.x,clockTag.y,116,"时间减慢 "+RoundToInt((1-wheel.Scale)*100)+"%",15,UiGold);
        float y=c.y+254;
        bool vacant=pick>=0?chosen==0:blank;
        string line=vacant?(!rain.Wander?"净化雾杉岛后，找村民学习技能。":"和村民交谈，按 K 买卷轴。打开地图按 Q 装备。"):
            pick<0?"移向技能，松开右键施放":InkManual.Name(chosen)+"    ·    "+TechniqueInfo(chosen,gear);
        bool info=!vacant && pick>=0;
        float width=info?650:Min(650,MeasureWidth(line,text,17)+54);
        var foot=new Rect(c.x-width*.5f,y-17,width,info?73:42);
        Card(foot,.92f,12,UiBorderGold,UiMistDeep);
        Caption(c.x,y+4,width-26,line,17,accent);
        if(info)Caption(c.x,y+33,width-22,detail,15,UiIvory);
        GUI.color=saved;GUI.matrix=matrix;
    }
}
