#if VALE_REVIEW
using Input=ReviewControls;
#endif
using UnityEngine;

public sealed partial class IslandGame {
    int outfitHost=-1,outfitChoice,requestedOutfit,requestedShore=-1;
    float outfitTurn;
    bool compareOutfit,turnOutfit,outfitDetail;
    bool AtTailor=>DewReady && TalkingToLocal && !duel.Active && !tradeOpen && !CanStudy &&
        outfitHost>=0 && villagers.Index==outfitHost;

    void OpenOutfits(int host){
        if(!DewReady)return;
        if(host<0){
            if(packMode!=PackMode.Bag || handSource>=0)return;
            packMode=PackMode.Wardrobe;
            packPressB=default;ResetPackHand();
        }else{
            if(!TalkingToLocal || villagers.Index!=host || host>=IslandFolk.Names.Length ||
                tradeOpen || CanStudy || duel.Active)return;
            villageClick=IslandFolk.Choice.None;
            askForVisit=askForTrade=lessonRequest=false;
        }
        outfitHost=host;
        outfitTurn=-12;outfitDetail=false;
        bool requested=host>=0 && requestedShore==host && !dew.HasOutfit(requestedOutfit);
        PickOutfit(host<0?dew.outfit:requested?requestedOutfit:host+1);
        if(host>=0)requestedShore=-1;
    }
    void CloseOutfits(){
        if(packMode==PackMode.Wardrobe)packMode=PackMode.Bag;
        outfitHost=-1;
        compareOutfit=turnOutfit=false;
        fitting?.Hide();
    }
    void PickOutfit(int id){
        int n=TravelOutfit.All.Length;
        outfitChoice=(id+n)%n;
        compareOutfit=turnOutfit=false;
    }
    bool CanFindTailor(int id)=>packMode==PackMode.Wardrobe && !dew.HasOutfit(id) &&
        (!dew.MakerGift(id) || current==id-1) && CanLocateResident && !WildWalk && !MailRun;
    void WearOutfit(){
        if(!DewReady || compareOutfit || !(AtTailor || packMode==PackMode.Wardrobe))return;
        if(CanFindTailor(outfitChoice)){
            requestedOutfit=outfitChoice;requestedShore=current;
            CloseOutfits();EndPack();
            if(!FindingResident)SeekResident();
            return;
        }
        if(dew.HasOutfit(outfitChoice)){
            if(!dew.ChangeOutfit(outfitChoice))return;
        }else if(!AtTailor || !dew.AcquireOutfit(outfitHost,outfitChoice))return;
        dew.Save();
        CloseSound(IslandSound.Fx.Chimes,.12f);
    }
    void OutfitKeys(){
        if(Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.B) || Input.GetKeyDown(KeyCode.I)){
            CloseOutfits();return;
        }
        int step=Input.GetKeyDown(KeyCode.LeftArrow)?-1:Input.GetKeyDown(KeyCode.RightArrow)?1:
            Input.GetKeyDown(KeyCode.DownArrow)?2:Input.GetKeyDown(KeyCode.UpArrow)?-2:0;
        if(step!=0){PickOutfit(outfitChoice+step);PlayUiTone(.07f,1.13f);}
        else if(Input.GetKeyDown(KeyCode.F))outfitDetail=!outfitDetail;
        else if(Input.GetKeyDown(KeyCode.Tab))compareOutfit=!compareOutfit;
        else if(Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))WearOutfit();
        float turn=124*Mathf.Min(.075f,Time.unscaledDeltaTime);
        if(Input.GetKey(KeyCode.A))outfitTurn-=turn;
        if(Input.GetKey(KeyCode.D))outfitTurn+=turn;
    }
    bool TailorInput(int shore){
        if(AtTailor){OutfitKeys();return true;}
        outfitHost=-1;
        if(!TalkingToLocal || shore<0 || !DewReady || tradeOpen || CanStudy || duel.Active ||
            !Input.GetKeyDown(KeyCode.I))return false;
        OpenOutfits(shore);
        return true;
    }
    bool WardrobeInput(){
        if(packMode==PackMode.Wardrobe){OutfitKeys();return true;}
        if(packMode!=PackMode.Bag || !DewReady || !Input.GetKeyDown(KeyCode.I))return false;
        OpenOutfits(-1);
        return true;
    }
    void WardrobeButton(Rect rect,float alpha=1){
        if(DewReady && ActionButton(rect,"I   衣橱",false,true,alpha,16,handSource<0))OpenOutfits(-1);
    }

    string OutfitTag(int id,out Color tint){
        if(id==dew.outfit){tint=UiJade;return "穿着中";}
        if(dew.HasOutfit(id)){tint=UiCeladon;return "已收藏";}
        int price=dew.OutfitPrice(outfitHost,id);
        if(price==0){tint=UiJade;return id==1?"领取见面礼":"领取故事赠礼";}
        if(price>0){tint=UiGold;return price+" 雨露";}
        tint=UiMuted;
        return dew.MakerGift(id)?"找"+IslandFolk.Names[id-1]+"领取":TravelOutfit.All[id].price+" 雨露";
    }
    void OutfitTile(Rect r,int id){
        bool selected=id==outfitChoice,over=r.Contains(Event.current.mousePosition);
        var style=TravelOutfit.All[id];
        var bg=Color.Lerp(UiMistCard,style.ground,selected?.34f:over?.22f:.09f);
        Card(r,selected || over?1:.78f,9,selected?UiBorderGold:over?UiJade:UiBorderSoft,bg);
        if(fitting!=null && Event.current.type==EventType.Repaint){
            float unit=1f/TravelOutfit.All.Length;
            GUI.DrawTextureWithTexCoords(new Rect(r.x+7,r.y+3,64,64),fitting.OutfitIcons,new Rect(id*unit,0,unit,1),true);
        }
        var tag=OutfitTag(id,out Color tint);
        DrawStyledText(new Rect(r.x+80,r.y+6,r.width-91,30),style.name,textLeft,21,selected?UiGold:UiIvory,1);
        DrawStyledText(new Rect(r.x+80,r.y+35,r.width-91,24),tag,textLeft,15,tint,1);
        if(GUI.Button(r,GUIContent.none,GUIStyle.none)){
            PickOutfit(id);PlayUiTone(.08f,1.14f);
        }
    }
    void OutfitMirror(Rect r){
        Card(r,1,8,UiBorderSoft,UiMistCard);
        if(fitting!=null && Event.current.type==EventType.Repaint)
            GUI.DrawTexture(new Rect(r.x+3,r.y+3,r.width-6,r.height-6),fitting.image,ScaleMode.ScaleToFit,false);
        var e=Event.current;
        var detail=new Rect(r.xMax-123,r.y+11,111,35);
        if(ActionButton(detail,outfitDetail?"F   看全身":"F   看细节",false,outfitDetail,1,15))outfitDetail=!outfitDetail;
        if(e.type==EventType.ScrollWheel && r.Contains(e.mousePosition)){
            outfitDetail=e.delta.y<0;e.Use();
        }else if(e.type==EventType.MouseDown && e.button==0 && r.Contains(e.mousePosition) && !detail.Contains(e.mousePosition)){
            turnOutfit=true;e.Use();
        }else if(turnOutfit && e.type==EventType.MouseDrag){
            outfitTurn-=e.delta.x*.68f;e.Use();
        }else if(e.rawType==EventType.MouseUp)turnOutfit=false;
        if(compareOutfit){
            Card(new Rect(r.x+12,r.y+11,158,35),.91f,9);
            DrawStyledText(new Rect(r.x+12,r.y+11,158,35),"当前 · "+TravelOutfit.All[dew.outfit].name,text,16,UiJade,1);
        }
        float row=r.yMax+14;
        if(ActionButton(new Rect(r.x,row,96,42),"A  左转"))outfitTurn-=45;
        if(ActionButton(new Rect(r.x+107,row,r.width-214,42),compareOutfit?"Tab   继续试穿":"Tab   对照当前",false,compareOutfit))
            compareOutfit=!compareOutfit;
        if(ActionButton(new Rect(r.xMax-96,row,96,42),"D  右转"))outfitTurn+=45;
    }

    string OutfitSource(int id){
        if(id==0)return "最初的旅衣，随时可以换回。";
        string who=NameOf(id-1)+" · "+IslandFolk.Names[id-1];
        if(dew.HasOutfit(id))return who+" 制作    ·    铃兰与花楸共用";
        if(id==1)return who+" 的见面礼，初次交谈即可领取。";
        if(dew.Finished(id-1))return who+" 已备好赠礼，可到本人处免费领取。";
        return "任一村民有售。完成「"+DewLedger.Titles[id-1]+"」后可找"+IslandFolk.Names[id-1]+"免费领取。";
    }
    void OutfitDetails(Rect area){
        int id=outfitChoice;
        var suit=TravelOutfit.All[id];
        bool worn=id==dew.outfit,owned=dew.HasOutfit(id);
        int price=dew.OutfitPrice(outfitHost,id);
        DrawStyledText(new Rect(area.x,area.y,area.width,33),suit.name,textLeft,24,UiGold,1);
        DrawStyledText(new Rect(area.x,area.y+34,area.width,26),suit.stitch,textLeft,16,UiIvory,1);
        DrawStyledText(new Rect(area.x,area.y+61,area.width,26),OutfitSource(id),textLeft,15,UiCeladon,1);
        bool guide=CanFindTailor(id);
        bool allow=!worn && !compareOutfit && (owned || guide || price>=0 && dew.dew>=price);
        string action=compareOutfit?"正在对照":worn?"穿着中":owned?"穿上":
            guide?"指路 · 找"+IslandFolk.Names[current]:
            price<0?(dew.MakerGift(id)?"去"+NameOf(id-1)+"领取":"到村民处购买"):
            price==0?"领取并穿上":price>dew.dew?"还差 "+(price-dew.dew)+" 雨露":"购买并穿上  ·  "+price+" 雨露";
        var row=area.yMax-44;
        DrawStyledText(new Rect(area.x,row,area.width-255,44),allow?"方向键选衣   ·   回车确认":"方向键选衣   ·   拖动转身",textLeft,15,UiMuted,1);
        if(ActionButton(new Rect(area.xMax-249,row,249,44),action,allow,false,1,17,allow))WearOutfit();
    }
    void DrawOutfits(float w,float h){
        if(!DewReady || !(AtTailor || packMode==PackMode.Wardrobe))return;
        GUI.DrawTexture(new Rect(0,0,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,
            new Color(.035f,.063f,.08f,.52f),0,0);
        const float width=1048,height=632;
        float x=(w-width)*.5f,y=(h-height)*.5f;
        var frame=new Rect(x,y,width,height);
        Card(frame,.994f,11,UiBorderGold,UiMistDeep);
        string title=AtTailor?IslandFolk.Names[outfitHost]+"的试衣铺":"七岛衣橱";
        DrawStyledText(new Rect(x+30,y+14,260,45),title,textLeft,29,UiIvory,1);
        DrawStyledText(new Rect(x+294,y+17,326,39),"旅衣收藏   "+DewLedger.Count(dew.outfits)+" / "+(TravelOutfit.All.Length-1),textLeft,16,UiCeladon,1);
        PackIcon(SatchelArt.Dew,new Rect(x+733,y+20,32,32));
        DrawStyledText(new Rect(x+771,y+14,125,45),"雨露 "+dew.dew,textLeft,17,UiGold,1);
        if(ActionButton(new Rect(x+896,y+17,122,38),"B   返回")){CloseOutfits();return;}
        Hairline(x+30,y+69,width-60);
        OutfitMirror(new Rect(x+30,y+88,406,460));
        float left=x+462,top=y+88;
        for(int i=0;i<TravelOutfit.All.Length;i++)
            OutfitTile(new Rect(left+(i%2)*284,top+(i/2)*80,272,70),i);
        Hairline(left,y+418,556);
        OutfitDetails(new Rect(left,y+434,556,170));
    }
}
