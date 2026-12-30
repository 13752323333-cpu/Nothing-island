#if VALE_REVIEW
using Input=ReviewControls;
#endif
using UnityEngine;
using static UnityEngine.Mathf;
using I=IslandItems;

// Logical coordinates are shared by input, rendering and the interaction tests.
internal static class PackGeometry {
    internal const int Library=Satchel.Size, Columns=9;
    internal const float Pitch=78,Radius=258,Inner=86,Orbit=172;
    internal static Vector2 Origin(float w,float h)=>new Vector2((w-1280)*.5f,(h-720)*.5f);
    internal readonly struct Frame {
        internal readonly Vector2 origin;
        internal Frame(float w,float h){origin=Origin(w,h);}
        internal Rect Box(float x,float y,float width,float height)=>new Rect(x+origin.x,y+origin.y,width,height);
        internal Rect Slot(int address,int page=0){
            var r=PackGeometry.Slot(address,page);
            r.position+=origin;
            return r;
        }
    }
    internal static Vector2 ToCanvas(Vector2 mouse,float width,float height){
        float scale=Max(.001f,Min(width/1280f,height/720f));
        return new Vector2(mouse.x,height-mouse.y)/scale-Origin(width/scale,height/scale);
    }
    internal static readonly Vector2 Dial=new Vector2(599,355);
    internal static Vector2 Ray(int i,int n){
        float a=i*(2*PI/n);
        return new Vector2(Sin(a),-Cos(a));
    }
    internal static int Sector(Vector2 point,int count,bool extend=false){
        Vector2 d=point-Dial;
        float d2=d.sqrMagnitude;
        if(count<1 || d2<Inner*Inner || !extend && d2>Radius*Radius)return -1;
        return Index(Atan2(d.x,-d.y),count);
    }
    internal static int Index(float angle,int count)=>(RoundToInt(angle*(count/(2*PI)))+count)%count;
    internal static Rect Slot(int address,int page=0){
        if(address<Library){
            bool hot=address<Satchel.Hot;
            int i=hot?address:address-Satchel.Hot;
            return new Rect(221+i%Columns*Pitch,hot?527:199+i/Columns*Pitch,72,72);
        }
        if(page<=0 || page>=I.Pages.Length)return default;
        int cell=address-Library,row=cell/Columns,col=cell%Columns;
        var rows=I.Pages[page];
        if(row>=rows.Length || col>=rows[row].count)return default;
        int n=rows[row].count;
        if(rows.Length==1){n=(n+1)/2;row=col/n;col%=n;}
        float stepX=702f/n,stepY=234f/Max(2,rows.Length);
        return new Rect(221+col*stepX,199+row*stepY,stepX-6,stepY-6);
    }
    internal static int Hit(Vector2 point,int page){
        if(point.x<221 || point.x>917 || point.y<199 || point.y>599)return -1;
        int col=FloorToInt((point.x-221)/Pitch);
        if(Slot(col).Contains(point))return col;
        if(page>0){
            for(int cell=Library;cell<Library+27;cell++)if(Slot(cell,page).Contains(point))return cell;
            return -1;
        }
        int row=FloorToInt((point.y-199)/Pitch);
        if(row<0 || row>=3)return -1;
        int slot=Satchel.Hot+row*Columns+col;
        return Slot(slot).Contains(point)?slot:-1;
    }
}

public sealed partial class IslandGame {
    enum PackMode:byte { Shut,Wheel,Bag,Ranch,Wardrobe }
    enum PackKey:byte { None,Waiting,Tap,Hold }
    struct PackPress {
        bool tracking;
        float started;
        internal PackKey Read(bool down,bool held,float now){
            if(down){tracking=true;started=now;}
            if(!tracking)return PackKey.None;
            if(held && now-started<.22f)return PackKey.Waiting;
            tracking=false;
            return held?PackKey.Hold:PackKey.Tap;
        }
    }
    PackPress packPressB;
    PackMode packMode;
    bool PackShowing=>packMode!=PackMode.Shut;
    int packBlockFrame=-1;
    bool packWaitMouse,packDirty,packHeld,packAimed,packPinned;
    bool PackBlocking=>PackShowing || packBlockFrame==Time.frameCount || packWaitMouse;
    int packPage,packRow,packFocus=-1,packPress=-1,packLast=-1;
    float packOpened,packLastAt,packTipEnd;
    Vector2 packMouse,packStart,packPressAt;
    string packTip;
    Satchel Bag=>dew.bag;
    static bool RiseKey=>TravelKey(KeyCode.Space) || TravelKey(KeyCode.LeftControl) || TravelKey(KeyCode.RightControl);
    static bool ShiftKey=>TravelKey(KeyCode.LeftShift) || TravelKey(KeyCode.RightShift);
    static int PackNumber(){
        for(int i=0;i<9;i++)if(Input.GetKeyDown(KeyCode.Alpha1+i) || Input.GetKeyDown(KeyCode.Keypad1+i))return i;
        return -1;
    }
    static Vector2 PackPointer()=>PackGeometry.ToCanvas(UnityEngine.Input.mousePosition,Screen.width,Screen.height);
    const float GutterRadius=323;
    int WheelCount=>packPage==0?Satchel.Hot:I.Pages[packPage][packRow].count;
    int WheelItem(int sector)=>packPage==0?Bag.At(sector).id:I.Pages[packPage][packRow].At(sector);
    int PackItem(int cell){
        if(cell<PackGeometry.Library)return Bag.At(cell).id;
        int slot=cell-PackGeometry.Library;
        var page=I.Pages[packPage];
        return slot/9<page.Length?page[slot/9].At(slot%9):0;
    }
    int PackSelection=>packMode==PackMode.Wheel?WheelItem(packFocus):PackItem(packFocus);
    void PackNote(string value){
        packTip=value;packTipEnd=Time.unscaledTime+2.3f;PlayUiTone(.065f,.92f);
    }
    void ResetPackHand(){
        handSource=packPress=-1;handAmount=0;packLast=-1;
    }
    void PageOfBag(int page,int row=0){
        packPage=(page+I.Pages.Length)%I.Pages.Length;
        int rows=Max(1,I.Pages[packPage].Length);
        packRow=(row+rows)%rows;
        packFocus=packMode==PackMode.Wheel?-1:packPage==0?0:PackGeometry.Library+9*packRow;
        packTip=null;packAimed=packPinned=false;
        ResetPackHand();packStart=packMouse=PackPointer();
    }
    void OpenPack(bool wheel,int page=0,int row=0){
        if(!CanPack)return;
        if(!PackShowing){
            dew.OpenBag(CanPackBuild && !parcelRoom.Guest);
            travelSpeed=0;velocity=Vector3.zero;up=0;holdDew=0;dragging=false;
            uiClickE=uiClickF=false;aimText=null;plots?.Hide();parcelGuide=false;
            lastCursorFree=true;lookCapture.Suspend();UnlockMouseLook();
            packDirty=false;
        }
        packMode=wheel?PackMode.Wheel:PackMode.Bag;
        PageOfBag(page,row);
        packOpened=Time.unscaledTime;
        packPressB=default;
        packHeld=wheel && Input.GetKey(KeyCode.B);
        PlayUiTone(.11f,wheel?1.16f:1.04f);
    }
    void OpenDial(){
        if(dewOpen && dewTab==1){OpenPack(true,I.HomePage,pieceChoice==0 || pieceChoice>6?1:0);return;}
        if(landscaping){
            int id=CurrentTool;
            int row=tool!=Make.Place?0:id<25?(id-1)/8:id<41?(id-25)/8:0;
            OpenPack(true,I.Page(id),row);
        }else OpenPack(true);
    }
    void EndPack(){
        packPressB=default;
        if(!PackShowing)return;
        packMode=PackMode.Shut;packTip=null;
        packBlockFrame=noHuntFrame=Time.frameCount;
        packWaitMouse=Input.GetMouseButton(0) || Input.GetMouseButton(1);
        ResetPackHand();packHeld=false;
        if(packDirty)dew?.Save();
        packDirty=false;
    }
    void NextPackRow(int delta){
        int row=packRow+delta;
        if(row>=Max(1,I.Pages[packPage].Length))PageOfBag(packPage+1);
        else if(row<0)PageOfBag(packPage-1,-1);
        else PageOfBag(packPage,row);
    }
    bool PackInput(){
        if(!PackShowing && packWaitMouse){
            packWaitMouse=Input.GetMouseButton(0) || Input.GetMouseButton(1);
            packBlockFrame=Time.frameCount;return true;
        }
        if(!WindowFocused){
            packPressB=default;packHeld=false;
            return PackShowing;
        }
        if(!CanPack){
            packPressB=default;
            if(!PackShowing)return false;
            EndPack();return true;
        }
        if(WardrobeInput())return true;
        bool b=Input.GetKeyDown(KeyCode.B);
        if(Input.GetKeyDown(KeyCode.F6)){
            if(packMode==PackMode.Ranch)EndPack();else OpenRanch();
            return true;
        }
        if(packMode==PackMode.Ranch){
            if(Input.GetKeyDown(KeyCode.Escape))EndPack();
            else if(b)OpenPack(false);
            return true;
        }
        bool wheel=packMode==PackMode.Wheel;
        var key=packPressB.Read(b && !wheel,Input.GetKey(KeyCode.B),Time.unscaledTime);
        if(Input.GetKeyDown(KeyCode.Escape)){key=PackKey.None;packPressB=default;}
        if(key==PackKey.Waiting)return true;
        if(!PackShowing){
            if(key==PackKey.Tap)OpenPack(false);
            else if(key==PackKey.Hold)OpenDial();
            else if(!landscaping && !dewOpen && Input.GetKeyDown(KeyCode.P) && CanLandscape)OpenPack(true,I.BuildPage);
            else return false;
            return true;
        }
        bool right=Input.GetMouseButtonDown(1);
        if(Input.GetKeyDown(KeyCode.Escape) || right && wheel){
            if(handSource>=0)ResetPackHand();
            else EndPack();
            return true;
        }
        if(wheel && b || key==PackKey.Tap){
            if(wheel)OpenPack(false);
            else EndPack();
            return true;
        }
        bool enter=Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);

        if(key==PackKey.Hold && handSource<0){OpenPack(true,packPage,packRow);return true;}
        var pointer=PackPointer();
        bool mouseMoved=(pointer-packMouse).sqrMagnitude>.25f;
        packMouse=pointer;
        int number=PackNumber();
        float scroll=UnityEngine.Input.mouseScrollDelta.y;
        int pageStep=Input.GetKeyDown(KeyCode.Tab)?(ShiftKey?-1:1):
            Input.GetKeyDown(KeyCode.D)?1:Input.GetKeyDown(KeyCode.A)?-1:0;
        if(handSource<0 && pageStep!=0){PageOfBag(packPage+pageStep);return true;}
        if(!wheel){
            if(handSource<0 && Abs(scroll)>.01f)PageOfBag(packPage-(int)Sign(scroll));
            BagInput(pointer,mouseMoved,number,enter,right);return true;
        }
        if(number>=0 && number<WheelCount){ChooseItem(WheelItem(number));return true;}
        if(Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.UpArrow)){
            NextPackRow(Input.GetKeyDown(KeyCode.DownArrow)?1:-1);return true;
        }
        int change=Abs(scroll)>.01f?-(int)Sign(scroll):
            Input.GetKeyDown(KeyCode.RightArrow)?1:Input.GetKeyDown(KeyCode.LeftArrow)?-1:0;
        if(change!=0){
            packFocus=packFocus<0?(change>0?0:WheelCount-1):(packFocus+change+WheelCount)%WheelCount;
            packAimed=true;
        }else if(mouseMoved){
            packAimed=(pointer-packStart).sqrMagnitude>144;
            bool away=(pointer-PackGeometry.Dial).sqrMagnitude>GutterRadius*GutterRadius;
            int hit=PackGeometry.Sector(pointer,WheelCount,packHeld && packAimed);
            if(hit>=0 || packHeld || (pointer-PackGeometry.Dial).sqrMagnitude<PackGeometry.Inner*PackGeometry.Inner)
                packFocus=away?-1:hit;
        }
        if(Input.GetMouseButtonDown(0)){
            int target=PackGeometry.Sector(pointer,WheelCount);
            if(target>=0){ChooseItem(WheelItem(target));return true;}
            if((pointer-PackGeometry.Dial).sqrMagnitude<PackGeometry.Inner*PackGeometry.Inner){
                OpenPack(false);return true;
            }
        }
        bool released=packHeld && !Input.GetKey(KeyCode.B);
        if(released)packHeld=false;
        bool flick=(pointer-packStart).sqrMagnitude>=110*110;
        if(enter || released && packAimed && packFocus>=0 && (flick || Time.unscaledTime-packOpened>=.18f)){
            if(packFocus>=0)ChooseItem(WheelItem(packFocus));
            else EndPack();
        }
        return true;
    }
    // The item stays at its source until a successful drop. Closing the bag
    // or cancelling a split cannot lose, duplicate or charge anything.
    int handSource=-1,handAmount,handLast=-1;
    void PackEdited(){
        packDirty=true;packLast=-1;packTip=null;
        PlayUiTone(.06f,1.22f);
    }
    bool FromShelf(int address,int to){
        int id=PackItem(address);
        if(!PackEquippable(id)){
            PackNote(PackLock(id));return false;
        }
        if(Bag.Pin(id,to))return true;
        PackNote("请先腾出一个位置");return false;
    }
    void PutOnBar(int address,int to){
        if(PackItem(address)==0)return;
        if(address>=PackGeometry.Library?FromShelf(address,to):Bag.Move(address,to)){
            PackEdited();packFocus=to;packPinned=true;
        }
    }
    void ShiftPackItem(int address){
        if(PackItem(address)==0)return;
        if(address>=PackGeometry.Library){
            int old=Bag.Find(PackItem(address));
            if(old>=0 && old<Satchel.Hot){packFocus=old;return;}
            for(int i=0;i<Satchel.Hot;i++)if(Bag.At(i).id==0){PutOnBar(address,i);return;}
            PackNote("快捷栏已满，按 1–9 换入");return;
        }
        if(Bag.QuickMove(address))PackEdited();
        else PackNote("另一栏没有空位");
    }
    void SplitPack(int from){
        var src=Bag.At(from);
        if(!src.Loose)return;
        handSource=handLast=from;handAmount=(src.count+1)/2;packPress=-1;
    }
    void PlaceSplit(int to,bool one){
        if(to==handSource){ResetPackHand();return;}
        if(!Satchel.InRange(to))return;
        int before=Bag.At(handSource).count;
        int amount=one?1:handAmount;
        if(Bag.At(to).id!=0 && Bag.At(to).id!=Bag.At(handSource).id){
            PackNote("请放到空格或同种花草上");return;
        }
        if(!Bag.Move(handSource,to,amount)){PackNote("这一叠已满");return;}
        handAmount-=before-Bag.At(handSource).count;
        PackEdited();
        if(handAmount<=0)ResetPackHand();
    }
    // Navigation mirrors what is drawn. One wheel of items becomes two
    // short rows on the catalogue page, with the quickbar underneath.
    void MovePackFocus(int dx,int dy){
        bool hot=packFocus<Satchel.Hot;
        var rows=I.Pages[packPage];
        bool folded=rows.Length==1;
        int height=packPage==0?3:folded?2:rows.Length;
        int start=packPage==0?Satchel.Hot:PackGeometry.Library;
        int index=hot?Max(0,packFocus):packFocus-start;
        int stride=folded?(rows[0].count+1)/2:9;
        int row=hot?height:index/stride,col=hot?index:index%stride;
        row=(row+dy+height+1)%(height+1);
        int cols=row==height || packPage==0?9:folded?Min(stride,rows[0].count-row*stride):rows[row].count;
        col=(Min(cols-1,col)+dx+cols)%cols;
        packFocus=row==height?col:start+row*stride+col;
        if(packPage>0 && row<height)packRow=folded?0:row;
        packPinned=true;
    }
    void BagInput(Vector2 point,bool moved,int number,bool enter,bool right){
        int cell=PackGeometry.Hit(point,packPage);
        if(cell>=PackGeometry.Library && PackItem(cell)==0)cell=-1;
        bool left=Input.GetMouseButtonDown(0);
        if(cell>=0 && (left || right || moved && (!packPinned || packPress>=0 || handSource>=0))){
            packFocus=cell;
            if(cell>=PackGeometry.Library)packRow=(cell-PackGeometry.Library)/9;
        }
        if(handSource>=0){
            if(left || right)PlaceSplit(cell,right);
            else if(Input.GetMouseButton(1) && cell>=0 && cell!=handLast && cell!=handSource)
                PlaceSplit(cell,true);
            if(cell>=0)handLast=cell;
            return;
        }
        int dx=Input.GetKeyDown(KeyCode.LeftArrow)?-1:Input.GetKeyDown(KeyCode.RightArrow)?1:0;
        int dy=Input.GetKeyDown(KeyCode.UpArrow)?-1:Input.GetKeyDown(KeyCode.DownArrow)?1:0;
        if(dx!=0 || dy!=0)MovePackFocus(dx,dy);
        if(enter){if(PackSelection!=0)ChooseItem(PackSelection);return;}
        if(number>=0){PutOnBar(cell>=0?cell:packFocus,number);return;}
        if(Input.GetKeyDown(KeyCode.Delete)){RemoveShortcut();return;}
        if(Input.GetKeyDown(KeyCode.T)){TidyBag();return;}
        if(right && cell>=0){
            if(Bag.At(cell).Loose)SplitPack(cell);
            else if(PackItem(cell)!=0)ChooseItem(PackItem(cell));
            return;
        }
        if(left && cell>=0 && PackItem(cell)!=0){
            if(ShiftKey){ShiftPackItem(cell);return;}
            if(packLast==cell && Time.unscaledTime-packLastAt<.32f){
                packLast=packPress=-1;ChooseItem(PackItem(cell));return;
            }
            packPress=cell;packPressAt=point;packPinned=true;
        }
        if(packPress>=0 && Input.GetMouseButtonUp(0)){
            int from=packPress;packPress=-1;
            if(from==cell){
                packPinned=true;packLast=cell;packLastAt=Time.unscaledTime;return;
            }
            packLast=-1;
            if(!Satchel.InRange(cell))return;
            if(from>=PackGeometry.Library?FromShelf(from,cell):Bag.Move(from,cell))PackEdited();
        }
        if(!Input.GetMouseButton(0))packPress=-1;
    }
    void TidyBag(){
        ResetPackHand();Bag.Tidy();PackEdited();PackNote("已合并同类物品，快捷栏保持不变");
    }
    void RemoveShortcut(){
        if(Bag.Unpin(packFocus)){
            ResetPackHand();PackEdited();PackNote("已移出，仍可从分类中取用");
        }
    }
}
