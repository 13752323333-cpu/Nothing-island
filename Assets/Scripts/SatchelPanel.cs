using UnityEngine;
using static UnityEngine.Mathf;
using I=IslandItems;
using G=PackGeometry;

public sealed partial class IslandGame {
    void PackText(Rect r,string caption,int size,Color tint,GUIStyle style=null,float alpha=1)=>
        DrawStyledText(r,caption,style??text,size,tint,alpha);
    static Rect PackSquare(Vector2 point,float size)=>new Rect(point.x-size*.5f,point.y-size*.5f,size,size);
    System.Threading.Tasks.Task<SatchelArt> packingArt;
    SatchelArt packArt;
    void PrepareSatchelArt(){
        // CPU work overlaps the character picker. The worker touches only
        // numbers, colour buffers and static item data, never scene objects.
        if(packingArt==null && packArt==null)
            packingArt=System.Threading.Tasks.Task.Run(SatchelArt.Prepare);
    }
    SatchelArt PackArt{
        get{
            if(packArt==null){
                packArt=packingArt==null?SatchelArt.Prepare():packingArt.GetAwaiter().GetResult();
                packingArt=null;
            }
            return packArt;
        }
    }
    void PackIcon(int id,Rect rect,float opacity=1){
        if(id<=0 || Event.current.type!=EventType.Repaint)return;
        var old=GUI.color;
        GUI.color=WithAlpha(old,opacity);
        GUI.DrawTextureWithTexCoords(rect,PackArt.atlas.Texture(),SatchelArt.UV(id),true);
        GUI.color=old;
    }
    void ReleaseSatchelArt(){
        packArt?.Release();packArt=null;packingArt=null;
    }
    static void Lacquer(Rect r,Color tint,float radius=0,float stroke=0){
        GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,tint,stroke,radius);
    }
    void PackRule(G.Frame frame,float x,float y,float width){
        Lacquer(frame.Box(x,y,width,1),WithAlpha(UiBorderGold,.48f));
        PackIcon(SatchelArt.Star,frame.Box(x+width*.5f-7,y-7,14,14));
    }
    void SealRing(Vector2 center,float size){
        Rect bounds=PackSquare(center,size);
        Lacquer(bounds,new Color(.072f,.132f,.123f,.85f),size*.5f);
        Lacquer(bounds,WithAlpha(UiBorderGold,.8f),size*.5f,1.4f);
        Lacquer(PackSquare(center,size-10),WithAlpha(UiBorderGold,.34f),size*.5f,1);
    }
    void WheelRim(int count,Vector2 center){
        if(Event.current.type!=EventType.Repaint)return;
        int i=count-6;
        var dial=PackSquare(center,544);
        GUI.DrawTexture(dial,PackArt.discs[i].Texture());
        if(packFocus<0)return;
        var wedge=PackArt.petals[i][packFocus];
        var rect=wedge.bounds;
        rect.position+=dial.position;
        GUI.DrawTexture(rect,wedge.Texture());
    }
    string PackDescribe(int id){
        if(id==0)return "从左侧选择分类，找到想带在身边的物品。";
        if(id<=16)return "可逐格放置或框选铺设。选好后用 C 给已有地块换材质。";
        if(id<=40)return id switch{
            17=>"铺出台阶，接起高低错落的地面。R 改变朝向。",
            18=>"把斜面接成屋脊。R 改变坡向。",
            19=>"木格窗适合嵌在墙面，向着有光的一边。",
            20=>"围出一座小院，也可以用来圈出牧场。",
            21=>"留出两格高度。放好后对准门按 E 开关。",
            22=>"天晚了，为来客留一盏灯。对准按 E 点亮或熄灭。",
            23 or 24=>"放置后退出营造，靠近按 I 使用。",
            25=>"用耕地种下金麦、胡萝卜、南瓜或红莓。",
            30=>"自动浇灌前后左右两格内的作物。",
            <=29=>"种在耕地上，按 E 浇水。成熟后再按 E 收获。",
            31 or 32=>"沿着田埂、篱边或小径栽种。",
            33=>"落下树苗，等它慢慢长成松树。",
            34 or 35=>"果实成熟时按 E 收获。采过的果树会再次结果。",
            _=>"家园动物。E 喂食，T 让它跟随或回窝。长大后可用繁育工具。"
        };
        if(id<I.Home){
            int plan=id-41;
            return Site!=null && Site.HasPlan(plan)?"已学会，可反复建造。R 转向，确认占地后左键放置。":
                NameOf(BuildingTrade.Seller[plan])+" · "+BuildingTrade.Merchant(BuildingTrade.Seller[plan])+
                "\n对话按 J 购买\n"+BuildingTrade.Materials(plan);
        }
        if(I.Garden(id)){
            if(id==I.Clear)return "选择树冠小屋中的位置，收起原有摆件。以后仍可放回。";
            string own=PackUnowned(id)?"确认摆放时兑换，需 "+DewLedger.Cost(I.Furniture(id)+12)+" 雨露。":"已获得，可重复摆放。";
            return "树冠小屋 · "+own+"\n先选位置试摆，按 R 转向。";
        }
        if(id<I.Herb){
            int i=id-I.Wear;
            return DewLedger.Slots[i/3]+" · "+(OnBody(id)?"已穿戴，再选一次即可取下。":
                dew.Has(i)?"已获得，可随时更换。":"需 "+DewLedger.Cost(i)+" 雨露。兑换后可反复穿戴。");
        }
        if(id<I.Flower)return "携带 "+dew.herbs[id-I.Herb]+" / 99    ·    每叠 64\n用于调制花露、岛民委托和交换图纸。选择后引路至采集点。";
        if(id<I.Pet){
            int i=id-I.Flower;
            return DewLedger.Scent[i]+"。\n"+(dew.Made(i)?"已获得，启用不再消耗材料。":i<3?dew.Ingredients(i):"七封委托的回礼。");
        }
        if(id<I.Bell)return DewFriends[id-I.Pet]+"\n"+(OnBody(id)?"正在同行。":"唤来后可以一起旅行。");
        return id switch{
            I.Bell=>"让风铃与附近的遗迹、回忆和潮声共鸣。",
            I.Compass=>"显示或收起光路，跟随指引前往下一站。",
            I.Chart=>"翻阅岛屿地图、旅途进度和来信。",
            I.Camera=>"藏起界面，拍下眼前的岛屿，存入 Photos。",
            I.Florist=>"查看花露配方、寻找花草或承接七岛委托。",
            I.Memories=>"光种  "+Count()+" / 18\n重看旅途中收下的信物与故事。",
            I.Trails=>"查看雨后委托、地图宝箱和旅途中的收藏。",
            I.Ink=>"查看净化记录，寻找仍沾着墨迹的生灵。",
            I.Erase=>"瞄准已有物件，左键收回。F 框选范围，Z 撤销。",
            I.Paint=>"选好地形或木石后换材质。也可以选材后按 C。",
            I.Tend=>"左键浇水、收获、喂食或开关门灯。喂食会消耗家园收成。",
            I.Follow=>"选择家园小动物，让它跟着岛主走，或回到窝边。",
            I.Breed=>"两只成年同类相距六格以内，消耗两份收成。",
            _=>"立刻前往家园岛。这里有一片可开挖和改建的草坡。"
        };
    }
    static readonly int[] BagSymbols={SatchelArt.Bag,I.Bell,I.Herb,I.Wear+3,I.Pet+2,1,26,41,53,I.Erase};
    void PackTabs(G.Frame frame,bool wheel){
        Card(frame.Box(39,82,155,554),.98f,14,UiBorderGold);
        PackText(frame.Box(39,90,155,44),wheel?"轮 盘":"背 包",25,UiGold);
        PackRule(frame,58,136,117);PackRule(frame,58,374,117);
        for(int i=0;i<I.Pages.Length;i++){
            var r=frame.Box(51,143+i*46+(i>=5?12:0),131,40);
            bool hover=r.Contains(Event.current.mousePosition),focus=i==packPage;
            if(hover || focus){
                Lacquer(r,focus?new Color(.18f,.34f,.29f):WithAlpha(UiJade,.115f),6);
                Lacquer(r,focus?UiBorderGold:UiBorderSoft,6,1);
                if(focus)PackIcon(SatchelArt.Star,new Rect(r.xMax-23,r.y+12,16,16));
            }
            PackIcon(BagSymbols[i],new Rect(r.x+8,r.y+2,36,36),hover || focus?1:.87f);
            PackText(new Rect(r.x+54,r.y,66,r.height),wheel && i==0?"快捷":I.Categories[i],17,focus?UiGold:UiIvory,textLeft);
            if(GUI.Button(r,GUIContent.none,GUIStyle.none)){
                PlayUiTone(.09f,1.13f);PageOfBag(i);
            }
        }
    }
    void PackGrid(G.Frame frame){
        Card(frame.Box(203,82,729,554),.975f,14,UiBorderGold);
        PackText(frame.Box(223,101,329,46),packPage==0?"随身物品":I.Categories[packPage],25,UiIvory,textLeft);
        if(packPage==0){
            if(ActionButton(frame.Box(777,102,137,38),"T   整理",false,false,1,16))TidyBag();
        }else if(ActionButton(frame.Box(756,102,158,38),"长按 B  轮盘",false,false,1,16))OpenPack(true,packPage,packRow);
        PackText(frame.Box(222,147,670,31),packPage==0?"拖拽换位    ·    右键拆分    ·    Shift 快移":
            "双击使用    ·    拖至快捷栏或按 1–9 换入",16,UiMuted,textLeft);
        for(int i=0;i<27;i++){
            int cell=(packPage==0?Satchel.Hot:G.Library)+i;
            int id=PackItem(cell);
            if(packPage>0 && id==0)continue;
            PackSlot(frame.Slot(cell,packPage),cell,id,packFocus==cell);
        }
        PackRule(frame,224,458,686);
        PackText(frame.Box(221,477,599,34),"快捷栏    ·    长按 B 打开轮盘",17,UiGold,textLeft);
        for(int i=0;i<9;i++)PackSlot(frame.Slot(i),i,Bag.At(i).id,packFocus==i);
    }
    void ItemBadge(int id,Rect r,bool locked,int cell){
        if(I.Stackable(id)){
            int n=Satchel.InRange(cell)?Bag.At(cell).count:dew.herbs[id-I.Herb];
            if(handSource>=0 && handSource==cell)n-=handAmount;
            if(n<=0)return;
            var counter=new Rect(r.xMax-29,r.yMax-20,28,19);
            Lacquer(counter,WithAlpha(UiMistDeep,.88f),6);
            PackText(counter,n.ToString(),14,UiIvory);
        }else if(locked || PackUnowned(id))
            PackIcon(SatchelArt.Lock,new Rect(r.xMax-23,r.y+1,22,22),locked?.87f:1);
        else if(OnBody(id))PackIcon(SatchelArt.Star,new Rect(r.xMax-20,r.y+1,20,20));
    }
    void PackSlot(Rect r,int cell,int id,bool active){
        bool hot=cell<Satchel.Hot,library=cell>=G.Library;
        bool locked=id>0 && PackLock(id)!=null;
        bool activeDrag=packPress==cell && (packMouse-packPressAt).sqrMagnitude>25;
        bool over=r.Contains(Event.current.mousePosition);
        var back=active?new Color(.177f,.32f,.267f):over?new Color(.14f,.25f,.222f):
            id==0?new Color(.064f,.111f,.103f,.85f):new Color(.081f,.14f,.127f,.96f);
        Lacquer(r,back,6);
        Lacquer(r,active?UiGold:over?UiJade:WithAlpha(UiBorderSoft,id==0?.55f:.86f),6,active?1.6f:1);
        if(id>0){
            bool wide=library && r.width>142;
            float size=wide?68:library?r.height-22:r.height*.85f;
            var spot=wide?new Vector2(r.x+39,r.center.y):r.center-Vector2.up*(library?9:0);
            PackIcon(id,PackSquare(spot,size),activeDrag?.34f:locked?.46f:1);
            ItemBadge(id,r,locked,cell);
            if(library){
                var title=wide?new Rect(r.x+74,r.center.y-18,r.width-75,36):new Rect(r.x,r.yMax-24,r.width,23);
                PackText(title,I.Name(id),wide?16:14,locked?UiMuted:active?UiGold:UiIvory);
            }
        }
        if(hot)PackText(new Rect(r.x+2,r.y+1,17,19),(cell+1).ToString(),13,active?UiGold:UiMuted);
    }
    void PackDial(G.Frame frame){
        int count=WheelCount;
        var center=frame.origin+G.Dial;
        WheelRim(count,center);
        int rows=I.Pages[packPage].Length;
        if(rows>1){
            for(int j=0;j<rows;j++){
                if(ActionButton(frame.Box(G.Dial.x+(j-rows*.5f)*136+4,36,128,38),I.Pages[packPage][j].name,false,j==packRow))
                    PageOfBag(packPage,j);
            }
        }else{
            var label=frame.Box(G.Dial.x-110,36,220,38);
            Pill(label,.9f,UiMistDeep,UiBorderGold);
            PackText(label,packPage==0?"快捷栏":I.Pages[packPage][0].name,20,UiGold);
        }
        for(int i=0;i<count;i++){
            int id=WheelItem(i);
            var axis=G.Ray(i,count);
            Vector2 point=center+axis*G.Orbit;
            bool focus=i==packFocus;
            bool locked=id>0 && PackLock(id)!=null;
            Vector2 key=center+axis*230;
            Lacquer(PackSquare(key,22),focus?new Color(.45f,.28f,.13f):UiMistDeep,11);
            Lacquer(PackSquare(key,22),focus?UiGold:UiBorderSoft,11,1);
            PackText(PackSquare(key,23),(i+1).ToString(),14,focus?UiIvory:UiCeladon);
            if(id==0){
                PackText(PackSquare(point,38),"+",24,UiMuted);
                continue;
            }
            if(focus)PackIcon(SatchelArt.Star,PackSquare(center+axis*252,23));
            PackIcon(id,PackSquare(point-Vector2.up*8,focus?76:69),locked?.5f:1);
            PackText(new Rect(point.x-57,point.y+19,114,26),I.Name(id),17,locked?UiMuted:focus?UiGold:UiIvory);
            ItemBadge(id,new Rect(point.x-34,point.y-41,68,58),locked,packPage==0?i:-1);
        }
        bool hover=(packMouse-G.Dial).sqrMagnitude<G.Inner*G.Inner;
        if(hover)Lacquer(PackSquare(center,159),WithAlpha(UiJade,.08f),80);
        PackIcon(SatchelArt.Bag,PackSquare(center-Vector2.up*19,79));
        PackText(new Rect(center.x-74,center.y+19,148,36),"B   背包",21,hover?UiGold:UiIvory);
    }
    void PackDetail(G.Frame frame,bool wheel){
        int id=PackSelection;
        var side=frame.Box(946,82,293,554);
        Card(side,.98f,15,UiBorderGold);
        PackIcon(SatchelArt.Dew,frame.Box(965,101,30,30));
        PackText(frame.Box(998,101,213,30),"雨露  "+dew.dew,15,UiCeladon,textLeft);
        if(Site!=null){
            PackIcon(SatchelArt.Food,frame.Box(1108,101,30,30));
            PackText(frame.Box(1140,101,99,30),"收成  "+Site.food,15,UiCeladon,textLeft);
        }
        PackRule(frame,968,141,249);
        SealRing(frame.origin+new Vector2(1092,222),129);
        PackIcon(id>0?id:SatchelArt.Bag,frame.Box(1037,167,110,110));
        PackText(frame.Box(958,293,269,42),id>0?I.Name(id):wheel?"选择物品":"空位",26,UiIvory);
        PackText(frame.Box(971,351,244,116),PackDescribe(id),16,UiCeladon,prose);
        if(id!=0){
            string reason=PackLock(id);
            if(ActionButton(frame.Box(972,478,241,46),reason??PackVerb(id),reason==null,false,1,16,reason==null))
                ChooseItem(id);
            int recipe=HerbRecipe(id);
            if(!wheel && recipe>=0){
                if(ActionButton(frame.Box(972,535,241,39),"调制  "+DewLedger.Rouge[recipe],fontSize:15))ChooseItem(I.Flower+recipe);
            }else if(!wheel && Satchel.InRange(packFocus) && !I.Stackable(id)){
                if(ActionButton(frame.Box(972,535,241,39),"移回分类",fontSize:15))RemoveShortcut();
            }
        }
        if(wheel){
            if(ActionButton(frame.Box(972,535,241,39),"B   打开背包",fontSize:15))OpenPack(false);
        }else if(id==0)PackText(frame.Box(961,493,263,60),"把物品拖到这里",16,UiMuted);
        if(ActionButton(frame.Box(972,584,241,35),"Esc   关闭",fontSize:15))EndPack();
    }
    void PackConfirm(float w,float h){
        // Dim the whole viewport, including any area outside the centred canvas.
        GUI.DrawTexture(new Rect(0,0,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,new Color(.02f,.05f,.04f,.77f),0,0);
        float x=(w-482)*.5f,y=(h-250)*.5f;
        Card(new Rect(x,y,482,250),1,16,UiBorderGold);
        PackText(new Rect(x+21,y+28,440,58),PackVerb(packPay)+"   "+I.Name(packPay),24,UiGold);
        PackText(new Rect(x+15,y+94,452,45),"消耗    "+PackCost(packPay),17,UiIvory);
        if(ActionButton(new Rect(x+45,y+165,183,45),"Esc   取消")){packPay=0;return;}
        if(ActionButton(new Rect(x+254,y+165,183,45),"回车   确认",true))ChooseItem(packPay);
    }
    void DrawSatchel(float w,float h){
        var frame=new G.Frame(w,h);
        bool wheel=packMode==PackMode.Wheel;
        GUI.DrawTexture(new Rect(0,0,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,
            new Color(.025f,.075f,.072f,wheel?.38f:.56f),0,0);
        bool original=GUI.enabled;
        GUI.enabled=original && packPay==0 && handSource<0;
        PackTabs(frame,wheel);
        if(wheel)PackDial(frame);else PackGrid(frame);
        PackDetail(frame,wheel);
        bool notice=packTip!=null && Time.unscaledTime<packTipEnd;
        string hint=handSource>=0?"左键放下    ·    右键放一个    ·    Esc 放回原处":
            wheel?"鼠标指向后点击    ·    按住 B 滑选    ·    1–9 使用    ·    A / D 换类":
            "双击或回车使用    ·    1–9 放入快捷栏    ·    长按 B 轮盘    ·    轻按 B 关闭";
        Pill(frame.Box(236,655,808,41),.97f,UiMistDeep,UiBorderGold);
        PackText(frame.Box(238,656,804,39),notice?packTip:hint,16,notice?UiGold:UiIvory);
        GUI.enabled=original;
        int drag=handSource>=0?handSource:packPress;
        if(drag>=0 && (handSource>=0 || (packMouse-packPressAt).sqrMagnitude>25)){
            Rect r=PackSquare(frame.origin+packMouse,63);
            PackIcon(PackItem(drag),r);
            if(handSource>=0)PackText(new Rect(r.xMax-18,r.yMax-18,32,24),handAmount.ToString(),17,UiGold);
        }
        if(packPay>0)PackConfirm(w,h);
    }
    void DrawBuildBar(float x,float y){
        var r=new Rect(x,y,1190,107);
        Card(r,.96f,15,UiBorderGold);
        int currentItem=CurrentTool;
        PackIcon(currentItem,new Rect(x+15,y+14,63,63));
        PackText(new Rect(x+88,y+9,165,36),I.Name(currentItem),20,UiGold,textLeft);
        if(ActionButton(new Rect(x+83,y+46,132,36),"长按 B 换物品",false,false,1,15))OpenDial();
        for(int i=0;i<9;i++){
            var slotBox=new Rect(x+235+72*i,y+10,65,65);
            int id=Bag.At(i).id;
            PackSlot(slotBox,i,id,currentItem==id);
            if(GUI.Button(slotBox,GUIContent.none,GUIStyle.none))UseParcelBar(i);
        }
        if(ActionButton(new Rect(x+907,y+13,125,37),"R    朝"+Headings[rotation],false,false,1,15))rotation=(rotation+1)%4;
        if(ActionButton(new Rect(x+1041,y+13,125,37),area?"F    框选中":"F    框选",false,area,1,15))AreaMode();
        if(ActionButton(new Rect(x+907,y+57,259,37),"B    整理背包",false,false,1,15))OpenPack(false);
        string help=boxStart.HasValue?"选择另一角确认范围     ·     Esc 取消     ·     最多 512 格":
            "左键使用    右键轻点收回 / 拖动环视    E 照料    空格 / Shift 升降    P 退出";
        PackText(new Rect(x+204,y+76,700,27),help,14,UiCeladon);
    }
}
