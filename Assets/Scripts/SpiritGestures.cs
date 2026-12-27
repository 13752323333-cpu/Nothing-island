using UnityEngine;

// Local acting layer. No root motion, random state, allocations or input polling.
// The existing controller owns ground contact, sitting, ringing and swimming.
public sealed class SpiritGestures {
    public enum Gesture { Listen, CatchLight, Stretch, DriftLeaf, Wonder, Bow }
    public struct Arm {
        public float lift,fold,spread,palm,roll,turn,open,across;
        // Rotate the palm about the forearm, uncurl the fingers and draw
        // the forearm across the chest independently of the elbow bend.
        public void Add(float w,float a,float b,float c,float d,float e,
                        float supinate=0,float unfurl=0,float inward=0){
            lift+=a*w;fold+=b*w;spread+=c*w;palm+=d*w;roll+=e*w;
            turn+=supinate*w;open+=unfurl*w;across+=inward*w;
        }
    }
    public struct Pose {
        public Arm left,right;
        public float yaw,pitch,lean,close,smile,focus,attention,wing,curiosity;
        public float twist,bend,sway;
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

    void Act(ref Pose pose,Gesture gesture,float t,float strength){
        // Eyes, rib cage, elbow and wrist arrive on successive beats.
        // The first hand has already begun to settle when the second opens.
        float see=strength*Hold(t,.08f,.72f,2.4f,3.28f);
        float body=strength*Hold(t,.18f,1.22f,2.21f,3.48f);
        float hand=strength*Hold(t,.36f,1.39f,2.39f,3.63f);
        float trail=strength*Hold(t,.58f,1.65f,2.54f,3.81f);
        float lift=strength*Hold(t,.31f,.89f,1.02f,1.72f);
        float fall=strength*Hold(t,2.25f,2.91f,3.02f,3.83f);
        float ripple=Mathf.Sin((t-1.34f)*3.45f);
        float turn=alternate?.75f:.87f;
        pose.attention=see;
        switch(gesture){
        case Gesture.Listen:
            pose.focus=-.87f*see;pose.yaw=-13*see;pose.lean=7.5f*body;pose.pitch=3*body;
            pose.twist=-6*body;pose.bend=3*body;pose.sway=body;
            pose.left.Add(hand,49,95,7,-5,4,24,.82f);
            pose.left.Add(lift,0,-11,5,-5,0);
            pose.left.Add(trail,3,3,-2,4,3,5,0,13);
            pose.right.Add(body,-9,7,5,4,-3);
            pose.wing=-6*body;
            break;
        case Gesture.CatchLight:
            pose.focus=.81f*see;pose.yaw=9*see;pose.pitch=6*see-14*trail;
            pose.lean=-4*body;pose.smile=trail;
            pose.twist=6*body;pose.bend=3*trail;pose.sway=-body;
            pose.right.Add(hand,49,44,4,-8,4,58,.68f);
            pose.right.Add(trail,0,-5,-3,3+2*ripple,3,18,.2f,34);
            pose.left.Add(trail,33,46,1,-8,0,58,.53f,35);
            pose.right.Add(lift,-5,11,5,-5,0);
            break;
        case Gesture.Stretch:
            pose.pitch=9*body;pose.lean=6*hand;pose.wing=8*body;
            pose.bend=-5*body;pose.sway=.82f*body;pose.twist=4*trail;
            pose.close=strength*Hold(t,.76f,1.12f,1.99f,2.43f);
            pose.left.Add(body,16,10,29,-2,4,16,.68f);
            pose.right.Add(hand,21,9,alternate?37:43,-3,6,21,.82f);
            pose.right.Add(trail,-3,3,2,2,-4,9);
            pose.left.Add(lift,6,4,0,-5,-6);
            pose.right.Add(fall,4,5,0,-4,4);
            break;
        case Gesture.DriftLeaf:
            pose.focus=-see+1.61f*trail;pose.yaw=-15*see+24*trail;
            pose.lean=5*body-10*trail;pose.pitch=7*body-10*trail;
            pose.twist=-7*body+12*trail;pose.sway=body-1.66f*trail;
            pose.left.Add(body,31,24,27,-4,5,26,.72f);
            pose.left.Add(trail,11,3,-16,-5,5*ripple,13,.18f,17);
            pose.right.Add(hand,-9,4,10,5,4);
            break;
        case Gesture.Wonder:
            pose.pitch=11*body;pose.smile=hand;pose.lean=-4*trail;
            pose.bend=-3*body;pose.twist=-3*body;pose.sway=-.45f*hand;
            pose.left.Add(hand,35,70,4,-5,-4,32,.48f,44);
            pose.right.Add(trail,30,68,2,-6,2,35,.62f,43);
            pose.left.Add(lift,4,-9,5,-5,0);
            pose.wing=6*hand;
            break;
        case Gesture.Bow:
            pose.pitch=-11*body+4*trail;pose.lean=-3*body;pose.smile=trail;
            pose.bend=11*body;pose.twist=-4*body;pose.sway=-.52f*body;
            pose.close=strength*Hold(t,.64f,.97f,2.03f,2.44f);
            pose.right.Add(hand,37,75,3,-6,1,-11,.52f,52);
            pose.left.Add(body,-8,4,10,3,3,9,.43f);
            pose.wing=-8*body;
            break;
        }
        pose.left.Add(fall,0,4,4,-4,-4);
        pose.right.Add(fall,0,3,3,-3,-2);
        pose.sway*=turn;
        pose.lean*=turn;
    }

    public Pose Step(float dt,bool cut,float speed,float vertical,float bank,float skimWeight,float lift,
                     float swim,float sit,float greet,float impact,float time,bool casting=false){
        Pose p=default;
        if(cut){
            weight=still=velocity=effort=updraft=seatedTime=flightTime=groundTime=0;
            wasStill=false;first=true;velocity=speed;dt=0;next=alternate?4:0;
        }
        float free=(1-swim)*(1-sit)*(1-greet)*(1-impact);
        bool calm=!casting && speed<.075f && lift<.03f && free>.985f && Mathf.Abs(bank)<.16f;
        // Fade the old phrase on an interruption. Short stops never restart it.
        if(!calm||queued||still>5.6f){
            weight=Mathf.Max(0,weight-(casting?7:2.5f)*dt);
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
        float quiet=Mathf.SmoothStep(0,1,weight)*free;
        float phrase=still*.90f;
        Act(ref p,action,phrase,quiet);

        // Between gestures the weight drifts onto one side. The chest
        // turns first, then the hands float out and settle on the exhale.
        float rest=quiet*(1-Hold(phrase,.02f,.58f,3.24f,3.86f));
        float shift=rest*Mathf.Sin(time*1.37f);
        float inhale=rest*(.5f+.5f*Mathf.Sin(time*2.13f-.58f));
        p.sway+=.65f*shift;p.twist+=3*shift;p.lean-=1.7f*shift;
        p.bend-=1.7f*inhale;p.wing+=5*inhale;
        p.left.Add(inhale,4,6,6,-5,6,9,.08f);
        p.right.Add(inhale,2,5,5,-4,3,7,.06f);
        p.left.Add(shift,5,-2,2,-3,2);
        p.right.Add(shift,-5,2,-2,3,-2);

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
        p.left.Add(skim,6,4,12,3,-5,10,.56f);
        p.twist+=2.7f*skim+2.3f*corner;
        p.bend+=1.9f*push-2.7f*brake;
        p.focus+=glance-.64f*skim;p.yaw+=10*glance-6*skim;p.pitch-=4*skim;
        float coast=fly*Hold(flightTime,.38f,1.98f,3.46f,5.48f);
        p.wing+=6*coast;
        for(int i=0;i<2;i++){
            float s=i*2-1;
            float outside=Mathf.Max(0,-s*corner),inside=Mathf.Max(0,s*corner);
            float feather=fly*Mathf.Sin(time*1.8f+.68f*s);
            Arm arm=i==0?p.left:p.right;
            arm.Add(push,-5,3,3,-4,2,5,.38f);
            arm.Add(brake,7,7,5,3,3,9,.24f);
            arm.Add(outside,4,3,8,-2,-4,7,.52f);
            arm.Add(inside,-4,4,-2,0,3);
            arm.Add(coast,2+s*3,-1,8+s*2,-2,1,9,.38f);
            arm.Add(feather,3,2,2,2,3);
            arm.Add(fly*updraft,-4,0,3,2,0);
            if(i==0)p.left=arm;else p.right=arm;
        }
        seatedTime=sit>.5f?Mathf.Repeat(seatedTime+dt,10):0;
        float drowse=sit*Hold(seatedTime,2,3.5f,6.1f,7.8f);
        p.close=Mathf.Max(p.close,drowse);p.pitch-=7*drowse;p.lean+=7*drowse;
        p.bend+=4*drowse;p.twist-=3*drowse;
        return p;
    }
}
