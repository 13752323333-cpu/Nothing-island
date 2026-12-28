// The wind carries an unfinished letter. Local scenes can be visited in any
// order. Only the fragments in Journey have a fixed reading order.
#if UNITY_6000_7_OR_NEWER
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
internal static class WindLines {
    // The player's words are silent. Only Feng speaks through the wind.
    internal const string Waking="我记得雨落在手心的感觉。\n可我……叫什么来着？";
    internal const string FirstCall="我想说「听得见」。\n怎么响起了一声铃？";
    internal const string HeardYou="听见了！刚才那一声，是你呀。以后这样叫我就好。";
    internal const string Back="又见面了。上回那段路，我还记得。";
    internal const string Memory="好奇怪。明明是头一回听，我却知道下一句。";
    internal const string Reflection="我歪了歪头。水里那张陌生的脸，也跟着歪了歪。";
    internal const string GoBack="我想回雾杉岛。那扇门里面，是不是还有人在等？";
    internal const string Reply="我在。";
    internal const string Realization="原来，我就是她等了那么久的那声回答。";
    internal const string MyName="铃兰。\n嗯，我叫铃兰。";
    internal const string Named="铃兰。好，这次我记住了。接下来想去哪儿？我跟着你。";
    internal const string Rest="嗯，就坐在这儿吧。我也把声音放轻些。";
    internal const string AskToSit="我能在你旁边坐一会儿吗？";
    internal const string SitTogether="这次换我陪你。什么时候想走了，碰一下铃就好。";
    internal static bool IsSeatedLine(string line)=>line==Rest || line==AskToSit || line==SitTogether;
    internal static bool IsThought(string line)=>line==Waking || line==FirstCall || line==Memory ||
        line==Reflection || line==GoBack || line==Reply || line==Realization || line==MyName;

    // In the same order as the seven shores, their seas, the four cloud
    // havens, the open sky and the crossings below the clouds.
    internal static readonly string[] Arrival={
        "喂……听得见吗？我叫风，住在那扇旧门的门缝里。你呢？",
        "白桦树认得我。小时候，我总把信藏在它的白衣裳里。",
        "榕树垂下这么多根，像有好多手，舍不得松开。",
        "那年送她走，樱花落得太急。我连她的背影都没看清。",
        "红杉长高了一大截。树下还留着两个人的位置。",
        "到了枯海岛，我说话总会轻一点。这里的水，听得太清楚了。",
        "藏潮岛的柳枝垂得很低。说悄悄话的时候，它们会替你遮一遮。",
        "轻些。候潮海里，住着一颗比浪花还胆小的心。",
        "有半句话，跟着一只瓶子，沉进了回声阶海。",
        "很久以前，有人托我，把岸上的灯火送到海底。",
        "落英海收下了那么多花瓣。最沉的，却是一把小钥匙。",
        "长灯海的光，一天只长一点。来早了，也有来早了的好处。",
        "在镜渊，我听过一支很长的歌。每一句后面，都空着一拍。",
        "深苇海有一扇门。想推开它的人，得先学会替人保密。",
        "听风台到了。你猜，风停下来的时候，铃在听谁？",
        "我最喜欢飞过绯花屿。就算空着手，也能带走一身花香。",
        "落泉岛的水从云上落下去，到了很远的地方，才变成雨。",
        "星轨庭里，有人把想去的地方，连成了一片星空。",
        "再往上一点。你看，困住我们的那场雾，从这里看，是云。",
        "岛与岛之间的路看不见。你挑一座岛，我来摆渡。"
    };
    internal static readonly string[] Wander={
        "咦，你翅膀上沾着一点墨。别擦，我帮你吹吹。",
        "我记得她笑起来的样子。可她的声音，得靠树叶帮我想。",
        "我见过一根细细的气根，花了好几个雨季，才碰到泥土。",
        "她走的那天，偷偷往我手里塞了一把花瓣。",
        "她小时候总和红杉比身高。后来，就改成比谁站得久。",
        "她曾对着湖水练习说自己的名字。一遍比一遍响。",
        "有些话到了嘴边，又咽回去了。苇叶替它们轻轻响了一下。",
        "落进海里的，是那天没敢说出口的话。你听，连浪都小声了。",
        "海水把墨迹晕成一朵小花。只有开头的那几个字，还看得清。",
        "想家的水手会闭上眼，数从码头到家门口，一共有几步。",
        "我从前以为，放手的东西一定会沉下去。",
        "我试过守着一颗珍珠，看它长大。一眨眼，就错过了。",
        "我跟着那支歌游了好远。唱歌的家伙，一直给谁留着空呢？",
        "我答应过，无论听见什么，都不会把它吹回岸上。",
        "来到这里，我才知道，原来风也可以歇一歇。",
        "小时候她一笑，我就把整树的花吹得乱七八糟。",
        "有一滴水在这里等了好久，才肯往下跳。我陪它等过。",
        "要是你也有一颗想去的星星，悄悄指给我看吧。",
        "岛上留下了那天发生的事，没敢做的梦，倒全飘到云上来了。",
        "我以前总走最近的路。今天，想跟你绕一点远。"
    };
    internal static readonly string[] Return={
        "雾里那条路还认得你。你看，门口的苔藓都倒向这边了。",
        "上次经过这里，我夹了一片叶子在书里。今天，翻到这一页了。",
        "兜了这么大一圈，那根细细的气根，还在往下长呢。",
        "再回来，才发现告别那天的花，也落在了我身上。",
        "又到红杉树下了。这一次，你想坐哪一边？",
        "这回，湖面上多了一个我熟悉的身影。是你呀。",
        "柳条给我们让了条路。它还记得上回的悄悄话。",
        "我们回来了。这次，我知道怎么把脚步放轻了。",
        "有些话，隔了很久，再听一遍，就听出了另一层意思。",
        "我以前不懂，那盏灯为什么不肯灭。现在，我们不是又回来了吗？",
        "这回，两手空空地游，好像轻了许多。",
        "回来的路上，我一直在想，那颗珠子今天是什么样子。",
        "这一次，轮到我们先开口了。你好呀，唱歌的朋友。",
        "那扇门还在。上次没说出口的，今天也可以不说。",
        "隔了这么远，我一听就知道，是这里的铃声。",
        "你一回来，我又想把花吹得满天都是了。",
        "说不定，我们在下面遇见的那场雨，也回到了这里。",
        "又绕回来啦。看来我们也有自己的轨道。",
        "这次你来挑一朵云吧。我们跟着它，飞到想停的时候。",
        "这条路，我已经记住了。闭着眼睛，也能找到你。"
    };
    internal static readonly string[] Landmark={
        "听，两下。她从前这样问我，在吗？我总会替她碰一下门环。",
        "树皮上的眼睛合上了。嘘，让它把那年秋天再看一遍。",
        "这只老铃铛，没风也会响。你听，我可没碰它。",
        "别急着抬头。水里那棵樱树，还开着送别那天的花。",
        "灯下还有热气。看来，那个人刚刚才起身。",
        Reflection,
        "你靠近水的时候，柳条也凑了过来。它很好奇，又装作没在听。"
    };
    internal static readonly string[] Shelter={
        "那间小屋的主人，总说苔藓长得慢，等人回来正好。",
        "她把散落的日子，一页一页，在这间屋里装订起来。",
        "从这段屋檐下经过，我的声音会变成一串小铃。",
        "就在这儿，我们躲过一场雨。雨停了，谁也没提赶路的事。",
        "我还记得这间屋子的味道。新刨开的木头，带一点甜。",
        "她常在岸边坐到月亮升起来。身旁，留着一小块空地方。"
    };
    internal static readonly string[] Shrine={
        "这么多铃声里，我认得最小的那一声。她小时候也这样笑。",
        "接住一片吧。上次我想留一片，一高兴，全吹跑了。",
        "我把声音放进泉水里了。等下一场雨，你就能听见。",
        "你看，绕了那么远的星星，也会经过出发的地方。"
    };
    internal static readonly string[] Ruin={
        "穿过这道月门的时候，连潮水都放轻了脚步。",
        "书库沉下来的那天，没写完的句子，全游了出去。",
        "从桥的两头一起出发，走到中间，刚好能牵住手。",
        "从前，出海的人在这里道别。留下的人，等到天黑才走。",
        "守塔的人说，点灯的时候，他总会想起一个明天。",
        "这座星盘把天上的路，悄悄画在了海底。",
        "走廊尽头的回声，到这里就停了。它也懂得保密。"
    };
    internal static readonly string[] Cave={
        "洞里这么黑，小小的一点亮，就够看清回去的路了。",
        "你看岩壁上的一圈一圈。海也有年轮啊。",
        "隔着这么远，细细的一根线，轻轻一动，两头都知道。",
        "在这座洞里，花瓣落得很慢。足够好好说一声再见。",
        "小时候我怕黑，她就在手心里，给我藏一点这样的光。",
        "同一束光，穿过这里，就有了好多种颜色。",
        "一片小小的叶子，也能把一个夏天藏得很好。"
    };
    // A pause between discoveries gives the player time to make the
    // connection. No named island is required before the final reply.
    internal static readonly (int stories,string line)[] Journey={
        (0,"有人没把话说完，潮水就把他手边的东西送来。慢慢地，堆成了空灵岛。"),
        (1,Memory),
        (2,"我也带着一封信。信封上没写地址，只画了一扇歪歪的小门。"),
        (3,"门里住过一个小姑娘。她一喊「风」，我就从门缝里钻进来。后来，这就成了我的名字。"),
        (4,"她怕雷。敲两下，问我在吗。我就推一下门环，答她一声。"),
        (5,"搬家前那晚，她敲了两下。第一下，我听成了雨。后来……谁也没再敲。"),
        (6,"好多年后，我在别人的窗台上，认出了她画的门。还是歪的。"),
        (7,"她长大了。她把这封信交给我，说，请送给那晚等在门里的我。"),
        (8,"那晚雨水洇开了最后两个字。你翅膀上的墨，和这封信一个颜色。"),
        (8,GoBack)
    };
    internal const string AtDoor="信递进去了。听，她又敲了两下。有人在吗？";
    internal const string Reminder="信还在我这儿。想回去的时候，雾杉岛的旧门就在树根桥那头。";
    internal const string Home="早啊，铃兰。昨晚门里的孩子睡得很熟，一次也没被雷吵醒。";
    internal const string UnnamedHome="早啊。昨晚门里的孩子睡得很熟，一次也没被雷吵醒。";
    internal const string QuietDoor="你听，里面那把椅子，终于挪回饭桌旁了。";
    internal static readonly string[] Ending={
        Reply,
        "你一出声，信上的墨就慢慢聚回来了。最后一行写着，我在。",
        Realization,
        "门边开了一枝小白花。她说，花响起来，声音和你一样。那花叫铃兰。"
    };
}
