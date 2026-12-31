using UnityEngine;
using Answer=IslandFolk.Choice;

// Meet the people of each shore without adding a condition to the main story.
public sealed partial class IslandGame {
    IslandFolk villagers;
    int welcomeIsland=-1;
    Answer villageClick;
    bool TalkingToLocal=>villagers!=null && villagers.Speaking;
    bool TownSquare=>!menu && !journalOpen && !dewOpen && !sailing && !swimming && !rest &&
        !ride.Active && !aloft && !deep.Active && transfer<0 && trial==null && !duel.Active &&
        !study.Showing && !ritual.Talking && !visitShore.Active && !Surfacing &&
        !ritual.Raising && passage.Cover<.01f && !takingPhoto;
    bool LocalPrompt=>villagers!=null && villagers.CanSpeak && TownSquare && !hidden &&
        current==villagers.Index && PreferResident() && !NearReturn && !NearWindow &&
        !(AtOldDoor && (HomePending || rain.Awake && !narrator.LetterComplete)) && !CanAnswerDoor && !CanTakeName();

    // If the player stands between a resting animal and an islander, prefer
    // the nearer subject. A deliberate look at the other one breaks a tie.
    bool PreferResident(){
        int id=visitShore.Site;
        if(id<0)return true;
        var worker=villagers.Actor.Foot-p;
        var witness=kin.Sites[id]-p;
        worker.y=witness.y=0;
        var front=view.transform.forward;
        float look=Vector3.Dot(front,worker.normalized-witness.normalized);
        return worker.magnitude-.81f*look<witness.magnitude-.13f;
    }

    bool FolkInput(float dt,bool indoors=false){
        if(kin==null || meadow==null)return false;
        villagers??=new IslandFolk();
        int shore=current>=0 && current<7 && current==kin.Island && !deep.Active && !aloft?current:-1;
        if(villagers.Index!=shore){
            villageClick=Answer.None;
            askForVisit=askForTrade=tradeOpen=false;CloseLesson();
            villagers.Bind(meadow,kin,shore);
        }
        bool before=TalkingToLocal;
        if(!before){outfitHost=-1;tradeOpen=false;CloseLesson();}
        Vector3? friendAt=room.Paired?(Vector3?)other:null;
        if(shore>=0 && hearths!=null){
            if(welcomeIsland>=0){
                if(welcomeIsland==shore)villagers.Welcome(clock);
                welcomeIsland=-1;
            }
            var house=hearths.addresses[shore];
            bool seated=houseSpot!=null && houseSpot.house==house && houseSpot.Sitting;
            villagers.Live(meadow,house,villageTime,clock,dt,p,friendAt,seated,sound,Site?.revision??0,newDayView);
            newDayView=false;
        }
        villagers.Tick(p,clock,dt,!indoors && TownSquare,friendAt);
        if(indoors && !before){villageClick=Answer.None;return false;}
        if(residentTrip>=0 && (!FindingResident || LocalPrompt))residentTrip=-1;
        if(!before && !LocalPrompt){villageClick=Answer.None;return false;}
        if(before && !TalkingToLocal){outfitHost=-1;tradeOpen=false;villageClick=Answer.None;return true;}
        if(TailorInput(shore) || LessonInput() || FolkTradeKeys(shore))return true;
        Answer choice=villageClick;villageClick=Answer.None;
        if(TalkingToLocal && (Input.GetKeyDown(KeyCode.B) || Input.GetKeyDown(KeyCode.Escape)))choice=Answer.Leave;
        else if(TalkingToLocal && Input.GetKeyDown(KeyCode.F))choice=Answer.Guide;
        else if(Input.GetKeyDown(KeyCode.E))choice=Answer.Next;
        if(!TalkingToLocal && choice!=Answer.Next)return false;
        if(choice!=Answer.None && (choice==Answer.Leave || villagers.Age>.12f || !before)){
            if(villagers.Choose(choice,rain,narrator.LetterComplete,pinned)){
                PlayUiTone(.112f,choice==Answer.Guide?1.23f:TalkingToLocal?1.05f:.92f);
                if(villagers.Showing==IslandFolk.Page.Craft){
                    var soundId=shore switch{
                        0=>IslandSound.Fx.Ceramic,1=>IslandSound.Fx.Paper,2=>IslandSound.Fx.Oar,
                        3=>IslandSound.Fx.Leaves,4=>IslandSound.Fx.Chimes,
                        5=>IslandSound.Fx.Whales,_=>IslandSound.Fx.Bamboo
                    };
                    CloseSound(soundId,.119f);
                }
            }
            travelSpeed=0;up=0;
        }
        return before || TalkingToLocal;
    }
    bool FolkCamera(ref Vector3 eye,ref Vector3 focus){
        if(!TalkingToLocal)return false;
        if(self.root.gameObject.activeSelf)self.root.gameObject.SetActive(false);
        villagers.Frame(view.aspect,ref eye,ref focus,out float lens);
        view.fieldOfView=lens;
        return true;
    }
    void DrawLocal(float w,float h){
        if(AtTailor){DrawOutfits(w,h);return;}
        if(CanStudy){DrawLesson(w,h);return;}
        if(tradeOpen){DrawTrade(w,h);return;}
        var i=villagers.Index;
        float width=Mathf.Min(887,w-110);
        var rect=new Rect((w-width)*.5f,h-191,width,166);
        Card(rect,.944f,9,UiBorderGold,UiMistDeep);
        float left=rect.x+36;
        var name=IslandFolk.Names[i];
        var place=NameOf(i)+"   ·   "+IslandFolk.Roles[i];
        DrawStyledText(new Rect(left,rect.y+10,104,34),name,textLeft,24,UiGold,1);
        DrawStyledText(new Rect(left+94,rect.y+13,287,30),place,textLeft,15,UiMuted,1);
        if(dew!=null && ActionButton(new Rect(rect.xMax-484,rect.y+10,120,32),"K   武学铺",false,true,1,15))lessonRequest=true;
        FolkShopButtons(rect);
        Hairline(left,rect.y+49,width-72);
        DrawStyledText(new Rect(left,rect.y+56,width-72,43),villagers.Line,textLeft,MeasureWidth(villagers.Line,textLeft,20)>width-72?18:20,UiIvory,1);
        var row=rect.yMax-56;
        if(ActionButton(new Rect(left,row,width-607,37),"E   "+villagers.Ask,true,false,1,16))villageClick=Answer.Next;
        if(villagers.Showing!=IslandFolk.Page.Directions &&
            ActionButton(new Rect(rect.xMax-558,row,208,37),"F   我该往哪儿走？",false,false,1,16))
            villageClick=Answer.Guide;
        if(DewReady && ActionButton(new Rect(rect.xMax-337,row,156,37),"I   试衣铺",false,true,1,16))
            OpenOutfits(i);
        if(ActionButton(new Rect(rect.xMax-168,row,132,37),"B   告辞",false,false,1,16))
            villageClick=Answer.Leave;
    }
}
