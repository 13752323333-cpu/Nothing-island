#if VALE_REVIEW
using Input=ReviewControls;
#endif
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class IslandGame {
    static readonly string[] Sails={"长驱","回旋","扶摇"};
    static readonly string[] SailTips={"直道冲刺，迅速提到极速。","压低转弯半径，侧身切入下一道门。","加快爬升和俯冲，追上高处的门。"};
    static readonly string[] SkyTabs={"飞行伙伴","风弦竞速","鱼群归庭"};
    static readonly string[] RaceBlurb={"从云海入口出发，沿早风穿过四道门。","绕四座岛一周，穿过出发时的那道门。","沿七座花庭攀上云巅，最后飞回晨露庭。"};
    int SkyOptions=>skyTab==0?2:skyTab==1?SkyJourney.Races:SkyJourney.Gardens;
    int PickedFlight=>skyTab==1?skyPick:SkyJourney.Races+skyPick;
    void TurnSkyPage(int tab){
        skyTab=(tab+3)%3;
        skyPick=skyTab==0?(ride.Active && ride.Fish?1:0):skyTrip.Id>=0 && skyTrip.Race==(skyTab==1)?
            (skyTab==1?skyTrip.Id:skyTrip.Garden):0;
    }
    int skyReceipts;
    void OpenSkyPage(){
        if(!AirBook)return;
        skyReceipts=dew?.CollectFlights()??0;
        if(skyReceipts>0)dew.Save();
        skyPanel=true;rideRequest=-1;
        if(skyTrip.Active)TurnSkyPage(skyTrip.Race?1:2);
        else if(ride.Active && skyTab==0)TurnSkyPage(1);
        else TurnSkyPage(skyTab);
        PlayUiTone(.11f,1.18f);ReleaseMouseLook();
    }
    void QueueFlight(){
        rideRequest=skyTab==0?skyPick:PickedFlight+2;
    }
    bool ChooseFlight(int id){
        if(!AirBook || !DewReady)return false;
        if(id==12){
            skyTrip.End();helpWind.Reset();skyResultUntil=0;
            Say("已收起路线    ·    自由飞行");return true;
        }
        if(id<0 || id>=SkyJourney.Count+2)return false;
        if(id<2){
            if(ride.Active && ride.Fish==(id==1))return true;
            return TakeSkySeat(id);
        }
        int route=id-2;
        if(!ride.Active && !TakeSkySeat(aloft?(route<SkyJourney.Races?0:1):-1))return false;
        if(route==skyTrip.Id && CanRetryRace)return RetryRace();
        SelectRace(route);
        Say(SkyJourney.Name(route)+(skyTrip.Race?"    ·    穿过第一道门开始计时":"    ·    找到小锦鲤，按 E 呼唤"));
        return true;
    }
    bool SkyPageInput(){
        if(skyPanel && !AirBook){skyPanel=false;rideRequest=-1;return true;}
        if(skyPanel && rideRequest>=0){
            int choice=rideRequest;rideRequest=-1;skyPanel=false;
            ChooseFlight(choice);return true;
        }
        if(Input.GetKeyDown(KeyCode.K) && AirBook){
            if(skyPanel)skyPanel=false;else OpenSkyPage();
            return true;
        }
        if(!skyPanel)return false;
        if(Input.GetKeyDown(KeyCode.Escape)){skyPanel=false;return true;}
        if(Input.GetKeyDown(KeyCode.LeftArrow))TurnSkyPage(skyTab-1);
        if(Input.GetKeyDown(KeyCode.RightArrow))TurnSkyPage(skyTab+1);
        if(Input.GetKeyDown(KeyCode.UpArrow))skyPick=(skyPick+SkyOptions-1)%SkyOptions;
        if(Input.GetKeyDown(KeyCode.DownArrow))skyPick=(skyPick+1)%SkyOptions;
        if(skyTab==1){
            for(int i=0;i<3;i++)
                if(Input.GetKeyDown(KeyCode.Alpha1+i) || Input.GetKeyDown(KeyCode.Keypad1+i))SetSail(i);
            if(Input.GetKeyDown(KeyCode.G))SetSail(-1);
        }
        if(Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))QueueFlight();
        return true;
    }
    void SetSail(int id){
        if(id<0)dew.hideSkyTrace=!dew.hideSkyTrace;
        else if(dew.skySail!=id)dew.skySail=id;
        else return;
        dew.Save();PlayUiTone(.09f,1.19f);
    }
    void SkyText(float x,float y,float width,float height,string s,int size,Color colour,bool middle=false){
        DrawStyledText(new Rect(x,y,width,height),s,middle?text:textLeft,size,colour,1);
    }
    static void SkyStroke(Vector2 a,Vector2 b,float width,Color colour){
        var d=b-a;
        var matrix=GUI.matrix;
        GUIUtility.RotateAroundPivot(Atan2(d.y,d.x)*Rad2Deg,a);
        GUI.DrawTexture(new Rect(a.x,a.y-width*.5f,d.magnitude,width),Texture2D.whiteTexture,
            ScaleMode.StretchToFill,true,0,colour,0,width*.5f);
        GUI.matrix=matrix;
    }
    void SkyDrawing(Rect box,int id){
        if(Event.current.type!=EventType.Repaint)return;
        // Project the route directly from the gate and garden coordinates.
        // The book shows a stable north-up chart; the HUD follows the nearest tile.
        Vector2 Pin(Vector3 v)=>box.center+new Vector2(v.x,-v.z)*.336f;
        for(int j=0;j<3;j++){
            float r=38+j*34;
            var pt=box.center-new Vector2(r,r);
            GUI.DrawTexture(new Rect(pt.x,pt.y,r*2,r*2),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,
                WithAlpha(UiCeladon,.123f),1,r);
        }
        for(int i=0;i<7;i++){
            var idx=SkyIslands.HighGardens+i;
            var q=Pin(SkyIslands.Ledges[idx]);
            GlowDot(q.x,q.y,5.4f,WithAlpha(SkyIslands.Accent(idx),.44f));
            GlowDot(q.x,q.y,1.96f,UiCeladon);
        }
        for(int i=0;i<CloudHavens.Places.Length;i++){
            var q=Pin(CloudHavens.Places[i]);
            GlowDot(q.x,q.y,3.6f,WithAlpha(UiJade,.86f));
        }
        Vector2 previous=default;
        int n=SkyJourney.Stops(id);
        for(int i=0;i<n;i++){
            var q=Pin(SkyJourney.Point(id,i,0,Vector3.zero));
            if(i>0)SkyStroke(previous,q,2.24f,WithAlpha(UiGold,.85f));
            previous=q;
        }
        for(int i=n-1;i>=0;i--){
            var q=Pin(SkyJourney.Point(id,i,0,Vector3.zero));
            float r=i==0?8:5;
            GlowDot(q.x,q.y,r+3,WithAlpha(UiGold,.28f));
            GlowDot(q.x,q.y,r,UiGold);GlowDot(q.x,q.y,r-2,UiMistDeep);
            if(i==0)GlowDot(q.x,q.y,r-4,UiIvory);
        }
        SkyText(box.x+18,box.y+9,74,21,"北  ↑",13,UiMuted);
        var a=SkyJourney.Point(id,0,0,Vector3.zero);
        SkyText(box.x+18,box.yMax-35,145,23,"起点  "+RoundToInt(a.y)+" 米",14,UiCeladon);
        SkyText(box.xMax-154,box.yMax-35,146,23,id<3?n+" 次穿门":"3 尾小锦鲤",14,UiGold,true);
    }
    void DrawSkyPage(float w,float h){
        float x=(w-978)*.5f,y=(h-600)*.5f;
        GUI.DrawTexture(new Rect(0,0,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,
            new Color(.018f,.045f,.061f,.54f),0,0);
        Card(new Rect(x,y,978,600),.973f,17,UiBorderGold,UiMistDeep);
        SkyText(x+35,y+17,213,48,"云 上 行 记",27,UiIvory);
        SkyText(x+35,y+60,260,24,"风眠云海    /    自由飞行",14,UiCeladon);
        for(int i=0;i<3;i++)
            if(ActionButton(new Rect(x+296+i*164,y+29,151,43),SkyTabs[i],false,i==skyTab))TurnSkyPage(i);
        if(ActionButton(new Rect(x+868,y+29,78,43),"关闭",false,false,1,15))skyPanel=false;
        Hairline(x+32,y+98,914);
        var data=dew;
        int raceId=PickedFlight;
        SkyText(x+37,y+109,259,31,skyTab==0?"选择飞行伙伴":skyTab==1?"完成  "+data.SkyRaces+" / 3     金羽  "+data.SkyGold+" / 3":
            "已护送  "+data.SkyHomes+" / 7",16,UiGold);
        for(int i=0;i<SkyOptions;i++){
            int item=i+(skyTab==2?SkyJourney.Races:0);
            var strip=new Rect(x+32,y+151+i*49,251,43);
            bool active=i==skyPick;
            if(active || strip.Contains(Event.current.mousePosition))
                Card(strip,active?.94f:.7f,10,active?UiBorderGold:UiBorderSoft,UiMistCard);
            string row=skyTab==0?i==0?"云鳐":"云锦鲤":SkyJourney.Name(item);
            string mark=skyTab==0?(ride.Active && ride.Fish==(i==1)?"同行中":i==0?"远航":"跃升"):
                skyTrip.Active && skyTrip.Id==item?"进行中":
                skyTab==1 && data.harpTimes[i]>0 && data.harpTimes[i]<=SkyJourney.gold[i]?"金羽":
                data.SkyClear(item)?"已完成":"+"+SkyJourney.Gift(item);
            SkyText(strip.x+13,strip.y,36,43,"0"+(i+1),13,UiMuted);
            SkyText(strip.x+45,strip.y,119,43,row,17,active?UiGold:UiIvory);
            SkyText(strip.xMax-81,strip.y,78,43,mark,14,active?UiGold:UiCeladon,true);
            if(GUI.Button(strip,GUIContent.none,GUIStyle.none))skyPick=i;
        }
        if(skyTab==0){
            SkyText(x+41,y+287,253,27,"G    就近骑乘或离鞍",16,UiIvory);
            SkyText(x+41,y+325,254,25,"WASD    接管方向",15,UiCeladon);
            SkyText(x+41,y+357,254,25,"空格 / Shift    升高或下降",15,UiCeladon);
            SkyText(x+41,y+389,254,25,"Q    加速      E    施展绝技",15,UiCeladon);
            SkyText(x+41,y+421,254,25,"R    回到上次落脚的岛",15,UiCeladon);
        }else if(skyTab==1){
            SkyText(x+36,y+301,248,24,"起跑时携带一种风帆",15,UiGold);
            for(int i=0;i<3;i++)
                if(ActionButton(new Rect(x+32+86*i,y+330,80,34),(i+1)+"  "+Sails[i],false,data.skySail==i,1,14))SetSail(i);
            SkyText(x+35,y+371,265,26,SailTips[data.skySail],14,UiIvory);
            if(ActionButton(new Rect(x+32,y+409,252,35),data.hideSkyTrace?"G   个人最佳留影  ·  关":"G   个人最佳留影  ·  开",
                false,!data.hideSkyTrace,1,15))SetSail(-1);
            SkyText(x+35,y+451,265,29,"追平或刷新最佳后，下局可见。",14,UiMuted);
        }
        var box=new Rect(x+307,y+118,638,250);
        Card(box,.86f,11,UiBorderSoft,new Color(.076f,.183f,.204f));
        if(skyTab==0){
            if(caravan!=null && Event.current.type==EventType.Repaint){
                var plate=caravan.Plate(skyPick==1,clock);
                GUI.DrawTexture(box,plate,ScaleMode.ScaleToFit,true);
            }
        }else SkyDrawing(box,raceId);
        string heading,info,hint;
        if(skyTab==0){
            heading=skyPick==0?"云鳐    ·    长风滑翔":"云锦鲤    ·    鱼跃云门";
            info=skyPick==0?"宽翼擅长远航。按 E 迎风疾驰，穿过风弦门可延续加速。":
                "转向轻快。按 E 向上跃升，也可以按住 Shift 贴着云面飞行。";
            hint="坐稳后可随它巡游。WASD 接管方向，滚轮调整远近。";
        }else{
            heading=SkyJourney.Name(raceId)+(skyTab==1?"    ·    风弦竞速"+(!data.SkyClear(raceId)?"    ·    首通 +15 雨露":""):"    ·    鱼群归庭");
            info=skyTab==1?RaceBlurb[skyPick]+"穿过首门起表，离鞍重置。":"循着光圈寻找三尾小锦鲤，靠近按 E 呼唤，再到花庭上方按 E 送归。";
            hint=skyTab==1?"最佳   "+SkyJourney.TimeText(data.harpTimes[skyPick])+"        金羽   "+SkyJourney.TimeText(SkyJourney.gold[skyPick]):
                "花庭海拔   "+SkyIslands.Ledges[SkyIslands.HighGardens+skyPick].y+" 米    ·    归来的小锦鲤会留在庭上。";
        }
        SkyText(x+313,y+375,614,42,heading,22,UiGold);
        SkyText(x+313,y+419,623,31,info,16,UiIvory);
        SkyText(x+313,y+454,623,30,hint,15,UiCeladon);
        Hairline(x+32,y+502,914);
        SkyText(x+36,y+516,500,25,skyTab==0?"左右切换章节    ·    上下选择    ·    回车确认":
            skyTab==1?"青心回绝技、攒一羽    金环双羽，连奏渐窄    外圈散羽":"骑乘中按住 F 循风    ·    松开后自由驾驭",15,UiCeladon);
        SkyText(x+36,y+550,500,25,skyReceipts>0?"已补领此前的航程奖励    ·    雨露 +"+skyReceipts:
            data.unclaimedFlights!=0?"雨露已满，腾出空间后再开行记会自动补领。":
            skyTab==0?"靠近候风舟旁的云锦鲤，也可以直接按 G。":
            skyTab==1?"终门前按 Z 借风，攒得越多飞得越久    ·    退格键重试":
            data.SkyClear(raceId)?"首通奖励已领取    ·    可反复体验":"首次完成    雨露 +"+SkyJourney.Gift(raceId),14,UiGold);
        if(skyTrip.Active && ActionButton(new Rect(x+541,y+527,148,47),"结束当前路线",false,false,1,15))rideRequest=12;
        bool same=skyTab==0 && ride.Active && ride.Fish==(skyPick==1);
        string go=skyTab==0?(same?"继续同行":skyPick==0?"骑乘云鳐":"骑乘云锦鲤"):
            skyTrip.Id==raceId && (skyTrip.Active || CanRetryRace)?"重新出发":ride.Active?"开始这条路线":"骑乘并出发";
        if(ActionButton(new Rect(x+704,y+525,240,51),go,true,true,1,17))QueueFlight();
    }
}
