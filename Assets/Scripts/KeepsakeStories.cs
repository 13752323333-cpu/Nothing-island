// Each chapter has six small memories. Keep the surface and the sea
// separate even when both belong to the same island.
internal sealed partial class Keepsakes {
    enum Form { Clock, Lamp, Chair, Glass, Cup, Bell, Book, Frame, Leaf, Plane, Pen, Kite, Spool, Boat, Letter, Chime, Compass, Umbrella, Fan, Flower, Bird, Key, Candle, Mirror, Mask, Moon, Box, Locket, Bottle, Shell, Cage, Anchor, Star, Scope, Wheel, Crown }
    readonly struct Tale {
        public readonly Form form;
        public readonly string title,line,letter,narration;
        public Tale(Form shape,string name,string thought,string letter){
            form=shape;title=name;line=thought;this.letter=letter;
            narration=thought+"\n「"+letter+"」";
        }
    }
    const int PerChapter=6,SeaStart=7,SkyStart=14;
    static readonly int[] Dye={
        0x8ccea9,0xe9b348,0xe98352,0xf597af,0xf9a24c,0x97bbee,0x78d8ae,0x59d6cd,0xb5a0ec,0xf09073,0xff9bbb,0xffd16c,0x7fafe2,0x74deb4,0x84dfdf,0xff8fb4,0x76d9ef,0xc0a5ff
    };
    readonly Tale[] Stories={
        // 雾杉岛
        new Tale(Form.Clock,"慢一刻的钟","钟慢了一刻，怕赶路的人迟到。","晚一点也没关系，饭还热着。"),
        new Tale(Form.Lamp,"门廊灯","天还没黑。她怕你在雾里认错门。","那么多盏灯里，有一盏只等你。"),
        new Tale(Form.Chair,"窗边的空椅","椅脚下的苔，只有朝门的那边磨秃了。","我总觉得，下一声脚步就是你。"),
        new Tale(Form.Glass,"长夜沙漏","每晚翻过来一次，今夜忘了。","昨晚睡得很好，梦里你回来了。"),
        new Tale(Form.Cup,"加过水的茶","第三遍水了，还是给你留着热的。","多坐一会儿吧，等茶凉了再走。"),
        new Tale(Form.Bell,"门外的铃","绳子接长了两截。小个子也够得着。","我又长高了。你来看一眼，好吗？"),
        // 白桦岛
        new Tale(Form.Book,"压花册","翻到那一页，身上又沾满了草籽。","有些春天，夹在纸里也不会老。"),
        new Tale(Form.Frame,"秋游合影","最矮的那个，踮着脚也只露出帽子。","帽子底下，是我最想再见的小孩。"),
        new Tale(Form.Leaf,"夹在书里的秋天","叶脉还记得那条回家的小路。","闭上眼睛，我还能走到那扇门前。"),
        new Tale(Form.Plane,"课桌下的纸飞机","机翼上写着放学后见。","那时候的明天，真的好容易见面。"),
        new Tale(Form.Pen,"掉漆的钢笔","笔杆上还留着两颗小小的牙印。","写不出作文的时候，你就坐在旁边。"),
        new Tale(Form.Kite,"树梢的风筝","一拉线，跑在前面的笑声就回来了。","那天的风，原来一直吹到今天。"),
        // 榕树岛
        new Tale(Form.Spool,"越洋的红线","这头打了结，那头也轻轻动了一下。","隔着一片海，你也在缝同一轮月亮吗？"),
        new Tale(Form.Bell,"旧铜铃","你摇过的那一声，还在气根之间走。","再叫我一声吧，就像小时候那样。"),
        new Tale(Form.Boat,"逆流的小船","水往东去，船头却一直朝西。","如果遇见她，请说我也常常回头。"),
        new Tale(Form.Letter,"反复折起的信","纸薄得透光。那句想你还看得清。","只有在纸上，我才敢说这么多。"),
        new Tale(Form.Chime,"两地的风铃","最远的那根管子，总是晚响一拍。","我会等到最后一声，那是你的回答。"),
        new Tale(Form.Compass,"偏心的罗盘","针尖总偏一点，刚好指向你家。","你搬过那么多次家，我还记得第一扇窗。"),
        // 樱雨岛
        new Tale(Form.Umbrella,"留在檐下的伞","雨停了。这回你不用送我了。","伞就搁在这里。以后下雨，别淋着。"),
        new Tale(Form.Fan,"合拢的春天","扇面上最后一朵花，落进了溪里。","那年一起看的花，今天我替你看了。"),
        new Tale(Form.Flower,"末班车的花","到站时，花束已经分给了整节车厢。","谢谢你陪我坐了这么长一段路。"),
        new Tale(Form.Bird,"送行的纸鹤","飞过这一级石阶，就别再回头了。","往前飞吧，我会看到你变成一个小点。"),
        new Tale(Form.Key,"归还的房门钥匙","我把钥匙放回了花盆底下。","从今天起，进门前我要先敲门了。"),
        new Tale(Form.Leaf,"末页书签","这次从书里抽出了它，轻轻合上。","很高兴，我曾在你的故事里住过。"),
        // 红杉岛
        new Tale(Form.Cup,"两只茶杯","一只怕烫，一只总把茶吹凉了才递来。","后来我才懂，你其实也怕烫。"),
        new Tale(Form.Lamp,"分一半的灯","挪到桌子正中，两个人都看得清。","你读得慢一点，我想和你一起翻页。"),
        new Tale(Form.Chair,"挨在一起的椅子","讲到好笑的地方，两把椅子一起吱呀。","再讲一遍吧，我喜欢听你先笑起来。"),
        new Tale(Form.Book,"睡前那一页","你念左边，我念右边。谁也不舍得翻。","故事讲完了，还可以再说一会儿话。"),
        new Tale(Form.Candle,"接火的小烛","小的那支灭了，大的就凑了过去。","靠近一点，我这里还有光。"),
        new Tale(Form.Spool,"一团绒线","我把手撑开，陪你把一整个冬天绕完。","我最喜欢的部分，是你一直伸着手。"),
        // 枯海岛
        new Tale(Form.Mirror,"银水手镜","水平了。镜子里的人也松了口气。","辛苦了。今天终于肯好好看看你。"),
        new Tale(Form.Mask,"卸下的面具","内侧画着一张没人见过的笑脸。","没有人在看，也可以笑得这么好看。"),
        new Tale(Form.Frame,"给自己的相框","往前站一点，正好装得下现在的你。","别往旁边让了，这一张只拍你。"),
        new Tale(Form.Compass,"无北的罗盘","转了一圈，指针停在了你的脚边。","这一次，想去哪里就由你来定。"),
        new Tale(Form.Moon,"缺了一角的月亮","那道缺口，每个月都有几天会回来。","你不必等到圆满，才值得被看见。"),
        new Tale(Form.Pen,"签名的笔","练了许多名字，还是自己的写得最顺。","请把自己也写进愿望里。"),
        // 藏潮岛
        new Tale(Form.Key,"衣领下的小钥匙","藏在心口太久，铜齿都暖了。","有些门，等你想开的时候再开。"),
        new Tale(Form.Box,"暗格木匣","摸到第二层底板时，你停了手。","我替你守在外面，里面的事归你。"),
        new Tale(Form.Locket,"合照的背面","照片背后有个名字，只写了第一个字。","念到这里，我已经知道是谁了。"),
        new Tale(Form.Bottle,"无字的瓶","瓶壁起了雾，指印慢慢显出来。","我认得你留在玻璃上的那一小圈。"),
        new Tale(Form.Book,"藏页的日记","两页粘在一起，中间藏着一根蓝羽毛。","这一页，就让它永远合着吧。"),
        new Tale(Form.Bell,"塞了棉花的铃","今天的事，只有你和我知道。","谢谢你，听完以后什么也没问。"),
        // 候潮海
        new Tale(Form.Shell,"躲潮的贝","壳只开了一条缝，刚够看看你。","今天就看到这里，已经很勇敢了。"),
        new Tale(Form.Lamp,"小夜灯","睡着以前，能不能先别关灯？","好。等你睡熟了，我再轻轻走。"),
        new Tale(Form.Cage,"没上锁的笼子","门一直开着。它今天先迈出一只脚。","门会一直开着，明天再试也行。"),
        new Tale(Form.Umbrella,"挡浪的小伞","一听见浪声，伞骨就绷得紧紧的。","浪来时怕得发抖，也能把伞撑住。"),
        new Tale(Form.Bird,"试飞的纸鸟","它在掌心练了很久，才肯离开一点。","手还在这里，随时都能落回来。"),
        new Tale(Form.Candle,"护住的微火","两片贝壳替它挡住了水流。","你护住的那点光，后来也照到了我。"),
        // 回声阶海
        new Tale(Form.Letter,"未寄出的道歉","地址写得很工整，邮票却从没贴上。","有句话迟到了很多年。对不起。"),
        new Tale(Form.Clock,"停在散场的表","再早一分钟，就能拉住那只手。","如果还能赶上，我想先抱住你。"),
        new Tale(Form.Pen,"干涸的墨水","最后一滴墨，落在了对不起的对字上。","你等的那三个字，我终于说完了。"),
        new Tale(Form.Plane,"折坏的机翼","第二次折的时候，纸沿着旧痕裂开了。","那道折痕，是我认真试过第二次的地方。"),
        new Tale(Form.Book,"空着的末章","前面每一页，都在等这一页。","我欠你的结尾，能从今天开始写吗？"),
        new Tale(Form.Flower,"迟到的花","约好的长椅已经搬走了，花今天才开。","来迟的春天，我也想亲手送给你。"),
        // 双生海沟
        new Tale(Form.Anchor,"留在港口的锚","船走了，链子还在潮水里数日子。","原来留在岸上的人，也走了那么远。"),
        new Tale(Form.Locket,"两半的坠子","合拢时，终于看清了另一半海岸。","我们看见的海，合起来才是完整的。"),
        new Tale(Form.Compass,"家书里的方向","海图上没有家，指针却认得。","每一封信的开头，我都听见你叫我。"),
        new Tale(Form.Bottle,"寄往上游的瓶","潮水退了又来，它仍在找那双手。","沿河的每一扇窗，我都以为是你家。"),
        new Tale(Form.Lamp,"舷窗灯","隔着整条海沟，有盏灯和它一起亮。","今晚我也开着灯，你往这边看。"),
        new Tale(Form.Chime,"远岸的音管","轻轻碰它。另一岸会替你把尾音唱完。","好多年了，我们还会接上彼此的下半句。"),
        // 落英海
        new Tale(Form.Kite,"断线以后","线松开的那一刻，它才飞过了山。","手心还留着线的印子。风已经很远了。"),
        new Tale(Form.Anchor,"松开的锚链","解开最后一环，船身轻轻浮了起来。","往前走吧，岸会记得你来过。"),
        new Tale(Form.Fan,"流水折扇","水把旧字洗淡了，纸上只剩一座山。","原来忘了几行，也还记得那座山。"),
        new Tale(Form.Boat,"载走旧事的船","把那句话放上去，看它顺水漂远。","想说的话，交给水流就好。"),
        new Tale(Form.Cage,"放晴的鸟笼","门开着，里面只剩一根绒毛。","你自由的那天，屋子也亮了起来。"),
        new Tale(Form.Leaf,"松手的叶子","离开枝头以后，才知道水有多软。","落下来的时候，原来也有人接住我。"),
        // 长灯海
        new Tale(Form.Glass,"破晓沙漏","最后一粒沙落下时，第一扇窗亮了。","再等一小会儿，天边已经有颜色了。"),
        new Tale(Form.Star,"还没许的愿","今晚先挑好一颗星，明天再告诉它。","明天醒来，还有一件事值得期待。"),
        new Tale(Form.Scope,"朝东的望远镜","镜片擦了又擦，等第一条金线。","我把最靠窗的位置留给了明天。"),
        new Tale(Form.Flower,"明日花苞","花瓣还没打开，里面已经有了光。","明早第一眼，我就来看你。"),
        new Tale(Form.Box,"生日前夜","系带下悄悄留了一个好解的活结。","我已经想象了好多次你拆开它的样子。"),
        new Tale(Form.Wheel,"迎风的小风车","风还在很远的地方，它已经动了。","我听见夏天在路上了。"),
        // 镜渊
        new Tale(Form.Chair,"独座","前排和后排，都只有一个座位。","今天也给自己留了最好的位置。"),
        new Tale(Form.Cup,"一人份的热茶","水开了，习惯性地又拿出一只杯子。","那就慢慢喝完这一杯，陪陪自己。"),
        new Tale(Form.Moon,"水底月亮","它和天上的那轮，始终隔着一片海。","抬头的时候，希望有人也正看着它。"),
        new Tale(Form.Bell,"无人应门","第一声是铃，第二声还是铃。","没人回答的晚上，我轻声说了句我在。"),
        new Tale(Form.Boat,"一叶孤帆","帆布鼓了起来，甲板上只有一双脚印。","辛苦掌舵了，今晚靠岸歇一歇吧。"),
        new Tale(Form.Shell,"听海螺","贴近耳朵，听见了自己的心跳。","好久没这样安静地听你说话了。"),
        // 深苇海
        new Tale(Form.Box,"沉在苇根的匣子","盖子合上，水面一个泡泡也没冒。","沉下去的事，也值得被好好收着。"),
        new Tale(Form.Mask,"假面舞会","散场以后，没人知道你来过。","我记得你在最后一支舞里笑过。"),
        new Tale(Form.Bottle,"海底密信","信只肯在瓶子转过背面时展开。","看完以后，替我把瓶口拧紧吧。"),
        new Tale(Form.Key,"第七把钥匙","试过六扇门。第七扇藏在影子里。","等我准备好了，会亲自带你进去。"),
        new Tale(Form.Mirror,"起雾的镜面","写下一个字，趁雾还在，把它擦掉。","有一个名字，我只写给雾看。"),
        new Tale(Form.Locket,"贝母暗扣","轻按那颗珍珠，夹层里是另一片海。","只有我知道，这么小的地方也有潮汐。"),
        // 听风台
        new Tale(Form.Kite,"放长的线","风筝朝云背后拐了个大弯。","再远一点也可以，我会慢慢放线。"),
        new Tale(Form.Bird,"不归巢的纸鹤","这一次，随便挑个方向吧。","今天的天空，哪一条路都属于你。"),
        new Tale(Form.Wheel,"顺风的叶轮","风从哪边来，它就朝哪边笑。","风向变了，我们就换个方向笑。"),
        new Tale(Form.Plane,"没写地址的飞机","没有目的地，哪里都可以降落。","落在哪里，哪里就算今天的家。"),
        new Tale(Form.Cage,"敞开的天窗","笼门卸下来，正好做了一架小秋千。","曾经关住我的地方，如今能荡得很高。"),
        new Tale(Form.Chime,"四面风","风从四个方向来，没有两声相同。","第一次，有这么多声音邀我出发。"),
        // 绯花屿
        new Tale(Form.Flower,"第一朵笑","一朵开了，旁边的也忍不住了。","你一笑，我也忘了刚才为什么难过。"),
        new Tale(Form.Crown,"野花冠","最大的一朵，偏要戴在耳朵旁边。","戴歪一点吧，和小时候一样。"),
        new Tale(Form.Bell,"节庆铃","还没跑到街角，就听见有人笑。","我还没看见你，就跟着笑起来了。"),
        new Tale(Form.Fan,"花火扇","一抖手腕，夏天在掌心炸开。","快看！这一朵只开给我们两个人。"),
        new Tale(Form.Wheel,"糖果风车","转得快了，六种颜色甜成了一种。","多转一圈，今天的甜就分你一半。"),
        new Tale(Form.Cup,"碰杯的午后","茶洒了一点，两个人都笑了。","裙子湿了一小块，快乐却满得溢了出来。"),
        // 落泉岛
        new Tale(Form.Leaf,"水面一叶","涟漪一圈圈散开，叶子慢慢停了。","这会儿，什么都不用赶。"),
        new Tale(Form.Glass,"水滴沙漏","等一滴水落完，再轻轻吸一口气。","把刚才那口气，慢慢还给风。"),
        new Tale(Form.Shell,"静音的海螺","最里面那一圈，连风都放轻了脚步。","在这里，不说话也有人愿意听。"),
        new Tale(Form.Candle,"不晃的烛火","坐得够久，火尖也坐直了。","原来和自己坐一会儿，这么暖。"),
        new Tale(Form.Boat,"睡着的小舟","桨搁在岸上，水替它摇着摇篮。","今天不用划到对岸了。"),
        new Tale(Form.Moon,"泉心的月影","等到最后一滴水落下，月亮又圆了。","等心里静一点，想念就有了轮廓。"),
        // 星轨庭
        new Tale(Form.Scope,"观星筒","今晚看见的光，出发时我还没出生。","它走了好远，恰好赶上我抬头。"),
        new Tale(Form.Star,"北方的星星","沿这点光一直往前，会到哪里呢？","小时候问的那个问题，我想亲自去看看。"),
        new Tale(Form.Compass,"追星罗盘","指针抬起头，越过了地平线。","下一次出发，我想走得比梦远一点。"),
        new Tale(Form.Frame,"远方的窗框","框里有一座山，山背后还有海。","窗开着，总有一天我要去山的背面。"),
        new Tale(Form.Lamp,"升空的灯","火苗一跳，脚下的屋顶就小了一点。","再飞高一点，让家里也看见这束光。"),
        new Tale(Form.Crown,"星轨冠","再长高一点，就能碰到下一颗星。","小时候够不到的星星，今天落在发梢上。"),
    };
}
