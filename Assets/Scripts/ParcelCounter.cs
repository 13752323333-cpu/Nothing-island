using UnityEngine;

public sealed partial class IslandGame {
    bool tradeOpen,askForTrade,askForVisit;
    string shopNote;
    bool CanBuyPlan=>TalkingToLocal && FlightRules.Free(rain) && privateLand!=null && !Rear && !privateLand.locked;
    void BuyPlan(int id){
        if(!CanBuyPlan || !tradeOpen)return;
        shopNote=dew.BuyDrawing(villagers.Index,id);
        if(shopNote!=null){PlayUiTone(.09f,.77f);return;}
        dew.Save();
        privateLand.plans=dew.drawings&255;
        previewUntil=0;
        shopNote="已收好「"+BuildingTrade.Name(id)+"」图纸，按 P 打开营造，选图纸即可建造";
        CloseSound(IslandSound.Fx.Paper,.22f);
    }
    bool TradeInput(){
        var back=Input.GetKeyDown(KeyCode.B) || Input.GetKeyDown(KeyCode.Escape);
        if(!TalkingToLocal || !CanBuyPlan || back){
            askForTrade=tradeOpen=false;return true;
        }
        if(Input.GetKeyDown(KeyCode.Alpha1))BuyPlan(BuildingTrade.Stock(villagers.Index));
        if(villagers.Index==3 && Input.GetKeyDown(KeyCode.Alpha2))BuyPlan(7);
        return true;
    }
    void DrawTrade(float w,float h){
        int who=villagers.Index;
        int rows=who==3?2:1;
        float height=179+90*rows;
        var r=new Rect((w-842)*.5f,h-height-22,842,height);
        Card(r,.98f,13,UiBorderGold,UiMistDeep);
        float x=r.x+31,y=r.y+15;
        void Words(float dx,float dy,float width,string line,int size,Color tint){
            DrawStyledText(new Rect(x+dx,y+dy,width,31),line,textLeft,size,tint,1);
        }
        Words(0,0,445,BuildingTrade.Merchant(who)+"    ·    营造图纸",22,UiGold);
        Words(485,0,177,"持有雨露    "+dew.dew,16,UiCeladon);
        if(ActionButton(new Rect(x+662,y,118,32),"B   返回",false,false,1,15))tradeOpen=false;
        for(int i=0;i<4;i++)Words(190*i,38,175,DewLedger.Herbs[i]+"    "+dew.herbs[i]+" 株",16,UiIvory);
        for(int row=0;row<rows;row++){
            int id=row==0?BuildingTrade.Stock(who):7;
            float top=81+row*90;
            Card(new Rect(x-5,y+top,790,78),.94f,9,UiBorderSoft,UiMistCard);
            Words(14,top+6,370,BuildingTrade.Name(id),19,UiIvory);
            Words(14,top+36,550,BuildingTrade.Materials(id),16,UiGold);
            bool known=privateLand.HasPlan(id);
            if(ActionButton(new Rect(x+608,y+top+18,157,42),known?"已学会":(row+1)+"   购买图纸",!known,false,1,16,!known))BuyPlan(id);
        }
        Words(0,height-99,780,shopNote??"一次购入，反复建造。每份图纸都会扣除上面列出的花草和雨露。",16,UiCeladon);
        Words(0,height-67,780,"U 花草笺追踪材料    ·    靠近花草按 Z 采集    ·    交付委托或初采外环花草可得雨露",15,UiMuted);
    }
    void VisitAddress(int i){
        if(!TalkingToLocal || current!=i || i<0 || i>=7)return;
        if(!villagers.CanEscort){Say("等这趟串门结束，再一起走吧");return;}
        bool back=villagers.AtResidence;
        var house=hearths.addresses[i];
        var target=back?villagers.WorkApproach:house.At(new Vector3(0,0,-3.64f));
        if(back && Mathf.Abs(IslandContact.Surface(target,.79f)-target.y)>1.5f){Say("工坊门前暂时没有落脚处");return;}
        villagers.Close();tradeOpen=false;
        var look=back?villagers.WorkForward*-1:house.origin.forward;
        p=motor.Reset(target);yaw=face=DirectionOf(look);pitch=13;boom=travelSpeed=opening=up=0;
        velocity=Vector3.zero;grounded=true;lowView=default;residentTrip=-1;
        meadow.wake.Clear();self.root.gameObject.SetActive(true);
        villagers.MoveToAddress(!back);
        Say(back?"回到了"+IslandFolk.Names[i]+"的工坊":house.name+"    ·    进屋坐坐吧");
    }
    bool FolkTradeKeys(int i){
        if(tradeOpen)return TradeInput();
        bool trade=askForTrade || Input.GetKeyDown(KeyCode.J);
        bool visit=askForVisit || Input.GetKeyDown(KeyCode.H);
        askForVisit=askForTrade=false;
        if(!TalkingToLocal)return false;
        if(visit){VisitAddress(i);return true;}
        if(!trade || !CanBuyPlan)return false;
        tradeOpen=true;shopNote=null;PlayUiTone(.11f,1.1f);
        return true;
    }
    void FolkShopButtons(Rect r){
        if(!villagers.CanEscort)
            DrawStyledText(new Rect(r.xMax-349,r.y+10,150,32),"正有约在身",text,15,UiMuted,1);
        else if(ActionButton(new Rect(r.xMax-349,r.y+10,150,32),villagers.AtResidence?"H   回工坊":"H   去你家做客",false,false,1,15))
            askForVisit=true;
        if(CanBuyPlan && ActionButton(new Rect(r.xMax-186,r.y+10,150,32),"J   买图纸",false,true,1,15))
            askForTrade=true;
    }
}
