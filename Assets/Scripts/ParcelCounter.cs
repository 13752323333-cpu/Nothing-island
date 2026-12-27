using UnityEngine;
using I=IslandItems;

public sealed partial class IslandGame {
    bool tradeOpen,askForTrade,askForVisit;
    string shopNote;
    bool CanBuyPlan=>TalkingToLocal && FlightRules.Free(rain) && privateLand!=null && !Rear && !privateLand.locked;
    const int MarketRows=6;
    int marketPage,marketWho;
    int[] goods;
    bool AtCounter=>TalkingToLocal && dew!=null && villagers.Index==marketWho;
    static string Vendor(int id){
        int who=VillageMarket.Seller(id);
        return NameOf(who)+" · "+IslandFolk.Names[who];
    }
    static string FindGoods(int id)=>Vendor(id)+"   J 兑换";
    void BuyGoods(int id,bool plants){
        if(!tradeOpen || !AtCounter || VillageMarket.Plan(id) && !CanBuyPlan)return;
        shopNote=dew.Exchange(marketWho,id,plants);
        if(shopNote!=null){PlayUiTone(.09f,.77f);return;}
        if(VillageMarket.Plan(id)){
            privateLand.plans=dew.drawings&255;previewUntil=0;
        }
        dew.Save();
        shopNote="已换得「"+I.Name(id)+"」    ·    "+(I.Page(id)==I.OutfitPage?
            "Tab 后按 Q 佩戴首饰，激活技能":"按 B 查看「"+I.Categories[I.Page(id)]+"」");
        CloseSound(IslandSound.Fx.Paper,.22f);
    }
    int MarketPages=>(goods.Length+MarketRows-1)/MarketRows;
    void Browse(int direction){
        marketPage=(marketPage+direction+MarketPages)%MarketPages;
        shopNote=null;
    }
    bool TradeInput(){
        if(!AtCounter || Input.GetKeyDown(KeyCode.B) || Input.GetKeyDown(KeyCode.Escape))
            askForTrade=tradeOpen=false;
        else if(Input.GetKeyDown(KeyCode.LeftArrow))Browse(-1);
        else if(Input.GetKeyDown(KeyCode.RightArrow))Browse(1);
        return true;
    }
    void DrawTrade(float w,float h){
        if(!AtCounter || goods==null)return;
        var r=new Rect((w-940)*.5f,(h-590)*.5f,940,590);
        Card(r,.99f,13,UiBorderGold,UiMistDeep);
        float x=r.x+24,y=r.y+14;
        void Words(float dx,float dy,float width,string line,int size,Color tint)=>
            DrawStyledText(new Rect(x+dx,y+dy,width,31),line,textLeft,size,tint,1);
        Words(0,0,465,BuildingTrade.Merchant(marketWho)+"    ·    以物换物",22,UiGold);
        Words(570,0,199,"雨露    "+dew.dew,18,UiCeladon);
        if(ActionButton(new Rect(x+773,y,118,32),"B   返回",false,false,1,15)){tradeOpen=false;return;}
        for(int i=0;i<4;i++)Words(222*i,40,219,DewLedger.Herbs[i]+"    "+dew.herbs[i]+" 株",16,UiIvory);
        for(int row=0;row<MarketRows;row++){
            int pos=marketPage*MarketRows+row;
            if(pos>=goods.Length)break;
            int id=goods[pos],page=I.Page(id);
            float top=79+row*62;
            Card(new Rect(x,y+top,892,57),.94f,9,UiBorderSoft,UiMistCard);
            PackIcon(id,new Rect(x+6,y+top+4,49,49));
            Words(68,top+1,385,I.Name(id),18,UiIvory);
            string info=page==I.OutfitPage?InkArts.Bonus(id-I.Wear):I.Categories[page]+
                (I.Stackable(id)?"    ·    每次一株":I.Construction(id)?"    ·    通关后营造":"    ·    永久持有");
            Words(68,top+25,427,info,14,UiCeladon);
            string blocked=I.Stackable(id)?(dew.herbs[id-I.Herb]>=99?"已满":null):
                dew.Owns(id)?"已拥有":VillageMarket.Plan(id) && !CanBuyPlan?"通关后在自己的世界兑换":null;
            if(blocked!=null){Words(560,top+13,313,blocked,16,UiMuted);continue;}
            if(ActionButton(new Rect(x+492,y+top+9,231,39),VillageMarket.Plants(id),false,false,1,15))BuyGoods(id,true);
            Words(735,top+13,26,"或",15,UiMuted);
            if(ActionButton(new Rect(x+765,y+top+9,115,39),VillageMarket.Price(id)+" 雨露",false,true,1,16))BuyGoods(id,false);
        }
        Words(0,458,888,shopNote??"点击一种价格即可兑换。按 U 追踪草药，靠近采集，完成委托赚雨露。",16,UiGold);
        Words(0,506,493,"野采草药计入钱袋，换来的草药也能装入背包。",15,UiMuted);
        if(ActionButton(new Rect(x+540,y+505,114,36),"←  上一页"))Browse(-1);
        Words(688,507,76,(marketPage+1)+"  /  "+MarketPages,17,UiIvory);
        if(ActionButton(new Rect(x+776,y+505,114,36),"下一页  →"))Browse(1);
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
        if(!trade || dew==null)return false;
        marketWho=villagers.Index;marketPage=0;goods=VillageMarket.Stock(marketWho);
        tradeOpen=true;shopNote=null;PlayUiTone(.11f,1.1f);
        return true;
    }
    void FolkShopButtons(Rect r){
        if(!villagers.CanEscort)
            DrawStyledText(new Rect(r.xMax-349,r.y+10,150,32),"正有约在身",text,15,UiMuted,1);
        else if(ActionButton(new Rect(r.xMax-349,r.y+10,150,32),villagers.AtResidence?"H   回工坊":"H   去你家做客",false,false,1,15))
            askForVisit=true;
        if(dew!=null && ActionButton(new Rect(r.xMax-186,r.y+10,150,32),"J   兑换物品",false,true,1,15))
            askForTrade=true;
    }
}
