using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class InkDuel {
    internal const int Roaming=8;
    internal InkArts Arts {get;private set;}
    internal int Petals {get;private set;}
    internal int Mood {get;private set;}=-1;
    internal bool Wild=>Chapter==Roaming;
    internal bool Fan=>Sky || Wild && Mood==InkMood.Anger;
    internal bool Ready=>Arts.CanBloom && Petals>=Arts.Petals;
    internal bool Blossomed {get;private set;}
    internal float Lull {get;private set;}
    internal float Bloom {get;private set;}
    int strokes,layers;

    // Only the detached mask is a target. Keep it near the place the ink
    // lifted from, so a swimming or flying animal can leave the fight safely.
    internal Vector3 Opening(int i)=>Age>.84f?Foes[i].Position:PerchAt(i,1.12f);
    Vector3 LiftInk(int i,float side,float t){
        float rise=SmoothStep(0,1,t/.84f);
        float beat=t*(Mood==InkMood.Fear?2.72f:1.14f)+2*i;
        float step=Mood==InkMood.Fear?1.68f:.61f;
        float span=Count==3?3.14f:2.46f;
        float lift=Chapter==0?1.76f:2.13f;
        if(i==0 && Count==3)lift+=.77f;
        var motion=right*(side*span+Sin(beat)*step)
            +Vector3.up*(lift+.41f*Sin(beat*1.47f))
            +forward*(1.52f+.54f*Cos(beat));
        var point=Origin+Vector3.up*.24f+motion*rise;
        // Only solid scenery stops a knot. Never collide with or reposition
        // the animal itself, even if its moving hull is directly in front.
        var ray=point-previous;
        float distance=ray.magnitude;
        if(distance>2 && Physics.SphereCast(previous,.45f,ray/distance,out var hit,distance,
            1<<IslandContact.Layer,QueryTriggerInteraction.Ignore)){
            // Over a nearby rock the two side knots need room to flank
            // the centre. Try a higher line before drawing one in close.
            if(side!=0 && rise>.82f){
                var over=ray+Vector3.up*1.08f;
                if(!Physics.SphereCast(previous,.39f,over.normalized,out _,over.magnitude,
                    1<<IslandContact.Layer,QueryTriggerInteraction.Ignore))return previous+over;
            }
            var clear=previous+ray.normalized*Max(1.65f,hit.distance-.32f);
            clear.y=Max(clear.y,previous.y+.72f);
            return clear;
        }
        return point;
    }

    internal bool InDanger(Vector3 position){
        if(!Active || Retry>0)return false;
        if(Lull<=0)for(int i=0;i<Count;i++)
            if(Foes[i].Hearts>0 && Foes[i].Charging)return true;
        // Keep the prompt through the actual parry window. A missed dart
        // travelling away from the player should no longer light the F key.
        var chest=position+Vector3.up;
        if(Frost>0)return false;
        foreach(var dart in Sparks){
            if(dart.Friendly || dart.Life<=0)continue;
            var delta=chest-dart.At;
            float time=Vector3.Dot(delta,dart.Velocity)/Max(.001f,dart.Velocity.sqrMagnitude);
            if(time>=0 && time<=1.12f && (delta-dart.Velocity*time).sqrMagnitude<2.25f)return true;
        }
        return false;
    }
    void Gather(int petals)=>Petals=Min(Arts.Petals,Petals+petals);
    int NextOpen(int after){
        for(int j=1;j<Count;j++){
            int i=(after+j)%Count;
            if(i==0 && Protected || Foes[i].Hearts==0)continue;
            return i;
        }
        return after;
    }
    void Sing(Vector3 chest,Vector3 aim){
        int next=strokes+1;
        int beat=rhythm.Next;
        int power=Arts.Arm.Damage(beat);
        if(Arts.Has(2) && next%4==0)power=Max(5,power);
        if(!Emit(chest,aim*Arts.Arm.Speed,Target,true,power,finish:beat==3))return;
        int extra=InkWeapon.Extra(Arts.Weapon,beat);
        int at=Target;
        for(int i=0;i<extra;i++){
            at=NextOpen(at);
            Emit(chest,aim*6+right*(i==0?-9:9)+Vector3.up*4,at,true,
                Arts.Weapon==InkWeapon.Bow?2:1,swing:true);
        }
        strokes=next;
        if(Arts.Has(1) && strokes%2==0)
            Emit(chest,right*8+Vector3.up*4,NextOpen(Target),true,1,false,true);
        rhythm.Land(beat);Shot=true;Fired=InkRhythm.Delay(Arts,beat);
    }
    void FinishStrike(int target){
        int weapon=Arts.Weapon;
        if(weapon==InkWeapon.Staff)Gather(1);
        if(weapon is InkWeapon.Sword or InkWeapon.Spear or InkWeapon.Hammer)
            Interrupt(Foes[target]);
        if(weapon!=InkWeapon.Hammer)return;
        bool sealedCore=Protected;
        for(int i=0;i<Count;i++){
            if(i==target || i==0 && sealedCore || Foes[i].Hearts<=0)continue;
            Foes[i].Hearts--;Foes[i].Flash=.28f;
            echoes?.Start(InkEchoes.Kind.Strike,Foes[i].Position,
                Foes[i].Position-Foes[target].Position,0,3,.56f);
        }
    }
    void Release(Vector3 chest,Vector3 aim){
        int skill=Arts.Skill;
        // A mist screen can reuse enemy bolts, but only clear them on success.
        int count=Arts.Volley;
        int open=0;
        foreach(var dart in Sparks)if(dart.Life<=0 || skill==1 && !dart.Friendly)open++;
        if(open<count)return;
        if(skill==1)for(int i=0;i<Sparks.Length;i++)
            if(!Sparks[i].Friendly)Sparks[i].Life=0;
        Petals=0;Blossomed=true;Bloom=.84f;Fired=Max(Fired,.28f);
        if(Arts.Has(5))Hearts=Min(Arts.Hearts,Hearts+2);
        if(skill==1)RaiseGuard(2.4f);
        if(skill==3)Lull=Max(3.5f,Lull);
        int at=Target;
        for(int i=0;i<count;i++){
            float angle=i*PI*2/count;
            var drift=aim*4+right*(Cos(angle)*8)+Vector3.up*(5+Sin(angle)*7);
            Emit(chest,drift,at,true,i==0?3:1,true,skill!=0);
            at=NextOpen(at);
        }
    }
}
