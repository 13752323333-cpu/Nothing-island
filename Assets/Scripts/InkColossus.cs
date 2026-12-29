using UnityEngine;
using static UnityEngine.Mathf;

// A strike has one forecast in world space. The warning mesh, animation
// and collision test read this same snapshot, never the current camera.
internal enum InkBlow : byte { None, Sweep, Crush, Rush, Spines, Undertow }
internal struct InkForecast {
    internal InkBlow Move;
    internal Vector3 From,To,Direction;
    internal float Width,Windup;
    internal float Length=>Vector3.Distance(From,To);
    internal const float HalfArc=69,Inner=1.95f;
    internal bool Covers(Vector3 chest){
        var offset=chest-To;
        switch(Move){
            case InkBlow.Sweep:
                if(Abs(offset.y)>2.7f)return false;
                offset.y=0;
                return offset.sqrMagnitude<=Width*Width &&
                    (offset.sqrMagnitude<.01f || Vector3.Dot(offset.normalized,Direction)>=Cos(HalfArc*Deg2Rad));
            case InkBlow.Rush:
                var along=To-From;
                var flat=along;flat.y=0;
                var hit=From+along*Clamp01(Vector3.Dot(chest-From,flat)/Max(.001f,flat.sqrMagnitude));
                var r=chest-hit;
                if(Abs(r.y)>2.3f)return false;
                r.y=0;
                return r.sqrMagnitude<=Width*Width;
            case InkBlow.Crush:case InkBlow.Undertow:
                if(Abs(offset.y)>2.6f)return false;
                offset.y=0;
                return offset.sqrMagnitude<=Width*Width &&
                    (Move!=InkBlow.Undertow || offset.sqrMagnitude>=Inner*Inner);
            default:return false;
        }
    }
    internal string Hint=>Move switch{
        InkBlow.Crush=>"坠击  ·  离开亮起的落点，或在落地时格挡",
        InkBlow.Sweep=>"横扫  ·  绕到身后，或在挥击时格挡",
        InkBlow.Rush=>"突进  ·  向侧面闪避，或迎面格挡",
        InkBlow.Spines=>"散刺  ·  格挡飞刺，注意两边",
        InkBlow.Undertow=>"回潮  ·  圈心安全，外圈会被击中",
        _=>""
    };
}

internal sealed partial class InkDuel {
    internal InkThreat Threat {get;private set;}
    internal bool Giant=>Threat.Giant;
    internal bool Raging=>Giant && Foes[0].Hearts*2<=Foes[0].MaxHearts;
    internal float Broken {get;private set;}
    internal float Exhaust {get;private set;}
    internal int Shell {get;private set;}
    internal int Cycle {get;private set;}
    internal bool Shattered {get;private set;}
    internal bool Roared {get;private set;}
    internal bool Struck {get;private set;}
    internal Vector3 BeastAxis {get;private set;}
    internal Vector3 Lair {get;private set;}
    internal Vector3 BodyBase {get;private set;}
    internal InkForecast Forecast {get;private set;}
    internal float Charge=>Giant && Foes[0].Charging?Clamp01(1-Foes[0].Next/Max(.1f,Forecast.Windup)):0;
    internal const float Exposed=2.4f;
    internal float Morph=>Giant?SmoothStep(0,1,InverseLerp(.22f,1.68f,Age)):0;
    internal float CoreHeight=>Threat.Form==InkForm.Gale?2.57f:Threat.Form==InkForm.Crag?1.92f:2.02f;
    internal float Throat=>Threat.Form==InkForm.Gale?1.09f:1.52f;
    // The first bind keeps its full duration. Overlapping frost, dreams,
    // relic counters and blossom all pay into the same recovery window.
    float resolve;
    internal bool Resisting=>Giant && resolve>0;
    internal int ResolveSeconds=>CeilToInt(resolve);
    void BindInk(float seconds){
        if(seconds<=0)return;
        if(Resisting)seconds=Min(.44f,seconds*.25f);
        else if(Giant)resolve=seconds+7;
        Lull=Max(Lull,seconds);
    }
    bool enraged;
    Vector3 planted;
    static Vector3 FlatAim(Vector3 v,Vector3 fallback){
        v.y=0;return v.sqrMagnitude<.0001f?fallback:v.normalized;
    }
    static Vector3 SetDown(Vector3 at,float reference){
        float h=IslandContact.Surface(at,2.6f);
        at.y=h>=reference-3.4f && h<=reference+2.45f?h:reference;
        return at;
    }
    // In water or high above a cliff the ink floats at its original height.
    // On shore choose a clear landing away from the animal and the player.
    Vector3 Land(Vector3 feet){
        Vector3 candidate=Origin;
        float refY=Clamp(Origin.y-.7f,feet.y-1.4f,feet.y+1.5f);
        float start=Clamp(Vector3.Distance(Origin,feet)+1.8f,6.7f,11.4f);
        float best=float.NegativeInfinity;
        for(int k=0;k<13;k++){
            float angle=(k==0?0:(1+k)/2*24)*(k%2==0?-1:1);
            var axis=Quaternion.AngleAxis(angle,Vector3.up)*forward;
            var spot=feet+axis*(k<7?start:6.5f);
            spot.y=refY;
            spot=SetDown(spot,refY);
            var delta=spot+Vector3.up*2-previous;
            float score=-.24f*k-.45f*Abs(spot.y-feet.y);
            if(Physics.SphereCast(previous,.39f,delta.normalized,out _,delta.magnitude,
                1<<IslandContact.Layer,QueryTriggerInteraction.Ignore))score-=60;
            if(Physics.CheckSphere(spot+Vector3.up*2,1.46f,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore))score-=20;
            if((spot-Origin).sqrMagnitude<2.8f)score-=3;
            if(score>best){candidate=spot;best=score;}
            if(best>=-.5f)break;
        }
        return candidate;
    }
    void FormBody(Vector3 player){
        Cycle=0;resolve=0;enraged=Shattered=Roared=Struck=false;
        Forecast=default;Exhaust=Broken=0;Shell=0;
        if(!Giant)return;
        Lair=BodyBase=planted=Land(player);
        BeastAxis=FlatAim(player-Lair,-forward);
        Shell=Threat.Hide;
        var head=Foes[0];
        head.MaxHearts=head.Hearts=Threat.Life+layers*8;
        head.Next=2.52f;
        head.Position=Origin+Vector3.up*.24f;
    }
    internal Vector3 RestingCore=>Lair+BeastAxis*Throat+Vector3.up*CoreHeight;
    internal InkBlow NextBlow(float range,float altitude){
        if(altitude>3.4f || range>14f)return Cycle%2==0?InkBlow.Spines:InkBlow.Crush;
        var move=(Cycle%4,Threat.Form) switch{
            (0,InkForm.Crag)=>InkBlow.Rush,(1,InkForm.Crag)=>InkBlow.Sweep,
            (2,InkForm.Crag)=>InkBlow.Crush,(3,InkForm.Crag)=>Raging?InkBlow.Undertow:InkBlow.Spines,
            (0,InkForm.Gale)=>InkBlow.Spines,(1,InkForm.Gale)=>InkBlow.Rush,
            (2,InkForm.Gale)=>InkBlow.Sweep,(3,InkForm.Gale)=>InkBlow.Crush,
            (0,_)=>InkBlow.Crush,(1,_)=>InkBlow.Undertow,(2,_)=>InkBlow.Spines,_=>InkBlow.Rush
        };
        if(move==InkBlow.Sweep && range>6.4f)return InkBlow.Crush;
        if(move==InkBlow.Rush && range<3.35f)return InkBlow.Sweep;
        if(move==InkBlow.Undertow && range>7)return InkBlow.Spines;
        return move;
    }
    void LockBlow(Vector3 chest){
        var head=Foes[0];
        Vector3 at=Lair+Vector3.up,delta=chest-at;
        BeastAxis=FlatAim(delta,BeastAxis);
        float range=new Vector2(delta.x,delta.z).magnitude;
        InkBlow move=NextBlow(range,Abs(delta.y));
        float windup=(move switch{
            InkBlow.Sweep=>1.02f,InkBlow.Crush=>1.48f,InkBlow.Rush=>1.37f,
            InkBlow.Undertow=>1.54f,_=>1.15f})*(Raging?.85f:1);
        float width=move switch{
            InkBlow.Sweep=>6.5f,InkBlow.Crush=>Raging?3.32f:2.71f,InkBlow.Rush=>1.61f,InkBlow.Undertow=>7.12f,_=>.51f
        };
        var end=move==InkBlow.Crush || move==InkBlow.Spines?chest:at;
        if(move==InkBlow.Rush){
            float len=Clamp(range+1,3,12.6f);
            var foot=Lair;
            // Follow slopes in short steps. Casting a horizontal capsule from
            // below a hill used to stop the warning well short of the crest.
            for(float i=0;i<len;i+=.78f){
                float distance=Min(len,i+.78f);
                var next=Lair+BeastAxis*distance;
                // The player may be on a climbable rock with an undercut.
                // Preserve the locked height where the travelling wave emerges.
                float level=Lerp(Lair.y,chest.y-1,Clamp01(distance/Max(range,.1f)));
                next.y=level;
                float floor=IslandContact.Surface(next,1.14f);
                if(floor>=level-.61f && floor<=level+.58f)next.y=floor;
                if(Abs(next.y-foot.y)>1.06f)break;
                var deltaStep=next-foot;
                if(Physics.SphereCast(foot+Vector3.up*1.21f,.54f,deltaStep.normalized,out _,deltaStep.magnitude,
                   1<<IslandContact.Layer,QueryTriggerInteraction.Ignore))break;
                foot=next;
            }
            end=foot+Vector3.up;
            if((end-at).sqrMagnitude<2.25f && range>3.5f){
                move=InkBlow.Crush;end=chest;
                width=Raging?3.32f:2.71f;
                windup=(Raging?.85f:1)*1.48f;
            }
        }
        Forecast=new InkForecast{Move=move,From=at,To=end,Direction=BeastAxis,Width=width,Windup=windup};
        head.Lock=chest;head.Charging=true;head.Next=windup;
        Roared=true;Cycle++;
    }
    // Projectiles and physical attacks use one defence decision. A reflected
    // physical blow gets its own bolt only when a weapon or a ward earned it.
    void LandBlow(Vector3 chest,Vector3 aim,bool evading){
        var b=Forecast;var head=Foes[0];
        Struck=true;head.Charging=false;head.Next=Raging?.71f:1.16f;Exhaust=.63f;
        if(b.Move==InkBlow.Spines){
            var axis=(head.Lock-head.Position).normalized;
            int each=Raging?2:1;
            for(int i=-each;i<=each;i++)
                Emit(head.Position,Quaternion.AngleAxis(i*15,Vector3.up)*axis*(Raging?12:9.2f),0,false);
            return;
        }
        if(b.Move==InkBlow.Rush){
            // The breaking wave goes all the way to the forecast edge. Stop
            // the heavy body short of the traveller and its camera.
            var dest=b.To-Vector3.up;
            float advance=Clamp(b.Length-3.7f,0,6.8f);
            var destination=Vector3.MoveTowards(Lair,dest,advance);
            float floor=IslandContact.Surface(destination,1.1f);
            if(Abs(floor-destination.y)<.69f)destination.y=floor;
            if((destination-Origin).sqrMagnitude<16*16)Lair=destination;
        }
        var center=b.Move==InkBlow.Sweep?b.To+b.Direction*2.9f:b.To;
        echoes?.Start(InkEchoes.Kind.Quake,center-Vector3.up,b.Direction,0,(int)b.Move,.92f,Threat.Form);
        if(!b.Covers(chest))return;
        var impulse=new Spark{At=chest,Velocity=b.Direction*11,Owner=0,Power=1};
        Resist(ref impulse,chest,aim,evading);
        if(impulse.Returned)Emit(chest,-b.Direction*29,0,true,impulse.Power,sign:InkSigns.Return);
        if(Perfect)Scar(3);
    }
    void BeastStep(float dt,Vector3 chest,Vector3 aim,bool evading){
        var head=Foes[0];
        if(head.Hearts<=0)return;
        head.Flash=Max(0,head.Flash-dt);
        resolve=Max(0,resolve-dt);
        if(Raging && !enraged){
            enraged=true;
            if(!head.Charging)head.Next=Min(head.Next,.44f);
            echoes?.Start(InkEchoes.Kind.Crack,head.Position,BeastAxis,0,1,.93f);
        }
        // The body may still be rising when the player casts. Never freeze
        // the vulnerable point yards away from its appearing model, or let
        // a succession of binds stop the armor's recovery indefinitely.
        if(Lull>0 && Broken<=0 && Age>=1.68f)return;
        Exhaust=Max(0,Exhaust-dt);
        if(Broken>0){
            Broken=Max(0,Broken-dt);
            if(Broken==0){Shell=Threat.Hide;head.Next=.73f;}
        }else{
            head.Next-=dt*EnemyRate;
            if(!head.Charging){
                var towards=FlatAim(chest-Lair,BeastAxis);
                BeastAxis=Vector3.RotateTowards(BeastAxis,towards,dt*3.5f,0);
                if(head.Next<=0 && Age>=1.68f)LockBlow(chest);
            }else if(head.Next<=0)LandBlow(chest,aim,evading);
        }
        float u=Charge,e=Exhaust/.63f,drop=Broken>0?Min(1,Min(Broken*3,(Exposed-Broken)*6)):0;
        var shift=Vector3.zero;
        if(head.Charging){
            switch(Forecast.Move){
                case InkBlow.Crush:shift=Vector3.up*(1.32f*Sin(PI*Pow(u,2)));break;
                case InkBlow.Rush:{
                    float advance=Clamp(Forecast.Length-3.7f,0,6.8f);
                    if((Vector3.MoveTowards(Lair,Forecast.To-Vector3.up,advance)-Origin).sqrMagnitude<16*16)
                        shift=Vector3.MoveTowards(Vector3.zero,Forecast.To-Forecast.From,advance)*
                            SmoothStep(0,1,InverseLerp(.79f,1,u))-
                            BeastAxis*(.32f*Sin(Min(1,u*1.5f)*1.57f)*(1-SmoothStep(0,1,InverseLerp(.79f,1,u))));
                    break;
                }
                case InkBlow.Sweep:shift=BeastAxis*(-.28f*Sin(PI*u));break;
                default:shift=Vector3.up*(.39f*u);break;
            }
        }
        planted=Vector3.MoveTowards(planted,Lair+shift,dt*52);
        BodyBase=planted;
        float hover=Threat.Form==InkForm.Crag?.049f:.21f;
        var heart=BodyBase+BeastAxis*Throat+Vector3.up*(CoreHeight+Sin(Age*2.4f)*hover-
            drop*.82f-e*.34f-head.Flash*.73f);
        head.Position=Vector3.Lerp(Origin+Vector3.up*.24f,heart,SmoothStep(0,1,Age/1.35f));
    }
    void Scar(int force){
        if(!Giant || Broken>0 || Shell<=0 || force<=0)return;
        Shell=Max(0,Shell-force);
        if(Shell!=0)return;
        Shattered=true;Broken=Exposed;
        var foe=Foes[0];
        foe.Charging=false;foe.Next=1.09f;
        echoes?.Start(InkEchoes.Kind.Crack,foe.Position,BeastAxis,0,2,1.23f);
        Gather(1);
    }
    internal int ImpactForce(Spark shot){
        // Secondary lotus wisps already deal their own damage. They
        // share the lead flower's armor strike, independent of equipment.
        int force=shot.Heavy?6:shot.Lotus?(shot.Power>=3?4:0):shot.Returned?3:shot.Sign switch {
            InkSigns.Thunder=>6,InkSigns.Crane=>2,InkSigns.Comet=>2,InkSigns.Stars=>1,
            0 when Arts.Weapon==InkWeapon.Hammer=>shot.Finish?7:3,
            0 when Arts.Weapon==InkWeapon.Spear=>shot.Finish?5:2,
            0 when Arts.Weapon==InkWeapon.Sword=>shot.Finish?4:2,
            _=>1
        };
        return force;
    }
}
