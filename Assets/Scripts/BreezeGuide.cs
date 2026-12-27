using UnityEngine;
using static UnityEngine.Mathf;
using Move=BreezeTrial.Move;

public sealed partial class IslandGame {
    string TrialHint(){
        var g=trial;
        if(g.Done)return g.Assisted?"风接过了这一程。":g.Reply;
        if(g.Help>0)return "继续按住 F，让风陪你走过这一关";
        if(g.Suggestion!=null)return "风    "+g.Suggestion;
        switch(g.Island){
            case 0:
                int distance=RoundToInt((g.Gates[g.Gate]-p).magnitude);
                return "穿过亮起的花环    ·    还有 "+distance+" 米";
            case 1:return "让光落在信封上。金镜成对转动，青镜单独转动。";
            case 2:return g.ThrowAge>=0?"看，火种飞起来了。":g.Miss>0?"差一点。船在动，往前多留半步。":
                g.Aligned?"落点正好，按 E 抛出火种！":"移动弧线的落点，提前瞄准小船。光点变亮时抛出。";
            case 3:return g.Miss>0?"墨团会让花篓慢下来。用风推开它！":
                "接住五朵花，避开带叉的墨团。"+(g.Gust>0?"风正在回旋……":"起风可以把附近的花吸进篓里。");
            case 4:return g.Miss>0?"再听一次。已经完成的一轮会保留。":
                g.Hearing?"先听钟声，记住哪几口钟依次亮起。":"轮到你了，按刚才的顺序敲钟。慢慢来也行。";
            case 5:return g.Focus<0?"这儿断了。按空格退一步，换条路。":
                "从金星出发，到红星收笔。每条线只能走一次，星星可以经过多次。";
            default:return g.Miss>0?"两边都碰到墙了，换个方向。":
                g.Marked(0)?"左边已经到门前了，试试借墙挡住它。":
                g.Marked(1)?"右边已经到门前了，试试借墙挡住它。":
                "两人左右相反，上下同行。借墙挡住一人，带另一人走到门口。";
        }
    }
    void TrialPlate(float x){
        var g=trial;
        var top=new Rect(x-263,15,526,66);
        Card(top,.91f,7,UiBorderGold,UiMistDeep);
        string state=g.Done?"已完成":g.Island switch{
            0=>"花环   "+g.Score+" / "+g.Goal,
            1=>"通光   "+g.Score+" / "+g.Goal,
            2=>"灯火   "+g.Score+" / "+g.Goal,
            3=>g.Streak>1?g.Streak+" 朵连收":"花瓣   "+g.Score+" / "+g.Goal,
            4=>(g.Hearing?"听钟":"回声")+"   "+(g.Score+1)+" / 2",
            5=>"星线   "+g.Score+" / "+g.Goal,
            _=>"已走 "+g.Moves+" 步"
        };
        var seal=new Rect(top.x+13,top.y+11,44,44);
        var center=seal.center;
        GlowDot(center.x,center.y,22,WithAlpha(UiGold,.75f));
        GlowDot(center.x,center.y,20.7f,UiMistDeep);
        GUI.DrawTexture(seal,trialStage.Crest);
        DrawStyledText(new Rect(top.x+66,top.y+6,81,27),NameOf(g.Island),textLeft,16,UiIvory,1);
        DrawStyledText(new Rect(top.x+66,top.y+32,87,24),BreezeTrial.Instrument(g.Island),textLeft,13,UiMuted,1);
        DrawStyledText(new Rect(x-108,top.y+4,216,33),g.Title,text,23,UiGold,1);
        DrawStyledText(new Rect(top.xMax-126,top.y+13,115,38),state,text,16,g.Done?UiGold:UiCeladon,1);

        // Thread the little brass ferrules onto a single cord. Empty and
        // seated pieces have distinct outlines even without colour cues.
        int count=g.Marks;
        float step=Min(33,190f/count),y=top.y+47;
        float half=Max(64,step*(count-1)*.5f+17);
        if(g.Island==6){
            Hairline(x-half,y,half-49);
            Hairline(x-26,y,52);
            Hairline(x+49,y,half-49);
        }else Hairline(x-half,y,half*2);
        DiamondDot(x-half,y,3,UiBorderGold,true);
        DiamondDot(x+half,y,3,UiBorderGold,true);
        for(int i=0;i<count;i++){
            bool filled=g.Marked(i);
            float u=x+step*(i-(count-1)*.5f);
            Color ink=g.Island==4 && g.Hearing && !g.Done?UiJade:UiGold;
            GlowDot(u,y,filled?5.9f:4.2f,filled?ink:WithAlpha(UiMuted,.79f));
            GlowDot(u,y,filled?4.7f:3.1f,UiMistDeep);
            if(filled)GlowDot(u,y,3.4f,ink);
        }
        if(g.Island==6){
            DrawStyledText(new Rect(x-49,y-12,23,22),"左",text,13,g.Marked(0)?UiGold:UiMuted,1);
            DrawStyledText(new Rect(x+26,y-12,23,22),"右",text,13,g.Marked(1)?UiGold:UiMuted,1);
        }
    }
    void DrawTrial(float w,float h){
        var g=trial;
        float x=w*.5f;
        TrialPlate(x);
        if(g.ForestRun && !g.Done){
            var destination=view.WorldToViewportPoint(g.Gates[g.Gate]);
            if(destination.z<=0 || destination.x<.03f || destination.x>.97f || destination.y<.05f || destination.y>.95f){
                bool left=Vector3.Dot(g.Gates[g.Gate]-p,view.transform.right)<0;
                var cue=new Rect(left?25:w-193,h*.47f,168,40);
                Pill(cue,.88f,UiMistDeep,UiBorderGold);
                DrawStyledText(cue,left?"‹  E 转向花环":"E 转向花环  ›",text,16,UiGold,1);
            }
        }
        var baseRect=g.Done?new Rect(x-399,h-87,798,61):new Rect(x-470,h-112,940,96);
        Card(baseRect,.91f,7,g.Done?UiBorderGold:UiBorderSoft,UiMistDeep);
        float half=g.Done?372:g.CanAsk?331:432;
        DrawStyledText(new Rect(x-half,baseRect.y+(g.Done?12:6),half*2,36),TrialHint(),text,18,
            g.Done?UiGold:g.Miss>0?new Color(1,.73f,.59f):UiIvory,1);
        if(g.Done)return;
        if(g.CanAsk && ActionButton(new Rect(baseRect.x+16,baseRect.y+8,107,31),"G  看一步",false,false,.94f,14))
            trialButton=Move.Hint;
        if(ActionButton(new Rect(baseRect.x+16,baseRect.y+49,107,34),"B  离开",false,false,.93f,14))trialBack=true;
        var skip=new Rect(baseRect.xMax-164,baseRect.y+51,144,29);
        DrawStyledText(skip,"长按 F 请风帮忙",text,14,UiMuted,1);
        if(g.Help>0)ProgressBar(new Rect(skip.x,skip.yMax+3,skip.width,4),g.Help,UiGold,1);
        void Button(float dx,float size,string name,Move move,bool primary=false){
            bool bell=g.Island==4 && move!=Move.Undo;
            int note=move==Move.Left?0:move==Move.Middle?1:2;
            bool lit=bell && g.Lit==note && g.Pulse>.025f;
            if(ActionButton(new Rect(x+dx-size*.5f,baseRect.y+47,size,37),name,primary,lit,
                bell && g.Hearing && !lit ? .69f : 1,15))trialButton=move;
        }
        void HelpText(float center,float width,string words)=>
            DrawStyledText(new Rect(x+center-width*.5f,baseRect.y+49,width,35),words,text,15,UiCeladon,1);
        switch(g.Island){
            case 0:
                HelpText(-98,411,FlightRules.Free(rain)?"WASD  移动    空格 / Shift  起落":"WASD  移动    Q  加速    空格 / Shift  升降");
                Button(184,148,"E  对准花环",Move.Use,true);break;
            case 1:
                Button(-186,148,"A  上一面",Move.Left);
                Button(0,153,"E  转动镜子",Move.Use,true);Button(186,148,"D  下一面",Move.Right);break;
            case 2:
                HelpText(-110,400,"A / D  或拖动鼠标左右移动");
                Button(116,172,"E  抛出火种",Move.Use,true);break;
            case 3:
                HelpText(-169,280,"A / D  或拖动鼠标移动");
                Button(36,142,"空格  跳起",Move.Undo);
                Button(201,148,"E  唤起阵风",Move.Use,true);break;
            case 4:
                Button(-235,108,"A  左",Move.Left);
                Button(-102,108,"S  中",Move.Middle);Button(31,108,"D  右",Move.Right);
                Button(203,173,"空格  重听",Move.Undo);break;
            case 5:
                Button(-247,114,"A  上一颗",Move.Left);Button(-102,114,"D  下一颗",Move.Right);
                Button(48,135,"E  连线",Move.Use,true);Button(212,144,"空格  退一步",Move.Undo);break;
            case 6:
                Button(-256,93,"A  左",Move.Left);Button(-152,93,"W  上",Move.Up);
                Button(-48,93,"S  下",Move.Down);Button(56,93,"D  右",Move.Right);
                Button(201,153,"空格  退一步",Move.Undo);break;
        }
    }
}
