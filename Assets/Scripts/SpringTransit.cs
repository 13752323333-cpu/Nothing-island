using UnityEngine;

// Transfer only at full coverage. The swimmer can back out of a dive before
// crossing and a held descent key cannot send them straight back on return.
public sealed class SpringTransit {
    const float Hold=.76f;
    IslandPools.Pool source;
    float held,cover;
    bool returning,release;
    public float Cover=>Mathf.SmoothStep(0,1,cover);
    public bool Returning=>returning;
    public void Clear(){
        held=cover=0;source=null;returning=release=false;
    }
    public bool CanSink(bool down){
        if(!down)release=false;
        return down&&!release;
    }
    public bool Descend(IslandPools.Pool pool,Vector3 p,bool down,float dt){
        if(source!=pool){source=pool;held=0;}
        bool eligible=down && !release && DeepSea.CanDive(pool,p);
        held=eligible?held+dt:0;
        float goal=Mathf.InverseLerp(.33f,Hold,held);
        cover=Mathf.MoveTowards(cover,goal,dt*(goal>cover?2.6f:2.2f));
        if(held<Hold || cover<1)return false;
        held=0;source=null;
        return true;
    }
    public bool Ascend(bool request,float dt){
        returning|=request;
        cover=Mathf.MoveTowards(cover,returning?1:0,dt*(returning?3.5f:1.86f));
        if(!returning || cover<1)return false;
        release=true;returning=false;
        return true;
    }
    // Constrain the actual boom after collision avoidance, including the
    // upward pivot near walls. Re-sweep the corrected sight line.
    public static Vector3 SubmergedEye(Vector3 focus,Vector3 eye,float height,float depth){
        float blend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.94f,1.82f,depth));
        float ceiling=height-.21f;
        if(blend<=0 || eye.y<=ceiling)return eye;
        var ray=eye-focus;
        float length=ray.magnitude;
        if(length<.001f)return eye;
        float dy=Mathf.Clamp(Mathf.Lerp(eye.y,ceiling,blend)-focus.y,-length,length);
        var axis=new Vector3(ray.x,0,ray.z).normalized;
        var adjusted=axis*Mathf.Sqrt(Mathf.Max(0,length*length-dy*dy))+Vector3.up*dy;
        var dir=adjusted.normalized;
        if(dir.sqrMagnitude<.5f)return eye;
        return focus+dir*IslandContact.CameraReach(focus,dir,adjusted.magnitude);
    }
}
