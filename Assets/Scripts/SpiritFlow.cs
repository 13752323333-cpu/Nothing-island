using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Spirit {
    float swimPhase,buoyancy,signal;
    internal float WaterPhase=>swimPhase;
    // Speed changes only affect the rate. Multiplying absolute game time
    // by speed would pop from the catch to recovery when changing pace.
    void WaterClock(float time,float speed,float vertical,float dt,bool cut){
        if(cut){
            swimPhase=Repeat(time*.41f,1);
            buoyancy=0;
        }else{
            swimPhase=Repeat(swimPhase+dt*Lerp(.327f,.61f,Ease(.14f,5.7f,speed)),1);
            buoyancy=Lerp(buoyancy,Clamp(vertical/3.7f,-1,1),1-Exp(-dt*5.8f));
        }
    }
    static float Pulse(float u,float a,float b,float c,float d)=>Ease(a,b,u)-Ease(c,d,u);
    void Paddle(int side,float amount,float power,ref float shoulder,ref float elbow,
                ref float sweep,ref float palm,ref float wrist){
        float u=Repeat(swimPhase+side*.5f,1);
        // Entry and reach, catch, push past the hip, then an outward
        // recovery led by a high elbow. Half a beat separates the arms.
        float catchWater=Pulse(u,.067f,.299f,.385f,.582f);
        float push=Pulse(u,.096f,.535f,.592f,.982f);
        float lead=Pulse(u,.501f,.709f,.74f,.987f);
        float follow=Pulse(u,.567f,.771f,.82f,.998f);
        float spread=Pulse(u,.06f,.306f,.39f,.54f)+1.52f*lead;
        float floatArm=2*PI*u;
        float scull=24+13*Sin(floatArm);
        shoulder=Lerp(shoulder,Lerp(scull,131-146*push,power),amount);
        elbow=Lerp(elbow,Lerp(43+11*Cos(floatArm),14+43*catchWater+57*lead,power),amount);
        sweep=Lerp(sweep,Lerp(21-15*Cos(floatArm),5+23*spread,power),amount);
        palm=Lerp(palm,Lerp(6*Cos(floatArm-.74f),-7+17*catchWater+11*follow,power),amount);
        wrist=Lerp(wrist,Lerp(6*Sin(floatArm-.73f),6-13*catchWater+7*follow,power),amount);
    }

    // An open greeting lasts about a second. The elbow first frames
    // the hand, the wrist makes two smaller arcs, then the fingers settle.
    void Answer(int side,float factor,float breath,ref float shoulder,ref float elbow,
                ref float spread,ref float palm,ref float wrist){
        float arc=2*PI*(signal-.106f)*1.61f;
        float wave=Sin(arc);
        float lead=Sin(arc+.47f),trail=Sin(arc-.62f);
        float show=Pulse(signal,.124f,.328f,1.12f,1.89f);
        float fold=Sin(PI*factor);
        bool front=side==0;
        shoulder=Lerp(shoulder,front?58+2*breath+5*show:-12,factor);
        elbow=Lerp(elbow,front?59+show*(6*wave+6):22,factor)+fold*(front?17:3);
        spread=Lerp(spread,front?14+show*(5+7*lead):6,factor);
        palm=Lerp(palm,front?7-6*wave*show:0,factor);
        wrist=Lerp(wrist,front?13*trail*show+1:1,factor);
    }
}
