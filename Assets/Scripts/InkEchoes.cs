using UnityEngine;
using static UnityEngine.Mathf;

// Record events at the simulation contact, rather than inferring them from
// the selected foe in the next render. The last impact survives duel.Stop().
internal sealed partial class InkEchoes {
    internal enum Kind : byte { Cast, Strike, Return, Leaf, Chime, Shatter, Gale, Hurt, Clear, Lesson, Guard, Pair, Fork, Splash, Surface, Quake, Crack, Reply }
    internal struct Echo {
        internal Kind kind;
        internal InkForm form;
        internal byte weapon;
        internal Vector3 at,axis;
        internal float age,life,span;
        internal int sign,power,serial;
        internal float Phase=>Clamp01(age/life);
    }
    internal readonly Echo[] items=new Echo[40];
    int serial;
    internal int Count {get;private set;}
    internal void Clear()=>Count=0;
    internal void Tick(float dt){
        int saved=0;
        for(int i=0;i<Count;i++){
            var e=items[i];e.age+=dt;
            if(e.age<e.life)items[saved++]=e;
        }
        Count=saved;
    }
    internal void Start(Kind kind,Vector3 point,Vector3 direction,int sign=0,int power=1,float life=.64f,InkForm form=InkForm.None,int weapon=0){
        if(kind==Kind.Strike){
            // Petals that land on the same mask on the same frame share a burst.
            for(int i=Count-1;i>=0 && items[i].age<.035f;i--){
                ref var other=ref items[i];
                if(other.kind!=kind || other.sign!=sign || other.weapon!=weapon || (other.at-point).sqrMagnitude>.25f)continue;
                other.power=Max(other.power,power);
                return;
            }
        }
        if(Count==items.Length){
            System.Array.Copy(items,1,items,0,--Count);
        }
        if(kind==Kind.Guard || kind==Kind.Cast)serial=(serial+1)&63;
        items[Count++]=new Echo{kind=kind,form=form,serial=serial,at=point,
            weapon=(byte)(weapon>0 && weapon<=InkWeapon.Count?weapon:0),axis=direction.sqrMagnitude>.0001f?direction.normalized:Vector3.forward,
            sign=sign,power=power,life=life,span=kind==Kind.Fork?direction.magnitude:0};
    }
    // Normal casts use the scroll ID. Power on a primary is the light beat,
    // heavy tier (4,5,6), or the instant counter (7).
    internal void Cast(Vector3 hand,Vector3 aim,int sign,int power,int weapon=0){
        float duration=sign switch{
            0 when power==7 && weapon!=0=>.47f,
            0=>power<3?.38f:power==3?.57f:.73f,
            InkManual.Bloom=>1.65f,InkSigns.Tide=>1.43f,InkSigns.Dream=>1.55f,
            InkSigns.Crane or InkSigns.Rain or InkSigns.Comet=>1.13f,
            InkSigns.Thunder=>.72f,_=>1.04f
        };
        Start(Kind.Cast,hand,aim,sign,power,duration,weapon:sign==0 && power==7?weapon:0);
    }
}

internal sealed partial class InkSigns {
    internal readonly InkEchoes echoes=new InkEchoes();
}

internal sealed partial class InkDuel {
    InkEchoes echoes;
    void RecordCast(Vector3 hand,Vector3 aim){
        if(echoes==null)return;
        if(Blossomed)echoes.Cast(hand,aim,InkManual.Bloom,Arts.Skill);
        else if(UsedSign>0)echoes.Cast(hand,aim,UsedSign,1);
        else if(Shot)echoes.Cast(hand,aim,0,Countered?7:LitStrike?6:Beat,Arts.Weapon);
    }
    void Impact(Spark shot,Vector3 at){
        if(echoes==null)return;
        int id=shot.Lotus?InkManual.Bloom:shot.Returned?InkSigns.Return:shot.Sign;
        int power=shot.Heavy?(shot.Sign==InkSigns.Ember?6:7):shot.Power;
        // An equipped riposte already has a full-sized Reply. Retain a short
        // point of contact even when the weapon rewards the caster at range.
        int weapon=shot.Heavy && id==0?Arts.Weapon:0;
        echoes.Start(InkEchoes.Kind.Strike,at,shot.Velocity,id,power,weapon!=0?.26f:
            id==InkManual.Bloom?1.26f:shot.Heavy || id==InkSigns.Thunder?.88f:.56f,weapon:weapon);
    }
}
