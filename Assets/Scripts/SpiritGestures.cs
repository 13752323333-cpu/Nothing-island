using UnityEngine;

// Local acting layer. No root motion, random state, allocations or input polling.
// The existing controller owns ground contact, sitting, ringing and swimming.
public sealed class SpiritGestures {
    public enum Gesture { Listen, CatchLight, Stretch, DriftLeaf, Wonder, Bow }
    public struct Arm {
        public float lift,fold,spread,palm,roll;
        public void Add(float w,float a,float b,float c,float d,float e){
            lift+=a*w;fold+=b*w;spread+=c*w;palm+=d*w;roll+=e*w;
        }
    }
    public struct Pose {
        public Arm left,right;
        public float yaw,pitch,lean,close,smile,focus,attention,wing,curiosity;
    }
    float still,weight,velocity,effort,updraft;
    float seatedTime,flightTime,groundTime;
    bool wasStill,started,first;
    readonly bool alternate;
    public SpiritGestures(bool alternate=false){this.alternate=alternate;}
    Gesture action;
    int next;
    bool queued;
    Gesture cue;
    public void Cue(Gesture gesture){cue=gesture;queued=true;}

    static float Ease(float t,float start,float end) =>
        Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,t));
    static float Hold(float t,float a,float b,float c,float d) =>
        Ease(t,a,b)-Ease(t,c,d);
    static float Lag(float value,float target,float dt,float rate) =>
        Mathf.Lerp(target,value,Mathf.Exp(-dt*rate));

    static void Act(ref Pose pose,Gesture gesture,float t,float strength){
        // Let the eyes lead and the hands settle last.
        float see=strength*Hold(t,.10f,.68f,2.46f,3.24f);
        float body=strength*Hold(t,.22f,1.15f,2.18f,3.26f);
        float hand=strength*Hold(t,.43f,1.27f,2.32f,3.49f);
        float trail=strength*Hold(t,.61f,1.59f,2.47f,3.62f);
        float beat=Mathf.Sin(t*5.4f);
        pose.attention=see;
        switch(gesture){
        case Gesture.Listen:
            pose.focus=-see;pose.yaw=-15*see;pose.lean=10*body;pose.pitch=4*body;
            pose.left.Add(hand,26,105,22,-8,20);
            pose.right.Add(body,-8,4,6,7,-3);
            pose.wing=-8*body;
            break;
        case Gesture.CatchLight:
            pose.focus=see;pose.yaw=10*see;pose.pitch=7*see-13*trail;
            pose.lean=-5*body;pose.smile=trail;
            pose.right.Add(hand,50,56,20,0,0);
            pose.right.Add(trail,0,-7,0,-21+4*beat,16);
            pose.left.Add(trail,29,36,4,-12,-8);
            break;
        case Gesture.Stretch:
            pose.pitch=11*body;pose.lean=5*hand;pose.wing=13*body;
            pose.close=strength*Hold(t,.8f,1.03f,1.97f,2.28f);
            pose.left.Add(body,36,7,79,-9,15);
            pose.right.Add(hand,41,6,85,-12,22);
            break;
        case Gesture.DriftLeaf:
            pose.focus=-see+1.54f*trail;pose.yaw=-17*see+27*trail;
            pose.lean=6*body-11*trail;pose.pitch=6*body-10*trail;
            pose.left.Add(body,27,22,49,3,0);
            pose.left.Add(trail,4,9,-6,-16,24*beat);
            pose.right.Add(hand,-9,4,12,6,4);
            break;
        case Gesture.Wonder:
            pose.pitch=14*body;pose.smile=hand;pose.lean=-4*trail;
            pose.left.Add(hand,39,46,14,-16,-13);
            pose.right.Add(trail,40,49,14,-28,10);
            pose.wing=8*hand;
            break;
        case Gesture.Bow:
            pose.pitch=-16*body+4*trail;pose.lean=-4*body;pose.smile=trail;
            pose.close=strength*Hold(t,.68f,.92f,1.98f,2.19f);
            pose.right.Add(hand,36,84,5,-16,8);
            pose.left.Add(body,-12,6,11,6,8);
            pose.wing=-10*body;
            break;
        }
    }

    public Pose Step(float dt,bool cut,float speed,float vertical,float bank,float skimWeight,float lift,
                     float swim,float sit,float greet,float impact,float time){
        Pose p=default;
        if(cut){
            weight=still=velocity=effort=updraft=seatedTime=flightTime=groundTime=0;
            wasStill=false;first=true;velocity=speed;dt=0;next=alternate?4:0;
        }
        float free=(1-swim)*(1-sit)*(1-greet)*(1-impact);
        bool calm=speed<.075f && lift<.03f && free>.985f && Mathf.Abs(bank)<.16f;
        // Fade the old phrase on an interruption. Short stops never restart it.
        if(!calm||queued||still>5.6f){
            weight=Mathf.Max(0,weight-3.35f*dt);
            wasStill=false;
        }
        if(calm && weight<=0 && !wasStill){
            action=queued?cue:(Gesture)next;
            started=queued;
            still=queued?0:first&&alternate?-2.13f:-.96f;
            first=false;
            queued=false;wasStill=true;
        }
        if(wasStill)weight=Mathf.Min(1,weight+3.5f*dt);
        still+=dt;
        if(wasStill&&!started&&still>=.4f){next=(next+1)%6;started=true;}
        Act(ref p,action,still,Mathf.SmoothStep(0,1,weight)*free);

        // Speed is already filtered by the motor. Compare it to a delayed
        // copy for a bounded push and a separate settling gesture on braking.
        velocity=Lag(velocity,speed,dt,6.4f);
        effort=Lag(effort,Mathf.Clamp((speed-velocity)/1.7f,-1,1),dt,13);
        updraft=Lag(updraft,Mathf.Clamp(vertical/4.5f,-1,1),dt,7);
        float drive=free*Mathf.Clamp01(skimWeight+lift+Mathf.Abs(effort));
        float push=drive*Mathf.Max(effort,0),brake=drive*Mathf.Max(-effort,0);
        float corner=bank*drive;
        p.pitch+=4*push-6*brake+lift*free*updraft*6;
        p.lean-=3.2f*corner;
        p.wing+=10*brake-4*push;
        // A lift of the brows on release, a smile on acceleration and
        // a short narrowing of the eyes into the wind. No footfall clock.
        p.smile+=.41f*push+.23f*brake;
        p.curiosity=.63f*brake+.37f*push+.34f*Mathf.Abs(corner)+.36f*p.attention;
        p.close=Mathf.Max(p.close,.126f*push+.067f*Mathf.Abs(corner));
        float skimSpeed=skimWeight*Ease(speed,.48f,2.8f)*free;
        float fly=lift*free;
        groundTime=skimSpeed>.1f?Mathf.Repeat(groundTime+dt,6.8f):0;
        flightTime=fly>.1f?Mathf.Repeat(flightTime+dt,5.6f):0;
        float skim=skimSpeed*Hold(groundTime,.85f,1.77f,2.89f,3.98f);
        float glance=skimSpeed*Hold(groundTime,3.98f,4.6f,5.04f,5.9f);
        p.curiosity+=.27f*glance;p.smile+=.14f*skim;
        p.left.Add(skim,5,7,35,8,-18);
        p.focus+=glance-.64f*skim;p.yaw+=10*glance-6*skim;p.pitch-=4*skim;
        float coast=fly*Hold(flightTime,.44f,1.52f,3.7f,5.2f);
        p.wing+=3*coast;
        for(int i=0;i<2;i++){
            float s=i*2-1;
            float outside=Mathf.Max(0,-s*corner),inside=Mathf.Max(0,s*corner);
            float feather=fly*Mathf.Sin(time*2.22f+.84f*s);
            Arm arm=i==0?p.left:p.right;
            arm.Add(push,-14,6,7,-12,0);
            arm.Add(brake,18,14,14,9,9);
            arm.Add(outside,8,3,20,0,-15);
            arm.Add(inside,-9,10,-3,0,9);
            arm.Add(coast,5+s*5,-4,25,-9,0);
            arm.Add(feather,1,2,3,7,9);
            arm.Add(fly*updraft,-10,0,6,5,0);
            if(i==0)p.left=arm;else p.right=arm;
        }
        seatedTime=sit>.5f?Mathf.Repeat(seatedTime+dt,10):0;
        float drowse=sit*Hold(seatedTime,2,3.5f,6.1f,7.8f);
        p.close=Mathf.Max(p.close,drowse);p.pitch-=8*drowse;p.lean+=6*drowse;
        return p;
    }
}
