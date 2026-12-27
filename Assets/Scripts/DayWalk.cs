using UnityEngine;
using static UnityEngine.Mathf;

// A stationary traveller cannot be pushed through a wall by a late worker.
// Yield until the path is clear, then catch up gradually instead of jumping.
internal sealed class DayWalk {
    internal float distance;
    internal bool placed;
    float nextStep;
    bool lifting;
    internal bool Passing=>placed && !lifting && distance>.04f && distance<7.8f;
    internal bool Held {get;private set;}
    internal bool Flying=>lifting;

    internal static bool Crowded(Vector3 q,Vector3 p,float radius){
        var d=q-p;
        return Abs(d.y)<2.27f && d.x*d.x+d.z*d.z<radius*radius;
    }
    static bool Closer(Vector3 a,Vector3 b,Vector3 visitor){
        if(!Crowded(b,visitor,1.32f))return false;
        var d=visitor-a;
        var step=b-a;
        return d.x*step.x+d.z*step.z>0;
    }
    internal void Walk(Islander actor,DayPath road,float target,float wind,HearthMap.House home,
                       bool guest,Vector3 forward,Vector3 player,Vector3? friend,float dt,IslandSound sound){
        var meeting=home.At(new Vector3(1.07f,0,-.181f));
        Vector3 Where(float d){
            if(guest && d<2.63f)return Vector3.Lerp(meeting,road.At(2.63f),d/2.63f);
            return road.Foot(d);
        }
        bool jump=!placed;
        float delta=target-distance;
        float move=jump?target:MoveTowards(distance,target,dt*1.97f);
        var point=Where(move);
        var was=actor.Foot;
        bool Occupied(Vector3 q)=>Crowded(q,player,1.31f) || friend.HasValue && Crowded(q,friend.Value,1.31f);
        Held=false;
        if(jump && wind<=0 && Occupied(point)){
            // Re-entering the island or waiting in a doorway may put a
            // traveller on the exact spot the timetable would have chosen.
            for(int n=1;n<=32;n++){
                float candidate=Clamp(target+(n%2==0?-1:1)*((n+1)/2)*.25f,0,road.Length);
                var alternative=Where(candidate);
                if(Occupied(alternative))continue;
                move=candidate;point=alternative;Held=true;break;
            }
        }else if(!jump && !lifting && (Closer(was,point,player) || friend.HasValue && Closer(was,point,friend.Value))){
            move=distance;point=Where(move);Held=true;
        }
        wind=Max(wind,road.Bypass(move));
        var next=Where(Clamp(move+Sign(delta)*.58f,0,road.Length));
        float speed=jump?0:Abs(move-distance)/Max(.0001f,dt);
        var heading=speed>.025f?next-point:forward;
        heading.y=0;
        heading=heading.sqrMagnitude>.0001f?heading.normalized:forward;
        if(wind>0){
            // Island crossings use the same wind as the traveller. The
            // landing is in the open lane, outside the eaves.
            point+=Vector3.up*(wind*wind*6.8f);
            if(!lifting && !jump)sound?.Play(IslandSound.Fx.Swoop,point,.106f,13,1,1.23f);
            actor.Lift(point,heading,wind);
        }else if(jump || lifting)actor.MoveHome(point,heading);
        else{
            actor.StepTo(point,next,heading,speed,dt);
            nextStep-=Abs(move-distance);
            if(nextStep<=0 && speed>.06f){
                nextStep=.489f*actor.scale;
                if(Crowded(point,player,11))
                    sound?.Play(move<7.4f?IslandSound.Fx.Bamboo:IslandSound.Fx.Grass,point,.052f,10,.19f,.95f/actor.scale);
            }
        }
        lifting=wind>0;
        distance=move;
        placed=true;
    }
}

internal sealed partial class Islander {
    internal void Lift(Vector3 point,Vector3 heading,float amount){
        root.SetPositionAndRotation(point,Quaternion.LookRotation(heading)*Quaternion.Euler(-7*amount,0,4*amount));
        root.localScale=Vector3.one*(scale*(1-Mathf.SmoothStep(0,.986f,Mathf.InverseLerp(.32f,1,amount))));
    }
}
