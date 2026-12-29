using UnityEngine;
using static UnityEngine.Mathf;

// A distinct right press must start in the world. Queue its release through
// the end of a light stroke, never through a menu, retreat or interrupted cast.
internal sealed class InkHold {
    internal const float FullTime=1.05f;
    internal bool Held {get;private set;}
    internal float Fill {get;private set;}
    float buffer;
    internal bool Ready=>!Held && buffer>0;
    internal void Cancel(){Held=false;Fill=buffer=0;}
    internal void Read(bool down,bool pressed,bool allowed,float dt){
        if(!allowed){Cancel();return;}
        buffer=Max(0,buffer-dt);
        if(down){Held=true;buffer=Fill=0;}
        if(!Held)return;
        Fill=Min(1,Fill+dt/FullTime);
        if(!pressed){Held=false;buffer=.38f;}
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
        Max(.32f,arts.Delay*(beat==1?.56f:beat==2?.64f:1.04f));
    internal static int HeavyPower(float held)=>held>=1?4:held>=.48f?3:2;
}

internal sealed partial class InkDuel {
    InkRhythm rhythm;
    internal int Beat=>rhythm.Beat;
    internal float Counter {get;private set;}
    internal bool Countered {get;private set;}
    internal bool Crushed {get;private set;}
    void ResetRhythm(){rhythm=default;Counter=0;Crushed=Countered=false;}
    void Heavy(Vector3 palm,Vector3 aim,float charge){
        bool counter=Counter>0;
        bool lit=blessings.fire>0 && !counter;
        bool draw=!counter && !lit && charge>=1 && Petals>0;
        int power=counter?6:lit?4:InkRhythm.HeavyPower(charge)+(draw?1:0);
        if(!Emit(palm,aim*35,Target,true,power,sign:lit?InkSigns.Ember:0,heavy:true))return;
        if(lit){LitStrike=true;blessings.fire=0;}
        if(draw)Petals--;
        Countered=counter;Counter=0;Shot=true;
        rhythm.Land(4);
        Fired=counter?.47f:InkRhythm.Delay(Arts,4);
    }
}

internal sealed partial class InkSigns {
    internal readonly InkHold hold=new InkHold();
    internal InkRhythm rhythm;
    internal int Beat=>rhythm.Beat;
    internal int Palm=>rhythm.Next==2?1:0;
}
