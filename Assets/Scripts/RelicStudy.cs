using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class IslandGame {
    readonly RelicLens study=new RelicLens();
    const int Below=9,Porch=16;
    bool CanReadAgain=>study.Site==Porch && rain.Awake && narrator.LetterComplete;
    int StudyNearby(){
        if(menu || transfer>=0 || trial!=null || duel.Active || journalOpen || ritual.Talking ||
            ritual.Raising || ride.Active || aloft || visitShore.Active || passage.Cover>.02f ||
            passage.Returning || Surfacing)return -1;
        if(deep.Active){
            if(deep.Story.Released)return -1;
            return deep.Story.InReach?Below+deep.Isle:-1;
        }
        if((!grounded && !ShoreHover) || swimming || current<0 || kin.Island!=current)return -1;
        int site=-1;
        float best=5.51f*5.51f;
        for(int i=0;i<kin.Sites.Length;i++){
            float d=(p-kin.Sites[i]).sqrMagnitude;
            if(d>=best)continue;
            site=i;best=d;
        }
        if(current==0 && (p-meadow.stories.spots[0]).sqrMagnitude<best)return Porch;
        return site;
    }
    bool StudyInput(float dt){
        // The orbit keys belong to the observer while a subject is in
        // focus. Do not also turn the normal camera behind the portrait.
        if(FollowingAnimal){
            velocity=Vector3.zero;travelSpeed=up=0;
            uiClickE=uiClickF=false;
            return true;
        }
        int id=Input.GetKey(KeyCode.T)?StudyNearby():-1;
        if(id<0 || Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.B)){
            study.Leave();return false;
        }
        if(id==Porch && CanReadAgain && Input.GetKeyDown(KeyCode.F) && ritual.ReadAgain()){
            study.Leave();return true;
        }
        if(id==study.Site && ReadingToy && Input.GetKeyDown(KeyCode.F)){
            study.Leave();
            StartTrial(current,rain.Restored(current,id));
            return true;
        }
        if(!study.Showing)witnessLens.Clear();
        bool drag=MouseLookReady || (!MouseLookCaptured && (Input.GetMouseButton(0)||Input.GetMouseButton(1)));
        float x=Axis(KeyCode.D,KeyCode.A)*dt*72;
        float y=Axis(KeyCode.W,KeyCode.S)*dt*48;
        if(drag){
            x-=Input.GetAxisRaw("Mouse X")*mouseSensitivity*3.2f;
            y-=Input.GetAxisRaw("Mouse Y")*mouseSensitivity*2.3f*(invertY?-1:1);
        }
        study.Turn(id,Input.GetKeyDown(KeyCode.E),x,y,-.61f*Input.GetAxisRaw("Mouse ScrollWheel"),dt);
        velocity=Vector3.zero;travelSpeed=up=0;
        uiClickE=uiClickF=false;
        return true;
    }
    void StudyCamera(float dt,ref Vector3 eye,ref Vector3 focus){
        if(study.Showing && StudyNearby()!=study.Site)study.Leave();
        // The reader can stand right against the sill. Keep their hair
        // and wings out of the fixed view of the paper and the knocker.
        bool looking=ritual.Visiting && kin.HasVisit(ritual.VisitIsland);
        bool visible=!study.Showing && !ritual.Threshold && !looking && !FollowingAnimal;
        if(self.root.gameObject.activeSelf!=visible)self.root.gameObject.SetActive(visible);
        if(menu || journalOpen)touchingInk=false;
        if(looking){
            kin.FrameVisit(ritual,view.aspect,ref eye,ref focus,out float lens);
            view.fieldOfView=lens;
            return;
        }
        SeaCamera(dt,ref eye,ref focus);
        if(!study.Showing)return;
        RelicView Frame(bool close)=>deep.Active?deep.Study(close):
            study.Site==Porch?meadow.stories.threshold.Study(close,rain.HomeAnswered):kin.Study(study.Site,close);
        study.Place(Frame(false),Frame(true),view.aspect,dt,ref eye,ref focus,out float fov);
        view.fieldOfView=fov;
    }
    string StudyWords(){
        bool detail=study.Close;
        if(deep.Active){
            var tide=deep.Story;
            switch(deep.Isle){
                case TideMoment.Shell:
                    return detail?tide.Opening>.9f?"壳里藏着个左手结。松开的线头一直垂到珍珠旁。":"壳缝里有一线暖光。你一动，它就往回缩。":
                        "海浪替它数过好多遍。每到第三声，它还是有点怕。";
                case TideMoment.Letter:
                    if(tide.Reading && study.Reverse)return "纸背有一圈铜锈。你瞧，墨水正顺着它往上爬。";
                    return detail?tide.Reading?"最末一列只有两个字。转到纸背，还有一点痕迹。":"七瓣花压进了封蜡里。细细的红绳还没有拆。":
                        "那天的水很静。瓶子绕了一圈，回到写信人的脚边。";
                case TideMoment.Ship:
                    return detail?"大衣裳牵着小衣裳。一转到背面，只剩一面帆。":
                        "岸上挂过一盏一模一样的灯。船远了，就拿两盏灯对一对方向。";
                case TideMoment.Bubbles:
                    return detail?"长，短，再长。齿口有一处磨平了，还沾着朱漆。":
                        "月牙里拴着一颗小珠子。每回开门，它都会轻轻撞一下。";
                case TideMoment.Pearl:
                    return detail?"里面映着一口钟。把头往旁边偏一点……看见了吗？":
                        "第一次赴约的人，把一粒沙放在了莲心。";
                case TideMoment.Whale:
                    return detail?"星光从眼角传到尾鳍。等它们一齐变成金色，就轮到你了。":
                        deep.Duet?"这回，两排星星隔着一拍游。小的那一排，游得好用力。":
                        "我在天上连过这七颗星。它们也记得我吗？";
                default:
                    return detail?tide.Opening>.72f?"伞还撑着。两双鞋的鞋尖都朝着门外。":"那个缺口，我在落英海的钥匙上见过。":
                        "门上缠着七圈红线。最外面那根，已经可以随风飘了。";
            }
        }
        if(study.Site==Porch){
            if(study.Reverse)return "门背上也有一道门闩。站在这一边，敲门的就换成我了。";
            if(detail)return rain.HomeAnswered?"门环上多了一截红线。风把它送回来了。":
                rain.Free(TideMoment.Bubbles)?"长，短，长。落英海那把钥匙，原来开的是家门。":"钥匙孔下面的木头有点发白。是谁摸黑找过它？";
            return "门槛上两道磨痕，隔得和那张椅子的两条腿一般远。";
        }
        if(ReadingToy)return ToyNote(detail);
        switch(study.Site){
            case 0:return detail?"左耳往你这儿偏了一点。它在听你的脚步。":"它替另一只小兔把身边的草也踩软了。";
            case 1:return detail?"第一朵垂下来，花心里就住进了一点灯火。":"风每次经过这里，都会踮起脚。";
            case 2:return detail?"灯纸上牵着手的两个人，永远坐在同一条船上。":"旧渡口有个规矩，最后一个回家的人，要替别人留一盏灯。";
            case 3:return detail?"它先鼓起胸脯。唱完两声，就把嘴闭上，等你。":"数一数翅上的光点。一边七颗，像镜渊里那头鲸。";
            case 4:return detail?"卷得最紧的那片叶子里，藏着一小滴晴天。":"每逢下雨，蕨叶就替草根下的小东西撑伞。";
            case 5:return detail?"「明天见」。一阵风来，三个字跟着点了点头。":"一根管子，记一天的风。一星期，刚好绕满一圈。";
            case 6:return detail?"角上还裹着一层绒。它让花先在这里歇一歇。":"它站在那棵树下，等最后一滴雨从叶尖落下来。";
            case 7:return detail?"花边缝着极细的金线。有人想把落下的春天缝回去。":"花瓣落下去，也可以是一只小鸟的新被子。";
            default:
                if(current==6)return detail?"红巾的线还没收。坐在这里的人，一会儿就回来。":"转过身去。有人想自己坐一会儿。";
                if(current==1)return detail?"「要是那天我……」刀尖到这里停住了。后面一小截木头还是平的。":
                    "有人在这里写信，写了半封，又把开头刻在了靠背上。";
                return detail?"七瓣花的中心嵌着一颗小小的青石。":"老木头被手心磨亮了。坐过这里的人，常常望着渡口。";
        }
    }
    void StudyBadge(float w){
        if(StudyNearby()<0)return;
        var frame=new Rect(w-155,69,129,37);
        Pill(frame,.76f,UiMistDeep,UiBorderSoft);
        Keycap(frame.x+10,frame.y+6,"T","按住细看",1,true,25);
    }
    void StudyCard(float w,float h){
        if(hidden)return;
        string subject=deep.Active?TideMoment.Titles[deep.Isle]:study.Site==Porch?"雾杉旧门":BreezeTrial.Subject(current,study.Site);
        string place=deep.Active?DeepSea.Names[deep.Isle]:NameOf(current);
        string line=StudyWords();
        var title=place+"    /    "+subject;
        var top=new Rect(28,26,Max(182,MeasureWidth(title,text,17)+54),43);
        Pill(top,.76f,UiMistDeep,UiBorderGold);
        DrawStyledText(top,title,text,17,UiGold,1);
        float width=Min(w-36,Max(CanReadAgain || ReadingToy?713:572,MeasureWidth(line,proseCenter,17)+67));
        var card=new Rect((w-width)*.5f,h-111,width,87);
        Card(card,.78f,13,UiBorderSoft,UiMistDeep);
        DrawStyledText(new Rect(card.x+14,card.y+6,width-28,36),line,proseCenter,17,UiIvory,1);
        Hairline(card.x+32,card.y+44,width-64);
        string action=study.Close?"E 看全貌":"E 看细节";
        if(CanReadAgain)action+="     F 重读来信";
        if(ReadingToy)action+=rain.Restored(current,study.Site)?"     F 再玩一次":"     F 开始玩";
        DrawStyledText(new Rect(card.x+14,card.y+46,width-28,36),
            "鼠标 / WASD 调角度     滚轮 缩放     "+action+"     F8 留影     松开 T 返回",text,14,UiCeladon,.93f);
    }
}
