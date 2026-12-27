#if UNITY_EDITOR
using UnityEngine;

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
            Require(village.Directions(a1,false,-1)==toyHint[i] && village.Directions(a2,false,-1)==heartHint[i] &&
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
#endif
