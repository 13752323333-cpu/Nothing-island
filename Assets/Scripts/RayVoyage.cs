using UnityEngine;

// A ray's animation, saddle and both players share one analytic path. The
// rider is not parented to a pooled renderer that can change its world tile.
public sealed partial class RayVoyage {
    public const int Count=9, FirstMode=4;
    public int Index {get;private set;}=-1;
    public bool Active=>Index>=0;
    public bool Seated {get;private set;}
    float lastYaw;
    public float Turn {get;private set;}
    public struct Frame {
        public Vector3 center;
        public Quaternion rotation;
        public float scale;
        public float Heading=>rotation.eulerAngles.y;
        public Vector3 Seat(bool rear){
            float z=rear?-.95f:.48f;
            float u=(z/scale+6.38f)/11.2f;
            float h=.12f+.62f*Mathf.Pow(Mathf.Sin(u*Mathf.PI),.61f)*(1.11f+1.19f*u);
            return center+rotation*new Vector3(0,h*scale+.025f,z);
        }
    }
    public static Frame Sample(int i,float clock,Vector3 near){
        int family=i/3,age=i%3;
        float a=clock*(.094f-.011f*family)+family*2.18f-.144f*age;
        // Leave room for the outer calf and the adult's extended fins
        // between the first two lyres and the flowering island.
        float r=(family==0?76:92+family*18)+age*10;
        var origin=family==0?new Vector3(-115,230,107):family==1?new Vector3(218,197,-96):new Vector3(-23,252,-254);
        var pos=origin+new Vector3(Mathf.Sin(a)*r,7*Mathf.Sin(2*a)-age*6,Mathf.Cos(a)*r);
        return new Frame {
            center=CloudFlight.Nearest(pos,near),
            rotation=Quaternion.LookRotation(new Vector3(Mathf.Cos(a),14/r*Mathf.Cos(2*a),-Mathf.Sin(a)))*
                Quaternion.Euler(0,0,-11+Mathf.Sin(3*a)*7),
            scale=age==0?1.61f:age==1?.8f:.53f
        };
    }
    public static int Nearest(float t,Vector3 p,out float distance){
        int best=0;distance=float.MaxValue;
        for(int i=0;i<Count;i++){
            float d=Vector3.Distance(p,Sample(i,t,p).Seat(false));
            if(d<distance){distance=d;best=i;}
        }
        return best;
    }
    // The wings climb past the rider on banked turns. Raise a side view
    // progressively while preserving the horizon from behind the saddle.
    public static float ViewPitch(float pitch,float orbit){
        float side=Mathf.Abs(Mathf.Sin(orbit*Mathf.Deg2Rad));
        return Mathf.Max(pitch,12+18*side*side);
    }
    public void Start(float t,Vector3 p){
        End();Index=Nearest(t,p,out _);
    }
    public void End(){Index=-1;Seated=false;Turn=0;DropReins();}
    public bool Step(float t,float dt,bool rear,ref Vector3 p,ref float heading){
        Turn=0;
        if(!Active)return false;
        if(FreeHelm)return true;
        var frame=BoardFrame(t,dt,p);
        Vector3 goal=CloudSaddle.Seat(Index,frame,rear);
        if(!Seated){
            if(WaitTime>24){End();return false;}
            // Approach from overhead. If an arch or a cliff blocks the way,
            // climb above it first. Cancel safely underneath a solid ledge.
            var aim=goal;
            float range=Vector3.Distance(p,goal);
            aim.y=Mathf.Min(SkyReins.Cap,goal.y+Mathf.SmoothStep(0,8,Mathf.InverseLerp(2,28,range)));
            approach.Route(p,ref aim,dt,false,true);
            Vector3 delta=aim-p;
            float room=IslandContact.Reach(p+Vector3.up*.86f,delta.normalized,delta.magnitude,.65f);
            if(room+.01f<delta.magnitude){
                delta=Vector3.up*4;
                if(IslandContact.Reach(p+Vector3.up,Vector3.up,3,.6f)<2){
                    End();return false;
                }
            }
            float speed=Mathf.Clamp(13+range*1.28f,14,56);
            p=Vector3.MoveTowards(p,p+delta,speed*dt);
            if(new Vector2(delta.x,delta.z).sqrMagnitude>.01f)
                heading=Mathf.LerpAngle(heading,range<6?frame.Heading:Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg,1-Mathf.Exp(-dt*7));
            if((goal-p).sqrMagnitude>.035f || NeedsLift && WaitTime<1.18f){p=CloudFlight.Fold(p);return true;}
            lastYaw=frame.Heading;Seated=true;
        }
        Turn=Mathf.DeltaAngle(lastYaw,frame.Heading);
        heading=lastYaw=frame.Heading;p=CloudFlight.Fold(goal);
        return true;
    }
    public static void Sit(Spirit spirit,int ray,bool rear,float time,Vector3 near){
        var frame=Sample(ray,time,near);
        var q=frame.Seat(rear);
        spirit.Put(q,frame.Heading,0,2,time,-100,riding:true);
        spirit.root.SetPositionAndRotation(q,frame.rotation);
    }
}
