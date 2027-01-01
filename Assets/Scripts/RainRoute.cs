using UnityEngine;
using static UnityEngine.Mathf;

// A stop has an actual world position and a contact volume. Journal pins,
// the travelling guide and interaction all sample the same moving position.
internal sealed class RainRoute {
    internal enum Action { Ring, Through, Reflect, Catch, Strike, Echo, Rise }
    static readonly int[,] sites={{0,8,2},{1,3,6},{1,4,7},{1,3,5},{1,4,6},{1,4,6},{1,4,6}};
    static readonly string[] titles={
        "解开雾杉三铃","借日光照亮信纸","把三盏渡灯接回岸","接住逆风的花","叩响三枚铸印","连起失落的星座","翻过两扇门的倒影",
        "沿洋流追回微光","照亮沉没书库","点燃沉船的航标","逐流接住浮花","唤醒深海铜柱","把星光还给鲸","打开沉苇廊的门印"
    };
    static readonly Action[,] tasks={
        {Action.Ring,Action.Through,Action.Strike},
        {Action.Reflect,Action.Reflect,Action.Reflect},
        {Action.Catch,Action.Through,Action.Catch},
        {Action.Rise,Action.Catch,Action.Rise},
        {Action.Strike,Action.Echo,Action.Strike},
        {Action.Through,Action.Catch,Action.Through},
        {Action.Reflect,Action.Rise,Action.Echo},
        {Action.Through,Action.Catch,Action.Ring},
        {Action.Reflect,Action.Catch,Action.Reflect},
        {Action.Ring,Action.Through,Action.Strike},
        {Action.Catch,Action.Rise,Action.Catch},
        {Action.Strike,Action.Echo,Action.Through},
        {Action.Catch,Action.Echo,Action.Ring},
        {Action.Rise,Action.Reflect,Action.Strike}
    };
    // Offset the first lamp from the cage so either hand can answer it.
    // Other marks sit over clearings, at three different flight heights.
    readonly Vector3[] marks=new Vector3[3],reflections=new Vector3[3];
    // A hoop faces the incoming traveller up to the last few metres. Lock
    // its normal there so the player's chest can genuinely cross the disk.
    internal struct Hoops {
        Vector3 last,normal;
        float sample;
        bool ready;
        internal Vector3 Face(Vector3 offset){
            if(normal.sqrMagnitude>.5f && offset.sqrMagnitude<36)return normal;
            offset.y=0;
            return offset.sqrMagnitude>.01f?offset.normalized:Vector3.forward;
        }
        internal bool Pass(Vector3 offset,float time,bool upward,bool climbing){
            bool continuous=ready && time>=sample && time-sample<.32f && (last-offset).sqrMagnitude<36;
            Vector3 before=last;
            last=offset;sample=time;ready=true;
            if(upward)normal=Vector3.up;
            else if(!continuous || normal.sqrMagnitude<.5f || before.sqrMagnitude>=36){
                var toward=continuous?before:offset;
                toward.y=0;
                normal=toward.sqrMagnitude>.01f?toward.normalized:Vector3.forward;
            }
            if(!continuous || upward && !climbing)return false;
            float a=Vector3.Dot(before,normal),b=Vector3.Dot(offset,normal);
            if(a*b>0 || Abs(a-b)<.0001f || upward && b>=a)return false;
            return Vector3.Lerp(before,offset,a/(a-b)).sqrMagnitude<=2.35f*2.35f;
        }
    }
    readonly Hoops[] hoops=new Hoops[3];
    internal Vector3 Facing(int k,Vector3 at,Vector3 player)=>hoops[k].Face(at-player);
    int bank=-1;
    internal int Island {get;private set;}=-1;
    internal bool Sea {get;private set;}
    internal static string Title(int i,bool underwater)=>titles[i+(underwater?7:0)];
    internal static Action TaskAt(int i,bool water,int k)=>tasks[i+(water?7:0),k];
    internal Action Task(int slot)=>tasks[bank,slot];
    internal Vector3 Centre(int slot)=>marks[slot];
    internal static bool Pulse(float t,int slot)=>Cos((t+slot*.29f)*3.8f)>-.22f;
    internal void Bind(int i,bool water,Meadow world,DeepSea deep){
        int b=i<0?-1:i+(water?7:0);
        if(bank==b)return;
        bank=b;Island=i;Sea=water;
        System.Array.Clear(hoops,0,hoops.Length);
        if(b<0)return;
        for(int j=0;j<3;j++){
            if(water){
                // Enter on the near shoulder of the ruin, cross into the
                // channel or through-cave, then light its opposite flank.
                float side=(i%2==0?1:-1);
                var q=j==0?deep.Ruin+new Vector3(-14*side,11,-10):
                    j==1?deep.Passage(i==0?.09f:.21f+.066f*i)+Vector3.up*1.72f:
                    deep.Ruin+new Vector3(15*side,9,2);
                marks[j]=Clear(q,j);
            }else{
                var q=world.wild.ShoreSite(i,sites[i,j]);
                Vector3 to=(world.wild.ShoreSite(i,ShoreVisit.Heart(i))-q);
                to.y=0;to=to.normalized;
                // Stay above the root bridge, clear of the cage and the pool.
                if(i==0 && j==0)q=world.chart.Home(0)+new Vector3(5.64f,0,2.04f);
                else q+=to*(5.5f+j*1.1f);
                float ground=world.pools.FlightFloor(q);
                if(ground> -90)q.y=ground;
                q.y+=i==0?(j==0?2.45f:j==1?4.3f:3.6f):j==1?10.8f:j==0?4.15f:6.27f;
                marks[j]=Clear(q,j);
            }
        }
    }
    // Reserve space for the moving target, not just its pedestal. Resolve
    // once per shore so the model, guide and input stay on the same ray.
    Vector3 Clear(Vector3 q,int slot){
        var task=Task(slot);
        const int mask=1<<IslandContact.Layer;
        Vector3 spare=q;
        bool found=false;
        for(int n=0;n<33;n++){
            var t=q+ForestMesh.Rad(n*2.4f)*(n*.18f)+Vector3.up*(Sea?n*.2f:0);
            if(Physics.CheckSphere(t,1.21f,mask,QueryTriggerInteraction.Ignore))continue;
            if(!found){spare=t;found=true;}
            if(task==Action.Reflect){
                for(int step=0;step<12;step++){
                    var at=t+ForestMesh.Rad(1.2f*Island+2.1f*slot+step*PI/6)*2.83f;
                    if(Physics.CheckCapsule(t,at,.95f,mask,QueryTriggerInteraction.Ignore))continue;
                    reflections[slot]=at;
                    return t;
                }
                continue;
            }
            if(task==Action.Catch && Physics.CheckSphere(t,3.4f,mask,QueryTriggerInteraction.Ignore))continue;
            if(task==Action.Rise && Physics.CheckCapsule(t-Vector3.up*1.65f,t+Vector3.up,
                .82f,mask,QueryTriggerInteraction.Ignore))continue;
            return t;
        }
        reflections[slot]=spare+ForestMesh.Rad(1.2f*Island+2.1f*slot)*2.83f;
        return spare;
    }
    internal Vector3 Spot(int k,float t){
        var q=marks[k];float a=t*(Sea?1.04f:1.32f)+k*2.1f;
        switch(Task(k)){
            case Action.Catch:return q+ForestMesh.Rad(a)*2.23f+Vector3.up*(Sin(a*1.4f)*1.26f);
            case Action.Reflect:return reflections[k];
            case Action.Through:case Action.Rise:return q;
            default:return q+Vector3.up*(.11f*Sin(a*1.71f));
        }
    }
    internal int Target(RainStory story,int first){
        if(!story.LocalGoal(Island))return -1;
        for(int n=0;n<3;n++){
            int k=(n+first+3)%3;
            if((story.Chord(Island,Sea)&(1<<k))==0)return k;
        }
        return -1;
    }
    // Guidance, the key prompt and actual activation share the same bounds.
    internal static float ReachSquared(Action action)=>action switch {
        Action.Reflect=>5.76f, Action.Echo=>16, Action.Strike=>10, _=>13
    };
    internal static string Goal(Action action,bool water)=>action switch {
        Action.Through=>water?"游过光环":"飞过风环",
        Action.Catch=>"追上光点",
        Action.Rise=>"从下方穿过光环",
        Action.Strike=>"击碎墨晶",
        Action.Reflect=>"靠近镜前的光斑",
        Action.Echo=>"跟着金光敲响",
        _=>water?"点亮石柱":"敲响风铃"
    };
    internal static string Help(Action action,bool glow,bool water=false)=>action switch {
        Action.Through=>"穿过光环中心",
        Action.Catch=>"碰到光点就能收集",
        Action.Rise=>"在环下按住空格上升",
        Action.Strike=>"对准墨晶按左键，或靠近按 E",
        Action.Reflect=>"靠近镜前的光斑，按 E 照亮镜子",
        Action.Echo=>glow?"现在按 E":"亮金光时按 E",
        _=>water?"靠近石柱，按 E 点亮":"靠近风铃，按 E 敲响"
    };
    internal bool Contact(int k,float t,Vector3 chest,Vector3 forward,bool press,bool shot,bool rise,bool shatter){
        var delta=Spot(k,t)-chest;
        float distance=delta.sqrMagnitude;
        switch(Task(k)){
            case Action.Through:return hoops[k].Pass(delta,t,false,false); // Centre is fixed while sampled.
            case Action.Catch:return distance<=1.63f*1.63f;
            case Action.Rise:return hoops[k].Pass(delta,t,true,rise);
            case Action.Reflect:return distance<=ReachSquared(Action.Reflect) && press;
            case Action.Echo:return distance<=ReachSquared(Action.Echo) && press && Pulse(t,k);
            case Action.Strike:
                return distance<=ReachSquared(Action.Strike) && press || shot && distance<=(shatter?361:81) &&
                    (distance<4 || Vector3.Dot(forward,delta.normalized)>.79f) &&
                    !Physics.Linecast(chest,Spot(k,t),1<<IslandContact.Layer,QueryTriggerInteraction.Ignore);
            default:return distance<=ReachSquared(Action.Ring) && press;
        }
    }
}

public sealed partial class IslandGame {
    readonly RainRoute route=new RainRoute();
    int chosenNote;
    void LocateNotes(){
        bool water=deep.Active;
        int i=water?deep.Isle:aloft?-1:current;
        if(!rain.LocalGoal(i) && !(water && rain.Free(i)))i=-1;
        if(i!=route.Island || water!=route.Sea)chosenNote=0;
        route.Bind(i,water,meadow,deep);
    }
    string WindQuest(int i,bool water){
        int slot=route.Island==i && route.Sea==water?route.Target(rain,chosenNote):-1;
        string hint=slot<0?"沿光路寻找共鸣点":RainRoute.Help(route.Task(slot),RainRoute.Pulse(windClock,slot),water);
        return hint+"    "+rain.Notes(i,water)+" / 3";
    }
    bool WindAim(int i,bool water,out Vector3 q,out string name){
        q=default;name=null;
        if(i<0 || route.Island!=i || route.Sea!=water)return false;
        int k=route.Target(rain,chosenNote);
        if(k<0)return false;
        q=route.Spot(k,windClock);name=RainRoute.Title(i,water)+" · "+(k+1);
        return true;
    }
    bool NotesSuspended=>route.Sea && deep.Charting || GuidedSide || WildWalk || FindingResident;
    bool ResonancePrompt(out string prompt)=>ResonancePrompt(out prompt,out _);
    bool ResonancePrompt(out string prompt,out bool interact){
        prompt=null;interact=false;
        if(ReefSide && (ReefAt-p).sqrMagnitude<16*16){
            prompt=ReefSplit?"靠近星核    ·    E 拾取":FlightRules.Shatter(rain)?"左键击碎墨晶暗礁":"净化白桦岛后可击碎墨晶暗礁";
            return true;
        }
        if(route.Island<0 || route.Sea!=deep.Active || transfer>=0 || visitShore.Active || NotesSuspended)return false;
        int near=-1;
        float best=49;
        for(int k=0;k<3;k++){
            if((rain.Chord(route.Island,route.Sea)&(1<<k))!=0)continue;
            float d=(route.Spot(k,windClock)-p-Vector3.up).sqrMagnitude;
            if(d<=best){near=k;best=d;}
        }
        if(near<0)return false;
        var action=route.Task(near);
        bool close=best<=RainRoute.ReachSquared(action);
        switch(action){
            case RainRoute.Action.Strike:
                if(close)prompt="E   击碎墨晶";
                else if(route.Contact(near,windClock,p+Vector3.up,view.transform.forward,false,true,false,FlightRules.Shatter(rain)))
                    prompt="左键   击碎墨晶";
                else prompt="对准墨晶";
                break;
            case RainRoute.Action.Reflect:if(close)prompt="E   照亮镜子";break;
            case RainRoute.Action.Echo:
                if(close)prompt=RainRoute.Pulse(windClock,near)?"E   现在敲响":"等金光亮起";
                break;
            case RainRoute.Action.Ring:if(close)prompt=deep.Active?"E   点亮石柱":"E   敲响风铃";break;
            case RainRoute.Action.Rise:prompt="按住空格   从环下穿过";break;
        }
        interact=close && (action==RainRoute.Action.Ring || action==RainRoute.Action.Reflect ||
            action==RainRoute.Action.Strike || action==RainRoute.Action.Echo);
        return prompt!=null;
    }
    bool WindInput(bool press){
        LocateNotes();
        int i=route.Island;
        if(!duel.Active && !ritual.Talking && !study.Showing && !passage.Returning && passage.Cover<.01f){
            if(SealReady && (press || primaryFire && AimingAt(deep.Encounter,14,.53f,true)))return EchoBell();
            if(TideCache(press))return true;
        }
        if(!rain.LocalGoal(i) || passage.Cover>.01f || passage.Returning || visitShore.Active || ride.Active ||
           trial!=null || sailing || study.Showing || transfer>=0 || ritual.Talking || ritual.Raising || duel.Active)return false;
        if(NotesSuspended)return false;
        for(int k=0;k<3;k++){
            if((rain.Chord(i,route.Sea)&(1<<k))!=0)continue;
            var at=route.Spot(k,windClock);
            if(!route.Contact(k,windClock,p+Vector3.up,view.transform.forward,press,primaryFire,
                    RiseKey || up>.35f,FlightRules.Shatter(rain)))continue;
            if(!rain.Light(i,k,route.Sea))continue;
            chosenNote=(k+1)%3;
            int n=rain.Notes(i,route.Sea);
            GlowBreak(at,k,route.Task(k));
            if(!route.Sea)PickLight(i);
            // The active guide already lights one jewel per note.
            if(n==3)Say(route.Sea?"墨链露出来了":rain.CanDive(i)?"深潭已开启":
                !rain.StageReady(i)?"风车转起来了":RainGuard.Name(i)+"出现了");
            else if(!compass)Say(RainRoute.Title(i,route.Sea)+"  "+n+" / 3");
            return press;
        }
        return false;
    }
    void GlowBreak(Vector3 at,int note,RainRoute.Action action=RainRoute.Action.Ring){
        Ring();self.Cue(SpiritGestures.Gesture.CatchLight);
        var voice=action switch {
            RainRoute.Action.Echo=>IslandSound.Fx.Drum,
            RainRoute.Action.Reflect=>IslandSound.Fx.String,
            RainRoute.Action.Strike=>IslandSound.Fx.ShellRupture,
            RainRoute.Action.Rise=>IslandSound.Fx.Wings,
            RainRoute.Action.Catch when route.Island==3=>IslandSound.Fx.Leaves,
            RainRoute.Action.Catch when route.Island==2=>IslandSound.Fx.Oar,
            RainRoute.Action.Catch=>IslandSound.Fx.Drops,
            RainRoute.Action.Through=>route.Sea?IslandSound.Fx.Bubbles:IslandSound.Fx.Swoop,
            _=>IslandSound.Fx.Chimes
        };
        if(voice!=IslandSound.Fx.Chimes)sound.Play(voice,at,.37f,31,.08f,1,true);
        sound.Play(IslandSound.Fx.Chimes,at,action==RainRoute.Action.Ring?.36f:.21f,31,0,.86f+.135f*note,true);
        signs.echoes.Start(InkEchoes.Kind.Clear,at,at-p,1+note,1,1.32f);
    }
}
