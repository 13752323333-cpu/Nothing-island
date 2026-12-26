#if UNITY_EDITOR
using System;
using UnityEngine;

// Run as part of DeepCheck, with the real controller and the same drag
// field as the player. Moving both ways also catches one-sided end caps.
public sealed partial class DeepSea {
    public void CheckGardens(SpiritMotor motor){
        if(windowCount!=windows.Length)throw new Exception("Missing sea passage "+Names[isle]);
        const float dt=1/60f;
        int before=Progress;
        for(int j=0;j<windowCount;j++){
            var (site,mid)=windows[j];
            string where=Names[isle]+" / "+site+" / "+j;
            var center=Origin+mid;
            var feet=center-Y*.97f;
            if(Nearby(feet)!=null || DockAt(feet)!=-1 || Call(feet,0)==null || Progress!=before)
                throw new Exception("Garden bell overlaps a quest "+where);
            float half=site==0?6.1f:site==5?5.1f:3.65f;
            var front=GardenFront(site);
            for(int side=-1;side<=1;side+=2){
                var move=front*side;
                var start=feet-move*half;
                if(Physics.CheckCapsule(start+Y*.51f,start+Y*1.43f,.51f,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore) ||
                   Physics.CapsuleCast(start+Y*.51f,start+Y*1.43f,.51f,move,2*half,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore))
                    throw new Exception("Narrow sea passage "+where+" from "+(start-Origin));
                var p=motor.Reset(start,false);
                var drift=Vector3.zero;
                var goal=feet+move*half;
                for(int step=0;step<180 && Vector3.Dot(goal-p,move)>.13f;step++)
                    p=Swim(motor,move,false,false,side==1,dt,ref drift,this);
                if((p-goal).sqrMagnitude>.31f*.31f)
                    throw new Exception("Stalled in sea garden "+where+" at "+(p-Origin));
            }
            if(site==5 && IslandContact.Reach(center,Y,12,.86f)<12)
                throw new Exception("Blocked sea oculus "+where);
            if(site==0 && IslandContact.Reach(center,Y,12,.17f)>=12)
                throw new Exception("Missing pavilion roof "+where);
        }
        // Sample one full circuit of each outer guide path. Exclude the
        // moving actors themselves and keep the aperture checks local.
        float radius=isle==3?1.36f:isle==0?1.14f:.66f;
        for(int fish=10;fish<26;fish++)for(int tick=0;tick<360;tick++){
            var q=SwimPath(fish,tick*Tau/(360*SchoolSpeed),Arrival(isle)-Origin);
            if(!InGarden(q,3))continue;
            if(Physics.CheckSphere(Origin+q,radius,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore))
                throw new Exception("School crosses sea masonry "+Names[isle]+" / "+fish+" at "+q);
        }
        Debug.Log("Garden swims "+Names[isle]+" "+2*windowCount+", clear oculus, quest progress preserved, 16 school circuits");
    }
}
#endif
