using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class IslandGame {
    static readonly string[] DewTabs={"七岛来信","树冠小屋","动物伙伴","寻迹巡游","雨露工坊","花草笺","净墨录"};
    static readonly string[] DewGifts={"兔子窝","回信树","花灯笼与渡船","叶秋千","星光伞","观星镜与鲸群","相片架"};
    static readonly string[] DewIntro={
        "一阵雷响过，草窝又湿了。两只兔子一直抬头望着树梢。","信纸吸饱了水，边角冒出一粒嫩绿的芽。",
        "守灯人把手里的碗放下。他说，旧船还有最后一处要修。","雏鸟已经长出飞羽，三只小脑袋一起探过窝沿。",
        "约好明天见的人带来了两把伞。只差一场星雨。","小雀唱完两句，朝深潭歪了歪头。",
        "帘子后面递出一只小画框。它想看看，门外有什么。"
    };
    static readonly string[] DewFriends={
        "雷声响起时，它会把耳朵藏在你身边。","它把第一片新叶留在角上，带着走了很远。","两岸的灯一亮，小狐狸就沿着水面找你。",
        "它终于学会逆风飞行，还是喜欢停在你的肩头。","一对金眼睛，能在月亮出来前找到星星。","离开大海后，小鲸在风里学会了游泳。","隔着帘子，也能看见一点一明一暗的蓝。"
    };
    int dewTab,chapter,petChoice,plotChoice,pieceChoice,pieceTurn,styleChoice,landmark,confirmBuy=-1;
    string dewNotice;
    float fitYaw,noticeUntil;
    bool fullLook,showEquipped,jewelOnly;
    void TurnJewel(){
        jewelOnly=!jewelOnly;fullLook=false;fitYaw=0;
    }
    void ChangeDistance(){
        if(jewelOnly)TurnJewel();
        fullLook=!fullLook;
    }
    void OpenDew(int tab=-1){
        if(!CanForage || sailing || !FreeToVisit && tab!=5)return;
        dewOpen=true;velocity=Vector3.zero;travelSpeed=up=0;holdDew=0;
        uiClickE=uiClickF=uiWantReturn=uiWantCross=false;
        SwitchDew(tab<0?(tracking<0 && !OnDeck?CachePage:dewTab):tab);
        PlayUiTone();
    }
    void CloseDew(){
        dewOpen=false;confirmBuy=-1;fitting?.Hide();
        // Closing the map and interacting in the world must be separate taps.
        noHuntFrame=Time.frameCount;pressedHunt=clickedHunt=default;
        if(craft.terrace)craft.Layout(dew);
        PlayUiTone(.1f,.96f);
    }
    void SwitchDew(int tab){
        dewTab=tab;confirmBuy=-1;dewNotice=null;fitYaw=0;showEquipped=fullLook=jewelOnly=readingAlbum=false;photoChoice=-1;
        if(tab==1)PickPlot(plotChoice);
        else if(craft.terrace)craft.Layout(dew);
        if(tab==5)StartHerbPage();
        if(tab==CachePage)OpenCachePage();
    }
    void PickPlot(int i){
        plotChoice=i;pieceChoice=dew.garden[i];pieceTurn=dew.turn[i];confirmBuy=-1;
        TryLayout();
    }
    void PreviewPlot(int i){
        plotChoice=i;confirmBuy=-1;TryLayout();
    }
    void TryLayout(){if(OnDeck)craft.Layout(dew,plotChoice,pieceChoice,pieceTurn);}
    void TerraceView(ref Vector3 eye,ref Vector3 focus){
        focus=craft.Home+new Vector3(5.26f,.52f,0);
        eye=focus+new Vector3(0,12.9f,-12.6f);
        view.fieldOfView=56;
    }
    void Notice(string note){
        dewNotice=note;noticeUntil=Time.unscaledTime+3.6f;
        PlayUiTone(.18f,1.29f);
    }
    bool Pay(int id){
        if(dew.Has(id))return true;
        if(dew.dew<DewLedger.Cost(id)){Notice("雨露不足");return false;}
        if(confirmBuy!=id){confirmBuy=id;return false;}
        confirmBuy=-1;
        return dew.Purchase(id);
    }
    string BuyLabel(int id,string actual)=>dew.Has(id)?actual:
        (confirmBuy==id?"确认兑换  ·  ":"兑换  ·  ")+DewLedger.Cost(id)+" 雨露";
    void DewAction(){
        switch(dewTab){
            case 0:
                if(dew.Finished(chapter)){CloseDew();Return(chapter);}
                else FollowDew(chapter);
                break;
            case 1:
                if(!OnDeck){GoTerrace();break;}
                if(!Pay(12+pieceChoice))break;
                int reward=dew.Arrange(plotChoice,pieceChoice,pieceTurn);
                CloseSound(IslandSound.Fx.Bark,.38f,.81f);
                dew.Save();TryLayout();
                Notice((pieceChoice==0?"已收起":"已摆放"+DewLedger.Furniture[pieceChoice])+(reward>0?"    雨露 +"+reward:""));
                break;
            case 2:
                if(dew.Call(petChoice)){
                    CloseSound(Companion(petChoice),.38f);
                    dew.Save();
                    Notice(dew.active<0?"它在家里等你。":DewLedger.Animals[petChoice]+" 来到你身边了。");
                }
                break;
            case 3:
                FollowDew(landmark<0?WeatherTrail:ChartTrail+landmark);
                break;
            case CachePage:CacheAction();break;
            case 5:HerbAction();break;
            case 6:CloseDew();inkRequest=true;break;
            case 4:
                if(!Pay(styleChoice) || !dew.Wear(styleChoice))break;
                if(jewelOnly)TurnJewel();
                CloseSound(styleChoice<6?IslandSound.Fx.Keys:IslandSound.Fx.Cloth,.31f);
                showEquipped=dew.worn[styleChoice/3]<0;
                dew.Save();Notice((showEquipped?"已取下 ":"已穿戴 ")+DewLedger.Clothes[styleChoice]);break;
        }
    }
    void DewKeys(){
        if(FreeToVisit)for(int i=0;i<DewTabs.Length;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i)))SwitchDew(i);
        if(FreeToVisit && Input.GetKeyDown(KeyCode.T))SwitchDew(CachePage);
        if(readingAlbum){
            if(Input.GetKeyDown(KeyCode.Return)){if(photoChoice<0)readingAlbum=false;else photoChoice=-1;}
            return;
        }
        int dx=Input.GetKeyDown(KeyCode.RightArrow)?1:Input.GetKeyDown(KeyCode.LeftArrow)?-1:0;
        int dy=Input.GetKeyDown(KeyCode.DownArrow)?1:Input.GetKeyDown(KeyCode.UpArrow)?-1:0;
        if(dx!=0 || dy!=0){
            confirmBuy=-1;
            switch(dewTab){
                case 0:chapter=(chapter+dy+dx+7)%7;break;
                case 1:
                    if(dy!=0)PreviewPlot((plotChoice+dy+8)%8);
                    pieceChoice=(pieceChoice+dx+12)%12;TryLayout();break;
                case 2:petChoice=(petChoice+dy+dx+7)%7;break;
                case 3:landmark=(landmark+dy+dx+20)%19-1;break;
                case 5:MoveHerbSelection(dx,dy);break;
                case CachePage:
                    if(dy!=0)SelectCacheShore(bookIsland+dy);
                    if(dx!=0)bookBox=(bookBox+dx+DewLedger.CacheCount)%DewLedger.CacheCount;
                    break;
                case 4:SelectStyle((styleChoice+dx+dy*3+12)%12);break;
            }
            PlayUiTone(.09f);
        }
        if(Input.GetKeyDown(KeyCode.R)){
            if(dewTab==1){pieceTurn=(pieceTurn+1)%4;TryLayout();}
            if(dewTab==4)ChangeDistance();
            if(dewTab==5){searchRim=!searchRim;herbRow=0;confirmBuy=-1;}
        }
        if(dewTab==4 && styleChoice<6 && Input.GetKeyDown(KeyCode.F))TurnJewel();
        if(dewTab==4 || dewTab==5)fitYaw+=Axis(KeyCode.D,KeyCode.A)*Time.unscaledDeltaTime*84;
        if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter) ||
            dewTab==CachePage && Input.GetKeyDown(KeyCode.Z))DewAction();
    }
    void DewHud(float w,float h){
        bool full=FreeToVisit;
        float top=traceReturn || !full || WildWalk || MailRun || deep.Charting?152:96;
        if(CacheHud(top,full))return;
        var label=new Rect(26,top,224,36);
        if(full){
            if(ActionButton(label,"M   手记     雨露 "+dew.dew,false,false,.93f,15,!sailing))OpenDew();
        }else if(grove.Island>=0 || tracking>=DewLedger.HerbTrail){
            if(ActionButton(label,"U   花草     雨露 "+dew.dew,false,false,.89f,15))OpenDew(5);
        }else return;
        if(!sailing)HerbPrompt(top,full);
        if(sailing){
            var help=new Rect(w*.5f-161,h-72,322,42);
            Pill(help,.9f);
            Label(help,"WASD 划船      空格 下船      R 回岸",15);
        }
        string info=null,detail=null;
        int mark=NearbyMark();
        if(!full && tracking<DewLedger.HerbTrail)return;
        if(tracking>=0){
            var g=TaskGoal(tracking);
            info=TravelHint(g,out var point);
            Vector3 gap=point-p;
            if(Within(g))detail=holdDew>0?"保持  "+RoundToInt(holdDew*100)+" %":"已抵达    ·    "+RegionName(g);
            else if(gap.sqrMagnitude>.01f){
                int turn=RoundToInt(DeltaAngle(yaw,Atan2(gap.x,gap.z)*Rad2Deg));
                string side=Abs(turn)<10?"前方":(turn<0?"左转 ":"右转 ")+Abs(turn)+"°";
                detail=side+"   "+RoundToInt(gap.magnitude)+" m"+(Abs(gap.y)<3?"":(gap.y>0?"   上升 ":"   下降 ")+RoundToInt(Abs(gap.y))+" m");
                var at=view.WorldToViewportPoint(point+Vector3.up*.55f);
                if(at.z>0 && at.x>.08f && at.x<.91f && at.y>.19f && at.y<.81f){
                    GlowDot(w*at.x,h*(1-at.y),11,WithAlpha(UiGold,.38f));
                    GlowDot(w*at.x,h*(1-at.y),5,UiGold);
                }
            }else detail=full?"可直接随风去下一座岛":"U 可切换本岛委托";
            if(!Within(g) && !sailing && info[0]!='Y' && gap.sqrMagnitude>.01f)info+="   ·   Y 转向";
        }else if(OnDeck){
            int plot=NearestPlot();
            int k=plot<0?0:dew.garden[plot];
            info=k==1?"V 浇水 · 苔花圃 "+dew.harvest+" / 3":k==2?"V 敲响竹风铃":k==3 || k==8?"V 休息":k==7?"V 翻阅来信":k==11?"V 看六岛相册":"V 布置小屋";
        }else if(dew.Finished(2) && NearSkiff && !sailing)info="V 登上小船";
        else if(mark>=0 && (dew.circuit&(1<<mark))==0){
            info="E 寻迹 · "+DewSiteName(mark)+(dew.Marked(mark)?"":"  +"+DewLedger.First(mark));
        }
        else if(dew.active>=0 && (dew.stamps&(1<<dew.active))==0 && dew.bond[dew.active]<6)info="N 亲近 · "+DewLedger.Animals[dew.active];
        else if(dew.gathered<3 && InDewRegion(WeatherGoal()))info="寻光滴 · "+DewLedger.Events[dew.weather]+" "+dew.gathered+" / 3";
        if(info==null)return;
        var rect=new Rect(26,top+43,Max(268,MeasureWidth(info,textLeft,15)+34),detail==null?38:67);
        Card(rect,.81f,12,UiBorderGold);
        LabelColored(new Rect(rect.x+14,rect.y+3,rect.width-26,31),info,15,UiGold,1,textLeft);
        if(detail!=null)LabelColored(new Rect(rect.x+14,rect.y+29,242,29),detail,14,UiCeladon,1,textLeft);
        if(holdDew>0)ProgressBar(new Rect(rect.x+12,rect.yMax-8,244,4),holdDew,UiGold);
    }
    void DewText(float x,float y,float width,string s,int size=16,Color? color=null,float height=32){
        LabelColored(new Rect(x,y,width,height),s,size,color??UiIvory,1,textLeft);
    }
    void DewCopy(float x,float y,float width,float height,string s,int size=17){
        LabelColored(new Rect(x,y,width,height),s,size,UiCeladon,1,prose);
    }
    void DrawDewBook(float w,float h){
        bool live=dewTab==1 && OnDeck;
        float width=live?462:1060,x=live?w-490:(w-width)/2,y=(h-612)/2;
        if(!live)GUI.DrawTexture(new Rect(0,0,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,new Color(.01f,.055f,.09f,.54f),0,0);
        Card(new Rect(x,y,width,612),.975f,23,UiBorderSoft);
        bool full=FreeToVisit;
        DewText(x+30,y+14,214,live?"树冠小屋":full?"雨 后 手 记":"花 草 笺",24);
        DewText(x+width-248,y+14,150,"雨露    "+dew.dew,19,UiGold);
        if(ActionButton(new Rect(x+width-93,y+13,70,34),"关闭",fontSize:15)){CloseDew();return;}
        if(!full)DewText(x+30,y+58,976,"Z 采摘    2 分钟长好",16,UiCeladon);
        else for(int column=0;column<=DewTabs.Length;column++){
            float step=(width-48)/(DewTabs.Length+1);
            int i=column==0?CachePage:column-1;
            string title=i switch{
                CachePage=>"寻珍",0=>"来信",1=>"小屋",2=>"伙伴",3=>"巡游",4=>"工坊",5=>"花草",_=>DewTabs[i]
            };
            string key=column==0?"T":column.ToString();
            if(TabButton(new Rect(x+24+column*step,y+60,step,39),live?title.Substring(title.Length-2):key+"   "+title,dewTab==i)){
                if(i!=dewTab){SwitchDew(i);return;}
            }
        }
        Hairline(x+24,y+102,width-48);
        float a=x+28,b=y+122;
        switch(dewTab){
            case 0:case 2:DrawLetters(a,b,dewTab==2);break;
            case 1:DrawTerrace(a,b,live);break;
            case 3:DrawSurvey(a,b);break;
            case 4:DrawStyles(a,b);break;
            case CachePage:DrawCachePage(a,b);break;
            case 5:DrawHerbPage(a,b);break;
            case 6:DrawInkPage(a,b);break;
        }
        Hairline(x+24,y+556,width-48);
        bool notice=dewNotice!=null && Time.unscaledTime<noticeUntil;
        string keys=live?"长按 B 选摆件    ↑↓ 换位置    R 旋转    回车 放置":dewTab==5?"↑↓ 选栏目    ←→ 选择    回车 确认    A / D 转身    U 收起":dewTab==6?"1–7 翻页      回车 循墨      M / Esc 收起":dewTab==4?"1–7 翻页    方向键选择    A / D 转动    R 远近    回车 确认    M 收起":"1–7 翻页      方向键选择      回车确认      M / Esc 收起";
        if(dewTab==CachePage)keys="↑↓ 换岛     ←→ 选箱     M 收起";
        DewText(x+30,y+567,width-54,notice?dewNotice:keys,15,notice?UiGold:UiMuted);
        if(!live && tracking>=0 && ActionButton(new Rect(x+854,y+565,176,34),"停止指引",fontSize:15)){
            tracking=-1;holdDew=0;dew.Save();Notice("指引已停");
        }else if(dewTab==CachePage && tracking<0 && dew.cachePin>0 &&
            ActionButton(new Rect(x+854,y+565,176,34),"停止引路",fontSize:15)){
            dew.cachePin=0;dew.Save();
        }
    }
    void DrawLetters(float x,float y,bool pets){
        if(readingAlbum){DrawFrames(x,y);return;}
        int selected=pets?petChoice:chapter;
        for(int i=0;i<7;i++){
            float sy=y+i*59;
            bool use=i==selected,done=pets?dew.CanCall(i):dew.Finished(i);
            var rect=new Rect(x,sy,438,52);
            bool hover=rect.Contains(Event.current.mousePosition);
            Card(rect,.94f,10,use?UiBorderGold:UiBorderSoft,use||hover?new Color(.1f,.31f,.35f):UiMistCard);
            GlowDot(x+22,sy+26,6,ForestMesh.C(RainBell.Pigment(i)));
            DewText(x+43,sy+10,91,NameOf(i),15,UiMuted);
            DewText(x+134,sy+10,207,pets?DewLedger.Animals[i]:DewLedger.Titles[i],17);
            string status=pets?dew.active==i?"同行中":done?"默契 "+dew.Level(i):"未相识":
                done?"已寄出":tracking==i?"寻访中":dew.story[i]+" / "+DewLedger.Steps(i);
            DewText(x+344,sy+10,89,status,15,done?UiJade:UiGold);
            if(GUI.Button(rect,GUIContent.none,GUIStyle.none)){
                if(pets)petChoice=i;else chapter=i;PlayUiTone();
            }
        }
        x+=475;
        int k=selected;
        DewText(x,y,504,pets?"同 行    /    "+NameOf(k):"第 "+(k+1)+" 封    /    "+dew.Chapters+" 封已寄出",15,UiGold);
        DewText(x,y+43,505,pets?DewLedger.Animals[k]:DewLedger.Titles[k],28);
        DewCopy(x,y+95,pets?307:503,85,pets?DewFriends[k]:dew.Finished(k)?DewEnding[k]:dew.story[k]==0?DewIntro[k]:DewLetters[k][dew.story[k]-1],18);
        if(pets && fitting!=null){
            Card(new Rect(x+330,y-8,170,181),.86f,13,UiBorderSoft);
            GUI.DrawTexture(new Rect(x+335,y-3,160,171),fitting.image,ScaleMode.ScaleToFit,false);
        }
        Hairline(x,y+181,500);
        if(pets){
            bool known=dew.CanCall(k);
            DewText(x,y+197,502,known?"默契   "+dew.bond[k]+" / 6    ·    "+(dew.Level(k)==3?"形影不离":"第 1、3、6 次各得 6 雨露"):"还没遇到它",18,UiGold);
            ProgressBar(new Rect(x,y+241,499,6),dew.bond[k]/6f,UiJade);
            DewCopy(x,y+274,500,72,known?"在它身边按 N 亲近。每次推进来信、寻访新一站或集齐光滴后，可以再亲近一次。第三次起，它会帮你带路。":"开启这座岛的雨后来信，或在它的深海遗迹、洞穴中摇铃，就能结识这位伙伴。",16);
            if(ActionButton(new Rect(x,y+356,500,48),known?dew.active==k?"送它回家":"一起出发":"尚未结识",true,available:known))DewAction();
        }else{
            bool done=dew.Finished(k);
            if(k==6 && dew.album!=0 && ActionButton(new Rect(x+322,y+38,178,42),"翻开六岛相册"))readingAlbum=true;
            string task=done?"这封信已经寄到。":RegionName(TaskGoal(k))+"    ·    "+TaskGoal(k).prompt;
            DewText(x,y+204,514,task,17,UiGold);
            ProgressBar(new Rect(x,y+251,500,7),dew.story[k]/(float)DewLedger.Steps(k),UiJade);
            DewCopy(x,y+284,515,54,(done?"已收到":"寄出后获得")+"   "+DewGifts[k]+"     ·     24 雨露",16);
            if(ActionButton(new Rect(x,y+356,500,48),done?"回岛看看":dew.story[k]==0?"循风赴约":"接着走",true))DewAction();
        }
    }
}
