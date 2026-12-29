#if UNITY_EDITOR
using UnityEngine;

// Exercise the real capsule without teleporting between objectives. Both
// orders matter: players can reach a game before the chapter's first meeting.
public static class WalkChecks {
    static void Assert(bool ok,string message){
        if(!ok)throw new System.InvalidOperationException("Low flight: "+message);
    }
    static void CheckDrop(SpiritMotor motor,Vector3 start){
        var flat=motor.Reset(start);
        foreach(float gap in new[]{.20f,.29f,1.1f})foreach(bool rise in new[]{false,true}){
            var edge=motor.Reset(flat+Vector3.up*gap,false);
            bool grounded=true;
            float climb=0;
            motor.pilot=Vector3.zero;
            var next=motor.Move(Vector3.zero,1f/30,rise,false,ref grounded,ref climb);
            if(rise)Assert(!grounded && next.y>edge.y,"takeoff above a step");
            else if(gap<.22f)Assert(grounded && Mathf.Abs(next.y-flat.y)<.02f,"short drop");
            else Assert(!grounded && edge.y-next.y<.08f,"no snapping over a drop");
        }
    }

    static void CheckBridge(Meadow world){
        var spring=world.pools.all.Find(l=>l.spring);
        var pool=spring.At(0,0);
        var near=world.chart.Home(0);
        var far=near+Vector3.up*21;
        var low=RainBell.VeilScale(false,0,pool,near,null);
        var high=RainBell.VeilScale(false,0,pool,far,null);
        Assert(low.y>0 && low.y<high.y && low.z*3.62f>1.29f*IslandPaths.SpanScale(0),"water curls beside bridge");
        Assert(RainBell.VeilScale(false,0,pool,far,near)==low,"guest on bridge");
        // Bound the entire seven-metre wrapped lane, including the tail.
        float top=spring.level+7.4f*high.y;
        for(int i=-67;i<=67;i++)
            Assert(top+.09f<Place.Deck(i*.1f,pool.z),"ink above bridge "+i);
        foreach(var lake in world.pools.all){
            var center=lake.At(0,0);
            if(lake.shallow)continue;
            if(!lake.spring)Assert(RainBell.VeilScale(false,lake.isle,center,near,null)==Vector3.one*.67f,"open spring");
            Assert(RainBell.VeilScale(true,lake.isle,center,near,null)==Vector3.one,"deep spring");
        }
    }

    static void CheckHareView(Vector3 feet,Vector3 hare){
        var pivot=feet+Vector3.up*1.54f;
        var delta=hare-pivot;
        float yaw=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
        // Settle at the same spot from either shoulder and three pitches.
        for(int side=-24;side<=24;side+=12)for(int pitch=0;pitch<=20;pitch+=10){
            var lens=new WitnessLens();
            var back=Quaternion.Euler(pitch,yaw+side,0)*Vector3.back;
            Vector3 arm=back,offset=default;
            float field=0;
            for(int f=0;f<60;f++)offset=lens.Sample(pivot,back,hare,FlightRules.Close,
                1f/60,0,0,false,out arm,out field);
            var eye=pivot+arm*IslandContact.CameraReach(pivot,arm,FlightRules.Close);
            var ray=Quaternion.Inverse(Quaternion.LookRotation(pivot+offset-eye))*(hare-eye);
            float half=ray.z*Mathf.Tan(field*Mathf.Deg2Rad*.5f);
            Assert(!Physics.Linecast(eye,hare,IslandContact.Obstacles,QueryTriggerInteraction.Ignore) &&
                Mathf.Abs(ray.y)<half*.66f && Mathf.Abs(ray.x)<half,"hare behind bridge or out of frame");
        }
    }

    // Use the actual on-foot acceleration and stopping distance, with the
    // same two targets as Destination. Switching from a witness to a spring
    // must also release the dry-ground restriction on the same route object.
    public static void CheckOnFoot(){
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
        var world=new Meadow();
        using var cove=new HiddenCove(world.pools,world.canopy);
        var motor=new SpiritMotor(new GameObject("Shore walk").transform,world.pools){branches=world.canopy};
        _=new HearthMap(world);
        Physics.SyncTransforms();
        CheckDrop(motor,world.chart.Home(0));
        CheckBridge(world);
        using var shore=new ShoreKin();
        var route=new WalkRoute();
        int legs=0,steps=0,views=0;
        float distance=0;
        for(int i=0;i<=HiddenCove.Index;i++){
            var home=i==HiddenCove.Index?HiddenCove.Spawn:world.chart.Home(i);
            var story=new RainStory(snapshot:(1<<i)-1);
            shore.Bind(world,i,story);
            Physics.SyncTransforms();
            int heart=ShoreVisit.Heart(i),game=BreezeTrial.Site(i);
            foreach(int hz in new[]{24,30,60,120})foreach(bool run in new[]{false,true}){
                var p=home;
                bool grounded=true;
                float up=0,dt=1f/hz;
                void Go(int id){
                    var goal=shore.Sites[id];
                    var marker=goal+Vector3.up*(id==heart || id==game?1.18f:1.16f);
                    Vector3 velocity=Vector3.zero;
                    int slow=0;
                    bool braking=false;
                    float nearest=float.MaxValue;
                    route.Hide();
                    for(int frame=0;frame<hz*170;frame++){
                        if(i==0 && id==heart && hz==60 && !run && views<7 && Vector3.Distance(p,goal)<4.21f-.28f*views){
                            CheckHareView(p,shore.Witness(id).Point);
                            views++;
                        }
                        braking|=(p-goal).sqrMagnitude<2.45f*2.45f;
                        if(braking){
                            if(velocity.sqrMagnitude<1e-6f){
                                Assert(shore.Nearest(story,p,4.25f)==id,"nearest witness "+i+"/"+id);
                                legs++;
                                return;
                            }
                            motor.pilot=Vector3.zero;
                        }else{
                            route.Guide(world,i,p,marker,walking:true);
                            if(route.Searching)continue;
                            if(!route.Ready)break;
                            if(route.Distance<nearest-.12f){nearest=route.Distance;slow=0;}
                            if(++slow>2*hz)break;
                            motor.pilot=Vector3.ProjectOnPlane(route.Aim-p,Vector3.up).normalized;
                        }
                        velocity=FootTravel.Accelerate(velocity,motor.pilot,FootTravel.Speed(run),dt);
                        var before=p;
                        p=motor.Move(velocity,dt,false,false,ref grounded,ref up);
                        var pool=world.pools.At(p);
                        if(!grounded || pool!=null && p.y<pool.level+.13f)break;
                        distance+=Vector3.ProjectOnPlane(p-before,Vector3.up).magnitude;
                        steps++;
                    }
                    throw new System.InvalidOperationException($"Walking to {i}/{id} at {hz} Hz run={run} near {p}, aiming at {route.Aim}");
                }
                // Both orders. Turn at interaction range, never teleport
                // onto the top of an instrument for the second approach.
                foreach(bool first in new[]{true,false}){
                    p=motor.Reset(home);grounded=true;up=0;
                    Go(first?heart:game);
                    Go(first?game:heart);
                }
                for(int j=0;j<shore.Sites.Length;j++)if(j!=heart && j!=game){
                    p=motor.Reset(home);grounded=true;up=0;
                    Go(j);
                }
                var spring=i==HiddenCove.Index?world.pools.secret:world.pools.all.Find(l=>l.isle==i && !l.shallow);
                var water=spring.At(0,0)+Vector3.up;
                route.Guide(world,i,home,water,13000);
                Assert(route.Ready && route.For(water),"spring after walk "+i);
            }
        }
        Assert(views==7,"seven distances on the bridge");
        Debug.Log($"WALK hare {views*15} clear views from the bridge.");
        Debug.Log($"WALK shore {legs} visits, {steps} steps, {distance:F1} m. All dry, grounded and within reach.");
    }

    static void CheckStones(Meadow world){
        var fieldwork=Object.FindAnyObjectByType<IslandStones>();
        Assert(fieldwork!=null,"missing outcrops");
        var root=fieldwork.transform;
        var contacts=new System.Collections.Generic.Dictionary<Vector3,MeshCollider>();
        var fields=new MeshCollider[world.chart.islands.Length];
        long painted=0,solid=0;
        foreach(Transform child in root){
            if(child.name=="Stone"){
                var stone=child.GetComponent<MeshCollider>();
                Assert(stone && stone.enabled && stone.sharedMesh && !stone.isTrigger,"missing solid stone");
                solid+=stone.sharedMesh.GetIndexCount(0);
                contacts.Add(child.position,stone);
            }
            if(child.TryGetComponent<MeshFilter>(out var batch) && child.GetComponent<MeshRenderer>().enabled)
                painted+=batch.sharedMesh.GetIndexCount(0);
        }
        Assert(solid>0 && solid==painted,"stone batches disagree with solid surfaces");
        foreach(var a in world.chart.props){
            if(a.n!="Stone" || a.isle<0)continue;
            Assert(contacts.Remove(a.P),"unmatched stone at "+a.P);
            if(!fields[a.isle])fields[a.isle]=root.Find("Field"+a.isle).GetComponent<MeshCollider>();
            var field=fields[a.isle];
            var start=a.P;
            start.y=field.bounds.max.y+2;
            Assert(field.Raycast(new Ray(start,Vector3.down),out var hit,field.bounds.size.y+4) &&
                   Mathf.Abs(hit.point.y-a.y-.063f*a.h)<.012f,"unseated stone at "+a.P);
        }
        Assert(contacts.Count==0,"stray stone collider");
    }

    internal static void Check(Meadow world,SpiritMotor motor){
        CheckStones(world);
        IslandFolk.CheckResidents(world,motor);
        FarTrailChecks.Check(world,motor);
        var route=new WalkRoute();
        var sites=new Vector3[9];
        for(int i=0;i<=HiddenCove.Index;i++){
            var home=i==HiddenCove.Index?HiddenCove.Spawn:world.chart.Home(i);
            for(int j=0;j<sites.Length;j++)sites[j]=ShoreKin.Locate(world,i,j,sites);
            var trial=new BreezeTrial(i,false,sites);
            trial.FitToGround(world);
            int heart=ShoreVisit.Heart(i),site=BreezeTrial.Site(i);
            foreach(bool firstGame in new[]{false,true}){
                var p=motor.Reset(home);
                float up=0;
                bool grounded=true;
                const float dt=.033f;
                void Go(Vector3 q,float radius,string label,bool water=false){
                    route.Hide();
                    for(int k=0;k<1400;k++){
                        var gap=p-q;
                        if(water)gap.y=0;
                        if(gap.sqrMagnitude<=radius*radius)return;
                        route.Guide(world,i,p,q);
                        if(route.Searching)continue;
                        Assert(route.Ready,"cannot find a route to "+i+"/"+label+" from "+p);
                        Vector3 step=Vector3.ProjectOnPlane(route.Aim-p,Vector3.up).normalized;
                        p=motor.Glide(step*6,dt,false,false,ref grounded,ref up);
                    }
                    Assert(false,"stuck on "+i+"/"+label+" at "+p+" heading for "+route.Aim);
                }
                FarTrailChecks.Circuit(world,i,firstGame,(at,label)=>Go(at,2.52f,label));
                p=motor.Reset(home);grounded=true;up=0;
                for(int k=0;k<2;k++){
                    int id=(k==0)==firstGame?site:heart;
                    Go(sites[id],2.4f,id.ToString());
                    if(id==site && trial.ForestRun){
                        for(int j=0;j<trial.Gates.Length;j++)
                            Go(trial.Gates[j]-Vector3.up,2.7f,"gate "+j);
                    }
                }
                var pool=i==HiddenCove.Index?world.pools.secret:null;
                foreach(var lake in world.pools.all){
                    if(lake.isle!=i || lake.shallow)continue;
                    if(pool==null || (lake.At(0,0)-p).sqrMagnitude<(pool.At(0,0)-p).sqrMagnitude)pool=lake;
                }
                Go(pool.At(0,0),1.36f,"spring",true);
                for(int k=0;k<54;k++)p=motor.Glide(Vector3.zero,dt,false,true,ref grounded,ref up);
                Assert(DeepSea.CanDive(pool,p),"submerge "+i);
                for(int k=0;k<90;k++){
                    p=motor.Glide(Vector3.zero,dt,true,false,ref grounded,ref up);
                    float limit=world.pools.FlightFloor(p)+LowFlight.Height;
                    Assert(p.y<=limit+.05f,"escaped the ceiling over water "+i);
                }
                // There is a real, solid bridge over the first island's spring.
                Assert(p.y>=pool.level-.14f,"failed to surface "+i+" at "+p);
            }
        }
        foreach(float dt in new[]{1/144f,1/60f,1/24f,.06f}){
            // Approach the threshold from the spring. Reaching the bottom
            // of the pool alone does not clear the game's swimming flag.
            var door=world.stories.spots[0];
            for(int lane=-2;lane<=2;lane++){
                var q=door+Vector3.right*(lane*.5f)+Vector3.back*9;
                q.y=world.pools.At(q).level-.24f;
                q=motor.Reset(q,false);
                bool floor=false,wet=false,walked=false;
                float rise=0;
                for(int i=0;i*dt<2.4f;i++){
                    q=motor.Glide(Vector3.forward*6,dt,false,false,ref floor,ref rise);
                    var water=world.pools.At(q);
                    bool dipped=water!=null && q.y<water.level+.13f;
                    wet|=dipped;
                    if(q.z>door.z-3.27f && q.z<door.z-2.41f && !dipped)walked=true;
                    if(q.z>door.z-1.32f)break;
                }
                Assert(wet && walked && q.z>door.z-1.32f,"sill from water "+lane+" at "+dt+" near "+q+" wet "+wet);
            }
            var p=motor.Reset(world.chart.Home(0));
            float baseY=p.y,up=0,limit=world.pools.FlightFloor(p)+LowFlight.Height;
            bool grounded=true;
            void Hover(float seconds,bool rise,bool sink){
                for(int j=0;j*dt<seconds;j++){
                    float last=p.y;
                    p=motor.Glide(Vector3.zero,dt,rise,sink,ref grounded,ref up);
                    Assert(p.y<=limit+.008f,"climbed through the flight limit");
                    if(rise)Assert(p.y>=last-.002f,"rebound on ascent");
                    else if(sink)Assert(p.y<=last+.002f,"rebound on descent");
                    else Assert(Mathf.Abs(p.y-last)<.002f,"uncommanded drift");
                }
            }
            Hover(.48f,true,false);
            float half=p.y;
            Hover(2,false,false);
            Assert(!grounded && half-baseY>1 && half<limit-1 && Mathf.Abs(p.y-half)<.01f,"hover on release");
            Hover(4,true,false);
            Assert(Mathf.Abs(p.y-limit)<.01f,"did not reach the limit "+dt+" "+p+" vs "+limit);
            for(int k=0;k<8;k++){Hover(.17f,false,false);Hover(.1f,true,false);}
            Hover(.42f,false,true);
            half=p.y;
            Hover(1,false,false);
            Assert(!grounded && limit-half>1 && Mathf.Abs(p.y-half)<.01f,"hold after descent");
            Hover(3,false,true);
            Assert(grounded && Mathf.Abs(p.y-baseY)<.11f,"landing on the bridge "+dt+" "+p);
            Hover(.7f,false,false);
        }
        Debug.Log("Low flight passed: fourteen routes, four gates, seven dives and surfaces, twenty spring approaches and four rates of ascent, hold, descent and landing.");
    }
}
#endif
