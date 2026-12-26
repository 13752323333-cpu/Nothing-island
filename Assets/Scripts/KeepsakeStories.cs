// Each chapter has six small memories. Keep the surface and the sea
// separate even when both belong to the same island.
internal sealed partial class Keepsakes {
    enum Form { Clock, Lamp, Chair, Glass, Cup, Bell, Book, Frame, Leaf, Plane, Pen, Kite, Spool, Boat, Letter, Chime, Compass, Umbrella, Fan, Flower, Bird, Key, Candle, Mirror, Mask, Moon, Box, Locket, Bottle, Shell, Cage, Anchor, Star, Scope, Wheel, Crown }
    readonly struct Tale {
        public readonly Form form;
        public readonly string title,line,hint;
        public Tale(Form shape,string name,string thought){
            form=shape;title=name;line=thought;hint="E  倾听    ·    "+name;
        }
    }
    const int PerChapter=6,SeaStart=7,SkyStart=14;
    static readonly int[] Dye={
        0x8ccea9,0xe9b348,0xe98352,0xf597af,0xf9a24c,0x97bbee,0x78d8ae,0x59d6cd,0xb5a0ec,0xf09073,0xff9bbb,0xffd16c,0x7fafe2,0x74deb4,0x84dfdf,0xff8fb4,0x76d9ef,0xc0a5ff
    };
    readonly Tale[] Stories={
        // 雾杉岛
        new Tale(Form.Clock,"慢一刻的钟","钟慢了一刻，怕赶路的人迟到。"),
        new Tale(Form.Lamp,"门廊灯","天还没黑。她怕你在雾里认错门。"),
        new Tale(Form.Chair,"窗边的空椅","椅脚下的苔，只有朝门的那边磨秃了。"),
        new Tale(Form.Glass,"长夜沙漏","每晚翻过来一次，今夜忘了。"),
        new Tale(Form.Cup,"加过水的茶","第三遍水了，还是给你留着热的。"),
        new Tale(Form.Bell,"门外的铃","绳子接长了两截。小个子也够得着。"),
        // 白桦岛
        new Tale(Form.Book,"压花册","翻到那一页，身上又沾满了草籽。"),
        new Tale(Form.Frame,"秋游合影","最矮的那个，踮着脚也只露出帽子。"),
        new Tale(Form.Leaf,"夹在书里的秋天","叶脉还记得那条回家的小路。"),
        new Tale(Form.Plane,"课桌下的纸飞机","机翼上写着放学后见。"),
        new Tale(Form.Pen,"掉漆的钢笔","笔杆上还留着两颗小小的牙印。"),
        new Tale(Form.Kite,"树梢的风筝","一拉线，跑在前面的笑声就回来了。"),
        // 榕树岛
        new Tale(Form.Spool,"越洋的红线","这头打了结，那头也轻轻动了一下。"),
        new Tale(Form.Bell,"旧铜铃","你摇过的那一声，还在气根之间走。"),
        new Tale(Form.Boat,"逆流的小船","水往东去，船头却一直朝西。"),
        new Tale(Form.Letter,"反复折起的信","纸薄得透光。那句想你还看得清。"),
        new Tale(Form.Chime,"两地的风铃","最远的那根管子，总是晚响一拍。"),
        new Tale(Form.Compass,"偏心的罗盘","针尖总偏一点，刚好指向你家。"),
        // 樱雨岛
        new Tale(Form.Umbrella,"留在檐下的伞","雨停了。这回你不用送我了。"),
        new Tale(Form.Fan,"合拢的春天","扇面上最后一朵花，落进了溪里。"),
        new Tale(Form.Flower,"末班车的花","到站时，花束已经分给了整节车厢。"),
        new Tale(Form.Bird,"送行的纸鹤","飞过这一级石阶，就别再回头了。"),
        new Tale(Form.Key,"归还的房门钥匙","我把钥匙放回了花盆底下。"),
        new Tale(Form.Leaf,"末页书签","这次从书里抽出了它，轻轻合上。"),
        // 红杉岛
        new Tale(Form.Cup,"两只茶杯","一只怕烫，一只总把茶吹凉了才递来。"),
        new Tale(Form.Lamp,"分一半的灯","挪到桌子正中，两个人都看得清。"),
        new Tale(Form.Chair,"挨在一起的椅子","讲到好笑的地方，两把椅子一起吱呀。"),
        new Tale(Form.Book,"睡前那一页","你念左边，我念右边。谁也不舍得翻。"),
        new Tale(Form.Candle,"接火的小烛","小的那支灭了，大的就凑了过去。"),
        new Tale(Form.Spool,"一团绒线","我把手撑开，陪你把一整个冬天绕完。"),
        // 枯海岛
        new Tale(Form.Mirror,"银水手镜","水平了。镜子里的人也松了口气。"),
        new Tale(Form.Mask,"卸下的面具","内侧画着一张没人见过的笑脸。"),
        new Tale(Form.Frame,"给自己的相框","往前站一点，正好装得下现在的你。"),
        new Tale(Form.Compass,"无北的罗盘","转了一圈，指针停在了你的脚边。"),
        new Tale(Form.Moon,"缺了一角的月亮","那道缺口，每个月都有几天会回来。"),
        new Tale(Form.Pen,"签名的笔","练了许多名字，还是自己的写得最顺。"),
        // 藏潮岛
        new Tale(Form.Key,"衣领下的小钥匙","藏在心口太久，铜齿都暖了。"),
        new Tale(Form.Box,"暗格木匣","摸到第二层底板时，你停了手。"),
        new Tale(Form.Locket,"合照的背面","照片背后有个名字，只写了第一个字。"),
        new Tale(Form.Bottle,"无字的瓶","瓶壁起了雾，指印慢慢显出来。"),
        new Tale(Form.Book,"藏页的日记","两页粘在一起，中间藏着一根蓝羽毛。"),
        new Tale(Form.Bell,"塞了棉花的铃","今天的事，只有你和我知道。"),
        // 候潮海
        new Tale(Form.Shell,"躲潮的贝","壳只开了一条缝，刚够看看你。"),
        new Tale(Form.Lamp,"小夜灯","睡着以前，能不能先别关灯？"),
        new Tale(Form.Cage,"没上锁的笼子","门一直开着。它今天先迈出一只脚。"),
        new Tale(Form.Umbrella,"挡浪的小伞","一听见浪声，伞骨就绷得紧紧的。"),
        new Tale(Form.Bird,"试飞的纸鸟","它在掌心练了很久，才肯离开一点。"),
        new Tale(Form.Candle,"护住的微火","两片贝壳替它挡住了水流。"),
        // 回声阶海
        new Tale(Form.Letter,"未寄出的道歉","地址写得很工整，邮票却从没贴上。"),
        new Tale(Form.Clock,"停在散场的表","再早一分钟，就能拉住那只手。"),
        new Tale(Form.Pen,"干涸的墨水","最后一滴墨，落在了对不起的对字上。"),
        new Tale(Form.Plane,"折坏的机翼","第二次折的时候，纸沿着旧痕裂开了。"),
        new Tale(Form.Book,"空着的末章","前面每一页，都在等这一页。"),
        new Tale(Form.Flower,"迟到的花","约好的长椅已经搬走了，花今天才开。"),
        // 双生海沟
        new Tale(Form.Anchor,"留在港口的锚","船走了，链子还在潮水里数日子。"),
        new Tale(Form.Locket,"两半的坠子","合拢时，终于看清了另一半海岸。"),
        new Tale(Form.Compass,"家书里的方向","海图上没有家，指针却认得。"),
        new Tale(Form.Bottle,"寄往上游的瓶","潮水退了又来，它仍在找那双手。"),
        new Tale(Form.Lamp,"舷窗灯","隔着整条海沟，有盏灯和它一起亮。"),
        new Tale(Form.Chime,"远岸的音管","轻轻碰它。另一岸会替你把尾音唱完。"),
        // 落英海
        new Tale(Form.Kite,"断线以后","线松开的那一刻，它才飞过了山。"),
        new Tale(Form.Anchor,"松开的锚链","解开最后一环，船身轻轻浮了起来。"),
        new Tale(Form.Fan,"流水折扇","水把旧字洗淡了，纸上只剩一座山。"),
        new Tale(Form.Boat,"载走旧事的船","把那句话放上去，看它顺水漂远。"),
        new Tale(Form.Cage,"放晴的鸟笼","门开着，里面只剩一根绒毛。"),
        new Tale(Form.Leaf,"松手的叶子","离开枝头以后，才知道水有多软。"),
        // 长灯海
        new Tale(Form.Glass,"破晓沙漏","最后一粒沙落下时，第一扇窗亮了。"),
        new Tale(Form.Star,"还没许的愿","今晚先挑好一颗星，明天再告诉它。"),
        new Tale(Form.Scope,"朝东的望远镜","镜片擦了又擦，等第一条金线。"),
        new Tale(Form.Flower,"明日花苞","花瓣还没打开，里面已经有了光。"),
        new Tale(Form.Box,"生日前夜","系带下悄悄留了一个好解的活结。"),
        new Tale(Form.Wheel,"迎风的小风车","风还在很远的地方，它已经动了。"),
        // 镜渊
        new Tale(Form.Chair,"独座","前排和后排，都只有一个座位。"),
        new Tale(Form.Cup,"一人份的热茶","水开了，习惯性地又拿出一只杯子。"),
        new Tale(Form.Moon,"水底月亮","它和天上的那轮，始终隔着一片海。"),
        new Tale(Form.Bell,"无人应门","第一声是铃，第二声还是铃。"),
        new Tale(Form.Boat,"一叶孤帆","帆布鼓了起来，甲板上只有一双脚印。"),
        new Tale(Form.Shell,"听海螺","贴近耳朵，听见了自己的心跳。"),
        // 深苇海
        new Tale(Form.Box,"沉在苇根的匣子","盖子合上，水面一个泡泡也没冒。"),
        new Tale(Form.Mask,"假面舞会","散场以后，没人知道你来过。"),
        new Tale(Form.Bottle,"海底密信","信只肯在瓶子转过背面时展开。"),
        new Tale(Form.Key,"第七把钥匙","试过六扇门。第七扇藏在影子里。"),
        new Tale(Form.Mirror,"起雾的镜面","写下一个字，趁雾还在，把它擦掉。"),
        new Tale(Form.Locket,"贝母暗扣","轻按那颗珍珠，夹层里是另一片海。"),
        // 听风台
        new Tale(Form.Kite,"放长的线","风筝朝云背后拐了个大弯。"),
        new Tale(Form.Bird,"不归巢的纸鹤","这一次，随便挑个方向吧。"),
        new Tale(Form.Wheel,"顺风的叶轮","风从哪边来，它就朝哪边笑。"),
        new Tale(Form.Plane,"没写地址的飞机","没有目的地，哪里都可以降落。"),
        new Tale(Form.Cage,"敞开的天窗","笼门卸下来，正好做了一架小秋千。"),
        new Tale(Form.Chime,"四面风","风从四个方向来，没有两声相同。"),
        // 绯花屿
        new Tale(Form.Flower,"第一朵笑","一朵开了，旁边的也忍不住了。"),
        new Tale(Form.Crown,"野花冠","最大的一朵，偏要戴在耳朵旁边。"),
        new Tale(Form.Bell,"节庆铃","还没跑到街角，就听见有人笑。"),
        new Tale(Form.Fan,"花火扇","一抖手腕，夏天在掌心炸开。"),
        new Tale(Form.Wheel,"糖果风车","转得快了，六种颜色甜成了一种。"),
        new Tale(Form.Cup,"碰杯的午后","茶洒了一点，两个人都笑了。"),
        // 落泉岛
        new Tale(Form.Leaf,"水面一叶","涟漪一圈圈散开，叶子慢慢停了。"),
        new Tale(Form.Glass,"水滴沙漏","等一滴水落完，再轻轻吸一口气。"),
        new Tale(Form.Shell,"静音的海螺","最里面那一圈，连风都放轻了脚步。"),
        new Tale(Form.Candle,"不晃的烛火","坐得够久，火尖也坐直了。"),
        new Tale(Form.Boat,"睡着的小舟","桨搁在岸上，水替它摇着摇篮。"),
        new Tale(Form.Moon,"泉心的月影","等到最后一滴水落下，月亮又圆了。"),
        // 星轨庭
        new Tale(Form.Scope,"观星筒","今晚看见的光，出发时我还没出生。"),
        new Tale(Form.Star,"北方的星星","沿这点光一直往前，会到哪里呢？"),
        new Tale(Form.Compass,"追星罗盘","指针抬起头，越过了地平线。"),
        new Tale(Form.Frame,"远方的窗框","框里有一座山，山背后还有海。"),
        new Tale(Form.Lamp,"升空的灯","火苗一跳，脚下的屋顶就小了一点。"),
        new Tale(Form.Crown,"星轨冠","再长高一点，就能碰到下一颗星。"),
    };
}
