using UnityEngine;
using static UnityEngine.Mathf;

// Ordinary people live at the edge of the seven settlements. Sites are
// sampled against the finished ground, including stairs and carved pools.
internal sealed partial class IslandFolk : System.IDisposable {
    readonly Material mat=new Material(Resources.Load<Shader>("Islanders"));
    readonly Islander[] people=new Islander[7];
    readonly Vector3[] facing=new Vector3[7];
    static readonly int HandLamp=Shader.PropertyToID("_HandLamp");
    static readonly int Steps=Shader.PropertyToID("_VillageSoles");
    static readonly int Direction=Shader.PropertyToID("_VillageAxis");
    internal int Index {get;private set;}=-1;
    internal Islander Actor=>Index<0?null:people[Index];
    internal bool CanSpeak {get;private set;}
    internal float Distance {get;private set;}=float.MaxValue;
    internal string Prompt=>CanSpeak?"E   和"+Names[Index]+"说话":null;

    static float Horizontal(Vector3 a,Vector3 b){
        var d=a-b;return d.x*d.x+d.z*d.z;
    }
    static Vector3 Toward(Vector3 a,Vector3 b)=>Vector3.ProjectOnPlane(b-a,Vector3.up).normalized;

    // The bindery needs a dry margin beyond the water mesh. Water wheel
    // reeds and the lamps on the raised bank stand well outside the pool.
    static bool WetPaper(Meadow world,Vector3 p){
        foreach(var pool in world.pools.all){
            if(pool.isle!=1)continue;
            float clearance=pool.stream?1.38f:3.82f;
            if((pool.Radius(p.x,p.z)-1)*Min(pool.rx,pool.rz)<clearance)return true;
        }
        return false;
    }

    static bool ChooseSite(Meadow world,ShoreKin kin,int index,out Vector3 at,out Vector3 forward,out Vector3 table){
        var cove=index==HiddenCove.Index;
        var start=cove?HiddenCove.Spawn:world.chart.Home(index);
        var house=cove?null:world.stories.shelters.Anchor(index);
        var porch=cove?HiddenCove.Center+Vector3.back*15:
            house.TransformPoint(0,0,index==5?-6.26f:-4.28f);
        var lane=world.trees.paths.Route(index);
        Vector3 up=Vector3.up;
        var ideal=Vector3.Lerp(porch,start,index==1?.38f:index==3?.31f:index==5?.46f:.18f);
        // Approach the bindery on the dry side of the tall pond reeds.
        if(index==1)ideal+=Vector3.Cross(up,Toward(start,porch))*7.15f;
        if(index==5)ideal+=Vector3.Cross(up,Toward(start,porch))*3.23f;
        float best=float.PositiveInfinity;
        at=porch;forward=Vector3.forward;table=default;
        // Do not put a person on a step, a keepsake, the landing spot,
        // the centre of a worn trail or inside the wing clearance of a shrine.
        for(int k=0;k<361;k++){
            float radius=.62f*Sqrt(k);
            if(radius*.427f>=best)break;
            var p=ideal+ForestMesh.Rad(k*2.399963f+index*.84f)*radius;
            if(!Physics.Raycast(p+up*7,Vector3.down,out var hit,15,1<<IslandContact.Layer,
                    QueryTriggerInteraction.Ignore))continue;
            if(hit.normal.y<.947f || hit.collider.name!=(cove?HiddenCove.Name:"Field"+index))continue;
            p=hit.point;
            float dist=Horizontal(p,start);
            if(dist<3.63f*3.63f || Abs(p.y-porch.y)>4.8f)continue;
            if(index==1 && WetPaper(world,p))continue;
            var lake=world.pools.At(p);
            if(lake!=null && lake.level>p.y-.17f)continue;
            bool open=true;
            for(int i=0;i<kin.Sites.Length;i++){
                if(Horizontal(p,kin.Sites[i])<21){open=false;break;}
            }
            if(!open || lane.Wear(p)>.47f)continue;
            if(Physics.CheckCapsule(p+up*1.05f,p+up*1.87f,.886f,IslandContact.Obstacles,QueryTriggerInteraction.Ignore))continue;
            var sight=Toward(p,start);
            var toPath=lane.PathSide(p);
            float rise=0;
            for(int i=0;i<6;i++){
                var foot=p+ForestMesh.Rad(i*PI/3)*.292f;
                rise=Max(rise,Abs(IslandContact.Surface(foot,.48f)-p.y));
            }
            if(rise>.089f)continue;
            bool hidden=Physics.Linecast(start+up*1.52f,p+up*1.84f,IslandContact.Obstacles,QueryTriggerInteraction.Ignore);
            float score=radius*.427f+Sqrt(dist)*.169f+Min(10,toPath.magnitude)*.21f+rise*16+
                        (hidden?6:0)+(1-hit.normal.y)*13;
            if(score>=best)continue;
            // Leave both a standing position and a clear medium shot in
            // front of the worker. Preserve an open route back to the path.
            var front=Vector3.Slerp(sight,toPath.normalized,.21f).normalized;
            float ferryMargin=-1;
            for(int j=0;j<7;j++){
                float cost=score+j*.43f;
                if(cost>=best)break;
                var look=Quaternion.Euler(0,((j+1)/2)*(j%2==1?31:-31),0)*front;
                var q=p+look*2.43f;
                if(!Physics.Raycast(q+up*1.46f,Vector3.down,out var perch,2.31f,1<<IslandContact.Layer,
                    QueryTriggerInteraction.Ignore) || perch.collider!=hit.collider || perch.normal.y<.89f)continue;
                if(Physics.CheckCapsule(perch.point+up*.79f,perch.point+up*2.43f,.653f,
                    IslandContact.Obstacles,QueryTriggerInteraction.Ignore))continue;
                float dy=perch.point.y-p.y;
                if(Abs(dy)>.68f || world.pools.At(q)!=null)continue;
                bool occupied=false;
                foreach(var witness in kin.Sites)if(Horizontal(q,witness)<4.72f*4.72f){
                    occupied=true;break;
                }
                if(occupied || index==1 && WetPaper(world,q))continue;
                if(IslandContact.Reach(p+up*1.26f,look,3.3f,.57f)<3.29f)continue;
                if(Physics.Linecast(p+up*1.69f,q+up*(dy+1.68f),IslandContact.Obstacles,QueryTriggerInteraction.Ignore))continue;
                // Score the last stretch from the landing. Deep water, the
                // wheel and pier supports must not maroon the caller.
                if(index==1 || index==5){
                    var walk=perch.point-start;
                    var mid=start+Vector3.up*1.51f;
                    if(Physics.SphereCast(mid,.503f,walk.normalized,out _,walk.magnitude,
                            IslandContact.Obstacles,QueryTriggerInteraction.Ignore))cost+=3.08f;
                    cost+=Max(0,walk.magnitude-Sqrt(dist))*.65f;
                    if(cost>=best)continue;
                }
                if(!WorkSite(world,kin,index,p,look,out var place))continue;
                // The ferryman's paddle needs room to turn between the
                // pavilion and the steps. Score that clearance once per
                // candidate, keeping a usable landing even in a tight cove.
                if(index==2){
                    if(ferryMargin<0){
                        var bank=FindWalk(world,kin,index,p,look,place);
                        ferryMargin=Horizontal(bank.stop,p)>.94f?0:3.57f;
                    }
                    cost+=ferryMargin;
                    if(cost>=best)continue;
                }
                best=cost;at=p;forward=look;table=place;
            }
        }
        return !float.IsInfinity(best);
    }

    internal void Bind(Meadow world,ShoreKin kin,int index){
        if(index==Index)return;
        LeaveAddress();
        if(Actor!=null)Actor.root.gameObject.SetActive(false);
        if(Index>=0 && stalls[Index])stalls[Index].gameObject.SetActive(false);
        CanSpeak=false;Close();Distance=float.MaxValue;waiting=true;saluteAt=-90;
        Shader.SetGlobalVector(Shop,Vector4.zero);
        Shader.SetGlobalVector(Steps,Vector4.zero);
        mat.SetVector(HandLamp,Vector4.zero);
        Index=index;
        if(index<0)return;
        if(errands[index]==null){
            if(!ChooseSite(world,kin,index,out var at,out var direction,out var workplace))return;
            facing[index]=direction;
            errands[index]=FindWalk(world,kin,index,at,direction,workplace);
            var human=people[index]??=new Islander(index,mat);
            human.Stand(at,direction);
            Physics.SyncTransforms();
            stalls[index]=Station(workplace);
        }
        if(stalls[index]){
            var tr=stalls[index];
            tr.gameObject.SetActive(true);
            var shop=tr.position;
            Shader.SetGlobalVector(Shop,new Vector4(shop.x,shop.y,shop.z,index==1 || index==6?1.061f:4.17f));
        }
        Actor.root.gameObject.SetActive(true);
        var foot=Actor.Foot;
        Actor.SoleShadows();
        Shader.SetGlobalVector(Steps,new Vector4(foot.x,foot.y,foot.z,1));
        Physics.SyncTransforms();
    }
    Vector3? listener;
    float saluteAt=-90;
    bool waiting;
    internal void Tick(Vector3 visitor,float time,float dt,bool available,Vector3? friend=null){
        if(Actor==null)return;
        if(scheduled && (Sleeping || OffIsland || InWind)){
            CanSpeak=false;Distance=OffIsland?float.MaxValue:Vector3.Distance(visitor,Actor.Face);
            return;
        }
        var at=Actor.Foot;
        Distance=Vector3.Distance(at,visitor);
        if(Distance>15)waiting=true;
        if(Distance>49 && !Speaking && !celebrating){CanSpeak=false;return;}
        var direction=visitor-at;
        var look=visitor+Vector3.up*1.6f;
        bool inSight=Distance<11.52f && Abs(direction.y)<3.1f &&
            !Physics.Linecast(look,Actor.Face,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore);
        bool clear=inSight && Distance<6.5f && Abs(direction.y)<1.8f;
        if(celebrating && !Speaking && time-saluteAt>4.25f){saluteAt=time;waiting=false;}
        else if(waiting && available && inSight && !Speaking && time-saluteAt>19){
            waiting=false;
            if(Distance>3.9f)saluteAt=time;
        }
        CanSpeak=available && clear && Distance<3.52f;
        if(Speaking && (!clear || !available || Distance>4.2f))Close();
        if(Speaking)Age+=dt;
        if(!scheduled && !AtResidence || atBench)
            Routine(visitor,inSight && (clear || time-saluteAt<3.5f),available,dt,friend);
        else{
            var foot=Actor.Foot;
            Shader.SetGlobalVector(Steps,new Vector4(foot.x,foot.y,foot.z,1));
        }
        Actor.SoleShadows();
        var f=Actor.Forward;
        Shader.SetGlobalVector(Direction,new Vector4(f.x,f.z,Actor.scale,0));
        bool showing=Showing==Page.Craft;
        if(scheduled)Actor.Equip(showing || atBench);
        bool chatting=!Speaking && Chatting;
        if(chatting)look=Guest.Face;
        bool answering=chatting && Speaker==Index;
        float speech=Actor.Speak(Speaking?Line:answering?Said:null,answering?PhraseAge:Age,showing,dt);
        // In the close view the visitor becomes the eye of the camera.
        // Following their hovering feet here would tip the chin into the sky.
        float gaze=SmoothStep(0,1,InverseLerp(0,.29f,Age));
        if(Speaking && listener.HasValue)look=Vector3.Lerp(look,listener.Value,gaze);
        Actor.Meet(time,dt,look,Speaking || chatting,speech,showing,(celebrating || inSight) && !chatting?time-saluteAt:10,visitor,friend);
        if(Distance<8.2f || friend.HasValue && Horizontal(friend.Value,at)<24)
            Physics.SyncTransforms();
        if(Index==0 && Actor.Equipped){
            var flame=Actor.WickPosition;
            mat.SetVector(HandLamp,new Vector4(flame.x,flame.y,flame.z,.96f+.04f*Sin(6.7f*time)));
        }
    }
    internal void Frame(float aspect,ref Vector3 eye,ref Vector3 focus,out float fov){
        var person=Actor;
        // Keep props below the chin and leave room for the florist's buns
        // and the boatman's hat in the close portrait.
        bool lamp=Index==0 && Showing!=Page.Memory;
        bool close=Showing==Page.Memory;
        float lift=close?(Index==3?.215f:Index==2?.151f:.115f):lamp?-.143f:Index==3?.029f:-.027f;
        focus=person.Foot+Vector3.up*(person.scale*(1.594f+lift))+person.root.right*.073f;
        var baseDir=person.Forward;
        float want=person.scale*(close?(Index==3?2.237f:2.013f):2.794f);
        float best=-1;
        eye=focus+baseDir*want;
        for(int j=0;j<9;j++){
            float angle=(j==0?-14:j==1?0:j==2?14:(j%2==1?-1:1)*((j+1)/2*13));
            var aim=(Quaternion.Euler(0,angle,0)*baseDir+Vector3.up*.148f).normalized;
            float reach=want;
            if(Physics.SphereCast(focus,.189f,aim,out var hit,want,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore))
                reach=Max(.15f,hit.distance-.033f);
            var q=focus+aim*reach;
            if(Physics.Linecast(q,person.Face,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore))continue;
            float merit=reach-.042f*j;
            if(merit>best){best=merit;eye=q;}
            if(reach>=want)break;
        }
        listener=eye;
        float height=(close?(Index==3?1.922f:1.67f):lamp?2.798f:Index==3?2.58f:2.48f)*person.scale*Max(1,1.05f/aspect);
        fov=Clamp(2*Atan(.5f*height/Max(.42f,Vector3.Distance(eye,focus)))*Rad2Deg,33,71);
    }

    public void Dispose(){
        Shader.SetGlobalVector(Steps,Vector4.zero);
        Shader.SetGlobalVector(Shop,Vector4.zero);
        foreach(var tr in stalls){
            if(!tr)continue;
            IslandResources.Free(tr.GetComponent<MeshFilter>().sharedMesh);
            IslandResources.Free(tr.gameObject);
        }
        foreach(var actor in people)actor?.Dispose();
        IslandResources.Free(mat);
    }
}

internal sealed partial class Islander {
    Vector3 basePoint;
    internal void Stand(Vector3 at,Vector3 facing){
        Wake();
        basePoint=at;
        if(joints==null)Contacts();
        FaceTo(facing,2);
        Arrive();
    }
    internal void FaceTo(Vector3 facing,float dt){
        var turn=Quaternion.RotateTowards(root.rotation,Quaternion.LookRotation(facing),dt*(elder?111:128));
        var step=turn*VillageMesh.V(Stance,0,.038f)*scale;
        float left=IslandContact.Surface(basePoint-step,.48f),right=IslandContact.Surface(basePoint+step,.48f);
        float height=.5f*(left+right);
        if(Abs(height-basePoint.y)>.16f)height=basePoint.y;
        root.SetPositionAndRotation(basePoint+Vector3.up*(height-basePoint.y+.002f),turn);
    }
}
