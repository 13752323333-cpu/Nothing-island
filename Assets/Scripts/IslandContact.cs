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
            name!="Stone"&&name!="Basalt"&&name!="Banks"&&name!="Mill"&&name!="Halo")return;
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
                      System.Action<Place,MeshCollider> register=null,
                       System.Func<int,Vector3,float,bool> blocked=null){
        foreach(var a in props){
            if(blocked!=null && a.n=="Stone" && a.isle>=0)continue;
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
        if(blocked!=null){
            root.gameObject.AddComponent<IslandStones>().Settle(this,props,blocked,register);
            Physics.SyncTransforms();
        }
    }
    public static float Surface(Vector3 feet,float above=.26f){
        return Physics.Raycast(feet+Vector3.up*above,Vector3.down,out var hit,100,Mask,QueryTriggerInteraction.Ignore)
            ? hit.point.y : -100;
    }
    public static float Reach(Vector3 origin,Vector3 direction,float distance,float radius){
        return Physics.SphereCast(origin,radius,direction,out var hit,distance,Obstacles,QueryTriggerInteraction.Ignore)
            ? Mathf.Max(0,hit.distance-.035f):distance;
    }
    // A thin, one-sided wall can face the camera instead of the player.
    // Check both directions without changing the global backface setting
    // used by terrain probes. Bisect only a failed sightline.
    static bool CameraOpen(Vector3 focus,Vector3 eye){
        return !Physics.Linecast(eye,focus,Obstacles,QueryTriggerInteraction.Ignore)
            && !Physics.Linecast(focus,eye,Obstacles,QueryTriggerInteraction.Ignore)
            && !Physics.CheckSphere(eye,EyeRadius,Obstacles,QueryTriggerInteraction.Ignore);
    }
    internal static float CameraReach(Vector3 focus,Vector3 ray,float distance){
        float reach=Reach(focus,ray,distance,EyeRadius);
        if(reach<=.001f || CameraOpen(focus,focus+ray*reach))return reach;
        float low=0;
        for(int j=0;j<7;j++){
            float mid=(low+reach)*.5f;
            if(CameraOpen(focus,focus+ray*mid))low=mid;
            else reach=mid;
        }
        return low;
    }
    public static Vector3 CameraPosition(Vector3 focus,Vector3 back,float zoom,float dt,ref float boom,Vector3 drift=default){
        float safe=CameraReach(focus,back,zoom);
        // Retract progressively before a moving shoulder goes under a low
        // bough. The actual ray always wins, even on an abrupt reversal.
        if(drift.sqrMagnitude>.36f && safe>1.59f){
            for(int j=1;j<=5;j++){
                float time=.053f*j;
                float spare=time*5.73f;
                if(spare+1.51f>=safe)break;
                float future=Reach(focus+drift*time,back,safe-spare,EyeRadius);
                safe=Mathf.Min(safe,Mathf.Max(1.51f,future)+spare);
            }
        }
        // Pull in immediately. Retain a positive spring length on contact so
        // next frame cannot mistake a retracted camera for a fresh teleport.
        float length=boom<=0?safe:Mathf.Min(safe,Mathf.Lerp(boom,safe,1-Mathf.Exp(-dt*6)));
        boom=Mathf.Max(.001f,length);
        if(length>=2.2f)return focus+back*length;
        var direct=back*length;
        var lifted=direct+Vector3.up*((2.2f-length)*1.14f);
        Vector3 ray=Vector3.RotateTowards(back,lifted.normalized,.96f,0);
        var best=ray*CameraReach(focus,ray,lifted.magnitude);
        // Account for both the land focus and the lower swimming focus.
        // When the lintel cuts off the raised view, try the original pitch,
        // a shallower lift and a lower view, without changing azimuth.
        float Room(Vector3 d)=>Mathf.Min(d.sqrMagnitude,(d-Vector3.up*.47f).sqrMagnitude);
        if(Room(best)<1.18f*1.18f){
            if(Room(direct)>Room(best))best=direct;
            void Try(Vector3 axis){
                if(Room(best)>=1.18f*1.18f)return;
                var candidate=axis*CameraReach(focus,axis,Mathf.Min(zoom,1.94f));
                if(Room(candidate)>Room(best)+.018f)best=candidate;
            }
            Try((ray+back).normalized);
            Try(Vector3.RotateTowards(back,Vector3.down,.67f,0));
            if(Room(best)<1.0f){
                // A low beam and a rear wall can occlude the whole vertical
                // arc. Only then move to one shoulder, favouring the original
                // heading and trying both sides of the narrowest corner.
                var side=Vector3.Cross(Vector3.up,back).normalized;
                var middle=(back+ray).normalized;
                Try((middle+side*.87f).normalized);
                Try((middle-side*.87f).normalized);
                var up=Vector3.Cross(back,side);
                for(int k=0;k<12 && Room(best)<1.0f;k++){
                    float angle=k*Mathf.PI/6;
                    var radial=side*Mathf.Cos(angle)+up*Mathf.Sin(angle);
                    Try((back+radial*1.66f).normalized);
                }
            }
        }
        return focus+(best.sqrMagnitude<.0016f?back*.04f:best);
    }
    // Fade only the player-view colour passes in a corner that cannot
    // fit a third-person arm. The shadow pass stays intact.
    public static Vector4 NearLens(Vector3 feet,Vector3 eye){
        Vector3 gap=eye-feet;
        gap.y-=Mathf.Clamp(gap.y,.9f,1.68f);
        float fade=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.45f,.84f,gap.magnitude));
        return new Vector4(eye.x,eye.y,eye.z,fade);
    }
    // Work in the requested view's coordinates: manual yaw and pitch stay
    // immediate. Only the offset due to an obstruction follows a damped arc.
    public static Vector3 FollowPosition(Vector3 focus,Vector3 back,float zoom,float dt,ref float boom,ref Vector3 previous,Vector3 travel=default){
        bool cut=boom<=0 || previous.sqrMagnitude<.0001f;
        var drift=cut || dt<=0 || travel.sqrMagnitude>2.25f?Vector3.zero:Vector3.ClampMagnitude(travel/dt,12f);
        Vector3 wanted=CameraPosition(focus,back,zoom,dt,ref boom,drift)-focus;
        var frame=Quaternion.LookRotation(back);
        var local=Quaternion.Inverse(frame)*wanted;
        if(cut){
            previous=local;
            return focus+wanted;
        }
        var before=frame*previous;
        float length=local.magnitude;
        var axis=local.normalized;
        float elapsed=Mathf.Max(0,dt);
        var turn=Vector3.RotateTowards(previous.normalized,axis,4.71f*elapsed,0);
        float span=Mathf.Min(length,previous.magnitude+elapsed*8);
        if((turn-axis).sqrMagnitude>.00001f || span+.001f<length){
            var dir=frame*turn;
            span=Mathf.Max(.04f,CameraReach(focus,dir,span));
            // Interpolating between two clear shoulders can point through
            // the wall between them. Slide along its rim in small steps.
            if(span<1.41f && elapsed>0){
                var from=previous.normalized;
                var right=Vector3.Cross(Vector3.up,from).normalized;
                var top=Vector3.Cross(from,right);
                float cost=Score(turn,span);
                float angle=Mathf.Min(.15f,4.71f*elapsed);
                float probe=Mathf.Min(Mathf.Max(length,1.48f),previous.magnitude+elapsed*8);
                for(int j=0;j<8;j++){
                    float a=j*Mathf.PI*.25f;
                    var tangent=right*Mathf.Cos(a)+top*Mathf.Sin(a);
                    var candidate=from*Mathf.Cos(angle)+tangent*Mathf.Sin(angle);
                    if(candidate.z<.512f)continue;
                    float room=CameraReach(focus,frame*candidate,probe);
                    float score=Score(candidate,room);
                    if(score>cost+.0001f){cost=score;turn=candidate;span=room;}
                }
                float Score(Vector3 aim,float amount){
                    var arm=frame*aim*amount;
                    float gap=Mathf.Min(amount,(arm-Vector3.up*.48f).magnitude);
                    return Mathf.Min(gap,1.13f)+.42f*Vector3.Dot(aim,axis);
                }
            }
            previous=turn*span;
        }else previous=local;
        var armNow=frame*previous;
        // A grazing branch can halve the boom in one step. Keep its height
        // while the horizontal length retracts, provided the new ray is
        // clear in both directions. Manual pitch is already in the frame.
        float step=1.41f*elapsed;
        if((armNow.y-before.y)*travel.y>0)
            step=Mathf.Clamp(5.87f*elapsed-Mathf.Abs(travel.y),.11f*elapsed,step);
        float v=Mathf.MoveTowards(before.y,armNow.y,step);
        float radius=armNow.magnitude;
        if(Mathf.Abs(v-armNow.y)>.0001f && radius>1.18f && Mathf.Abs(v)<.79f*radius){
            var across=Vector3.ProjectOnPlane(armNow,Vector3.up).normalized;
            float reach=Mathf.Sqrt(radius*radius-v*v);
            for(int i=0;i<4;i++){
                var proposed=across*(reach-i*.075f)+Vector3.up*v;
                float d=proposed.magnitude;
                if(d<1.18f || Vector3.Dot(proposed,back)<.51f*d)break;
                if(CameraReach(focus,proposed/d,d)<d-.001f)continue;
                previous=Quaternion.Inverse(frame)*proposed;
                return focus+proposed;
            }
        }
        return focus+armNow;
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
    internal float GlideHeight {set=>low.LimitHeight=value;}
    const float LevelAbove=10f,FollowBelow=8f;
    float hoverHeight,lastFloor;
    bool holdingHeight,changingHeight,levelFlight;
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
        if(!land && branches!=null)spawn=branches.OpenStart(spawn);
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
        Gliding=holdingHeight=changingHeight=levelFlight=false;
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
    // While holding descent without steering, a narrow current takes the
    // swimmer clear of the roots. Stay on the same side, outside the deck.
    Vector3 InletFlow(Vector3 feet,Vector3 velocity){
        if(pilot.sqrMagnitude>.001f || velocity.sqrMagnitude>.01f)return velocity;
        var lake=pools.At(feet);
        if(lake==null || !lake.spring || lake.isle!=0 || Mathf.Abs(feet.x-lake.x)>1.65f ||
            feet.y>lake.level+2.7f || feet.y<lake.level-2.1f)return velocity;
        float z=feet.z-lake.z;
        if(Mathf.Abs(z)<3.46f || Mathf.Abs(z)>6.29f)return velocity;
        float offset=Mathf.Abs(DeepSea.Inlet(lake).z-lake.z)-Mathf.Abs(z);
        return Mathf.Abs(offset)<.13f?velocity:Vector3.forward*(Mathf.Sign(z)*Mathf.Clamp(offset*3,-1.7f,1.7f));
    }
    internal Vector3 Glide(Vector3 velocity,float dt,bool rise,bool sink,ref bool grounded,ref float up,bool sit=false){
        // Stepping the capsule up every obstacle is for walking only.
        if(!Gliding){
            Gliding=true;holdingHeight=changingHeight=levelFlight=false;body.stepOffset=0;branches?.Reset();
            low.Reset(body.transform.position);
        }
        if(branches!=null && !grounded && !sit)
            velocity=branches.ThroughLeaves(body.transform.position,velocity,dt);
        if(sink && !rise)velocity=InletFlow(body.transform.position,velocity);
        return low.Step(velocity,dt,rise,sink,ref grounded,ref up,sit);
    }
    internal float AirHeight(Vector3 feet)=>pools.AirHeight(feet);

    // Transport a chosen clearance along a continuous surface. On entering
    // a gap or a different floating island, keep the current world height
    // and acquire the new reference without pulling the player off course.
    float FollowTerrain(Vector3 feet,Vector3 velocity,float ground,float dt){
        if(ground< -90){holdingHeight=false;return 0;}
        if(!holdingHeight || Mathf.Abs(ground-lastFloor)>3){
            hoverHeight=Mathf.Max(0,feet.y-ground);
            holdingHeight=true;
        }
        float next=velocity.sqrMagnitude>.0001f?pools.AirFloor(feet+velocity*dt):ground;
        lastFloor=ground;
        if(next< -90 || Mathf.Abs(next-ground)>3){holdingHeight=false;return 0;}
        return Mathf.Clamp((next+hoverHeight-feet.y)/dt,-8,8);
    }
    public Vector3 Move(Vector3 velocity,float dt,bool rise,bool sink,ref bool grounded,ref float up,float ceiling=CloudFlight.Ceiling){
        if(Gliding){Gliding=false;body.stepOffset=.22f;}
        if(dt<=0)return body.transform.position;
        var start=body.transform.position;
        float ground=pools.AirFloor(start);
        float height=IslandPools.AirHeight(start.y,ground);
        // Separate thresholds keep passing ridges from toggling terrain following.
        // A gap has no ground reference. Keep the mode until there is one again.
        if(grounded)levelFlight=false;
        else if(ground>-90){
            if(height>=LevelAbove)levelFlight=true;
            else if(height<=FollowBelow)levelFlight=false;
        }
        if(changingHeight && !rise && !sink)up=0;
        changingHeight=rise || sink;
        if(rise && grounded){grounded=false;up=6*TravelPace.Vertical;}
        bool skimming=!grounded && !sink && branches!=null && Vector3.Dot(pilot,velocity)>1;
        float deflect=0;
        if(branches!=null){
            var origin=body.transform.position;
            var water=pools.At(origin);
            if(grounded || height>=FlightRules.CoastLimit || (water!=null && origin.y<=water.level+.12f))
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
        }else if(!rise)velocity=InletFlow(body.transform.position,velocity);
        float terrain=0;
        if(grounded || levelFlight || changingHeight || deflect!=0 || ceiling<CloudFlight.Ceiling ||
            (pools.At(start) is { } lakeAtStart && start.y<=lakeAtStart.level+.12f))holdingHeight=false;
        else terrain=FollowTerrain(start,velocity,ground,dt);
        int count=Mathf.Max(1,Mathf.CeilToInt(dt*Mathf.Max(velocity.magnitude,Mathf.Abs(up+deflect+terrain))/.15f));
        float step=dt/count;
        for(int i=0;i<count;i++){
            var feet=body.transform.position;
            var lake=pools.At(feet);
            bool wet=lake!=null && feet.y<=lake.level+.12f;
            if(wet && !rise){
                // Carry the capsule on the surface. Shift dives, release returns
                // slowly to the surface, and the real bed blocks deeper travel.
                float target=sink?-3.85f*TravelPace.Vertical:Mathf.Clamp((lake.level+.025f-feet.y)*5,-1.8f,1.58f);
                up=Mathf.MoveTowards(up,target,step*19);
                if(!sink && up<0)up=Mathf.Max(up,(lake.level-.12f-feet.y)*4);
                grounded=false;
            }else if(!grounded){
                float climb=Mathf.Lerp(6.8f,13.5f,Mathf.InverseLerp(10,36,height));
                float high=Mathf.SmoothStep(0,1,Mathf.InverseLerp(49,112,height));
                climb=Mathf.Lerp(climb,27,high);
                float target=rise?climb:sink?-Mathf.Max(9,climb)*(1+.34f*high):0;
                up=Mathf.MoveTowards(up,target*TravelPace.Vertical,step*(13+high*32));
                // A free-flight replay can stay near the slalom.
                float room=ceiling-feet.y;
                if(ceiling<CloudFlight.Ceiling)
                    up=Mathf.Min(up,Mathf.Max(-6,room*4));
                if(room<=.001f && up>0)up=0;
            }
            // Guidance can brake a rise or dive, but must not reverse the key.
            float vertical=up+deflect+terrain;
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
            // The downhill side of a normal step must not switch walking
            // to flight. Only spend the unused part of the step height,
            // and only when the capsule can actually stand on that face.
            if(grounded && !rise && !wet && (flags&CollisionFlags.Below)==0){
                float left=body.stepOffset+dy;
                float radius=body.radius-body.skinWidth;
                var from=body.transform.position+Vector3.up*(radius+.12f);
                if(left>0 && Physics.SphereCast(from,radius,Vector3.down,out var floorHit,
                    .12f+left,IslandContact.Obstacles,QueryTriggerInteraction.Ignore) &&
                    floorHit.normal.y>=Mathf.Cos(body.slopeLimit*Mathf.Deg2Rad))
                    flags|=body.Move(Vector3.down*left);
            }
            if((flags&(CollisionFlags.Above|CollisionFlags.Below))!=0){
                holdingHeight=false;terrain=0;
            }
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
