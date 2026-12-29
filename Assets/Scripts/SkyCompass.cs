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
        if(tag.yMax>144 && tag.xMax>w-361 && tag.y<310)return;
        Pill(tag,.81f,UiMistDeep,WithAlpha(hue,.67f));
        SkyText(tag.x,tag.y,tag.width,tag.height,label,14,hue,true);
    }
    void DrawSkyGuide(float w,float h){
        bool live=skyTrip.Active;
        if(!live && skyTrip.Id>=0 && clock<skyResultUntil){
            var done=new Rect(w*.5f-208,101,416,92);
            Card(done,.92f,15,UiBorderGold);
            string medal=skyTrip.Race && skyTrip.Result<=SkyJourney.gold[skyTrip.Id]?"    ·    金羽":"";
            SkyText(done.x,done.y+7,416,36,SkyJourney.Name(skyTrip.Id)+(skyTrip.Race?"    完赛":"    鱼群已归庭")+medal,21,UiGold,true);
            string score=skyTrip.Race?SkyJourney.TimeText(skyTrip.Result)+(skyTrip.Record?"    个人最佳":""):"三尾小锦鲤已安家";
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
        var panelBox=new Rect(right-300,top,300,live?147:86);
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
        if(ride.Seated && skyTrip.Race && skyTrip.Centered && skyTrip.Since<.81f)
            route="正中风心    ·    E 已就绪";
        SkyText(x,top+108,278,27,route,14,UiCeladon);
        string next=!skyTrip.Race?skyTrip.AtHome?"花心":"小锦鲤":behind?"门前":skyTrip.Step==0?"起点":"风弦门";
        SkyBeacon(w,h,q,next+"   "+CeilToInt(diff.magnitude)+" 米",skyTrip.Race?UiGold:UiCeladon);
    }
}
