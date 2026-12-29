using UnityEngine;
using static UnityEngine.Mathf;

// The leading edge of F can parry. Its level always protects. A quick
// re-press cannot refresh the precision window, even after a menu or dodge.
internal struct InkGuard {
    internal bool Held {get;private set;}
    internal float Age {get;private set;}
    internal float Rest {get;private set;}
    float precise;
    internal bool Precise=>Held && precise>0;
    internal bool Step(float dt,InkArts gear,bool held,bool pressed){
        Rest=Max(0,Rest-dt);
        precise=Max(0,precise-dt);
        bool start=held && !Held;
        if(!held)precise=0;
        if(start && pressed && Rest<=0){
            precise=gear.ParryWindow;
            Rest=gear.GuardRecovery;
        }
        Held=held;
        Age=held?(start?dt:Age+dt):0;
        return start;
    }
    internal void Spend(){precise=0;}
}

internal sealed partial class InkDuel {
    internal InkGuard defense;
    internal bool Blocking=>defense.Held;
    internal float Rest=>defense.Rest;
    internal bool PreciseGuard=>defense.Precise;
    internal bool Perfect {get;private set;}
    internal bool Evaded {get;private set;}

    void Block(ref Spark shot,Vector3 chest,Vector3 aim){
        int sender=shot.Owner;
        if(sender<0 || sender>=Count || Protected && sender==0 || Foes[sender].Hearts<=0)sender=Pick(chest,aim);
        if(sender<0)return;
        bool precise=PreciseGuard;
        bool ward=Guard>0;
        bool first=!Parried;
        Parried=true;
        if(precise){
            defense.Spend();
            Perfect=true;
            Counter=Arts.CounterTime;
            if(Arts.Has(10))Gather(1);
            if(Arts.Pieces(1)>=2)Snared=Max(Snared,2.1f);
            if(Arts.Weapon==InkWeapon.Staff)Hearts=Min(Arts.Hearts,Hearts+1);
        }
        if(Blocking && first && Arts.Weapon==InkWeapon.Fan){
            for(int i=0;i<Sparks.Length;i++){
                ref var incoming=ref Sparks[i];
                if(incoming.Friendly || incoming.Life<=0 || (incoming.At-chest).sqrMagnitude>9)continue;
                echoes?.Start(InkEchoes.Kind.Return,incoming.At,-incoming.Velocity,InkSigns.Return,1,.44f);
                incoming.Life=0;
            }
        }
        // Reflection from a scroll or a weapon does not grant a counter.
        int power=ward || precise && Arts.Weapon==InkWeapon.Spear?2:
            Blocking && Arts.Weapon==InkWeapon.Sword?1:0;
        if(power>0){
            shot.Friendly=shot.Returned=true;shot.Owner=sender;shot.Life=3;
            shot.Power=power;
        }
        echoes?.Start(InkEchoes.Kind.Return,chest-shot.Velocity.normalized*.83f,-shot.Velocity,
            InkSigns.Return,precise?3:power>0?2:1,.69f);
        Gather((precise || ward?1:0)+(Blocking?Arts.GuardPetals+(Arts.Weapon==InkWeapon.Hammer?1:0):0));
    }
}

// The invulnerable frames and the displacement use the same local clock.
// The swept collision controller owns all movement, including the final step.
internal sealed class InkDodge {
    internal const float Duration=.32f,Delay=.74f,Range=3.65f;
    internal float Recovery {get;private set;}
    internal float Cooldown {get;private set;}=Delay;
    internal float Age=>Cooldown-Recovery;
    internal Vector3 Origin {get;private set;}
    internal bool Active=>Age<Duration;
    internal bool Invulnerable=>Age<safe;
    internal Vector3 Direction {get;private set;}
    float safe;
    internal void Clear(){Recovery=safe=0;Cooldown=Delay;Direction=Origin=Vector3.zero;}
    internal bool Begin(TravelerVitals body,InkArts arts,Vector3 direction,Vector3 origin=default){
        if(Recovery>0 || !body.PayDodge(arts.EvadeCost))return false;
        direction.y=0;
        Direction=direction.sqrMagnitude>.001f?direction.normalized:Vector3.back;
        Origin=origin;Recovery=Cooldown=arts.Has(1)?.62f:Delay;safe=arts.EvadeTime;
        return true;
    }
    // This only poses a remote avatar. The local player's movement and
    // stamina stay untouched, and a replay has no invulnerability window.
    internal void Mirror(Vector3 feet,Vector3 direction,float age,float distance){
        safe=0;Cooldown=Delay;Recovery=Delay-Clamp(age,0,Duration);
        Direction=direction;Origin=feet-direction*Clamp(distance,0,Range);
    }
    internal void Tick(float dt){Recovery=Max(0,Recovery-dt);}
    static float Offset(float t){
        float f=Clamp01(t/Duration);
        return Range*f*(2-f);
    }
    internal Vector3 Motion(float dt)=>dt<=0 || !Active?Vector3.zero:
        Direction*((Offset(Age+dt)-Offset(Age))/dt);
}

internal sealed partial class InkSigns {
    internal InkGuard defense;
    internal readonly InkDodge dodge=new InkDodge();
}
