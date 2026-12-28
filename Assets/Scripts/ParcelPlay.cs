using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using Cell=UnityEngine.Vector3Int;
using Fx=IslandSound.Fx;

public sealed partial class IslandGame {
    ParcelLand privateLand;
    ParcelView plots;
    ParcelLink parcelRoom;
    ParcelLand Site=>plots?.land;
    bool landscaping;
    string parcelTip;
    float tipEnd,writeAt;
    static string PlotPath=>Path.Combine(Application.persistentDataPath,"Homestead","islands-v1.bin");
    bool CanLandscape=>plots!=null && CanForage && !dewOpen && !deep.Active && !sailing &&
        !uiWantReturn && !uiWantCross && !swimming && (FlightRules.Free(rain) || parcelRoom.Guest);
    void ParcelNotice(string s){
        if(!landscaping){Say(s);return;}
        parcelTip=s;tipEnd=Time.unscaledTime+2.35f;
    }
    void KeepPlots(){
        if(privateLand==null || !privateLand.dirty)return;
        bool ok=privateLand.Save(PlotPath);
        writeAt=Time.unscaledTime+(ok?.85f:15);
        if(!ok)ParcelNotice("家园写入失败，请检查磁盘空间");
    }
    void LeaveFurniture(HearthMap.House h){
        if(houseSpot?.house==h)EndVisit();
        if(houseGuide?.house==h)houseGuide=null;
        if(offer?.house==h){offer=null;offerCount=0;}
    }
    void DisposePlots(){
        KeepPlots();parcelRoom?.Dispose();plots?.Dispose();
        plots=null;parcelRoom=null;privateLand=null;landscaping=false;
    }
    void ParcelStep(){
        if(craft==null || hearths==null)return;
        if(privateLand==null && FlightRules.Free(rain) && !Rear){
            privateLand=ParcelLand.Load(PlotPath,out var notice);
            if(notice!=null)ParcelNotice(notice);
            parcelRoom?.Dispose();parcelRoom=null;
        }
        if(privateLand==null && !room.Paired && parcelRoom==null)return;
        parcelRoom??=new ParcelLink(room,privateLand,GuestOrder,ParcelNotice);
        if(privateLand!=null){privateLand.time=ParcelLand.Now;privateLand.plans=dew.drawings&255;}
        parcelRoom.Step(Time.realtimeSinceStartupAsDouble);
        var site=parcelRoom.Guest?parcelRoom.guest:privateLand;
        if(Site!=site){
            bool returning=plots!=null && Site!=privateLand;
            CloseParcel();plots?.Dispose();plots=null;
            if(site!=null)plots=new ParcelView(site,meadow.trees.wood,craft,hearths,LeaveFurniture);
            if(returning){
                Return(home);Say("已离开旅伴的家园");
            }else if(parcelRoom.Guest && site!=null)Say("已来到岛主的世界    ·    长按 B 营造    G 去家园岛");
        }
        if(privateLand!=null && privateLand.dirty && Time.unscaledTime>=writeAt)KeepPlots();
        if(plots==null)return;
        plots.Flush();
        plots.Roam(clock,parcelRoom.Guest?other:p,p,wildlife,parcelRoom.Guest);
    }
    void OpenParcel(){
        if(!CanLandscape)return;
        dew.OpenBag(!parcelRoom.Guest);
        landscaping=true;parcelGuide=false;previewUntil=0;hidden=false;parcelTip=null;boxStart=null;dragging=false;
        rest=false;opening=up=travelSpeed=0;velocity=Vector3.zero;lowView=default;
        offer=houseGuide=null;offerCount=0;boom=0;flight.Reset();pitch=Clamp(pitch,22,48);
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        PlayUiTone(.13f,1.18f);
    }
    void CloseParcel(){
        if(!landscaping)return;
        landscaping=false;boxStart=null;dragging=false;previewEdit=null;plots?.Hide();
        pitch=Clamp(pitch,-23,61);boom=0;lowView=default;travelSpeed=0;
        KeepPlots();
    }
    void HomePort(){
        if(!landscaping || plots==null)return;
        if(!dew.Owns(IslandItems.Port)){ParcelNotice(FindGoods(IslandItems.Port));return;}
        boxStart=null;EndVisit();EndMail();
        meadow.wake.Clear();aloft=swimming=false;current=resident=haven=-1;
        yaw=face=0;pitch=28;opening=up=travelSpeed=boom=0;
        velocity=Vector3.zero;flight.Reset();lowView=default;
        plots.Flush();
        p=motor.Reset((Vector3)ParcelLand.Port+new Vector3(.5f,.15f,.5f));grounded=true;
        ParcelNotice("家园岛    ·    草地和岩层都可以挖开");
    }
    void ParcelMotion(float dt){
        yaw=(yaw+Axis(KeyCode.RightArrow,KeyCode.LeftArrow)*dt*91)%360;
        pitch=Clamp(pitch+Axis(KeyCode.DownArrow,KeyCode.UpArrow)*dt*60,-72,85);
        float rise=(RiseKey?1:0)-(Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift)?1:0);
        var move=Quaternion.Euler(0,yaw,0)*Vector3.ClampMagnitude(new Vector3(Axis(KeyCode.D,KeyCode.A),rise,Axis(KeyCode.W,KeyCode.S)),1);
        bool run=Input.GetKey(KeyCode.Q);
        var delta=move*(dt*(grounded && rise==0?FootTravel.Speed(run):run?15:5.5f));
        delta.y=Clamp(p.y+delta.y,-11,CloudFlight.Ceiling)-p.y;
        var prior=p;
        p=motor.Displace(delta);
        travelSpeed=(p-prior).magnitude/Max(dt,.001f);
        if(move.x*move.x+move.z*move.z>.01f)face=LerpAngle(face,Atan2(move.x,move.z)*Rad2Deg,1-Exp(-dt*15))%360;
        grounded=Abs(p.y-IslandContact.Surface(p))<.1f;
        if(!aloft && p.y>=137)aloft=true;
        if(aloft && p.y<105)aloft=false;
        meadow.chart.Floor(p,out current);
        if(HiddenCove.Above(p))current=HiddenCove.Index;
        if(aloft)current=-1;
    }
    Vector3 GuestFeet=>new Vector3(room.Friend.x,room.Friend.y,room.Friend.z);
    bool ParcelClear(Cell q,TileData tile){
        var b=ParcelLand.Shape(q,tile);
        b.Expand(-.048f);
        bool Touch(Vector3 at)=>b.Intersects(new Bounds(at+Vector3.up*.97f,new Vector3(1.04f,1.92f,1.04f)));
        if((ParcelLand.Solid(tile) || tile.Tall) && (Touch(p) || room.Paired && Touch(GuestFeet)))return false;
        if(Touch(HiddenCove.Spawn) || Touch(CloudFlight.Arrival) || craft.terrace && Touch(craft.Landing))return false;
        for(int i=0;i<6;i++)if(Touch(meadow.chart.Home(i)) || Touch(meadow.stories.spots[i]))return false;
        if(hearths.InYard(b))return false;
        if(Site.Natural(q).Block)return true;
        return plots.Free(b);
    }
    string Draft(Order order,Vector3 at,out ParcelLand.Edit edit){
        edit=null;
        if(Site==null || (at-(Vector3)order.a).sqrMagnitude>32*32 || (at-(Vector3)order.b).sqrMagnitude>32*32)
            return "飞近一点再试";
        return Site.Plan(order,out edit)??Site.Check(edit,order.verb,ParcelClear);
    }
    Order previewOrder;
    ParcelLand.Edit previewEdit;
    string previewIssue;
    int previewRev;
    float previewUntil;
    string MissingSupply(Order order){
        int id=order.verb switch{
            Make.Erase=>IslandItems.Erase,Make.Paint=>IslandItems.Paint,Make.Tend=>IslandItems.Tend,
            Make.Follow=>IslandItems.Follow,Make.Breed=>IslandItems.Breed,_=>(int)order.kind
        };
        if(!dew.Owns(id))return FindGoods(id);
        if(order.verb==Make.Paint && !dew.Owns((int)order.kind))return FindGoods((int)order.kind);
        return null;
    }
    string PreviewParcel(Order order,out ParcelLand.Edit edit){
        var missing=MissingSupply(order);
        if(missing!=null){edit=null;return missing;}
        // The authoritative command always rechecks the live capsule and scene.
        if(Time.unscaledTime>=previewUntil || previewRev!=Site.revision || order.a!=previewOrder.a ||
            order.b!=previewOrder.b || order.verb!=previewOrder.verb || order.kind!=previewOrder.kind ||
            order.offset!=previewOrder.offset || order.turn!=previewOrder.turn){
            previewIssue=Draft(order,p,out previewEdit);
            previewOrder=order;previewRev=Site.revision;previewUntil=Time.unscaledTime+.17f;
        }
        edit=previewEdit;
        return previewIssue;
    }
    string GuestOrder(Order cmd){
        if(!room.Paired || !room.Host || Site!=privateLand)return "请等待家园就绪";
        return CarryOut(cmd,GuestFeet);
    }
    string CarryOut(Order cmd,Vector3 builder){
        var error=Draft(cmd,builder,out var edit);
        if(error!=null)return error;
        var k=cmd.verb==Make.Erase?Site.Get(cmd.a).kind:cmd.kind;
        Site.Commit(edit);
        var fx=k==Piece.Water || new TileData(k).Crop && cmd.verb==Make.Tend?Fx.Ripple:
            k==Piece.Gate?Fx.Axle:k==Piece.Lantern?Fx.Chimes:k==Piece.Hare?Fx.Hare:
            k==Piece.Deer?Fx.Fawn:k==Piece.Fox?Fx.Fox:k==Piece.Finch?Fx.Finch:k==Piece.Owl?Fx.Owl:
            k>=Piece.Cottage?Fx.Chimes:k>=Piece.Tulip?Fx.Leaves:k>=Piece.Bed || k<=Piece.Sand?Fx.Soil:
            k<=Piece.BlueBrick?Fx.Rock:Fx.Chop;
        sound?.Play(fx,(Vector3)cmd.a+Vector3.one*.5f,.36f,30,.07f,.95f+Repeat(clock,.13f));
        if(cmd.verb!=Make.Place || edit.after.Count>1)ParcelNotice(edit.label+(edit.after.Count>1?"    ·    "+edit.after.Count+" 格":""));
        return null;
    }
    void Submit(Order cmd){
        string error=MissingSupply(cmd)??(parcelRoom.Guest?parcelRoom.Ask(cmd):CarryOut(cmd,p));
        if(error!=null)ParcelNotice(error);else boxStart=null;
    }
    void ParcelUndo(bool forward){
        boxStart=null;
        if(parcelRoom.Guest){ParcelNotice("只有房主可以撤销或重做");return;}
        string error=Site.Recall(forward,ParcelClear,out var patch);
        ParcelNotice(error??((forward?"已重做":"已撤销")+"    ·    "+patch.Count+" 格"));
        if(error==null)PlayUiTone(.14f,forward?1.2f:.82f);
    }
}
