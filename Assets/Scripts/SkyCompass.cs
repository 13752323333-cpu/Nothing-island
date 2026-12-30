using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class IslandGame {
    void SkyBeacon(float w,float h,Vector3 target,string label,Color hue){
        var point=view.WorldToViewportPoint(target);
        float x=point.x*w,y=(1-point.y)*h;
        if(point.z<=.1f || x<110 || x>w-110 || y<123 || y>h-142)return;
        float d=Vector3.Distance(p,target);
        if(d<(skyTrip.Race?13:SkyJourney.CallRange))return;
        float r=Clamp(4+130/d,5,10);
        GUI.DrawTexture(new Rect(x-r,y-r,r*2,r*2),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,
            hue,1.9f,r);
        var tag=new Rect(x-73,y-51,146,28);
        if(tag.yMax>144 && tag.xMax>w-361 && tag.y<(skyTrip.Race?411:310))return;
        Pill(tag,.81f,UiMistDeep,WithAlpha(hue,.67f));
        SkyText(tag.x,tag.y,tag.width,tag.height,label,14,hue,true);
    }
    static string FlightGap(int delta)=>delta==0?"持平":(delta<0?"快 ":"慢 ")+(Abs(delta)*.01f).ToString("0.00")+" 秒";
    void RaceFinish(float w){
        var r=new Rect(w*.5f-243,101,486,CanRetryRace?162:132);
        Card(r,.94f,15,UiBorderGold);
        int id=skyTrip.Id,score=skyTrip.Result;
        int target=SkyJourney.gold[id],best=skyTrip.PriorBest;
        bool gold=score<=target;
        SkyText(r.x,r.y+6,r.width,31,SkyJourney.Name(id)+(gold?"   ·   金羽":"   ·   完赛")+
            (skyTrip.Record?"   ·   个人最佳":""),19,UiGold,true);
        string delta=best>0?"比上次最佳"+FlightGap(score-best):"首次完赛";
        SkyText(r.x,r.y+37,r.width,30,SkyJourney.TimeText(score)+"    "+delta,17,UiIvory,true);
        var bar=new Rect(r.x+28,r.y+74,r.width-56,5);
        float total=Max(Max(target,best),score)*1.05f;
        ProgressBar(bar,score/total,gold?UiGold:UiCeladon,1);
        for(int i=0;i<2;i++){
            int value=i==0?target:best;
            if(value<=0)continue;
            GlowDot(bar.x+bar.width*value/total,bar.center.y,i==0?5:3,i==0?UiGold:UiIvory);
        }
        string gift=dew.SkyOwed(id)?"雨露待领 · K":skyTrip.Reward>0?"雨露 +"+skyTrip.Reward:"最佳连奏 "+skyTrip.Longest;
        string gap=gold?"金羽达成":"距金羽差 "+((score-target)*.01f).ToString("0.00")+" 秒";
        SkyText(r.x,r.y+87,r.width,27,gap+"     ·     "+gift,15,UiCeladon,true);
        if(CanRetryRace)SkyText(r.x,r.y+117,r.width,31,"退格键   再飞一次        K   选航线",15,UiGold,true);
    }
    void DrawWind(float x,float y){
        bool running=skyTrip.Rush>0;
        float span=running?skyTrip.Rush:skyTrip.Potential;
        bool final=skyTrip.Step+1==SkyJourney.Stops(skyTrip.Id);
        string power=running?Sails[(int)skyTrip.Trim]+"  "+span.ToString("0.0")+" 秒":
            span>0?"Z   "+Sails[(int)skyTrip.Trim]+"  "+span.ToString("0.0")+" 秒":
            final?"终门在前":skyTrip.Dropped && skyTrip.Since<1.4f?"风羽散去":"青心 +1   金环 +2";
        SkyText(x,y,158,26,power,14,running || span>0?UiGold:UiCeladon);
        for(int i=0;i<SkyJourney.MaxFeathers;i++){
            bool got=i<skyTrip.Feathers;
            float at=x+173+i*24;
            float beat=got && skyTrip.Since<.45f?Sin(skyTrip.Since*PI/.45f):0;
            var c=got?UiGold:UiBorderSoft;
            GlowDot(at,y+13,got?6+2*beat:5,WithAlpha(c,got?.32f:.61f));
            SkyStroke(new Vector2(at-4,y+18),new Vector2(at+4,y+8),got?4:2,c);
            if(got)SkyStroke(new Vector2(at-4,y+15),new Vector2(at-4,y+10),2,c);
        }
        if(running)ProgressBar(new Rect(x,y+27,267,3),span/skyTrip.Span,UiGold,1);
        bool delta=skyTrip.LiveDiff || skyTrip.HasSplit;
        string info=delta?(skyTrip.LiveDiff?"留影  ":"分段  ")+FlightGap(skyTrip.Diff):
            (skyTrip.PriorBest>0?"最佳  "+SkyJourney.TimeText(skyTrip.PriorBest):"金羽  "+SkyJourney.TimeText(SkyJourney.gold[skyTrip.Id]));
        SkyText(x,y+32,186,25,info,14,delta && skyTrip.Diff>0?UiCoral:UiCeladon);
        SkyText(x+177,y+32,98,25,"退格键重试",13,UiMuted,true);
    }
    void DrawSkyGuide(float w,float h){
        bool live=skyTrip.Active;
        if(!live && skyTrip.Id>=0 && clock<skyResultUntil){
            if(skyTrip.Race){RaceFinish(w);return;}
            var done=new Rect(w*.5f-208,101,416,92);
            Card(done,.92f,15,UiBorderGold);
            SkyText(done.x,done.y+7,416,36,SkyJourney.Name(skyTrip.Id)+"    鱼群已归庭",21,UiGold,true);
            const string score="三尾小锦鲤已安家";
            SkyText(done.x,done.y+47,416,32,score+(dew.SkyOwed(skyTrip.Id)?"    雨露待领 · K":skyTrip.Reward>0?"    雨露 +"+skyTrip.Reward:"    K 再选一程"),16,UiIvory,true);
            return;
        }
        if(!ride.Active && !live){
            if(!aloft && NearbySteed(-1,out _)>=0){
                var near=new Rect(w*.5f-156,115,312,39);
                Pill(near,.86f,UiMistDeep,UiBorderGold);
                SkyText(near.x,near.y,312,39,"云锦鲤在身边    ·    按 G 骑乘",16,UiGold,true);
            }
            return;
        }
        float right=w-26,top=158;
        var panelBox=new Rect(right-300,top,300,live?skyTrip.Race && ride.Seated?208:147:86);
        Card(panelBox,.825f,13,UiBorderSoft);
        float x=panelBox.x+15;
        string species=ride.Active?CloudSaddle.Name(ride.Index):"尚未骑乘";
        string text=ride.Active?ride.Seated?(ride.FreeHelm?RoundToInt(travelSpeed)+" 米/秒":"随行观光"):"正飞向伙伴":"G 就近骑乘";
        SkyText(x,top+5,177,32,species+"   ·   "+text,15,UiIvory);
        if(ActionButton(new Rect(right-98,top+7,88,28),"K  行记",false,false,.94f,14)){OpenSkyPage();return;}
        bool reply=live && !skyTrip.Race && skyTrip.Responds(p,clock);
        string skill=reply?(skyTrip.AtHome?"E   送归花庭":"E   呼唤小锦鲤"):
            ride.Fish?"E   跃云":"E   长风";
        float cool=ride.reins.Cool;
        string detail=ride.Seated?skill+(cool>.02f && !reply?"    "+CeilToInt(cool)+" 秒":""):
            ride.Active?"G   取消靠近":"骑乘后继续";
        SkyText(x,top+37,171,26,detail,14,reply?UiGold:UiCeladon);
        SkyText(right-125,top+37,114,26,"海拔 "+RoundToInt(p.y)+" 米",14,UiMuted,true);
        float amount=reply?1:1-Clamp01(cool/SkyReins.Recovery);
        var bar=new Rect(x,top+69,270,2);
        GUI.DrawTexture(bar,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,UiBorderSoft,0,1);
        bar.width*=amount;
        if(bar.width>0)GUI.DrawTexture(bar,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,reply?UiGold:UiJade,0,1);
        if(!live)return;
        string tally=skyTrip.Step+" / "+(skyTrip.Race?SkyJourney.Stops(skyTrip.Id):3);
        string title=SkyJourney.Name(skyTrip.Id)+"    "+tally;
        SkyText(x,top+77,176,29,title,16,UiGold);
        SkyText(right-123,top+77,114,29,skyTrip.Race?(skyTrip.Step==0?"等待起跑":SkyJourney.TimeText(skyTrip.Hundredths)):
            skyTrip.AtHome?"送回花庭":"寻找小锦鲤",14,UiIvory,true);
        var q=SkyHelm.Line(skyTrip,p,clock,out bool behind);
        var diff=q-p;
        float offset=DeltaAngle(yaw,Atan2(diff.x,diff.z)*Rad2Deg);
        string turn=Abs(offset)<10?"前方":(offset<0?"左转 ":"右转 ")+RoundToInt(Abs(offset))+"°";
        string height=Abs(diff.y)<4?"平飞":(diff.y>0?"升 ":"降 ")+RoundToInt(Abs(diff.y))+" 米";
        string route=reply?(skyTrip.AtHome?"按 E 送归    ·    到达花庭":"按 E 呼唤    ·    小锦鲤在等你"):
            turn+"    "+height+"    "+(behind?"绕至门前":"按住 F 循风");
        if(ride.Seated && skyTrip.Race){
            DrawWind(x,top+139);
            if(skyTrip.Since<.92f && skyTrip.Streak>0)
                route=(skyTrip.Eddy?"金环双羽":"风心回满绝技")+"    ·    "+skyTrip.Streak+" 连奏";
        }
        SkyText(x,top+108,278,27,route,14,UiCeladon);
        string next=!skyTrip.Race?skyTrip.AtHome?"花心":"小锦鲤":behind?"门前":skyTrip.Step==0?"起点":"风弦门";
        SkyBeacon(w,h,q,next+"   "+CeilToInt(diff.magnitude)+" 米",skyTrip.Race?UiGold:UiCeladon);
    }
}
