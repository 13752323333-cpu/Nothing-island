using UnityEngine;
using I=IslandItems;

public sealed partial class IslandGame {
    bool CanPack=>dew!=null && !sailing && !passage.Returning && !uiWantReturn && !uiWantCross &&
        (landscaping && !menu || CanForage);
    bool CanPackBuild=>plots!=null && (landscaping || CanLandscape ||
        dewOpen && CanForage && !swimming && !deep.Active && (FlightRules.Free(rain) || parcelRoom.Guest));
    bool CanPackLife=>craft!=null && craft.terrace && FlightRules.Free(rain);
    bool OnBody(int id){
        if(id>=I.Wear && id<I.Herb)return dew.worn[(id-I.Wear)/3]==id-I.Wear;
        if(id>=I.Flower && id<I.Pet)return dew.makeup==id-I.Flower+1;
        if(id>=I.Pet && id<I.Bell)return dew.active==id-I.Pet;
        if(id==I.Compass)return compass;
        if(landscaping)return id==CurrentTool;
        return false;
    }
    int CurrentTool=>tool switch{
        Make.Erase=>I.Erase,Make.Paint=>I.Paint,Make.Tend=>I.Tend,
        Make.Follow=>I.Follow,Make.Breed=>I.Breed,_=>(int)ParcelChoice
    };
    // The guest sees the host's permissions and learned plans. A shortcut
    // is not proof of ownership and cannot create an item by itself.
    string PackLock(int id){
        if(!I.Valid(id))return "在背包里放入物品";
        if(I.Construction(id)){
            if(!CanPackBuild)return deep.Active || swimming?"回到岸上再营造":"完成主线后开放营造";
            if(id!=I.Port){
                if(Site.locked)return "家园只读";
                if(!parcelRoom.CanWrite)return "请岛主先开启共建";
                if(id>=41 && id<I.Home && !Site.HasPlan(id-41))return parcelRoom.Guest?"岛主还没有这份图纸":"尚未学会这份图纸";
            }
            return null;
        }
        if(!CanPackLife && (I.Garden(id) || id>=I.Wear && id<I.Herb || id>=I.Pet && id<I.Bell ||
            id==I.Trails || id==I.Ink))return "完成主线后开放";
        if(id>=I.Pet && id<I.Bell && !dew.CanCall(id-I.Pet))return "先在"+NameOf(id-I.Pet)+"结识它";
        if(id==I.Flower+3 && !dew.Made(3))return "完成七岛的花草委托";
        if(I.Stackable(id) && !CanPackLife && (current<0 || current>=7 || grove.Island!=current || !rain.Open(current)))
            return "回到岛上寻找花草";
        return null;
    }
    bool PackUnowned(int id){
        if(id>=I.Wear && id<I.Herb)return !dew.Has(id-I.Wear);
        if(I.Garden(id))return !dew.Has(I.Furniture(id)+12);
        return id>=I.Flower && id<I.Pet && !dew.Made(id-I.Flower);
    }
    bool PackEquippable(int id)=>PackLock(id)==null && !PackUnowned(id) &&
        (!I.Stackable(id) || dew.herbs[id-I.Herb]>0);
    string PackVerb(int id){
        if(id==0)return "打开背包";
        if(PackLock(id)!=null)return "未解锁";
        if(I.Terrain(id))return id>=41?"按图营造":id>=26 && id<=29?"播种":"选用";
        if(I.Garden(id))return OnDeck?"试摆":"去树屋试摆";
        if(id<I.Herb)return PackUnowned(id)?"兑换并穿戴":OnBody(id)?"取下":"穿戴";
        if(id<I.Flower)return "追踪采集";
        if(id<I.Pet)return PackUnowned(id)?dew.Missing(id-I.Flower)>=0?"寻找材料":"调制并使用":OnBody(id)?"停用":"使用";
        if(id<I.Bell)return OnBody(id)?"送回家":"唤来";
        return id switch{I.Bell=>"摇铃",I.Compass=>compass?"收起光路":"点亮光路",I.Camera=>"拍照",
            I.Port=>"前往家园岛",>=I.Erase=>"选用工具",_=>"打开"};
    }
    int HerbRecipe(int id)=>I.Stackable(id)?dew.FirstRecipe(id-I.Herb):-1;
    string PackCost(int id){
        if(id>=I.Wear && id<I.Herb && !dew.Has(id-I.Wear))return DewLedger.Cost(id-I.Wear)+" 雨露";
        if(id>=I.Flower && id<I.Flower+3 && !dew.Made(id-I.Flower) && dew.Missing(id-I.Flower)<0)
            return dew.Ingredients(id-I.Flower);
        return null;
    }
    void ChooseItem(int id){
        if(!CanPack){EndPack();return;}
        if(id==0){OpenPack(false);return;}
        string reason=PackLock(id);
        if(reason!=null){PackNote(reason);return;}
        string cost=PackCost(id);
        if(cost!=null){
            if(id<I.Herb && dew.dew<DewLedger.Cost(id-I.Wear)){PackNote("雨露不足");return;}
            if(packPay!=id){packPay=id;packTip=null;PlayUiTone(.1f,1.08f);return;}
        }
        int missing=-1;
        if(id>=I.Flower && id<I.Pet && !dew.Made(id-I.Flower))missing=dew.Missing(id-I.Flower);
        if(missing>=0 && !CanPackLife && (current<0 || current>=7 || grove.Island!=current || !rain.Open(current))){
            PackNote("回到岛上寻找花草");return;
        }
        bool terrace=dewOpen && dewTab==1 && OnDeck;
        EndPack();
        if(dewOpen)CloseDew();
        if(I.Construction(id)){
            if(!landscaping)OpenParcel();
            if(!landscaping)return;
            parcelGuide=dragging=false;boxStart=null;previewUntil=0;
            if(id==I.Port){HomePort();return;}
            if(I.Terrain(id))PickSlot((id-1)/8,(id-1)%8);
            else{
                tool=id switch{I.Erase=>Make.Erase,I.Paint=>Make.Paint,I.Tend=>Make.Tend,I.Follow=>Make.Follow,_=>Make.Breed};
                if(tool==Make.Paint && parcelTab>1){parcelTab=1;slot=0;}
                if(tool!=Make.Paint && tool!=Make.Erase)area=false;
            }
            ParcelNotice(I.Name(id)+"    ·    左键使用");
            return;
        }
        CloseParcel();
        if(I.Garden(id)){
            if(!OnDeck)GoTerrace();
            OpenDew(1);
            if(!terrace){
                int free=System.Array.IndexOf(dew.garden,0);
                if(id==I.Clear)free=System.Array.FindIndex(dew.garden,value=>value!=0);
                if(free>=0)PickPlot(free);
            }
            pieceChoice=I.Furniture(id);TryLayout();return;
        }
        if(id<I.Herb){
            int style=id-I.Wear;
            if(!dew.Has(style) && !dew.Purchase(style))return;
            if(!dew.Wear(style))return;
            styleChoice=style;
            CloseSound(style<6?IslandSound.Fx.Keys:IslandSound.Fx.Cloth,.31f);
            Say((OnBody(id)?"已穿戴 ":"已取下 ")+I.Name(id));
        }else if(id<I.Flower || missing>=0){
            TrackHerb(DewLedger.PickTrail+(missing>=0?missing:id-I.Herb));return;
        }else if(id<I.Pet){
            if(!dew.ApplyMakeup(id-I.Flower))return;
            CloseSound(IslandSound.Fx.Ceramic,.31f,1.15f);
            Say((OnBody(id)?"已使用 ":"已停用 ")+I.Name(id));
        }else if(id<I.Bell){
            petChoice=id-I.Pet;
            if(!dew.Call(petChoice))return;
            CloseSound(Companion(petChoice),.38f);
            Say(I.Name(id)+(OnBody(id)?" 来到了身边":" 回家了"));
        }else{
            switch(id){
                case I.Bell:EchoBell();break;
                case I.Compass:compass=!compass;Say(compass?"已点亮光路":"已收起光路");break;
                case I.Chart:case I.Memories:journalKeepsakes=id==I.Memories;journalOpen=true;break;
                case I.Camera:StartCoroutine(Photo());break;
                case I.Florist:OpenDew(5);break;
                case I.Trails:OpenDew();break;
                case I.Ink:OpenDew(6);break;
            }
            return;
        }
        dew.OpenBag(CanPackBuild);dew.Save();
    }
}
