using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Physical geometry is independent of the distance-based renderer pool. A fast
// landing (or the first frame after a return) must already see the whole island.
public sealed class IslandContact {
    public const int Layer=30;
    const int Mask=1<<Layer;
    // Moving animals and small fittings block a body and the camera, but
    // are not terrain samples for hovering, planting or slope estimation.
    internal const int MovingLayer=23;
    internal const int Obstacles=Mask | (1<<MovingLayer);
    const float EyeRadius=.21f;
    readonly Dictionary<string,Mesh> surfaces=new Dictionary<string,Mesh>();
    readonly Transform root=new GameObject("Island surfaces").transform;

    // The Blender exporter exchanges Y/Z. Reverse the winding for PhysX, except
    // for the hand-authored bridge deck and the separately baked landmark.
    public void Read(string name,Vector3[] points,int[] indices,Color32[] colors){
        bool elder=name=="Elder",tree=name=="Maple"||name=="Laurel"||name=="Cherry";
        bool study=name=="Path elder",bridge=name=="RootSpan";
        if(!elder&&!tree&&!study&&!bridge&&!name.StartsWith("Field")&&!name.StartsWith("Rock")&&
            name!="Stone"&&name!="Basalt"&&name!="Banks"&&name!="Mill"&&name!="Chimes"&&name!="Halo")return;
        var faces=new List<int>(indices.Length);
        for(int i=0;i<indices.Length;i+=3){
            int a=indices[i],b=indices[i+1],c=indices[i+2];
            if(study && colors[a].a!=0 && colors[a].a!=4)continue;
            bool flip=!study;
            if(tree||elder||bridge){
                Vector3 x=points[a],y=points[b],z=points[c];
                Vector3 mid=(x+y+z)/3;
                float radius2=mid.x*mid.x+mid.z*mid.z;
                if(bridge){
                    // Keep the solid arch, including its underside, but skip
                    // decorative moss, small dangling leaves and vine threads.
                    float deck=1.16f+.087f*Mathf.Cos(1.1f*mid.x)-.019f*mid.x*mid.x-
                        Mathf.Max(0,Mathf.Abs(mid.x)-5.63f)*.18f;
                    Vector3 normal=Vector3.Cross(y-x,z-x);
                    if(normal.sqrMagnitude<.000075f)continue;
                    if(mid.y>deck-.1f && normal.y>.009f)flip=false;
                }else{
                    // Retain the bole, flared roots and load-bearing branches.
                    // Ignore the leaf clumps and thin hanging vines.
                    float longest=Mathf.Max((x-y).sqrMagnitude,Mathf.Max((x-z).sqrMagnitude,(y-z).sqrMagnitude));
                    if(elder){
                        if(radius2>11.9f || (mid.y>4.3f && radius2>1.1f && longest<1.45f))continue;
                    }else if(radius2>3.78f || (radius2>.42f && (longest<.62f||mid.y>3.25f)))continue;
                }
            }
            faces.Add(a);faces.Add(flip?c:b);faces.Add(flip?b:c);
        }
        var mesh=new Mesh{name=name+" | solid",indexFormat=points.Length>65534?IndexFormat.UInt32:IndexFormat.UInt16};
        mesh.vertices=points;mesh.SetTriangles(faces,0);
        surfaces.Add(name,mesh);
    }
    internal MeshCollider Field(int index)=>root.Find("Field"+index).GetComponent<MeshCollider>();
    public void Build(Place[] props,Place landmark,System.Func<Place,Mesh> groveShape=null,
                      System.Action<Place,MeshCollider> register=null){
        foreach(var a in props){
            Mesh shape=groveShape?.Invoke(a);
            if(!shape && !surfaces.TryGetValue(a==landmark?"Path elder":a.n,out shape))continue;
            var obj=new GameObject(a.n){layer=Layer};
            obj.transform.SetParent(root,false);
            obj.transform.SetPositionAndRotation(a.P,Quaternion.Euler(0,a.r,0));
            obj.transform.localScale=new Vector3(a.s,a.h,a.s);
            var collider=obj.AddComponent<MeshCollider>();
            collider.sharedMesh=shape;
            register?.Invoke(a,collider);
        }
        Physics.SyncTransforms();
    }
    public static float Surface(Vector3 feet,float above=.26f){
        return Physics.Raycast(feet+Vector3.up*above,Vector3.down,out var hit,100,Mask,QueryTriggerInteraction.Ignore)
            ? hit.point.y : -100;
    }
    public static float Reach(Vector3 origin,Vector3 direction,float distance,float radius){
        return Physics.SphereCast(origin,radius,direction,out var hit,distance,Obstacles,QueryTriggerInteraction.Ignore)
            ? Mathf.Max(0,hit.distance-.035f):distance;
    }
    public static Vector3 CameraPosition(Vector3 focus,Vector3 back,float zoom,float dt,ref float boom){
        float safe=Reach(focus,back,zoom,EyeRadius);
        // Retract immediately, extend gradually. At a wall the boom can pivot
        // above the character instead of travelling through the back of its head.
        boom=boom<=0?safe:Mathf.Min(safe,Mathf.Lerp(boom,safe,1-Mathf.Exp(-dt*6)));
        var offset=back*boom;
        if(boom<2.2f){
            offset.y+=Mathf.Max(0,2.2f-boom)*1.14f;
            var ray=offset.normalized;
            offset=ray*Reach(focus,ray,offset.magnitude,EyeRadius);
        }
        return focus+offset.normalized*Mathf.Max(.04f,offset.magnitude);
    }
}

// Feet are the network and rendering origin. The capsule lives on a separate
// object so animation, wing beats and head tilt never change its physics pose.
public sealed class SpiritMotor {
    internal BranchFlight branches;
    internal Vector3 pilot;
    internal Vector3 Feet=>body.transform.position;
    readonly CharacterController body;
    readonly LowFlight low;
    readonly IslandPools pools;
    public SpiritMotor(Transform owner,IslandPools water){
        pools=water;
        var obj=new GameObject("Spirit capsule");
        obj.transform.SetParent(owner,false);
        body=obj.AddComponent<CharacterController>();
        body.height=1.94f;body.radius=.51f;body.center=Vector3.up*.97f;
        body.slopeLimit=51;body.stepOffset=.22f;body.skinWidth=.014f;body.minMoveDistance=0;
        low=new LowFlight(body,pools);
    }
    public Vector3 Reset(Vector3 spawn,bool land=true){
        branches?.Reset();
        float surface=IslandContact.Surface(spawn,1.36f);
        var lake=pools.At(spawn);
        if(land && lake!=null && surface<lake.level){
            spawn.y=lake.level+.025f;land=false;
        }
        if(land && surface>-90)spawn.y=surface;
        body.enabled=false;
        body.stepOffset=.22f;
        body.transform.position=land?spawn+Vector3.up*.12f:spawn;
        body.enabled=true;
        if(land)body.Move(Vector3.down*.24f);
        Gliding=false;
        return body.transform.position;
    }
    // Neutral buoyancy in the submerged cells. The same capsule and scene
    // layer used on land handle the inner vault and submerged architecture.
    public Vector3 Dive(Vector3 velocity,float dt)=>Dive(ref velocity,dt);
    internal Vector3 Dive(ref Vector3 velocity,float dt){
        // Neutral buoyancy. A collision cancels only the component into
        // the wall. A swimmer cannot store forward thrust while stationary
        // against a pillar and then shoot past the edge on release.
        if(body.stepOffset!=0)body.stepOffset=0;
        var motion=velocity;
        for(int turn=0;turn<3 && dt>0;turn++){
            var delta=motion*dt;
            float distance=delta.magnitude;
            if(distance<.00001f)break;
            var direction=delta/distance;
            var feet=body.transform.position;
            var basePoint=feet+Vector3.up*body.radius;
            var head=feet+Vector3.up*(body.height-body.radius);
            if(!Physics.CapsuleCast(basePoint,head,body.radius-.006f,direction,out var hit,
                distance+.047f,IslandContact.Obstacles,QueryTriggerInteraction.Ignore) ||
                Vector3.Dot(direction,hit.normal)>-.002f){
                Displace(delta);
                break;
            }
            float fraction=Mathf.Clamp01((hit.distance-.036f)/distance);
            if(fraction>0)Displace(delta*fraction);
            dt*=1-fraction;
            var normal=hit.normal;
            // A steep shore is a wall to a level stroke, never a launch ramp.
            // Keep any slope response local to this step, out of future input.
            if(Mathf.Abs(direction.y)<.15f && Mathf.Abs(normal.y)<.74f){
                normal.y=0;normal.Normalize();
            }
            motion=Vector3.ProjectOnPlane(motion,normal);
            velocity=Vector3.ClampMagnitude(velocity,motion.magnitude);
        }
        return body.transform.position;
    }
    internal Vector3 Displace(Vector3 delta){
        int steps=Mathf.Max(1,Mathf.CeilToInt(delta.magnitude/.16f));
        for(int i=0;i<steps;i++)body.Move(delta/steps);
        return body.transform.position;
    }
    internal bool Gliding { get; private set; }
    internal bool Wings=>Gliding && low.Wings;
    internal Vector3 Glide(Vector3 velocity,float dt,bool rise,bool sink,ref bool grounded,ref float up,bool sit=false){
        // Stepping the capsule up every obstacle is for walking only.
        if(!Gliding){
            Gliding=true;body.stepOffset=0;branches?.Reset();
            low.Reset(body.transform.position);
        }
        return low.Step(velocity,dt,rise,sink,ref grounded,ref up,sit);
    }
    public Vector3 Move(Vector3 velocity,float dt,bool rise,bool sink,ref bool grounded,ref float up,float ceiling=CloudFlight.Ceiling){
        if(Gliding){Gliding=false;body.stepOffset=.22f;}
        if(dt<=0)return body.transform.position;
        if(rise && grounded){grounded=false;up=6;}
        bool skimming=!grounded && !sink && branches!=null && Vector3.Dot(pilot,velocity)>1;
        float deflect=0;
        if(branches!=null){
            var origin=body.transform.position;
            var water=pools.At(origin);
            if(grounded || origin.y>=FlightRules.CoastLimit || (water!=null && origin.y<=water.level+.12f))
                branches.Reset();
            else{
                float vertical=rise?Mathf.Max(up,4):sink?Mathf.Min(up,-4):up;
                vertical=Mathf.Min(vertical,Mathf.Max(0,ceiling-origin.y)*4);
                var intent=pilot+Vector3.up*(rise?1:sink?-1:0);
                var stepVelocity=branches.Guide(origin,velocity+Vector3.up*vertical,intent,dt,ceiling);
                deflect=stepVelocity.y-vertical;
                velocity=new Vector3(stepVelocity.x,0,stepVelocity.z);
            }
        }
        if(!sink){
            var feet=body.transform.position;
            var basin=pools.At(feet);
            if(basin!=null)velocity=basin.SurfaceDrift(feet,velocity,rise);
        }
        int count=Mathf.Max(1,Mathf.CeilToInt(dt*Mathf.Max(velocity.magnitude,Mathf.Abs(up+deflect))/.15f));
        float step=dt/count;
        for(int i=0;i<count;i++){
            var feet=body.transform.position;
            var lake=pools.At(feet);
            bool wet=lake!=null && feet.y<=lake.level+.12f;
            if(wet && !rise){
                // Carry the capsule on the surface. Shift dives, release returns
                // slowly to the surface, and the real bed blocks deeper travel.
                float target=sink?-3.85f:Mathf.Clamp((lake.level+.025f-feet.y)*5,-1.8f,1.58f);
                up=Mathf.MoveTowards(up,target,step*19);
                if(!sink && up<0)up=Mathf.Max(up,(lake.level-.12f-feet.y)*4);
                grounded=false;
            }else if(!grounded){
                float climb=Mathf.Lerp(6.8f,13.5f,Mathf.InverseLerp(10,36,feet.y));
                float high=Mathf.SmoothStep(0,1,Mathf.InverseLerp(49,112,feet.y));
                climb=Mathf.Lerp(climb,27,high);
                float target=rise?climb:sink?-Mathf.Max(9,climb)*(1+.34f*high):0;
                up=Mathf.MoveTowards(up,target,step*(13+high*32));
                // A free-flight replay can stay near the slalom.
                float room=ceiling-feet.y;
                if(ceiling<CloudFlight.Ceiling)
                    up=Mathf.Min(up,Mathf.Max(-6,room*4));
                if(room<=.001f && up>0)up=0;
            }
            // Guidance can brake a rise or dive, but must not reverse the key.
            float vertical=up+deflect;
            if(deflect<0 && rise && up>=0)vertical=Mathf.Max(0,vertical);
            if(deflect>0 && sink && up<=0)vertical=Mathf.Min(0,vertical);
            float dy=grounded?-.055f-velocity.magnitude*step*.72f:Mathf.Min(vertical*step,Mathf.Max(0,ceiling-feet.y));
            var horizontal=velocity*step;
            if(wet && !sink && horizontal.sqrMagnitude>1e-8f){
                // A rounded underside must not push a surface swimmer down
                // against buoyancy. Keep the tangential motion along its edge.
                float d=horizontal.magnitude;
                if(Physics.SphereCast(feet+Vector3.up*1.4f,.515f,horizontal/d,out var hit,d+.065f,IslandContact.Obstacles,QueryTriggerInteraction.Ignore)){
                    var n=hit.normal;n.y=0;n.Normalize();
                    horizontal-=n*Mathf.Min(0,Vector3.Dot(horizontal,n));
                }
            }
            var flags=body.Move(horizontal+Vector3.up*dy);
            if((flags&CollisionFlags.Above)!=0 && up>0)up=0;
            grounded=!rise && (flags&CollisionFlags.Below)!=0;
            if(grounded){
                up=0;
                // A glancing blow on a limb while flying forward isn't a landing.
                // Releasing movement or holding Shift still allows perching.
                if(skimming && !wet && branches.OnLimb(body.transform.position)){
                    grounded=false;up=1.5f;
                }else skimming=false;
            }
            if(wet && feet.y<lake.level-.08f)grounded=false;
        }
        return body.transform.position;
    }
}
