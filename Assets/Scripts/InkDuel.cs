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
        internal bool Twin;
        public float Warning=>Charging?Clamp01(1-Next/1.12f):0;
    }
    public struct Spark {
        public Vector3 At,Velocity;
        internal Vector3 Launch;
        internal int Cut;
        internal float Delay;
        public float Life;
        public int Owner;
        public bool Friendly,Lotus,Returned;
        public bool Swing,Heavy,Relay,Wet,Finish;
        internal bool Joined,Satellite;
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
    internal bool TideStrike {get;set;}
    internal bool StarLotus {get;set;}
    internal bool Breaking {get;set;}
    public bool Protected=>Count==3 && !Giant && (Sky || Guardian && (Chapter==3 || Chapter==6) || Wild && Mood==InkMood.Blame) && (Foes[1].Hearts>0 || Foes[2].Hearts>0);
    public string Title=>Guardian?RainGuard.Name(Chapter):Giant?Threat.Title:Wild?InkMood.Names[Mood]+" · "+Threat.Name:Chapter==0?"惊惧之墨":Sky?"缚钟者":Chapter==2?"灯下的影子":"吞歌的鸦群";
    public string Warning=>Guardian?RainGuard.Tip(Chapter):Wild?InkMood.Whisper[Mood]:Chapter==0?
        "雷声早就停了。留在它耳边的，是一小缕墨。":Sky?"那是我系的结。先让两侧的墨翼松开，我会和你一起。":
        Chapter==2?"灯一亮，影子就从灯罩里钻出来了。看它眼里的红光，亮起来就躲开。":
        "小雀的声音被它们吞下去了。红光快碰到你时，按 F 挡住它，再点左键反击。";
    Vector3 right,forward,previous;
    internal const float HitRadius=.89f,FanAngle=22;
    public void Stop(){
        FollowStep=default;Snared=Miss=stepLeft=0;Connected=Wounded=false;ArmContact=null;
        cadence=default;
        Guardian=TideStrike=StarLotus=Breaking=false;Chapter=-1;Target=-1;Mood=-1;Threat=default;Broken=Exhaust=0;Forecast=default;defense=default;Perfect=Evaded=false;ResetRhythm();echoes=null;blessings=default;LitStrike=false;
        Reaction=Combo.None;ReactionTime=0;Reacted=consecutive=0;spentFrost=false;
        System.Array.Clear(Sparks,0,Sparks.Length);
    }
    public void Begin(int chapter,Vector3 origin,Vector3 player,Vector3 look,InkArts arts=default,int mood=0,int rounds=0,InkThreat threat=default){
        Stop();Chapter=chapter;Origin=origin;
        Age=Guard=Grace=Peace=Fired=Hurt=Retry=0;
        Shot=Hit=Parried=false;
        Arts=arts;Petals=arts.StartPetals;strokes=UsedSign=0;Blossomed=false;Frost=Lull=Bloom=0;
        Hearts=arts.Hearts;
        Mood=Wild?Clamp(mood,0,6):-1;
        layers=Wild?Clamp(rounds,0,2):0;
        Threat=Wild?threat:default;
        Count=Giant?1:Wild?InkMood.Knots(Mood):chapter==0?1:chapter==2?2:3;
        look.y=0;
        forward=look.sqrMagnitude>.01f?look.normalized:Vector3.forward;
        right=Vector3.Cross(Vector3.up,forward);
        previous=player+Vector3.up;
        for(int i=0;i<Count;i++){
            var foe=Foes[i];
            foe.MaxHearts=foe.Hearts=Wild?InkMood.Layers(Mood,i)+layers+(Threat.Deep?2:0):Sky?(i==0?6:2):chapter==2?2:chapter==0?4:3;
            foe.Twin=false;foe.Flash=0;foe.Next=2.8f+i*.94f;foe.Charging=false;
            if(Wild)foe.Next=1.92f+(Mood==InkMood.Envy?0:i*.87f);
            foe.Position=Perch(i);foe.Lock=previous;
        }
        FormBody(player);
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
        if(Guardian){
            if(Chapter==1){x*=Cos(t*1.31f);z+=x*Sin(t*2.62f)*2;y+=.66f*Sin(t*2+i*PI);}
            if(Chapter==3){x*=.64f+.24f*Sin(2*t);y+=i==0?.65f:.92f*Cos(2*t+i);}
            if(Chapter==6){z-=i==0?0:2.1f;x*=.72f+.19f*Sin(t*2+i*PI);}
        }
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
    bool Emit(Vector3 start,Vector3 v,int owner,bool friendly,int power=1,bool lotus=false,bool swing=false,int sign=0,bool heavy=false,bool relay=false,bool finish=false,bool joined=false,bool satellite=false){
        for(int k=0;k<Sparks.Length;k++){
            if(Sparks[k].Life>0)continue;
            Sparks[k]=new Spark{Launch=start,At=start,Velocity=v,Owner=owner,Friendly=friendly,Power=power,Life=4.5f,Lotus=lotus,Swing=swing,Sign=sign,Heavy=heavy,Relay=relay,Finish=finish,Joined=joined,Satellite=satellite};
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
        if(Guardian)CounterFlight(i,d,speed);
        if(Threat.Deep){foe.Next*=.89f;foe.Twin=!foe.Twin;if(foe.Twin)foe.Next=1.28f;}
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
        if(Giant)Scar(kind==Combo.Chime && Arts.Pieces(0)<2?2:4);
        Reaction=kind;ReactionTime=1.05f;Reacted=0;
        if(kind!=Combo.Chime)spentFrost=true;
        // Read protection before touching either wing of the sealed core.
        bool sealedCore=Protected;
        for(int i=0;i<Count;i++){
            if(i==0 && sealedCore || i!=target && kind!=Combo.Gale)continue;
            var shade=Foes[i];
            if(shade.Hearts<=0)continue;
            shade.Hearts=Max(0,shade.Hearts-(kind==Combo.Chime && Arts.Pieces(0)<4?1:2));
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
    void Advance(ref Spark shot,float dt,Vector3 chest,Vector3 aim,bool evading){
        if(shot.Life<=0 || Frost>0 && !shot.Friendly)return;
        shot.Life-=dt;
        if(shot.Friendly){
            if(Foes[shot.Owner].Hearts<=0)shot.Owner=Pick(chest,aim);
            if(shot.Owner<0){shot.Life=0;return;}
            var foe=Foes[shot.Owner];
            bool physical=shot.Returned || shot.Sign==0 && !shot.Lotus;
            // Blossom darts first open into a fan, then seek only exposed ink.
            if(shot.Swing && shot.Life>4.30f){
                var fan=shot.At+shot.Velocity*dt;
                if(physical && WallHit(ref shot,shot.At,fan))return;
                shot.At=fan;return;
            }
            float speed=shot.Heavy?38:shot.Sign==0 && !shot.Returned && !shot.Lotus?Arts.Arm.Speed:29;
            shot.Velocity=(foe.Position-shot.At).normalized*speed;
            var next=Vector3.MoveTowards(shot.At,foe.Position,dt*speed);
            bool landed=(next-foe.Position).sqrMagnitude<=.6f;
            if(physical && WallHit(ref shot,shot.At,landed?foe.Position:next))return;
            shot.At=next;
            if(!landed)return;
            ApplyHit(shot,foe,true);
            shot.Life=0;
            return;
        }
        var prior=shot.At;shot.At+=shot.Velocity*dt;
        if(WallHit(ref shot,prior,shot.At) || !Swept(prior-previous,shot.At-chest))return;
        if(WallHit(ref shot,shot.At,chest))return;
        shot.Life=0;
        Resist(ref shot,chest,aim,evading);
    }
    void Resist(ref Spark shot,Vector3 chest,Vector3 aim,bool evading){
        if(evading){
            if(!Evaded && Arts.Has(9))Gather(1);
            Evaded=true;
            echoes?.Start(InkEchoes.Kind.Leaf,chest,shot.Velocity,InkSigns.Return,life:.36f);
        }else if(Blocking || Guard>0)Block(ref shot,chest,aim);
        else if(Grace<=0 && Hearts>0){
            if(blessings.Block()){
                echoes?.Start(InkEchoes.Kind.Leaf,chest-shot.Velocity.normalized*.87f,-shot.Velocity,InkSigns.Bamboo);
                return;
            }
            Hearts--;Grace=Arts.Safety;Hurt=.4f;Wounded=true;
            echoes?.Start(InkEchoes.Kind.Hurt,chest,shot.Velocity,life:.53f);
        }
    }
    public End Step(float dt,Vector3 p,Vector3 aim,bool primary,bool guard,bool soothe,
        bool pressed=false,Vector3? palm=null,int sign=0,bool evading=false,bool guardPress=true){
        Shot=Parried=Perfect=Evaded=Hit=Blossomed=Countered=Crushed=LitStrike=RiposteHit=Wounded=false;UsedSign=0;
        Roared=Struck=Shattered=false;
        FollowStep=default;Connected=false;ArmContact=null;
        Miss=Max(0,Miss-dt);Snared=Max(0,Snared-dt);
        rhythm.Tick(dt);Counter=Max(0,Counter-dt);
        if(Wild)cadence.Tick(dt);
        if(!Active || (p-Origin).sqrMagnitude>32*32)return End.Retreat;
        var chest=p+Vector3.up;
        // Let a player keep choosing non-violence through a hit or recovery.
        Peace=MoveTowards(Peace,soothe?1:0,dt*(soothe?(Wild?.125f:.25f):.8f));
        if(Peace>=1)return End.Soothed;
        Grace=Max(0,Grace-dt);Hurt=Max(0,Hurt-dt);
        ReactionTime=Max(0,ReactionTime-dt);
        if(Retry>0){
            previous=chest;
            if(dt>=Retry)ResumeClash();else Retry-=dt;
            return End.Playing;
        }
        Age+=dt;Guard=Max(0,Guard-dt);Fired=Max(0,Fired-dt);
        Bloom=Max(0,Bloom-dt);Lull=Max(0,Lull-dt);Frost=Max(0,Frost-dt);
        blessings.Tick(dt);
        if(defense.Step(dt,Arts,guard && !soothe && !evading,guardPress))
            echoes?.Start(InkEchoes.Kind.Guard,chest,aim,life:.38f);
        if(Giant)BeastStep(dt,chest,aim,evading);
        else for(int i=0;i<Count;i++){
            var foe=Foes[i];
            if(foe.Hearts<=0)continue;
            foe.Flash=Max(0,foe.Flash-dt);
            if(Lull>0)continue;
            if(!foe.Charging){
                var perch=Perch(i);
                foe.Position=Wild || Chapter==0?Vector3.MoveTowards(foe.Position,perch,dt*12):perch;
            }
            if(i==0 && Protected)continue;
            foe.Next-=dt*EnemyRate;
            if(!foe.Charging && foe.Next<=1.12f){foe.Lock=chest;foe.Charging=true;}
            if(foe.Next<=0)Cast(i);
        }
        Target=Pick(chest,aim);
        if(Target>=0 && !soothe && !evading && (primary || sign>0)){
            var hand=palm.HasValue && (palm.Value-chest).sqrMagnitude<4?palm.Value:chest;
            if(primary && pressed && Counter>0)Heavy(hand,aim,true);
            else if(!Blocking){
                if(sign>0)HandSign(sign,hand,aim);
                else if(primary && Fired<=0){
                    if(blessings.fire>0)Heavy(hand,aim,false);
                    else Sing(hand,aim);
                }
            }
            RecordCast(hand,aim);
        }
        for(int k=0;k<Sparks.Length;k++){
            ref var bolt=ref Sparks[k];
            if(bolt.Life<=0)continue;
            if(bolt.Cut>0){
                AdvanceCut(ref bolt,dt,chest,evading || Blocking || soothe || Hearts<=0);
                continue;
            }
            var before=bolt.At;
            Advance(ref bolt,dt,chest,aim,evading);
            if(!bolt.Wet && echoes!=null)bolt.Wet=echoes.Skim(before,bolt.At,bolt.Heavy || bolt.Sign==InkSigns.Thunder);
        }
        if(Wild){
            if(Wounded)cadence.Break();
            else if(Perfect || Evaded)cadence.Touch(Perfect?InkCadence.Perfect:InkCadence.Slip,Low);
        }
        previous=chest;
        MarkContact();
        if(Pick(chest,aim)<0)return End.Cleared;
        if(Hearts==0){
            cadence=default;
            Retry=Wild?.94f:1.6f;defense=default;Guard=Fired=Frost=Lull=Bloom=0;
            consecutive=0;ReactionTime=0;ResetRhythm();blessings=default;
            System.Array.Clear(Sparks,0,Sparks.Length);
        }
        return End.Playing;
    }
}
