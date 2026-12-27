using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// The moving surface shares its rest pose with SongWhale and the travelling
// stroke with SongWhale.cginc. Keep the water between the two flippers open.
// Feeding whales yield gradually to divers but have real mass at contact.
internal sealed class WhaleBody {
    sealed class Section {
        internal SphereCollider ball;
        internal Vector3 rest,offset,from;
        internal float radius;
    }
    readonly Transform animal;
    readonly List<Section> ribs=new List<Section>(80);
    float lastTime=-1,scale;
    Vector3 position;
    Quaternion angle;
    internal WhaleBody(Transform animal){
        this.animal=animal;
        animal.gameObject.layer=IslandContact.MovingLayer;
        var body=animal.gameObject.AddComponent<Rigidbody>();
        body.isKinematic=true;body.useGravity=false;
        void Add(Vector3 c,float r){
            var hull=animal.gameObject.AddComponent<SphereCollider>();
            hull.center=c;hull.radius=r;
            ribs.Add(new Section{ball=hull,rest=c,radius=r});
        }
        for(int j=1;j<=16;j++){
            var p=ForestMesh.WhaleSection(j,out float r);
            Add(p,r+.042f);
        }
        // The raised dorsal vane, two eyes and embossed markings extend
        // beyond the smooth flank. Retain the small crest along the spine.
        var crest=ForestMesh.WhaleFinBase;
        Add(crest,.162f);
        Add(crest+new Vector3(0,.093f,-.166f),.141f);
        Add(crest+new Vector3(0,.185f,-.281f),.103f);
        for(int side=-1;side<=1;side+=2){
            Add(ForestMesh.WhaleEye(side),.109f);
            for(int j=0;j<8;j++){
                float u=(j+.5f)/8;
                float r=.24f-.068f*u;
                Add(ForestMesh.Flipper(side,u,.18f),r);
                Add(ForestMesh.Flipper(side,u,.82f),r);
            }
            for(int j=0;j<7;j++){
                float u=(j+.5f)/7;
                float r=.231f-.067f*u;
                Add(ForestMesh.Fluke(side,u,.19f),r);
                Add(ForestMesh.Fluke(side,u,.81f),r);
            }
        }
    }
    internal void Reset()=>lastTime=-1;
    static float Ease(float a,float b,float v)=>SmoothStep(0,1,InverseLerp(a,b,v));
    internal static Vector3 Stroke(Vector3 p,float t){
        float tail=Ease(.2f,3.9f,-p.z);
        float fin=Ease(1,2.45f,Abs(p.x))*(1-Ease(1.75f,2.82f,-p.z));
        float a=t*1.93f+p.z*.67f;
        p.y+=.68f*tail*Sin(a)+fin*(.45f*Sin(t*1.73f-Abs(p.x)*.81f)+.26f);
        p.z+=.135f*tail*Cos(a)*Cos(a);
        p.x+=.067f*tail*Sin(a*.67f);
        return p;
    }
    // Analytic distance between a rounded section and an upright capsule.
    // Test the interpolated sections, including the growing calf's radius,
    // before publishing a single new rigidbody pose to PhysX.
    Vector3 Separate(Vector3 at,float f,float size,Vector3 feet,float skin){
        var relative=at-feet;
        if(relative.sqrMagnitude>256)return default;
        float deepest=0;
        Vector3 push=default;
        for(int j=0;j<ribs.Count;j++){
            var rib=ribs[j];
            var d=relative+Vector3.LerpUnclamped(rib.from,rib.offset,f);
            d.y-=Clamp(d.y,.43f,1.54f);
            float limit=skin+size*rib.radius;
            if(d.sqrMagnitude>=limit*limit)continue;
            float dist=d.magnitude;
            if(limit-dist<=deepest)continue;
            deepest=limit-dist;
            push=dist<.0001f?Vector3.up*limit:d*(deepest/dist);
        }
        return push;
    }
    float Extent(Vector3 axis,float size){
        float reach=0;
        foreach(var rib in ribs)reach=Max(reach,Vector3.Dot(axis,rib.offset)+size*rib.radius);
        return reach;
    }
    internal void Swim(float t,Vector3 goal,Quaternion look,Vector3 feet,Vector3? guest,WhaleBody mother=null){
        bool calf=mother!=null;
        float dt=t-lastTime;
        bool reset=lastTime<0 || dt<0 || dt>.36f;
        lastTime=t;
        float size=animal.localScale.x;
        if(reset){position=goal;angle=look;scale=size;dt=0;}
        float clock=calf?t*1.33f+1.61f:t;
        angle=Quaternion.RotateTowards(angle,look,dt*(calf?66:31));
        float distance2=0;
        foreach(var r in ribs){
            var q=Stroke(r.rest,clock);
            r.ball.center=q;
            r.from=r.offset;
            r.offset=angle*q*size;
            if(reset)r.from=r.offset;
            distance2=Max(distance2,(r.from-r.offset).sqrMagnitude);
        }
        // Keep a separating plane between the pair as they bank. Project
        // the actual flipper sweep and the growing calf onto the direction
        // of its swimming lane, instead of assuming two fixed widths.
        var lane=calf?mother.angle*new Vector3(-.91f,.41461f,0):Vector3.zero;
        float span=calf?mother.Extent(lane,mother.scale)+Extent(-lane,size)+.192f:0;
        if(calf)goal+=lane*Max(0,span+.61f-Vector3.Dot(lane,goal-mother.position));
        // Slow turns begin before the solid surfaces meet. On release, the
        // same speed cap eases the animal back onto the feeding circuit.
        Vector3 give=Separate(goal,1,size,feet,1.53f);
        if(guest.HasValue)give+=Separate(goal,1,size,guest.Value,1.53f);
        goal+=Vector3.ClampMagnitude(give,.97f);
        var to=Vector3.MoveTowards(position,goal,dt*(calf?8.3f:3.27f));
        int steps=Max(1,CeilToInt(((position-to).magnitude+Sqrt(distance2))/.142f));
        for(int j=1;j<=steps;j++){
            float u=j/(float)steps;
            var next=Vector3.Lerp(position,to,1f/(steps+1-j));
            float radius=Lerp(scale,size,u);
            for(int pass=0;pass<9;pass++){
                if(calf){
                    float room=span-Vector3.Dot(lane,next-mother.position);
                    if(room>0)next+=lane*room;
                }
                var a=Separate(next,u,radius,feet,.625f);
                next+=a;
                var b=guest.HasValue?Separate(next,u,radius,guest.Value,.625f):Vector3.zero;
                next+=b;
                if(a.sqrMagnitude+b.sqrMagnitude<1e-7f)break;
            }
            position=next;
        }
        animal.SetPositionAndRotation(position,angle);
        scale=size;
    }
}
