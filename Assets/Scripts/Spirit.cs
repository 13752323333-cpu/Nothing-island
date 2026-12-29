using UnityEngine;

// Both travelers, their remote peers and the delayed reflection use the
// same visual pose. The motor owns collision, saving and chapter boundaries.
public sealed partial class Spirit {
    public readonly Transform root;
    public bool Male { get; private set; }
    readonly Transform body;
    readonly IslandPools lakes;
    readonly bool terrain;
    SpiritGestures gestures;
    readonly TravelerRig[] models=new TravelerRig[2];
    TravelerRig rig;
    internal FootTravel stride { get; private set; }
    internal bool Walking=>stride.Mix>.99f;
    internal TravelerRig CostumeRig=>rig;
    public TravelerWardrobe Wardrobe=>rig.wardrobe;
    float lastPose=-100,lastHeading,sitPhase,handPhase,bank,skimPhase,saddlePhase;
    float wingPhase,launchAge,impactAge,launchY,flightPhase,hopPhase;
    internal float WingPhase=>wingPhase;
    const float DefaultSmile=.94f;
    public const float FlightSwingPeriod=3.12f;
    float smile,lipMotion,curiosity,focus;
    bool airborne;
    internal float leafBrush;
    internal InkDuel Casting;
    internal InkSigns Signs;
    public Spirit(Meadow world,bool guest=false):this(world,guest,guest){}
    public Spirit(bool male,IslandPools water=null,bool terrainContact=false):this(null,false,male){
        lakes=water;terrain=terrainContact;
    }
    public Spirit(Meadow world,bool guest,bool male){
        terrain=world!=null;
        lakes=world?.pools;
        root=new GameObject(guest?"Companion":"Lumen").transform;
        body=new GameObject("Glide").transform;
        body.SetParent(root,false);
        SetAppearance(male);
        if(guest && world!=null)world.Part("Seed",root,new Vector3(0,2.17f,0)).localScale=Vector3.one*.46f;
    }
    public void SetAppearance(bool male){
        if(rig!=null && Male==male)return;
        var next=models[male?1:0]??=new TravelerRig(body,male);
        if(rig!=null)rig.model.gameObject.SetActive(false);
        rig=next;
        stride=new FootTravel(rig.sides[0].leg,rig.sides[1].leg);
        Male=male;
        gestures=new SpiritGestures(male);
        focus=curiosity=lipMotion=0;
        smile=DefaultSmile;
        rig.Expression(0,smile,0,0);
        rig.model.gameObject.SetActive(true);
        lastPose=-100;
    }
    public void Cue(SpiritGestures.Gesture action)=>gestures.Cue(action);
#if UNITY_EDITOR
    // Drive the gameplay pulse for the editor reel and rig checks, without
    // spawning projectiles or requiring a live player or encounter.
    public void PreviewCast(float dt,int sign=-1,bool duel=false){
        if(duel && Casting==null){
            Casting=new InkDuel();
            Casting.Begin(0,Vector3.zero,Vector3.zero,Vector3.forward);
        }
        if(!duel)Casting=null;
        Signs??=new InkSigns();
        Signs.Tick(dt);
        if(sign>=0)Signs.BeginMotion(sign);
    }
#endif
    internal Vector3 Palm(int i)=>rig.sides[i].Hand;
    public Vector3 Sole(int i){
        var side=rig.sides[i];
        return side.Tip.y<side.Heel.y?side.Tip:side.Heel;
    }
    static Quaternion Flex(float angle)=>Quaternion.AngleAxis(-angle,Vector3.right);
    static float Ease(float start,float end,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,x));
    float Gap(Vector3 point,float baseline,float floor,bool seated){
        if(seated||!terrain||floor< -90)return point.y-baseline;
        float slope=IslandContact.Surface(point,.44f)-floor;
        return point.y-baseline-(Mathf.Abs(slope)<.22f?slope:0);
    }

    readonly Quaternion[] stepPose=new Quaternion[8];
    float groundOffset,brace,castTurn;
    void GroundPose(float mix,bool land,float other,float tuck,float dt){
        // Give both sides of the handoff the same extension limit.
        // Keep a soft knee when passing over the foot and at rest.
        float extension=Mathf.Lerp(1,stride.WalkWeight,stride.Move);
        if(land){
            float baseY=stride.Level;
            float previous=groundOffset;
            groundOffset=baseY+stride.Drop-.051f*tuck;
            float shift=0;
            for(int i=0;i<2;i++){
                var a=rig.sides[i];
                shift=Mathf.Min(shift,a.leg.Ceiling(a.thigh.bone.position+Vector3.up*groundOffset,extension));
            }
            groundOffset+=Mathf.Max(-.23f,shift);
            if(dt>0 && mix>.999f)groundOffset=Mathf.Min(previous+dt*.87f,groundOffset);
        }
        var flat=body.localPosition;
        body.localPosition=flat+Vector3.up*groundOffset;
        for(int i=0;i<2;i++){
            var a=rig.sides[i];
            int index=i*4;
            var thigh=a.thigh.bone.localRotation;
            var calf=a.calf.bone.localRotation;
            var foot=a.foot.bone.localRotation;
            var toes=a.toes.bone.localRotation;
            if(land){
                var leg=a.leg;
                leg.Solve(a.thigh.bone.position,root.rotation,out var upper,out var lower,extension);
                a.thigh.SetFrame(upper);
                a.calf.SetFrame(lower);
                a.foot.SetFrame(leg.turn);
                a.toes.Rotate(Flex(leg.toe));
                stepPose[index]=a.thigh.bone.localRotation;
                stepPose[index+1]=a.calf.bone.localRotation;
                stepPose[index+2]=a.foot.bone.localRotation;
                stepPose[index+3]=a.toes.bone.localRotation;
            }
            if(mix<1){
                a.thigh.bone.localRotation=Quaternion.Slerp(thigh,stepPose[index],mix);
                a.calf.bone.localRotation=Quaternion.Slerp(calf,stepPose[index+1],mix);
                a.foot.bone.localRotation=Quaternion.Slerp(foot,stepPose[index+2],mix);
                a.toes.bone.localRotation=Quaternion.Slerp(toes,stepPose[index+3],mix);
            }
        }
        body.localPosition=flat+Vector3.up*Mathf.Lerp(other,groundOffset,mix);
    }

    // The zero end of Open smile is the authored lip-contact pose. Hold
    // that exact shape briefly, then part the lips more slowly. Drive the
    // pauses from pose time so turns, speed changes and stops don't restart them.
    float LipContact(float t){
        float phase=Mathf.Repeat(t-(Male?.87f:0),14.6f);
        float shortRest=Ease(1.66f,2.35f,phase)-Ease(2.91f,3.86f,phase);
        float longRest=Ease(8.12f,9.04f,phase)-Ease(10.27f,11.35f,phase);
        return shortRest+longRest;
    }

    void Expression(float t,float dt,bool cut,float drift,float rush,float sit,float reach,float breath,
                    float listen,float spin,SpiritGestures.Pose acting,bool scripted){
        // Stagger the two travelers' blinks. Close quickly and reopen more
        // gradually, with an occasional small second blink after a glance.
        float cycle=Mathf.Repeat(t+(Male?1.73f:0),10.14f);
        float Blink(float at)=>Ease(at-.089f,at-.016f,cycle)-Ease(at+.021f,at+.159f,cycle);
        float blink=Mathf.Max(Blink(2.53f),Mathf.Max(Blink(6.73f),.77f*Blink(7.08f)));
        float quiet=sit*Ease(.36f,.78f,Mathf.Sin(t*1.14f));
        float close=Mathf.Max(blink,Mathf.Max(acting.close,Mathf.Max(quiet,.063f*rush)));
        float look=acting.focus+listen*.56f*Mathf.Sin(.82f*t+.47f)+.78f*spin+.26f*bank;
        // Start in the same open smile as character selection. Subtle
        // breathing and gaze shifts leave room for greetings to brighten it.
        float beat=Mathf.Sin(t*1.43f+.61f*breath);
        float joy=DefaultSmile+.033f*breath+.021f*beat-.119f*listen
                 +.032f*drift*beat+.024f*rush+.112f*reach+.154f*acting.smile;
        joy*=1-.258f*sit;
        float brow=.115f+.071f*breath+.21f*listen+.24f*reach+acting.curiosity;
        float EaseTo(float a,float b,float speed)=>cut?b:Mathf.Lerp(a,b,1-Mathf.Exp(-dt*speed));
        // The pupils find the new direction just before the chin catches up.
        focus=EaseTo(focus,Mathf.Clamp(look,-1,1),21);
        // Smooth the expression independently of lip contact. Smoothing
        // the product would leave a slit even at the closed end of the curve.
        smile=cut?DefaultSmile:EaseTo(smile,Mathf.Clamp01(joy),joy>smile?7.2f:4.6f);
        lipMotion=cut?0:Mathf.MoveTowards(lipMotion,scripted?0:1,dt/.85f);
        float contact=LipContact(t)*Mathf.SmoothStep(0,1,lipMotion)*(1-reach);
        curiosity=EaseTo(curiosity,Mathf.Clamp01(brow),12);
        rig.Expression(close,smile*(1-contact),curiosity*(1-.57f*close),focus);
    }

    public void Put(Vector3 p,float heading,float speed,int mode,float t,float floor,float rainShot=-1,bool joined=false,bool hopping=false,bool onFoot=false,bool riding=false){
        // A duel shot also rings the world bell. Its one-second wave
        // would otherwise lift the hand again during attack recovery.
        bool air=mode==1,rest=mode==2,greet=mode==3 && Casting?.Active!=true;
        var pool=lakes?.At(p);
        float swim=pool==null?0:Ease(.12f,1.6f,pool.level-p.y);
        float drift=Ease(0,6.1f,speed);
        float rush=Ease(2,10,speed);
        float dt=t-lastPose;
        Vector3 travel=p-root.position;
        bool cut=dt<0 || dt>.22f || travel.sqrMagnitude>(riding?36:9);
        // Keep the motor responsive to a direction reversal. The pelvis
        // turns over several weight transfers, never in a single tick.
        if(!cut && onFoot && !air && !hopping && !rest && swim<.1f)
            heading=Mathf.MoveTowardsAngle(lastHeading,heading,dt*265);
        float spin=cut||dt<.0001f?0:Mathf.Clamp(Mathf.DeltaAngle(lastHeading,heading)/(dt*250),-1,1);
        lastPose=t;lastHeading=heading;
        if(cut){
            launchAge=impactAge=1;bank=0;dt=0;
            wingPhase=Mathf.Repeat(t*4.25f+(Male?.89f:0),2*Mathf.PI);
            foreach(var side in rig.sides)side.extension=1;
        }else{
            if((air || hopping)!=airborne){
                launchAge=(air || hopping) && travel.y>0 && swim<.1f?0:1;
                impactAge=air||hopping||swim>.1f?1:0;
                launchY=root.position.y;
            }
            launchAge=Mathf.Min(1,launchAge+dt);
            impactAge=Mathf.Min(1,impactAge+dt);
        }
        airborne=air || hopping;
        float Approach(float value,float target,float seconds)=>cut?target:Mathf.MoveTowards(value,target,dt/seconds);
        bool firm=onFoot && !airborne && swim<.1f && rainShot<0;
        supportWeight=Approach(supportWeight,firm?1:0,.24f);
        sitPhase=Approach(sitPhase,rest?1:0,firm?(rest?.89f:.76f):.52f);
        handPhase=Approach(handPhase,greet?1:0,.4f);
        skimPhase=Approach(skimPhase,airborne||rest?0:Ease(.05f,3.7f,speed),.31f);
        hopPhase=Approach(hopPhase,hopping?1:0,.16f);
        float hop=Mathf.SmoothStep(0,1,hopPhase);
        float targetFlight=air?1:0;
        if(air && travel.y<0 && floor>-90)targetFlight=Mathf.Lerp(.29f,1,Ease(.04f,1.06f,p.y-floor));
        flightPhase=Approach(flightPhase,targetFlight,.3f);
        float sit=Mathf.SmoothStep(0,1,sitPhase);
        saddlePhase=Approach(saddlePhase,riding?1:0,riding?.427f:.357f);
        float saddle=sit*Mathf.SmoothStep(0,1,saddlePhase);
        float breeze=saddle*Ease(11,52,dt>0?travel.magnitude/dt:0);
        float reach=Mathf.SmoothStep(0,1,handPhase)*(1-sit);
        float depart=Ease(.04f,.21f,launchAge);
        float lift=Mathf.SmoothStep(0,1,flightPhase)*depart*(1-swim);
        float load=Ease(0,.098f,launchAge)*(1-Ease(.098f,.218f,launchAge));
        float absorb=Ease(0,.108f,impactAge)*(1-Ease(.108f,.31f,impactAge));
        float tuck=.78f*load+.65f*absorb;
        bank=Mathf.Lerp(bank,spin,cut?1:1-Mathf.Exp(-dt*8));
        float skim=Mathf.SmoothStep(0,1,skimPhase)*(1-lift)*(1-swim)*(1-sit)*(1-hop);
        float vertical=dt<.0001f?0:travel.y/dt;
        float time=t+(Male?.83f:0);
        var cast=rainShot>=0?default:new InkSigns.Cue(Signs,Casting);
        float casting=cast.weight;
        var acting=gestures.Step(dt,cut,speed,vertical,bank,skim,lift,swim,sit,reach,tuck,time,casting>0);
        // Keep the natural blink and look into the bank, without the long
        // eyes-closed rest that normally plays after sitting on a bench.
        if(riding){
            acting.close=0;acting.pitch=2*breeze;acting.lean=-2*bank;
            acting.yaw=6*bank;acting.smile+=.1f*breeze;
        }
        if(rainShot>=0)acting=RainFinale.Acting(rainShot,joined);
        cast.Accent(ref acting);
        brace=cut?cast.Brace:Mathf.MoveTowards(brace,cast.Brace,dt*6.7f);
        castTurn=cut?cast.Hip:Mathf.MoveTowards(castTurn,cast.Hip,dt*90);
        tuck+=brace*.91f*(1-sit)*(1-swim);

        float elapsed=cut?1:dt;
        WaterClock(time,speed,vertical,dt,cut);
        signal=greet?(cut?0:signal+dt):0;
        float tide=swimPhase*2*Mathf.PI;
        float power=Ease(.12f,2.91f,speed);
        float wind=Mathf.Sin(time*1.81f+p.x*.23f+p.z*.17f);
        float breath=Mathf.Sin(time*2.13f+.14f*Mathf.Sin(.87f*time));
        // A short power stroke lifts the body, then the wings narrow
        // into a quieter upstroke on the long fast glide.
        float rate=Mathf.Lerp(4.15f+2.31f*skim,10.33f-2.66f*rush,lift)+load*6.71f;
        if(!cut)wingPhase=Mathf.Repeat(wingPhase+dt*Mathf.Lerp(rate,2.41f,sit),2*Mathf.PI);
        float sweep=wingPhase+.128f*Mathf.Sin(time*1.65f)-.24f*lift*Mathf.Cos(wingPhase);
        float beat=Mathf.Sin(sweep);
        float followWing=Mathf.Sin(sweep-.51f-.13f*lift);
        float pendulum=time*(2*Mathf.PI/FlightSwingPeriod)+.12f*Mathf.Sin(.8f*time);
        float tilt=Mathf.Lerp(-1.4f-8*skim-2.2f*rush+1.1f*breath,
            -11-24*rush+1.65f*Mathf.Sin(pendulum+.8f),lift)-7*tuck;
        tilt+=lift*(.92f*Mathf.Sin(sweep-.51f)+1.16f*Mathf.Sin(pendulum-.17f));
        tilt=Mathf.Lerp(tilt,-24-42*power+2.94f*Mathf.Sin(tide*2)+buoyancy*13,swim);
        tilt=Mathf.Lerp(tilt,-5+1.4f*breath,sit)-6*Mathf.Sin(sit*Mathf.PI)-5.7f*breeze;
        root.SetPositionAndRotation(p,Quaternion.Euler(0,heading,0));
        if(!rest && terrain){
            float room=IslandContact.Reach(p+Vector3.up*1.36f,root.forward,1.24f,.34f);
            tilt*=Ease(.16f,.97f,room);
        }
        bool land=firm;
        stride.Advance(p,root.rotation,floor,terrain,dt,cut,land);
        float planted=Mathf.SmoothStep(0,1,stride.Mix);
        float walking=planted*stride.Move;
        float light=walking*stride.WalkWeight*(1-sit)*(1-reach)*(1-casting);
        tilt=Mathf.Lerp(tilt,-stride.Lean-.55f+.5f*breath-5*tuck,planted);
        // Fold over the feet before lowering the pelvis. On rising the
        // shoulders travel ahead of the hips to bring the weight back.
        float incline=Mathf.Sin(Mathf.PI*Ease(0,rest?.93f:1.08f,sitPhase));
        tilt-=planted*(17*incline+4*sit);
        float seatSide=Male?-1:1;
        float twist=3.2f*reach+1.6f*wind*(1-sit)+2.8f*bank-3.7f*seatSide*sit;
        float roll=(1.2f*Mathf.Sin(1.38f*time)-bank*(5+7*lift)-acting.sway*2.2f)*(1-sit)-bank*4.2f*saddle;
        twist=Mathf.Lerp(twist,stride.Pelvis+reach*3.2f+.46f*wind,planted);
        roll=Mathf.Lerp(roll,stride.Bank-bank*1.7f-acting.sway,planted);
        twist+=castTurn*(1-.59f*walking)+swim*power*5*Mathf.Sin(tide-.38f);
        roll+=swim*power*6.6f*Mathf.Cos(tide-.24f);
        float evade=Signs?.dodge.Active==true?Mathf.Sin(Mathf.PI*Signs.dodge.Age/InkDodge.Duration):0;
        float slip=0;
        if(evade>0){
            var local=root.InverseTransformDirection(Signs.dodge.Direction);
            slip=local.x*evade;
            tilt-=(11+local.z*7)*evade;
            roll-=slip*17;twist+=slip*9;
        }
        body.localRotation=Quaternion.Euler(0,twist,roll)*Flex(tilt);
        float sway=(.016f*Mathf.Sin(1.61f*time)+.019f*acting.sway)*(1-sit)*(1-lift);
        sway=Mathf.Lerp(sway,stride.Sway+.006f*breath+.011f*acting.sway,planted);
        body.localPosition=rig.hip-body.localRotation*rig.hip+new Vector3(sway,0,0);
        // Let the sternum lift as the stance leg carries the body past
        // the foot. Keep head tracking independent of this small rebound.
        float rise=light>0?-Mathf.Cos((stride.Phase-.047f)*4*Mathf.PI):0;
        float wake=light>0?-Mathf.Cos((stride.Phase-.094f)*4*Mathf.PI):0;
        float collar=light>0?light*stride.Swing(1,-.023f):0;
        float petals=light>0?light*stride.Swing(1,.088f):0;
        rig.chest.Follow(Quaternion.Euler(acting.bend-1.26f*breath-light*(1.98f+.73f*rise),
            1.4f*wind+acting.twist+swim*(4+5*power)*Mathf.Sin(tide)-planted*1.87f*stride.Pelvis,
            -roll*(.14f+.66f*planted)+acting.sway*1.5f),elapsed,17+10*casting+19*walking,122+96*casting+147*walking);
        float pause=Mathf.Repeat(time,8.6f);
        float listen=(1-rush)*(1-swim)*(Ease(.52f,1.37f,pause)-Ease(2.26f,3.18f,pause)
            +.86f*(Ease(4.2f,5.32f,pause)-Ease(6.35f,7.28f,pause)));
        listen*=(1-acting.attention)*(1-.84f*walking);
        float turn=10*listen*Mathf.Sin(.82f*time)+bank*12-.52f*twist;
        float lean=5.6f*listen*Mathf.Sin(1.34f*time)-roll*.47f;
        float nod=1.34f*Mathf.Sin(time*2.13f-.48f)+.71f*Mathf.Sin(time*.97f);
        float look=Mathf.Lerp(1.4f-tilt+nod,11+20*rush+nod,lift);
        look=Mathf.Lerp(look,18+11*power+.6f*nod-.48f*buoyancy,swim);
        turn-=swim*power*7.8f*Mathf.Sin(tide);
        turn=Mathf.Lerp(Mathf.Lerp(turn,-8,reach),-5+3*breath,sit)+acting.yaw;
        lean=Mathf.Lerp(Mathf.Lerp(lean,-4,reach),5+1.76f*breath,sit)+acting.lean;
        look=Mathf.Lerp(Mathf.Lerp(look,7-tilt+nod,reach),-3+nod,sit)+acting.pitch;
        var aim=Flex(look)*Quaternion.Euler(0,turn,lean);
        if(planted>0){
            var gaze=Flex(look+tilt+.92f*light)*Quaternion.Euler(0,turn+.52f*twist,lean+.47f*roll);
            var level=Quaternion.Inverse(rig.chest.Frame)*root.rotation*gaze;
            aim=Quaternion.Slerp(aim,level,planted*(.91f-.35f*acting.attention));
        }
        rig.neck.Follow(Quaternion.Slerp(Quaternion.identity,aim,.29f),elapsed,19+15*walking,104);
        rig.head.Follow(Quaternion.Slerp(Quaternion.identity,aim,.71f),elapsed,22,202);
        Expression(t,dt,cut,drift,rush,sit-saddle,reach,breath,listen,spin,acting,rainShot>=0);

        float locks=Mathf.Max(swim,Mathf.Max(sit,Mathf.Max(reach,lift)));
        // Time drives the swing even when the character hovers in place.
        // Ease it out on landing and into the authored swim and seated poses.
        float swing=(lift*(1-.13f*rush)+.31f*skim)*(1-hop);
        float low=float.PositiveInfinity;
        for(int i=0;i<2;i++){
            var a=rig.sides[i];
            float s=i*2-1;
            // The ankle line stays close to the centre of the body. Leave
            // depth between the two feet instead of spreading them sideways.
            bool leading=(i==0)==Male;
            float kneeWave=Mathf.Sin(time*1.87f+s*.61f);
            float hipAngle=(leading?8.6f:4.4f)+1.35f*kneeWave-3*skim+14*tuck;
            float knee=(leading?-10:-29.55f)-1.85f*breath-4*skim-26*tuck;
            float ankle=(leading?-39.5f:-32)-1.7f*kneeWave-3*skim;
            // A slow updraft folds the trailing leg. As the wings catch
            // the wind, extend both insteps without locking the knees.
            hipAngle=Mathf.Lerp(hipAngle,(leading?7.8f:3.2f)-8*rush+1.6f*kneeWave,lift)+hop*(leading?19:7);
            knee=Mathf.Lerp(knee,(leading?-14+5*rush:-36.2f+13*rush)-2*wind,lift)-hop*21;
            ankle=Mathf.Lerp(ankle,(leading?-46:-39)-4*rush-.8f*breath,lift);
            // Both thighs swing together. The rear leg follows with a
            // growing delay through the knee, ankle and tips of the toes.
            // The slower pendulum continues through banking. A smaller,
            // quicker leg extension follows the beat that pushed the air.
            float phase=pendulum-(leading?0:.12f);
            float recovery=lift*Mathf.Sin(sweep-.71f);
            hipAngle+=.41f*recovery;
            knee+=.63f*recovery;
            hipAngle+=4.7f*swing*Mathf.Sin(phase);
            knee+=(leading?4:5.3f)*swing*Mathf.Sin(phase-(leading?.46f:.62f));
            float footPhase=phase-(leading?1.02f:1.41f);
            ankle+=7.1f*swing*Mathf.Sin(footPhase);
            hipAngle=Mathf.Lerp(hipAngle,(i==1?106:101)+(Male?2:0),sit);
            knee=Mathf.Lerp(knee,(i==1?-58:-48)+(Male?1:0),sit)-14*Mathf.Sin(sit*Mathf.PI);
            ankle=Mathf.Lerp(ankle,leading?-39:-32,sit);
            // A single undulation travels down both legs in the water.
            // At rest the knees lean to the same side and the heels offset.
            float kick=2*tide-.41f;
            float effort=.52f+.48f*power;
            hipAngle=Mathf.Lerp(hipAngle,(leading?3:-2)+effort*8*Mathf.Sin(kick),swim);
            knee=Mathf.Lerp(knee,(leading?-17:-30)+effort*9*Mathf.Sin(kick-.83f),swim);
            ankle=Mathf.Lerp(ankle,-44+effort*6*Mathf.Sin(kick-1.64f),swim);
            float gather=1-sit;
            float thighRoll=(Male?-3.16f:-2.79f)-.22f*skim-.46f*lift;
            float shinRoll=(Male?-1.24f:-1.05f)-.35f*skim-.45f*lift;
            // Settle both legs just forward of the pad. Relax the outside
            // foot a little as the mount leans into a turn.
            hipAngle+=saddle*(5.4f+1.8f*breeze-s*2.2f*bank);
            knee+=saddle*(2.8f+s*bank*2.3f);
            hipAngle+=14*evade+s*slip*7;
            knee-=21*evade;
            thighRoll-=4*evade;
            var seatTurn=Quaternion.AngleAxis((seatSide*7-s*2.56f)*sit+saddle*(s*15.6f-seatSide*7),Vector3.up);
            a.thigh.Rotate(seatTurn*Quaternion.AngleAxis(s*thighRoll*gather,Vector3.forward)*Flex(hipAngle));
            a.calf.Rotate(Quaternion.AngleAxis(s*shinRoll,Vector3.forward)*Flex(knee));
            a.foot.Rotate(Flex(ankle)*Quaternion.Euler(0,-s*6*gather,s*3.3f*gather));
            float toeSwing=1.55f*swing*(1-sit)*(1-swim)*Mathf.Sin(footPhase-.42f);
            a.toes.Rotate(Flex(-1.9f+1.04f*breath-1.12f*skim+toeSwing));
            // Let the toe pads settle as the ankles ease out of the glide.
            // All toes travel with the forefoot. The small toes relax last.
            for(int j=0;j<a.digits.Length;j++){
                float ripple=Mathf.Sin(time*1.89f-.21f*j+.35f*s);
                float point=(1.3f+.28f*j)*(.6f+lift+.43f*skim+.31f*ripple)-1.25f*sit;
                a.digits[j].Follow(Flex(-point*(1-planted)),elapsed,14-j,62);
            }
            float trail=s*petals;
            a.petal.Rotate(Flex(Mathf.Lerp(-2-3*skim+(3+4*rush)*lift+1.55f*wind,0,sit)-3.7f*trail)*
                Quaternion.AngleAxis(s*(2.2f+1.7f*breath+2*skim)*(1-sit),Vector3.forward));

            // Let the elbows trail below the shoulders. Keep a soft bend
            // through the glide, with the wrists following the same arc.
            float armPhase=time*1.83f+s*.58f;
            float driftArm=Mathf.Sin(armPhase);
            float shoulder=Mathf.Lerp(-7+2*breath+2*driftArm,-13-2*rush+2*driftArm,lift)-7*skim;
            shoulder+=-load*13+absorb*10+1.6f*lift*Mathf.Sin(pendulum+s*.17f);
            float elbow=(leading?17:15)+2*s*breath+2*listen+3*skim+lift*(6-2*rush);
            float palm=-1+1.9f*Mathf.Sin(armPhase-.52f)-2*skim;
            float spread=Mathf.Lerp((Male?-3:-1.4f)+2*driftArm+8*skim,
                10+3*rush+2*driftArm+s*(2+3*bank),lift)+hop*9;
            float wrist=1.4f+1.8f*Mathf.Sin(armPhase-.81f);
            if(planted>0){
                // Opposite arm leads the step. Short relative delays create
                // follow-through without offsetting the footfall clock.
                float run=stride.Run;
                float waveArm=stride.Swing((int)s,.012f);
                float waveElbow=stride.Swing((int)s,.062f);
                float waveHand=stride.Swing((int)s,.104f);
                shoulder=Mathf.Lerp(shoulder,-8-13*run+waveArm*(23+19*run)+breath,planted);
                elbow=Mathf.Lerp(elbow,10+50*run+waveElbow*(8+9*run)+breath,planted);
                spread=Mathf.Lerp(spread,(Male?-13:-11)+4*run+2*waveElbow+breath,planted);
                palm=Mathf.Lerp(palm,-3+waveHand*(5+3*run),planted);
                wrist=Mathf.Lerp(wrist,1+.9f*breath-4*waveHand,planted);
                // Keep a loose bend on the backswing. As the hand travels
                // forward the elbow folds and the palm turns slightly in.
                shoulder+=light*((Male?-.3f:1.6f)-4.5f*waveArm);
                elbow+=light*(8.9f+2.5f*waveElbow);
                spread+=light*(1.8f-3.5f*waveElbow);
                palm-=light*(1.7f+3.8f*waveHand);
                wrist+=light*(1.5f+3.3f*waveHand);
            }
            if(swim>0)Paddle(i,swim,power,ref shoulder,ref elbow,ref spread,ref palm,ref wrist);
            if(reach>0)Answer(i,reach,breath,ref shoulder,ref elbow,ref spread,ref palm,ref wrist);
            shoulder=Mathf.Lerp(shoulder,(Male?44f:46.5f)+i*1.25f+.54f*breath,sit);
            elbow=Mathf.Lerp(elbow,(Male?37.5f:44f)-1.8f*i-.61f*breath,sit);
            palm=Mathf.Lerp(palm,-24,sit);
            spread=Mathf.Lerp(spread,Male?1f:1.8f,sit)+15*Mathf.Sin(sit*Mathf.PI);
            wrist=Mathf.Lerp(wrist,-6,sit);
            shoulder-=saddle*(20.5f+s*bank*6.3f)-4*breeze;
            elbow-=saddle*(Male?17:20);
            palm+=saddle*13;
            spread+=saddle*(5.2f-s*bank*4.3f)+breeze*12;
            var gesture=i==0?acting.left:acting.right;
            shoulder+=gesture.lift;elbow+=gesture.fold;spread+=gesture.spread;
            palm+=gesture.palm;wrist+=gesture.roll;
            cast.Pose(i,ref shoulder,ref elbow,ref spread,ref palm,ref wrist,ref gesture);
            shoulder-=24*evade+s*slip*11;
            elbow+=17*evade;
            spread+=14*evade;
            // Targets are relative to the fitted rest angles, not world
            // Euler angles. Guard the final sum after layering gestures.
            shoulder=Mathf.Clamp(shoulder,-56,147);
            elbow=Mathf.Clamp(elbow,3,102);
            spread=Mathf.Clamp(spread,-21,73);
            palm=Mathf.Clamp(palm,-26,23);
            wrist=Mathf.Clamp(wrist,-19,19);
            gesture.turn=Mathf.Clamp(gesture.turn,-70,73);
            gesture.across=Mathf.Clamp(gesture.across,-32,42);
            locks=Mathf.Max(locks,Ease(4,35,shoulder));
            float invite=i==0?reach:0;
            float cup=s*(gesture.turn+65*invite-8*swim-32*sit);
            float high=Ease(35,98,Mathf.Max(spread,shoulder));
            float wrap=seatSide*5*sit;
            // A small clavicle lift leads the elbow. Split palm rotation
            // between the forearm and wrist to keep the hand rounded.
            float lead=s*collar;
            a.clavicle.Follow(Quaternion.Euler(0,-s*(2*reach+4*high+2.9f*lead),
                s*(5*high+.9f*breath-2.8f*light+.82f*lead)),elapsed,22,103);
            var arms=Quaternion.AngleAxis(wrap+s*(cast.Fan(i)-(Male?16:15)*sit),Vector3.up)*Quaternion.AngleAxis(s*spread,Vector3.forward);
            var forearm=Quaternion.AngleAxis(-s*((Male?20:19)*sit+gesture.across+4*trail),Vector3.up)*Flex(elbow);
            var bend=Flex(palm)*Quaternion.AngleAxis(s*wrist,Vector3.forward);
            var lower=forearm*Quaternion.AngleAxis(.59f*cup,a.forearmAxis);
            var hand=bend*Quaternion.AngleAxis(.41f*cup,a.handAxis);
            var upper=cast.Align(a,root,i,arms*Flex(shoulder),lower,hand);
            a.upperStart=a.arm.bone.localRotation;
            a.lowerStart=a.forearm.bone.localRotation;
            a.arm.Follow(upper,elapsed,14+7*casting+15*walking,Mathf.Min(425,235+185*casting+183*walking));
            a.forearm.Follow(lower,elapsed,13+7*casting+11*walking,Mathf.Min(407,240+120*casting+145*walking));
            a.palm.Follow(hand,elapsed,11+6*casting,185+95*casting);
            float relax=Mathf.Clamp01(1-gesture.open-.88f*invite-.58f*swim);
            float curl=(5.3f+1.84f*breath+2.2f*skim+1.3f*driftArm)*relax;
            float extend=1-relax;
            float foldFingers=.86f*relax+.056f*skim;
            for(int j=0;j<a.fingers.Length;j++){
                // Distribute curvature between the metacarpal joint and
                // the two phalanges. The fingertips follow the palm.
                bool thumb=j==4;
                float arc=thumb?-1.4f-.14f*curl:(.39f+.12f*j)*curl-extend*(1.8f+2.4f*j);
                float curlSign=cast.Finger(j,i);
                arc+=.47f*curlSign;
                var axis=a.knuckleAxis;
                // The open hand fans out to greet. At rest, bring the
                // fingertips together, little finger curving in last.
                float gatherAngle=j switch {0=>2.7f,1=>.41f,2=>-1.95f,3=>-5.8f,_=>5.4f};
                var align=Quaternion.AngleAxis(gatherAngle*foldFingers,a.fanAxis);
                a.fingers[j].Follow(align*Quaternion.AngleAxis(arc,axis),elapsed,15-.78f*j,155);
                float bendAmount=(.68f+.133f*j)*curl+sit*(thumb?1.2f:4.5f)-extend*(9.4f+1.7f*j);
                if(!thumb)
                    a.knuckles[j].Follow(Quaternion.AngleAxis(Mathf.Clamp(bendAmount+curlSign,-14,76),axis),elapsed,13-.82f*j,172);
                float end=thumb?.32f*curl+1.1f:(bendAmount+curlSign)*.58f;
                a.tips[j].Follow(Quaternion.AngleAxis(end,axis),elapsed,11-.68f*j,142);
            }

            float clearance=1;
            if(terrain){
                var axis=root.TransformDirection(new Vector3(s*.7f,.08f,-.71f));
                float room=IslandContact.Reach(a.forewing.bone.position,axis,1.23f,.17f);
                clearance=Mathf.Clamp(room/1.18f,.19f,1);
            }
            a.extension=Mathf.Min(clearance,Mathf.MoveTowards(a.extension,1,elapsed*3.7f));
            float fold=12*leafBrush+26*(1-a.extension)+10*sit+17*swim+6*lift;
            float feather=-(acting.wing*.52f)+s*bank*7+1.6f*wind;
            float pulse=(5+3*skim+(10-4*rush)*lift+6*load+4*absorb-2*sit)*(1-.82f*swim);
            // The wings trail the rise of the hips. The rear pair reacts
            // a little later, retaining the slow beat between steps.
            float flap=pulse*beat+light*(2.9f*rise-2.3f);
            float returnFlap=pulse*(.79f*followWing-.18f*Mathf.Cos(sweep-.44f))+light*(2.4f*wake-1.4f);
            float twistTip=lift*(3.26f*Mathf.Cos(sweep-.45f)+s*bank*2.7f);
            a.forewing.Rotate(Quaternion.Euler(4*breath-(14+4*rush)*lift-27*swim+twistTip,s*(fold+feather+flap-6),s*(-3-4*beat+light*(1.67f*rise+2.4f))));
            a.hindwing.Rotate(Quaternion.Euler(-4*breath-6*lift-17*swim,s*(fold+feather+returnFlap),s*(2+2.4f*followWing+1.9f*light*wake)));
            a.forewing.bone.localScale=a.hindwing.bone.localScale=Vector3.one*a.extension;
            if(planted<1 && (lift<1 || sit>0)){
                low=Mathf.Min(low,Mathf.Min(Gap(a.Heel,p.y,floor,sit>.2f),Gap(a.Tip,p.y,floor,sit>.2f)));
            }
        }
        rig.GatherHair(locks,elapsed);
        rig.wardrobe.Drape(sit,Male?0:.095f*tuck+.16f*hop);
        // Hover only the artwork. Project both toe and heel probes onto the
        // slope without introducing a gait or changing the controller's Y.
        float floatHeight=.126f+.019f*breath+.006f*beat+.021f*skim-.043f*tuck;
        float seat=floor< -90?.015f:.084f+.006f*breath;
        float offset=lift>=1 || planted>=1?0:Mathf.Lerp(floatHeight,seat,sit)-low;
        offset=Mathf.Lerp(offset,.082f+.041f*Mathf.Sin(time*3.1f),lift);
        // In deep water the chest floats about a stable centre. A kick
        // changes the ankle path without dragging the eyes up and down.
        offset=Mathf.Lerp(offset,-.208f+.024f*Mathf.Sin(tide*2-.28f),swim*power);
        float hold=(1-depart)*Mathf.Clamp(p.y-launchY,0,1.4f);
        if(planted<=0)body.localPosition+=Vector3.up*(offset-hold);
        else GroundPose(planted,land,offset-hold,tuck,dt);
        Settle(sitPhase,supportWeight,floor< -90?p.y:floor,elapsed);
        if(saddle>0)SitAstride(saddle,elapsed);
    }
}
