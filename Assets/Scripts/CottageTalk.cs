// The questions come from what can be seen on the shelf in each home.
// Directions still use the live map and quest state from the outdoor visit.
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
internal sealed partial class IslandFolk {
    readonly struct Visit {
        internal readonly string hello,again,ask,reply,last;
        internal Visit(string hello,string again,string ask,string reply,string last){
            this.hello=hello;this.again=again;this.ask=ask;this.reply=reply;this.last=last;
        }
    }
    static readonly Visit[] visits={
        new Visit(
            "进来，帮我挡一会儿风。才点上三盏小灯，火苗还没站稳呢。",
            "听见窗底下那阵窸窸窣窣了么？兔子又带着一窝小的，来借我的灯了。",
            "怎么有一盏挂得矮？",
            "那盏归最小的兔子管。它蹬直了腿，鼻尖将将能碰到灯穗。",
            "昨晚我睡得早。今早起来，最矮的那盏已经熄了。它倒记得。"),
        new Visit(
            "先喝口茶。架上的两片纸才晾好，开门轻点儿，别又给吹跑了。",
            "那两片纸干透了。隔着窗一照，连写信人拿纸时摁的指印都看得清。",
            "这两半信能拼上吗？",
            "试过。字能接上，纸边也能接上。可你看，左边晒黄了，右边还新着。",
            "一个人把信收在匣里，一个人天天拿出来读。两个人都说，没怎么惦记。"),
        new Visit(
            "鞋湿了就搁门边。这里坐，抬头当心，那两支小桨我还没挂牢。",
            "今早门外多了两双湿鞋。茶壶都见底了，来，我替你再烧一壶。",
            "这么小的桨也能渡船？",
            "能哩。我掌舵，他坐在船头，两只手一边一支，拼了命地往回划。",
            "问他怎么回事，他说娘在岸上招手，得回去，让娘再抱一抱。"),
        new Visit(
            "小心别碰花瓶。方才你一进门，茶里就落了三瓣花。",
            "今早又少了一朵。你看看枕头底下，小家伙们睡醒了就爱把花藏那儿。",
            "两只小瓶怎么空着？",
            "左边那只，等今天第一个来看我的人挑。右边的，给舍不得摘花的人。",
            "哎呀，忘了问你。要是只闻闻香，你愿意在这儿多坐一会儿吗？"),
        new Visit(
            "手上有灰，茶你自己倒。架上那三口铃，轻点儿碰，邻家娃娃在睡觉。",
            "听，外头那声清亮的。她如今比我敲得好，隔着门我也听得出。",
            "中间那口铃缠的是什么？",
            "旧袖口。她小时候总攥着我的袖子睡。我得去开炉，就把它剪了下来。",
            "后来她长大了，给我做了这口铃。你瞧，那圈线还是她缝的。"),
        new Visit(
            "壁上这张图，你得歪着头看。歪过来一点儿……哎，这样正好。",
            "昨夜鲸又游过窗前。早上我补了一笔，才发觉墨点落在袖子上了。",
            "星图怎么画歪了？",
            "头一回看见它，我正躺在船底补网。船歪了一歪，半边天就掉进了海里。",
            "后来我把星星画正了，怎么也找不见那头鲸。还是照那晚的样子好。"),
        new Visit(
            "你进来的时候，这门可有响动？我磨了一下午，耳朵已经听不准了。",
            "昨晚门外那两声，我听见了。你摸摸这把钥匙，给我攥得发热。",
            "架子中间怎么空了一格？",
            "这儿，钥匙在我手里。小时候她够不着钩子，每回都得喊哥。",
            "去年我把钩子钉矮了些。又一想，她回来时，怕是已经比我高了。")
    };
    string Curiosity=>AtResidence?visits[Index].ask:questions[Index];
}
