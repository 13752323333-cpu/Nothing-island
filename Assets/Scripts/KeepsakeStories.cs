// Preserve the original chapter slots. Additional dock memories are
// appended so every island, cave and sky story keeps its saved ID.
#if UNITY_6000_7_OR_NEWER
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
internal sealed partial class Keepsakes {
    enum Form { Clock, Lamp, Chair, Glass, Cup, Bell, Book, Frame, Leaf, Plane, Pen, Kite, Spool, Boat, Letter, Chime, Compass, Umbrella, Fan, Flower, Bird, Key, Candle, Mirror, Mask, Moon, Box, Locket, Bottle, Shell, Cage, Anchor, Star, Scope, Wheel, Crown,
        Drum, Stamp, Shuttle, Paddle, WateringCan, Ticket, Teapot }
    readonly struct Tale {
        public readonly Form form;
        public readonly string title,line,letter,narration;
        public Tale(Form shape,string name,string thought,string letter){
            form=shape;title=name;line=thought;this.letter=letter;
            narration=thought+"\n「"+letter+"」";
        }
    }
    const int PerChapter=6,SeaStart=7,SkyStart=14;
    internal const int OriginalCount=108;
    internal static int DockId(int sea,int end)=>OriginalCount+2*sea+end;
    static readonly int[] Dye={
        0x8ccea9,0xe9b348,0xe98352,0xf597af,0xf9a24c,0x97bbee,0x78d8ae,0x59d6cd,0xb5a0ec,0xf09073,0xff9bbb,0xffd16c,0x7fafe2,0x74deb4,0x84dfdf,0xff8fb4,0x76d9ef,0xc0a5ff
    };
    // Stable chapter / slot order is shared with the world and local story save.
    internal static int StoryCount=>Stories.Length;
    internal static string VoiceAt(int i)=>Stories[i].narration;
    internal static int IndexOfStory(string line){
        for(int i=0;i<Stories.Length;i++)if(Stories[i].narration==line)return i;
        return -1;
    }
    static readonly Tale[] Stories={
        // 雾杉岛
        new Tale(Form.Clock,"慢一刻的钟","搬家那天，爸爸拨慢了钟。","再陪你吃一顿早饭，船还赶得上。"),
        new Tale(Form.Lamp,"门廊灯","雾起来了，她踮脚点亮门廊的灯。","风，往这边吹。别又认错门了。"),
        new Tale(Form.Chair,"窗边的空椅","小姑娘拖着椅子，去够门上的铜环。","今晚我自己来。你在外头听着。"),
        new Tale(Form.Glass,"长夜沙漏","每晚替她翻沙漏的人，先睡着了。","那晚换我给妈妈盖了被子。"),
        new Tale(Form.Cup,"加过水的茶","客船误了三回，茶也续了三回。","第四回，我总算听见你嫌茶淡了。"),
        new Tale(Form.Bell,"门外的铃","她把两截红绳接起来，才够到铃。","我敲两下，你只要回我一下。"),
        // 白桦岛
        new Tale(Form.Book,"压花册","她在书里夹了花，还夹了张车票。","到站那天，整条街都是这个味道。"),
        new Tale(Form.Frame,"秋游合影","拍照前一刻，哥哥蹲了下去。","这样，咱俩就一样高啦。"),
        new Tale(Form.Leaf,"夹在书里的秋天","开学那天，她把家门画在叶背。","门又画歪了。可我认得回去的路。"),
        new Tale(Form.Plane,"课桌下的纸飞机","纸飞机兜了个圈，落在新同桌脚边。","她在另一边机翼上写了个好。"),
        new Tale(Form.Pen,"掉漆的钢笔","她一紧张就咬笔，留下两颗牙印。","写到我的名字时，你替我扶住了纸。"),
        new Tale(Form.Kite,"树梢的风筝","风筝挂了三天，两个孩子也等了三天。","第四天，树上多了个鸟窝。"),
        // 榕树岛
        new Tale(Form.Spool,"越洋的红线","船开之前，她用余线缝了两只小鱼。","红的给你。我的这条，尾巴缺一针。"),
        new Tale(Form.Bell,"旧铜铃","她离开后，我常钻进铃里学她笑。","学得真像。差一点我就回头了。"),
        new Tale(Form.Boat,"逆流的小船","纸船被草根绊住，船头转回了西岸。","我也回头了。你别告诉她。"),
        new Tale(Form.Letter,"反复折起的信","纸都磨穿了，她还没选好开头。","后来只剩两个字能看清。想你。"),
        new Tale(Form.Chime,"两地的风铃","两家各挂了一半。那夜，海上起风。","你的那一声，总比我慢一拍。"),
        new Tale(Form.Compass,"偏心的罗盘","水手在北边刻了一扇歪歪的小门。","换了三个港口，我还朝那扇窗招手。"),
        // 樱雨岛
        new Tale(Form.Umbrella,"留在檐下的伞","她把伞推回他手里，跑进了雨里。","以前总是你湿着半边肩膀。"),
        new Tale(Form.Fan,"合拢的春天","最后一班渡船来了，她才合上扇子。","夹在里头的花，跟我过了海。"),
        new Tale(Form.Flower,"末班车的花","到站时，花束已经分给了整节车厢。","我留了一朵，送给叫醒我的人。"),
        new Tale(Form.Bird,"送行的纸鹤","她拿搬家的清单折了只鹤。","我把旧地址折在左边翅膀里了。"),
        new Tale(Form.Key,"归还的房门钥匙","她把钥匙放回花盆底下，又摸了一遍。","下回再来，我得先敲门了。"),
        new Tale(Form.Leaf,"末页书签","还书前，她把借书人的名字抄了下来。","原来我们有七次，读过同一本书。"),
        // 红杉岛
        new Tale(Form.Cup,"两只茶杯","孩子学着大人，把滚烫的茶吹凉。","那是我头一回，喝到你给我倒的茶。"),
        new Tale(Form.Lamp,"分一半的灯","她把台灯挪到两张课桌的缝里。","从那晚起，我也读起了你的书。"),
        new Tale(Form.Chair,"挨在一起的椅子","讲到好笑的地方，两把椅子一起吱呀。","你还没讲完，我就听见你忍不住了。"),
        new Tale(Form.Book,"睡前那一页","爸爸把最后一页，故意念了两遍。","我也装作没听过。再坐一会儿嘛。"),
        new Tale(Form.Candle,"接火的小烛","停电那晚，小烛芯灭了七次。","第八回，我们一起用手围了个小屋。"),
        new Tale(Form.Spool,"一团绒线","奶奶拆掉旧围巾，给两只手套补了指尖。","今年牵你的手，还是去年的红。"),
        // 枯海岛
        new Tale(Form.Mirror,"银水手镜","她擦掉镜上的雾，第一次没去遮那道疤。","我记得这儿，小时候撞过门环。"),
        new Tale(Form.Mask,"卸下的面具","舞会散了，他在面具里画了一张笑脸。","这一张，留给明早的我看。"),
        new Tale(Form.Frame,"给自己的相框","拍了一辈子合影的人，终于按下了倒计时。","还剩三秒。我也赶上啦。"),
        new Tale(Form.Compass,"无北的罗盘","指针坏了，她在岔路口坐到天亮。","我选了那条有面包香味的小路。"),
        new Tale(Form.Moon,"缺了一角的月亮","他把磕掉一角的银盘挂上窗。","那晚下雨，整条巷子只有我家有月亮。"),
        new Tale(Form.Pen,"签名的笔","她签下新家的租约，摸到笔上两颗牙印。","这回，我自己按住了纸。"),
        // 藏潮岛
        new Tale(Form.Key,"衣领下的小钥匙","游泳前，她解下钥匙，托小狗看着。","回来时，连沙子都被你捂热了。"),
        new Tale(Form.Box,"暗格木匣","她摸到第二层底板，又把盖子合上。","那天我才知道，姐姐也有小秘密。"),
        new Tale(Form.Locket,"合照的背面","照片背后写了一半的名字，被手心蹭花。","只剩第一个字，我也认得是你。"),
        new Tale(Form.Bottle,"无字的瓶","她向瓶口说完一句话，赶紧塞好了。","我把第一次喜欢谁，存到了夏天。"),
        new Tale(Form.Book,"藏页的日记","两页粘在一起，中间夹着一根蓝羽毛。","风，你答应过。下雨那页，不许偷看。"),
        new Tale(Form.Bell,"塞了棉花的铃","弟弟睡着后，她往铃里塞了团棉花。","那晚我悄悄哭了一会儿。他没醒。"),
        // 候潮海
        new Tale(Form.Shell,"躲潮的贝","小贝壳躲了半天，伸出来碰了一下她的指尖。","原来你也在发抖呀。"),
        new Tale(Form.Lamp,"小夜灯","她怕打雷，把灯挪到门缝旁边。","光从底下漏出去，风就知道我还醒着。"),
        new Tale(Form.Cage,"没上锁的笼子","门开了一整天，小鸟只迈出了一只脚。","我让门开着，陪它吃完了晚饭。"),
        new Tale(Form.Umbrella,"挡浪的小伞","头一回看海，他打着伞退了好几步。","那天海浪只碰到我的鞋尖。好凉啊。"),
        new Tale(Form.Bird,"试飞的纸鸟","她站在桥头，张了三回手才放飞纸鸟。","它掉进水里，我笑得直不起腰。"),
        new Tale(Form.Candle,"护住的微火","两片贝壳替那点小火挡住了风。","后来我才看清，护着灯的是双小手。"),
        // 回声阶海
        new Tale(Form.Letter,"未寄出的道歉","地址换了好几次，邮票一直没贴上。","我把这句话练到了头发花白。对不起。"),
        new Tale(Form.Clock,"停在散场的表","散场后，他才发现表慢了一刻钟。","站台上，只剩两张被雨打湿的票。"),
        new Tale(Form.Pen,"干涸的墨水","最后一滴墨，落在了对不起的对字上。","剩下两个字，我用铅笔补上了。"),
        new Tale(Form.Plane,"折坏的机翼","他想沿旧折痕再折一次，纸裂了。","贴上胶带以后，它飞得有点歪。"),
        new Tale(Form.Book,"空着的末章","两人轮流写的故事，停在了搬家那天。","后来我留了一整页，等你接着写。"),
        new Tale(Form.Flower,"迟到的花","约好的长椅搬走了，花今天才开。","我把它别在了那颗生锈的螺丝上。"),
        // 双生海沟
        new Tale(Form.Anchor,"留在港口的锚","退潮后，孩子顺着锚链找到了父亲的手套。","那只空着的手，我也牵了一路。"),
        new Tale(Form.Locket,"两半的坠子","多年后，两条布鱼在码头上碰了头。","你看，尾巴上少的那一针，我认得。"),
        new Tale(Form.Compass,"家书里的方向","海图上没有家，他拿家书垫在针下。","指针停在了你写的那个等字上。"),
        new Tale(Form.Bottle,"寄往上游的瓶","瓶子绕过了海湾，又回到寄信人手里。","这回里面，多了一颗陌生的糖。"),
        new Tale(Form.Lamp,"舷窗灯","整船人熄灯后，父亲又点亮了一盏。","岸上有一扇小窗，也跟着亮了。"),
        new Tale(Form.Chime,"远岸的音管","两岸的孩子用铜管传话，直到涨潮。","最后那句晚安，我隔天才接上。"),
        // 落英海
        new Tale(Form.Kite,"断线以后","线松开的那一刻，风筝才飞过了山。","手心还留着线的印子。风已经很远了。"),
        new Tale(Form.Anchor,"松开的锚链","老船长把最后一环交给了小孙女。","是我松的手。船一下子就轻了。"),
        new Tale(Form.Fan,"流水折扇","水把旧字洗淡了，纸上只剩一座山。","还好，我画的峰还在。"),
        new Tale(Form.Boat,"载走旧事的船","她把写坏的信折成船，放进了河里。","这一次，我没沿着岸去追。"),
        new Tale(Form.Cage,"放晴的鸟笼","放飞那天，她把笼门拆下来做了秋千。","第二天清早，窗前有一根绒毛。"),
        new Tale(Form.Leaf,"松手的叶子","孩子松开书页，那片叶子落到了水上。","我以为它会沉。它倒先过了桥。"),
        // 长灯海
        new Tale(Form.Glass,"破晓沙漏","倒完最后一遍沙，产房的门开了。","天刚亮，我就有妹妹了。"),
        new Tale(Form.Star,"还没许的愿","听说今晚有流星，她写了满满一页。","真看见的时候，只来得及叫你抬头。"),
        new Tale(Form.Scope,"朝东的望远镜","他擦亮镜片，在镜筒上刻了明早见。","要是又睡过头，就敲两下窗。"),
        new Tale(Form.Flower,"明日花苞","第一夜，她搬了把小凳子守在花盆边。","我打了个盹儿。它趁我睡着开了。"),
        new Tale(Form.Box,"生日前夜","她拆了重包，特地留下好解的活结。","想看你一拉，就笑出来。"),
        new Tale(Form.Wheel,"迎风的小风车","弟弟等不到风，举着它绕院子跑。","跑到第三圈，夏天追上我了。"),
        // 镜渊
        new Tale(Form.Chair,"独座","小剧场只来了一个人，演员照样鞠了躬。","谢幕时，我把两只手都拍红了。"),
        new Tale(Form.Cup,"一人份的热茶","水开了，习惯性地又拿出一只杯子。","一杯搁在对面。一杯，我慢慢喝。"),
        new Tale(Form.Moon,"水底月亮","她往两地的信封里，各装了一张月亮。","洗出照片才发现，我们拍的是同一晚。"),
        new Tale(Form.Bell,"无人应门","那晚，她攥着红绳敲了两下。雨一直下。","门外的第三声，我等到天都亮了。"),
        new Tale(Form.Boat,"一叶孤帆","独自靠岸的水手，把缆绳抛向空码头。","我愣了一会儿，跳下去，自己接住了。"),
        new Tale(Form.Shell,"听海螺","他把海螺贴在耳边，一直听到天黑。","后来才知道，那一下一下，是我的心跳。"),
        // 深苇海
        new Tale(Form.Box,"沉在苇根的匣子","她把小匣子埋进泥里，在岸上种了芦苇。","每到秋天，我都来看看它长高了多少。"),
        new Tale(Form.Mask,"假面舞会","散场时，两个陌生人约好不摘面具。","要是再见，我会认得你的舞步。"),
        new Tale(Form.Bottle,"海底密信","信纸卷得很紧，纸缝里露出一小截蓝。","有根羽毛替我记着，那晚的雨有多大。"),
        new Tale(Form.Key,"第七把钥匙","试过六扇门，她把第七把收回了口袋。","最后那扇，我想自己去开。"),
        new Tale(Form.Mirror,"起雾的镜面","她在镜上写下一个名字，听见脚步就擦掉。","第二天一洗澡，那两个字又回来了。"),
        new Tale(Form.Locket,"贝母暗扣","外婆把一小片海图缝进了衣领。","等你想出海，就拆开这一针。"),
        // 听风台
        new Tale(Form.Kite,"放长的线","她把风筝线接长了一截，自己坐回草地上。","这次轮到你拉着我跑了。"),
        new Tale(Form.Bird,"不归巢的纸鹤","拆开左翼，一行旧地址已经晒得发白。","我飞到海那边，给自己添了个新地址。"),
        new Tale(Form.Wheel,"顺风的叶轮","风向变了，匠人拔掉固定叶轮的钉子。","它转身那一下，我也跟着松了口气。"),
        new Tale(Form.Plane,"没写地址的飞机","两个孩子把地图折了，向窗外一扔。","落在哪儿，今天就去那儿。"),
        new Tale(Form.Cage,"敞开的天窗","孩子们把旧笼门吊到树枝上。","坐上去那天，脚尖第一次够到了云。"),
        new Tale(Form.Chime,"四面风","她往四面各挂一只铃，半夜被吵醒了。","原来夜里的风，也会追着玩。"),
        // 绯花屿
        new Tale(Form.Flower,"第一朵笑","合照时，小狗把花一口叼跑了。","那是我们家唯一一张，谁都没闭嘴的照片。"),
        new Tale(Form.Crown,"野花冠","她从旧长椅的螺丝上，取下一朵小花。","那天我戴着它，走完了我们约好的路。"),
        new Tale(Form.Bell,"节庆铃","游行拐进小巷，病床边也响起小铃。","我躺着，也跟你们过了一回节。"),
        new Tale(Form.Fan,"花火扇","烟花没赶上，哥哥就在扇面上补了一朵。","再扇两下，我想再看一次。"),
        new Tale(Form.Wheel,"糖果风车","卖糖的老爷爷，多插了一片薄荷糖。","多出来的这一片，咱俩一人一半。"),
        new Tale(Form.Cup,"碰杯的午后","头一次碰杯，茶洒了两个人一身。","那条裙子晒了三天，还有桃子的味道。"),
        // 落泉岛
        new Tale(Form.Leaf,"水面一叶","她把请假条折成小叶子，放在泉水里。","今天，我跟它一起慢慢走。"),
        new Tale(Form.Glass,"水滴沙漏","他拆掉报时的齿轮，让水滴自己往下落。","这次，没人催我了。"),
        new Tale(Form.Shell,"静音的海螺","小姑娘把海螺翻过来，扣住了闹钟。","再睡一会儿吧。今天我来做早饭。"),
        new Tale(Form.Candle,"不晃的烛火","两双手撤开了。小火苗稳稳站住了。","第八回点着的火，陪我们熬到了天亮。"),
        new Tale(Form.Boat,"睡着的小舟","船夫把桨搁在膝上，泉水替他转了个弯。","醒来时，我正好在树荫底下。"),
        new Tale(Form.Moon,"泉心的月影","孩子想把月亮捞回来，伸手搅碎了水面。","手放下去一会儿，月亮自己回来了。"),
        // 星轨庭
        new Tale(Form.Scope,"观星筒","清晨，有人照着镜筒上的字敲了两下窗。","我赶上了。天边最后一颗星还没走。"),
        new Tale(Form.Star,"北方的星星","女孩在床头贴了一颗星，年年往上挪。","今年，我得站到椅子上才够得着了。"),
        new Tale(Form.Compass,"追星罗盘","她在罗盘盖里，画上了第一条自己的航线。","这一趟，换你来我的窗边等我。"),
        new Tale(Form.Frame,"远方的窗框","他在窗框上画的山，终于和远处的山重合。","我到山的背面了。这里也有人晒被子。"),
        new Tale(Form.Lamp,"升空的灯","母女俩在灯底下画了一扇歪门。","飞得再远，灯也认得回家的路。"),
        new Tale(Form.Crown,"星轨冠","她把小时候贴在床头的星星摘了下来。","今天出门，想把它戴在头发上。"),
        // Read each coast in either direction. A second visit completes the exchange.
        new Tale(Form.Drum,"小雷鼓","每逢打雷，姐姐就把这面鼓塞给妹妹。","天上敲一下，我就敲回去一下。"),
        new Tale(Form.Bell,"系在钳上的铃","寄居蟹搬了三回家，钳子上还系着那只铃。","怕就摇一摇。隔着雨，我也听得见。"),
        new Tale(Form.Stamp,"昨天的邮戳","老邮差把邮戳上的日期，往回拨了一天。","要真能寄回昨天多好。"),
        new Tale(Form.Letter,"没有邮票的回信","退信的背面，有一行刚写的小字。","爸，今天也行。锅里留了饺子。"),
        new Tale(Form.Shuttle,"磨弯的梭子","母亲每织一寸布，就停下来捻一根红线。","这头给你缝袖口，那头我留着。"),
        new Tale(Form.Spool,"袖口的红线","水手在最想家的夜里，拆开袖口，学着补帆。","妈，你打的结，我闭着眼也会。"),
        new Tale(Form.Paddle,"只剩一支的桨","渡船停航那天，老船夫把一支桨送给了徒弟。","往后这段水路，你比我熟。"),
        new Tale(Form.Boat,"往回开的小船","徒弟开出了湾，忽然又调转船头。","师父，您还没坐过第一排呢。"),
        new Tale(Form.WateringCan,"漏水的小壶","男孩每天拎水去温室，走到门口，只剩半壶。","我已经跑得很快了呀。"),
        new Tale(Form.Flower,"路边的第一朵","第一朵花开在棚外，第二朵，开在回家的路上。","明天我想慢一点走。"),
        new Tale(Form.Ticket,"撕成两半的票","售票员把最后一张票撕开，递了半张给独自来的小孩。","等我关了窗，咱俩挨着坐。"),
        new Tale(Form.Chair,"加座","开场前，水母灯下多了张矮凳。","我给你占的。快来，才刚唱第一句。"),
        new Tale(Form.Teapot,"藏字的茶壶","外婆教她蘸着茶水，在桌上写不能说的事。","写完了就喝茶。字干了，咱们回家。"),
        new Tale(Form.Box,"空白的信匣","匣里有七张白纸。最后一张上，留着杯底的圆印。","外婆，今天这件，我想说给你听。"),
    };
}
