using UnityEngine;
using static UnityEngine.Mathf;
using static DayPlan;

public sealed partial class IslandGame {
    bool showDays;
    int dayFocus;
    static Rect DayTab(float x,float y)=>new Rect(x+477,y-50,266,36);
    bool CanWait=>!room.Paired && !deep.Active && !aloft && !swimming && !sailing &&
        !ride.Active && !Visiting && !TalkingToLocal && !ritual.Talking && !ritual.Performing &&
        !ritual.Raising && !duel.Active && trial==null && transfer<0 && current>=0 && current<7;
    void TurnDayPage(){
        showDays=!showDays;
        if(showDays)dayFocus=current>=0 && current<7?current:0;
        PlayUiTone(.097f,showDays?1.11f:.91f);
    }
    void WaitUntil(int target){
        if(!CanWait || target<=villageTime)return;
        ownDay=villageTime=target%Cycle;
        newDayView=true;
        VillageLight();
        RememberDay();
        journalOpen=showDays=false;
        CloseSound(IslandSound.Fx.Paper,.12f);
        Say(Hour(target)+"    ·    "+IslandFolk.Names[dayFocus]+ "  "+Whereabouts(dayFocus));
    }
    int Appointment(int button){
        int today=FloorToInt(villageTime/Day)*Day;
        var j=Jobs[dayFocus];
        if(button==2)return NextHost(dayFocus,villageTime+10)-10;
        int target=today+(button==0?j.leave-2:button==1?j.leave+j.commute+4:button==3?j.home-j.commute-2:j.bed+2);
        return target>villageTime?target:target+Day;
    }
    bool DayKeys(){
        if(Input.GetKeyDown(KeyCode.V)){TurnDayPage();return true;}
        if(!showDays)return false;
        if(Input.GetKeyDown(KeyCode.UpArrow))dayFocus=(dayFocus+6)%7;
        if(Input.GetKeyDown(KeyCode.DownArrow))dayFocus=(dayFocus+1)%7;
        for(int i=0;i<7;i++)if(Input.GetKeyDown(KeyCode.Alpha1+i))dayFocus=i;
        if(Input.GetKeyDown(KeyCode.F) && CanLocateResident){showDays=false;SeekResident();}
        return true;
    }
    static string Status(int id,Moment m){
        string Name(int i)=>IslandFolk.Names[i];
        return m.state switch{
            State.Work=>Jobs[id].task,
            State.Out=>"走去工坊",
            State.Returning=>m.time<Jobs[id].lunch?"回家吃午饭":"收工回家",
            State.SettingOff=>"动身去找"+Name(m.visit.host),
            State.Away=>"在"+Name(m.visit.host)+"家做客",
            State.ComingBack=>"串门归来",
            State.Hosting=>m.Chat?"和"+Name(m.visit.guest)+"聊天":m.time<m.visit.start?
                "等"+Name(m.visit.guest)+"来":"送别"+Name(m.visit.guest),
            State.Sleeping=>"在家熟睡",
            State.Rising=>"起床梳洗",
            State.ToBed=>"准备就寝",
            _=>m.time<Jobs[id].leave?"在家备工":m.time<Jobs[id].back?"在家午休":"在家歇脚"
        };
    }
    string Whereabouts(int i){
        if(villagers!=null && villagers.Index==i && villagers.Sleeping && villagers.WaitingForBed && !newDayView)
            return "在等床榻空出来";
        if(villagers!=null && villagers.Index==i && villagers.Invited && !newDayView)
            return villagers.AtResidence?"在家招待你":"陪你回了工坊";
        return Status(i,new Moment(i,villageTime));
    }
    string ResidentHint(){
        string name=IslandFolk.Names[current];
        var m=villagers.Today;
        if(m.state==State.Rising)return name+"刚刚起床    ·    正在家里洗漱";
        if(villagers.Sleeping)return name+"在家休息    ·    "+Hour(Jobs[current].rise)+" 起床    ·    Tab 再按 V 查看作息";
        if(villagers.OffIsland || m.Travelling)return name+"去"+NameOf(m.visit.host)+"串门    ·    "+
            Hour(m.visit.end+Voyage)+" 回家";
        return name+" · "+Whereabouts(current)+"    沿光路走近，按 E 搭话";
    }

    static readonly string[] WaitTitles={"出门","开工","迎客","收工","熟睡"};
    string When(int t){
        int days=t/Day-(int)villageTime/Day;
        return (days==0?"今天":days==1?"明天":days+" 天后")+" "+Hour(t);
    }
    bool DayPage(float x,float y,float a){
        if(ActionButton(DayTab(x,y),Hour((int)villageTime)+(showDays?"     V   返回手记":"     V   村民作息"),false,showDays,a,16))
            TurnDayPage();
        if(!showDays)return false;
        float local=villageTime%Day;
        void Line(float l,float t,float w,string words,int size,Color ink)=>
            DrawStyledText(new Rect(x+l,y+t,w,28),words,textLeft,size,ink,a);
        Card(new Rect(x,y,628,464),.97f*a,15,UiBorderGold,UiMistDeep);
        Card(new Rect(x+642,y,578,464),.97f*a,15,UiBorderSoft,UiMistDeep);
        Line(29,19,160,"岛上人家",23,UiIvory);
        string light=local<300?"夜深":local<420?"破晓":local<690?"早间":local<810?"正午":
            local<1050?"午后":local<1170?"黄昏":"入夜";
        Line(190,19,200,light+"    ·    "+Hour((int)local),17,UiGold);
        Line(437,19,176,"1–7 或 ↑ ↓ 选人",14,UiMuted);
        Hairline(x+25,y+60,575);
        Line(32,68,240,"岛民            手艺",14,UiCeladon);
        Line(259,68,160,"住处",14,UiCeladon);
        Line(397,68,190,"此刻",14,UiCeladon);
        for(int i=0;i<7;i++){
            float top=104+i*48;
            var row=new Rect(x+16,y+top,596,43);
            bool focus=i==dayFocus;
            if(focus || row.Contains(Event.current.mousePosition))
                Card(row,.95f*a,8,focus?UiBorderGold:UiBorderSoft,UiMistCard);
            if(i==current)GlowDot(x+24,y+top+21,3,WithAlpha(UiGold,a));
            Line(34,top+7,90,IslandFolk.Names[i],17,focus?UiGold:UiIvory);
            Line(121,top+7,99,IslandFolk.Roles[i],15,UiMuted);
            Line(259,top+7,117,HearthMap.Cottages[i],16,UiIvory);
            Line(397,top+7,203,Whereabouts(i),16,UiCeladon);
            if(GUI.Button(row,GUIContent.none,GUIStyle.none)){
                dayFocus=i;PlayUiTone(.082f,1.04f);
            }
        }
        int id=dayFocus;
        var work=Jobs[id];
        var state=new Moment(id,villageTime);
        Line(673,19,204,IslandFolk.Names[id]+"的一天",22,UiGold);
        Line(886,19,292,NameOf(id)+"    ·    "+HearthMap.Cottages[id],17,UiCeladon);
        Hairline(x+673,y+60,515);
        void Mark(int n,int t,string label){
            float left=676+n%2*262,top=80+n/2*36;
            Line(left,top,75,Hour(t),17,UiGold);
            Line(left+78,top,167,label,16,UiIvory);
        }
        Mark(0,work.rise,"起床");Mark(1,work.leave,"出门上工");
        Mark(2,work.lunch,"回家午休");Mark(3,work.back,"午后出工");
        Mark(4,work.home,"到家");Mark(5,work.bed,"入睡");
        Hairline(x+673,y+203,515);
        int visit=NextHost(id,villageTime);
        var next=new Moment(id,visit%Cycle);
        string visitor=IslandFolk.Names[next.visit.guest];
        if(state.Chat)Line(675,218,510,"正和"+IslandFolk.Names[state.visit.guest]+"聊天    ·    "+Hour(state.visit.end)+" 道别",17,UiCeladon);
        else Line(675,218,510,"下次来客    "+When(visit)+"    "+visitor+"来串门",17,UiCeladon);
        var nextState=new Moment(id,((state.day+(state.change<state.time?1:0))*Day+state.change)%Cycle);
        string note=state.Abroad || state.Travelling?
            "去了"+NameOf(state.visit.host)+"的"+HearthMap.Cottages[state.visit.host]+"    ·    "+Hour(state.visit.end+Voyage)+" 回家":
            id==current && villagers!=null && villagers.Invited?"正与你同行":
            state.Chat?"下一位客人    "+When(visit)+"    "+visitor:
            "接下来    "+Hour(state.change)+"    "+Status(id,nextState);
        Line(675,253,512,note,15,UiMuted);
        Hairline(x+673,y+295,515);
        if(CanWait){
            Line(675,311,510,"原地等到",18,UiIvory);
            for(int i=0;i<5;i++){
                float left=668+i*105;
                int t=Appointment(i);
                if(ActionButton(new Rect(x+left,y+354,98,38),WaitTitles[i],i==2,false,a,16))WaitUntil(t);
                DrawStyledText(new Rect(x+left-4,y+399,106,24),When(t),text,13,UiMuted,a);
            }
        }else{
            Line(674,342,500,room.Paired?"同行时跟随房主的时钟":"独自回到岛上时，可以原地等候",17,UiMuted);
        }
        Card(new Rect(x,y+478,1220,49),.95f*a,10,UiBorderSoft,UiMistDeep);
        Line(26,488,706,"等候只改变村民的作息和天色，不会推进主线或作物生长。",15,UiMuted);
        if(CanLocateResident && ActionButton(new Rect(x+755,y+486,210,33),
            FindingResident?"F   收起寻人":"F   本岛 · 找"+IslandFolk.Names[current],false,false,a,15)){
            showDays=false;SeekResident();
        }
        if(ActionButton(new Rect(x+986,y+486,207,33),"Tab / Esc  收起",false,false,a,15))
            journalOpen=showDays=false;
        return true;
    }
    void DrawVillageLife(float w){
        if(current<0 || current>=7 || hearths==null || villagers?.Actor==null ||
            villagers.Index!=current || !TownSquare)return;
        var yard=hearths.addresses[current];
        if(yard==null)return;
        var q=yard.origin.InverseTransformPoint(p);
        if(Abs(q.x)<3.3f && Abs(q.y)<3.4f && q.z> -5.15f && q.z<2.43f && Time.time>=toastEnd){
            string name=yard.name;
            if(!villagers.AtResidence || villagers.Sleeping)name+="    ·    "+Whereabouts(current);
            else if(villagers.Chatting)name+="    ·    "+IslandFolk.Names[villagers.Today.visit.guest]+"来访";
            float span=Max(246,MeasureWidth(name,text,16)+48);
            var card=new Rect((w-span)*.5f,87,span,34);
            Pill(card,.9f,UiMistDeep,UiBorderGold);
            DrawStyledText(card,name,text,16,UiIvory,1);
        }
        var waiting=villagers.WaitingForRoom;
        bool blocked=!villagers.Chatting && waiting!=null && DayWalk.Crowded(waiting.Foot,p,1.72f);
        if(!blocked && (!villagers.Chatting || villagers.Speaker<0))return;
        var person=blocked?waiting:villagers.Speaker==current?villagers.Actor:villagers.Guest;
        var phrase=blocked?"借过一下，谢谢你。":villagers.Said;
        int speaker=person==villagers.Actor?current:villagers.Today.visit.guest;
        var origin=person.Face;
        float distance=(origin-view.transform.position).magnitude;
        if(distance>12 || Physics.Linecast(view.transform.position,origin,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore))return;
        var point=view.WorldToViewportPoint(origin);
        if(point.z<.07f || point.x<0 || point.x>1 || point.y<0 || point.y>1)return;
        float h=w*Screen.height/Screen.width;
        float alpha=blocked?1:SmoothStep(0,1,Min(villagers.PhraseAge*6,(4-villagers.PhraseAge)*4))*InverseLerp(12,8,distance);
        float spanX=Max(206,MeasureWidth(phrase,textLeft,17)+40);
        float cx=Clamp(point.x*w,spanX*.5f+17,w-17-spanX*.5f);
        float top=(1-point.y)*h-131;
        if(top<128)top=(1-point.y)*h+49;
        top=Clamp(top,128,h-200);
        var box=new Rect(cx-spanX*.5f,top,spanX,70);
        Card(box,.91f*alpha,12,UiBorderGold,UiMistDeep);
        DrawStyledText(new Rect(box.x+18,top+6,spanX-36,23),IslandFolk.Names[speaker],textLeft,14,UiGold,alpha);
        DrawStyledText(new Rect(box.x+18,top+28,spanX-36,32),phrase,textLeft,17,UiIvory,alpha);
    }
}
