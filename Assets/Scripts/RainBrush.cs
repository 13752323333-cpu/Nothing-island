using UnityEngine;
using static UnityEngine.Mathf;

// Only the last of the thirteen strokes is in the player's hand. The
// other twelve use exactly the same path and order as the automatic reply.
internal struct RainBrush {
    public const float Settle=1.37f;
    float age;
    public float Distance {get;private set;}
    public float Dry {get;private set;}
    public bool Held {get;private set;}
    public bool Ready=>age>=Settle;
    public bool Done=>Distance>=1;
    public float Ink=>(12f*Min(1,age/Settle)+Distance)/(13*1.014f)+Dry;
    public void Begin(){this=default;Held=true;}
    public void Clock(float dt){
        age+=dt;
        if(Done)Dry+=dt;
    }
    public bool Sweep(float step,bool finish){
        if(!Ready || Done || !Held)return false;
        Distance=finish?1:Clamp01(Distance+Max(0,step));
        return Done;
    }
}

internal sealed partial class RainRitual {
    RainBrush brush;
    bool inkReplay;
    internal bool HomeAnswered=>story.HomeAnswered;
    internal bool HearsClock=>story.Healed;
    public bool ReadingAgain=>inkReplay && Stage==Act.Letter;
    public bool Writing=>brush.Held && Stage==Act.Letter && line==5;
    public bool BrushDone=>Writing && brush.Done;
    public float Sweep=>brush.Distance;
    public float Dry=>brush.Dry;
    public bool ReadAgain(){
        if(!story.Clear || Stage!=Act.Wander)return false;
        Begin(Act.Letter);
        inkReplay=true;line=3;
        return true;
    }
}

public sealed partial class IslandGame {
    float lastInkX;
    bool touchingInk;
    float BrushInput(float dt){
        // A fresh press starts a new drag. Releasing, pausing or dragging
        // back never rubs out a mark that's already on the paper.
        if(!ritual.Writing){touchingInk=false;return 0;}
        bool held=ritual.PageAge>=RainBrush.Settle && dt>0 &&
            Input.GetMouseButton(0);
        float x=Input.mousePosition.x;
        float stride=held && touchingInk && !Input.GetMouseButtonDown(0)?
            Max(0,x-lastInkX)/Max(1,Min(Screen.width*.137f,Screen.height*.237f)):0;
        touchingInk=held;
        lastInkX=x;

        if(Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow))stride=Max(stride,dt*.85f);
        return stride;
    }
}
