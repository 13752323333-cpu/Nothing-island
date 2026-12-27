using UnityEngine;
using static UnityEngine.Mathf;

// Simulation only. Physical controls, the little stage, replays and the
// editor checks all speak the same set of discrete actions.
internal sealed partial class BreezeTrial {
    internal enum Move { None, Left, Right, Up, Down, Use, Undo, Middle, Hint }
    internal enum Cue { None, Turn, Miss, Spark, Throw, Call, Answer, Finish }
    const float HelpTime=2.3f;
    static readonly int[] sites={1,2,3,0,3,4,2};
    static readonly string[] names={"穿林逐风","折光送信","渡口借火","风里拾花","林间回响","连星引鲸","门的两边"};
    static readonly string[] replies={
        "它跑到最后一道风里，才发现，自己已经能跑这么远了。",
        "字已经模糊了，信纸上那只手还看得清。有人接住它了。",
        "最后一盏灯上了船。大家终于可以回家吃饭了。",
        "她把花瓣缝在披风上。跑起来的时候，又是一场花雨。",
        "风铃应了一声。你听，明天见。",
        "原来鲸也会迷路。现在，轮到我们领它回家。",
        "门闩响了两下。只要知道彼此都在，隔着门也能走到一起。"
    };
    public static int Site(int island)=>island>=0 && island<sites.Length?sites[island]:-1;
    public static string Name(int island)=>names[island];
    static readonly string[] instruments={"垂铃风车","四镜信架","掌中渡船","小兔的花篓","三音架","鲸星仪","双扇棋匣"};
    internal static string Instrument(int island)=>instruments[island];
    internal static string Subject(int island,int site)=>
        island>=0 && site>=0 && site==Site(island)?Instrument(island):ShoreVoice.Name(site);
    public static string Target(int island,int site)=>site==Site(island)?names[island]:ShoreVoice.Name(site);
    public readonly int Island;
    public readonly bool Replay;
    public bool ForestRun=>Island==0;
    public string Title=>names[Island];
    public string Reply=>replies[Island];
    public static string ReplyFor(int island)=>replies[island];
    public float Age {get;private set;}
    public float Help {get;private set;}
    public bool Assisted {get;private set;}
    public bool Done {get;private set;}
    public float FinishAge {get;private set;}
    public Cue Sound {get;private set;}
    public Cue LastCue {get;private set;}
    public float Pulse {get;private set;}
    public float Miss {get;private set;}
    public int Score {get;private set;}
    public int Goal=>Island==0 || Island==1?4:Island==2?3:Island==3?5:Island==5?Edges.Length:2;
    public int Focus {get;private set;}
    public float X {get;private set;}
    public int Streak {get;private set;}
    bool canHelp;

    // First shore. Gates use existing cleared route anchors, above the ground.
    public readonly Vector3[] Gates=new Vector3[4];
    public int Gate=>Min(3,Score);
    public BreezeTrial(int island,bool replay=false,Vector3[] anchors=null){
        Island=island;Replay=replay;
        if(ForestRun && anchors!=null){
            // Stay within the cleared corridor between the flower and lamp.
            // A slight slalom also leaves a walking line through all four.
            var a=anchors[1];var b=anchors[2];
            var side=Vector3.Cross(Vector3.up,b-a).normalized;
            for(int i=0;i<Gates.Length;i++)
                Gates[i]=Vector3.Lerp(a,b,.231f+i*.22f)+side*(i%2==0?1.28f:-1.28f);
        }
        if(island==1)Trace();
        if(island==2)X=-.67f;
        if(island==4)Sing();
        if(island==5)Choose(1);
        if(island==6)Focus=-1;
    }
    public void FitToGround(Meadow world){
        if(!ForestRun)return;
        for(int i=0;i<Gates.Length;i++){
            var q=Gates[i];
            q.y=world.chart.islands[0].Floor(q);
            float ground=IslandContact.Surface(q,2.35f);
            var pool=world.pools.At(q);
            if(pool!=null)ground=Max(ground,pool.level);
            Gates[i].y=Max(q.y,ground)+(i%2==0?1.68f:1.84f);
        }
    }
    void Chime(Cue cue){LastCue=Sound=cue;Pulse=1;}
    void Bump(){Miss=1;Chime(Cue.Miss);}
    void Finish(){
        Done=true;FinishAge=0;Chime(Cue.Finish);
    }
    void Earn(){
        if(++Score==Goal)Finish();
        else Chime(Cue.Spark);
    }
    public void Tick(float dt,Move move,float steer=0,bool aid=false,Vector3 feet=default,int pick=-1){
        Sound=Cue.None;
        if(dt<=0)return;
        Pulse=Max(0,Pulse-dt*2.6f);Miss=Max(0,Miss-dt*1.37f);
        if(Done){FinishAge+=dt;return;}
        if(!aid)canHelp=true;
        Help=MoveTowards(Help,canHelp && aid?1:0,dt*(aid?1/HelpTime:2));
        if(Help>=1){Assisted=true;Finish();return;}
        if(aid && canHelp)return;
        // Holding for help also holds the action. Releasing early cannot
        // move a target out from underneath a fire already in the air.
        Age+=dt;
        if(CanAsk){
            if(move==Move.Hint){Suggest();Chime(Cue.Turn);return;}
            if(pick>=0 || move==Move.Use || move==Move.Undo || Island==6 && move!=Move.None)hintTime=0;
            else hintTime=Max(0,hintTime-dt);
        }
        switch(Island){
            case 0:
                if((Gates[Gate]-feet-Vector3.up).sqrMagnitude<=2.72f*2.72f)Earn();
                break;
            case 1:Mirror(move,pick);break;
            case 2:Launch(dt,move,steer);break;
            case 3:Harvest(dt,move,steer);break;
            case 4:Listen(dt,move,pick);break;
            case 5:Chart(move,pick);break;
            case 6:Together(move);break;
        }
    }

    // Opposite brass mirrors share a drive chain. The jade pair turn alone.
    public static bool Coupled(int i)=>i==0 || i==2;
    public static Vector2 MirrorAt(int i)=>new Vector2(i<2?-1.83f:1.61f,i==0 || i==3?-.84f:1.09f);
    public static Vector2 StartLight=>new Vector2(-3.43f,-.84f);
    public static Vector2 Letter=>new Vector2(3.28f,-.84f);
    public Vector2 EndLight {get;private set;}
    const int Morning=12;
    int slashes=Morning;
    internal static bool InitialSlash(int i)=>(Morning&(1<<i))!=0;
    public bool Slash(int i)=>(slashes&(1<<i))!=0;
    void Trace(){
        Score=0;
        for(int i=0;i<4;i++){
            Vector2 q=MirrorAt(i);
            var next=i==3?Letter:MirrorAt(i+1);
            var incoming=q-(i==0?StartLight:MirrorAt(i-1));
            var reflection=new Vector2(incoming.y,incoming.x)*(Slash(i)?1:-1);
            if(Vector2.Dot(reflection,next-q)<0){
                // The unlit leg ends just inside the edge of the stage.
                var d=reflection.normalized;
                float length=Abs(d.x)>.5f?3.63f-q.x*d.x:1.64f-q.y*d.y;
                EndLight=q+d*(i==3?q.x-MirrorAt(0).x:length);
                return;
            }
            Score++;
        }
        EndLight=Letter;Finish();
    }
    void Mirror(Move move,int pick){
        if(pick>=0 && pick<4){Focus=pick;move=Move.Use;}
        if(move==Move.Use){
            slashes^=Coupled(Focus)?5:1<<Focus;
            Chime(Cue.Turn);Trace();
        }else if(move==Move.Left || move==Move.Right){
            Focus=(Focus+(move==Move.Right?1:3))%4;Chime(Cue.Turn);
        }
    }

    // Pitch the fire to the deck. The aiming line predicts the moving
    // boat's position at arrival rather than testing the old position.
    public const float FlightTime=.64f;
    public float ThrowAge {get;private set;}=-1;
    public float Boat(float t)=>.63f+2.31f*Sin(.84f*t+.28f);
    // The boat keeps moving during a throw. Count only the remaining
    // flight when lighting the landing mark, with the same rule as impact.
    public bool Aligned=>Abs(X-Boat(Age+FlightTime-Max(0,ThrowAge)))<.79f;
    public Vector2 Ember(float t)=>Vector2.Lerp(new Vector2(-3.21f,-.68f),new Vector2(X,-.62f),t)+Vector2.up*(6.9f*t*(1-t));
    void Launch(float dt,Move move,float steer){
        if(ThrowAge<0){
            X=Clamp(X+steer*dt*3.61f,-2,3.12f);
            if(move==Move.Use){ThrowAge=0;Chime(Cue.Throw);}
        }else{
            ThrowAge+=dt;
            if(ThrowAge<FlightTime)return;
            if(Aligned)Earn();
            else Bump();
            ThrowAge=-1;
        }
    }

    public const int Petals=7;
    readonly int[] caught={-1,-1,-1,-1,-1,-1,-1};
    internal const float GustTime=1.61f,GustEnd=1.21f;
    public float Gust {get;private set;}
    float hop;
    public float Jump=>hop*(1-hop)*3.35f;
    public bool Ink(int i)=>i==2 || i==6;
    public bool Falling(int i,out Vector2 at,out int wave){
        float phase=Age*.278f+i*.147f;
        wave=FloorToInt(phase);
        float v=phase-wave;
        float phaseX=(i+1)*2.36f+wave*1.88f;
        at=new Vector2(2.82f*Sin(phaseX)+.33f*Sin(7*v+phaseX),1.71f-v*3.37f);
        return wave!=caught[i];
    }
    void Harvest(float dt,Move move,float steer){
        Gust=Max(0,Gust-dt);
        if(move==Move.Use && Gust<=0){Gust=GustTime;Chime(Cue.Throw);}
        if(move==Move.Undo && hop<=0){hop=1;Chime(Cue.Throw);}
        hop=Max(0,hop-dt*1.39f);
        X=Clamp(X+steer*dt*(Miss>0?2.61f:4.78f),-3.12f,3.12f);
        for(int i=0;i<Petals;i++){
            if(!Falling(i,out var at,out int wave))continue;
            bool wind=Gust>GustEnd;
            float reach=wind?1.61f:.64f;
            if(Abs(at.x-X)>reach || at.y< -1.37f+Jump || at.y>(wind?.34f:-.72f)+Jump)continue;
            caught[i]=wave;
            if(Ink(i)){
                if(!wind){Streak=0;Bump();}
            }else{
                Streak++;Earn();
                if(Done)break;
            }
        }
    }

    // A room for listening. Rhythm is a guide only. The answer can be as
    // slow as the player wants, with light and shapes for silent play.
    static readonly int[][] Calls={new[]{0,2,1},new[]{1,0,2,1}};
    public int Length=>Calls[Min(Score,1)].Length;
    public int Beat {get;private set;}
    public bool Hearing {get;private set;}
    public int Lit {get;private set;}=-1;
    float nextCall;
    void Sing(bool afterReply=false){
        Beat=0;Hearing=true;nextCall=afterReply?.93f:.57f;
        if(!afterReply)Lit=-1;
    }
    void Listen(float dt,Move move,int pick){
        if(move==Move.Undo){Sing();return;}
        var notes=Calls[Score];
        if(Hearing){
            nextCall-=dt;
            if(nextCall>0)return;
            if(Beat<Length){
                Lit=notes[Beat++];nextCall=.745f;Chime(Cue.Call);
            }else{Beat=0;Lit=-1;Hearing=false;}
            return;
        }
        int press=pick>=0 && pick<3?pick:move==Move.Left?0:move==Move.Middle?1:move==Move.Right?2:-1;
        if(press<0)return;
        Lit=press;
        if(notes[Beat]!=press){Bump();Sing();return;}
        Beat++;
        // The last bell belongs to the player, even on the frame that
        // starts the next pattern or finishes the game.
        if(Beat==Length){Earn();if(!Done)Sing(true);}
        Chime(Cue.Answer);
    }

    // A single unbroken line makes the whale. Only an edge, never a
    // shared junction, becomes unavailable after it has been travelled.
    public static readonly Vector2[] Stars={
        new Vector2(-3.25f,-.71f),new Vector2(-2,.14f),new Vector2(-.61f,1.1f),
        new Vector2(1.53f,1.07f),new Vector2(3.18f,.09f),new Vector2(1.49f,-.93f),
        new Vector2(-.66f,-.79f),new Vector2(-3.17f,1.06f)
    };
    public static readonly Vector2Int[] Edges={
        new Vector2Int(1,2),new Vector2Int(2,3),new Vector2Int(3,4),new Vector2Int(4,5),
        new Vector2Int(5,6),new Vector2Int(6,1),new Vector2Int(1,0),new Vector2Int(0,7),
        new Vector2Int(7,1),new Vector2Int(2,5)
    };
    int used;
    readonly int[] line=new int[10];
    public int Star {get;private set;}=2;
    public bool Used(int e)=>(used&(1<<e))!=0;
    static int Other(int e,int node)=>Edges[e].x==node?Edges[e].y:Edges[e].y==node?Edges[e].x:-1;
    int Link(int node){
        if(node<0)return -1;
        for(int e=0;e<Edges.Length;e++)if(!Used(e) && Other(e,Star)==node)return e;
        return -1;
    }
    public bool Reach(int node)=>Link(node)>=0;
    void Choose(int increment){
        int n=Focus<0?Star:Focus;
        Focus=-1;
        for(int k=0;k<Stars.Length;k++){
            n=(n+increment+Stars.Length)%Stars.Length;
            if(Reach(n)){Focus=n;break;}
        }
    }
    void Chart(Move move,int pick){
        if(move==Move.Undo && Score>0){
            int e=line[--Score];used&=~(1<<e);Focus=Star;Star=Other(e,Star);
            Chime(Cue.Turn);return;
        }
        if(move==Move.Left || move==Move.Right){Choose(move==Move.Left?-1:1);return;}
        if(move!=Move.Use && pick<0)return;
        int next=pick>=0?pick:Focus;
        int link=Link(next);
        if(link<0){Bump();return;}
        line[Score]=link;used|=1<<link;Star=next;Focus=-1;Choose(1);Earn();
    }

    // Each silhouette obeys the same step, mirrored horizontally.
    // A wall can keep one waiting while the other catches up.
    const int LeftWalls=(1<<4)|(1<<6)|(1<<9)|(1<<14);
    const int RightWalls=(1<<2)|(1<<8)|(1<<10)|(1<<11);
    public int Left {get;private set;}
    public int Right {get;private set;}=3;
    public int Moves=>steps.Count;
    bool AtDoor(bool right)=>right?Right==12:Left==15;
    // The two end points are independent. Hearing and answering count
    // actual notes in this phrase, not the number of phrases completed.
    internal int Marks=>Island==4?Length:Goal;
    internal bool Marked(int i)=>Done || (Island==6?AtDoor(i>0):i<(Island==4?Beat:Score));
    readonly System.Collections.Generic.Stack<Vector2Int> steps=new System.Collections.Generic.Stack<Vector2Int>();
    public static bool Wall(int cell,bool right)=>(((right?RightWalls:LeftWalls)>>cell)&1)!=0;
    static int Walk(int cell,int x,int y,bool right){
        x=(cell%4)+(right?-x:x);y=cell/4+y;
        int result=x+4*y;
        return x<0 || x>=4 || y<0 || y>=4 || Wall(result,right)?cell:result;
    }
    void Together(Move move){
        if(move==Move.Undo && steps.Count>0){
            var old=steps.Pop();Left=old.x;Right=old.y;
        }else{
            int dx=move==Move.Left?-1:move==Move.Right?1:0;
            int dy=move==Move.Up?1:move==Move.Down?-1:0;
            if(dx==0 && dy==0)return;
            int a=Walk(Left,dx,dy,false),b=Walk(Right,dx,dy,true);
            if(a==Left && b==Right){Bump();return;}
            steps.Push(new Vector2Int(Left,Right));
            Left=a;Right=b;
        }
        Score=(AtDoor(false)?1:0)+(AtDoor(true)?1:0);
        Chime(Cue.Turn);
        if(Score==2)Finish();
    }
}
