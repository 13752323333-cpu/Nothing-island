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
        internal Quaternion soleTurn;
        internal Vector3 departure;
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
            swinging=true;start=phase;
            departure=point;release=turn;releaseToe=toe;
            releaseFold=Flexion;freeFold=0;
            planted=false;pressure=0;stepTime=0;
        }
        internal void Rock(float u,float flex,float run,Quaternion facing,Vector3 hipBase,float dt){
            // Pivot at the calcaneus on loading, then at the metatarsal
            // joint as the heel lifts. The toe pads stay on the same spot.
            float entry=Lerp(13,4,run)*(1-S(0,.19f,u));
            float back=Vector3.Dot(sole-hipBase,facing*Z);
            float roll=Lerp(55,65,run)*S(Lerp(.67f,.49f,run),1.065f,u)*S(.02f,-.22f,back);
            // The villagers' sewn soles have no articulated toes.
            float pitch=(roll-entry)*flex*(rigidSole?.49f:1);
            if(!swinging && stepTime>0){
                float lastPitch=Vector3.SignedAngle(soleTurn*Z,turn*Z,soleTurn*Vector3.right);
                pitch=MoveTowards(lastPitch,pitch,dt*Lerp(414,596,run));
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
            support=sole+soleTurn*pivot;
            point=pitch<=0?sole+soleTurn*heel-turn*heel:
                support-turn*(pad+Quaternion.AngleAxis(-toe,Vector3.right)*(tip-pad));
            planted=true;pressure=1;
        }

        // Both the pelvis and the ankle use the same length limits.
        // Reserve up to 18 degrees of knee travel per 60 Hz interval.
        float bendChange;
        internal void BeginFrame(float dt)=>bendChange=dt>0 && Flexion>0?1080f*dt:180;
        float ReachAt(float bend)=>Sqrt(a*a+b*b+2*a*b*Cos(bend*Deg2Rad));

        // Pull the common pelvis down before either supporting knee can
        // straighten. Use a softer limit for the free leg to avoid tugging
        // on the torso during recovery.
        internal float Ceiling(Vector3 origin){
            // Rigid shoes transfer directly to the seated pose at full
            // standing height. Keep their narrower extension buffer.
            float r=span*(rigidSole?.994f:.990f);
            // At full reach a millimetre of extra separation produces a
            // large knee-angle change. Keep the loaded foot fixed and share
            // the remaining extension across the next few pelvis updates.
            float bend=Flexion-bendChange;
            if(planted && stepTime>0 && bend>12)r=Min(r,ReachAt(bend));
            float gap=Abs(point.y-origin.y);
            float reach=Sqrt(Max(.04f,r*r-Flat(point-origin).sqrMagnitude));
            float x=gap-reach;
            float softness=span*(rigidSole?.016f:.043f);
            float lower=x>softness?x:x< -softness?0:(x+softness)*(x+softness)/(4*softness);
            return -lower*pressure;
        }
        internal void Solve(Vector3 origin,Quaternion facing,out Quaternion thigh,out Quaternion shin){
            Vector3 axis=point-origin;
            float distance=Max(.0001f,axis.magnitude);
            if(!planted){
                // Round out the near-straight part of the free-leg arc.
                // The ankle retracts with the knee instead of hyperextending.
                float r=Min(span*Lerp(.987f,.994f,pressure),
                    ReachAt(Max(freeFold,Flexion-bendChange)));
                float slack=.016f*span;
                float gap=distance-r;
                float pull=gap>slack?gap:gap< -slack?0:(gap+slack)*(gap+slack)/(4*slack);
                float near=Flexion+bendChange;
                float next=distance-pull;
                if(near<132)next=Max(next,ReachAt(near));
                axis*=next/distance;
                distance=next;
                point=origin+axis;
            }
            Fit(axis,distance,facing,facing*Z,out thigh,out shin,out var knee,out var bend);
            Knee=origin+knee;Flexion=bend;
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
    float steering,speed,phase,pace,stance,step,run,activity;
    int stopping=-1;
    bool active,moving;
    Vector3 anchor;
    Quaternion alignment;
    internal float Mix {get;private set;}
    internal float Run=>run;
    internal float Move=>activity;
    internal float Phase=>phase;
    internal float CycleRate=>pace;
    internal float Front=>Cos((phase-.015f)*PI*2)*activity;
    internal float Pelvis=>Front*Lerp(5.7f,8,run);
    internal float Bank=>Sin((phase-.036f)*2*PI)*activity*Lerp(3.18f,2.2f,run);
    internal float Lean=>activity*Lerp(5,14,run);
    internal float Sway=>-size*Sin((phase+.023f)*PI*2)*activity*Lerp(.035f,.021f,run);
    internal float Drop {
        get{
            // Lowest at the weight transfer in a walk and at the middle
            // of single support in a run. In flight the pelvis rises.
            float walking=-.026f-.022f*Cos((phase+.012f)*4*PI);
            float running=-.067f-.022f*Cos((phase-.106f)*4*PI)-.016f*Cos((phase+.023f)*4*PI);
            return size*Lerp(resident?0:-.012f,Lerp(walking,running,run),activity);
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
        steering=speed=run=activity=phase=pace=0;velocity=Vector3.zero;
    }
    float ground;
    bool sample;
    void Ground(Leg f,Vector3 at,Quaternion face,out Vector3 ankle,out Quaternion angle){
        at.y=ground;
        var normal=Y;
        if(sample && Physics.Raycast(at+Y*.42f,-Y,out var hit,.87f,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore)
            && hit.normal.y>.66f && Abs(hit.point.y-ground)<.355f){
            normal=hit.normal;
            at.y=hit.point.y;
        }
        angle=Quaternion.FromToRotation(Y,normal)*face;
        ankle=at+normal*(.003f-f.heel.y);
    }
    Vector3 Rest(Leg f)=>position+facing*new Vector3(f.side*f.width,0,resident?f.side*.026f:-.006f);
    Quaternion Aim(Leg f)=>facing*Quaternion.Euler(0,f.side*(resident?1:4),0);
    void SetStart(){
        moving=false;
        speed=run=activity=0;phase=.60f;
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
    internal void Advance(Vector3 now,Quaternion face,float floor,bool terrain,float dt,bool cut,bool walk){
        if(cut)Reset();
        Mix=cut?(walk?1:0):MoveTowards(Mix,walk?1:0,dt/(walk?.156f:.19f));
        if(!walk){
            if(Mix<=0)Reset();
            return;
        }
        feet[0].BeginFrame(dt);feet[1].BeginFrame(dt);
        sample=terrain;
        ground=floor> -90 && Abs(floor-now.y)<.38f?floor:now.y;
        var shift=Flat(now-position);
        float distance=shift.magnitude;
        float arc=Vector3.Angle(facing*Z,face*Z)*Deg2Rad;
        position=now;facing=face;
        if(!active || cut || distance>Max(.45f,dt*9)){
            SetStart();active=true;return;
        }
        if(dt<.00001f)return;
        float actual=distance/dt;
        float pivot=Min(1.05f,arc/dt*.24f);
        float drive=Max(actual,pivot);
        steering=Approach(steering,S(.32f,1.03f,pivot),dt,14);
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
        stance=Lerp(.60f,.296f,run);
        // ~130 steps/min at 1.46 m/s. Shorter legs take quicker steps.
        float cadence=Lerp(1.446f+.49f*Min(speed/size,1.7f),2.58f+.135f*speed/size,run);
        cadence*=rhythm*(1+.46f*steering)/Sqrt(size);
        step=Clamp(Max(.06f,speed)/cadence,.226f*size,Lerp(.718f,1.36f,run)*size);
        pace=Min(1.94f,drive/(2*step));
        phase=Repeat(phase+dt*pace,1);
        for(int i=0;i<2;i++)AdvanceFoot(feet[i],Repeat(phase+i*.5f,1),dt);
    }

    void AdvanceFoot(Leg f,float p,float dt){
        f.stepTime+=dt;
        bool struck=p<f.last;
        if(struck){
            // Sub-frame interpolation removes a one-tick lead error at
            // low frame rates and avoids creeping when the frame rate changes.
            Land(f,p,out var heel,out var angle);
            f.Stand(heel,angle);f.serial++;f.duty=stance;
        }
        // Braking cannot rewind a planted foot from push-off back
        // into mid-stance. Unload early if a tight turn exhausts reach.
        f.duty=Min(f.duty,stance);
        if(!f.swinging){
            var delta=Flat(f.sole-position)-facing*new Vector3(f.hip.x+Sway,0,f.hip.z);
            if(p>=f.duty || delta.sqrMagnitude>.344f*f.span*f.span)
                f.Leave(Max(f.last,Min(f.duty,p)));
            else f.Rock(Clamp01(p/f.duty),activity,run,facing,position,dt);
        }
        f.last=p;
        if(!f.swinging)return;
        float t=InverseLerp(f.start,1,p);
        Land(f,p-1,out var ankle,out var rotation);
        float tip=Lerp(13,4,run)*activity*(resident?.49f:1);
        Quaternion aim=rotation*Quaternion.AngleAxis(-tip,Vector3.right);
        ankle+=rotation*f.heel-aim*f.heel;
        SwingFoot(f,t,ankle,aim,true);
    }

    void Land(Leg f,float since, out Vector3 ankle,out Quaternion rotation){
        var motion=Vector3.ClampMagnitude(velocity/Max(.12f,speed),1);
        float front=Lerp(.522f,.219f,run);
        float width=f.width*Lerp(1,resident?.91f:.68f,activity);
        var lateral=facing*Vector3.right;
        var offset=motion*((front-2*since)*step);
        // Do not cross one foot through the other when changing direction.
        float cross=Vector3.Dot(lateral,offset);
        offset+=lateral*(Clamp(cross,-width*.59f,width*.59f)-cross);
        Ground(f,position+lateral*(f.side*width)+offset,Aim(f),out ankle,out rotation);
    }

    void SwingFoot(Leg f,float t,Vector3 target,Quaternion rotation,bool stride){
        float reach=Flat(target-f.departure).magnitude;
        float u=SmoothStep(0,1,t);
        float arc=Sin(PI*t);
        f.point=Vector3.Lerp(f.departure,target,u);
        f.turn=Quaternion.Slerp(f.release,rotation,u);
        f.toe=f.releaseToe*(1-S(0,.33f,t));
        float strength=Clamp01(reach/(.95f*size));
        f.point.y+=arc*arc*Min(.083f*size,.018f*size+.083f*reach);
        if(!stride)return;

        // Hip-driven FK in recovery. Flex the knee for clearance before
        // bringing the thigh through, then extend in preparation for loading.
        // At either end hand back to the vertical/terrain contact constraint.
        float drive=S(.0f,.40f,t)*(1-S(.57f,.995f,t))*strength;
        float foldUp=Sin(Clamp01(t/Lerp(.34f,.41f,steering))*PI*.5f);
        f.freeFold=Lerp(Clamp(f.releaseFold,12,64),59+run*37,foldUp)
            *(1-S(.28f,.87f,t))*strength;
        float hip=Lerp(-10,29,S(-.10f,.66f,t))+run*Lerp(-8,19,S(0,.64f,t));
        float fold=Lerp(31,61,S(-.06f,.33f,t))-45*S(.32f,.91f,t)
                 +run*(Lerp(7,36,S(0,.30f,t))-32*S(.28f,.88f,t));
        float forward=f.a*Sin(hip*Deg2Rad)+f.b*Sin((hip-fold)*Deg2Rad);
        float down=f.a*Cos(hip*Deg2Rad)+f.b*Cos((hip-fold)*Deg2Rad);
        var strideHip=position+facing*new Vector3(f.hip.x,0,f.hip.z);
        strideHip.y=ground+f.hip.y+Drop;
        var ankle=strideHip+direction*forward-Y*down;
        var correction=ankle-f.point;
        f.point+=direction*(Vector3.Dot(direction,correction)*drive);
        f.point.y+=correction.y*drive;
        float pitch=Lerp(resident?18:42+24*run,-9+4*run,S(.12f,.77f,t));
        f.turn=Quaternion.Slerp(f.turn,Aim(f)*Quaternion.AngleAxis(pitch,Vector3.right),drive);
        // A single mid-swing probe catches raised roots between landings.
        Ground(f,f.point,facing,out var floorPoint,out var groundFrame);
        var tip=f.pad+Quaternion.AngleAxis(-f.toe,Vector3.right)*(f.tip-f.pad);
        float height=(floorPoint.y+f.heel.y)-Min((f.turn*f.heel).y,(f.turn*tip).y);
        f.point.y=Max(f.point.y,height+arc*arc*.038f*size);
        f.pressure=S(.87f,1,t);
        f.freeFold=Max(f.freeFold,(14+run*15)*S(.61f,.975f,t));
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
        if(other.swinging || Flat(other.point-Rest(other)).sqrMagnitude>.000625f ||
            Quaternion.Angle(other.turn,Aim(other))>11)StopStep(1-stopping);
        else stopping=-1;
    }
    void StopStep(int side){
        var f=feet[side];
        stopping=side;f.Leave(0);
        Ground(f,Rest(f),Aim(f),out anchor,out alignment);
    }
}
