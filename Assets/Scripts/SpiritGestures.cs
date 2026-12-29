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
        // Separate the initial look, the weight transfer, reach and
        // contact. The hand can pause on the object while the supporting
        // shoulder is already beginning to lower.
        float Beat(float a,float b,float c,float d)=>strength*Hold(t,a,b,c,d);
        float see=Beat(.034f,.612f,2.53f,3.31f);
        float body=Beat(.176f,1.184f,2.113f,3.46f);
        float hand=Beat(.268f,1.452f,2.319f,3.66f);
        float trail=Beat(.52f,1.675f,2.56f,3.827f);
        float lift=Beat(.24f,.81f,1.023f,1.754f);
        float fall=Beat(2.15f,2.876f,3.067f,3.767f);
        float motion=Mathf.Sin((t-1.34f)*3.45f);
        float turn=alternate?.76f:.9f;
        float prepare=Beat(.038f,.316f,.35f,.877f);
        pose.attention=see;
        switch(gesture){
            case Gesture.Listen:{
                // The near ear tips toward the palm. The opposite arm
                // travels a little behind the hip to balance the lean.
                float near=Beat(.36f,1.508f,2.387f,3.684f);
                float listen=Beat(1.41f,1.89f,2.33f,2.79f);
                pose.focus=-.91f*see+.42f*listen;pose.yaw=-17*see+5*listen;
                pose.lean=9.2f*body;pose.pitch=3*body+2.4f*listen;
                pose.twist=-8*body;pose.bend=4.5f*body;pose.sway=1.36f*body;
                pose.left.Add(near,88,79,8,-6,7,32,.71f);
                pose.left.Add(lift,-7,-12,9,-6,0);
                pose.left.Add(trail,2,4,-3,1,2,4,.17f,7);
                pose.left.Add(listen,2,-3,-1,1,1);
                pose.right.Add(body,-16,12,8,4,-3);
                pose.wing=-8*body;
                break;
            }
            case Gesture.CatchLight:{
                float collect=Beat(.54f,1.21f,1.51f,2.072f);
                float open=Beat(1.402f,2.202f,2.461f,3.22f);
                pose.focus=.86f*see-.73f*collect;pose.yaw=11*see-10*collect;
                pose.pitch=5*see-16*trail+14*open;pose.lean=-5*body;
                pose.smile=trail;pose.twist=8*body-6*collect;
                pose.bend=6*trail-4*open;pose.sway=-body;
                pose.right.Add(hand,57,41,6,-7,2,59,.36f,16);
                pose.left.Add(trail,47,52,-3,-5,0,53,.41f,27);
                pose.right.Add(collect,-13,13,-7,3,3,11,-.16f,14);
                pose.left.Add(collect,-9,8,-5,2,-3,8,-.14f,8);
                pose.right.Add(open,15,-19,8,4+2*motion,3,13,.57f,-9);
                pose.left.Add(open,3,-13,4,-5,-3,10,.37f,-7);
                break;
            }
            case Gesture.Stretch:{
                float yawn=Beat(.113f,1.666f,2.05f,3.72f);
                float reach=Beat(.271f,1.733f,2.16f,3.79f);
                float spread=Beat(.42f,1.1f,1.13f,1.81f)+.96f*fall;
                pose.pitch=13*body;pose.lean=7*hand-3*fall;
                pose.wing=12*body-5*prepare;pose.bend=-6*body;
                pose.sway=1.15f*body;pose.twist=6*trail;
                pose.close=Beat(.67f,1.12f,1.99f,2.46f);
                pose.left.Add(yawn,126,4,9,-3,3,31,.86f);
                pose.right.Add(reach,alternate?119:137,-1,12,-4,6,28,.97f);
                pose.left.Add(spread,-5,16,24,-2,-2);
                pose.right.Add(spread,-5,18,22,-1,-4);
                break;
            }
            case Gesture.DriftLeaf:{
                // The gaze crosses first, the elbow extends, then the
                // palm rotates inward to track the passing leaf.
                float chase=Beat(.91f,2.243f,2.45f,3.43f);
                float letGo=Beat(1.83f,2.57f,2.831f,3.55f);
                pose.focus=-see+1.81f*chase;pose.yaw=-18*see+31*chase;
                pose.lean=7*body-12*chase;pose.pitch=9*body-13*trail+5*letGo;
                pose.twist=-12*body+23*chase;pose.sway=body-2*chase;
                pose.left.Add(body,55,24,23,-4,5,26,.61f);
                pose.left.Add(chase,28,-14,-28,-3,5*motion,22,.28f,26);
                pose.left.Add(letGo,-7,3,3,7,3);
                pose.right.Add(hand,-17,9,14,5,4);
                pose.right.Add(chase,19,5,-2,1,2);
                break;
            }
            case Gesture.Wonder:{
                float blink=Beat(.275f,.491f,.51f,.746f);
                float peek=Beat(1.694f,1.96f,2.155f,2.72f);
                pose.pitch=14*body-7*peek;pose.smile=hand;pose.lean=-6*trail;
                pose.close=.68f*blink;pose.bend=-4*body+4*peek;
                pose.twist=-5*body;pose.sway=-.56f*hand;
                pose.left.Add(hand,63,74,4,-6,-3,25,.43f,31);
                pose.right.Add(trail,58,69,5,-7,1,29,.62f,31);
                pose.left.Add(lift,4,-9,6,-6,0);
                pose.right.Add(peek,4,1,3,0,3,6,.25f);
                pose.wing=9*hand;
                break;
            }
            case Gesture.Bow:{
                float bend=Beat(.419f,1.49f,1.975f,3.162f);
                pose.pitch=-17*bend+4*trail;pose.lean=-3*body;pose.smile=trail;
                pose.bend=22*bend;pose.twist=-4*body;pose.sway=-.56f*body;
                pose.close=Beat(.727f,1.105f,1.924f,2.488f);
                pose.right.Add(hand,32,78,3,-5,1,-14,.65f,51);
                pose.right.Add(bend,7,-6,-4,1,-2);
                pose.left.Add(body,-12,7,10,3,3,9,.43f);
                pose.wing=-12*body;
                break;
            }
        }
        pose.bend+=1.54f*prepare;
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
