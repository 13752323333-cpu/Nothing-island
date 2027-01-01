#if UNITY_EDITOR
using UnityEngine;
using static VillageMesh;
using static UnityEngine.Mathf;

internal sealed partial class IslandFolk {
    // Walk from the same arrival point as a new visitor. A conversation
    // must remain reachable without granting a quest bit or taking flight.
    internal static void CheckResidents(Meadow world,SpiritMotor motor){
        using var shore=new ShoreKin();
        using var village=new IslandFolk();
        var route=new WalkRoute();
        const float dt=1f/30;
        for(int i=0;i<7;i++){
            void Require(bool valid,string task){
                if(!valid)throw new System.InvalidOperationException("Island resident "+i+" / "+task);
            }
            var story=new RainStory(false,(1<<i)-1);
            shore.Bind(world,i,story);
            village.Bind(world,shore,i);
            var a=village.Actor;
            Require(a!=null,"unplaced");
            Require(i==0 || i==2 || village.stalls[i],"no dry spot for tools");
            if(village.stalls[i]){
                var place=village.stalls[i];
                var solids=place.GetComponentsInChildren<Collider>();
                float high=i==3?.313f:i==5?1.37f:.736f;
                var center=place.position+Vector3.up*high;
                for(int n=0;n<32;n++){
                    var dir=ForestMesh.Rad(n*Mathf.PI/16);
                    var ray=new Ray(center+dir*1.52f,-dir);
                    bool found=false;
                    foreach(var part in solids)if(part.enabled && !part.isTrigger &&
                        part.gameObject.layer==IslandContact.MovingLayer && part.Raycast(ray,out _,1.515f)){
                        found=true;break;
                    }
                    Require(found,"missing work surface "+n);
                }
                if(i==5){
                    for(int n=0;n<3;n++){
                        var contact=LegEnd(place.position,place.rotation,n);
                        var q=place.TransformPoint(contact);
                        float d=float.MaxValue;
                        foreach(var part in solids)d=Mathf.Min(d,(part.ClosestPoint(q)-q).sqrMagnitude);
                        Require(d<.0001f,"unsupported tripod leg "+n);
                    }
                }
            }
            var foot=a.Foot;
            var lane=world.trees.paths.Route(i);
            Require(lane.Wear(foot)<.5f && Mathf.Abs(IslandContact.Surface(foot,1)-foot.y)<.064f,"stance");
            var home=i==HiddenCove.Index?HiddenCove.Spawn:world.chart.Home(i);
            var guest=foot+a.Forward*2.49f;
            guest.y=IslandContact.Surface(guest,1.47f);
            // Guide to the person, not an arbitrary point on one side of
            // them. The nearest usable gap may be next to the pier stairs.
            var target=foot+Vector3.up;
            var p=motor.Reset(home);
            bool grounded=true;float up=0;
            route.Hide();
            for(int tick=0;tick<740 && (p-target).sqrMagnitude>2.34f*2.34f;tick++){
                route.Guide(world,i,p,target);
                if(route.Searching)continue;
                Require(route.Ready,"approach from "+p+" to "+target);
                var direction=Vector3.ProjectOnPlane(route.Aim-p,Vector3.up).normalized;
                p=motor.Glide(direction*4.4f,dt,false,false,ref grounded,ref up);
                village.Tick(p,5+tick*dt,dt,true);
            }
            village.Tick(p,31,dt,true);
            Require(village.CanSpeak,"talk from "+p+" toward "+foot);
            int record=story.Snapshot;
            Require(village.Choose(Choice.Next,story),"greeting");
            string first=village.Line;
            var head=a.root.Find("衣襟与佩饰/面容与发髻");
            var paint=new MaterialPropertyBlock();
            head.GetComponent<MeshRenderer>().GetPropertyBlock(paint);
            Require(a.facePaint && paint.GetTexture("_Portrait")==a.facePaint &&
                a.facePaint.width==512 && a.facePaint.height==512,"portrait texture");
            var lids=head.Find("眼睑").GetComponent<SkinnedMeshRenderer>();
            Require(lids && lids.sharedMesh.GetBlendShapeIndex("闭眼")==0,"eyelid shape");
            bool open=false,closed=false;
            for(int n=0;n<138;n++){
                a.Pose(31+n*dt,dt,p,true,0,false);
                float blink=lids.GetBlendShapeWeight(0);
                open|=blink<1;
                closed|=blink>97;
            }
            Require(open && closed && lids.transform.localScale==Vector3.one,"incomplete blink");
            var lips=head.Find("唇").GetComponent<SkinnedMeshRenderer>();
            Require(lips && lips.sharedMesh.blendShapeCount==3,"unbound expression");
            for(int sample=0;sample<5;sample++)a.Speak("我",.086f,false,dt);
            Require(lips.GetBlendShapeWeight(1)>66,"rounded reply");
            for(int sample=0;sample<6;sample++)a.Speak("。",.05f,false,dt);
            Require(lips.GetBlendShapeWeight(1)<1 && lips.GetBlendShapeWeight(0)<1,"punctuation");
            foreach(var choice in new[]{Choice.Next,Choice.Next,Choice.Guide}){
                Require(village.Choose(choice,story),"option "+choice);
                Require(!string.IsNullOrEmpty(village.Line) && village.Line!=first,"empty reply");
                foreach(float aspect in new[]{1.3333f,1.778f,2.33f}){
                    Vector3 eye=default,look=default;
                    village.Frame(aspect,ref eye,ref look,out float lens);
                    Require(lens<=70 && (eye-a.Face).sqrMagnitude>1.08f &&
                        !Physics.Linecast(eye,a.Face,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore),"blocked shot");
                }
            }
            Require(story.Snapshot==record && story.MainSteps(i)==0,"dialogue changed the story");
            village.Tick(home+Vector3.up*10,32,dt,true);
            Require(!village.Speaking && !village.CanSpeak,"interrupted conversation");
            var after=new RainStory(false,127);
            village.Tick(p,33,dt,true);
            Require(village.Choose(Choice.Next,after) && village.Line!=first,"unchanged after rain");
            Require(village.Choose(Choice.Leave,after) && !village.Speaking,"end");
            Physics.SyncTransforms();
            // Help the two main witnesses in either order, then return after
            // each ending. The invitation must reflect the actual next step.
            int personal=1<<ShoreVisit.Heart(i),game=1<<BreezeTrial.Site(i);
            var a1=new RainStory(false,record,personal);
            var a2=new RainStory(false,record,game);
            var both=new RainStory(false,record,personal|game);
            Require(village.Greeting(a1)!=first && village.Greeting(a2)!=first &&
                village.Greeting(a1)!=village.Greeting(a2) && village.Greeting(both)!=first,"middle of shore");
            Require(village.Directions(a1,false,-1).Contains(RainRoute.Title(i,false)) &&
                village.Directions(a2,false,-1).Contains(RainRoute.Title(i,false)),"missing bells");
            for(int n=0;n<3;n++){a1.Light(i,n);a2.Light(i,n);}
            Require((a1.CanDive(i) && village.Directions(a1,false,-1).Contains(TideMoment.Titles[i])) &&
                village.Directions(a2,false,-1).Contains(RainGuard.Name(i)) &&
                village.Directions(both,false,-1).Contains(TideMoment.Titles[i]),"next shore task");
            var end=new RainStory(false,255);
            Require(village.Directions(after,false,-1).Contains("旧门") && village.Directions(after,true,-1).Contains("雨钟")
                && village.Directions(end,true,-1).Contains("旧门"),"return to the door");
            end.FinishHome();
            Require(village.Directions(end,true,-1).Contains("云海"),"flight after epilogue");
            // Aim directly at the chest from eight directions. Every sweep
            // must stop at the resident even if the surrounding space is empty.
            var chest=a.Foot+Vector3.up*1.23f;
            var body=a.root.GetComponent<CapsuleCollider>();
            for(int j=0;j<8;j++){
                var dir=ForestMesh.Rad(j*Mathf.PI/4);
                Require(body.Raycast(new Ray(chest+dir*1.4f,-dir),out var hit,1.2f) &&
                        hit.distance<1.09f,"solid body "+j);
            }
            p=motor.Reset(guest);
            village.Tick(p,34,dt,true);
            Require(village.CanSpeak && shore.Nearest(story,p,4.25f)<0,"front of stall");
            for(int k=0;k<14;k++){
                var ahead=Vector3.ProjectOnPlane(foot-p,Vector3.up).normalized;
                p=motor.Glide(ahead*6,.041f,false,false,ref grounded,ref up);
                Require(Horizontal(p,foot)>.54f*.54f,"crossed a resident");
            }
            // While one traveller stands still beside the craft, trigger a
            // gesture with the other. Pose changes cannot take their space.
            var close=foot+a.Forward*2.26f;
            close.y=foot.y+.019f;
            var layer=1<<IslandContact.MovingLayer;
            for(int k=0;k<3;k++){
                Physics.SyncTransforms();
                var side=k==0?0:k==1?.51f:-.51f;
                var from=close+a.root.right*side;
                var delta=(foot-from).normalized;
                Require(Physics.CapsuleCast(from+Vector3.up*.51f,from+Vector3.up*1.43f,.51f,delta,
                    out var hit,2.23f,layer,QueryTriggerInteraction.Ignore),"no hand clearance");
                var stationary=from+delta*(hit.distance-.036f);
                for(int tick=0;tick<36;tick++){
                    a.Meet(42+k*2+tick*dt,dt,close+Vector3.up*1.68f,tick>10,1,tick>19,tick*dt,
                           k==1?close:stationary,k==1?(Vector3?)stationary:null);
                    Physics.SyncTransforms();
                    Require(!Physics.CheckCapsule(stationary+Vector3.up*.51f,stationary+Vector3.up*1.43f,
                            .506f,layer,QueryTriggerInteraction.Ignore),"crowded visitor "+k);
                }
            }
            // Re-frame a centred approach on the short camera boom. Both the
            // nearest witness and the player's turn take priority as before.
            var frame=new WitnessLens();
            Vector3 focus=guest+Vector3.up*1.54f;
            Vector3 subject=foot+Vector3.up*(1.73f*a.scale);
            Vector3 back=Vector3.ProjectOnPlane(guest-foot,Vector3.up).normalized;
            Vector3 camera=back,lead=Vector3.zero;
            for(int tick=0;tick<45;tick++)
                lead=frame.Sample(focus,back,subject,FlightRules.Close,dt,90+i,0,false,out camera,out _);
            var pivot=focus+camera*IslandContact.CameraReach(focus,camera,FlightRules.Close);
            Require(Vector3.Angle(focus-pivot,subject-pivot)>12 && lead.sqrMagnitude>.2f &&
                !Physics.Linecast(pivot,a.Face,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore),
                "blocked behind traveller "+Vector3.Angle(focus-pivot,subject-pivot)+" / "+pivot+" -> "+a.Face);
            for(int tick=0;tick<12;tick++)
                frame.Sample(focus,back,subject,FlightRules.Close,dt,90+i,0,true,out camera,out _);
            Require(Vector3.Angle(camera,back)<.3f,"manual camera");
            // Interrupt the walk at its midpoint, then verify the actor
            // can finish the errand and return to the original work area.
            var path=village.errands[i];
            Require(Horizontal(path.stop,path.door)>.9f,"no dry walking room");
            path.pause=.06f;
            bool interrupted=false,turned=false,returned=false;
            float dtWalk=i%2==0?.05f:dt;
            var observer=path.door+Vector3.forward*15;
            for(int tick=0;tick*dtWalk<24;tick++){
                var old=a.Foot;
                float phase=53+tick*dtWalk;
                village.Tick(observer,phase,dtWalk,true);
                Require((a.Foot-old).magnitude<=1.31f*dtWalk,"step jump");
                var floor=IslandContact.Surface(a.Foot,.63f);
                Require(Mathf.Abs(a.Foot.y-floor)<.07f,"lost ground");
                if(!interrupted && Horizontal(a.Foot,path.door)>.514f){
                    var stop=a.Foot;
                    var caller=stop+a.Forward*2.27f;
                    village.Tick(caller,phase,dtWalk,true);
                    Require(village.Choose(Choice.Next,story),"cannot speak while walking");
                    for(int n=0;n<18;n++)village.Tick(caller,phase+n*dtWalk,dtWalk,true);
                    Require(village.Speaking && Horizontal(stop,a.Foot)<.00001f,"walked through greeting");
                    village.Close();
                    interrupted=true;
                }
                if(path.back)turned=true;
                else if(turned){
                    returned=Horizontal(a.Foot,path.door)<.003f;
                    break;
                }
            }
            Require(interrupted && returned,"did not return");
            village.Bind(world,shore,-1);
            Require(!a.root.gameObject.activeInHierarchy && !village.Speaking,"depart");
        }
        Debug.Log("Island residents passed. Seven portraits and blinks, seven approaches, 63 dialogue frames, 56 body rays, 756 gestures, seven dual views, seven interrupted walks and seven revisits.");
    }
}

// Exercise the runtime joints without moving a live villager or editing saves.
internal sealed partial class Islander {
    public static void CheckMovement(){
        if(!Application.isBatchMode)throw new System.InvalidOperationException("Use batch mode.");
        var mat=new Material(Resources.Load<Shader>("Islanders"));
        int frames=0;
        try{
            for(int i=0;i<7;i++){
                using var a=new Islander(i,mat);
                foreach(int hz in new[]{24,60,120}){
                    frames+=a.SampleMovement(hz);
                    frames+=a.CheckRest(hz,mat);
                }
            }
        }finally{Object.DestroyImmediate(mat);}
        Debug.Log("Villager motion passed: "+frames+" poses, seven rigs, 24/60/120 Hz.");
    }

    int CheckRest(int hz,Material fabric){
        var house=new HearthMap.House("sleep",new GameObject().transform,4,null);
        var joints=new[]{upper,other,elbow,palm,Wrist(-1),Wrist(1),leftFoot.thigh,leftFoot.shin,
            rightFoot.thigh,rightFoot.shin,head,spine};
        var previous=new Quaternion[joints.Length];
        float speed=0,peakWrist=0,elbowMin=180,elbowMax=0,knee=0,slip=0;
        var origin=Y*12;
        house.origin.position=origin;
        var at=origin+V(-1.02f,0,.44f);
        house.center=origin;
        Equip(false);
        MoveHome(at,X);
        int frames=8*hz;
        string point=null;
        var anchors=new Vector3[2];
        try{
            for(int i=0;i<frames;i++){
                float t=(float)i/hz;
                float u=Clamp01(Min(t-1,6-t)/1.57f);
                if(u>0){
                    Sleep(house,u,t,fabric);
                }else{
                    if(tucked){Wake();MoveHome(at,X);}
                    Pose(t,1f/hz,at+X*4,false,0,false);
                }
                for(int j=0;j<joints.Length;j++){
                    var q=joints[j].localRotation;
                    float rate=Quaternion.Angle(q,previous[j])*hz;
                    if(!float.IsFinite(q.w))throw new System.InvalidOperationException(joints[j].name);
                    if(i>0 && rate>speed){speed=rate;point=joints[j].name+"@"+t.ToString("F3");}
                    previous[j]=q;
                }
                for(int s=-1;s<2;s+=2){
                    var leg=s==1?rightFoot:leftFoot;
                    var arm=s==1?upper:other;
                    var sleeve=s==1?elbow:palm;
                    var wrist=Wrist(s);
                    var angle=Vector3.Angle(sleeve.position-arm.position,wrist.position-sleeve.position);
                    elbowMin=Min(elbowMin,angle);elbowMax=Max(elbowMax,angle);
                    peakWrist=Max(peakWrist,Quaternion.Angle(Quaternion.identity,wrist.localRotation));
                    knee=Max(knee,Vector3.Angle(leg.shin.position-leg.thigh.position,leg.shoe.position-leg.shin.position));
                    int k=s<0?0:1;
                    if(t<=1 || u<=0 || u>.28f)continue;
                    if(anchors[k]==Vector3.zero)anchors[k]=at+Quaternion.LookRotation(X)*leg.ankle*scale;
                    var planted=leg.shoe.position;
                    float dangle=Max(0,.76f-.902f*scale)*SmoothStep(0,1,InverseLerp(.012f,.407f,u));
                    // The flower keeper's shoes lift straight up when the
                    // mattress rises above the reach of the shorter legs.
                    slip=Max(slip,Vector3.Distance(anchors[k]+Y*dangle,planted));
                }
            }
            string m=$"SLEEP {id} {hz} Hz {speed:F0} {point} wrist {peakWrist:F1} elbows {elbowMin:F1}..{elbowMax:F1} knees {knee:F1} shoe {slip:F3}";
            if(speed>=635 || peakWrist>=32 || elbowMax>138 || elbowMin<2 || knee>134 || slip>.009f)
                throw new System.InvalidOperationException(m);
            Debug.Log(m);
            return frames;
        }finally{UnityEngine.Object.DestroyImmediate(house.origin.gameObject);}
    }


    int SampleMovement(int hz){
        void Check(bool valid,string task){
            if(!valid)throw new System.InvalidOperationException("Villager "+id+" / "+hz+" Hz / "+task);
        }
        var origin=Y*85;
        Equip(true);
        MoveHome(origin,Z);
        float dt=1f/hz;
        Vector3 guest=origin+Y*1.64f+Z*2.8f;
        float height=0,low=float.MaxValue,high=float.MinValue;
        for(int frame=0;frame<9*hz;frame++){
            float age=frame*dt;
            bool close=age>=3;
            var aim=close?guest+X*(age<5?-1.35f:1.35f):guest+Z*8;
            var last=head.localRotation;
            Pose(age,dt,aim,close,close && age<6?1:0,age>=5 && age<7,age-2);
            Check(Quaternion.Angle(last,head.localRotation)<dt*810+.05f,"neck snap");
            if(Paired && tool.gameObject.activeSelf){
                var second=palm.TransformPoint(Grip(-1)-Bend(-1));
                Check(Vector3.Distance(second,tool.TransformPoint(Grip(-1)-ToolOrigin))<.0002f,"second grip");
            }
            if(id==0 || id==6 || id==2)
                Check(Vector3.Angle(tool.up,Y)<(id==0?9.1f:id==6?18.1f:5),"hanging tool");
            height=Hand.y-Foot.y;
            low=Mathf.Min(low,height);high=Mathf.Max(high,height);
        }
        Check(high-low>.018f,"unresponsive craft");
        Equip(false);
        bool forward=false,back=false;
        for(int frame=0;frame<5*hz;frame++){
            float age=frame*dt;
            float metres=Mathf.Min(age,3)*.94f;
            var at=origin+Z*metres;
            StepTo(at,origin+Z*2.82f,Z,age<3?.94f:0,dt);
            Pose(age,dt,guest+Z*8,false,0,false);
            if(age<1 || age>=3)continue;
            forward|=roll>.28f;
            back|=roll<-.28f;
            Check(leftFoot.Lift<.0001f || rightFoot.Lift<.0001f,"no supporting foot");
        }
        Check(forward && back && Mathf.Abs(roll)<.01f && walk<.01f,"walk and stop");
        Check(!trackingGrip && !Equipped,"stored tool");
        Equip(true);
        for(int frame=0;frame<hz;frame++){
            var left=palm.localRotation;
            var right=elbow.localRotation;
            Pose(5+frame*dt,dt,guest,true,0,true);
            if(!Paired)continue;
            Check(Quaternion.Angle(left,palm.localRotation)<dt*480+.1f &&
                  Quaternion.Angle(right,elbow.localRotation)<dt*480+.1f,"pickup snap");
            if(tool.gameObject.activeSelf){
                var grip=palm.TransformPoint(Grip(-1)-Bend(-1));
                Check(Vector3.Distance(grip,tool.TransformPoint(Grip(-1)-ToolOrigin))<.0002f,"early pickup");
            }else Check(frame<hz/2,"late pickup");
        }
        Check(tool.gameObject.activeSelf,"missing craft");
        return 15*hz;
    }
}
#endif
