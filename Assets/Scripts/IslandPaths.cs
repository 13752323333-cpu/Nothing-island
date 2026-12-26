using System.Collections.Generic;
using UnityEngine;

// Horizontal space reserved for walking, turning and low flight. A single layout
// drives forest placement, collision baking and the rolling ground cover.
#if UNITY_6000_7_OR_NEWER
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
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
        public Vector2 Toward(Vector2 p){
            var d=p-start;
            float t=Mathf.Clamp01(Vector2.Dot(d,delta)*inverseLengthSq);
            return t*delta-d;
        }
        public float DistanceSq(Vector2 p){
            return Toward(p).sqrMagnitude;
        }
        public bool Contains(Vector2 p,float margin){
            float r=halfWidth+margin;
            return r>0 && DistanceSq(p)<r*r;
        }
    }

    // Plan the circuit before baking colliders. Locate uses these same anchors
    // to settle each encounter onto dry, level ground after the bake.
    internal sealed class Trail {
        // Start on the open side of each landing. In particular the first
        // rabbit belongs on the lip of the bridge, above the hidden bank.
        static readonly Vector3[] arrival={
            new Vector3(10.94f,0,-1.15f),new Vector3(8.56f,0,2.78f),new Vector3(9.7f,0,2.42f),
            new Vector3(8.34f,0,3.37f),new Vector3(10.39f,0,6),new Vector3(4.77f,0,7.63f),
            new Vector3(7.79f,0,4.5f)
        };
        readonly List<Lane> clearings=new List<Lane>(20);
        readonly Vector3 origin;
        readonly float extent;
        readonly int region;
        readonly Vector3[] anchors=new Vector3[RainStory.Sites];
        public Vector3 this[int i]=>anchors[i];
        public readonly float Facing;
        public float ArrivalYaw=>Facing-10; // Frame the witness beside the spirit's wings.
        readonly int ridge=-1;
        public float DriftCost(int i){
            if(i==0)return 1.8f;
            // The wind chime has a level shelf beside its approach. The
            // flatter summit beyond the laurels cuts across the root wall.
            bool chimes=region==TideMoment.Pearl && i==BreezeTrial.Site(region);
            return i==ridge || chimes?.65f:.11f;
        }

        public Trail(int id,Vector3 center,float radius,Vector3 home){
            origin=center;extent=radius;region=id;
            Facing=Mathf.Atan2(arrival[id].x,arrival[id].z)*Mathf.Rad2Deg;
            if(id==TideMoment.Ship)ridge=6;
            clearings.Add(new Lane(home,home,6.5f));
            for(int i=0;i<anchors.Length;i++){
                float angle=-Mathf.PI*.5f+(i-1)*Mathf.PI*.25f+.16f*id;
                var q=i==0?home+arrival[id]:
                    center+ForestMesh.Rad(angle)*(radius/IslandRelief.Reach*(i%2==1?.69f:.442f));
                // Stay on the shoulder of the banyan ridge and below the
                // cove's waterfall. Straight up either face requires lift.
                if(i==ridge)q=center+new Vector3(-42.28f,0,18.84f);
                if(id==HiddenCove.Index && i==5)q=center+new Vector3(-13.16f,0,13.92f);
                anchors[i]=q;
                // Allow for a player who turns as soon as E is in range.
                clearings.Add(new Lane(i==0?home:anchors[i-1],q,4.12f));
                clearings.Add(new Lane(q,q,6.35f));
            }
            clearings.Add(new Lane(anchors[anchors.Length-1],center,3.25f));
            for(int i=0;i<FarTrails.Spokes;i++){
                var cross=center+FarTrails.Point(id,radius,i);
                clearings.Add(new Lane(cross,center+FarTrails.Instrument(id,radius,i),4.27f));
            }
        }

        public bool Contains(Vector3 point,float margin=0){
            var p=new Vector2(point.x,point.z);
            foreach(var lane in clearings)if(lane.Contains(p,margin))return true;
            var q=point-origin;
            return FarTrails.Distance(region,extent,q.x,q.z)<3.82f+margin;
        }
        // The open side of a bench faces the actual path, even on the far
        // side of a ridge where the landing itself cannot be seen.
        public Vector3 PathSide(Vector3 point){
            var p=new Vector2(point.x,point.z);
            var d=clearings[0].Toward(p);
            foreach(var lane in clearings){
                var next=lane.Toward(p);
                if(next.sqrMagnitude<d.sqrMagnitude)d=next;
            }
            return new Vector3(d.x,0,d.y);
        }
        // The worn strip is much narrower than the camera clearance. Keep it
        // continuous through bends and carry the old winding path across it.
        public float Wear(Vector3 point){
            var p=new Vector2(point.x,point.z);
            float d=9;
            foreach(var lane in clearings)d=Mathf.Min(d,lane.DistanceSq(p));
            var local=point-origin;
            float winding=Mathf.Abs(local.x-1.47f*Mathf.Sin(local.z*.32f));
            float noise=Mathf.PerlinNoise(.37f*point.x+21,.37f*point.z+17)-.5f;
            float outer=FarTrails.Distance(region,extent,local.x,local.z);
            float width=Mathf.Min(Mathf.Sqrt(d),Mathf.Min(winding+.19f,outer))+.76f*noise;
            return Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.68f,.24f,width));
        }
    }
    public static readonly Trail Cove=new Trail(HiddenCove.Index,HiddenCove.Center,HiddenCove.Size,HiddenCove.Spawn);
    readonly Trail[] trails;
    public Trail Route(int id)=>id==HiddenCove.Index?Cove:trails[id];

    readonly List<Lane>[] lanes;
    readonly Place[] islands;
    // Allow for buttress roots, especially under banyans and redwoods.
    static readonly float[] TrunkRadius={.94f,.58f,1.8f,1.12f,3.12f,.96f};

    // Widen the middle of the arch, tapering back to the wider bank joints.
    public static float SpanScale(float x)=>Mathf.SmoothStep(2.19f,1.32f,Mathf.Abs(x)/6.74f);

    public IslandPaths(Chart map){
        islands=map.islands;
        lanes=new List<Lane>[islands.Length];
        trails=new Trail[islands.Length];
        for(int i=0;i<islands.Length;i++){
            var land=islands[i];
            var center=land.P;
            var home=map.Home(i);
            trails[i]=new Trail(i,center,land.s,home);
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
    public bool Blocked(int id,Vector3 p,float radius)=>Contains(id,p,radius) || trails[id].Contains(p,radius);
    public bool BlocksTree(Place tree)=>Blocked(tree.isle,tree.P,TrunkRadius[tree.isle]*tree.s);

    // Keep patches of small plants in the woods. Along the old trails leave
    // a few low mushrooms, and reserve the new sightlines for the witnesses.
    public bool KeepPlant(Place a){
        if(trails[a.isle].Contains(a.P,-.5f))return false;
        float clump=Mathf.PerlinNoise(71+a.x*.26f,119+a.z*.26f);
        return clump>(LowCover(a.isle,a.P)?.68f:.36f);
    }
}
