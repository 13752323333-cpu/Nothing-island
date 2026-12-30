using UnityEngine;
using static UnityEngine.Mathf;
using static EchoPassage;

public sealed partial class IslandGame {
    long postedCycle;
    string nextCircuit;
    bool EchoWeek(Rect frame){
        long week=EchoPassage.Now;
        if(week!=postedCycle || string.IsNullOrEmpty(nextCircuit)){
            var change=System.DateTimeOffset.FromUnixTimeSeconds(NextMonday(week)).ToLocalTime();
            nextCircuit=change.ToString("MM/dd HH:mm",System.Globalization.CultureInfo.InvariantCulture);
            postedCycle=week;
        }
        string tally="洞窟 "+dew.VaultCount+" / "+EchoPassage.Count+"     "+nextCircuit+" 更新推荐";
        DewText(frame.x+179,frame.y+369,293,tally,14,UiCeladon);
        int id=Featured(week);
        string note=NameOf(id/2)+" · "+Title(id)+(dew.vaultWeek>=week?"  已领":"  +"+WeeklyGift);
        var btn=new Rect(frame.x+125,frame.y+6,287,35);
        if(!ActionButton(btn,"本周推荐   "+note,false,id==Id(bookIsland,bookBox) && bookBox>=3,1,14))return false;
        SelectCacheShore(id/2);bookBox=3+id%2;
        return true;
    }
    void EchoGuide(float x,float y){
        int id=Id(bookIsland,bookBox);
        int gift=dew.VaultValue(id,EchoPassage.Now);
        string prize=gift switch {
            FirstGift+WeeklyGift=>"首通 +"+FirstGift+"   本周 +"+WeeklyGift,
            FirstGift=>"首通 +"+FirstGift,
            WeeklyGift=>"本周 +"+WeeklyGift,
            _=>"已通关"
        };
        DewText(x+4,y+158,300,Title(id)+"   ·   "+prize,17,UiCeladon);
        bool seen=(dew.foundBoxes[bookIsland]&(1<<bookBox))!=0;
        if(!seen){
            DewText(x+4,y+195,302,"打开宝箱后，在箱前按 E 深入。",15,UiIvory);
            DewText(x+4,y+227,302,"常驻副本  ·  三盏灯与一颗花心",14,UiMuted);
        }else{
            var btn=new Rect(x,y+206,307,47);
            if(ActionButton(btn,dew.VaultClear(id)?"重游洞窟":"深入洞窟",false,true))RequestEcho(id);
        }
    }
    void EchoUI(float w,float h){
        var v=echoVisit;
        if(v==null){
            if(hidden || !DewReady || !ByCaches)return;
            int id=VaultDoor();
            if(id>=0 && ActionButton(new Rect(w*.5f-148,h-163,296,47),"E    深入"+Title(id),true))RequestEcho(id);
            return;
        }
        if(v.cave!=null && !v.returning){
            var plan=v.plan;
            int stage=plan.Stage;
            int close=plan.Nearest(v.pilot.Local);
            bool done=plan.Done;
            var frame=new Rect(25,25,328,121);
            Card(frame,.84f,13,UiBorderSoft);
            LabelColored(new Rect(47,34,272,32),NameOf(plan.Bank)+"    /    "+Title(plan.id),19,UiGold,1,brushLeft);
            string goal=stage<Chambers?Hall(stage)+"    寻找"+Stars(plan.Wanted(stage))+"灯":done?
                "花心已开"+(plan.Award>0?"    雨露 +"+plan.Award:"    已通关"):"三盏灯已亮    唤醒花心";
            LabelColored(new Rect(47,68,279,33),goal,17,UiIvory,1,brushLeft);
            for(int i=0;i<Chambers;i++){
                Color c=stage>i?UiGold:stage==i?UiCeladon:UiBorderSoft;
                GUI.DrawTexture(new Rect(47+i*96,118,88,5),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,0,3);
            }
            if(ActionButton(new Rect(w-178,27,152,42),"R   返回岛上"))v.leave=true;
            if(!done && close<0){
                var goalPos=EchoGrotto.Origin+plan.Goal;
                var local=view.transform.InverseTransformDirection(goalPos-v.pilot.motor.Feet);
                float bearing=Atan2(local.x,local.z)*Rad2Deg;
                int distance=CeilToInt((goalPos-v.pilot.motor.Feet).magnitude);
                if(distance>12 || stage==Chambers){
                    float x=w*.5f+Clamp(bearing/56,-1,1)*w*.162f;
                    var at=new Rect(x-76,33,152,37);
                    Card(at,.67f,18,UiBorderSoft);
                    string target=Hall(stage)+"   "+distance+" 米";
                    LabelColored(at,bearing>38?target+"  ›":bearing< -38?"‹  "+target:target,15,UiIvory);
                }
            }
            if(close>=0){
                string tap=close==Heart?"唤醒花心":"触碰"+Stars(plan.Mark(close))+"灯";
                if(ActionButton(new Rect(w*.5f-134,h-131,268,48),"E    "+tap,true))v.press=true;
            }
            if(v.age<v.noticeUntil){
                var toast=new Rect(w*.5f-238,h-196,476,43);
                Card(toast,.78f,20,UiBorderSoft);
                LabelColored(toast,v.note,17,UiGold);
            }
            var keys=new Rect(w*.5f-283,h-61,566,36);
            Card(keys,.67f,18,UiBorderSoft);
            float approach=plan.WindDoor-v.pilot.Local.z;
            bool breeze=plan.HasWind && approach>=-1 && approach<19;
            string controls=v.pilot.Drifting?"沿溪借风    ·    松开 F 或按 Shift 退出":
                v.pilot.Catchable?"风环已回应    ·    按住 F 借风飞往"+Hall(stage):
                breeze?"空格升起，飞入羽翼风环后按住 F 借风    ·    也可以沿溪步行":
                "WASD  步行     Q  跑步 / 加速     空格 / Shift  起落     E  共鸣     F8  拍照";
            LabelColored(keys,controls,15,v.pilot.Catchable || v.pilot.Drifting?UiGold:UiIvory);
        }
        if(v.veil>0)GUI.DrawTexture(new Rect(0,0,w,h),Texture2D.whiteTexture,
            ScaleMode.StretchToFill,true,0,new Color(.031f,.089f,.122f,SmoothStep(0,1,v.veil)),0,0);
    }
}
