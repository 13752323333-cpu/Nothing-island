using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class IslandGame {
    readonly HerbGarden grove=new HerbGarden();
    int herbRow,rouge,request,herbChoice;
    bool previewFlower,searchRim;
    int HerbShore=>current>=0 && current<7?current:home;
    void StartHerbPage(){
        herbRow=1;previewFlower=false;
        rouge=Max(0,dew.makeup-1);
        request=HerbShore;
        searchRim=tracking>=DewLedger.RimTrail;
        if(tracking>=DewLedger.PickTrail){herbChoice=DewLedger.Species(tracking-DewLedger.PickTrail);herbRow=0;}
        else if(tracking>=DewLedger.HerbTrail){request=tracking-DewLedger.HerbTrail;herbRow=2;}
    }
    void MoveHerbSelection(int dx,int dy){
        herbRow=(herbRow+3+dy)%3;
        previewFlower=herbRow==1;
        switch(herbRow){
            case 0:herbChoice=(herbChoice+dx+4)%4;break;
            case 1:rouge=(rouge+dx+4)%4;break;
            case 2:request=(request+dx+7)%7;break;
        }
    }
    bool CanTakeOrder(int shore)=>FreeToVisit || shore==current && rain.Open(shore);
    void HerbAction(){
        if(herbRow==0){TrackHerb((searchRim?DewLedger.RimTrail:DewLedger.PickTrail)+herbChoice);return;}
        if(herbRow==2){
            if(dew.Delivered(request)){Notice(DewLedger.Replies[request]);return;}
            if(!CanTakeOrder(request)){Notice("先跟随主线抵达"+NameOf(request)+"吧。");return;}
            TrackHerb(DewLedger.HerbTrail+request);return;
        }
        if(!dew.Made(rouge)){
            if(rouge==3){Notice("完成七岛的花草委托后，就能收到这份礼物。");return;}
            int missing=dew.Missing(rouge);
            if(missing>=0){TrackHerb(DewLedger.PickTrail+missing);return;}
            if(confirmBuy!=rouge){confirmBuy=rouge;return;}
        }
        if(!dew.ApplyMakeup(rouge))return;
        CloseSound(IslandSound.Fx.Ceramic,.31f,1.15f);
        previewFlower=false;confirmBuy=-1;dew.Save();
        Notice(dew.makeup==0?"已停用花露，配方会保留。":"已启用"+DewLedger.Rouge[rouge]+"，以后可随时使用。");
    }
    void TrackHerb(int id){
        if(!CanForage || sailing)return;
        int shore=id>=DewLedger.PickTrail?HerbShore:id-DewLedger.HerbTrail;
        if(!FreeToVisit && (current!=shore || grove.Island!=current || !rain.Open(shore))){
            Notice("回到岛上就能寻找药草。");return;
        }
        tracking=id;holdDew=0;dew.Save();CloseDew();
        if(FreeToVisit && (current!=shore || deep.Active || aloft || OnDeck || grove.Island!=shore))Return(shore);
        Say(NameOf(shore)+"    ·    Y 朝向目标    ·    Z 采摘或送出");
    }
    static readonly string[] PickNames=System.Array.ConvertAll(DewLedger.Herbs,s=>"Z 采摘 · "+s);
    DewGoal HerbGoal(int index){
        bool single=index>=DewLedger.PickTrail;
        int i=single?HerbShore:index-DewLedger.HerbTrail;
        int type=single?DewLedger.Species(index-DewLedger.PickTrail):dew.Missing(i+3);
        if(type<0)return new DewGoal(i,kin.Heart,"Z 送出草药 · "+NameOf(i),DewAct.Offer,4.4f);
        int j=grove.Island!=i?-1:index>=DewLedger.RimTrail?DewLedger.NearbyPatches+type:grove.Nearest(dew,p,type);
        float left=j<0?0:dew.shoots[grove.Patch(j)];
        string label=left>0?DewLedger.Herbs[type]+" · "+CeilToInt(left)+" 秒后长好":PickNames[type]+(j>=0 && dew.FirstSprig(grove.Patch(j))?" +3":"");
        return new DewGoal(i,j<0?p:grove.At(j),label,DewAct.Pick,2.68f);
    }
    // The prompt and Z should agree when a small cluster puts multiple
    // plants within arm's reach. A ready lock ingredient wins the tie.
    int LocalSprig(){
        if(Seeking && MarkedHere){
            int herb=MissingPatch(current,dew.Suggested(current));
            if(herb>=0 && dew.shoots[grove.Patch(herb)]<=0 &&
                (grove.At(herb)-p).sqrMagnitude<=2.68f*2.68f)return herb;
        }
        return grove.Nearest(dew,p);
    }
    void GatherHerbs(){
        if(grove.Island<0)return;
        bool order=tracking>=DewLedger.HerbTrail && tracking<DewLedger.PickTrail;
        if(order){
            var goal=HerbGoal(tracking);
            if(goal.act==DewAct.Offer && Within(goal)){
                int reward=dew.Deliver(goal.shore);
                if(reward>0){
                    CloseSound(IslandSound.Fx.Paper,.21f);
                    dew.Save();Ring();self.Cue(SpiritGestures.Gesture.Bow);
                    Say((dew.orders==127?"收到了七岛花信":DewLedger.Replies[goal.shore])+"   雨露 +"+reward);
                }
                return;
            }
        }
        int slot=LocalSprig();
        if(tracking>=DewLedger.HerbTrail){
            var goal=HerbGoal(tracking);
            if(goal.act==DewAct.Pick && Within(goal)){
                int kind=order?dew.Missing(goal.shore+3):DewLedger.Species(tracking-DewLedger.PickTrail);
                slot=tracking>=DewLedger.RimTrail?DewLedger.NearbyPatches+kind:grove.Nearest(dew,p,kind);
            }
        }
        if(slot<0)return;
        int patch=grove.Patch(slot),type=DewLedger.Species(slot);
        float cooldown=dew.shoots[patch];
        bool first=dew.FirstSprig(patch);
        if(!dew.Pick(patch)){
            Say(cooldown>0?CeilToInt(cooldown)+" 秒后可再采摘":DewLedger.Herbs[type]+" 已装满");return;
        }
        sound.Reply(IslandSound.Fx.Chop,grove.At(slot),.32f,14);
        sound.Reply(IslandSound.Fx.Leaves,grove.At(slot),.2f,14);
        dew.Save();self.Cue(SpiritGestures.Gesture.CatchLight);Ring();
        Say(DewLedger.Herbs[type]+" +1    ·    "+(first?"外环初采    雨露 +3":"共 "+dew.herbs[type]+" 株    ·    U 花草笺"));
    }
    void HerbPrompt(float top,bool full){
        if(grove.Island<0)return;
        int j=LocalSprig();
        if(j<0 || dew.shoots[grove.Patch(j)]>0)return;
        if(tracking>=DewLedger.HerbTrail && Within(HerbGoal(tracking)))return;
        int id=DewLedger.Species(j);
        var rect=new Rect(26,top+(!full && tracking<DewLedger.HerbTrail?43:tracking>=0?117:87),268,39);
        Card(rect,.89f,12,UiBorderSoft);
        GlowDot(rect.x+19,rect.y+20,6,ForestMesh.C(DewLedger.Petal[id]));
        DewText(rect.x+36,rect.y+4,226,"Z 采摘 "+DewLedger.Herbs[id]+(dew.FirstSprig(grove.Patch(j))?" +3":"")+"     U 花草笺",15,UiIvory);
    }
    void DrawHerbPage(float x,float y){
        var frame=new Rect(x,y,307,343);
        Card(frame,.93f,12,UiBorderSoft);
        if(fitting!=null)GUI.DrawTexture(new Rect(x+4,y+4,299,335),fitting.image,ScaleMode.ScaleToFit,false);
        string portrait=previewFlower?"预览  ·  "+DewLedger.Rouge[rouge]:
            dew.makeup>0?"已用  ·  "+DewLedger.Rouge[dew.makeup-1]:"未用花露";
        var caption=new Rect(x+63,y+291,181,38);
        Pill(caption,.87f);Label(caption,portrait,16);
        if(ActionButton(new Rect(x,y+358,78,45),"转左",fontSize:15))fitYaw+=22;
        if(ActionButton(new Rect(x+84,y+358,139,45),previewFlower?"看当前效果":"预览花露",fontSize:15))previewFlower=!previewFlower;
        if(ActionButton(new Rect(x+229,y+358,78,45),"转右",fontSize:15))fitYaw-=22;
        x+=336;
        DewText(x,y-7,475,"Z 采摘   ·   两分钟长好   ·   外环初采 +3 雨露    "+DewLedger.Count(dew.outer)+" / 28",16,herbRow==0?UiGold:UiCeladon);
        if(ActionButton(new Rect(x+490,y-8,170,31),searchRim?"R 范围 · 只找外环":"R 范围 · 就近寻找",fontSize:14)){
            searchRim=!searchRim;herbRow=0;confirmBuy=-1;
        }
        for(int i=0;i<4;i++){
            float left=x+i*167;
            var tile=new Rect(left,y+31,160,43);
            if(ActionButton(tile,"     "+DewLedger.Herbs[i]+" ×"+dew.herbs[i],false,herbRow==0 && herbChoice==i,1,16)){
                herbChoice=i;herbRow=0;confirmBuy=-1;HerbAction();return;
            }
            GlowDot(left+24,tile.y+22,8,ForestMesh.C(DewLedger.Petal[i]));
            GlowDot(left+21,tile.y+19,2,UiIvory);
        }
        Hairline(x,y+88,662);
        string source=rouge==3?"七岛委托赠礼":"只在首次调制时消耗药草";
        DewText(x,y+94,655,"花露    ·    "+DewLedger.Scent[rouge]+"    ·    "+source,16,herbRow==1?UiGold:UiCeladon);
        for(int i=0;i<4;i++){
            string mark=dew.makeup==i+1?"  已用":dew.Made(i)?"  已有":"";
            if(ActionButton(new Rect(x+i*167,y+132,160,39),DewLedger.Rouge[i]+mark,false,rouge==i,1,15)){
                rouge=i;herbRow=1;previewFlower=true;confirmBuy=-1;
            }
        }
        bool own=dew.Made(rouge);
        int lack=rouge==3?-1:dew.Missing(rouge);
        string contents=rouge==3?"完成七岛委托    "+DewLedger.Count(dew.orders)+" / 7":dew.Ingredients(rouge);
        string action=own?dew.makeup==rouge+1?"停用花露":"启用花露":rouge==3?"七岛的礼物":
            lack>=0?"寻找"+DewLedger.Herbs[lack]:confirmBuy==rouge?"确认调制":"调制并使用";
        DewText(x,y+187,380,contents,16);
        if(ActionButton(new Rect(x+432,y+181,229,43),action,true,available:own || rouge!=3)){
            herbRow=1;HerbAction();return;
        }
        Hairline(x,y+240,662);
        DewText(x,y+248,656,"草药委托    ·    "+DewLedger.Count(dew.orders)+" / 7    ·    每份 14 雨露",17,herbRow==2?UiGold:UiCeladon);
        for(int i=0;i<7;i++){
            string name=NameOf(i).Replace("岛","")+(dew.Delivered(i)?"  已送":"");
            if(ActionButton(new Rect(x+95*i,y+285,90,36),name,false,request==i,1,14)){
                herbRow=2;request=i;confirmBuy=-1;
            }
        }
        bool done=dew.Delivered(request);
        DewText(x,y+327,648,done?DewLedger.Replies[request]:DewLedger.Requests[request],16);
        DewText(x,y+369,444,done?"这份委托已送达。":dew.Ingredients(request+3),15,UiCeladon);
        bool ready=CanTakeOrder(request);
        string label=done?"已送达":!ready?"登岛后接取":dew.Missing(request+3)<0?"去送草药":"按委托找药草";
        if(ActionButton(new Rect(x+451,y+363,210,43),label,true,available:!done && ready)){
            herbRow=2;HerbAction();
        }
    }
}
