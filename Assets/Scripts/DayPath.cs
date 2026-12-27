using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

// Reuse the shore guide's A* and edge tests. A person walking on the ground
// cannot cross open water the way the hovering player can.
internal sealed partial class WalkRoute {
    bool DryGround(ref Vector3 q){
        float ground=island==HiddenCove.Index?HiddenCove.Floor(q):world.chart.islands[island].Floor(q);
        q.y=ground;
        if(!Physics.Raycast(q+Y*1.26f,-Y,out var hit,2.36f,Mask,QueryTriggerInteraction.Ignore) ||
           hit.normal.y<.79f || hit.point.y>ground+.29f)return false;
        q=hit.point;
        var pool=world.pools.At(q);
        if(pool!=null && q.y<pool.level+.063f)return false;
        return !Physics.CheckCapsule(q+Y*.774f,q+Y*1.94f,.58f,IslandContact.Obstacles,QueryTriggerInteraction.Ignore);
    }

    internal bool Commute(Meadow meadow,int index,Vector3 gate,Vector3 bench,List<Vector3> way){
        world=meadow;island=index;
        source=gate;goal=bench;
        if(!onFoot || !DryGround(ref gate) || !DryGround(ref bench))return false;
        if(!Clear(gate,bench)){
            System.Array.Clear(map,0,Count);
            origin=(gate+bench)*.5f-new Vector3(Side*.5f*Cell,0,Side*.5f*Cell);
            approach=false;path.Clear();front=processed=0;serial++;
            int near=Nearest(gate);
            for(int z=-1;z<=1;z++)for(int x=-1;x<=1;x++){
                int i=near+Index(x,z);
                if(Stand(i) && Clear(gate,map[i].foot))Push(i,Flat(gate-map[i].foot),-1);
            }
            Search(1536);
            if(path.Count==0)return false;
            for(int k=0;k<path.Count-1;k++)way.Add(path[k]-Y);
        }
        way.Add(bench);
        return true;
    }
}

// The first part is inside the house, then through its moving doors, down
// the real flight of steps and out onto the dry path. Distance is measured
// along the path so that a turn never produces a change of speed.
internal sealed class DayPath {
    readonly Vector3[] points;
    readonly float[] meters;
    internal readonly bool clear;
    internal readonly int revision;
    internal float Length=>meters[meters.Length-1];
    internal float Landing=>clear?Min(Length-.57f,11.67f):6.13f;
    internal float Bypass(float distance){
        // A player can enclose a path after the house is built. Use the
        // island wind at the two endpoints when no dry lane leads out.
        if(clear || distance<=Landing)return 0;
        float range=Min((Length-Landing)*.47f,2.5f);
        return Clamp01(Min(distance-Landing,Length-distance)/range);
    }
    internal Vector3 Foot(float distance){
        if(clear || distance<=Landing)return At(distance);
        return distance<(Length+Landing)*.5f?At(Landing):At(Length);
    }
    internal DayPath(WalkRoute search,Meadow world,int index,HearthMap.House h,Vector3 shop,int revision){
        this.revision=revision;
        var way=new List<Vector3>{
            h.At(new Vector3(.061f,0,1.4f)),h.At(new Vector3(0,0,-.32f)),
            h.At(Vector3.back*4.21f)
        };
        for(int i=1;i<=11;i++){
            var q=h.At(Vector3.back*(4.21f+i*.205f));
            q.y=IslandContact.Surface(q,1.35f);
            way.Add(q);
        }
        int outdoors=way.Count;
        clear=search.Commute(world,index,way[way.Count-1],shop,way);
        if(!clear)way.Add(shop);
        // A clear line of sight can still crest a low hill. Sample the
        // visible floor between turns, not the chord joining their heights.
        if(clear){
            var marked=way;
            way=new List<Vector3>(marked.Count+96);
            for(int k=0;k<marked.Count;k++){
                if(k>=outdoors){
                    var a=marked[k-1];var b=marked[k];
                    int count=CeilToInt(Vector3.Distance(a,b)/.32f);
                    for(int n=1;n<count;n++){
                        var q=Vector3.Lerp(a,b,(float)n/count);
                        q.y=index==HiddenCove.Index?HiddenCove.Floor(q):world.chart.islands[index].Floor(q);
                        q.y=IslandContact.Surface(q,.48f);
                        way.Add(q);
                    }
                }
                way.Add(marked[k]);
            }
        }
        points=way.ToArray();
        meters=new float[points.Length];
        for(int i=1;i<points.Length;i++)meters[i]=meters[i-1]+Vector3.Distance(points[i],points[i-1]);
    }
    internal Vector3 At(float distance){
        int low=0,high=points.Length-1;
        while(high-low>1){
            int mid=(low+high)/2;
            if(meters[mid]<distance)low=mid;
            else high=mid;
        }
        return Vector3.Lerp(points[low],points[high],InverseLerp(meters[low],meters[high],distance));
    }
}
