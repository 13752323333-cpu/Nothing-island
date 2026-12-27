using UnityEngine;
using static ForestMesh;

// One species per sea. Two pairs share their geometry. They live
// just in front of their own decks, away from the main story encounter.
public sealed partial class DeepSea {
    static readonly string[] Neighbors={"摇铃寄居蟹","信翼海蝶","红线鳗","燕尾飞鱼","芽灯河豚","月耳蛸","苇叶海龙"};
    static readonly string[] Introductions={
        "听见屋檐下的铃声了吗？那只寄居蟹，陪两个小姑娘挨过了第一个雷雨夜。",
        "这家邮局有条规矩。只要海蝶还肯飞，退回来的信就再送一趟。",
        "织坊的红线断过一回。你看那两条鳗，衔着线头，谁也没松口。",
        "渡船走了好多年了。燕尾飞鱼每天还来一趟，贴着水面，替船夫送行。",
        "有人在这儿种下第一粒种子。那晚，河豚鼓着小肚子，给它照了一夜。",
        "剧场里的最后一位演员，是只月耳蛸。哪怕只来一个人，它也会认真谢幕。",
        "茶楼打烊了，海龙才从苇叶里探出头。它偷听过的事，连我都没打听出来。"
    };
    readonly Transform[] residents=new Transform[4];
    readonly MeshRenderer[][] dockViews=new MeshRenderer[4][];
    int answering=-1;
    internal string HarborStory(int end)=>end==0?Introductions[isle]:StopStories[isle];
    static readonly string[] StopStories={
        "小姑娘站在台上，数着打雷前的那几秒。数到三，她决定先摇铃。",
        "有人每天来候信亭，带两双筷子。等到汤凉了，就把两双都收回去。",
        "放线架还在转。往回收一寸，远洋船上的人就轻轻扯两下。",
        "船离岸了，老船夫还在挥手。那两支桨，连影子都舍不得分开。",
        "晒种棚里的小纸包都写了日期。最小的那个，写着妹妹上学的第一天。",
        "贴近铜喇叭听听。散场这么久，里面还藏着两个孩子的笑声。",
        "亭子里的信都没封口。你放心，我只吹干纸上的水，不翻页。"
    };
    void SpawnNeighbors(){
        var body=Add(ReefAnimal.Harbor(isle,bud,light,green),Neighbors[isle]);
        SetBounds(body,isle);
        if(isle==1){
            if(!veil)veil=new Material(Resources.Load<Shader>("MoonVeil"));
            var mantle=Add(ReefAnimal.ClearAngel(),"海蝶薄翼");
            mantle.SetParent(body,true);
            SetBounds(mantle,1);
            mantle.GetComponent<MeshRenderer>().sharedMaterial=veil;
        }
        for(int i=0;i<residents.Length;i++){
            var actor=residents[i]=i==0?body:Object.Instantiate(body,root);
            dockViews[i]=actor.GetComponentsInChildren<MeshRenderer>();
        }
    }
    // Frame the trunk rather than the moving root of a tail.
    static Vector3 DockCentre(int island)=>island switch{
        0=>new Vector3(.03f,.176f,.264f),2=>-Z*.837f,3=>-Z*.268f,4=>-Z*.143f,6=>-Z*.247f,_=>Vector3.zero
    };
    static readonly float[] DriftRate={.21f,.096f,.684f,.671f,.37f,.269f,.169f};
    static readonly AnimalKind[] DockKind={AnimalKind.Crab,AnimalKind.SeaAngel,AnimalKind.Moray,
        AnimalKind.FlyingFish,AnimalKind.Puffer,AnimalKind.Octopus,AnimalKind.SeaDragon};
    static readonly float[] DockBeat={5.04f,5.385f,3.606f,5.54f,7.88f,2.86f,2.618f};
    void VisitNeighbors(float t,Vector3 local){
        for(int i=0;i<residents.Length;i++){
            int end=i/2;
            float side=i%2==0?-1:1;
            var deck=decks[end];
            var day=Habits?.Get(InkId.Of(InkId.Ocean,isle,256+i),DockKind[isle]);
            float swim=day?.travel??t;
            float phase=swim*DriftRate[isle]+i*2.43f;
            float near=1-S(4,13,(local-deck-Y*2).magnitude);
            float age=t-echo;
            float wave=answering==end?S(.15f,.86f,age)*(1-S(2.65f,4.19f,age)):0;
            float pitch=0;
            float scale=DockScale[isle]*(side<0?1:.84f);
            float cycle=swim*DockBeat[isle]+i*2.57f;
            float response=wave;
            float x=(end==0?4.06f:2.83f)+.45f*Sin(phase)-near*.56f;
            float y=1.97f+.5f*Cos(phase*1.38f)+.31f*side;
            float z=-DeckDepth(end)+.26f+.65f*Cos(phase);
            switch(isle){
                case 0: // Drum back with the claws.
                    y=scale*(.34f+.011f*Sin(2*cycle)+.124f*wave);
                    z=-DeckDepth(end)+1.28f;
                    break;
                case 1: y+=.347f*wave;break;
                case 2:
                    x=Mathf.Max(1.03f,x-wave*.81f);z-=.44f+wave*1.06f;
                    y+=side*wave*.61f*Sin(phase);break;
                case 3: z-=wave*2.12f;pitch=-32*wave;y+=wave*1.51f;break;
                case 4: response=Mathf.Max(.48f*near,wave);y+=.193f*wave;break;
                case 5: pitch=wave*57;y=Mathf.Max(.99f,y-wave*.62f);break;
                case 6: x+=wave*.84f;z-=.74f;y+=.41f;pitch=wave*17;break;
            }
            // Stay clear of the two forward bollards and the keepsake stand.
            if(end==1 && isle!=0)z=Mathf.Min(z,-DeckDepth(end)-.44f);
            var pose=deck+new Vector3(side*x,y,z);
            if(day!=null){
                var at=Origin+pose;
                pose=day.Drift(at,Origin+local,Mathf.Clamp(scale*1.9f,.054f,.45f))-Origin;
                if(isle==0)pose.y=at.y-Origin.y;
                if(end==1 && isle!=0)pose.z=Mathf.Min(pose.z,deck.z-DeckDepth(end)-.44f);
                if(isle!=0)pitch+=day.Nod*.51f;
                response=Mathf.Clamp(response+.39f*day.Excited-.68f*day.Tuck,-1,1);
            }
            Vector3 look=Vector3.Lerp(new Vector3(-side*.47f*Cos(phase),0,-1),
                (local+Y-pose).normalized,.76f*near);
            look.y=isle==0?0:Mathf.Clamp(look.y,-.23f,.23f);
            var actor=residents[i];
            var offset=DockCentre(isle);
            var facing=Quaternion.LookRotation(look.sqrMagnitude>.015f?look:-Z)*Quaternion.Euler(pitch,0,isle==0?0:5*Sin(phase)+(day?.Tilt??0));
            float elapsed=t-previousTime;
            actor.localRotation=elapsed<0 || elapsed>.32f?facing:
                Quaternion.RotateTowards(actor.localRotation,facing,elapsed*214);
            var shift=actor.rotation*offset*scale;
            actor.position=berths[i].Follow(t,Origin+pose+shift,Origin+local,partner,
                X*side,DockRadius[isle]*scale,Mathf.Min(.32f,(isle==0?.24f:.62f)*scale),isle==0)-shift;
            actor.localScale=Vector3.one*scale;
            if(day!=null && isle==0)day.deckHeight=Origin.y+deck.y;
            day?.Swim(Habits,actor,actor.position+shift,DockRadius[isle]*scale,Neighbors[isle]);
            stroke.SetVector(FinBeat,new Vector4(cycle,response,i*.027f,DockRadius[isle]*scale));
            foreach(var display in dockViews[i])display.SetPropertyBlock(stroke);
        }
    }
}
