#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// Exercise transitions on the actual skinned rigs, including interruptions.
// All distances are metres and angular speeds are degrees per second.
public static class ActivityChecks {
    sealed class Measure {
        readonly Spirit actor;
        readonly int hz;
        readonly Transform[] tracked;
        readonly Quaternion[] previous;
        readonly Vector3[] locked=new Vector3[2];
        int frames;
        float step,turn,breakAt,kneeMin=360,kneeMax,armMin=360,armMax,wrist;
        float spacing=9,low=9,drift,handGap=9,lap;
        string fast,marker;
        public Measure(Spirit actor,int hz){
            this.actor=actor;this.hz=hz;
            var bones=new List<Transform>();
            var rig=actor.CostumeRig;
            foreach(var side in rig.sides){
                foreach(var joint in new[]{side.arm,side.forearm,side.palm,side.thigh,side.calf,side.foot,side.forewing,side.hindwing})
                    bones.Add(joint.bone);
                foreach(var j in side.fingers)bones.Add(j.bone);
            }
            bones.Add(rig.head.bone);bones.Add(rig.neck.bone);bones.Add(rig.chest.bone);
            tracked=bones.ToArray();previous=new Quaternion[bones.Count];
        }
        public void Record(float t,bool floor=false,bool seated=false,bool wrap=false){
            for(int i=0;i<tracked.Length;i++){
                var q=tracked[i].localRotation;
                if(!float.IsFinite(q.w))throw new InvalidOperationException(tracked[i].name);
                if(frames>0){
                    float velocity=Quaternion.Angle(previous[i],q)*hz;
                    if(velocity>step){fast=tracked[i].name+"@"+t.ToString("F3");step=velocity;}
                    if(wrap)breakAt=Max(breakAt,velocity);
                    if((i%13<3 || i>=26) && velocity>turn){turn=velocity;marker=tracked[i].name+"@"+t.ToString("F3");}
                }
                previous[i]=q;
            }
            var rig=actor.CostumeRig;
            for(int i=0;i<2;i++){
                var a=rig.sides[i];
                var upper=a.forearm.bone.position-a.arm.bone.position;
                var fore=a.palm.bone.position-a.forearm.bone.position;
                float elbow=Vector3.Angle(upper,fore);
                armMin=Min(armMin,elbow);armMax=Max(armMax,elbow);
                wrist=Max(wrist,Vector3.Angle(fore,a.fingers[1].bone.position-a.palm.bone.position));
                var knee=a.calf.bone.position;
                var ankle=a.foot.bone.position;
                float flex=Vector3.Angle(knee-a.thigh.bone.position,ankle-knee);
                kneeMin=Min(kneeMin,flex);kneeMax=Max(kneeMax,flex);
                if(floor)low=Min(low,actor.Sole(i).y);
                if(seated){
                    if(locked[i]==Vector3.zero)locked[i]=a.Heel;
                    drift=Max(drift,Vector3.Distance(locked[i],a.Heel));
                    lap=Max(lap,Vector3.Distance(a.Hand,knee));
                }else locked[i]=Vector3.zero;
                handGap=Min(handGap,Vector3.Distance(a.Hand,rig.head.bone.position+Vector3.up*.127f));
            }
            spacing=Min(spacing,(rig.sides[0].foot.bone.position-rig.sides[1].foot.bone.position).magnitude);
            frames++;
        }
        public bool Check(string title){
            string msg=$"ACT {title} {hz}Hz peak {step:F1} {fast} arm {turn:F1} {marker}, wrap {breakAt:F1}, elbow {armMin:F1}..{armMax:F1} wrist {wrist:F1} knee {kneeMin:F1}..{kneeMax:F1} gap {handGap:F3} ankle {spacing:F3} floor {low:F4} lap {lap:F3} slip {drift:F5}";
            if(step<975 && turn<508 && breakAt<405 && armMin>7 && armMax<128 && wrist<33 &&
               kneeMin>3 && kneeMax<134 && handGap>.157f && spacing>.052f &&
               low>-.009f && lap<.132f && drift<.004f){Debug.Log(msg);return true;}
            Debug.LogWarning("FAILED "+msg);
            return false;
        }
    }
    static bool Travel(Spirit actor,int hz,string name){
        const float start=80;
        var m=new Measure(actor,hz);
        var p=Vector3.zero;
        for(int k=0;k<12*hz;k++){
            float t=k/(float)hz;
            bool seated=t>=.5f && t<2.8f || t>=5 && t<5.51f;
            bool air=t>=7 && t<10;
            int mode=seated?2:air?1:t>=3.86f && t<4.82f?3:0;
            float y=air?Min(2.8f,(t-7)*5.24f,(10-t)*4.61f):0;
            p.y=y;
            float speed=air?7.6f*SmoothStep(0,1,Min(1,t-7,10-t)*1.91f):0;
            p.z+=speed/hz;
            actor.Put(p,0,speed,mode,start+t,0,onFoot:!air);
            m.Record(t,!air,t>1.56f && t<2.75f);
        }
        return m.Check(name+" seat, call, interrupt, takeoff, landing");
    }
    static bool Water(Spirit actor,int hz,string name){
        const float start=102;
        var m=new Measure(actor,hz);
        float phase=0;
        for(int k=0;k<11*hz;k++){
            float t=k/(float)hz;
            float depth=2*SmoothStep(0,1,Clamp01(Min(t-1,10-t)));
            float speed=3*SmoothStep(0,1,Clamp01(Min(t-2,9-t)));
            actor.Put(Vector3.down*depth,0,speed,0,start+t,0,onFoot:depth<.18f);
            float u=actor.WaterPhase;
            m.Record(t,wrap:u<phase);
            phase=u;
        }
        return m.Check(name+" water");
    }
    static bool Idle(Spirit actor,int hz,string name){
        bool pass=true;
        foreach(SpiritGestures.Gesture g in Enum.GetValues(typeof(SpiritGestures.Gesture))){
            var m=new Measure(actor,hz);
            actor.Cue(g);
            for(int k=0;k<5*hz;k++){
                float t=k/(float)hz;
                actor.Put(Vector3.zero,0,0,0,121+6*(int)g+t,0,onFoot:true);
                m.Record(t,true);
            }
            pass&=m.Check(name+" "+g);
        }
        return pass;
    }

    static bool Riding(Spirit who,int hz,string name){
        var motion=new Measure(who,hz);
        var r=who.CostumeRig;
        var p=Vector3.up*375;
        float yaw=0,drift=0;
        for(int i=0;i<6*hz;i++){
            float t=i/(float)hz;
            float turn=Sin((t-1.4f)*2.9f);
            bool mounted=t>=.51f && t<4.9f;
            float pace=Lerp(11,54,SmoothStep(0,1,Sin((t-1.1f)*1.69f)));
            yaw+=turn*69/hz;
            var heading=Quaternion.Euler(10*Cos(t),yaw,-17*turn);
            p+=heading*Vector3.forward*pace/hz;
            if(mounted){
                var frame=CloudSaddle.FromSeat(0,p,heading,false);
                CloudSaddle.Dress(who,frame,p,245+t);
            }else who.Put(p,yaw,0,1,245+t,-100);
            motion.Record(t);
            if(mounted && t>1.18f){
                var hip=(r.sides[1].thigh.bone.position+r.sides[0].thigh.bone.position)*.5f;
                var pad=who.root.TransformPoint(0,who.Male?.34f:.331f,-.027f);
                drift=Max(drift,Vector3.Distance(hip,pad));
                for(int j=0;j<2;j++){
                    var part=r.sides[j];int s=2*j-1;
                    drift=Max(drift,Vector3.Distance(part.Hand,who.root.TransformPoint(Spirit.Rein(s))),
                        Vector3.Distance(part.Heel,who.root.TransformPoint(Spirit.Stirrup(s))));
                }
            }
        }
        return motion.Check(name+" saddle, bank and dismount "+drift.ToString("F5")) && drift<.002f;
    }

    static bool Ending(Spirit actor,int hz,string name,bool joined){
        var m=new Measure(actor,hz);
        float start=joined?210:172;
        for(int k=0;k<24*hz;k++){
            float t=k/(float)hz;
            float shot=t<.42f || t>RainFinale.Duration+.42f?-1:t-.42f;
            bool fly=!joined;
            var p=Vector3.up*(fly?5:0);
            actor.Put(p,RainFinale.Turn(shot),0,fly?1:0,start+t,0,shot,joined,onFoot:!fly);
            m.Record(t);
        }
        return m.Check(name+(joined?" two drops":" single drop"));
    }

    [UnityEditor.MenuItem("Kongling/Player/Check movement transitions")]
    public static void Run(){
        var water=new IslandPools(JsonUtility.FromJson<Chart>(Resources.Load<TextAsset>("Isles").text));
        var pool=water.all[0];
        water.all.Clear();water.all.Add(pool);pool.x=pool.z=0;pool.level=0;pool.rx=pool.rz=30;
        bool good=true;
        foreach(bool male in new[]{false,true}){
            var actor=new Spirit(male,water);
            string name=male?"Rowan":"Muguet";
            try{
                foreach(int hz in new[]{24,60,120}){
                    good&=Travel(actor,hz,name);
                    good&=Water(actor,hz,name);
                    good&=Idle(actor,hz,name);
                    good&=Ending(actor,hz,name,false);
                    good&=Ending(actor,hz,name,true);
                    good&=Riding(actor,hz,name);
                }
            }finally{UnityEngine.Object.DestroyImmediate(actor.root.gameObject);}
        }
        if(!good)throw new InvalidOperationException("Unstable activity or transition");
        Debug.Log("PASS idle, greeting, seated contact, interrupted rest, flight, swimming, both endings and mount");
    }
}
#endif
