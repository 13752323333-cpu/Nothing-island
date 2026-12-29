#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;

// Sample the live transforms, including FBX axes, authored toe joints,
// fingers and the final weight transfer. Never use clip time as distance.
public static class StrideChecks {
    static void Check(bool condition,string reason){
        if(!condition)throw new InvalidOperationException("Stride: "+reason);
    }
    // A frame can be within the angle limit yet still snap if it reverses
    // direction instantly. Compare consecutive velocities at their midpoints
    // and report the change over one 60 Hz interval, including mixed rates.
    struct Motion {
        float value,velocity,interval;
        int count;
        internal float peak;
        internal void Read(float next,float dt){
            float speed=(next-value)/dt;
            if(count>=2)peak=Max(peak,Abs(speed-velocity)*2/(dt+interval)/3600f);
            value=next;velocity=speed;interval=dt;
            count++;
        }
    }
    sealed class Measure {
        readonly Motion[] legBend=new Motion[2],pitch=new Motion[2];
        Motion headMotion;
        readonly Spirit who;
        readonly TravelerRig.Joint[] joints;
        readonly Quaternion[] prior;
        readonly Vector3[] fixedPoint=new Vector3[2];
        readonly int[] pivot={-1,-1},serial=new int[2];
        int samples,both,contacts,transfers;
        float duration;
        // Count only settled straight walking. A planted foot can have
        // zero slip even when the whole walk stays in a crouch.
        readonly float[] lastPhase=new float[2],lastFlex=new float[2];
        int reaching,arrivals,loading,passing;
        float reachKnee,arrivalKnee;
        float loadedKnee,stanceKnee,lowHead=float.MaxValue,highHead;
        float torso,cadence,relaxedElbow=180;
        float minKnee=180,maxKnee,ankle,wrist,elbow,head,step,seam,slip,depth,high,opposition,counter;
        string worst;
        internal Measure(Spirit player){
            who=player;
            var r=player.CostumeRig;
            joints=r.sides.SelectMany(a=>new[]{a.thigh,a.calf,a.foot,a.toes,a.clavicle,a.arm,a.forearm,a.palm})
                .Concat(new[]{r.chest,r.neck,r.head}).ToArray();
            prior=new Quaternion[joints.Length];
        }
        internal void Read(int frame,int hz,Vector3 normal,Vector3 surface,bool steady){
            var rig=who.CostumeRig;
            var gait=who.stride;
            bool doubleSupport=true,edge=false;
            for(int i=0;i<2;i++){
                var a=rig.sides[i];
                var f=a.leg;
                if(!f.planted)doubleSupport=false;
                else contacts++;
                var thigh=a.thigh.bone.position;
                var knee=a.calf.bone.position;
                var anklePoint=a.foot.bone.position;
                float flex=Vector3.Angle(knee-thigh,anklePoint-knee);
                minKnee=Min(minKnee,flex);
                maxKnee=Max(maxKnee,flex);
                if(steady && gait.Run<.01f){
                    legBend[i].Read(flex,1f/hz);
                    pitch[i].Read(DeltaAngle(0,a.foot.Frame.eulerAngles.x),1f/hz);
                    Check(pivot[i]!=1 || f.Contact!=0 || serial[i]!=f.serial,
                        "pressure reversed to heel at frame "+frame);
                    // Sample the extended leg before loading bends the knee.
                    // A slow frame can straddle heel strike, so estimate the
                    // angle at the boundary from the two adjacent poses.
                    if(f.last>=.94f){
                        Check(!f.planted && flex>=5 && flex<14,"leading knee "+flex+" at frame "+frame);
                        reachKnee+=flex;reaching++;
                    }
                    if(samples>0 && f.last<lastPhase[i]){
                        float before=1-lastPhase[i];
                        arrivalKnee+=Lerp(lastFlex[i],flex,before/(before+f.last));
                        arrivals++;
                    }
                    lastPhase[i]=f.last;
                    lastFlex[i]=flex;
                    if(f.last>=.06f && f.last<.13f){loadedKnee+=flex;loading++;}
                    if(f.last>=.19f && f.last<.30f){
                        stanceKnee+=flex;passing++;
                        Check(f.planted && thigh.y>rig.sides[1-i].thigh.bone.position.y,
                            "Weight transfer at frame "+frame);
                    }
                    var upper=a.forearm.bone.position-a.arm.bone.position;
                    var lower=a.palm.bone.position-a.forearm.bone.position;
                    relaxedElbow=Min(relaxedElbow,Vector3.Angle(upper,lower));
                }
                ankle=Max(ankle,Quaternion.Angle(a.calf.Frame,a.foot.Frame));
                wrist=Max(wrist,Quaternion.Angle(a.palm.Frame,a.forearm.Frame));
                elbow=Max(elbow,Quaternion.Angle(a.arm.Frame,a.forearm.Frame));
                float floor=Min(Vector3.Dot(a.Heel-surface,normal),Vector3.Dot(a.Tip-surface,normal));
                high=Max(high,floor);depth=Max(depth,-floor);
                // A fast restart can change the clock while the heel is
                // still raised. Track the actual support on the rendered rig.
                int part=f.Contact;
                if(part>=0){
                    var actual=part==0?a.Heel:a.Tip;
                    slip=Max(slip,Vector3.Distance(actual,f.support));
                    if(!steady)slip=Max(slip,Vector3.Distance(anklePoint,f.point));
                    if(pivot[i]==part && serial[i]==f.serial)
                        slip=Max(slip,Vector3.Distance(fixedPoint[i],actual));
                    else{
                        fixedPoint[i]=actual;
                        if(part==0){transfers++;edge=true;}
                    }
                }
                pivot[i]=part;serial[i]=f.serial;
            }
            for(int i=0;i<joints.Length;i++){
                var now=joints[i].bone.localRotation;
                if(samples>0){
                    float jump=Quaternion.Angle(now,prior[i])*hz/60;
                    if(jump>step){step=jump;worst=joints[i].bone.name+"@"+frame;}
                    if(edge && i<16)seam=Max(seam,jump);
                }
                prior[i]=now;
            }
            if(doubleSupport)both++;
            duration+=1f/hz;
            if(steady && gait.Run<.01f){
                float h=rig.head.bone.position.y-who.root.position.y;
                headMotion.Read(h*1000,1f/hz);
                lowHead=Min(lowHead,h);highHead=Max(highHead,h);
                var hips=(rig.sides[0].thigh.bone.position+rig.sides[1].thigh.bone.position)*.5f;
                var axis=rig.neck.bone.position-hips;
                torso+=Atan2(Vector3.Dot(axis,who.root.forward),axis.y)*Rad2Deg;
                cadence+=120*gait.CycleRate;
            }
            head=Max(head,Quaternion.Angle(rig.head.Frame,who.root.rotation));
            float shoulder=Vector3.Dot(rig.sides[0].Hand-rig.sides[1].Hand,who.root.forward);
            float feet=Vector3.Dot(rig.sides[0].foot.bone.position-rig.sides[1].foot.bone.position,who.root.forward);
            opposition+=shoulder*feet;
            float chest=Vector3.SignedAngle(who.root.forward,Vector3.ProjectOnPlane(rig.chest.Frame*Vector3.forward,Vector3.up),Vector3.up);
            counter+=gait.Pelvis*chest;
            samples++;
        }
        internal int Frames=>samples;
        internal float Drift=>slip;
        internal float Penetration=>depth;
        internal float Jump=>step;
        internal void Report(string name,int hz,bool steady,bool run){
            float duty=contacts/(2f*samples);
            float rate=transfers*60f/duration;
            string timing=hz>0?$"{hz} Hz | steps/min {rate:F0}":"variable 24–120 Hz";
            string info=$"{name} {timing} contact {duty:P0} double {both} slip {slip*1000:F2}mm min {-depth:F3} lift {high:F3} knee {minKnee:F1}..{maxKnee:F1} ankle {ankle:F1} arm {elbow:F1}/{wrist:F1} gaze {head:F1} jump {step:F2} {worst} seam {seam:F2} counter {counter/samples:F2} arms {opposition/samples:F3}";
            if(hz>0)Debug.Log("STEP "+info);
            Check(samples>0 && slip<.004f && depth<.012f,info);
            Check(minKnee>=4 && maxKnee<=133 && wrist<46 && elbow<126 && ankle<60,info);
            float limit=steady?(run?18:13):25;
            Check(step<limit && seam<limit,info);
            if(!steady)return;
            Check(Abs(duty-(run?.296f:.6f))<.035f && (run?both==0:both>0),info);
            Check(Abs(rate-(run?186:128))<16 && high>(run?.14f:.05f),info);
            Check(head<16 && opposition<0 && counter<0,info);
            if(run)return;
            Check(reaching>0 && arrivals>0 && loading>0 && passing>0,info);
            float reach=reachKnee/reaching,arrival=arrivalKnee/arrivals;
            float loaded=loadedKnee/loading,mid=stanceKnee/passing,bob=highHead-lowHead;
            float tilt=torso/samples,steps=cadence/samples;
            string posture=$"{name} {timing} cadence {steps:F1} knee reach {reach:F1} strike {arrival:F1} loading {loaded:F1} midstance {mid:F1} peak {maxKnee:F1} trunk {tilt:F1} elbow min {relaxedElbow:F1} head travel {1000*bob:F1} mm";
            Debug.Log("POSTURE "+posture);
            Check(reach<10 && arrival>=5 && arrival<12 && loaded>arrival+4,posture);
            Check(steps>131 && steps<140 && mid>=6 && mid<14 && loaded>mid+4 && loaded<23,posture);
            Check(maxKnee>56 && maxKnee<70 && tilt>0 && tilt<6 && relaxedElbow>10,posture);
            Check(bob>.028f && bob<.055f,posture);
            float leg=Max(legBend[0].peak,legBend[1].peak),foot=Max(pitch[0].peak,pitch[1].peak);
            string smooth=$"{name} {timing} change per 60 Hz frame | head {headMotion.peak:F2} mm, knee {leg:F2} deg, foot {foot:F2} deg";
            Debug.Log("SMOOTH "+smooth);
            Check(headMotion.peak<4 && leg<6 && foot<6,smooth);
        }
    }

    static void Stride(Spirit who,int hz,bool run,bool manoeuvre=false){
        var stats=new Measure(who);
        Vector3 p=Vector3.zero,v=Vector3.zero;
        float dt=1f/hz;
        for(int frame=0;frame<hz*8;frame++){
            float t=frame*dt;
            float yaw=manoeuvre?(t<2?0:t<3.1f?180:t<4.6f?90:t<5.9f?0:(t-5.9f)*230):0;
            var direction=Quaternion.Euler(0,yaw,0)*Vector3.forward;
            if(manoeuvre && (t<.2f || t>=5.25f))direction=Vector3.zero;
            v=FootTravel.Accelerate(v,direction,FootTravel.Speed(manoeuvre?t>=1.37f && t<3.91f:run),dt);
            p+=v*dt;
            who.Put(p,yaw,v.magnitude,0,t,0,onFoot:true);
            if(frame>=(manoeuvre?0:2*hz))stats.Read(frame,hz,Vector3.up,Vector3.zero,!manoeuvre);
        }
        stats.Report(who.CostumeRig.model.name+(manoeuvre?" turn":run?" run":" walk"),hz,!manoeuvre,run);
        if(run || manoeuvre)return;
        // A good cycle can still finish in a crouch. Release the key,
        // allow the trailing foot to settle, then measure the posed rig.
        for(int k=0;k<hz;k++){
            v=FootTravel.Accelerate(v,Vector3.zero,FootTravel.WalkSpeed,dt);
            p+=v*dt;
            who.Put(p,0,v.magnitude,0,8+k*dt,0,onFoot:true);
        }
        foreach(var a in who.CostumeRig.sides){
            var knee=a.calf.bone.position;
            float bend=Vector3.Angle(knee-a.thigh.bone.position,a.foot.bone.position-knee);
            Check(a.leg.planted && bend>4 && bend<21,$"{who.CostumeRig.model.name} stop at {hz} Hz, knee {bend:F1}");
        }
    }
    static readonly int[] Rates={24,30,60,120,48,60,120,90,50,60,45};
    static void WalkVariable(Spirit who){
        var stats=new Measure(who);
        var random=new System.Random(2287);
        var p=Vector3.zero;
        float t=0;
        for(int frame=0;t<30;frame++){
            int hz=Rates[random.Next(Rates.Length)];
            t+=1f/hz;
            p.z+=FootTravel.WalkSpeed/hz;
            who.Put(p,0,FootTravel.WalkSpeed,0,t,0,onFoot:true);
            if(t>2)stats.Read(frame,hz,Vector3.up,Vector3.zero,true);
        }
        stats.Report(who.CostumeRig.model.name+" walk",0,true,false);
    }
    static readonly int[] Pivots={0,90,180,-90,0,-45,-180,-135};
    // Alternate the frame interval independently from each input change.
    // Replays include very short taps between a stop and a reversal.
    static Measure Restart(Spirit who,int replay,bool rapid){
        var stats=new Measure(who);
        var random=new System.Random((rapid?341:719)+replay);
        var p=Vector3.zero;var velocity=Vector3.zero;var direction=Vector3.zero;
        bool run=false;
        float t=0,until=0,yaw=0;
        int command=0,frame=0;
        while(t<14){
            if(t>=until){
                float hold=(float)random.NextDouble();
                until=rapid?t+.061f+hold*.342f:t+.29f+hold*.62f;
                bool stop=rapid?(command%4==3 || command%9==5):command%5==4;
                if(!stop)yaw+=Pivots[command%Pivots.Length];
                direction=stop?Vector3.zero:Quaternion.Euler(0,yaw,0)*Vector3.forward;
                run=rapid?command%5!=2:command%3!=0;
                command++;
            }
            int hz=Rates[random.Next(Rates.Length)];
            float dt=1f/hz;t+=dt;
            velocity=FootTravel.Accelerate(velocity,direction,FootTravel.Speed(run),dt);
            p+=velocity*dt;
            who.Put(p,yaw,velocity.magnitude,0,t,0,onFoot:true);
            if(t>.3f)stats.Read(frame,hz,Vector3.up,Vector3.zero,false);
            frame++;
        }
        stats.Report($"{who.CostumeRig.model.name} {(rapid?"tap":"turn")} {replay}",0,false,false);
        return stats;
    }

    // A foot spans the flat part of the root bridge and its rising lip.
    // Sampling just the ankle here makes all the toes disappear into it.
    static void RestingFeet(IslandPools pools){
        var origin=new Vector3(36,86,14);
        var deck=new GameObject("Sole across a seam"){layer=IslandContact.Layer};
        var mesh=new Mesh();
        var pose=new Mesh();
        Spirit who=null;
        try{
            deck.transform.position=origin;
            mesh.vertices=new[]{new Vector3(-1,0,-1),new Vector3(1,0,-1),
                new Vector3(-1,0,.04f),new Vector3(1,0,.04f),
                new Vector3(-1,.08f,.54f),new Vector3(1,.08f,.54f)};
            mesh.triangles=new[]{0,2,1,1,2,3,2,4,3,3,4,5};
            deck.AddComponent<MeshCollider>().sharedMesh=mesh;
            Physics.SyncTransforms();
            who=new Spirit(false,pools,true);
            foreach(bool male in new[]{false,true}){
                who.SetAppearance(male);
                var rig=who.CostumeRig;
                var skin=rig.model.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r=>r.name=="Body");
                for(int k=0;k<=60;k++)who.Put(origin,0,0,0,k/60f,origin.y,onFoot:true);
                skin.BakeMesh(pose,true);
                var left=float.PositiveInfinity;
                var right=float.PositiveInfinity;
                foreach(var v in pose.vertices){
                    var p=skin.transform.TransformPoint(v);
                    if(p.y>origin.y+.075f || p.z<origin.z+.09f)continue;
                    float gap=p.y-IslandContact.Surface(p,.3f);
                    if(p.x<origin.x)left=Min(left,gap);
                    else right=Min(right,gap);
                }
                string result=$"Resting toes {rig.model.name} L {1000*left:F2} mm R {1000*right:F2} mm";
                Check(Min(left,right)>=-.0005f && Max(left,right)<.006f,result);
                Debug.Log(result);
            }
        }finally{
            if(who!=null)UnityEngine.Object.DestroyImmediate(who.root.gameObject);
            UnityEngine.Object.DestroyImmediate(deck);
            UnityEngine.Object.DestroyImmediate(mesh);
            UnityEngine.Object.DestroyImmediate(pose);
        }
    }

    // Use the game capsule against real physics geometry, away from saves,
    // actually walk up/down, collide with a wall and launch from standing.
    static void Slope(IslandPools pools,int degrees,bool male,bool run,int hz){
        var origin=new Vector3(36,86,14);
        var q=Quaternion.Euler(-degrees,0,0);
        var normal=q*Vector3.up;
        var ramp=new GameObject("Contact test"){layer=IslandContact.Layer};
        ramp.transform.SetPositionAndRotation(origin,q);
        var box=ramp.AddComponent<BoxCollider>();
        box.size=new Vector3(6,.4f,38);box.center=Vector3.down*.2f;
        // A vertical wall, not a sloping overhang above the launch point.
        var stop=new GameObject("Stop"){layer=IslandContact.Layer};
        stop.transform.SetParent(ramp.transform,false);
        stop.transform.SetPositionAndRotation(origin+q*(Vector3.forward*9),Quaternion.identity);
        var wall=stop.AddComponent<BoxCollider>();
        wall.size=new Vector3(5,4,1);wall.center=Vector3.up;
        Physics.SyncTransforms();
        var parent=new GameObject("Stride test motor");
        var motor=new SpiritMotor(parent.transform,pools);
        var who=new Spirit(male,pools,true);
        try{
            var p=motor.Reset(origin);
            var stats=new Measure(who);
            bool grounded=true;
            float up=0,dt=1f/hz,speed=FootTravel.Speed(run);
            var v=Vector3.zero;
            int frames=CeilToInt((10/speed+1)*hz);
            for(int k=0;k<frames;k++){
                v=FootTravel.Accelerate(v,Vector3.forward,speed,dt);
                p=motor.Move(v,dt,false,false,ref grounded,ref up);
                Check(grounded,"lost footing on "+degrees+" degrees @"+k);
                float floor=IslandContact.Surface(p,.63f);
                who.Put(p,0,v.magnitude,0,k*dt,floor,onFoot:true);
                if(k>hz*.34f && p.z-origin.z<6.5f)
                    stats.Read(k,hz,normal,origin,false);
                if(k>=frames-hz/2)
                    foreach(var a in who.CostumeRig.sides)
                        Check(a.leg.planted,"stepping in place on "+degrees+" degrees @"+k);
            }
            string take=$"{who.CostumeRig.model.name} slope {degrees} {(run?"run":"walk")}";
            stats.Report(take,hz,false,run);
            Check(run || stats.Penetration<.001f,$"{take} sole below plane by {stats.Penetration*1000:F2} mm");
            Check(p.z-origin.z>6.5f && p.z-origin.z<8.15f && who.stride.Move<.015f,
                "wall/stop "+degrees+" "+(p-origin)+" "+who.stride.Move);
            float y=p.y;
            for(int k=0;k<hz*.21f;k++){
                p=motor.Move(Vector3.zero,dt,true,false,ref grounded,ref up);
                who.Put(p,0,0,1,(k+frames)*dt,y);
            }
            Check(!grounded && p.y>y+.37f && who.stride.Mix<.01f,$"Space failed on {degrees}: {p.y-y:F3} m, grounded {grounded}, contact {who.stride.Mix:F2}");
        }finally{
            UnityEngine.Object.DestroyImmediate(ramp);
            UnityEngine.Object.DestroyImmediate(parent);
            UnityEngine.Object.DestroyImmediate(who.root.gameObject);
        }
    }

    [MenuItem("Kongling/Player/Check grounded motion")]
    public static void Run()=>Review(false);
    [MenuItem("Kongling/Player/Check repeated stops and reversals")]
    public static void CheckTransitions()=>Review(true);
    static void Review(bool all){
        var previous=SceneManager.GetActiveScene();
        bool fresh=Application.isBatchMode || string.IsNullOrEmpty(previous.path);
        var scene=fresh?previous:EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        Spirit who=null;
        try{
            SceneManager.SetActiveScene(scene);
            who=new Spirit(false);
            foreach(bool male in new[]{false,true}){
                who.SetAppearance(male);
                foreach(int hz in new[]{24,30,60,120}){
                    Stride(who,hz,false);
                    Stride(who,hz,true);
                    Stride(who,hz,false,true);
                }
                WalkVariable(who);
                int count=0,frames=0;
                float drift=0,jump=0;
                void Sample(int index,bool rapid){
                    var m=Restart(who,index,rapid);
                    frames+=m.Frames;count++;
                    drift=Max(drift,m.Drift);jump=Max(jump,m.Jump);
                }
                if(all){
                    for(int i=0;i<384;i++)Sample(i,false);
                    for(int i=0;i<420;i++)Sample(i,true);
                }else{
                    foreach(int i in new[]{9,37,70,103,206,250})Sample(i,false);
                    foreach(int i in new[]{13,41,51,64,94,190,365})Sample(i,true);
                }
                Debug.Log($"PIVOT {who.CostumeRig.model.name} {count} replays, {frames} frames, drift {drift*1000:F3} mm, jump {jump:F2} degrees/60 Hz");
            }
            var map=JsonUtility.FromJson<Chart>(Resources.Load<TextAsset>("Isles").text);
            var pools=new IslandPools(map);
            RestingFeet(pools);
            var grades=all?new[]{-16,-12,-6,0,6,12,16}:new[]{-12,0,12};
            var rates=all?new[]{24,60,120}:new[]{60};
            foreach(int degrees in grades){
                foreach(int hz in rates){
                    Slope(pools,degrees,false,false,hz);
                    Slope(pools,degrees,true,false,hz);
                }
                if(Abs(degrees)==12 || degrees==0)Slope(pools,degrees,true,true,30);
            }
        }finally{
            if(who!=null)UnityEngine.Object.DestroyImmediate(who.root.gameObject);
            if(!fresh){
                SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene,true);
            }
        }
        Debug.Log("PASS traveler step timing, contact, pivots, gait transitions, slopes and takeoff.");
    }
}
#endif
