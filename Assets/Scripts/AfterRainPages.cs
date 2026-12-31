using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class IslandGame {
    void DrawTerrace(float x,float y,bool live){
        if(!live){
            DewText(x,y,490,"雾杉岛的林间花园",24);
            DewCopy(x,y+65,475,97,"这儿有八处空位给你安放喜欢的东西。摆件只需兑换一次。试摆不会扣钱，收起以后还能再放回来。",18);
            DewCopy(x,y+174,470,134,"摆放苔花圃时按 R 换药种。走近按 E 播种浇水，游玩一分钟后按 E 收获。收起花圃会暂停生长，换种在下次播种时生效。",17);
            DewText(x,y+327,504,"初次摆放每种设计    ·    雨露 +3",16,UiGold);
            DewText(x,y+368,510,"按 R 回到雾杉岛岸边。",16,UiMuted);
            x+=584;
        }
        DewText(x,y,400,"选择位置    ·    第 "+(plotChoice+1)+" 处",17,UiGold);
        for(int i=0;i<8;i++){
            if(ActionButton(new Rect(x+i%4*102,y+40+i/4*42,96,36),(i+1)+"  "+DewLedger.Furniture[dew.garden[i]],
                false,i==plotChoice,1,14))PreviewPlot(i);
        }
        int id=pieceChoice==0?IslandItems.Clear:IslandItems.Home+pieceChoice-1;
        Card(new Rect(x,y+142,402,109),.79f,12,UiBorderSoft);
        PackIcon(id,new Rect(x+14,y+155,82,82));
        DewText(x+114,y+157,266,IslandItems.Name(id),22,UiGold);
        string charge=dew.Owns(id)?"可重复摆放":VillageMarket.Cost(id);
        DewText(x+114,y+200,277,charge,15,UiCeladon);
        if(ActionButton(new Rect(x,y+268,402,52),"长按 B    选择摆件",false,false,1,17))
            OpenPack(true,IslandItems.HomePage,pieceChoice==0 || pieceChoice>6?1:0);
        if(!live){
            if(ActionButton(new Rect(x,y+356,402,48),"前往林间花园",true))DewAction();
            return;
        }
        if(ActionButton(new Rect(x,y+356,128,48),pieceChoice==1?"R "+DewLedger.Herbs[pieceTurn]:"转向 "+pieceTurn*90+"°")){
            pieceTurn=(pieceTurn+1)%4;TryLayout();
        }
        if(ActionButton(new Rect(x+136,y+356,266,48),WorkshopLabel(pieceChoice+12,pieceChoice==0?"收起":"摆在这里"),true))DewAction();
    }
    void DrawSurvey(float x,float y){
        DewText(x,y,529,"海底与云上    /    "+DewLedger.Count(dew.chart)+" 处已寻访",19);
        for(int i=0;i<7;i++){
            DewText(x,y+46+i*42,96,NameOf(i),15,UiCeladon);
            for(int j=0;j<2;j++)SiteButton(i*2+j,x+91+j*206,y+44+i*42,199);
        }
        for(int j=0;j<4;j++)SiteButton(14+j,x+252*(j%2),y+341+42*(j/2),245);
        x+=545;
        DewText(x,y,450,"巡游    "+DewLedger.Count(dew.circuit)+" / 3",19,UiGold);
        ProgressBar(new Rect(x,y+44,445,6),DewLedger.Count(dew.circuit)/3f,UiGold);
        DewCopy(x,y+69,438,76,"在不同的遗迹、洞穴或云上地标按 E 摇铃。初访得 12–18 雨露。每走过三处，再得 12 雨露。",16);
        if(ActionButton(new Rect(x,y+141,444,44),landmark<0?"选择左侧的目的地":"循风前往    ·    "+DewSiteName(landmark),true,available:landmark>=0))DewAction();
        Hairline(x,y+206,445);
        int weather=dew.weather;
        int left=CeilToInt(DewLedger.Season-dew.elapsed);
        DewText(x,y+217,459,DewLedger.Events[weather]+"    ·    "+RegionName(WeatherGoal())+"    "+(left/60)+":"+(left%60).ToString("00"),18,UiGold);
        DewCopy(x,y+265,446,80,"靠近三颗旋转的光滴    "+dew.gathered+" / 3\n首次集齐得 16 雨露，重逢得 8。已见 "+DewLedger.Count(dew.attended)+" 种景象。",16);
        if(ActionButton(new Rect(x,y+354,241,48),dew.gathered<3?"追随这阵风":"已经集齐",true,available:dew.gathered<3)){
            landmark=-1;DewAction();
        }
        if(ActionButton(new Rect(x+253,y+354,191,48),dew.gathered>0 && dew.gathered<3?"放弃光滴，换一阵":"等下一阵风")){
            dew.NextWeather();dew.Save();Notice("风向变了    ·    "+DewLedger.Events[dew.weather]);
        }
    }
    void SiteButton(int id,float x,float y,float w){
        string mark=(dew.circuit&(1<<id))!=0?"  ·  本轮":dew.Marked(id)?"  ·  已访":"  +"+DewLedger.First(id);
        if(ActionButton(new Rect(x,y,w,36),DewSiteName(id)+mark,false,landmark==id,1,15))landmark=id;
    }
    void SelectStyle(int id){
        styleChoice=id;fitYaw=0;showEquipped=false;
    }
    void DrawStyles(float x,float y){
        var frame=new Rect(x,y,361,410);
        Card(frame,.93f,12,UiBorderSoft);
        if(fitting!=null)GUI.DrawTexture(new Rect(x+4,y+4,353,402),fitting.image,ScaleMode.ScaleToFit,false);
        if(ActionButton(new Rect(x+14,y+357,101,39),"转左"))fitYaw+=39;
        if(ActionButton(new Rect(x+125,y+357,111,39),fullLook?"看细节":"看全身"))ChangeDistance();
        if(ActionButton(new Rect(x+246,y+357,101,39),"转右"))fitYaw-=39;
        x+=389;
        DewText(x,y,410,(jewelOnly?"单看    /    ":showEquipped?"已取下    /    ":"试穿    /    ")+DewLedger.Clothes[styleChoice],21,UiGold);
        if(ActionButton(new Rect(x+429,y-3,177,35),jewelOnly?"F   返回试穿":"F   单看法器",fontSize:16))TurnJewel();
        for(int i=0;i<4;i++){
            DewText(x,y+60+i*67,74,DewLedger.Slots[i],16,UiCeladon);
            for(int j=0;j<3;j++){
                int id=i*3+j;
                float a=x+61+j*185,b=y+43+i*67;
                var rect=new Rect(a,b,177,59);
                bool hovered=rect.Contains(Event.current.mousePosition);
                var tone=ForestMesh.C(DewLedger.Hues[id]);
                Card(rect,.95f,10,id==styleChoice?UiBorderGold:UiBorderSoft,
                    id==styleChoice||hovered?new Color(.105f,.302f,.334f):UiMistCard);
                GlowDot(a+21,b+29,9,tone);
                GlowDot(a+18,b+26,2.2f,UiIvory);
                DewText(a+41,b+4,124,DewLedger.Clothes[id],16);
                DewText(a+41,b+26,129,dew.worn[i]==id?"已穿戴":dew.Has(id)?"已收藏":DewLedger.Cost(id)+" 雨露",14,
                    dew.Has(id)?UiJade:UiGold);
                if(GUI.Button(rect,GUIContent.none,GUIStyle.none)){
                    SelectStyle(id);PlayUiTone();
                }
            }
        }
        bool equipped=dew.worn[styleChoice/3]==styleChoice;
        DewText(x,y+308,606,(equipped?"生效中   ":"穿戴后   ")+InkArts.Bonus(styleChoice),15,equipped?UiGold:UiCeladon);
        DewText(x,y+330,606,new InkArts(dew).SetHint(styleChoice),14,UiGold);
        bool worn=dew.worn[styleChoice/3]==styleChoice,have=dew.Has(styleChoice);
        if(!have && dew.dew<DewLedger.Cost(styleChoice)){
            if(ActionButton(new Rect(x,y+360,606,46),"还差 "+(DewLedger.Cost(styleChoice)-dew.dew)+" 雨露    ·    去寻迹巡游",true))SwitchDew(3);
        }else if(ActionButton(new Rect(x,y+360,606,46),WorkshopLabel(styleChoice,worn?"取下":"穿戴"),true))DewAction();
    }
}
