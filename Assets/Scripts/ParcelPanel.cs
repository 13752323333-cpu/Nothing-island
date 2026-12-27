using UnityEngine;
using static UnityEngine.Mathf;
using Cell=UnityEngine.Vector3Int;

public sealed partial class IslandGame {
    static readonly string[] ParcelTabs={"地形","木石","构件","田园","生灵","图纸"};
    static readonly string[] Headings={"北","东","南","西"};
    int parcelTab,slot,rotation;
    Make tool;
    bool area,dragging,moved,parcelGuide;
    float clickedAt;
    Vector3 dragStart;
    Cell? boxStart;
    Piece ParcelChoice=>(Piece)(1+parcelTab*8+slot);
    string aimText;
    void PickSlot(int tab,int index){
        parcelTab=(tab+6)%6;slot=(index+8)%8;
        tool=Make.Place;boxStart=null;
        if(parcelTab==5)area=false;
        PlayUiTone(.08f,1+slot*.03f);
    }
    void SetTool(Make next){
        tool=tool==next?Make.Place:next;boxStart=null;
        if(tool==Make.Paint && parcelTab>1){parcelTab=1;slot=0;}
        if(tool==Make.Place && parcelTab==5)area=false;
    }
    void AreaMode(){
        if(parcelTab==5 && tool==Make.Place)PickSlot(0,0);
        area=!area;boxStart=null;
    }
    bool ParcelInput(float dt){
        bool open=Input.GetKeyDown(KeyCode.P);
        if(!landscaping){
            if(!CanLandscape || !open)return false;
            OpenParcel();return true;
        }
        bool esc=Input.GetKeyDown(KeyCode.Escape);
        if(esc && parcelGuide){parcelGuide=false;return true;}
        if(esc && boxStart.HasValue){boxStart=null;return true;}
        if(open || esc || menu){
            CloseParcel();return true;
        }
        if(Input.GetKeyDown(KeyCode.F1))parcelGuide=!parcelGuide;
        if(parcelGuide){plots.Hide();travelSpeed=0;return true;}
        if(Input.GetKeyDown(KeyCode.G)){HomePort();return true;}
        if(Input.GetKeyDown(KeyCode.Tab))PickSlot(parcelTab+1,0);
        for(int i=0;i<8;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i)))PickSlot(parcelTab,i);
        if(Input.GetKeyDown(KeyCode.R))rotation=(rotation+1)%4;
        if(Input.GetKeyDown(KeyCode.F))AreaMode();
        if(Input.GetKeyDown(KeyCode.X))SetTool(Make.Erase);
        if(Input.GetKeyDown(KeyCode.C))SetTool(Make.Paint);
        if(Input.GetKeyDown(KeyCode.Z))ParcelUndo(false);
        if(Input.GetKeyDown(KeyCode.Y))ParcelUndo(true);
        float wheel=Input.mouseScrollDelta.y;
        if(Abs(wheel)>.01f)PickSlot(parcelTab,slot-(int)Sign(wheel));
        float scale=Min(Screen.width/1280f,Screen.height/720f);
        var mouse=Input.mousePosition;
        bool outside=mouse.y/scale<190 || (Screen.height-mouse.y)/scale<81 ||
            mouse.x<0 || mouse.x>Screen.width;
        if(!outside && Input.GetMouseButtonDown(1)){
            dragging=true;moved=false;clickedAt=Time.unscaledTime;dragStart=mouse;
        }
        bool remove=false;
        if(dragging){
            if((mouse-dragStart).sqrMagnitude>20 || Time.unscaledTime-clickedAt>.26f)moved=true;
            if(moved){
                yaw+=Input.GetAxisRaw("Mouse X")*3.1f*mouseSensitivity;
                pitch-=Input.GetAxisRaw("Mouse Y")*2.2f*mouseSensitivity*(invertY?-1:1);
            }
            if(!Input.GetMouseButton(1)){remove=!moved && Input.GetMouseButtonUp(1);dragging=false;}
        }
        ParcelMotion(dt);
        if(outside || dragging){aimText=null;plots.Hide();return true;}
        var ray=view.ScreenPointToRay(mouse);
        bool picked=plots.Pick(ray,ParcelChoice,out var hit);
        bool alt=Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
        if(alt && tool==Make.Place){
            hit=new ParcelView.Aim{next=Cell.FloorToInt(ray.GetPoint(10))};picked=true;
        }
        aimText=null;
        if(!picked){plots.Hide();return true;}
        var v=hit.existing?Site.Get(hit.target):default;
        if(hit.existing)aimText=TileHint(v);
        if(remove){
            if(boxStart.HasValue)boxStart=null;
            else if(hit.existing)Submit(new Order(hit.target,v.kind,Make.Erase));
            else ParcelNotice("原有的群岛景物会保留");
            return true;
        }
        var act=Input.GetKeyDown(KeyCode.B)?Make.Breed:Input.GetKeyDown(KeyCode.T)?Make.Follow:
            Input.GetKeyDown(KeyCode.E)?Make.Tend:Make.Place;
        if(act!=Make.Place && hit.existing){Submit(new Order(hit.target,v.kind,act));return true;}
        if(!parcelRoom.CanWrite || Site.locked){
            if(hit.existing)plots.Show(ParcelLand.Shape(hit.target,v),true);else plots.Hide();
            if(Input.GetMouseButtonDown(0))ParcelNotice(Site.locked?"家园只读":"正在参观，岛主可以开启共建");
            return true;
        }
        if(tool!=Make.Place && !hit.existing){plots.Hide();return true;}
        var q=tool==Make.Place?hit.next:hit.target;
        var order=new Order(boxStart??q,ParcelChoice,tool,rotation){b=q,offset=hit.lift};
        var error=PreviewParcel(order,out var edit);
        var bounds=new Bounds((Vector3)q+Vector3.one*.5f,Vector3.one);
        if(boxStart.HasValue)bounds.Encapsulate(new Bounds((Vector3)boxStart.Value+Vector3.one*.5f,Vector3.one));
        if(edit!=null && edit.after.Count>0 && tool==Make.Place){
            bool first=true;
            foreach(var pair in edit.after){
                var shape=ParcelLand.Shape(pair.Key,pair.Value);
                if(first){first=false;bounds=shape;}else bounds.Encapsulate(shape);
            }
        }
        plots.Show(bounds,error==null);
        if(string.IsNullOrEmpty(aimText) || area || parcelTab==5)
            aimText=error??(boxStart.HasValue?"再次点击确认    ·    "+edit.after.Count+" 格":
                area?"点击选取第一角":ParcelLand.Name(ParcelChoice)+"    ·    "+edit.after.Count+" 格");
        if(!Input.GetMouseButtonDown(0))return true;
        if(error!=null)ParcelNotice(error);
        else if(area && !boxStart.HasValue)boxStart=q;
        else Submit(order);
        return true;
    }
    string TileHint(TileData v){
        string label=ParcelLand.Name(v.kind);
        if(v.Animal)return label+"    "+v.level+" / 3    E "+(v.level<3?"喂食":"抚摸")+
            (v.turn==1?"    T 回窝":"    T 跟随")+"    B 繁育";
        if(v.Crop || v.Tree){
            if(v.Crop && v.level==0)return label+"    ·    E 浇水";
            if(v.Stage(Site.time)>=3)return label+(v.kind==Piece.Pine?"    ·    已长成":"    ·    E 收获");
            return label+"    ·    还需 "+Max(1,v.Seconds-(Site.time-v.start))+" 秒";
        }
        if(v.Tall)return "双扇门    ·    E "+(v.level==0?"开门":"关门");
        if(v.kind==Piece.Lantern)return "庭灯    ·    E "+(v.level==0?"熄灯":"点灯");
        if(v.kind==Piece.Bench || v.kind==Piece.Desk)return label+"    ·    退出营造后靠近按 I 使用";
        if(v.kind==Piece.Bed)return "耕地    ·    选种子，左键播种";
        return null;
    }
    void DrawParcelBadge(float w){
        if(journalAnim>.1f || menuAnim>.1f)return;
        if(current>=0 && current<7 && hearths!=null && villagers!=null && villagers.AtResidence &&
            villagers.Index==current && Time.time>=toastEnd){
            var yard=hearths.addresses[current];
            var card=new Rect(w*.5f-147,87,294,34);
            Pill(card,.9f,UiMistDeep,UiBorderGold);
            DrawStyledText(card,yard.name,text,16,UiIvory,1);
        }
        if(!CanLandscape)return;
        if(ActionButton(new Rect(w-190,StudyNearby()<0?67:112,164,34),parcelRoom.Guest?"P    访友营造":"P    营造家园",false,false,.91f,15))
            OpenParcel();
    }
    void DrawParcels(float w,float h){
        float cx=w*.5f,x=cx-595,y=h-178;
        void Center(Rect r,string s,int size,Color tint)=>DrawStyledText(r,s,text,size,tint,1);
        Card(new Rect(x,19,339,50),.94f,13,UiBorderGold);
        GlowDot(x+24,44,5,UiGold);
        bool homeIsle=(p-(Vector3)ParcelLand.Centre).sqrMagnitude<42*42;
        Center(new Rect(x+37,19,106,50),homeIsle?"家 园 岛":"随 地 营 造",19,UiIvory);
        Center(new Rect(x+140,19,192,50),"收成  "+Site.food+"      动物  "+Site.animals,16,UiCeladon);
        float r=cx+595;
        bool Button(string label,float width,bool active=false){
            r-=width;
            bool pressed=ActionButton(new Rect(r,24,width,40),label,false,active,1,15);
            r-=8;return pressed;
        }
        if(Button("P   退出",95)){CloseParcel();return;}
        if(Button("F1   指南",103,parcelGuide))parcelGuide=!parcelGuide;
        if(Button("回到群岛",104)){Return(home);return;}
        if(Button("G   家园岛",120,true))HomePort();
        if(room.Paired && room.Host){
            if(Button(parcelRoom.allowed?"已共建  ·  改为参观":"仅参观  ·  开启共建",174,parcelRoom.allowed)){
                parcelRoom.allowed=!parcelRoom.allowed;
                ParcelNotice(parcelRoom.allowed?"旅伴可以改建家园了":"旅伴现在只能参观");
            }
        }else if(parcelRoom.Guest)Button(parcelRoom.allowed?"共建中":"正在参观",106,parcelRoom.allowed);
        if(!parcelRoom.Guest){
            if(Button("Y   重做",90,Site.CanRedo))ParcelUndo(true);
            if(Button("Z   撤销",90,Site.CanUndo))ParcelUndo(false);
        }
        string hint=Time.unscaledTime<tipEnd?parcelTip:aimText;
        if(parcelTab==5 && !Site.HasPlan(slot) && !parcelGuide && tool==Make.Place && Time.unscaledTime>=tipEnd){
            int seller=BuildingTrade.Seller[slot];
            hint=NameOf(seller)+"    ·    "+BuildingTrade.Hint(slot);
        }
        if(!string.IsNullOrEmpty(hint) && !parcelGuide){
            float width=Clamp(MeasureWidth(hint,text,16)+60,220,900);
            var toastRect=new Rect(cx-width/2,y-44,width,35);
            Pill(toastRect,.94f,UiMistDeep,UiBorderGold);Center(toastRect,hint,16,UiIvory);
        }
        Card(new Rect(x,y,1190,161),.953f,16,UiBorderGold);
        for(int i=0;i<6;i++){
            if(ActionButton(new Rect(x+15+i*98,y+12,91,34),ParcelTabs[i],false,parcelTab==i,1,16))PickSlot(i,0);
        }
        if(ActionButton(new Rect(x+635,y+12,125,34),"R    朝"+Headings[rotation],false,false,1,15))rotation=(rotation+1)%4;
        if(ActionButton(new Rect(x+769,y+12,131,34),area?"F    框选中":"F    框选",false,area,1,15))AreaMode();
        if(ActionButton(new Rect(x+909,y+12,129,34),"C    换材质",false,tool==Make.Paint,1,15))SetTool(Make.Paint);
        if(ActionButton(new Rect(x+1047,y+12,127,34),"X    收回",false,tool==Make.Erase,1,15))SetTool(Make.Erase);
        for(int i=0;i<8;i++){
            var item=(Piece)(parcelTab*8+i+1);
            var rect=new Rect(x+15+i*146,y+56,138,56);
            bool selected=slot==i && tool!=Make.Erase;
            bool hover=rect.Contains(Event.current.mousePosition);
            Card(rect,1,9,selected?UiGold:UiBorderSoft,selected?new Color(.214f,.375f,.314f):hover?UiMistCard:UiMistDeep);
            bool locked=parcelTab==5 && !Site.HasPlan(i);
            var color=locked?new Color(.52f,.54f,.49f):ParcelArt.Tint(item);
            var chip=new Rect(rect.x+10,rect.y+15,27,27);
            void Swatch(Rect position,Color ink,float curve)=>GUI.DrawTexture(position,Texture2D.whiteTexture,
                ScaleMode.StretchToFill,true,0,ink,0,curve);
            Swatch(chip,Color.Lerp(color,Color.black,.35f),6);
            chip.height-=5;Swatch(chip,color,6);
            Swatch(new Rect(chip.x+4,chip.y+3,chip.width-8,3),Color.Lerp(color,Color.white,.38f),2);
            if(locked){
                Center(new Rect(rect.x+38,rect.y+5,86,25),ParcelLand.Name(item),16,selected?UiGold:UiIvory);
                Center(new Rect(rect.x+38,rect.y+28,86,23),"未购入",12,UiMuted);
            }else Center(new Rect(rect.x+39,rect.y,86,56),ParcelLand.Name(item),17,selected?UiGold:UiIvory);
            Center(new Rect(rect.x+112,rect.y+1,24,21),(i+1).ToString(),12,UiMuted);
            if(GUI.Button(rect,GUIContent.none,GUIStyle.none))PickSlot(parcelTab,i);
        }
        string help=boxStart.HasValue?"选择另一角确认范围     ·     Esc 取消     ·     最多 512 格":
            "左键放置      右键轻点收回 / 拖动环视      E 照料或开关      Tab 换页      滚轮选材      空格 / Shift 升降      Q 加速";
        Center(new Rect(x,y+117,1190,34),help,15,UiCeladon);
        if(!parcelGuide)return;
        var book=new Rect(cx-374,(h-100)*.5f-195,748,390);
        Card(book,.99f,10,UiBorderGold);
        Center(new Rect(book.x,book.y+12,748,51),"营 造 手 记",23,UiGold);
        string[] notes={
            "动身    G 到家园岛，或在原有岛屿加建。家园岛可挖掘，落脚处会保留。",
            "移动    WASD 平移，方向键转向。按住 Alt 可以在空中起第一格。",
            "图纸    U 查花草，Z 采集，带上雨露。与对应村民交谈时按 J 购买。",
            "建造    已购图纸可反复使用，R 转向。与村民交谈时按 H 去做客。",
            "批量    F 选两角铺满长方体。搭配 C 换材质或 X 收回。Z 撤销，Y 重做。",
            "耕作    直接播种，E 浇水。水渠照料四向两格，果树会再次结果。",
            "饲养    E 喂食三次。两只同类成年后，相距六格内按 B 繁育。T 跟随。",
            "起居    对准门、灯按 E。退出营造后，走到长椅或书案前按 I。",
            "同行    退出营造，Esc 打开双人同行。岛主可在上方开启或收回共建。"
        };
        for(int j=0;j<notes.Length;j++)DrawStyledText(new Rect(book.x+35,book.y+56+j*31,680,31),notes[j],textLeft,16,UiIvory,1);
        if(ActionButton(new Rect(cx-85,book.y+340,170,34),"继续营造",false,true))parcelGuide=false;
    }
}
