using UnityEngine;
using static ForestMesh;

// One species per sea. Two pairs use the same three meshes. They live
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
    readonly Transform[] residents=new Transform[4],portFin=new Transform[4],starboardFin=new Transform[4];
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
        var body=new ForestMesh(405+isle,ForestMesh.Detail.Close);
        var fin=new ForestMesh(911+isle,ForestMesh.Detail.Close);
        var jade=C(0x239f85);var ink=C(0x101533);
        var paint=new[]{0xed784c,0xffbc54,0xfa4840,0xff8fb7,0xffb92b,0xb198ff,0x75da68};
        Color skin=C(paint[isle]);
        var glow=Color.Lerp(bone,light,.55f);
        // Anatomical axes: head points along +Z. One articulated appendage
        // is mirrored across the body, with its pivot at the shoulder.
        Vector3 joint;
        void Eyes(float width,float height,float front,float r){
            for(int s=-1;s<=1;s+=2){
                var p=new Vector3(s*width,height,front);
                body.Iris(p,Vector3.one*r,ink,Color.Lerp(jade,rim,.16f*isle),Color.white,Cornea,4);
            }
        }
        void Wing(float span,float sweep,float size){
            Vector3 Edge(float t,float s){
                float w=size*Mathf.Sqrt(Mathf.Max(0,Sin(t*Mathf.PI)));
                return X*(span*t)+Y*(.22f*Sin(t*3.14f)+.081f*s)+Z*(s*w-sweep*t);
            }
            for(int k=0;k<24;k++){
                float a=k/24f,b=(k+1)/24f;
                for(int s=-1;s<=1;s+=2){
                    fin.Quad(Edge(a,0),Edge(a,s),Edge(b,s),Edge(b,0),Color.Lerp(skin,glow,b*b),18);
                    fin.Tube(Edge(a,s),Edge(b,s),.023f,.016f,glow,5,4,false);
                    if(k%4==1){
                        var start=Edge(a,0);
                        var finish=Edge(b,s);
                        fin.Vane(start,finish-start,X*(span*.048f),Y*.016f,bone,skin,18);
                        fin.Tube(start,finish,.011f,.003f,bone,4,5,false);
                    }
                }
            }
        }
        switch(isle){
            case 0:
                joint=new Vector3(.29f,.02f,.28f);
                body.Oval(Z*.19f,new Vector3(.45f,.29f,.43f),skin,16,13,8);
                body.Oval(Y*.31f-Z*.24f,new Vector3(.52f,.61f,.62f),C(0x539ac2),16,15,10);
                for(int s=-1;s<=1;s+=2){
                    Vector3 Spiral(float a){
                        float r=.049f+.037f*a;
                        return new Vector3(s*(.529f-.014f*a),.31f+r*Sin(a),-.24f+r*Cos(a));
                    }
                    for(int j=0;j<27;j++)body.Tube(Spiral(j*.42f),Spiral((j+1)*.42f),.037f,.038f,glow,5,4,false);
                    var eye=new Vector3(s*.2f,.38f,.54f);
                    body.Tube(eye-Y*.29f,eye,.058f,.041f,skin,6,16,false);
                    for(int k=0;k<3;k++){
                        var knee=new Vector3(s*.61f,0,.12f-k*.23f);
                        body.StemArc(Z*.1f,knee*1.42f+Y*.19f,knee-Y*.31f,.064f,.018f,skin,5,16);
                    }
                }
                Eyes(.2f,.39f,.54f,.093f);
                var claw=X*.34f+Z*.35f;
                fin.Tube(Vector3.zero,claw,.067f,.1f,skin,6,16,false);
                fin.Oval(claw,new Vector3(.19f,.17f,.16f),skin,16);
                for(int s=-1;s<=1;s+=2)fin.Tube(claw+Y*s*.11f,claw+Y*s*.047f+Z*.29f,.087f,.012f,bone,6,16,false);
                fin.Oval(claw-Y*.19f,Vector3.one*.091f,rim,17);
                break;
            case 1:
                joint=X*.11f;
                body.Oval(Vector3.zero,new Vector3(.19f,.23f,.61f),skin,18,12,8);
                Eyes(.113f,.09f,.47f,.064f);
                for(int s=-1;s<=1;s+=2){
                    var tip=X*s*.35f+Y*.43f+Z*.72f;
                    body.StemArc(Z*.43f,tip-Y*.3f,tip,.031f,.014f,skin,5,16);
                    body.Oval(tip,Vector3.one*.054f,glow,4);
                }
                Wing(.97f,-.08f,.51f);
                fin.Oval(X*.59f+Y*.24f,new Vector3(.118f,.032f,.123f),C(0xad4831),16);
                break;
            case 2:
            case 6:
                bool dragon=isle==6;
                joint=X*.13f;
                body.Oval(Z*.27f,new Vector3(.21f,.25f,.41f),skin,16);
                Eyes(.161f,.088f,.46f,.066f);
                Vector3 Spine(float t)=>dragon?
                    new Vector3(.16f*Sin(t*8),-.8f*t+.42f*Sin(7*t),-t*1.61f-.33f*Sin(6*t)):
                    new Vector3(.28f*Sin(t*7),.19f*Sin(t*9),-2.7f*t);
                for(int j=0;j<22;j++){
                    float t=j/22f;
                    var a=Spine(t);var b=Spine((j+1)/22f);
                    float r=.17f*(1-t)+.033f;
                    body.Tube(a,b,r,r-.006f,j%5==2?bone:skin,8,6,false);
                    body.Tube(a+Y*r,b+Y*r,.034f,.028f,glow,5,4,false);
                    if(dragon && j%3==1)Fold(body,a,new Vector3(j%2==0?.28f:-.28f,.51f,-.31f),Z*.17f,.143f,jade,skin);
                }
                if(dragon)body.Tube(Z*.57f,Z*.93f,.093f,.064f,skin,8,16,false);
                else Cable(body,Z*.61f,Z*1.18f-Y*.32f,X*.092f,.028f,skin,4,8);
                Wing(.33f,.4f,.18f);break;
            case 3:
                joint=X*.12f;
                body.ReefFish(new Vector3(.186f,.238f,.74f),skin,bone,13,10);
                Eyes(.137f,.054f,.49f,.057f);
                for(int s=-1;s<=1;s+=2)
                    Fold(body,-Z*.57f,Y*s*.56f-Z*.87f,X*.16f,.18f,skin,glow);
                Wing(1.15f,.65f,.28f);break;
            case 4:
                joint=X*.44f;
                body.Oval(Vector3.zero,new Vector3(.51f,.52f,.57f),skin,16,16,12);
                body.Oval(-Y*.14f+Z*.07f,new Vector3(.458f,.414f,.5f),bone,18,13,8);
                Eyes(.25f,.109f,.454f,.087f);
                for(int k=0;k<13;k++){
                    var p=Rad(k*2.4f)*.48f+Y*(.21f*Sin(k*1.34f));
                    body.Oval(p,Vector3.one*.065f,light,17,6,4);
                }
                for(int s=-1;s<=1;s+=2){
                    Fold(body,Y*.45f,X*s*.33f+Y*.46f,Z*.14f,.18f,green,jade);
                    body.Facet(-Z*.49f,Y*s*.3f-Z*.86f,-Z*.95f,skin,16);
                }
                Wing(.32f,.16f,.21f);break;
            default:
                joint=X*.33f+Y*.42f;
                body.Oval(Y*.23f,new Vector3(.53f,.62f,.52f),skin,16,16,12);
                Eyes(.23f,.147f,.45f,.099f);
                for(int k=0;k<8;k++){
                    var d=Rad(k*Tau/8);
                    body.StemArc(d*.25f,d*.95f-Y*.81f,d*.61f-Y*.67f,.137f,.04f,skin,7,11);
                    body.Oval(d*.61f-Y*.67f,Vector3.one*.051f,glow,4,6,4);
                }
                body.SeaRing(Y*.51f,X,Z,.502f,.028f,glow,4,18,4);
                Wing(.49f,.14f,.32f);break;
        }
        for(int i=0;i<residents.Length;i++){
            var actor=residents[i]=i==0?Add(body,Neighbors[isle]):Object.Instantiate(residents[0],root);
            if(i==0){
                portFin[i]=Add(fin,"左鳍");
                portFin[i].SetParent(actor,false);
                portFin[i].localPosition=joint;
                starboardFin[i]=Object.Instantiate(portFin[i],actor);
                starboardFin[i].name="右鳍";
                starboardFin[i].localPosition=joint-X*(2*joint.x);
                starboardFin[i].localScale=new Vector3(-1,1,1);
            }else{
                portFin[i]=actor.GetChild(0);
                starboardFin[i]=actor.GetChild(1);
            }
        }
    }
    void VisitNeighbors(float t,Vector3 local){
        for(int i=0;i<residents.Length;i++){
            int end=i/2;
            float side=i%2==0?-1:1;
            var deck=decks[end];
            float phase=t*(isle==6?.39f:.74f)+i*2.43f;
            float near=1-S(4,13,(local-deck-Y*2).magnitude);
            float age=t-echo;
            float wave=answering==end?S(.15f,.86f,age)*(1-S(2.65f,4.19f,age)):0;
            float pitch=0;
            float scale=side<0?.82f:.63f;
            float stroke=Sin(phase*5+t*2);
            float flap=23*stroke;
            float x=(end==0?4.06f:2.83f)+.45f*Sin(phase)-near*.56f;
            float y=1.97f+.5f*Cos(phase*1.38f)+.31f*side;
            float z=-DeckDepth(end)+.26f+.65f*Cos(phase);
            switch(isle){
                case 0: // Drum back with the claws.
                    y=.34f+.036f*stroke+.31f*wave*Mathf.Abs(stroke);
                    z=-DeckDepth(end)+1.28f;
                    flap=12+stroke*(7+wave*37);break;
                case 1: y+=1.57f*wave;flap=48*stroke;break;
                case 2:
                    x=Mathf.Max(1.03f,x-wave*.81f);z-=.44f+wave*1.06f;
                    y+=side*wave*.61f*Sin(phase);break;
                case 3: z-=wave*2.12f;pitch=-32*wave;y+=wave*1.51f;break;
                case 4: scale*=1+.23f*near+.58f*wave;flap=39*stroke;break;
                case 5: pitch=wave*57;y=Mathf.Max(.99f,y-wave*.62f);flap=32*stroke;break;
                case 6: x+=wave*.84f;z-=.74f;y+=.41f;pitch=-26+wave*25;flap=36*stroke;break;
            }
            // Stay clear of the two forward bollards and the keepsake stand.
            if(end==1 && isle!=0)z=Mathf.Min(z,-DeckDepth(end)-.44f);
            var pose=deck+new Vector3(side*x,y,z);
            Vector3 look=Vector3.Lerp(new Vector3(-side*.47f*Cos(phase),0,-1),
                (local+Y-pose).normalized,.76f*near);
            look.y=Mathf.Clamp(look.y,-.23f,.23f);
            var actor=residents[i];
            var offset=Y*(isle==0?.3f:0)-Z*(isle==2?.76f:isle==3?.36f:0);
            var facing=Quaternion.LookRotation(look.sqrMagnitude>.015f?look:-Z)*Quaternion.Euler(pitch,0,5*Sin(phase));
            float elapsed=t-previousTime;
            actor.localRotation=elapsed<0 || elapsed>.32f?facing:
                Quaternion.RotateTowards(actor.localRotation,facing,elapsed*214);
            var shift=actor.rotation*offset*scale;
            actor.position=berths[i].Follow(t,Origin+pose+shift,Origin+local,partner,
                X*side,DockRadius[isle]*scale,isle==0?.198f:.32f,isle==0)-shift;
            actor.localScale=Vector3.one*scale;
            portFin[i].localRotation=Quaternion.Euler(0,0,flap);
            starboardFin[i].localRotation=Quaternion.Euler(0,0,-flap);
        }
    }
}
