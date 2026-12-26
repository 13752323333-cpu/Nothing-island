using UnityEngine;

// Both travelers, their remote peers and the delayed reflection use the
// same visual pose. The motor owns collision, saving and chapter boundaries.
public sealed class Spirit {
    public readonly Transform root;
    public bool Male { get; private set; }
    readonly Transform body;
    readonly IslandPools lakes;
    readonly bool terrain;
    SpiritGestures gestures;
    readonly TravelerRig[] models=new TravelerRig[2];
    TravelerRig rig;
    internal TravelerRig CostumeRig=>rig;
    float lastPose=-100,lastHeading,sitPhase,handPhase,bank,skimPhase;
    float wingPhase,launchAge,impactAge,launchY,flightPhase,hopPhase;
    internal float WingPhase=>wingPhase;
    float smile,curiosity,focus;
    bool airborne;
    internal float leafBrush;
    public Spirit(Meadow world,bool guest=false):this(world,guest,guest){}
    public Spirit(bool male):this(null,false,male){}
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
        Male=male;
        gestures=new SpiritGestures(male);
        rig.model.gameObject.SetActive(true);
        lastPose=-100;
    }
    public void Cue(SpiritGestures.Gesture action)=>gestures.Cue(action);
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

    void Expression(float t,float dt,bool cut,float drift,float rush,float sit,float reach,float breath,
                    float listen,float spin,SpiritGestures.Pose acting){
        // Stagger the two travelers' blinks. Close quickly and reopen more
        // gradually, with an occasional small second blink after a glance.
        float cycle=Mathf.Repeat(t+(Male?1.73f:0),10.14f);
        float Blink(float at)=>Ease(at-.089f,at-.016f,cycle)-Ease(at+.021f,at+.159f,cycle);
        float blink=Mathf.Max(Blink(2.53f),Mathf.Max(Blink(6.73f),.77f*Blink(7.08f)));
        float quiet=sit*Ease(.36f,.78f,Mathf.Sin(t*1.14f));
        float close=Mathf.Max(blink,Mathf.Max(acting.close,Mathf.Max(quiet,.063f*rush)));
        float look=acting.focus+listen*.56f*Mathf.Sin(.82f*t+.47f)+.78f*spin+.26f*bank;
        float joy=.204f+.062f*breath+.129f*drift+.064f*rush+.39f*reach+.62f*acting.smile;
        joy*=1-.65f*sit;
        float brow=.115f+.071f*breath+.21f*listen+.24f*reach+acting.curiosity;
        float EaseTo(float a,float b,float speed)=>cut?b:Mathf.Lerp(a,b,1-Mathf.Exp(-dt*speed));
        // The pupils find the new direction just before the chin catches up.
        focus=EaseTo(focus,Mathf.Clamp(look,-1,1),21);
        smile=EaseTo(smile,Mathf.Clamp01(joy),8.8f);
        curiosity=EaseTo(curiosity,Mathf.Clamp01(brow),12);
        rig.Expression(close,smile,curiosity*(1-.57f*close),focus);
    }

    public void Put(Vector3 p,float heading,float speed,int mode,float t,float floor,float rainShot=-1,bool joined=false,bool hopping=false){
        bool air=mode==1,rest=mode==2,greet=mode==3;
        var pool=lakes?.At(p);
        float swim=pool==null?0:Ease(.12f,1.6f,pool.level-p.y);
        float drift=Ease(0,6.1f,speed);
        float rush=Ease(2,10,speed);
        float dt=t-lastPose;
        Vector3 travel=p-root.position;
        bool cut=dt<0 || dt>.22f || travel.sqrMagnitude>9;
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
        sitPhase=Approach(sitPhase,rest?1:0,.29f);
        handPhase=Approach(handPhase,greet?1:0,.21f);
        skimPhase=Approach(skimPhase,airborne||rest?0:Ease(.05f,3.7f,speed),.24f);
        hopPhase=Approach(hopPhase,hopping?1:0,.16f);
        float hop=Mathf.SmoothStep(0,1,hopPhase);
        float targetFlight=air?1:0;
        if(air && travel.y<0 && floor>-90)targetFlight=Mathf.Lerp(.29f,1,Ease(.04f,1.06f,p.y-floor));
        flightPhase=Approach(flightPhase,targetFlight,.25f);
        float sit=Mathf.SmoothStep(0,1,sitPhase);
        float reach=Mathf.SmoothStep(0,1,handPhase)*(1-sit);
        float depart=Ease(.04f,.21f,launchAge);
        float lift=Mathf.SmoothStep(0,1,flightPhase)*depart*(1-swim);
        float load=Ease(0,.074f,launchAge)*(1-Ease(.074f,.17f,launchAge));
        float absorb=Ease(0,.09f,impactAge)*(1-Ease(.09f,.29f,impactAge));
        float tuck=load+.77f*absorb;
        bank=Mathf.Lerp(bank,spin,cut?1:1-Mathf.Exp(-dt*8));
        float skim=Mathf.SmoothStep(0,1,skimPhase)*(1-lift)*(1-swim)*(1-sit)*(1-hop);
        float vertical=dt<.0001f?0:travel.y/dt;
        float time=t+(Male?.83f:0);
        var acting=gestures.Step(dt,cut,speed,vertical,bank,skim,lift,swim,sit,reach,tuck,time);
        if(rainShot>=0)acting=RainFinale.Acting(rainShot,joined);

        float wind=Mathf.Sin(time*1.81f+p.x*.23f+p.z*.17f);
        float breath=Mathf.Sin(time*2.13f+.14f*Mathf.Sin(.87f*time));
        float rate=Mathf.Lerp(4.6f+2.85f*skim,12.3f-3.1f*rush,lift)+load*6;
        if(!cut)wingPhase=Mathf.Repeat(wingPhase+dt*Mathf.Lerp(rate,2.41f,sit),2*Mathf.PI);
        float beat=Mathf.Sin(wingPhase+.16f*Mathf.Sin(time*1.65f));
        float tilt=Mathf.Lerp(-1.4f-8*skim-2.2f*rush+1.1f*breath,-12-34*rush,lift)-7*tuck;
        tilt=Mathf.Lerp(tilt,-17-19*drift+4*breath,swim);
        tilt=Mathf.Lerp(tilt,-5+1.4f*breath,sit)-6*Mathf.Sin(sit*Mathf.PI);
        root.SetPositionAndRotation(p,Quaternion.Euler(0,heading,0));
        if(!rest && terrain){
            float room=IslandContact.Reach(p+Vector3.up*1.36f,root.forward,1.24f,.34f);
            tilt*=Ease(.16f,.97f,room);
        }
        float twist=3.2f*reach+2*wind*(1-sit)+2.8f*bank;
        float roll=(1.8f*Mathf.Sin(1.38f*time)-bank*(7+12*lift))*(1-sit);
        body.localRotation=Quaternion.Euler(0,twist,roll)*Flex(tilt);
        float sway=.018f*(1-sit)*(1-lift)*Mathf.Sin(1.61f*time);
        body.localPosition=rig.hip-body.localRotation*rig.hip+new Vector3(sway,0,0);
        rig.chest.Rotate(Quaternion.Euler(-1.4f*breath,1.4f*wind,-roll*.14f));
        float pause=Mathf.Repeat(time,8.6f);
        float listen=(1-rush)*(1-swim)*(Ease(.52f,1.37f,pause)-Ease(2.26f,3.18f,pause)
            +.86f*(Ease(4.2f,5.32f,pause)-Ease(6.35f,7.28f,pause)));
        listen*=1-acting.attention;
        float turn=10*listen*Mathf.Sin(.82f*time)+bank*12-.52f*twist;
        float lean=5.6f*listen*Mathf.Sin(1.34f*time)-roll*.47f;
        float nod=1.34f*Mathf.Sin(time*2.13f-.48f)+.71f*Mathf.Sin(time*.97f);
        float look=Mathf.Lerp(1.4f-tilt+nod,12+32*rush+nod,lift);
        turn=Mathf.Lerp(Mathf.Lerp(turn,-8,reach),-5+3*breath,sit)+acting.yaw;
        lean=Mathf.Lerp(Mathf.Lerp(lean,-4,reach),5+1.76f*breath,sit)+acting.lean;
        look=Mathf.Lerp(Mathf.Lerp(look,7-tilt+nod,reach),-3+nod,sit)+acting.pitch;
        var aim=Flex(look)*Quaternion.Euler(0,turn,lean);
        rig.neck.Rotate(Quaternion.Slerp(Quaternion.identity,aim,.29f));
        rig.head.Rotate(Quaternion.Slerp(Quaternion.identity,aim,.71f));
        Expression(t,dt,cut,drift,rush,sit,reach,breath,listen,spin,acting);

        float low=float.PositiveInfinity;
        for(int i=0;i<2;i++){
            var a=rig.sides[i];
            float s=i*2-1;
            // A stable leading leg and a soft trailing knee. The two legs
            // never trade support, even on a long uninterrupted glide.
            bool leading=(i==0)==Male;
            float kneeWave=Mathf.Sin(time*1.87f+s*.61f);
            float hipAngle=(leading?12:3)+1.7f*kneeWave-3*skim+14*tuck;
            float knee=(leading?-11:-36)-2.4f*breath-7*skim-26*tuck;
            float ankle=(leading?-27:-19)-3*kneeWave-6*skim;
            hipAngle=Mathf.Lerp(hipAngle,5-12*rush+s*4*breath,lift)+hop*(leading?19:7);
            knee=Mathf.Lerp(knee,-27+8*rush-s*5*wind,lift)-hop*21;
            ankle=Mathf.Lerp(ankle,-24-9*rush,lift);
            hipAngle=Mathf.Lerp(hipAngle,(i==1?124:116)+(Male?7:3),sit);
            knee=Mathf.Lerp(knee,(i==1?-86:-77)+(Male?6:3),sit)-14*Mathf.Sin(sit*Mathf.PI);
            ankle=Mathf.Lerp(ankle,-35,sit);
            a.thigh.Rotate(Quaternion.AngleAxis(s*(2.6f+3*sit),Vector3.forward)*Flex(hipAngle));
            a.calf.Rotate(Flex(knee));a.foot.Rotate(Flex(ankle));
            a.toes.Rotate(Flex(-5+3*breath-3*skim));
            a.petal.Rotate(Flex(Mathf.Lerp(-4-8*skim-10*lift+3*wind,86,sit))*
                Quaternion.AngleAxis(s*(3.5f+2.2f*breath+4*skim+10*sit),Vector3.forward));

            float driftArm=Mathf.Sin(time*2.13f+s*.72f);
            float shoulder=Mathf.Lerp(-6+2.6f*breath+3*driftArm,-19+8*rush+s*5*driftArm,lift)-10*skim;
            shoulder-=load*15-absorb*12;
            float elbow=12+3*s*breath+4*listen+4*skim;
            float palm=-4+4*Mathf.Sin(time*2.13f+s*.72f-.52f)-8*skim;
            float spread=Mathf.Lerp((Male?-3:-1.4f)+2.9f*driftArm+17*skim,21+4*driftArm+s*6*bank,lift)+hop*13;
            float wrist=4*Mathf.Sin(time*2.13f+s*.72f-.81f);
            if(swim>0){
                float stroke=time*3.1f+s*Mathf.PI*.5f;
                shoulder=Mathf.Lerp(shoulder,36+52*Mathf.Sin(stroke),swim);
                elbow=Mathf.Lerp(elbow,33+18*Mathf.Cos(stroke),swim);
                spread=Mathf.Lerp(spread,32+14*Mathf.Cos(stroke),swim);
            }
            float wave=Mathf.Sin(time*5.48f);
            shoulder=Mathf.Lerp(shoulder,i==1?-16:94+3*breath,reach);
            elbow=Mathf.Lerp(elbow,i==1?8:10+5*wave,reach)+17*Mathf.Sin(reach*Mathf.PI);
            palm=Mathf.Lerp(palm,i==1?2:10-6*wave,reach);
            spread=Mathf.Lerp(spread,i==1?8:9+5*driftArm,reach);
            wrist=Mathf.Lerp(wrist,i==1?4:18*wave,reach);
            shoulder=Mathf.Lerp(shoulder,(i==0?45:49)+.74f*breath,sit);
            elbow=Mathf.Lerp(elbow,61-1.18f*breath,sit);
            palm=Mathf.Lerp(palm,-36,sit);
            spread=Mathf.Lerp(spread,-7,sit)+15*Mathf.Sin(sit*Mathf.PI);
            wrist=Mathf.Lerp(wrist,-8,sit);
            var gesture=i==0?acting.left:acting.right;
            shoulder+=gesture.lift;elbow+=gesture.fold;spread+=gesture.spread;
            palm+=gesture.palm;wrist+=gesture.roll;
            float elapsed=cut?1:dt;
            var arms=Quaternion.AngleAxis(-s*28*sit,Vector3.up)*Quaternion.AngleAxis(s*spread,Vector3.forward);
            a.arm.Rotate(arms*Flex(shoulder),elapsed*437);
            a.forearm.Rotate(Quaternion.AngleAxis(-s*22*sit,Vector3.up)*Flex(elbow),elapsed*480);
            a.palm.Rotate(Flex(palm)*Quaternion.AngleAxis(s*wrist,Vector3.forward),elapsed*548);
            float curl=(1-reach)*(7+4*breath+6*skim+2*driftArm);
            for(int j=0;j<a.fingers.Length;j++)
                a.fingers[j].Rotate(Quaternion.AngleAxis(-s*curl*(j==4?-.26f:.68f+.12f*j),Vector3.forward));

            float clearance=1;
            if(terrain){
                var axis=root.TransformDirection(new Vector3(s*.7f,.08f,-.71f));
                float room=IslandContact.Reach(a.forewing.bone.position,axis,1.23f,.17f);
                clearance=Mathf.Clamp(room/1.18f,.19f,1);
            }
            a.extension=Mathf.Min(clearance,Mathf.MoveTowards(a.extension,1,elapsed*3.7f));
            float fold=12*leafBrush+26*(1-a.extension)+10*sit;
            float feather=-(acting.wing*.52f)+s*bank*7+1.6f*wind;
            float flap=(6+3.6f*skim+10*lift-3*sit)*beat;
            a.forewing.Rotate(Quaternion.Euler(4*breath-13*lift,s*(fold+feather+flap-6),s*(-3-4*beat)));
            a.hindwing.Rotate(Quaternion.Euler(-4*breath-6*lift,s*(fold+feather+flap*.71f-4*Mathf.Cos(wingPhase)),s*2));
            a.forewing.bone.localScale=a.hindwing.bone.localScale=Vector3.one*a.extension;
            if(lift<1 || sit>0){
                low=Mathf.Min(low,Mathf.Min(Gap(a.Heel,p.y,floor,sit>.2f),Gap(a.Tip,p.y,floor,sit>.2f)));
            }
        }
        // Hover only the artwork. Project both toe and heel probes onto the
        // slope without introducing a gait or changing the controller's Y.
        float floatHeight=.126f+.022f*breath+.009f*beat+.021f*skim-.043f*tuck;
        float seat=floor< -90?.015f:.084f+.006f*breath;
        float offset=lift>=1?0:Mathf.Lerp(floatHeight,seat,sit)-low;
        offset=Mathf.Lerp(offset,.072f+.036f*Mathf.Sin(time*4),lift);
        float hold=(1-depart)*Mathf.Clamp(p.y-launchY,0,1.4f);
        body.localPosition+=Vector3.up*(offset-hold);
    }
}
