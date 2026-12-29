#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEngine;
using static UnityEngine.Mathf;

// Isolated pose sampling. Use the real hold, cadence, pulse, ward, damage and
// bloom clocks, with no inventory, input, payments or save-game mutations.
internal sealed partial class InkDuel {
    internal void StudyClock(SpellForm cue,float age){
        Bloom=cue==SpellForm.Bloom?Max(0,.84f-age):0;
        GuardLength=.68f;
        Guard=cue==SpellForm.Guard?Max(0,GuardLength-age):0;
        Counter=cue==SpellForm.Parry?Max(0,1.1f-age):0;
        Hurt=cue==SpellForm.Hurt?Max(0,.4f-age):0;
    }
}

public static class CastingChecks {
    static readonly SpellForm[] Forms=(SpellForm[])Enum.GetValues(typeof(SpellForm));
    internal static void Pose(Spirit actor,SpellForm action,int frame,float dt,Vector3 p,float yaw=0,bool fly=false,float clock=0,float speed=0,InkArts arts=default){
        actor.Signs??=new InkSigns();
        actor.Casting??=new InkDuel();
        if(frame==-1 || frame==0){
            actor.Signs.ClearField();
            actor.Casting.Begin(0,p+Vector3.forward*7,p,Vector3.forward,arts);
        }
        var hand=actor.Signs;
        hand.Tick(dt);
        float t=frame*dt;
        actor.Casting.StudyClock(frame<0?SpellForm.Left:action,Max(t,0));
        if(action==SpellForm.Windup){
            hand.hold.Read(frame==0,t>=0 && t<.79f,true,dt);
        }else if(frame==0){
            if(action is SpellForm.Left or SpellForm.Right or SpellForm.Pair or SpellForm.Heavy or SpellForm.Counter){
                hand.rhythm.Land(action switch{SpellForm.Left=>1,SpellForm.Right=>2,SpellForm.Pair=>3,_=>4});
                hand.BeginMotion(0);
                hand.riposte=action==SpellForm.Counter;
            }else if(action!=SpellForm.Bloom && (int)action<(int)SpellForm.Right)hand.BeginMotion((int)action);
        }
        actor.Put(p,yaw,speed,fly?1:0,clock==0?t+12:clock,p.y-(fly?2:0),onFoot:!fly);
    }

    sealed class Sample {
        readonly TravelerRig.Joint[] joints;
        readonly Quaternion[] previous;
        internal float speed,spike,elbowLow=180,elbowHigh,wrist,ankle,clear=9,shift,reach;
        internal string bone;
        readonly Vector3[] start=new Vector3[2];
        internal Sample(TravelerRig rig){
            joints=rig.sides.SelectMany(a=>new[]{a.clavicle,a.arm,a.forearm,a.palm,a.thigh,a.calf,a.foot})
                .Concat(new[]{rig.chest,rig.head}).ToArray();
            previous=new Quaternion[joints.Length];
        }
        internal void Frame(Spirit who,int frame,int hz,bool fly){
            var rig=who.CostumeRig;
            for(int j=0;j<joints.Length;j++){
                var q=joints[j].bone.localRotation;
                if(frame>=0){
                    float turn=Quaternion.Angle(previous[j],q)*hz;
                    if(turn>speed){speed=turn;bone=joints[j].bone.name+"@"+frame;}
                    if(turn>spike && (j==1 || j==2 || j==3 || j==8 || j==9 || j==10))spike=turn;
                }
                previous[j]=q;
            }
            for(int i=0;i<2;i++){
                var a=rig.sides[i];var upper=a.forearm.bone.position-a.arm.bone.position;
                var lower=a.palm.bone.position-a.forearm.bone.position;
                var fingertip=a.fingers[1].bone.position-a.palm.bone.position;
                float elbow=Vector3.Angle(upper,lower);
                float wristAngle=Vector3.Angle(lower,fingertip);
                if(frame==-1)start[i]=who.root.InverseTransformPoint(a.Hand);
                if(frame<0)continue;
                elbowLow=Min(elbowLow,elbow);elbowHigh=Max(elbowHigh,elbow);
                wrist=Max(wrist,wristAngle);
                reach=Max(reach,(who.root.InverseTransformPoint(a.Hand)-start[i]).magnitude);
                clear=Min(clear,Vector3.Distance(a.Hand,rig.head.bone.position+Vector3.up*.135f));
                ankle=Max(ankle,Quaternion.Angle(a.calf.Frame,a.foot.Frame));
                if(!fly)shift=Max(shift,Vector3.Distance(a.foot.bone.position,a.leg.point));
            }
        }
        internal bool Valid=>wrist<32 && elbowLow>8 && elbowHigh<126 && clear>.175f
            && speed<1360 && spike<437 && reach>.066f && reach<1.65f && shift<.003f;
        public override string ToString()=>
            $"elbow {elbowLow:F1}..{elbowHigh:F1}, wrist {wrist:F1}, ankle {ankle:F1}, head gap {clear:F3}, arm speed {spike:F0}, peak {speed:F0} {bone}, shift {shift:F4}, reach {reach:F2}";
    }
    // Cancel from one sign into another while turning, stepping and
    // changing pace. The contact solver must keep its targets throughout.
    static void Chain(Spirit actor,int hz){
        var sample=new Sample(actor.CostumeRig);
        float dt=1f/hz;
        var p=Vector3.zero;
        int start=0;
        for(int j=0;j<Forms.Length;j++){
            var cue=Forms[j];
            int frames=RoundToInt(hz*(cue==SpellForm.Windup?.56f:.315f));
            for(int k=j==0?-hz/2:0;k<frames;k++){
                int frame=start+k;float age=frame*dt;
                float heading=31*Sin(2*age);
                float speed=Lerp(1.46f,4.2f,.5f-.5f*Cos(age*1.62f));
                p+=Quaternion.Euler(0,heading,0)*Vector3.forward*(speed*dt);
                Pose(actor,cue,k,dt,p,heading,false,32+age,speed);
                sample.Frame(actor,frame,hz,false);
            }
            start+=frames;
        }
        Debug.Log($"STEP chain {hz}Hz {sample}");
        if(!sample.Valid)throw new InvalidOperationException($"Unstable moving cast {hz}Hz {sample}");
    }
    // Pose and stress the same render path in headless batch. A full
    // free-casting pool plus every duel slot must fit without a resize.
    static void Geometry(Spirit actor){
        var shader=Resources.Load<Shader>("SpellGlass");
        if(!shader || !shader.isSupported || UnityEditor.ShaderUtil.ShaderHasError(shader))
            throw new InvalidOperationException("Spell glass shader failed");
        using var mesh=new SpellFigures();
        int peak=0;
        var partner=new Spirit(false);
        try{
            Pose(partner,SpellForm.Bamboo,-1,1f/60,Vector3.right*3);
            for(int k=0;k<=21;k++)Pose(partner,SpellForm.Bamboo,k,1f/60,Vector3.right*3);
            foreach(var cue in Forms){
                for(int k=-1;k<=63;k++){
                    Pose(actor,cue,k,1f/60,Vector3.zero);
                    if(k<0)continue;
                    if(k==12){
                        for(int j=0;j<actor.Signs.shots.Length;j++){
                            ref var bolt=ref actor.Signs.shots[j];
                            bolt.time=.91f;bolt.aim=j%3==0?Vector3.up:Vector3.forward;
                            bolt.at=new Vector3(j*.45f,1,1);
                            bolt.end=bolt.at+bolt.aim*29;
                            bolt.sign=cue==SpellForm.Crane?(int)cue:InkSigns.Rain;
                        }
                        for(int j=0;j<actor.Casting.Sparks.Length;j++){
                            ref var bolt=ref actor.Casting.Sparks[j];
                            bolt.Life=.59f;bolt.Velocity=Vector3.forward*25;
                            bolt.At=new Vector3(0,1,1+j*.58f);
                            bolt.Friendly=cue!=SpellForm.Hurt || j%3!=0;bolt.Lotus=true;bolt.Sign=InkSigns.Rain;
                        }
                    }
                    mesh.Draw(actor,actor.Casting,k/60f,partner);
                    mesh.Verify();
                    peak=Max(peak,mesh.Count);
                }
            }
        }finally{UnityEngine.Object.DestroyImmediate(partner.root.gameObject);}
        mesh.Draw(null,null,20);
        if(mesh.Count!=0 || peak==0)throw new InvalidOperationException("Missing casts or lingering effects");
        Debug.Log($"PASS spell mesh {peak} peak vertices, including simultaneous projectiles");
    }

    static void WeaponPoses(Spirit who,int hz,bool fly){
        var bag=new DewLedger{dew=400};
        var place=fly?Vector3.up*4:Vector3.zero;
        for(int id=1;id<=InkWeapon.Count;id++){
            bag.BuyWeapon(id-1,id);bag.EquipWeapon(id);
            var arts=new InkArts(bag);
            foreach(var cue in new[]{SpellForm.Left,SpellForm.Right,SpellForm.Pair}){
                var sample=new Sample(who.CostumeRig);
                for(int frame=-hz/3;frame<hz;frame++){
                    Pose(who,cue,frame,1f/hz,place,0,fly,arts:arts);
                    sample.Frame(who,frame,hz,fly);
                }
                if(!sample.Valid)throw new InvalidOperationException($"Weapon {id} {cue} at {hz} Hz, flying {fly}: {sample}");
            }
        }
    }

    [UnityEditor.MenuItem("Kongling/Player/Check spell motion")]
    public static void Run(){
        var who=new Spirit(false);
        int samples=0,errors=0;
        try{
            foreach(bool male in new[]{false,true}){
                who.SetAppearance(male);
                foreach(int hz in new[]{24,60,120})Chain(who,hz);
                foreach(bool fly in new[]{false,true})foreach(int hz in new[]{24,60,120}){
                    WeaponPoses(who,hz,fly);
                    float speed=0;
                    foreach(var cue in Forms){
                        var measure=new Sample(who.CostumeRig);
                        var p=fly?Vector3.up*4:Vector3.zero;
                        bool seen=false;
                        for(int k=-hz/3;k<=hz*1.25f;k++){
                            Pose(who,cue,k,1f/hz,p,0,fly);
                            var playing=new InkSigns.Cue(who.Signs,who.Casting);
                            if(k>=0 && playing.form==cue && playing.weight>.26f)seen=true;
                            measure.Frame(who,k,hz,fly);
                            samples++;
                        }
                        speed=Max(speed,measure.spike);
                        if(!seen || !measure.Valid){
                            Debug.LogWarning($"CAST {male}/{fly}/{hz} {cue}, active {seen} {measure}");
                            errors++;
                        }
                    }
                    Debug.Log($"STEP spells {male}/{fly}/{hz}, peak arm {speed:F2} deg/s");
                }
            }
            Debug.Log("Weapon poses passed, 7 weapons x 3 strikes x two rigs, grounded and flying at 24, 60 and 120 Hz.");
            Geometry(who);
        }finally{UnityEngine.Object.DestroyImmediate(who.root.gameObject);}
        if(errors>0)throw new InvalidOperationException($"Spell poses failed {errors} of {Forms.Length*12}");
        Debug.Log($"PASS {Forms.Length} spell gestures, two rigs on ground and in flight, {samples} frames");
    }
}
#endif
