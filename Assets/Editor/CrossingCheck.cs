using System;
using UnityEngine;

// Exercise the same input state machine at low, normal and high frame rates.
public static class CrossingCheck {
    public static void Run(Meadow world){
        int count=0;
        foreach(var pool in world.pools.all){
            Check(pool);count++;
        }
        Check(world.pools.secret);
        if(count+1!=14)throw new Exception("Unexpected number of pools");
        Debug.Log("Spring transitions passed for all pools");
    }
    static void Check(IslandPools.Pool pool){
        var feet=pool.At(0,0)-Vector3.up*2.3f;
        foreach(float dt in new[]{.06f,1f/30,1f/60,1f/144}){
            var gate=new SpringTransit();
            for(float t=0;t<.57f;t+=dt)
                if(gate.Descend(pool,feet,true,dt))throw new Exception("Premature transfer");
            float tint=gate.Cover;
            if(!pool.shallow && tint==0)throw new Exception("No entry fade");
            gate.Descend(pool,feet,false,dt);
            if(gate.Cover>tint || tint-gate.Cover>.21f)throw new Exception("Abrupt cancellation");
            for(float t=0;t<.7f;t+=dt)gate.Descend(pool,feet,false,dt);
            if(gate.Cover!=0)throw new Exception("Stale veil");
            float elapsed=0;bool entered=false;
            while(elapsed<1.2f && !entered){
                entered=gate.Descend(pool,feet,true,dt);
                elapsed+=dt;
            }
            if(pool.shallow){
                if(entered || gate.Cover>0)throw new Exception("Shallow dive");
                continue;
            }
            if(!entered || gate.Cover!=1 || elapsed<.759f || elapsed>.761f+dt)
                throw new Exception("Transfer outside full cover at "+elapsed);
            for(float t=0;t<.7f;t+=dt)gate.Ascend(false,dt);
            if(gate.Cover!=0 || gate.Ascend(true,dt))throw new Exception("Return did not fade");
            int frames=0;
            while(!gate.Ascend(false,dt))if(++frames>60)throw new Exception("Return stalled");
            if(gate.Cover!=1 || gate.CanSink(true))throw new Exception("Double transfer");
            gate.CanSink(false);
            if(!gate.CanSink(true))throw new Exception("Descent stayed locked");
        }
        if(pool.shallow)return;
        var target=DeepSea.Center(pool.isle)-Vector3.up*.96f;
        foreach(float pitch in new[]{12f,35f,75f}){
            var eye=target+Quaternion.Euler(pitch,0,0)*Vector3.back*9;
            var safe=SpringTransit.SubmergedEye(target,eye,DeepSea.Surface-.42f,2);
            if(safe.y>DeepSea.Surface-.629f || (safe-target).sqrMagnitude<.0001f)
                throw new Exception("Camera above wave trough");
        }
    }
}
