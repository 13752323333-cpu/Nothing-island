using UnityEngine;
using static UnityEngine.Mathf;

// A stride starts at heel contact and ends at the next contact of the
// same foot. World positions come from the motor, never from a clip clock.
internal sealed class FootTravel {
    internal const float WalkSpeed=1.46f,RunSpeed=4.20f;
    internal static float Speed(bool run)=>run?RunSpeed:WalkSpeed;
    internal static Vector3 Accelerate(Vector3 velocity,Vector3 direction,float speed,float dt){
        velocity.y=0;
        bool braking=Vector3.Dot(velocity,direction)<0 || direction.sqrMagnitude<.01f;
        float accel=braking?18:Max(9,speed*3.7f);
        return Vector3.MoveTowards(velocity,direction*speed,dt*accel);
    }
    static float S(float a,float b,float x)=>SmoothStep(0,1,InverseLerp(a,b,x));
    // A rounded maximum inside a small band. Outside the band both
    // targets are exact, including the zero-width case at contact.
    static float SoftMax(float a,float b,float width){
        float d=a-b;
        if(Abs(d)>=width)return Max(a,b);
        return b+(d+width)*(d+width)/(4*width);
    }
    // Interpolate a pose and its slope over a fraction of the cycle.
    // Slopes use the same phase units on both sides of a key.
    static float Curve(float phase,float start,float end,float a,float b,float da,float db){
        float t=InverseLerp(start,end,phase),q=1-t;
        return Lerp(a,b,t*t*(3-2*t))+(end-start)*t*q*(q*da-t*db);
    }
    const float HeelAngle=16,PushAngle=59,PushRate=241;
    static float HeelPitch(float walk,float run)=>Lerp(Lerp(13,HeelAngle,walk),4,run);
    static readonly Vector3 Y=Vector3.up,Z=Vector3.forward;
    static Vector3 Flat(Vector3 d){d.y=0;return d;}
    static float Approach(float a,float b,float dt,float rate)=>Lerp(a,b,1-Exp(-dt*rate));

    internal sealed class Leg {
        // Rest displacements in model axes, in world metres at unit root scale.
        internal readonly Vector3 hip,upper,lower,heel,pad,tip;
        internal readonly float a,b,span,width;
        internal readonly int side;
        readonly bool rigidSole;
        internal Leg(int sign,Vector3 thigh,Vector3 knee,Vector3 foot,Vector3 heelPoint,Vector3 ball,Vector3 toes){
            side=sign;
            hip=thigh;
            upper=knee-thigh;
            lower=foot-knee;
            a=upper.magnitude;b=lower.magnitude;span=a+b;
            width=Abs(foot.x);
            heel=heelPoint-foot;
            pad=ball-foot;tip=toes-foot;
            rigidSole=pad==tip;
        }
        internal Vector3 point;       // ankle target
        internal Quaternion turn;     // foot frame in world space
        internal float toe;
        internal bool planted;
        bool onToe;
        // The same IDs are used by editor and standalone contact checks.
        internal int Contact=>planted?(onToe?1:0):-1;
        internal Vector3 support;
        internal int serial;
        internal Vector3 Knee {get;private set;}
        internal float Flexion {get;private set;}
        internal Vector3 sole;        // flat ankle, fixed through load and push-off
        internal float SoleLevel=>sole.y+heel.y-.003f;
        internal Quaternion soleTurn;
        internal Vector3 departure,landing;
        internal bool predicted;
        internal float nextLevel,slope;
        internal Quaternion release;
        internal float releaseToe,releaseFold,freeFold;
        internal bool swinging;
        internal float start,duty=.60f;
        internal float stepTime;
        internal float last;
        internal float pressure;

        internal void Stand(Vector3 ankle,Quaternion aim){
            sole=point=ankle;soleTurn=turn=aim;
            planted=true;onToe=false;swinging=false;toe=0;pressure=1;
            support=point+turn*heel;stepTime=0;duty=.60f;
        }
        internal void Leave(float phase){
            swinging=true;start=phase;predicted=false;
            departure=point;release=turn;releaseToe=toe;
            releaseFold=Flexion;freeFold=0;
            planted=false;pressure=0;stepTime=0;
        }
        internal void Rock(float u,float flex,float run,Quaternion facing,Vector3 hipBase,float dt){
            // Pivot at the calcaneus on loading, then at the metatarsal
            // joint as the heel lifts. The toe pads stay on the same spot.
            float entry=HeelPitch(walk,run)*(1-S(0,.19f+.02f*walk,u));
            float back=Vector3.Dot(sole-hipBase,facing*Z);
            float roll=Lerp(55,65,run)*S(Lerp(.67f,.49f,run),1.065f,u);
            if(walk>0){
                // Rock over the ankle before raising the heel. Most of the
                // push comes after the other heel takes the body's weight.
                float push=u<.755f?Curve(u,.51f,.755f,0,7.5f,0,62):
                    Curve(u,.755f,1,7.5f,PushAngle,62,PushRate);
                // On a climb the trailing heel has to rise before the
                // opposite foot lands. Match toe-off angle and speed.
                if(slope<0){
                    float early=u<.8f?Curve(u,.28f,.8f,0,41,0,60):
                        Curve(u,.8f,1,41,PushAngle,60,PushRate);
                    push=Lerp(push,early,S(.008f,.15f,-slope));
                }
                roll=Lerp(roll,push,walk);
            }
            roll*=S(.02f,-.22f,back);
            // The villagers' sewn soles have no articulated toes.
            float pitch=(roll-entry)*flex*(rigidSole?.49f:1);
            if(!swinging && stepTime>0){
                float lastPitch=Vector3.SignedAngle(soleTurn*Z,turn*Z,soleTurn*Vector3.right);
                pitch=MoveTowards(lastPitch,pitch,dt*(Lerp(414,596,run)+204*walk));
            }
            // Allow a pivot on the loaded heel or ball during a sharp
            // turn. The planted point stays fixed while the sole rotates.
            // A quick restart resets the gait clock while the old foot
            // is still rolling. Its angle determines which end is loaded.
            onToe=pitch>0 || (pitch==0 && (onToe || u>.42f));
            Vector3 pivot=onToe?tip:heel;
            float yaw=Vector3.SignedAngle(Flat(soleTurn*Z),facing*Z,Y);
            if(Abs(yaw)>21){
                var frame=Quaternion.AngleAxis(yaw-Clamp(yaw,-21,21),soleTurn*Y)*soleTurn;
                sole+=soleTurn*pivot-frame*pivot;
                soleTurn=frame;
            }
            turn=soleTurn*Quaternion.AngleAxis(pitch,Vector3.right);
            toe=Clamp(pitch,0,31);
            if(walk>0 && pitch>8){
                // Roll from the ball to the toe pad gradually. A hard stop
                // at the toe hinge sends a sharp impulse up the shin.
                float lift=Clamp(pitch-8,0,36);
                toe=Lerp(toe,8+lift*(1-lift/72),walk);
            }
            support=sole+soleTurn*pivot;
            point=pitch<=0?sole+soleTurn*heel-turn*heel:
                support-turn*(pad+Quaternion.AngleAxis(-toe,Vector3.right)*(tip-pad));
            planted=true;pressure=1;
        }

        // Both the pelvis and the ankle use the same length limits.
        // Reserve up to 18 degrees of knee travel per 60 Hz interval.
        float bendChange,walk;
        internal void BeginFrame(float dt,float lightStep){
            walk=lightStep;
            bendChange=dt>0 && Flexion>0?1080f*dt:180;
        }
        // Reach through the leading heel, leaving a soft knee. The pelvis
        // and free ankle must agree right through first contact.
        const float HeelReach=.002f;
        float Lead=>walk*S(.16f,.038f,Min(last,1-last));
        float ReachAt(float bend)=>Sqrt(a*a+b*b+2*a*b*Cos(bend*Deg2Rad));

        // Pull the common pelvis down before either supporting knee can
        // straighten. Use a softer limit for the free leg to avoid tugging
        // on the torso during recovery.
        internal float Ceiling(Vector3 origin,float extension=0){
            // Rigid shoes transfer directly to the seated pose at full
            // standing height. Keep their narrower extension buffer.
            float lead=Lead;
            float r=span*(rigidSole?.994f:.990f+.007f*extension+HeelReach*lead);
            // At full reach a millimetre of extra separation produces a
            // large knee-angle change. Keep the loaded foot fixed and share
            // the remaining extension across the next few pelvis updates.
            float bend=Flexion-bendChange;
            if(planted && stepTime>0 && bend>12)r=Min(r,ReachAt(bend));
            float gap=Abs(point.y-origin.y);
            float reach=Sqrt(Max(.04f,r*r-Flat(point-origin).sqrMagnitude));
            float x=gap-reach;
            float softness=span*(rigidSole?.016f:.043f-.032f*extension+.0018f*lead);
            // Ease into full reach across steep changes in ground height.
            if(walk>0)softness+=.042f*span*walk*S(.022f,.37f,Abs(slope));
            return -SoftMax(x,0,softness)*pressure;
        }
        internal void Solve(Vector3 origin,Quaternion facing,out Quaternion thigh,out Quaternion shin,float extension=0){
            Vector3 axis=point-origin;
            float distance=Max(.0001f,axis.magnitude);
            if(!planted){
                // Match the loaded leg's reach at push-off and landing.
                // Allow the free knee to fold more during recovery.
                float unload=extension*(1-S(0,.105f,stepTime));
                float r=Min(span*Lerp(.987f+.010f*unload,.994f+.003f*extension+HeelReach*Lead,pressure),
                    ReachAt(Max(freeFold,Flexion-bendChange)));
                float slack=(.016f-.015f*Max(unload,extension*pressure))*span;
                float pull=SoftMax(distance-r,0,slack);
                float near=Flexion+bendChange;
                float next=distance-pull;
                if(near<132)next=Max(next,ReachAt(near));
                axis*=next/distance;
                distance=next;
                point=origin+axis;
            }
            Fit(axis,distance,facing,facing*Z,out thigh,out shin,out var knee,out var bend);
            Knee=origin+knee;Flexion=bend;
            // A pivot can leave the shin angled sideways during a high
            // recovery. Ease the free ankle back inside its cone without
            // rotating a foot already bearing weight.
            if(!planted && !rigidSole){
                float angle=Quaternion.Angle(shin,turn);
                if(angle>48){
                    float limit=48+11*(1-Exp((48-angle)/11));
                    turn=Quaternion.Slerp(shin,turn,limit/angle);
                }
            }
        }

        // When sitting down the shin can be almost horizontal. Use an
        // upward pole there so a flat seat can't flip the knee backwards.
        internal void Fit(Vector3 axis,float distance,Quaternion facing,Vector3 guide,
                          out Quaternion thigh,out Quaternion shin,out Vector3 knee,out float bend){
            axis/=Max(.0001f,distance);
            // Restrict the hinge by its chord length. The positive root
            // always places the patella in front of the leg, even at rest.
            float d=Clamp(distance,Sqrt(a*a+b*b+2*a*b*Cos(132*Deg2Rad)),span*.9993f);
            Vector3 pole=Vector3.ProjectOnPlane(guide,axis);
            if(pole.sqrMagnitude<.0001f)pole=Vector3.ProjectOnPlane(Y,axis);
            float along=(a*a-b*b+d*d)/(2*d);
            Vector3 f=axis*along+pole.normalized*Sqrt(Max(0,a*a-along*along));
            Vector3 g=axis*d-f;
            knee=f;bend=Vector3.Angle(f,g);
            thigh=Quaternion.FromToRotation(facing*upper,f)*facing;
            shin=Quaternion.FromToRotation(facing*lower,g)*facing;
        }
    }

    internal readonly Leg[] feet;
    readonly float size;
    readonly bool resident;
    readonly float rhythm;
    Vector3 position,velocity,direction;
    Quaternion facing;
    float steering,speed,phase,pace,stance,step,run,activity,walk,climb;
    int stopping=-1;
    bool active,moving;
    Vector3 anchor;
    Quaternion alignment;
    internal float Mix {get;private set;}
    internal float Run=>run;
    internal float Move=>activity;
    internal float Phase=>phase;
    internal float CycleRate=>pace;
    internal float WalkWeight=>walk;
    internal float Front=>Cos((phase-.015f)*PI*2)*activity;
    internal float Pelvis=>Front*Lerp(5.7f,8,run);
    // As weight moves left the right (swing) hip drops slightly.
    internal float Bank=>Sin((phase-.036f)*2*PI)*activity*Lerp(Lerp(3.18f,-2.5f,walk),2.2f,run);
    internal float Lean=>activity*Lerp(5-3*walk+2.8f*Max(-.38f,climb),14,run);
    internal float Sway=>-size*Sin((phase+.023f)*PI*2)*activity*Lerp(.035f-.011f*walk,.021f,run);
    internal float Drop {
        get{
            // Lowest at the weight transfer in a walk and at the middle
            // of single support in a run. In flight the pelvis rises.
            float walking=-.026f-.022f*Cos((phase+.012f)*4*PI);
            if(walk>0)walking=Lerp(walking,-.0174f-.021f*Cos((phase+.014f)*4*PI),walk);
            float running=-.067f-.022f*Cos((phase-.106f)*4*PI)-.016f*Cos((phase+.023f)*4*PI);
            return size*Lerp(resident?0:-.001f,Lerp(walking,running,run),activity);
        }
    }
    internal float Swing(int side,float lag)=>side*Cos((phase-lag)*PI*2)*activity;
    internal FootTravel(Leg left,Leg right,float tempo=1,bool villager=false){
        feet=new[]{left,right};
        size=(left.span+right.span)/1.648f;
        resident=villager;rhythm=tempo;
    }
    internal void Reset(){
        active=false;Mix=0;moving=false;stopping=-1;
        steering=speed=run=activity=walk=climb=phase=pace=0;velocity=Vector3.zero;
    }
    float ground,groundBias;
    float BaseLevel=>Lerp(ground-position.y,groundBias,walk);
    // A shorter downhill step also needs a lower centre of mass. Transfer
    // the height difference during swing, before either knee runs out of
    // reach. A soft margin leaves small irregularities to the ankles.
    static float Descent(float height){
        float over=Max(0,height-.006f);
        return over*over/(over+.023f);
    }
    internal float Level{
        get{
            float level=BaseLevel;
            if(!sample || walk<=0)return level;
            float floor=position.y+level,lower=0,raise=0,support=floor+.10f;
            for(int i=0;i<2;i++){
                var f=feet[i];
                float height=f.SoleLevel;
                // Push up off the back foot and approach the height of the
                // next heel. The legs still limit how far the hips can rise.
                float gap=Descent(floor-height)*(1-S(.30f,.52f,f.last));
                float lift=(height-floor)*(1-S(.04f,.32f,f.last));
                if(f.swinging && f.predicted){
                    float t=InverseLerp(f.start,1,f.last);
                    gap=Descent(floor-f.nextLevel)*S(.34f,.96f,t);
                    lift=(f.nextLevel-floor)*S(.22f,.93f,t);
                    height=Lerp(height,f.nextLevel,S(.12f,.86f,t));
                }
                lower=Max(lower,gap);
                raise=Max(raise,lift);
                support=Min(support,height);
            }
            // Round off the lift on a high step. The hips bridge a dip
            // when both soles are above its bottom.
            float excess=Max(0,raise-.024f);
            raise-=excess*excess/(excess+.029f);
            return level+walk*(Max(.45f*Descent(support-floor),.9f*raise)-Min(.16f,lower));
        }
    }
    bool sample;

    bool TrySurface(Vector3 at,out float height,out Vector3 normal){
        at.y=ground;
        if(sample && Physics.Raycast(at+Y*.42f,-Y,out var hit,.87f,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore)
            && hit.normal.y>.66f && Abs(hit.point.y-ground)<.355f){
            normal=hit.normal;
            height=hit.point.y;
            return true;
        }
        normal=Y;
        height=ground;
        return false;
    }
    float Surface(Vector3 at,out Vector3 normal){
        TrySurface(at,out var height,out normal);
        return height;
    }
    // On the root bridge one triangle can slope away from the next below
    // an otherwise flat foot. Fit the heel and both sides of the toe pads
    // once when placing a resting foot, never while the foot is locked.
    void RestingSole(Leg f,Quaternion face,ref Vector3 at,ref Vector3 normal){
        // Mirror the big toe about the ball of the foot. The outer toes
        // end slightly earlier. Both lengths come from the fitted bones.
        var rim=new Vector3(2*f.pad.x-f.tip.x,f.tip.y,Lerp(f.tip.z,f.pad.z,.30f));
        var heel=face*Flat(f.heel);
        var toe=face*Flat(f.tip);
        var outer=face*Flat(rim);
        if(!TrySurface(at+heel,out heel.y,out _) || !TrySurface(at+toe,out toe.y,out _) ||
            !TrySurface(at+outer,out outer.y,out _))return;
        var plane=Vector3.Cross(toe-heel,outer-heel).normalized*f.side;
        // Ignore a drop or a step too large to be a continuous surface.
        if(plane.y<=.66f || Vector3.Dot(plane,normal)<.85f)return;
        normal=plane;
        at.y=Max(at.y,Vector3.Dot(heel,plane)/plane.y);
        // A crest can sit between those three samples. Check the actual
        // angled sole before solving the knee. Level ground needs no lift.
        var frame=Quaternion.FromToRotation(Y,normal)*face;
        var pivot=at+normal*(.003f-f.heel.y);
        float Raised(Vector3 offset){
            var q=pivot+frame*offset;
            return TrySurface(q,out var floor,out _)?floor+.002f-q.y:0;
        }
        var ball=new Vector3(f.pad.x,f.heel.y,f.pad.z);
        var middle=new Vector3(f.pad.x,f.tip.y,f.tip.z);
        // The fifth toe is shorter than its neighbour. Its outer pad
        // can lie on the next plank even with the fourth toe supported.
        var fifth=new Vector3(rim.x+.44f*(f.pad.x-f.tip.x),f.tip.y,Lerp(f.tip.z,f.pad.z,.44f));
        float lift=Max(Max(Raised(ball),Raised(middle)),Max(Raised((ball+middle)*.5f),Raised(fifth)));
        at.y+=Clamp(lift,0,.018f);
    }
    void Ground(Leg f,Vector3 at,Quaternion face,out Vector3 ankle,out Quaternion angle){
        bool hit=TrySurface(at,out at.y,out var normal);
        if(hit && !resident && !moving)RestingSole(f,face,ref at,ref normal);
        else if(sample && walk>0){
            // Fit the plane along the sole. On a plank seam the normal
            // of a single triangle can point away from the whole step.
            var heel=face*f.heel;
            var tip=face*f.tip;
            float h=Surface(at+heel,out var rear);
            float t=Surface(at+tip,out var front);
            var axis=Flat(tip-heel);
            var cross=Vector3.Cross(Y,axis).normalized;
            var average=rear+normal+front;
            var plane=(Y+cross*(Vector3.Dot(average,cross)/average.y)
                +axis*((h-t)/axis.sqrMagnitude)).normalized;
            if(plane.y>.66f){
                float center=h+Vector3.Dot(Flat(heel),plane)/plane.y;
                at.y=Lerp(at.y,Max(at.y,center),walk);
                normal=Vector3.Slerp(normal,plane,walk);
            }
        }
        angle=Quaternion.FromToRotation(Y,normal)*face;
        ankle=at+normal*(.003f-f.heel.y);
        f.slope=walk>0?-(angle*Z).y:0;
    }
    Vector3 Rest(Leg f)=>position+facing*new Vector3(f.side*f.width,0,resident?f.side*.026f:-.006f);
    Quaternion Aim(Leg f)=>facing*Quaternion.Euler(0,f.side*(resident?1:4),0);
    void SetStart(){
        moving=false;
        speed=run=activity=walk=climb=0;phase=.60f;
        direction=facing*Z;
        velocity=Vector3.zero;stopping=-1;
        for(int i=0;i<2;i++){
            var f=feet[i];
            Ground(f,Rest(f),Aim(f),out var baseFoot,out var rotation);
            f.Stand(baseFoot,rotation);
            f.last=Repeat(phase+i*.5f,1);
        }
    }

    // Advance from the real planar distance, including strafes, network
    // interpolation and collisions. Turning on the spot takes short steps.
    internal void Advance(Vector3 now,Quaternion face,float floor,bool terrain,float dt,bool cut,bool onFoot){
        if(cut)Reset();
        Mix=cut?(onFoot?1:0):MoveTowards(Mix,onFoot?1:0,dt/(onFoot?.156f:.19f));
        if(!onFoot){
            if(Mix<=0)Reset();
            return;
        }
        sample=terrain;
        ground=floor> -90 && Abs(floor-now.y)<.38f?floor:now.y;
        float rise=now.y-position.y;
        var shift=Flat(now-position);
        float distance=shift.magnitude;
        float arc=Vector3.Angle(facing*Z,face*Z)*Deg2Rad;
        position=now;facing=face;
        if(!active || cut || distance>Max(.45f,dt*9)){
            groundBias=ground-now.y;SetStart();active=true;return;
        }
        if(dt<.00001f)return;
        // Share a sudden height change between this frame and the next
        // few. The rest of the motion follows the capsule and its camera.
        groundBias=Approach(groundBias-.30f*rise,ground-now.y,dt,9);
        float actual=distance/dt;
        float pivot=Min(1.05f,arc/dt*.24f);
        float drive=Max(actual,pivot);
        steering=Approach(steering,S(.32f,1.03f,pivot),dt,14);
        // Only the two fairies use the lighter, shorter forward step.
        // Blend by the measured motion, including collisions and steering.
        float forward=Vector3.Dot(shift,face*Z)/dt;
        float targetWalk=resident?0:S(.32f,1.14f,forward)*(1-S(1.68f,2.88f,actual))*(1-steering);
        walk=MoveTowards(walk,targetWalk,dt*(targetWalk>walk?4.1f:5.6f));
        // Shorten the downhill side of a step, whether it is ahead
        // or behind. Filter the grade across triangle boundaries.
        float grade=terrain && walk>0?rise/Max(.001f,distance):0;
        climb=Approach(climb,Sign(grade)*S(.018f,.255f,Abs(grade))*walk,dt,10);
        feet[0].BeginFrame(dt,walk);feet[1].BeginFrame(dt,walk);
        // Finish the first landing if a new command interrupts a stop
        // during flight. The trailing leg has no current footprint yet.
        if(drive<.045f || (!moving && stopping>=0 && feet[0].swinging && feet[1].swinging)){
            Halt(dt);
            return;
        }
        if(!moving){
            float d0=Flat(feet[0].sole-Rest(feet[0])).sqrMagnitude,d1=Flat(feet[1].sole-Rest(feet[1])).sqrMagnitude;
            int first=stopping>=0?stopping:d1>d0?1:0;
            // A start begins under the body, not a half-step ahead.
            // Shorten the first transfer by the missing half-step.
            // During a stop the trailing foot is still behind the hips.
            // Give it extra recovery time if we start moving again.
            float gap=S(.055f,.29f,Flat(feet[first].point-Rest(feet[first])).magnitude/size);
            float start=.74f-(stopping>=0?.12f*gap:0);
            phase=start+.006f-first*.5f;
            for(int i=0;i<2;i++){
                var f=feet[i];
                f.last=Repeat(phase+i*.5f,1);
                f.duty=.60f;
                if(i==first)f.Leave(start);
                else {f.swinging=false;f.planted=true;}
            }
            moving=true;stopping=-1;
        }
        var target=actual>.045f?shift/dt:Vector3.zero;
        velocity=Vector3.Lerp(velocity,target,1-Exp(-dt*23));
        // The hip always swings in the body's sagittal plane. The
        // placement target, in contrast, must anticipate the motor.
        direction=facing*Z;
        speed=Approach(speed,drive,dt,21);
        float effort=Clamp01(speed/(1.06f*size));
        activity=MoveTowards(activity,Max(effort,.38f*Clamp01(pivot*4)),dt*6.8f);
        run=resident?0:Approach(run,S(1.89f,3.28f,speed/size),dt,19);
        stance=Lerp(.60f-.01f*walk-.033f*Abs(climb),.296f,run);
        // Shorter steps at the same controller speed, scaled by leg length.
        float cadence=Lerp(1.446f+.122f*walk+.49f*Min(speed/size,1.7f),2.58f+.135f*speed/size,run);
        cadence*=rhythm*(1+.46f*steering+.084f*Abs(climb))/Sqrt(size);
        step=Clamp(Max(.06f,speed)/cadence,.226f*size,Lerp(.718f,1.36f,run)*size);
        pace=Min(1.94f,drive/(2*step));
        phase=Repeat(phase+dt*pace,1);
        for(int i=0;i<2;i++)AdvanceFoot(feet[i],feet[1-i],Repeat(phase+i*.5f,1),dt);
    }

    void AdvanceFoot(Leg f,Leg other,float p,float dt){
        f.stepTime+=dt;
        bool struck=p<f.last;
        if(struck){
            // Sub-frame interpolation removes a one-tick lead error at
            // low frame rates and avoids creeping when the frame rate changes.
            Land(f,p,dt,out var heel,out var angle);
            f.Stand(heel,angle);f.serial++;f.duty=stance;
        }
        // Braking cannot rewind a planted foot from push-off back
        // into mid-stance. Unload early if a tight turn exhausts reach.
        f.duty=Min(f.duty,stance);
        if(!f.swinging){
            // Shorten support uphill before the trailing leg runs out
            // of reach. The other heel is already approaching the step.
            if(sample && walk>0 && p>.25f && p<.5f && other.swinging && other.predicted){
                float lift=other.nextLevel-f.SoleLevel;
                f.duty=Min(f.duty,.59f-.065f*walk*S(.008f,.084f,lift));
            }
            var delta=Flat(f.sole-position)-facing*new Vector3(f.hip.x+Sway,0,f.hip.z);
            if(p>=f.duty || delta.sqrMagnitude>.344f*f.span*f.span){
                // At 24 Hz the last loaded pose can be almost a whole
                // frame early. Finish the heel roll before swinging free.
                if(walk>0 && p>=f.duty && f.last<f.duty)
                    f.Rock(1,activity,run,facing,position,dt*walk*InverseLerp(f.last,p,f.duty));
                f.Leave(Max(f.last,Min(f.duty,p)));
            }else f.Rock(Clamp01(p/f.duty),activity,run,facing,position,dt);
        }
        f.last=p;
        if(!f.swinging)return;
        float t=InverseLerp(f.start,1,p);
        Land(f,p-1,dt,out var ankle,out var rotation);
        float tip=HeelPitch(walk,run)*activity*(resident?.49f:1);
        Quaternion aim=rotation*Quaternion.AngleAxis(-tip,Vector3.right);
        ankle+=rotation*f.heel-aim*f.heel;
        SwingFoot(f,t,ankle,aim,true);
    }

    void Land(Leg f,float since,float dt,out Vector3 ankle,out Quaternion rotation){
        var motion=Vector3.ClampMagnitude(velocity/Max(.12f,speed),1);
        float front=Lerp(.522f-.060f*walk+.083f*Max(0,climb)+.125f*Min(0,climb),.219f,run);
        float width=f.width*Lerp(1,resident?.91f:.68f,activity);
        var lateral=facing*Vector3.right;
        var offset=motion*((front-2*since)*step);
        // Do not cross one foot through the other when changing direction.
        float cross=Vector3.Dot(lateral,offset);
        offset+=lateral*(Clamp(cross,-width*.59f,width*.59f)-cross);
        // Keep a predicted landing in world space while the foot is in
        // the air. Release it immediately on a material change of course.
        var goal=position+lateral*(f.side*width)+offset;
        if(sample && walk>0 && f.predicted){
            var drift=Flat(f.landing-goal);
            goal+=drift*(walk*Exp(-13*dt)*(1-S(.06f,.21f,drift.magnitude)));
        }
        f.landing=goal;f.predicted=true;
        Ground(f,goal,Aim(f),out ankle,out rotation);
        f.nextLevel=ankle.y+f.heel.y-.003f;
    }

    void SwingFoot(Leg f,float t,Vector3 target,Quaternion rotation,bool stride){
        float reach=Flat(target-f.departure).magnitude;
        float u=SmoothStep(0,1,t);
        float arc=Sin(PI*t);
        var baseline=Vector3.Lerp(f.departure,target,u);
        f.point=baseline;
        var baseTurn=Quaternion.Slerp(f.release,rotation,u);
        f.turn=baseTurn;
        f.toe=f.releaseToe*(1-S(0,.33f,t));
        float strength=Clamp01(reach/(.95f*size));
        float arcHeight=Min(.083f*size,.018f*size+.083f*reach);
        f.point.y+=arc*arc*arcHeight*(stride?1-.32f*walk:1);
        if(!stride){
            // Unwind the free-leg reach limit before the last plant.
            // Otherwise the foot drops the remaining few millimetres at once.
            if(!resident)f.pressure=S(.62f,1,t);
            return;
        }

        // A first half-step starts under the pelvis. A full recovery
        // would pull this foot behind the planted one before advancing.
        if(!resident && f.start>.66f)strength*=1-.56f*S(.66f,.74f,f.start)*(1-run);
        float drive=S(.0f,.40f,t)*(1-S(.57f,.995f,t))*strength;
        // A complete walking step has a forefoot push. Early releases
        // in a run and the first half-step use the original free arc.
        float transfer=walk*S(.42f,.525f,f.start)*(1-S(.60f,.68f,f.start));
        float rate=0;
        if(transfer>0){
            // At toe-off the ankle is rotating about the planted toe.
            // Continue with that tangent in world space, braking to zero
            // world speed at the next heel plant.
            rate=PushRate*(1-f.start)/f.start;
            var tangent=Vector3.Cross(f.release*Vector3.right,f.departure-f.support)*(rate*Deg2Rad);
            var arcPoint=baseline+tangent*(t*(1-t)*(1-t));
            // As the shin unfolds, lower the heel along a shallow arc.
            // Keep it descending into contact as forward motion slows.
            float remaining=1-t;
            arcPoint.y+=size*S(.436f,.913f,t)*remaining*(.070f-.70f*remaining);
            arcPoint+=direction*(.018f*S(.43f,.715f,t)*(1-S(.715f,1,t))*size);
            f.point=Vector3.Lerp(f.point,arcPoint,transfer);
            drive=Lerp(drive,S(0,.46f,t)*(1-S(.377f,.99f,t))*strength,transfer);
        }
        // Hip-driven FK guides the middle of the swing.
        float foldUp=Sin(Clamp01(t/Lerp(.34f-.052f*walk,.41f,steering))*PI*.5f);
        f.freeFold=Lerp(Clamp(f.releaseFold,12-3*walk,64),59+run*37+4*walk,foldUp)
            *(1-S(.28f,.87f-.047f*walk,t))*strength;
        float hip=Lerp(-10,29,S(-.10f,.66f,t))+run*Lerp(-8,19,S(0,.64f,t));
        float fold=Lerp(31,61,S(-.06f,.33f,t))-45*S(.32f,.91f,t)
                 +run*(Lerp(7,36,S(0,.30f,t))-32*S(.28f,.88f,t));
        if(walk>0){
            // The knee folds early and leads the foot. The shin then
            // swings under the thigh and slows before heel contact.
            float thigh=t<.3f?Curve(t,0,.3f,-8,16,60,78):Curve(t,.3f,.68f,16,24,78,0);
            float knee=t<.30f?Curve(t,0,.30f,40,62.5f,110,0):Curve(t,.30f,.88f,62.5f,9.6f,0,0);
            hip=Lerp(hip,thigh,walk);
            fold=Lerp(fold,knee,walk);
            f.freeFold*=1-transfer;
        }
        float forward=f.a*Sin(hip*Deg2Rad)+f.b*Sin((hip-fold)*Deg2Rad);
        float down=f.a*Cos(hip*Deg2Rad)+f.b*Cos((hip-fold)*Deg2Rad);
        var strideHip=position+facing*new Vector3(f.hip.x,0,f.hip.z);
        strideHip.y=position.y+BaseLevel+f.hip.y+Drop;
        if(sample && walk>0)
            strideHip.y+=walk*Clamp(f.nextLevel-position.y-BaseLevel,0,.095f)*S(.28f,.82f,t);
        var ankle=strideHip+direction*forward-Y*down;
        var correction=ankle-f.point;
        f.point+=direction*(Vector3.Dot(direction,correction)*drive);
        f.point.y+=correction.y*drive;
        if(transfer<1){
            float pitch=Lerp(resident?18:42+24*run,-9+4*run,S(.12f,.77f,t));
            if(walk>0)pitch=Lerp(pitch,Lerp(51,-4,S(.034f,.69f,t)),walk);
            f.turn=Quaternion.Slerp(baseTurn,Aim(f)*Quaternion.AngleAxis(pitch,Vector3.right),drive);
        }
        if(transfer>0){
            // Continue to point the toes for a moment after release.
            // Match the push rate, then dorsiflex to clear the ground.
            float lift=t<.106f?Curve(t,0,.106f,PushAngle,65,rate,-27):
                t<.5f?Curve(t,.106f,.5f,65,13,-27,-111):
                t<.7f?Curve(t,.5f,.7f,13,-1,-111,-45):
                Curve(t,.7f,1,-1,-HeelAngle,-45,0);
            // Keep the toe clear of a downhill edge. Turn towards the new
            // slope late in swing, after the heel passes the stance foot.
            if(f.slope>0)lift-=Asin(Clamp01(f.slope))*Rad2Deg*(u-S(.50f,1,t));
            var swing=baseTurn*
                Quaternion.AngleAxis(lift-Lerp(PushAngle,-HeelAngle,u),Vector3.right);
            f.turn=Quaternion.Slerp(f.turn,swing,transfer);
        }
        var tip=f.pad+Quaternion.AngleAxis(-f.toe,Vector3.right)*(f.tip-f.pad);
        var heelOffset=f.turn*f.heel;
        var tipOffset=f.turn*tip;
        float height=Surface(f.point,out var normal)+normal.y*(.003f-f.heel.y)+f.heel.y-Min(heelOffset.y,tipOffset.y);
        if(walk>0 && sample){
            // Measure clearance at the actual tips of the rotating foot
            // instead of prolonging an ankle-sized triangle under both.
            float heelY=Surface(f.point+heelOffset,out var rear)+.003f/rear.y-heelOffset.y;
            float toeY=Surface(f.point+tipOffset,out var front)+.003f/front.y-tipOffset.y;
            height=Lerp(height,Max(heelY,toeY),walk);
        }
        height+=arc*arc*(.038f-.013f*walk-.011f*transfer)*size;
        // Ease across the change from the free arc to the toe/heel
        // clearance constraint on a slope. Keep both contact endpoints.
        float margin=transfer>0?.024f*size*transfer*arc*S(.025f,.18f,Abs(f.slope)):0;
        f.point.y=SoftMax(f.point.y,height,margin);
        f.pressure=S(.87f-.08f*walk-.33f*transfer+.12f*Min(0,climb),1,t);
        f.freeFold=Max(f.freeFold,(14+run*15-5*walk-3*transfer)*S(.61f,.975f,t));
    }

    void Halt(float dt){
        // Step the unloaded foot in first. Keep the other foot planted
        // until the weight transfer, then return to a relaxed two-foot stance.
        speed=Approach(speed,0,dt,17);run=Approach(run,0,dt,19);velocity=Vector3.zero;
        activity=MoveTowards(activity,0,dt*4.3f);pace=0;
        if(moving){
            moving=false;
            int free=feet[0].swinging?0:feet[1].swinging?1:
                Flat(feet[0].point-Rest(feet[0])).sqrMagnitude>Flat(feet[1].point-Rest(feet[1])).sqrMagnitude?0:1;
            if(feet[0].swinging&&feet[1].swinging)free=feet[0].point.y<feet[1].point.y?0:1;
            StopStep(free);
        }
        if(stopping<0)return;
        var f=feet[stopping];var other=feet[1-stopping];
        float seconds=other.swinging?.117f:Clamp(.145f+Flat(anchor-f.departure).magnitude*.17f,.15f,.233f);
        f.stepTime+=dt;
        SwingFoot(f,Clamp01(f.stepTime/seconds),anchor,alignment,false);
        if(!other.swinging){
            other.stepTime+=dt;
            other.Rock(Clamp01(other.last/other.duty),activity,run,facing,position,dt);
        }
        if(f.stepTime<seconds)return;
        f.Stand(anchor,alignment);
        f.serial++;
        StopStep(1-stopping,true);
    }
    void StopStep(int side,bool checkRest=false){
        var f=feet[side];
        Ground(f,Rest(f),Aim(f),out anchor,out alignment);
        // Compare with a stance on the same slope. A level reference
        // makes either foot on a hill ask the other to step forever.
        if(checkRest && !f.swinging && Flat(f.point-anchor).sqrMagnitude<=.000625f &&
            Quaternion.Angle(f.turn,alignment)<=11){
            stopping=-1;
            return;
        }
        stopping=side;f.Leave(0);
    }
}
