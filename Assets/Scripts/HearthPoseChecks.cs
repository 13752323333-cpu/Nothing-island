#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEngine;
using static UnityEngine.Mathf;
using Use=HearthMap.Use;

internal sealed partial class HearthMap {
    // No houses, saves, lights or scene colliders are needed in a
    // kinematics test. The same joinery still produces the hand props.
    HearthMap(){wood=new Material(Resources.Load<Shader>("ShoreKin"));}
    static readonly Use[] Tools={Use.Grind,Use.Clay,Use.Weave,Use.Print,Use.Write,Use.Rig,Use.Kite,Use.Light,
        Use.Chart,Use.Play,Use.Chimes,Use.Stoke,Use.Birds,Use.Honey};
    internal static void SampleGestures(){
        int errors=0,samples=0;
        var house=new HearthMap();
        var actor=new Spirit(false);
        try{
            foreach(bool male in new[]{false,true}){
                actor.SetAppearance(male);
                foreach(int hz in new[]{24,60,120}){
                    float time=10;
                    foreach(int mode in new[]{1,2,3,4,5,7,8,9})
                        if(!house.Sample(actor,mode,Use.Sit,hz,ref time,ref samples))errors++;
                    foreach(Use tool in Tools)if(!house.Sample(actor,6,tool,hz,ref time,ref samples))errors++;
                }
            }
        }finally{
            UnityEngine.Object.DestroyImmediate(actor.root.gameObject);
            house.Dispose();
            IslandResources.Free(house.wood);
        }
        if(errors>0)throw new InvalidOperationException($"Visit gestures failed {errors}, {samples} samples");
        Debug.Log($"PASS both travelers, ladder, seated and standing activities, {samples} frames");
    }
    bool Sample(Spirit who,int style,Use use,int hz,ref float offset,ref int samples){
        var g=who.CostumeRig;
        var line=new Ladder{foot=Vector3.zero,lip=Vector3.up*4.116f,inward=Z,steps=12};
        var task=new Spot{use=use,ladder=style==1?line:null};
        var bones=g.sides.SelectMany(a=>new[]{a.arm.bone,a.forearm.bone,a.palm.bone,
            a.thigh.bone,a.calf.bone,a.foot.bone}).Concat(new[]{g.head.bone,g.chest.bone}).ToArray();
        var prev=new Quaternion[bones.Length];
        float minElbow=180,maxElbow=0,maxWrist=0,peak=0,slip=0,span=0,maxKnee=0,hand=0,goal=0;
        string where="";
        float lip=0,rope=0;
        for(int i=0;i<3*hz;i++){
            samples++;
            float time=(float)i/hz;
            float phase=Repeat(time/1.15f,1);
            bool standing=style==3 || style>=5 && style<=7;
            float amount=SmoothStep(0,1,Clamp01(time*(style==1?2.68f:standing?2.25f:1.89f)))*
                         SmoothStep(0,1,Clamp01((3-time)*(style==1?3.11f:2.48f)));
            var at=Vector3.zero;
            if(style==1){
                at.y=(1.25f+time*2.32f)*line.Rise;
                phase=Repeat(at.y/(2*line.Rise),1);
            }
            if(style==5 || style==6)phase=Sin(phase*PI)*Sin(phase*PI);
            if(style==9)phase=.5f+.47f*Sin(4.5f*time);
            var pose=new BreezeRoom.Pose{pastime=(byte)style,poseAmount=amount,posePhase=phase,x=at.x,y=at.y,z=at.z};
            who.Put(at,0,0,0,offset+time,0,onFoot:standing);
            Pose(who,pose,0,offset+time,task,3);
            for(int k=0;k<bones.Length;k++){
                var q=bones[k].localRotation;
                float diff=i>0?Quaternion.Angle(prev[k],q)*hz:0;
                if(!float.IsFinite(q.w))throw new InvalidOperationException(bones[k].name);
                if(diff>peak){peak=diff;where=bones[k].name+"@"+time.ToString("F3");}
                prev[k]=q;
            }
            for(int k=0;k<2;k++){
                var a=g.sides[k];
                var fore=a.palm.bone.position-a.forearm.bone.position;
                float elbow=Vector3.Angle(a.forearm.bone.position-a.arm.bone.position,fore);
                minElbow=Min(minElbow,elbow);maxElbow=Max(maxElbow,elbow);
                maxWrist=Max(maxWrist,Vector3.Angle(fore,a.fingers[1].bone.position-a.palm.bone.position));
                maxKnee=Max(maxKnee,Vector3.Angle(a.calf.bone.position-a.thigh.bone.position,a.foot.bone.position-a.calf.bone.position));
                if(amount<.999f || time<.825f)continue;
                if(style==1){
                    float u=Repeat(phase+k*.5f,1);
                    if(u<.412f || u>.89f){
                        var tip=a.Tip;
                        float h=Round((tip.y-.041f)/line.Rise)*line.Rise;
                        slip=Max(slip,Abs(tip.y-.041f-h),Abs(tip.z-.505f));
                    }
                    u=Repeat(u+.25f,1);
                    if((u<.378f || u>.88f) && line.lip.y-at.y>1.87f){
                        var pad=a.Hand;
                        float h=Round((pad.y-.021f)/line.Rise)*line.Rise;
                        hand=Max(hand,Abs(pad.y-.021f-h),Abs(pad.z-.495f));
                    }
                }
                if(k==0 && (style==3 || style==4 || style==5 || style==8)){
                    float desired=style==8?.368f:style==5?.172f:.396f;
                    span=Max(span,Abs(Vector3.Distance(a.Hand,g.sides[1].Hand)-desired));
                }
                if(style==5 && phase>.996f && carried[0,1]){
                    var rim=carried[0,1].TransformPoint(V(0,.074f,-.096f));
                    lip=Max(lip,Vector3.Distance(rim,Lips(who)));
                }
                if(style==8)slip=Max(slip,Vector3.Distance(a.Heel,V(k==0?-.103f:.103f,-.256f,.463f)));
                if(style==9){
                    float angle=Lerp(-.432f,.432f,phase);
                    var cord=V(k==0?-.54f:.54f,.499f*Cos(angle),-.032f-.499f*Sin(angle));
                    rope=Max(rope,Vector3.Distance(cord,a.Hand));
                }
                if(standing)goal=Max(goal,Abs(who.Sole(k).y));
            }
        }
        offset+=4;
        string message=$"HEARTH {who.Male}/{hz} {style} {use} peak {peak:F0} {where} elbows {minElbow:F1}..{maxElbow:F1} wrists {maxWrist:F1} knees {maxKnee:F1} step {slip:F3} hand {hand:F3} grip {span:F3} sole {goal:F3} rim {lip:F3} rope {rope:F3}";
        bool valid=minElbow>4 && maxElbow<131 && maxWrist<35 && maxKnee<136 && peak<960 &&
            slip<.012f && hand<.046f && span<.066f && goal<.012f && lip<.019f && rope<.045f;
        if(valid)Debug.Log(message);else Debug.LogWarning("FAILED "+message);
        return valid;
    }
}
public static class HearthPoseChecks {
    [UnityEditor.MenuItem("Kongling/Player/Check workshop gestures")]
    public static void Run()=>HearthMap.SampleGestures();
}
#endif
