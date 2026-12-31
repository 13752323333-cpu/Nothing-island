using UnityEngine;
using static UnityEngine.Mathf;

// A bounded storm corridor lends lift to anyone carrying the letter. It
// doesn't grant the redwood ability or release a mount above the height cap.
internal static class BellStorm {
    internal static Vector3 Gate(Vector3 p,int index)=>RainRitual.Start(p)+(index switch{
        -1=>new Vector3(0,-11,-119),
        0=>new Vector3(-3,-10,-91),
        1=>new Vector3(9,4,-56),
        2=>new Vector3(-3,1,-23),
        _=>Vector3.back*4
    });
    internal static bool Cross(Vector3 p,Vector3 next,int gate){
        var q=Gate(p,gate);
        var d=next-p;
        float t=Clamp01(Vector3.Dot(q-p,d)/Max(.00001f,d.sqrMagnitude));
        return (p+d*t-q).sqrMagnitude<=5.5f*5.5f;
    }
}
public sealed partial class IslandGame {
    int stormStep=-1;
    bool InStorm=>stormStep>=0 && aloft;
    void StartStorm(){
        stormStep=0;bellLanding=false;ClearSky();
        p=motor.Reset(BellStorm.Gate(p,-1),false);
        up=travelSpeed=face=yaw=opening=0;velocity=Vector3.zero;
        grounded=false;pitch=-3;
        CloseSound(IslandSound.Fx.Thunder,.37f,.84f);
        Say("墨风暴    ·    穿过三道风环    ·    空格升高，Shift 降低，Q 冲刺");
    }
    void SailStorm(Vector3 move,bool rise,bool sink,float dt){
        var target=BellStorm.Gate(p,stormStep);
        bool rush=TravelKey(KeyCode.Q);
        move.y=(rise?1:0)-(sink?1:0);
        var wind=Vector3.right*(Sin(windClock*1.67f)*2.8f);
        // A small amount of magnetic steering inside a ring, never while idle.
        var offset=target-p;
        float d=offset.magnitude;
        if(move.sqrMagnitude>.01f && Vector3.Dot(move,offset.normalized)>.3f)
            move=Vector3.Lerp(move,offset.normalized,.68f*InverseLerp(30,6,d));
        velocity=Vector3.MoveTowards(velocity,wind+Vector3.ClampMagnitude(move,1)*
            (rush?(FlightRules.Star(rain)?44:31):17),dt*55);
        var prior=p;
        p=motor.Displace(velocity*dt);
        travelSpeed=velocity.magnitude;
        if(move.sqrMagnitude>.01f)face=LerpAngle(face,Atan2(move.x,move.z)*Rad2Deg,1-Exp(-dt*9));
        if(BellStorm.Cross(prior,p,stormStep)){
            GlowBreak(target,stormStep);
            CloseSound(IslandSound.Fx.Swoop,.26f,1+stormStep*.17f);
            if(++stormStep>=3){
                stormStep=-1;bellLanding=true;
                p=motor.Reset(RainRitual.Start(p)+Vector3.back*4,false);
                velocity=Vector3.zero;up=travelSpeed=0;grounded=true;FaceBell();
                Say("风暴已破    ·    E 听红绳里的声音");
            }else Say("风弦  "+stormStep+" / 3    ·    "+(stormStep==1?"升向右上方":"降向左前方"));
        }else if(d>82 || p.y<143 || p.y>272){
            p=motor.Reset(BellStorm.Gate(p,stormStep-1),false);
            velocity=Vector3.zero;face=yaw=0;
            Say("风送你回到了上一道光环");
        }
    }
}
