// The smaller index opens each shared memory. These conversations belong
// to pairs, not locations. A return visit reverses who serves the tea.
internal sealed partial class IslandFolk {
    static readonly string[][] Neighbours={
        new[]{"沈简，夹在信里的苔还绿吗？","绿着呢。纸上多出了一座小岛。","那一角别裁掉，底下住着蜗牛。","好，我给它留一扇纸门。"},
        new[]{"陶伯，昨晚水上飘的灯是你的？","有一盏是。另一盏一直跟着我。","那是月亮跟你回家呀。","怪不得捞了半天，袖子都湿了。"},
        new[]{"船上的旧账簿，还要补吗？","补前头就成，后头都画了鱼。","那条戴斗笠的，也是鱼？","我孙女画的。她说那是我。"},
        new[]{"阿棠，昨晚有朵花亮了一夜。","你是不是把灯忘在花丛里了？","我找了一早上，还真有可能。","先借我一晚，给晚开的那朵照照路。"},
        new[]{"你送的花瓣，压成书签了。","哪一页最好看？","有你写错字，又画了朵花的那页。","嘘，那本书可别往外借。"},
        new[]{"阿棠，我桨上冒出一截新芽。","别摘，等它开了花再划。","那一船客人可怎么过河？","我给你编只花筏，先载最小的。"},
        new[]{"洪九，小兔子又在你炉边睡着了。","我连落锤都放轻了。","怪不得这回的铃声这么软。","你听，像不像小爪子踩过苔藓？"},
        new[]{"我给你的铃拓了张花样。","咦，这里怎么多了个缺口？","那是你试音时留下的指印。","留着吧，往后也认得是我做的。"},
        new[]{"船头那只铃，起雾也听得清。","听着像什么？我试了三种铜。","像岸上有人用碗沿敲筷子。","哈哈，那就叫它回家吃饭。"},
        new[]{"我往铃里塞了一瓣海棠。","难怪昨天怎么摇都没响。","现在呢？仔细听。","响了，还把春天抖了我一身。"},
        new[]{"婆婆，星星也会长苔吗？","在同一个地方停得够久，就会。","那我明天带把小刷子去。","先等等，给它们留条绿毯过冬吧。"},
        new[]{"您那张星图，折痕快断了。","这一折，正好是北边那道河。","我拿银线给您缝座桥。","好，天上的人也能来串门了。"},
        new[]{"昨儿有颗星落在我船舷边。","还带着条小尾巴，是不是？","是啊，凉丝丝的，一碰就跑。","那是银鱼。天上的那颗还在。"},
        new[]{"婆婆，您说哪朵花最像星星？","你窗外那朵，缺了一瓣的。","可它一点也不圆呀。","少的那瓣，正好让月光进来。"},
        new[]{"我把七颗星的间距刻上了铃。","转半圈，让我瞧瞧。","这样能看出是哪一片天吗？","能。就是你家屋檐上面那片。"},
        new[]{"闻榫，小木匣的盖子合不上啦。","我那天留了两分缝呢。","里头的苔长高了这么多。","那就添一层，给它做间小楼。"},
        new[]{"书架最上边还空着一格。","留给哪本书？我好量量宽。","留给那只爱听故事的猫。","懂了。得给尾巴开个小口。"},
        new[]{"这块船板，能做两张凳子吗？","能，不过上头的刻痕要留吗？","留，那是孩子们一年年的身高。","那就做成长凳，让他们挨着坐。"},
        new[]{"窗棂能不能再宽一指？","又有哪一枝花想进屋？","是一对燕子，衔着草来过三趟了。","明早就去。我给它们搭个托。"},
        new[]{"上回那柄木锤，拿着正好。","没嫌它轻？我换了块老木头。","轻点好，教小徒弟不累手。","那我再削一柄小的，刻上她的名。"},
        new[]{"闻榫，你做的窗正对着北星。","我照您画的那根线安的。","现在躺下也知道哪边是北了。","那就早些睡，星星有窗框看着呢。"}
    };
    static readonly string[][] Gifts={
        new[]{"这包青苔，搁在背阴的地方。","我给它腾出北窗那只浅碟。"},
        new[]{"带了几张新纸，摸摸这道边。","真软。我拿它给老朋友写封信。"},
        new[]{"船上带了点菱角，刚煮好的。","正好，留一半明早配粥。"},
        new[]{"这枝花给你，路上也没掉一瓣。","插在窗边，外头经过也能看见。"},
        new[]{"这只小铃，挂在门后头吧。","好。你下回来，它先替我问好。"},
        new[]{"我把下次流星的日子记下来了。","到时候一起看，别忘了来喊我。"},
        new[]{"这块木头磨平了，给你垫茶壶。","还有松香呢。往后泡茶都用它。"}
    };
    static readonly string[][] Farewell={
        new[]{"该回去了，明天来我家坐坐。","好。经过石阶的时候慢一点。"},
        new[]{"茶都喝完了，我也该走啦。","拿上这包点心，路上吃。"},
        new[]{"这阵风正顺，我就先走了。","等你到家，把窗边的灯点亮吧。"},
        new[]{"我得回去收拾收拾了。","再带两个橘子，甜的那种。"}
    };
    internal int Speaker {get;private set;}=-1;
    internal string Said {get;private set;}
    internal float PhraseAge {get;private set;}
    void ClearPhrase(){Speaker=-1;Said=null;PhraseAge=0;}
    void Exchange(DayPlan.Visit v,int day,float age){
        float length=(v.end-v.start)/DayPlan.Rate;
        int a=System.Math.Min(Index,visitorId),b=System.Math.Max(Index,visitorId);
        int key=b*(b-1)/2+a;
        void Voice(string[] lines,float elapsed,int first,int second){
            int turn=(int)(elapsed/4);
            if(turn>=lines.Length)return;
            PhraseAge=elapsed-4*turn;
            Speaker=turn%2==0?first:second;
            Said=lines[turn];
        }
        if(age>=length-8)Voice(Farewell[(day+key)%4],age-length+8,visitorId,Index);
        else if(age<16)Voice(Neighbours[key],age,a,b);
        else if(age>=36)Voice(Gifts[Index],age-36,Index,visitorId);
        else if(age>=22)Voice(Gifts[visitorId],age-22,visitorId,Index);
    }
}
