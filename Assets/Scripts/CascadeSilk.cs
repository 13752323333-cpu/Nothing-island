using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

internal sealed partial class ForestMesh {
    internal void LanternSilk(int start,float y,float r){
        for(int i=start;i<p.Count;i++)
            grain[i]=new Vector2(grain[i].x,(p[i].y-y)/r);
    }
}

internal sealed partial class WaterGarden {
    // Two free falls with a pool at the intermediate ledge. Uniform steps
    // in flight time give a quadratic vertical drop and a turning lip on
    // both falls. The UV runs continuously over the lip and into the pool.
    static Vector3 Spill(ForestMesh m,Vector3 source,float half,int lane){
        float jog=Sin(lane*2.183f);
        float ledge=4.031f+.108f*jog;
        float skew=Sin(lane*.174f+.3f)*.121f;
        Vector3 Sheet(float across,float t){
            float first=Clamp01((t-.071f)/.416f);
            float second=Clamp01((t-.596f)/.404f);
            float pool=SmoothStep(0,1,InverseLerp(.465f,.629f,t));
            float y=Lerp(source.y,ledge,first*first)-.19f*pool-(ledge+.022f)*second*second;
            float depth=.794f-.967f*SmoothStep(0,1,t/.084f)-
                1.291f*first-.81f*pool-.987f*second+.063f*jog*Sin(t*PI*3);
            float width=half*(1.56f-.242f*first+.216f*pool+.366f*second);
            float x=source.x+skew*t+(2*across-1)*width+.031f*jog*Sin(t*10);
            return V(x,y,source.z+depth+.037f*Pow((across-.5f)*2,2));
        }
        m.Web(7,2,24,Sheet,(u,v)=>new Color(.54f+.36f*jog,.72f+.211f*Sin(lane*4.36f),.9f));
        var hit=Sheet(.5f,.969f);hit.y=.008f;
        return hit;
    }
}
