using UnityEngine;
using static UnityEngine.Mathf;

// Cosmetic wind-up shared with remote silhouettes. It never queues a cast.
internal sealed class InkHold {
    internal const float FullTime=.48f;
    internal bool Held {get;private set;}
    internal float Fill {get;private set;}
    internal void Cancel(){Held=false;Fill=0;}
    internal void Read(bool down,bool pressed,bool allowed,float dt){
        if(!allowed || !pressed){Cancel();return;}
        if(down){Held=true;Fill=0;}
        if(Held)Fill=Min(1,Fill+dt/FullTime);
    }
}

internal struct InkRhythm {
    internal int Beat {get;private set;}
    float gap;
    internal void Tick(float dt){
        gap=Max(0,gap-dt);
        if(gap<=0)Beat=0;
    }
    internal int Next=>Beat>=3?1:Beat+1;
    internal void Land(int beat){
        Beat=beat;gap=beat==4?.72f:1.12f;
    }
    internal static float Delay(InkArts arts,int beat)=>beat==4?.86f:
        Max(.235f,arts.Delay*(beat==1?.56f:beat==2?.64f:1.04f));
}

internal sealed partial class InkDuel {
    InkRhythm rhythm;
    internal int Beat=>rhythm.Beat;
    internal float Counter {get;private set;}
    internal bool Countered {get;private set;}
    internal bool Crushed {get;private set;}
    void ResetRhythm(){rhythm=default;Counter=impactLeft=0;Crushed=Countered=RiposteHit=false;}
    internal bool RiposteHit {get;private set;}
    internal bool Wounded {get;private set;}
    float impactLeft;
    void MarkContact(){
        float span=Shattered?.078f:RiposteHit?.066f:Perfect?.042f:Crushed?.048f:
            !Connected?0:Arts.Weapon==InkWeapon.Hammer?.043f:Beat==3?.033f:
            Arts.Weapon==InkWeapon.Twins?.012f:.021f;
        impactLeft=Max(impactLeft,span);
    }
    // Integrate just the part of the frame that fits in the hit pause.
    // At 24 and 165 Hz a hammer costs the same amount of real time.
    internal float ContactTime(float dt,bool allow){
        if(!allow || !Active){impactLeft=0;return dt;}
        float slice=Min(impactLeft,dt);
        impactLeft-=slice;
        return dt-.82f*slice;
    }
    void Heavy(Vector3 palm,Vector3 aim,bool counter){
        int power=counter?Arts.Riposte:Max(4,Arts.Arm.Damage(3)+1);
        if(!Emit(palm,aim*38,Target,true,power,sign:counter?0:InkSigns.Ember,heavy:true))return;
        if(!counter){LitStrike=true;blessings.fire=0;}
        if(counter && Arts.Has(11))BindInk(1);
        Countered=counter;Counter=0;Shot=true;
        rhythm.Land(4);
        Fired=counter?(Arts.Weapon==InkWeapon.Twins?.25f:.47f):InkRhythm.Delay(Arts,4);
    }
}

internal sealed partial class InkSigns {
    internal readonly InkHold hold=new InkHold();
    internal InkRhythm rhythm;
    internal int Beat=>rhythm.Beat;
    internal int Palm=>rhythm.Next==2 && Gear.Weapon is 0 or InkWeapon.Twins?1:0;
}
