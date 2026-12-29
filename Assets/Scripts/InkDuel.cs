using UnityEngine;
using static UnityEngine.Mathf;

// All positions and clocks are local to the encounter. Calls from another
// player, a changed cloud clock or elapsed time in a menu cannot hit anything.
internal sealed partial class InkDuel {
    public const int Bell=7;
    public enum End { Playing, Cleared, Soothed, Retreat }
    public sealed class Shade {
        public Vector3 Position,Lock;
        public float Next,Flash;
        public int Hearts,MaxHearts;
        public bool Charging;
        public float Warning=>Charging?Clamp01(1-Next/1.12f):0;
    }
    public struct Spark {
        public Vector3 At,Velocity;
        public float Life;
        public int Owner;
        public bool Friendly,Lotus,Returned;
        public bool Swing,Heavy,Relay,Wet;
        public int Power,Sign;
    }
    public readonly Shade[] Foes={new Shade(),new Shade(),new Shade()};
    public readonly Spark[] Sparks=new Spark[25];
    public int Chapter {get;private set;}=-1;
    public int Count {get;private set;}
    public int Hearts {get;private set;}
    public int Target {get;private set;}=-1;
    public Vector3 Origin {get;private set;}
    public float Age {get;private set;}
    public float Guard {get;private set;}
    public float Rest {get;private set;}
    public float Grace {get;private set;}
    public float Peace {get;private set;}
    public float Fired {get;private set;}
    public float Hurt {get;private set;}
    public float Retry {get;private set;}
    public bool Parried {get;private set;}
    public bool Shot {get;private set;}
    public bool Hit {get;private set;}
    public bool Active=>Chapter>=0;
    public bool Sky=>Chapter==Bell;
    public bool Protected=>(Sky || Wild && Mood==InkMood.Blame) && (Foes[1].Hearts>0 || Foes[2].Hearts>0);
    public string Title=>Wild?InkMood.Names[Mood]+"之墨":Chapter==0?"惊惧之墨":Sky?"缚钟者":Chapter==2?"灯下的影子":"吞歌的鸦群";
    public string Warning=>Wild?InkMood.Whisper[Mood]:Chapter==0?
        "雷声早就停了。留在它耳边的，是一小缕墨。":Sky?"那是我系的结。先让两侧的墨翼松开，我会和你一起。":
        Chapter==2?"灯一亮，影子就从灯罩里钻出来了。看它眼里的红光，亮起来就躲开。":
        "小雀的声音被它们吞下去了。红光快碰到你时，按 F 把声音送回去。";
    Vector3 right,forward,previous;
    internal const float GuardTime=.68f,StrongGuard=.33f,HitRadius=.89f,FanAngle=22;
    public void Stop(){
        Chapter=-1;Target=-1;Mood=-1;ResetRhythm();echoes=null;blessings=default;LitStrike=false;
        Reaction=Combo.None;ReactionTime=0;Reacted=consecutive=0;spentFrost=false;
        System.Array.Clear(Sparks,0,Sparks.Length);
    }
    public void Begin(int chapter,Vector3 origin,Vector3 player,Vector3 look,InkArts arts=default,int mood=0,int rounds=0){
        Stop();Chapter=chapter;Origin=origin;
        Age=Guard=Rest=Grace=Peace=Fired=Hurt=Retry=0;
        Shot=Hit=Parried=false;
        Arts=arts;Petals=arts.StartPetals;strokes=UsedSign=0;Blossomed=false;Frost=Lull=Bloom=0;
        Hearts=arts.Hearts;
        Mood=Wild?Clamp(mood,0,6):-1;
        layers=Wild?Clamp(rounds,0,2):0;
        Count=Wild?InkMood.Knots(Mood):chapter==0?1:chapter==2?2:3;
        look.y=0;
        forward=look.sqrMagnitude>.01f?look.normalized:Vector3.forward;
        right=Vector3.Cross(Vector3.up,forward);
        previous=player+Vector3.up;
        for(int i=0;i<Count;i++){
            var foe=Foes[i];
            foe.MaxHearts=foe.Hearts=Wild?InkMood.Layers(Mood,i)+layers:Sky?(i==0?6:2):chapter==2?2:chapter==0?4:3;
            foe.Flash=0;foe.Next=2.8f+i*.94f;foe.Charging=false;
            if(Wild)foe.Next=1.92f+(Mood==InkMood.Envy?0:i*.87f);
            foe.Position=Perch(i);foe.Lock=previous;
        }
    }
    Vector3 Perch(int i)=>PerchAt(i,Age);
    Vector3 PerchAt(int i,float t){
        float x=Count==2?i*2-1:i==0?0:i==1?-1:1;
        float y=2.15f+.48f*Sin(2*t+2*i);
        if(Wild || Chapter==0)return LiftInk(i,x,t);
        if(Sky){
            if(i==0)return Origin+forward*3+Vector3.up*(y+1.4f);
            return Origin+right*(x*(5+Sin(t)))+forward*(1+Cos(t))+Vector3.up*(y+.85f*Cos(t+i));
        }
        float span=Chapter==2?3.8f:4.75f;
        float z=4.2f+1.4f*Cos(.78f*t+2*i);
        if(Chapter==5){x+=.49f*Sin(t*1.2f+i);y+=1.2f*(1+Sin(t*1.74f+i));}
        var q=Origin+right*(span*x)+forward*z+Vector3.up*y;
        float floor=IslandContact.Surface(q,1.35f);
        q.y=Max(q.y,floor+1.56f);
        return q;
    }
    int Pick(Vector3 chest,Vector3 aim){
        int result=-1;float rank=-999;
        for(int j=0;j<Count;j++){
            if((j==0 && Protected) || Foes[j].Hearts<=0)continue;
            Vector3 d=Foes[j].Position-chest;
            float score=Vector3.Dot(aim,d.normalized)-d.magnitude*.019f;
            if(score>rank){rank=score;result=j;}
        }
        return result;
    }
    bool Emit(Vector3 start,Vector3 v,int owner,bool friendly,int power=1,bool lotus=false,bool swing=false,int sign=0,bool heavy=false,bool relay=false){
        for(int k=0;k<Sparks.Length;k++){
            if(Sparks[k].Life>0)continue;
            Sparks[k]=new Spark{At=start,Velocity=v,Owner=owner,Friendly=friendly,Power=power,Life=4.5f,Lotus=lotus,Swing=swing,Sign=sign,Heavy=heavy,Relay=relay};
            return true;
        }
        return false;
    }
    void Cast(int i){
        var foe=Foes[i];
        Vector3 d=(foe.Lock-foe.Position).normalized;
        var speed=Wild?InkMood.Speed(Mood):Sky?8.3f:Chapter==0?4.4f:Chapter==2?5.3f:6.7f;
        Emit(foe.Position,d*speed,i,false);
        if(Fan && i==0){
            Emit(foe.Position,Quaternion.Euler(0,-FanAngle,0)*d*speed,i,false);
            Emit(foe.Position,Quaternion.Euler(0,FanAngle,0)*d*speed,i,false);
        }
        foe.Next=Wild?InkMood.Delay(Mood,i):Sky && !Protected?2.05f:Chapter==2?3.78f:3.37f;
        foe.Charging=false;
    }
    static bool Swept(Vector3 a,Vector3 b){
        Vector3 d=b-a;
        float u=Clamp01(-Vector3.Dot(a,d)/Max(.00001f,d.sqrMagnitude));
        return (a+u*d).sqrMagnitude<HitRadius*HitRadius;
    }
    // These reactions live on detached ink only. Each frost cast has
    // one charge, including a cast carried in from the field.
    internal enum Combo { None,Chime,Shatter,Gale }
    internal Combo Reaction {get;private set;}
    internal float ReactionTime {get;private set;}
    internal int Reacted {get;private set;}
    internal bool FrostReady=>Wild && Frost>0 && !spentFrost;
    bool spentFrost;
    int consecutive,lastShade;
    float lastStrike;

    void React(Combo kind,int target){
        Reaction=kind;ReactionTime=1.05f;Reacted=0;
        if(kind!=Combo.Chime)spentFrost=true;
        // Read protection before touching either wing of the sealed core.
        bool sealedCore=Protected;
        for(int i=0;i<Count;i++){
            if(i==0 && sealedCore || i!=target && kind!=Combo.Gale)continue;
            var shade=Foes[i];
            if(shade.Hearts<=0)continue;
            shade.Hearts=Max(0,shade.Hearts-(kind==Combo.Chime?1:2));
            shade.Flash=.28f;Reacted|=1<<i;
            echoes?.Start(kind==Combo.Chime?InkEchoes.Kind.Chime:kind==Combo.Gale?InkEchoes.Kind.Gale:InkEchoes.Kind.Shatter,
                shade.Position,shade.Position-previous,life:.86f);
        }
        Hit=true;
        if(kind!=Combo.Chime)Gather(1);
    }
    void LinkLight(Spark shot){
        if(shot.Lotus || shot.Returned)return;
        if(FrostReady){
            React(Combo.Shatter,shot.Owner);consecutive=0;
        }else if(shot.Heavy){consecutive=0;}
        else if(!shot.Swing && shot.Sign==0){
            if(lastShade!=shot.Owner || Age-lastStrike>1.65f)consecutive=0;
            lastStrike=Age;lastShade=shot.Owner;
            if(++consecutive==3){
                React(Combo.Chime,shot.Owner);consecutive=0;
            }
        }
    }
    void Advance(ref Spark shot,float dt,Vector3 chest,Vector3 aim){
        if(shot.Life<=0 || Frost>0 && !shot.Friendly)return;
        shot.Life-=dt;
        if(shot.Friendly){
            if(Foes[shot.Owner].Hearts<=0)shot.Owner=Pick(chest,aim);
            if(shot.Owner<0){shot.Life=0;return;}
            var foe=Foes[shot.Owner];
            // Blossom darts first open into a fan, then seek only exposed ink.
            if(shot.Swing && shot.Life>4.30f){
                shot.At+=shot.Velocity*dt;return;
            }
            float speed=shot.Heavy?35:29;
            shot.Velocity=(foe.Position-shot.At).normalized*speed;
            shot.At=Vector3.MoveTowards(shot.At,foe.Position,dt*speed);
            if((shot.At-foe.Position).sqrMagnitude>.6f)return;
            if(shot.Heavy)Crushed=true;
            if((shot.Heavy && shot.Power>=4) || shot.Sign==InkSigns.Thunder)Interrupt(foe);
            Impact(shot,foe.Position);
            if(shot.Relay)Relay(shot.Owner);
            LinkLight(shot);
            shot.Life=0;foe.Hearts=Max(0,foe.Hearts-shot.Power);
            foe.Flash=.28f;Hit=true;
            if(!shot.Lotus){if(!shot.Heavy)Gather(1);}
            else if(shot.Power>=3){
                for(int j=0;j<Count;j++){
                    if(j==shot.Owner || j==0 && Protected || Foes[j].Hearts<=0)continue;
                    Foes[j].Hearts--;Foes[j].Flash=.28f;
                    echoes?.Start(InkEchoes.Kind.Strike,Foes[j].Position,Foes[j].Position-foe.Position,InkManual.Bloom,1,.83f);
                }
            }
            return;
        }
        var prior=shot.At;shot.At+=shot.Velocity*dt;
        if(!Swept(prior-previous,shot.At-chest))return;
        shot.Life=0;
        if(Guard>0){
            int sender=shot.Owner;
            if((Protected && sender==0) || Foes[sender].Hearts<=0)sender=Pick(chest,aim);
            if(sender>=0){
                Parried=true;shot.Friendly=shot.Returned=true;shot.Owner=sender;shot.Life=3;
                shot.Power=PreciseGuard?3:2;
                if(PreciseGuard)Counter=1.1f;
                echoes?.Start(InkEchoes.Kind.Return,chest-shot.Velocity.normalized*.83f,-shot.Velocity,
                    InkSigns.Return,PreciseGuard?3:2,.69f);
                Gather(1);
            }
        }else if(Grace<=0 && Hearts>0){
            if(blessings.Block()){
                echoes?.Start(InkEchoes.Kind.Leaf,chest-shot.Velocity.normalized*.87f,-shot.Velocity,InkSigns.Bamboo);
                return;
            }
            Hearts--;Grace=Arts.Safety;Hurt=.4f;
            echoes?.Start(InkEchoes.Kind.Hurt,chest,shot.Velocity,life:.53f);
        }
    }
    public End Step(float dt,Vector3 p,Vector3 aim,bool ring,bool guard,bool soothe,bool blossom=false,Vector3? palm=null,int sign=0,bool primary=false,float heavy=-1){
        Shot=Parried=Hit=Blossomed=Countered=Crushed=LitStrike=false;UsedSign=0;
        rhythm.Tick(dt);Counter=Max(0,Counter-dt);
        if(!Active || (p-Origin).sqrMagnitude>32*32)return End.Retreat;
        var chest=p+Vector3.up;
        // Let a player keep choosing non-violence through a hit or recovery.
        Peace=MoveTowards(Peace,soothe?1:0,dt*(soothe?(Wild?.125f:.25f):.8f));
        if(Peace>=1)return End.Soothed;
        Grace=Max(0,Grace-dt);Hurt=Max(0,Hurt-dt);
        ReactionTime=Max(0,ReactionTime-dt);
        if(Retry>0){
            Retry=Max(0,Retry-dt);previous=chest;
            if(Retry==0){Hearts=Arts.Hearts;Grace=2.2f;}
            return End.Playing;
        }
        Age+=dt;Guard=Max(0,Guard-dt);Rest=Max(0,Rest-dt);Fired=Max(0,Fired-dt);
        Bloom=Max(0,Bloom-dt);Lull=Max(0,Lull-dt);Frost=Max(0,Frost-dt);
        blessings.Tick(dt);
        if(guard && Rest<=0 && !soothe){
            RaiseGuard(Arts.Guard);
            echoes?.Start(InkEchoes.Kind.Guard,chest,aim,life:.38f);
        }
        for(int i=0;i<Count;i++){
            var foe=Foes[i];
            if(foe.Hearts<=0)continue;
            foe.Flash=Max(0,foe.Flash-dt);
            if(Lull>0)continue;
            if(!foe.Charging){
                var perch=Perch(i);
                foe.Position=Wild || Chapter==0?Vector3.MoveTowards(foe.Position,perch,dt*12):perch;
            }
            if(i==0 && Protected)continue;
            foe.Next-=dt;
            if(!foe.Charging && foe.Next<=1.12f){foe.Lock=chest;foe.Charging=true;}
            if(foe.Next<=0)Cast(i);
        }
        Target=Pick(chest,aim);
        if(Target>=0 && !soothe && (primary || heavy>=0 || sign>0 || !(Wild || Chapter==0) || Age>=.44f)){
            var hand=palm.HasValue && (palm.Value-chest).sqrMagnitude<4?palm.Value:chest;
            if(sign>0)HandSign(sign,hand,aim);
            else if(blossom && Ready)Release(hand,aim);
            if(UsedSign==0 && !Blossomed){
                if(heavy>=0 && (Fired<=0 || Counter>0))Heavy(hand,aim,heavy);
                else if(heavy<0 && (ring || primary) && Fired<=0)Sing(hand,aim);
            }
            RecordCast(hand,aim,heavy);
        }
        for(int k=0;k<Sparks.Length;k++){
            ref var bolt=ref Sparks[k];
            if(bolt.Life<=0)continue;
            var before=bolt.At;
            Advance(ref bolt,dt,chest,aim);
            if(!bolt.Wet && echoes!=null)bolt.Wet=echoes.Skim(before,bolt.At,bolt.Heavy || bolt.Sign==InkSigns.Thunder);
        }
        previous=chest;
        if(Pick(chest,aim)<0)return End.Cleared;
        if(Hearts==0){
            Retry=1.6f;Guard=Rest=Fired=Frost=Lull=Bloom=0;
            consecutive=0;ReactionTime=0;ResetRhythm();blessings=default;
            System.Array.Clear(Sparks,0,Sparks.Length);
        }
        return End.Playing;
    }
}
