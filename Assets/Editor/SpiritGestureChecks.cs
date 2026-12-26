using System;
using System.IO;
using UnityEngine;

// Can also run from a headless player harness with the imported Lumen meshes.
public static class SpiritGestureChecks {
    public static void Verify(Spirit actor,Action<string,Spirit> capture=null){
        var bones=actor.root.GetComponentsInChildren<Transform>(true);
        Transform Bone(string name)=>Array.Find(bones,x=>x.name==name)??throw new InvalidDataException(name);
        var moving=Array.ConvertAll(new[]{"Glide","Head","UpperArm.L","UpperArm.R","Forearm.L","Forearm.R","Hand.L","Hand.R",
            "IndexMid.L","MiddleTip.R","RingMid.R","LittleTip.L","ThumbTip.R","Hallux.L","Fifth.R",
            "Forewing.L","Forewing.R","Chest","Neck","Clavicle.L","Clavicle.R","Index.L","Index.R","Little.L","Little.R",
            "Thigh.L","Thigh.R","Shin.L","Shin.R","Foot.L","Foot.R","Toes.L","Toes.R"},Bone);
        var last=new Quaternion[moving.Length];
        float worst=0;string where="";
        int frames=0;
        void Sample(Vector3 p,float turn,float speed,int mode,float t,bool reset=false){
            actor.Put(p,turn,speed,mode,t,0);
            if((actor.root.position-p).sqrMagnitude>.000001f)throw new InvalidDataException("Root drift");
            for(int i=0;i<moving.Length;i++){
                var q=moving[i].localRotation;
                if(float.IsNaN(q.w)||Mathf.Abs(Quaternion.Dot(q,q)-1)>.001f)throw new InvalidDataException(moving[i].name);
                float delta=reset?0:Quaternion.Angle(last[i],q);
                if(delta>worst){worst=delta;where=moving[i].name+" t="+t;}
                last[i]=q;
            }
            frames++;
        }
        var signatures=new Quaternion[6,3];
        var still=Vector3.zero;
        for(int k=0;k<6;k++){
            actor.Cue((SpiritGestures.Gesture)k);
            for(int f=0;f<=240;f++){
                Sample(still,0,0,0,k*6+f/60f,f==0);
                if(f==111){
                    capture?.Invoke(((SpiritGestures.Gesture)k).ToString(),actor);
                    for(int j=0;j<3;j++)signatures[k,j]=moving[j+1].localRotation;
                }
            }
            for(int i=0;i<k;i++){
                float diff=0;
                for(int j=0;j<3;j++)diff+=Quaternion.Angle(signatures[i,j],signatures[k,j]);
                if(diff<10)throw new InvalidDataException("Indistinct poses");
            }
        }
        // Exercise automatic idle, then interrupt an outstretched arm mid-phrase.
        for(int f=0;f<=36*60;f++)Sample(still,0,0,0,40+f/60f,f==0);
        actor.Cue(SpiritGestures.Gesture.Stretch);
        Vector3 pos=Vector3.zero;
        for(int f=0;f<=720;f++){
            float t=f/60f;
            float speed=4.1f*Mathf.SmoothStep(0,1,Mathf.Clamp01((t-1.58f)*3))*(1-Mathf.SmoothStep(0,1,Mathf.Clamp01((t-7.1f)*3)));
            float heading=87*Mathf.SmoothStep(0,1,Mathf.Clamp01((t-5.03f)*1.22f));
            pos+=Quaternion.Euler(0,heading,0)*Vector3.forward*(speed/60);
            pos.y=1.5f*Mathf.SmoothStep(0,1,Mathf.Clamp01((t-3.72f)*1.4f))*(1-Mathf.SmoothStep(0,1,Mathf.Clamp01((t-6.1f)*1.32f)));
            int mode=t>=3.72f&&t<6.87f?1:t>=8&&t<9?3:t>=9.45f&&t<11.4f?2:0;
            Sample(pos,heading,speed,mode,80+t,f==0);
            if(f==186)capture?.Invoke("Skim",actor);
            if(f==260)capture?.Invoke("Lift",actor);
            if(f==332)capture?.Invoke("Bank",actor);
            if(f==531)capture?.Invoke("Wave",actor);
            if(f==639)capture?.Invoke("Sit",actor);
        }
        for(int f=0;f<=275;f++)Sample(still,0,0,2,94+f/60f,f==0);
        capture?.Invoke("Drowse",actor);
        Sample(new Vector3(100,0,-80),-172,0,0,102,true);
        Debug.Log("Gesture frames "+frames+" max local step "+worst+" deg at "+where);
        if(worst>12.5f)throw new InvalidDataException("Pose discontinuity "+where);
    }
#if UNITY_EDITOR && !ACTING_TEST
    [UnityEditor.MenuItem("Kongling/Verify spirit gestures")]
    public static void Run(){
        foreach(bool male in new[]{false,true}){
            var actor=new Spirit(male);
            try{Verify(actor);}
            finally{UnityEngine.Object.DestroyImmediate(actor.root.gameObject);}
        }
    }
#endif
}
