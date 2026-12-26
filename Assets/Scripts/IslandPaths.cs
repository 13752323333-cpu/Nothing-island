using System.Collections.Generic;
using UnityEngine;

// Horizontal space reserved for walking, turning and low flight. A single layout
// drives forest placement, collision baking and the rolling ground cover.
internal sealed class IslandPaths {
    readonly struct Lane {
        readonly Vector2 start,delta;
        readonly float inverseLengthSq,halfWidth;
        public Lane(Vector3 a,Vector3 b,float radius){
            start=new Vector2(a.x,a.z);
            delta=new Vector2(b.x-a.x,b.z-a.z);
            inverseLengthSq=delta.sqrMagnitude>0?1/delta.sqrMagnitude:0;
            halfWidth=radius;
        }
        public bool Contains(Vector2 p,float margin){
            var d=p-start;
            float t=Mathf.Clamp01(Vector2.Dot(d,delta)*inverseLengthSq);
            float r=halfWidth+margin;
            return r>0 && (d-t*delta).sqrMagnitude<r*r;
        }
    }

    readonly List<Lane>[] lanes;
    readonly Place[] islands;
    // Allow for buttress roots, especially under banyans and redwoods.
    static readonly float[] TrunkRadius={.94f,.58f,1.8f,1.12f,3.12f,.96f};

    // Widen the middle of the arch, tapering back to the wider bank joints.
    public static float SpanScale(float x)=>Mathf.SmoothStep(2.19f,1.32f,Mathf.Abs(x)/6.74f);

    public IslandPaths(Chart map){
        islands=map.islands;
        lanes=new List<Lane>[islands.Length];
        for(int i=0;i<islands.Length;i++){
            var land=islands[i];
            var center=land.P;
            var home=map.Home(i);
            var hut=TrailShelters.Site(map,i);
            var routes=lanes[i]=new List<Lane>(16);
            void Clearing(Vector3 at,float radius)=>routes.Add(new Lane(at,at,radius));
            Clearing(home,12);
            Clearing(center,8.7f);
            Clearing(hut,7.8f);
            routes.Add(new Lane(home,hut,4.65f));
            foreach(var seed in map.seeds){
                if(new Vector2(seed.x-land.x,seed.z-land.z).sqrMagnitude>land.s*land.s)continue;
                routes.Add(new Lane(center,seed.P,4.8f));
                Clearing(seed.P,11);
            }
            foreach(var lake in map.pools.all){
                if(lake.isle!=i || lake.shallow)continue;
                var q=lake.At(0,0);
                routes.Add(new Lane(center,q,4.65f));
                Clearing(q,Mathf.Max(lake.rx,lake.rz)+2.5f);
            }
        }
    }

    public bool Contains(int id,Vector3 point,float margin){
        var land=islands[id];
        float z=point.z-land.z;
        // Follow the winding trail painted by Blender/world.py.
        if(Mathf.Abs(z)<land.s*.87f && Mathf.Abs(point.x-land.x-1.47f*Mathf.Sin(z*.32f))<5.25f+margin)return true;
        var p=new Vector2(point.x,point.z);
        foreach(var lane in lanes[id])if(lane.Contains(p,margin))return true;
        return false;
    }

    public bool LowCover(int id,Vector3 p)=>Contains(id,p,-1.65f);
    public bool BlocksTree(Place tree)=>Contains(tree.isle,tree.P,TrunkRadius[tree.isle]*tree.s);
}
