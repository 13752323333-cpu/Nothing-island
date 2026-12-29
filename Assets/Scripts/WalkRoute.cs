using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

// The ground and the collision hulls stay put when a renderer changes LOD.
// Explore just the part of that surface the traveller needs, one shore at a
// time. A search never moves the player's collider, even for a test step.
internal sealed partial class WalkRoute {
    // The longest headland is 219 m from its centre. Keep the original
    // 1.3 m cells and the same capsule precision all the way out to the lip.
    const int Mask=1<<IslandContact.Layer;
    readonly int Side,Count;
    readonly float Cell;
    readonly bool onFoot;
    static readonly Vector3 Y=Vector3.up;
    readonly int[] Step;
    internal WalkRoute(bool pedestrian=false){
        onFoot=pedestrian;
        Side=onFoot?128:352;
        Cell=onFoot?.68f:1.3f;
        Count=Side*Side;
        Step=new[]{1,1+Side,Side,Side-1,-1,-1-Side,-Side,1-Side};
        map=new CellData[Count];
        open=new int[Count];
    }
    struct CellData {
        internal Vector3 foot;
        internal int status,parent,heap;
        internal float cost,rank;
        internal byte terrain,checkedEdges,passable;
        internal bool dry;
    }
    readonly CellData[] map;
    readonly int[] open;
    readonly List<Vector3> path=new List<Vector3>(128);
    readonly List<Vector3> trace=new List<Vector3>(128);
    Meadow world;
    int island=-1,serial,front,processed,cursor;
    Vector3 origin,goal,source;
    bool mostRecent,approach,byLand;
    internal bool Ready=>mostRecent && path.Count>0;
    internal bool Searching=>mostRecent && front>0;
    internal Vector3 Aim=>Ready?path[cursor]:goal;
    internal float Distance {get;private set;}
    internal bool For(Vector3 target)=>Ready && Flat(target-goal)<.18f;
    static float Flat(Vector3 v)=>Sqrt(v.x*v.x+v.z*v.z);
    int Index(int x,int z)=>z*Side+x;
    int Nearest(Vector3 p){
        var d=(p-origin)/Cell;
        return Index(Clamp(RoundToInt(d.x),2,Side-3),Clamp(RoundToInt(d.z),2,Side-3));
    }
    // Give a turning player room along a bank. A deck high enough
    // above the water remains usable even when its footprint is wet.
    bool WetBank(Vector3 p){
        var water=world.pools.At(p);
        return water!=null && p.y<water.level+.27f;
    }
    bool Ground(ref Vector3 q){
        if(onFoot)return DryGround(ref q);
        if(ShoreVisit.Margin(world.chart,q,island)>-1.4f)return false;
        float h=island==HiddenCove.Index?HiddenCove.Floor(q):world.chart.islands[island].Floor(q);
        q.y=h;
        var lake=world.pools.At(q);
        if(lake!=null)q.y=Max(h,lake.level);
        if(!Physics.Raycast(q+Y*1.7f,-Y,out var hit,9,Mask,QueryTriggerInteraction.Ignore))return false;
        if(byLand){
            var step=hit.point;
            var side=Vector3.right*.32f;
            var along=Vector3.forward*.32f;
            if(lake!=null && step.y<lake.level+.27f || WetBank(step+side) || WetBank(step-side) ||
               WetBank(step+along) || WetBank(step-along))return false;
        }
        if(lake!=null && hit.point.y<lake.level+.12f)q.y=lake.level+.025f;
        else{
            if(hit.normal.y<.724f || hit.point.y<h-1.2f)return false;
            // A ray through the top of a loose boulder can return a gentle
            // normal even though its leading face is taller than a step.
            // The bridge is part of Floor(), the cove's jetty is separate.
            // The shaped bank mesh can rise above its analytical floor.
            // Test collider identity before discarding a broad, flat shelf.
            if(island!=HiddenCove.Index && lake==null && hit.point.y>h+.24f &&
               (!byLand || hit.collider!=world.groundHulls[island]))return false;
            q=hit.point;
        }
        // On a grade, lift the lower sphere along the ground normal's
        // vertical projection. On level ground keep it low to catch roots.
        if(byLand)return !Physics.CheckCapsule(q+Y*(.675f/hit.normal.y+.052f),q+Y*1.67f,
            .66f,IslandContact.Obstacles,QueryTriggerInteraction.Ignore);
        // Leave extra clearance when gliding under a crown.
        return !Physics.CheckCapsule(q+Y*.817f,q+Y*2.41f,.59f,IslandContact.Obstacles,QueryTriggerInteraction.Ignore);
    }
    bool Stand(int i){
        ref var cell=ref map[i];
        if(cell.terrain==0 || cell.dry!=byLand){
            // Replace just the touched cells when landing or taking off.
            cell.dry=byLand;cell.checkedEdges=cell.passable=0;
            int x=i%Side,z=i/Side;
            var p=origin+new Vector3(x*Cell,0,z*Cell);
            bool good=x>0 && z>0 && x<Side-1 && z<Side-1 && Ground(ref p);
            cell.foot=p;
            cell.terrain=(byte)(good?1:2);
        }
        return cell.terrain==1;
    }
    bool Across(Vector3 a,Vector3 b){
        var d=b-a;
        if(Abs(d.y)>Flat(d)*.88f+.11f)return false;
        if(byLand){
            float low=.754f+.226f*InverseLerp(.27f,.597f,Abs(d.normalized.y));
            return !Physics.CapsuleCast(a+Y*low,a+Y*1.67f,.66f,d.normalized,d.magnitude,
                IslandContact.Obstacles,QueryTriggerInteraction.Ignore);
        }
        if(onFoot)return !Physics.CapsuleCast(a+Y*.77f,a+Y*1.94f,.573f,d.normalized,d.magnitude,
            IslandContact.Obstacles,QueryTriggerInteraction.Ignore);
        float clearance=.727f+.13f*InverseLerp(.25f,.51f,Abs(d.normalized.y));
        return !Physics.CapsuleCast(a+Y*clearance,a+Y*2.41f,.575f,d.normalized,d.magnitude,IslandContact.Obstacles,QueryTriggerInteraction.Ignore);
    }
    bool Link(int a,int b,int direction){
        ref var c=ref map[a];
        int bit=1<<direction;
        if((c.checkedEdges&bit)!=0)return (c.passable&bit)!=0;
        int reverse=1<<((direction+4)&7);
        c.checkedEdges|=(byte)bit;
        map[b].checkedEdges|=(byte)reverse;
        var middle=(c.foot+map[b].foot)*.5f;
        if(!Ground(ref middle) || !Across(c.foot,middle) || !Across(middle,map[b].foot))return false;
        c.passable|=(byte)bit;map[b].passable|=(byte)reverse;
        return true;
    }
    // The highest priority is at the root. Decreasing a cost reuses its slot.
    void Set(int slot,int item){open[slot]=item;map[item].heap=slot;}
    void Push(int i,float cost,int parent){
        ref var c=ref map[i];
        int k=c.status==serial?c.heap:front++;
        c.status=serial;c.parent=parent;c.cost=cost;c.rank=cost+1.23f*Flat(c.foot-goal);
        while(k>0){
            int p=(k-1)>>1;
            if(map[open[p]].rank<=c.rank)break;
            Set(k,open[p]);k=p;
        }
        Set(k,i);
    }
    int Pop(){
        int i=open[0],last=open[--front];
        int k=0;
        while(2*k+1<front){
            int n=2*k+1;
            if(n+1<front && map[open[n+1]].rank<map[open[n]].rank)n++;
            if(map[last].rank<=map[open[n]].rank)break;
            Set(k,open[n]);k=n;
        }
        if(front>0)Set(k,last);
        map[i].status=-serial;
        return i;
    }
    void Start(Vector3 p,Vector3 to){
        path.Clear();goal=to;source=p;cursor=front=processed=0;serial++;
        mostRecent=true;
        // The marker can be inside a seat or a solid instrument. The last
        // step belongs on the visitor's side, with enough room to turn.
        approach=byLand || Physics.CheckCapsule(to-Y*.94f,to+Y*.83f,1.15f,1<<IslandContact.MovingLayer,QueryTriggerInteraction.Ignore);
        if(Flat(p-to)<3.6f && !approach){path.Add(to);return;}
        if(approach && (p+Y-to).sqrMagnitude<2.15f*2.15f){path.Add(p+Y);return;}
        int near=Nearest(p);
        // Start on either side of a grid boundary without trusting a point
        // on the other side of a tree. The player may be mid-jump.
        for(int z=-1;z<=1;z++)for(int x=-1;x<=1;x++){
            int i=near+Index(x,z);
            if(!Stand(i))continue;
            var a=p;a.y=map[i].foot.y;
            if(Across(a,map[i].foot))Push(i,Flat(p-map[i].foot),-1);
        }
    }
    bool Clear(Vector3 a,Vector3 b){
        int n=CeilToInt(Flat(a-b)/.58f);
        var last=a;
        for(int i=1;i<=n;i++){
            var q=Vector3.Lerp(a,b,i/(float)n);
            if(!Ground(ref q) || !Across(last,q))return false;
            last=q;
        }
        return true;
    }
    void Finish(int end){
        trace.Clear();front=0;
        for(int i=end;i!=-1;i=map[i].parent)trace.Add(map[i].foot);
        if(onFoot || Flat(trace[trace.Count-1]-source)>.32f)path.Add(trace[trace.Count-1]+Y);
        for(int i=trace.Count-1;i>0;){
            int next=i-1;
            for(int j=Max(0,i-6);j<i-1;j++){
                if(Clear(trace[i],trace[j])){next=j;break;}
            }
            path.Add(trace[next]+Y);i=next;
        }
        if(approach){
            var a=trace[0];
            var d=Vector3.ProjectOnPlane(goal-a,Y);
            if(path.Count==0)path.Add(a+Y);
            for(float left=1.23f;left<d.magnitude-.06f;left+=.14f){
                var next=a+d.normalized*(d.magnitude-left);
                if(!Ground(ref next) || !Across(a,next))continue;
                path.Add(next+Y);break;
            }
            return;
        }
        if(!onFoot && path.Count>0 && Flat(path[path.Count-1]-goal)<.38f)path.RemoveAt(path.Count-1);
        path.Add(goal);
    }
    void Search(int budget){
        while(front>0 && budget-->0){
            if(++processed>12288){front=0;return;}
            int a=Pop();
            ref var current=ref map[a];
            if(onFoot){
                if(Flat(current.foot-goal)<1.48f && Clear(current.foot,goal)){Finish(a);return;}
            }else if(approach?(current.foot+Y-goal).sqrMagnitude<=2.18f*2.18f:Flat(current.foot-goal)<=1.3f){Finish(a);return;}
            for(int dir=0;dir<8;dir++){
                int b=a+Step[dir];
                ref var other=ref map[b];
                if(other.status==-serial || !Stand(b))continue;
                var delta=other.foot-current.foot;
                float pitch=Abs(delta.y)/Max(.01f,Flat(delta));
                float cost=current.cost+delta.magnitude+Abs(delta.y)*(.36f+1.7f*SmoothStep(0,1,pitch));
                if(other.status==serial && cost>=other.cost || !Link(a,b,dir))continue;
                Push(b,cost,a);
            }
        }
    }
    internal void Hide(){mostRecent=false;}
    // A newly opened hollow changes the physical surface without changing
    // the island. Re-sample the next time a route is requested.
    internal void Invalidate(){Hide();island=-1;}
    internal void Guide(Meadow meadow,int index,Vector3 p,Vector3 target,int budget=34,bool walking=false){
        if(index<0 || index>HiddenCove.Index){Hide();return;}
        if(byLand!=walking){byLand=walking;mostRecent=false;}
        if(index!=island || world!=meadow){
            System.Array.Clear(map,0,Count);
            world=meadow;island=index;
            origin=(index==HiddenCove.Index?HiddenCove.Center:world.chart.islands[index].P)
                -new Vector3(Side*.5f*Cell,0,Side*.5f*Cell);
            mostRecent=false;
        }
        bool changed=!mostRecent || Flat(target-goal)>.17f;
        if(!changed && Ready){
            while(cursor+1<path.Count && Flat(p-path[cursor])<.38f){
                // Turning early at a sharp bend can cut through the foot of
                // a wayside lantern even when both planned legs were clear.
                if(Flat(p-path[cursor])>.19f && !Clear(p,path[cursor+1]-Y))break;
                cursor++;
            }
            var start=cursor==0?source:path[cursor-1];
            var edge=path[cursor]-start;edge.y=0;
            var nearest=start+edge*Clamp01(Vector3.Dot(p-start,edge)/Max(.001f,edge.sqrMagnitude));
            changed=Flat(p-nearest)>2.45f;
        }else if(!changed)changed=Flat(p-source)>(Searching?6:3);
        if(changed)Start(p,target);
        if(Searching)Search(budget);
        Distance=0;
        if(!Ready)return;
        var v=p;
        for(int i=cursor;i<path.Count;i++){Distance+=Flat(path[i]-v);v=path[i];}
    }
    internal Vector3 Sample(Vector3 from,float length){
        for(int i=cursor;i<path.Count;i++){
            float d=Flat(path[i]-from);
            if(length<d)return Vector3.Lerp(from,path[i],length/d);
            length-=d;from=path[i];
        }
        return Ready?path[path.Count-1]:goal;
    }
}
