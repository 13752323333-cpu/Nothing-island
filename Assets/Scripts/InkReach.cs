using UnityEngine;
using static UnityEngine.Mathf;

// A cut owns a short wind-up and a volume. It remembers the facing from
// commitment but follows the traveller's feet until impact. No homing after
// the edge has gone past a target and no claims on living island residents.
internal static class InkReach {
    internal static bool Close(int id)=>id is InkWeapon.Sword or InkWeapon.Spear or InkWeapon.Twins or InkWeapon.Hammer;
    internal static float Reach(int id)=>id switch{
        InkWeapon.Sword=>3.58f,InkWeapon.Spear=>5.15f,InkWeapon.Twins=>2.94f,InkWeapon.Hammer=>3.62f,_=>InkSearch.Reach
    };
    internal static string Style(int id)=>id switch{
        InkWeapon.Sword=>"横斩 · 反弹",InkWeapon.Fan=>"散射 · 消刺",InkWeapon.Spear=>"贯穿 · 破势",
        InkWeapon.Twins=>"追身 · 双击",InkWeapon.Hammer=>"震地 · 破甲",InkWeapon.Bow=>"远射 · 狙击",
        InkWeapon.Staff=>"滞缓 · 回春",_=>"追光 · 入门"
    };
    internal static float Contact(int id,int beat)=>id switch{
        InkWeapon.Hammer=>beat==3?.236f:.197f,
        InkWeapon.Spear=>.138f,
        InkWeapon.Twins=>.102f,
        _=>beat==3?.179f:.146f
    };
    internal static Vector3 Facing(Vector3 aim){
        aim.y=0;
        return aim.sqrMagnitude<.0001f?Vector3.forward:aim.normalized;
    }
    internal static bool Touches(int id,int beat,Vector3 origin,Vector3 facing,Vector3 to,float radius){
        var gap=to-origin;
        float height=Abs(gap.y);
        if(height>2.43f+radius+(id==InkWeapon.Spear?.6f:0))return false;
        gap.y=0;
        float reach=Reach(id)+radius;
        float forward=Vector3.Dot(gap,facing);
        bool overlap;
        if(id==InkWeapon.Spear){
            float w=radius+(beat==3?.86f:.58f);
            overlap=forward>=-.05f && forward<=reach && gap.sqrMagnitude-forward*forward<=w*w;
        }else if(id==InkWeapon.Hammer){
            float blast=(beat==3?2.55f:1.97f)+radius;
            overlap=(gap-facing*1.8f).sqrMagnitude<=blast*blast;
        }else{
            float min=id==InkWeapon.Twins?.32f:beat==3?.52f:.13f;
            overlap=gap.sqrMagnitude<=reach*reach && forward+radius>=min*gap.magnitude;
        }
        if(!overlap)return false;
        return !Physics.Linecast(origin,to,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore) &&
            !Physics.Linecast(to,origin,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore);
    }
}

internal sealed partial class InkDuel {
    internal Vector3 FollowStep {get;private set;}
    internal float Miss {get;private set;}
    internal bool Connected {get;private set;}
    // Resolve only the leading weapon contact. A fan crossing several
    // targets in one frame must not multiply the volume of its attack.
    internal Vector3? ArmContact {get;private set;}
    internal float Snared {get;private set;}
    float EnemyRate=>Snared>0?.72f:1;
    internal bool CloseArm=>InkReach.Close(Arts.Weapon);
    Vector3 stepAxis;
    float stepLeft;
    void BeginCut(Vector3 chest,Vector3 aim,int beat,int power){
        int weapon=Arts.Weapon;
        var facing=InkReach.Facing(aim);
        var gap=Foes[Target].Position-chest;
        var line=InkReach.Facing(gap);
        if(Vector3.Dot(line,facing)>.35f)facing=line;
        int available=-1;
        for(int i=0;i<Sparks.Length;i++)if(Sparks[i].Life<=0){available=i;break;}
        if(available<0)return;
        Sparks[available]=new Spark{
            At=chest,Velocity=facing,Owner=Target,Friendly=true,Power=power,Finish=beat==3,
            Life=4.5f,Cut=beat,Delay=InkReach.Contact(weapon,beat)
        };
        float distance=new Vector2(gap.x,gap.z).magnitude;
        float stride=weapon switch{InkWeapon.Twins=>1.59f,InkWeapon.Hammer=>.76f,InkWeapon.Spear=>1.01f,_=>1.17f};
        stepAxis=facing;
        stepLeft=Vector3.Dot(line,facing)>.71f && distance<=InkReach.Reach(weapon)+stride+2.42f?
            Clamp(distance-(Giant?2.2f:1.56f),0,stride):0;
        Shot=true;
    }
    void AdvanceCut(ref Spark shot,float dt,Vector3 chest,bool cancel){
        if(cancel || Hurt>.32f){
            stepLeft=0;shot.Life=0;return;
        }
        shot.Life-=dt;shot.At=chest;shot.Delay-=dt;
        if(shot.Delay>0){
            float step=Min(stepLeft,dt*(Arts.Weapon==InkWeapon.Twins?15:10));
            if(step>0){FollowStep=stepAxis*step;stepLeft-=step;}
            return;
        }
        shot.Life=0;stepLeft=0;
        int weapon=Arts.Weapon;
        bool sealedCore=Protected,any=false;
        int beat=shot.Cut,first=-1;
        var edge=shot.Velocity;
        for(int turn=0;turn<Count;turn++){
            int i=(shot.Owner+turn)%Count;
            var foe=Foes[i];
            if(foe.Hearts<=0 || i==0 && sealedCore)continue;
            float radius=Giant?1.19f:.44f;
            if(!InkReach.Touches(weapon,beat,chest,shot.Velocity,foe.Position,radius))continue;
            var impact=shot;
            impact.Owner=i;
            if(any && weapon!=InkWeapon.Spear)impact.Power=Max(1,impact.Power-1);
            bool second=weapon==InkWeapon.Twins && beat==2;
            ApplyHit(impact,foe,!any);
            if(second)echoes?.Start(InkEchoes.Kind.Strike,foe.Position+Vector3.right*.58f,
                -shot.Velocity,0,1,.46f);
            if(!any)first=i;
            any=true;
            if(weapon==InkWeapon.Twins)break;
        }
        if(weapon==InkWeapon.Hammer){
            var hit=chest+shot.Velocity*1.81f;
            float floor=IslandContact.Surface(hit,.5f);
            if(Abs(hit.y-floor)<2.2f){
                hit.y=floor+.055f;
                echoes?.Start(InkEchoes.Kind.Quake,hit,shot.Velocity,0,beat==3?6:0,.65f);
            }
        }
        Connected=any;
        Miss=any?0:.72f;
        if(any && Arts.Has(1) && strokes%2==0)
            Emit(chest,edge*7+Vector3.up*4,NextOpen(first),true,1,swing:true);
    }
    // Use both faces of thin collision meshes. Physical missiles stop at
    // scenery, never at an animal or a villager. Area spells resolve separately.
    bool WallHit(ref Spark shot,Vector3 from,Vector3 to){
        if((from-to).sqrMagnitude<1e-8f)return false;
        const int mask=1<<IslandContact.Layer;
        if(!Physics.Linecast(from,to,out var wall,mask,QueryTriggerInteraction.Ignore) &&
           !Physics.Linecast(to,from,out wall,mask,QueryTriggerInteraction.Ignore))return false;
        shot.At=wall.point;shot.Life=0;
        if(echoes!=null){
            var normal=wall.normal;
            if(Vector3.Dot(to-from,normal)>0)normal=-normal;
            echoes.Surface(new InkSigns.Light{end=wall.point,normal=normal,
                force=shot.Power,sign=shot.Sign,material=echoes.Material(wall)});
        }
        return true;
    }
    void ApplyHit(Spark shot,Shade foe,bool primary){
        bool basic=shot.Sign==0 && !shot.Lotus && !shot.Returned && !shot.Heavy && !shot.Swing;
        if(basic){
            if(Arts.Weapon==InkWeapon.Staff)Snared=Max(Snared,1.44f);
            if(Arts.Weapon==InkWeapon.Bow && (shot.Launch-foe.Position).sqrMagnitude>=64)shot.Power++;
        }
        // A chain belongs to its lead projectile. It cannot be consumed by
        // changing the wheel or multiplied by extra petals still in flight.
        if(shot.Joined){
            if(shot.Lotus){shot.Power+=2;Scar(4);}
            else if(shot.Sign==InkSigns.Stars)Gather(1);
            else if(shot.Sign==InkSigns.Rain){
                Scar(4);
                Snared=Max(Snared,Lull+2.2f);
            }
        }
        if(shot.Heavy){Crushed=true;RiposteHit|=shot.Sign==0;}
        if(shot.Heavy && shot.Sign==0 && Arts.Pieces(1)==4)
            Hearts=Min(Hearts+1,Arts.Hearts);
        if((shot.Heavy && shot.Power>=4) || shot.Sign==InkSigns.Thunder)Interrupt(foe);
        if(shot.Finish){
            FinishStrike(shot.Owner);
            if(primary && TideStrike)ReturnWave(shot.Owner);
        }
        var contact=foe.Position;
        if(Giant)contact+=BeastAxis*1.04f;
        if(primary && Arts.Weapon!=0 && (basic || shot.Heavy))ArmContact=contact;
        if(shot.Heavy && shot.Sign==0)ReplyHit(ref shot,contact);
        Impact(shot,contact);
        if(shot.Relay)Relay(shot.Owner);
        if(primary)LinkLight(shot);
        // A secondary arrow or fan echo never multiplies the exposed bonus.
        int exposed=Giant && Broken>0 && (!shot.Swing || shot.Sign!=0)?1:0;
        if(Giant)Scar(ImpactForce(shot));
        foe.Hearts=Max(0,foe.Hearts-shot.Power-exposed-ChordHit(shot,primary));
        foe.Flash=.28f;Hit=true;
        if(!shot.Lotus){if(primary && !shot.Heavy)Gather(1);}
        else if(shot.Power>=3){
            for(int j=0;j<Count;j++){
                if(j==shot.Owner || j==0 && Protected || Foes[j].Hearts<=0)continue;
                Foes[j].Hearts--;Foes[j].Flash=.28f;
                echoes?.Start(InkEchoes.Kind.Strike,Foes[j].Position,Foes[j].Position-foe.Position,InkManual.Bloom,1,.83f);
            }
        }
    }
}

public sealed partial class IslandGame {
    // A small step only assists a committed swing. Steering away, guarding,
    // dodging or approaching a drop always wins over the automatic movement.
    void ChaseInk(){
        var step=duel.FollowStep;
        if(step.sqrMagnitude<.000001f || duel.Sky || deep.Active || !grounded ||
           blockHeld || signs.dodge.Active || motor==null)return;
        var input=Quaternion.Euler(0,yaw,0)*new Vector3(Axis(KeyCode.D,KeyCode.A),0,Axis(KeyCode.W,KeyCode.S));
        if(input.sqrMagnitude>.001f)return;
        float floor=IslandContact.Surface(p+step,.58f);
        if(floor<p.y-.41f || floor>p.y+.29f)return;
        p=motor.Displace(step);
    }
}
