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
    sealed class Measure {
        readonly Spirit who;
        readonly TravelerRig.Joint[] joints;
        readonly Quaternion[] prior;
        readonly Vector3[] fixedPoint=new Vector3[2];
        readonly int[] pivot={-1,-1};
        int samples,both,contacts,transfers;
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
                ankle=Max(ankle,Quaternion.Angle(a.calf.Frame,a.foot.Frame));
                wrist=Max(wrist,Quaternion.Angle(a.palm.Frame,a.forearm.Frame));
                elbow=Max(elbow,Quaternion.Angle(a.arm.Frame,a.forearm.Frame));
                float floor=Min(Vector3.Dot(a.Heel-surface,normal),Vector3.Dot(a.Tip-surface,normal));
                high=Max(high,floor);depth=Max(depth,-floor);
                if(steady){
                    // The loaded point switches from the heel to the big toe.
                    // Measure motion in the scene, not error to a moving target.
                    int part=f.planted?(f.last/f.duty<.42f?0:1):-1;
                    var actual=part==0?a.Heel:a.Tip;
                    if(part>=0 && pivot[i]==part)
                        slip=Max(slip,Vector3.Distance(fixedPoint[i],actual));
                    if(part>=0 && pivot[i]!=part){
                        fixedPoint[i]=actual;
                        if(part==0){transfers++;edge=true;}
                    }
                    pivot[i]=part;
                }else if(f.planted){
                    slip=Max(slip,Vector3.Distance(anklePoint,f.point));
                }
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
            head=Max(head,Quaternion.Angle(rig.head.Frame,who.root.rotation));
            float shoulder=Vector3.Dot(rig.sides[0].Hand-rig.sides[1].Hand,who.root.forward);
            float feet=Vector3.Dot(rig.sides[0].foot.bone.position-rig.sides[1].foot.bone.position,who.root.forward);
            opposition+=shoulder*feet;
            float chest=Vector3.SignedAngle(who.root.forward,Vector3.ProjectOnPlane(rig.chest.Frame*Vector3.forward,Vector3.up),Vector3.up);
            counter+=gait.Pelvis*chest;
            samples++;
        }
        internal void Report(string name,int hz,bool steady,bool run){
            float duty=contacts/(2f*samples);
            float rate=transfers*60f*hz/samples;
            string info=$"{name} {hz} Hz | steps/min {rate:F0} contact {duty:P0} double {both} slip {slip*1000:F2}mm min {-depth:F3} lift {high:F3} knee {minKnee:F1}..{maxKnee:F1} ankle {ankle:F1} arm {elbow:F1}/{wrist:F1} gaze {head:F1} jump {step:F2} {worst} seam {seam:F2} counter {counter/samples:F2} arms {opposition/samples:F3}";
            Debug.Log("STEP "+info);
            Check(samples>0 && slip<.004f && depth<.012f,info);
            Check(minKnee>=4 && maxKnee<=133 && wrist<46 && elbow<126 && ankle<60,info);
            Check(step<(steady?(run?18:13):25) && seam<(run?18:13),info);
            if(!steady)return;
            Check(Abs(duty-(run?.296f:.6f))<.035f && (run?both==0:both>0),info);
            Check(Abs(rate-(run?186:128))<16 && high>(run?.14f:.05f),info);
            Check(head<16 && opposition<0 && counter<0,info);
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
    }
    // Use the game capsule against real physics geometry, away from saves,
    // actually walk up/down, collide with a wall and launch from standing.
    static void Slope(IslandPools pools,int degrees,bool run,int hz){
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
        var who=new Spirit(run,pools,true);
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
            }
            stats.Report($"slope {degrees} {(run?"run":"walk")}",hz,false,run);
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
    public static void Run(){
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
            }
            var map=JsonUtility.FromJson<Chart>(Resources.Load<TextAsset>("Isles").text);
            var pools=new IslandPools(map);
            foreach(int degrees in new[]{0,12,-12}){
                Slope(pools,degrees,false,60);
                Slope(pools,degrees,true,30);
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
