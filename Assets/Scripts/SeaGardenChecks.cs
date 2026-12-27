#if UNITY_EDITOR
using System;
using UnityEngine;

// Run as part of DeepCheck, with the real controller and the same drag
// field as the player. Moving both ways also catches one-sided end caps.
public sealed partial class DeepSea {
    void FollowGarden(SpiritMotor motor,Vector3 from,bool fast){
        var goal=GardenPin(ChartTarget);
        var pos=motor.Reset(from,false);
        var drift=Vector3.zero;
        float dt=fast?1/30f:1/60f;
        for(int j=0;j*dt<42;j++){
            GuideGarden(pos);
            if(!course.Ready || !(course.Distance>=0 && course.Distance<float.MaxValue) ||
                course.Distance+.01f<Vector3.Distance(goal,pos) ||
                (course.Sample(pos,course.Distance+.01f)-goal).sqrMagnitude>.001f)
                throw new Exception("Invalid garden guidance "+Names[isle]+" / "+GardenName(ChartTarget));
            if((pos-goal).sqrMagnitude<2.15f*2.15f)return;
            pos=Swim(motor,(course.Aim-pos).normalized,false,false,fast,dt,ref drift,this);
        }
        throw new Exception("Stalled following garden route "+Names[isle]+" / "+GardenName(ChartTarget)+" at "+(pos-Origin));
    }
    public void CheckGardens(SpiritMotor motor){
        if(isle==TideMoment.Letter){
            var second=RelicWork.Hand();
            second.RequestCharactersInTexture(RelicWork.SeatLine,96,FontStyle.Normal);
            var ink=second.material;
            var sheet=ink.mainTexture;
            if(ink==letterInk.material || sheet==letterInk.material.mainTexture)
                throw new Exception("Letter and shore must have independent writing materials");
            IslandResources.FreeRuntimeFont(second);
            if(second || ink || sheet || !letterInk.material.mainTexture)
                throw new Exception("Letter font atlas lifetime");
        }
        var local=GardenPin(0);
        var other=GardenPin(1);
        PlaceSwimmers(local,other);
        if((Vector3)mat.GetVector("_Diver")!=local || mat.GetVector("_SwimPartner").w!=1 ||
           (Vector3)mat.GetVector("_SwimPartner")!=other)
            throw new Exception("Missing second swimmer "+Names[isle]);
        PlaceSwimmers(local,Arrival((isle+1)%Names.Length));
        if(partner.HasValue || mat.GetVector("_SwimPartner")!=Vector4.zero)
            throw new Exception("Visitor outside the cell casts a shadow");
        PlaceSwimmers(local,other);
        Close();
        Open(built);
        if((Vector3)mat.GetVector("_Diver")!=Arrival(isle) || mat.GetVector("_SwimPartner")!=Vector4.zero)
            throw new Exception("Reopened sea kept the previous swimmers");
        if(windowCount!=windows.Length)throw new Exception("Missing sea passage "+Names[isle]);
        // The side ledges descend with the channel. Check both flanks
        // independently from the centreline used by the swimming test.
        for(int j=4;j<=50;j++){
            var center=Route(j/54f);
            for(int side=-1;side<=1;side+=2){
                var foot=Gallery(center.z,side,10.5f);
                if(Mathf.Abs(foot.y-Ground(foot.x,foot.z))>.055f)
                    throw new Exception("Detached gallery "+Names[isle]+" at "+foot);
            }
        }
        if(ferryLights.Count!=(isle==TideMoment.Pearl?14:0))
            throw new Exception("Unexpected mooring count "+Names[isle]);
        foreach(var f in ferryLights){
            if(!f.hull.GetComponent<MeshCollider>() || f.body==null ||
               f.hull.TransformPoint(f.eye).y<=Origin.y+f.pin.y ||
               Mathf.Abs(Ground(f.pin.x,f.pin.z)-f.pin.y+.378f)>.055f)
                throw new Exception("Unseated lantern "+f.hull.name);
        }
        const float dt=1/60f;
        int before=Progress;
        if(Charting || GardenChart)throw new Exception("Chart retained a previous sea");
        for(int site=0;site<GardenCount;site++){
            var goal=GardenPin(site);
            var name=GardenName(site);
            if(Depth(goal)<=1 || Nearby(goal)!=null || DockAt(goal)!=-1 ||
               Physics.CheckCapsule(goal+Y*.51f,goal+Y*1.43f,.51f,IslandContact.Obstacles,QueryTriggerInteraction.Ignore))
                throw new Exception("Unsafe chart target "+name);
            PinGarden(site);
            if(!Charting || ChartTarget!=site)throw new Exception("Unable to chart "+name);
            FollowGarden(motor,Arrival(isle),false);
            PinGarden(site);
            if(Charting || course.Ready)throw new Exception("Unable to cancel "+name);
            PinGarden(site);
            if(site==1)FollowGarden(motor,Dock(0)+Y*2,true);
            if(site==5)FollowGarden(motor,Pearl,true);
            if(Call(goal,0)?.StartsWith(name)!=true || Charting || Progress!=before)
                throw new Exception("Chart arrival changed progress "+name);
        }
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
        Debug.Log("Garden swims "+Names[isle]+" "+2*windowCount+", eight guided approaches, clear oculus, quest progress preserved, 16 school circuits");
    }
}
#endif
