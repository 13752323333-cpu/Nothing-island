using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// A swimmer can approach an arch from either side, or ascend through the
// oculus. The thread has to pass the same solid masonry as the controller.
public sealed partial class DeepSea {
    readonly GardenCourse course=new GardenCourse();
    readonly GardenCourse memoryPath=new GardenCourse(true);
    internal GardenCourse Course=>Charting?course:null;
    internal GardenCourse Guidance=>Charting?course:Active && memoryPath.Ready?memoryPath:null;
    Vector3 risingRing;
    bool ascending;
    internal void HideMemory(){memoryPath.Reset();ascending=false;}
    internal void GuideMemory(Vector3 feet,Vector3 mark,RainRoute.Action? task){
        if(!Active || Charting){HideMemory();return;}
        var goal=mark-Y;
        if(task!=RainRoute.Action.Rise)ascending=false;
        if(!task.HasValue){
            // The relic's centre is inside its own collider. End at a
            // reachable viewpoint on the approach side of the seal.
            if(Story.InReach){HideMemory();return;}
            float reach=Isle==TideMoment.Whale?8:3.7f;
            var offset=Z*(-reach)+Y*(Isle==TideMoment.Whale?0:1.2f);
            for(int k=0;k<14;k++){
                var way=k==13?goal+Y*reach:goal+Quaternion.Euler(0,k*30,0)*offset;
                if(!GardenCourse.Space(way))continue;
                goal=way;break;
            }
        }else if(task==RainRoute.Action.Rise){
            var v=feet-goal;
            if((mark-risingRing).sqrMagnitude>.01f || v.x*v.x+v.z*v.z>4 || v.y>.3f)ascending=false;
            if(v.x*v.x+v.z*v.z<3.4f && v.y<-.64f)ascending=true;
            risingRing=mark;
            goal+=Y*(ascending?1.35f:-1.86f);
        }
        memoryPath.ToPosition(this,feet,goal);
    }
    internal void GuideGarden(Vector3 feet){
        if(Charting)course.Guide(this,feet,ChartTarget);
    }

    internal sealed class GardenCourse {
        readonly bool mobile;
        internal GardenCourse(bool mobileGoal=false){mobile=mobileGoal;}
        int Solid=>mobile?IslandContact.Obstacles:1<<IslandContact.Layer;
        internal static bool Space(Vector3 q)=>!Physics.CheckCapsule(q+Y*.51f,q+Y*1.43f,
            Room,IslandContact.Obstacles,QueryTriggerInteraction.Ignore);
        const float Room=.63f;
        const float Body=.97f;
        readonly List<Vector3> points=new List<Vector3>(84);
        readonly List<Vector3> path=new List<Vector3>(14);
        int sea=-1,next;
        int[] previous;
        float[] cost,estimate;
        bool[] closed;
        byte[,] edges;
        Vector3 start,last,corner;
        bool tried;
        internal bool Ready=>next<path.Count;
        internal Vector3 Aim=>path[next];
        internal float Distance {get;private set;}
        internal void Reset(){
            tried=false;
            path.Clear();
            next=0;
            Distance=0;
        }

        // Reuse the static segments between dives. Never cache the leg
        // starting at the player or assume a moving animal is a wall.
        void Stations(DeepSea seaCell){
            sea=seaCell.Isle;
            points.Clear();
            points.Add(default);
            for(int i=0;i<GardenCount;i++)points.Add(seaCell.GardenPin(i));
            void Add(Vector3 q){
                if(!Physics.CheckCapsule(q+Y*.51f,q+Y*1.43f,Room,Solid,QueryTriggerInteraction.Ignore))
                    points.Add(q);
            }
            for(int j=0;j<seaCell.windowCount;j++){
                var (site,center)=seaCell.windows[j];
                var feet=seaCell.Origin+center-Y*Body;
                float reach=site==0?6.95f:site==5?5.6f:4.1f;
                var axis=seaCell.GardenFront(site);
                for(int s=-1;s<=1;s+=2){
                    var q=feet+axis*(reach*s);
                    Add(q+Y*.22f);
                    Add(q+Y*8);
                }
                if(site==5)Add(feet+Y*8);
            }
            // Waypoints at the two mouths and along the curved tunnel
            // keep a lead selected near the pearl from piercing its roof.
            for(int n=-1;n<=11;n++)Add(seaCell.Passage(n*.1f));
            for(int dock=0;dock<2;dock++){
                // Lower the swimmer before crossing the glasshouse lintel.
                var threshold=seaCell.Dock(dock);
                Add(threshold-Z*2+Y*1.1f);
                Add(threshold-Z*5.9f+Y*1.15f);
                Add(threshold-Z*9+Y*5);
            }
            Add(Arrival(sea));
            for(int x=-1;x<=1;x++)for(int j=0;j<4;j++)
                Add(seaCell.Origin+new Vector3(x*41,-17,-45+40*j));
            if(mobile)points.Add(default);
            int count=points.Count;
            previous=new int[count];cost=new float[count];estimate=new float[count];
            closed=new bool[count];
            edges=new byte[count,count];
        }
        bool Clear(Vector3 a,Vector3 b,float radius=Room){
            var v=b-a;
            float len=v.magnitude;
            return len<.01f || !Physics.CapsuleCast(a+Y*.51f,a+Y*1.43f,radius,
                v/len,len,Solid,QueryTriggerInteraction.Ignore);
        }
        // A forward sweep may start inside the extra safety margin when a
        // swimmer has nudged a pillar. Check back towards the body as well.
        bool CanLeave(Vector3 a,Vector3 b)=>Clear(a,b) && Clear(b,a,.50f);
        bool Open(int a,int b){
            byte state=edges[a,b];
            if(state==0){
                bool pass=a==0?CanLeave(points[a],points[b]):
                    Clear(points[a],points[b]) && Clear(points[b],points[a]);
                state=(byte)(pass?1:2);
                edges[a,b]=edges[b,a]=state;
            }
            return state==1;
        }
        void Plan(Vector3 p,int destination){
            Reset();
            tried=true;
            start=last=points[0]=p;
            corner=p+Y;
            if(CanLeave(p,points[destination])){path.Add(points[destination]);return;}
            for(int j=0;j<points.Count;j++){
                cost[j]=float.PositiveInfinity;
                estimate[j]=Vector3.Distance(points[j],points[destination]);
                closed[j]=false;
                edges[0,j]=edges[j,0]=0;
            }
            edges[0,destination]=2;
            // Charge a little per bend. Only test a proposed edge when its
            // endpoint reaches the front of A*, not every pair in the sea.
            void Consider(int from,int to){
                if(edges[from,to]==2)return;
                float candidate=cost[from]+Vector3.Distance(points[from],points[to])+.8f;
                if(candidate>=cost[to])return;
                previous[to]=from;
                cost[to]=candidate;
            }
            cost[0]=0;
            for(;;){
                int at=-1;
                float best=float.PositiveInfinity;
                for(int j=0;j<points.Count;j++){
                    float f=cost[j]+estimate[j];
                    if(closed[j] || f>=best)continue;
                    best=f;at=j;
                }
                if(at<0)return;
                if(at>0 && !Open(previous[at],at)){
                    cost[at]=float.PositiveInfinity;
                    for(int j=0;j<points.Count;j++)if(closed[j])Consider(j,at);
                    continue;
                }
                if(at==destination)break;
                closed[at]=true;
                for(int j=1;j<points.Count;j++)if(!closed[j])Consider(at,j);
            }
            for(int at=destination;at>0;at=previous[at])path.Add(points[at]);
            path.Reverse();
        }
        internal void Guide(DeepSea cell,Vector3 p,int site){
            if(sea!=cell.Isle)Stations(cell);
            Advance(p,site+1);
        }
        internal void ToPosition(DeepSea cell,Vector3 p,Vector3 at){
            if(sea!=cell.Isle){Stations(cell);Reset();}
            int lastPoint=points.Count-1;
            var moved=(at-points[lastPoint]).sqrMagnitude;
            if(!tried || moved>.25f){
                if(Ready && moved<9 && path.Count-next==1 && CanLeave(p,at)){
                    path[next]=points[lastPoint]=at;
                    start=p;
                }else{
                    points[lastPoint]=at;
                    Reset();
                }
                // Reuse stable connections among tunnels, gardens and arches.
                // Only the two ends of the route are free to move.
                for(int j=0;j<points.Count;j++)edges[lastPoint,j]=edges[j,lastPoint]=0;
            }
            Advance(p,lastPoint);
        }
        void Advance(Vector3 p,int destination){
            if(!tried || !Ready && (start-p).sqrMagnitude>1)Plan(p,destination);
            if(!Ready)return;
            if((p-last).sqrMagnitude>.36f){
                last=p;
                var a=next==0?start:path[next-1];
                var v=Aim-a;
                var closest=a+v*Clamp01(Vector3.Dot(p-a,v)/Max(v.sqrMagnitude,.001f));
                if((p-closest).sqrMagnitude>4 || !CanLeave(p,Aim))Plan(p,destination);
            }
            if((corner-p).sqrMagnitude>.016f){
                corner=p;
                while(next+1<path.Count && (Aim-p).sqrMagnitude<10 && CanLeave(p,path[next+1]))next++;
            }
            Distance=0;
            for(int i=next;i<path.Count;i++){
                Distance+=Vector3.Distance(p,path[i]);
                p=path[i];
            }
        }
        internal Vector3 Sample(Vector3 feet,float length){
            for(int i=next;i<path.Count;i++){
                float d=Vector3.Distance(feet,path[i]);
                if(d>length)return Vector3.Lerp(feet,path[i],length/d);
                length-=d;
                feet=path[i];
            }
            return feet;
        }
    }
}
