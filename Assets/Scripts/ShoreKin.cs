using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using Object=UnityEngine.Object;

// A single nine-mesh set follows the occupied shore. The mesh's first UV
// tags soft parts, luminous cores and the knots of ink for the vertex shader.
internal sealed partial class ShoreKin : System.IDisposable {
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    static readonly Color Milk=C(0xffedcf),Mahogany=C(0x683a32),Night=C(0x21132d),
        Honey=C(0xffbc54),Stem=C(0x47896c),Jade=C(0x9dcc72),Flame=C(0xfff1a0);
    const float Tau=PI*2;
    readonly Transform[] models=new Transform[9];
    readonly Renderer[] skins=new Renderer[9];
    readonly float[] bloom=new float[9];
    readonly Vector4[] footing=new Vector4[9];
    readonly Transform petal;
    float trill,catchTime;
    internal Vector3 Falling=>petal.position;
    internal void Inspect(bool close,int site=-1){
        closeInstrument=close && site==BreezeTrial.Site(Island);
        ink.SetFloat("_Study",close?1:0);
    }
    // In a close-up the moving parts are in the player's hands. Suppress
    // their duplicate on the hillside without changing contact or progress.
    internal void OnStage(int island,bool acting){
        int site=BreezeTrial.Site(island);
        if(site>=0 && skins[site])skins[site].forceRenderingOff=acting;
    }
    readonly Transform[] returned=new Transform[7];
    public Vector3 Heart=>Island<0?Vector3.zero:Sites[ShoreVisit.Heart(Island)];
    readonly Material ink;
    readonly Font script;
    readonly MaterialPropertyBlock props=new MaterialPropertyBlock();
    public int Island {get;private set;}=-1;
    public readonly Vector3[] Sites=new Vector3[9];
    public ShoreKin(){
        ink=new Material(Resources.Load<Shader>("ShoreKin"));
        script=RelicWork.Hand();
        script.RequestCharactersInTexture(RelicWork.SeatLine+RelicWork.BellLine,96,FontStyle.Normal);
        ink.SetTexture("_InkSheet",script.material.mainTexture);
        for(int i=0;i<9;i++){
            var m=new ForestMesh(345+i,ForestMesh.Detail.Close);
            int kind=i/3;
            if(i%3==0)Animal(m,kind);
            else if(i%3==1)RelicWork.Plant(m,kind);
            else if(kind==2)RelicWork.LandingSeat(m,script);
            else RelicWork.FerryPost(m,kind==1,script);
            RelicWork.InkSilk(m,i);
            models[i]=m.Place("逆雨 · "+ShoreVoice.Name(i),ink,Vector3.zero,false);
            skins[i]=models[i].GetComponent<Renderer>();
            skins[i].shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
            var mesh=models[i].GetComponent<MeshFilter>().sharedMesh;
            var b=mesh.bounds;b.Expand(2);mesh.bounds=b;
            models[i].gameObject.SetActive(false);
        }
        var loose=new ForestMesh(4085);
        RelicWork.LoosePetal(loose);
        petal=loose.Place("星瓣花 · 落在掌心",ink,Vector3.zero,false);
        props.Clear();props.SetFloat("_Ease",1);
        petal.GetComponent<Renderer>().SetPropertyBlock(props);
        petal.gameObject.SetActive(false);
    }
    void AnimatePetal(float t,float dt,RainStory story,ShoreVisit visit,Vector3 player,Spirit actor){
        bool picking=Island==3 && visit.Active && visit.Chapter==3;
        if(picking)catchTime=.54f;
        else catchTime=Island==3 && story.Restored(3,7)?Max(0,catchTime-dt):0;
        if(petal.gameObject.activeSelf!=(catchTime>0))petal.gameObject.SetActive(catchTime>0);
        if(catchTime<=0)return;
        var start=Sites[7]+Y*1.64f;
        var hand=actor!=null?actor.Palm(1)+Y*.086f:player+Y*1.29f;
        float f=picking?visit.Progress:1;
        float drift=SmoothStep(0,1,Max(f,Clamp01(visit.PetalAge*1.47f)));
        var arc=Vector3.Lerp(start,hand,drift);
        float reach=Sin(drift*PI)*.817f+(1-f)*drift*(1.64f+.082f*Sin(3.4f*t));
        arc+=Y*reach+Rad(4*t)*(.213f*reach);
        float mix=picking?1:1-Exp(-dt*23);
        petal.position=Vector3.Lerp(petal.position,arc,mix);
        petal.rotation=Quaternion.Euler(16+28*Sin(3.4f*t)*(1-f),t*128,18*Sin(6.1f*t));
        petal.localScale=Vector3.one*(.86f-.35f*f)*SmoothStep(0,1,catchTime*4.3f);
    }
    static void Animal(ForestMesh m,int n){
        if(n==0)new WildRabbit(m).Build();
        else if(n==1)RelicWork.AzureFinch(m);
        else new VelvetDeer(m).Build();
    }

    // Sample the actual baked collision surface after all roots and structures
    // have loaded. Avoid the lake beds and leave room for the player's capsule.
    public static Vector3 Locate(Meadow world,int island,int i,Vector3[] used){
        bool cove=island==HiddenCove.Index;
        var trail=world.trees.paths.Route(island);
        var aim=trail[i];
        // A capsule fitting on the spot is not enough. Prefer a clearing
        // where a turn and a short glide work in several directions.
        // A slightly larger clearing beyond a ridge is a poor first view.
        float driftCost=trail.DriftCost(i);
        bool craft=BreezeTrial.Site(island)==i && island!=3;
        bool built=craft || i%3==2;
        // A broad instrument needs the turning space set aside at the
        // original bend. A flat shelf well outside that bend can leave a
        // straight approach with its plinth directly across the next leg.
        if(craft)driftCost=Max(.22f,driftCost);
        float best=float.NegativeInfinity;
        Vector3 choice=aim;
        for(int n=0;n<380;n++){
            var q=aim+Rad(n*2.39996f)*(.85f*Sqrt(n));
            if(ShoreVisit.Margin(world.chart,q,island)>-4 || world.pools.At(q)!=null)continue;
            bool bad=false;
            for(int j=0;j<i;j++){
                var gap=q-used[j];
                if(gap.x*gap.x+gap.z*gap.z<100){bad=true;break;}
            }
            if(bad)continue;
            q.y=cove?HiddenCove.Floor(q):world.chart.islands[island].Floor(q);
            if(!Physics.Raycast(q+Y*1.55f,-Y,out var hit,4,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore) ||
                hit.normal.y<.78f || Abs(hit.point.y-q.y)>1.11f)continue;
            q=hit.point;
            if(Physics.CheckCapsule(q+Y*.91f,q+Y*2,.74f,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore))continue;
            float score=0;
            for(int k=0;k<8;k++){
                var d=Rad(k*Tau/8);
                score+=IslandContact.Reach(q+Y*1.42f,d,6,.61f);
                score+=.55f*IslandContact.Reach(q+Y*1.58f,(d+Y*.22f).normalized,8,.25f);
            }

            if(built){
                // Keep the centre of the trodden path open. Wide frames
                // also need a patch of real ground under all four corners.
                float wear=trail.Wear(q);
                var path=trail.PathSide(q);
                float span=craft?Max(.91f,Footprint(island).x):i==8?.82f:.95f;
                float edge=path.magnitude;
                // Set back from the wheel ruts, near enough to be found
                // on foot. Keep the approach side clear of sharp drops.
                // A lamp belongs at the turn it lights. Keep the face
                // inside talking distance of the worn line, even when
                // there is flatter ground on the far side of the grove.
                score-=13.7f*Max(0,1.78f-edge)+1.58f*Max(0,edge-3.24f);
                score-=8.4f*Max(0,edge-3.58f);
                var step=q+path.normalized*2.08f;
                float stepY=IslandContact.Surface(step,1.76f);
                if(Abs(stepY-q.y)>1.55f || world.pools.At(step)!=null)continue;
                score-=3.3f*Abs(stepY-q.y);
                float slope=0;
                for(int side=0;side<8;side++){
                    var sample=q+Rad(side*Tau/8)*span;
                    float y=IslandContact.Surface(sample,1.32f);
                    slope=Max(slope,Abs(y-q.y));
                    if(world.pools.At(sample)!=null)slope=3;
                }
                if(slope>.86f)continue;
                score-=5.46f*Abs(wear-.038f)+(craft?36.7f:22.8f)*slope;
            }
            if(!built && (i==6 || i==0 && island!=0)){
                float step=0;
                for(int k=0;k<8;k++){
                    var edge=q+Rad(k*Tau/8)*2.28f;
                    step=Max(step,Abs(IslandContact.Surface(edge,1.87f)-q.y));
                    if(world.pools.At(edge)!=null)step=3;
                }
                score-=Min(3,step)*12;
            }
            score-=driftCost*n+8*(1-hit.normal.y);
            // Allow a player turning at the edge of the interaction radius
            // to continue without crossing the instrument's collision shell.
            if(craft && i>0 && i+1<used.Length){
                var incoming=used[i-1]-q;
                var outgoing=trail[i+1]-q;
                incoming.y=outgoing.y=0;
                score-=105*Max(0,-Vector3.Dot(incoming.normalized,outgoing.normalized)-.84f);
            }
            if(score>best){choice=q;best=score;}
            // Even a completely open candidate cannot outscore this one.
            if(best>=8*(6+.55f*8)-driftCost*(n+1))break;
        }
        if(float.IsNegativeInfinity(best))choice.y=IslandContact.Surface(aim,8);
        return choice;
    }
    public void Bind(Meadow world,int i,RainStory story){
        if(i==Island)return;
        LeaveSetting();
        Unseat();
        if(Island>=0 && returned[Island])returned[Island].gameObject.SetActive(false);
        Shader.SetGlobalVector(Ground,Vector4.zero);
        Shader.SetGlobalVector(HomeGround,Vector4.zero);
        Exchange(Island,i);
        Island=i;
        petal.gameObject.SetActive(false);trill=catchTime=0;
        if(i>=0)Physics.SyncTransforms();
        for(int j=0;j<9;j++){
            models[j].gameObject.SetActive(i>=0);
            if(i<0)continue;
            Sites[j]=world.wild.ShoreSite(i,j);
            models[j].localScale=Vector3.one*(Living(j)?WildSize.Shore(j):1);
            bloom[j]=story.Restored(i,j)?1:0;
            float facing=j==0 && i==0?-95:180-45*j-i*12;
            if(!Living(j)){
                var start=i==HiddenCove.Index?HiddenCove.Spawn:world.chart.Home(i);
                var sight=-world.trees.paths.Route(i).PathSide(Sites[j]);
                if(sight.sqrMagnitude<.47f)sight=Sites[j]-start;
                sight.y=0;
                if(sight.sqrMagnitude>.001f)facing=Atan2(sight.x,sight.z)*Rad2Deg;
            }
            models[j].SetPositionAndRotation(Sites[j],Quaternion.Euler(0,facing,0));
            if(Toy(j))SeatToy(j);
            bool legs=Living(j)?j==6:Toy(j)?!RigidFoot:j%3==2;
            footing[j]=legs?Footing(j):Vector4.zero;
            if(i==6 && Toy(j))cabinet.Position(bloom[j]);
        }
        if(i<0)return;
        ArrangeSetting(world);
        if(!story.Free(i)){Settle();return;}
        if(!returned[i])returned[i]=BuildReturn(i);
        var anchor=models[ShoreVisit.Heart(i)];
        var at=Heart;
        var sightline=-anchor.forward;
        if(i!=1){
            float gap=i==0?1.968f:i==6?1.012f:i==4?2.071f:i==5?1.96f:1.617f;
            float best=float.MaxValue;
            // A companion shares the source object's light. Keep them on
            // the same side of any obstruction and face the open ground.
            for(int n=0;n<(i==6?2:12);n++){
                var offset=i==6?anchor.right*(n==0?-1:1):Rad(n*Tau/12);
                var q=Heart+offset*gap;
                if(world.pools.At(q)!=null || !Physics.Raycast(q+Y*1.5f,-Y,out var hit,3,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore))continue;
                var axis=i==6?-anchor.forward:offset;
                var ray=axis+Y*.3f;
                float free=IslandContact.Reach(hit.point+Y*.912f,ray.normalized,3.81f,.219f);
                float cost=Abs(hit.point.y-Heart.y)+(1-hit.normal.y)*2.8f+(3.81f-free)*.65f;
                // A meal, umbrella stand or little chair faces the clearing
                // beside its witness, off the main line of travel.
                cost+=world.trees.paths.Route(i).Wear(hit.point)*.61f;
                if(i!=0){
                    float grade=0;
                    float reach=i==2?.92f:i==6?.463f:.669f;
                    for(int s=0;s<6;s++){
                        var edge=hit.point+Rad(s*Tau/6)*reach;
                        grade=Max(grade,Abs(IslandContact.Surface(edge,.913f)-hit.point.y));
                    }
                    cost+=Min(3,grade)*4.32f;
                }
                if(cost>=best || Physics.CheckSphere(hit.point+Y*.61f,.37f,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore))continue;
                best=cost;at=hit.point;sightline=axis;
            }
            if(best==float.MaxValue){
                at=Heart+anchor.right*gap;
                float level=IslandContact.Surface(at,1.66f);
                if(Abs(level-Heart.y)<2.6f)at.y=level;
                if(i!=6)sightline=anchor.right;
            }
        }
        curtainSide=Sign(Vector3.Dot(at-Heart,anchor.right));
        var tr=returned[i];
        if(i==0 || i==5){
            var side=Vector3.Cross(Y,sightline);
            float Room(float sign)=>IslandContact.Reach(at+Y,side*sign+Y*.24f,4,.267f);
            sightline=Room(1)>=Room(-1)?side:-side;
        }
        tr.SetPositionAndRotation(at,Quaternion.LookRotation(i==0?sightline:-sightline,Y));
        tr.localScale=Vector3.one*WildSize.Returned(i);
        SetHome(tr,i);
        tr.gameObject.SetActive(true);
        Settle();
    }
    Vector4 Footing(int site){
        float Foot(float x,float z){
            var foot=models[site].TransformPoint(new Vector3(x,0,z));
            var height=IslandContact.Surface(foot,.862f);
            return height<foot.y-1.22f?0:Clamp((height-foot.y)/models[site].lossyScale.y,-.98f,Toy(site)?.689f:.279f);
        }
        if(Toy(site)){
            var span=Footprint(Island);
            return new Vector4(Foot(-span.x,-span.y),Foot(span.x,-span.y),Foot(-span.x,span.y),Foot(span.x,span.y));
        }
        if(site==6 && Living(site))
            return new Vector4(Foot(-.181f,-.343f),Foot(.181f,-.343f),Foot(-.171f,.372f),Foot(.171f,.372f));
        if(site==2 || site==5)return Vector4.one*Foot(site==2?-.742f:-.823f,.063f);
        return new Vector4(Foot(-.544f,-.497f),Foot(.544f,-.497f),Foot(-.544f,.497f),Foot(.544f,.497f));
    }
    internal Vector3 Front(int site)=>models[site].forward*(Living(site)?1:-1);
    internal Vector3 Subject(int site)=>models[site].position+Y*(Living(site)?WildSize.Centre(site==3?3:site==6?1:0):site switch{
        0=>.98f, 2=>1.29f, 3=>.973f, 4=>.84f, 5=>1.254f, 6=>1.25f, 7=>1.31f, 8=>1.07f, _=>1
    });
    public int Nearest(RainStory story,Vector3 feet,float radius){
        int best=-1;
        if(!story.Open(Island))return best;
        float limit=radius*radius;
        for(int i=0;i<9;i++){
            float d=(Sites[i]-feet).sqrMagnitude;
            if(d>=limit || story.Restored(Island,i))continue;
            limit=d;best=i;
        }
        return best;
    }
    public void Animate(float t,float dt,RainStory story,ShoreVisit visit,Vector3 player,Spirit actor=null,Vector3? guest=null){
        if(Island<0)return;
        ink.SetColor("_Tint",C(RainBell.Pigment(Island)));
        ink.SetFloat("_WindTime",t);
        AnimatePetal(t,dt,story,visit,player,actor);
        trill=visit.Chapter==5 && visit.Pulse?1:Max(0,trill-dt*3.1f);
        for(int i=0;i<9;i++){
            float f=story.Restored(Island,i)?1:story.Free(Island)?.72f:i==visit.Site?.24f+visit.Progress*.44f:0;
            bloom[i]=MoveTowards(bloom[i],f,dt*1.37f);
            if(Island==6 && Toy(i))
                props.SetVector("_Dancers",cabinet.Follow(dt,story.Restored(6,i),closeInstrument));
            props.SetVector("_Floor",footing[i]);
            props.SetFloat(Hinge,Swing(i,t,dt,player,guest));
            props.SetFloat("_Sing",i==3?Sin(trill*PI):0);
            props.SetFloat("_Lift",i==3?bloom[i]:0);
            props.SetFloat("_Ease",bloom[i]);
            props.SetFloat("_Words",Island==1 && i==8 || i==5?1:0);
            props.SetVector(AnimalDay.Pose,Vector4.zero);
            props.SetVector(AnimalDay.Gait,Vector4.zero);
            if(Living(i) && Habits!=null){
                Routine(i,t,dt,player,guest,visit.Active || !story.Free(Island)?.16f:1);
            }else if(Living(i)){
                Vector3 dir=player-Sites[i];dir.y=0;
                if(dir.sqrMagnitude<32 && dir.sqrMagnitude>.01f)
                    models[i].rotation=Quaternion.Slerp(models[i].rotation,Quaternion.LookRotation(dir),dt*3);
                float h=i==6?0:i==3?.68f+.22f*Sin(t*3):.036f*(1+Sin(t*3.1f+i));
                Vector3 step=Vector3.zero;
                if(story.Free(Island) && story.Restored(Island,i)){
                    float u=Repeat(t*.18f+Island*.12f+i*.14f,1);
                    if(i==0){
                        float hop=Clamp01((u-.23f)*6);
                        h+=.32f*Sin(hop*PI);
                        if(Island==0 && returned[0] && dir.sqrMagnitude>9)
                            models[i].rotation=Quaternion.Slerp(models[i].rotation,
                                Quaternion.LookRotation((returned[0].position-Sites[0]).normalized),dt*2);
                    }else if(i==3){
                        step=Rad(t*.94f)*.76f;
                        h+=.56f+.41f*Sin(Tau*u);
                    }
                }
                models[i].position=GiveRoom(i,Sites[i]+step,bloom[i]*h,t,player,guest);
                if(i==6 && dir.sqrMagnitude<32){
                    footing[i]=Footing(i);
                    props.SetVector("_Floor",footing[i]);
                }
            }
            skins[i].SetPropertyBlock(props);
        }
        if(Island==0 && HasVisit(0)){
            if(Habits==null)returned[0].position=GiveRoom(9,smallHare,0,t,player,guest);
            else{
                var skin=returned[0].GetComponent<Renderer>();
                skin.GetPropertyBlock(props);
                Routine(9,t,dt,player,guest,1);
                skin.SetPropertyBlock(props);props.Clear();
            }
        }
        if(Habits!=null && (Island==3 || Island==5) && HasVisit(Island))Youngsters(player);
        Physics.SyncTransforms();
        Contact(player);
    }
    public void Dispose(){
        // Inactive shore objects may already be gone during scene teardown.
        void Free(Object obj){
            if(!obj)return;
            if(Application.isPlaying)Object.Destroy(obj);else Object.DestroyImmediate(obj);
        }
        void Release(Transform tr){
            if(!tr)return;
            if(tr.TryGetComponent<MeshFilter>(out var mesh))Free(mesh.sharedMesh);
            Free(tr.gameObject);
        }
        Shader.SetGlobalVector(Ground,Vector4.zero);
        Shader.SetGlobalVector(HomeGround,Vector4.zero);
        FreeSettings();
        FreeHulls();
        Exchange(Island,-1);
        foreach(var mesh in toys)Free(mesh);
        Free(screen);
        Release(petal);
        foreach(var tr in models)Release(tr);
        foreach(var tr in returned)Release(tr);
        IslandResources.FreeRuntimeFont(script);Free(ink);
    }
}
