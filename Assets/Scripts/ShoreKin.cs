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
            if(i==0)ShoreHare.Build(m,false);
            else if(i==3)RelicWork.AzureFinch(m);
            else if(i==6)Animal(m,kind);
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
        bool bird=n==1,deer=n==2;
        Color fur=bird?C(0x59b9e4):deer?C(0xd88554):Milk;
        float y=deer?.89f:bird?.56f:.52f;
        Vector3 head=Y*(y+(deer?.63f:bird?.4f:.45f))+Z*(deer?.57f:.37f);
        m.Oval(Y*y,new Vector3(.39f,.41f,deer?.69f:.54f),fur,1,16,10);
        m.Oval(Y*(y+.01f)+Z*.254f,new Vector3(.33f,.36f,.36f),Milk,1,12,9);
        if(deer)m.Tube(Y*y+Z*.33f,head,.26f,.2f,fur,13,1,false);
        m.Oval(head,new Vector3(.37f,.342f,.345f),fur,1,18,12);
        m.Oval(head+Z*.242f-Y*.106f,new Vector3(.217f,.161f,.206f),Milk,1,14,8);
        if(bird)m.Tube(head+Z*.33f,head+Z*.63f-Y*.055f,.117f,.001f,Honey,8,1,false);
        else m.Oval(head+Z*.442f-Y*.066f,new Vector3(.065f,.052f,.048f),Mahogany,1);
        for(int side=-1;side<=1;side+=2){
            var x=X*side;
            var eye=head+x*.178f+Z*.29f+Y*.024f;
            m.Iris(eye,new Vector3(.056f,.077f,.046f),Night,bird?Jade:Honey,Milk,1,3);
            if(!bird){
                Vector3 ear=head+x*.151f+Y*.15f;
                var tip=ear+x*(deer?.42f:.235f)+Y*(deer?.26f:.84f+side*.065f)-Z*.095f;
                m.Tube(ear,Vector3.Lerp(ear,tip,.55f),.11f,.126f,fur,10,1,false);
                m.Tube(Vector3.Lerp(ear,tip,.55f),tip,.126f,.018f,fur,10,1,false);
                m.Tube(ear+Z*.124f,tip+Z*.034f,.074f,.012f,C(0xe78b8a),9,1,false);
                if(deer){
                    var antler=head+x*.16f+Y*.53f;
                    m.Tube(head+x*.12f,antler,.051f,.027f,Honey,7,1,false);
                    m.Tube(antler,antler+x*.14f+Y*.23f,.026f,.004f,Honey,7,1,false);
                    m.Tube(antler,antler-x*.045f+Y*.165f,.026f,.006f,Honey,7,1,false);
                    for(int i=0;i<4;i++)m.Oval(Y*(y+.195f)+x*.32f+Z*(.15f-.133f*i),Vector3.one*.04f,Milk,1);
                }
            }else{
                m.Oval(x*.321f+Y*y-Z*.065f,new Vector3(.152f,.25f,.452f),C(0x35649f),2);
                for(int k=0;k<3;k++)
                    m.Tube(x*(.1f+.038f*k)+Y*.5f-Z*.25f,x*(.13f+.1f*k)+Y*(.68f+k*.082f)-Z*(1.15f-.1f*k),.12f,.018f,fur,8,2,false);
            }
            for(int k=0;k<(bird?1:2);k++){
                Vector3 foot=x*.216f+Z*(bird?.06f:k==0?.265f:-.26f);
                m.Tube(foot-Y*.06f,foot+Y*y,bird?.026f:.082f,deer?.143f:.112f,bird?Honey:fur,9,1,false);
                m.Oval(foot+Y*.046f+Z*.05f,new Vector3(.11f,.095f,.17f),deer?Mahogany:bird?Honey:Milk,1);
            }
        }
        if(!bird)m.Oval(Y*y-Z*(deer?.652f:.52f),Vector3.one*.14f,Milk,2);
        m.Oval(Y*y+Z*.604f,Vector3.one*.076f,Flame,3);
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
            score-=driftCost*n+8*(1-hit.normal.y);
            if(score>best){choice=q;best=score;}
            // Even a completely open candidate cannot outscore this one.
            if(best>=8*(6+.55f*8)-driftCost*(n+1))break;
        }
        if(float.IsNegativeInfinity(best))choice.y=IslandContact.Surface(aim,8);
        return choice;
    }
    public void Bind(Meadow world,int i,RainStory story){
        if(i==Island)return;
        if(Island>=0 && returned[Island])returned[Island].gameObject.SetActive(false);
        Shader.SetGlobalVector(Ground,Vector4.zero);
        Exchange(Island,i);
        Island=i;
        petal.gameObject.SetActive(false);trill=catchTime=0;
        if(i>=0)Physics.SyncTransforms();
        for(int j=0;j<9;j++){
            models[j].gameObject.SetActive(i>=0);
            if(i<0)continue;
            Sites[j]=Locate(world,i,j,Sites);
            models[j].localScale=Vector3.one;
            bloom[j]=story.Restored(i,j)?1:0;
            float facing=j==0 && i==0?-95:180-45*j-i*12;
            if(!Living(j)){
                var start=i==HiddenCove.Index?HiddenCove.Spawn:world.chart.Home(i);
                var sight=Sites[j]-start;sight.y=0;
                if(sight.sqrMagnitude>.001f)facing=Atan2(sight.x,sight.z)*Rad2Deg;
            }
            models[j].SetPositionAndRotation(Sites[j],Quaternion.Euler(0,facing,0));
            if(Toy(j))SeatToy(j);
            footing[j]=!Living(j) && (j%3==2 || Toy(j))?Footing(j):Vector4.zero;
            if(i==6 && Toy(j))cabinet.Position(bloom[j]);
        }
        if(i<0 || !story.Free(i))return;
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
                if(cost>=best || Physics.CheckSphere(hit.point+Y*.61f,.37f,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore))continue;
                best=cost;at=hit.point;sightline=axis;
            }
            if(best==float.MaxValue){
                at=Heart+anchor.right*gap;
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
        tr.localScale=Vector3.one*(i==0?.54f:1);
        tr.gameObject.SetActive(true);
    }
    Vector4 Footing(int site){
        float Foot(float x,float z){
            var foot=models[site].TransformPoint(new Vector3(x,0,z));
            var height=IslandContact.Surface(foot,.862f);
            return height<foot.y-1.22f?0:Clamp(height-foot.y,-.98f,Toy(site)?.689f:.279f);
        }
        if(Toy(site)){
            var span=Footprint(Island);
            return new Vector4(Foot(-span.x,-span.y),Foot(span.x,-span.y),Foot(-span.x,span.y),Foot(span.x,span.y));
        }
        if(site==2 || site==5)return Vector4.one*Foot(site==2?-.742f:-.823f,.063f);
        return new Vector4(Foot(-.544f,-.497f),Foot(.544f,-.497f),Foot(-.544f,.497f),Foot(.544f,.497f));
    }
    internal Vector3 Front(int site)=>models[site].forward*(Living(site)?1:-1);
    internal Vector3 Subject(int site)=>models[site].position+Y*(site switch{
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
    public void Animate(float t,float dt,RainStory story,ShoreVisit visit,Vector3 player,Spirit actor=null){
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
            props.SetFloat("_Sing",i==3?Sin(trill*PI):0);
            props.SetFloat("_Lift",i==3?bloom[i]:0);
            props.SetFloat("_Ease",bloom[i]);
            props.SetFloat("_Words",Island==1 && i==8 || i==5?1:0);
            skins[i].SetPropertyBlock(props);
            if(Living(i)){
                Vector3 dir=player-Sites[i];dir.y=0;
                if(dir.sqrMagnitude<32 && dir.sqrMagnitude>.01f)
                    models[i].rotation=Quaternion.Slerp(models[i].rotation,Quaternion.LookRotation(dir),dt*3);
                float h=i==3?.68f+.22f*Sin(t*3):.036f*(1+Sin(t*3.1f+i));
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
                    }else if(dir.sqrMagnitude<25 && dir.sqrMagnitude>.01f){
                        var bow=Quaternion.LookRotation(dir.normalized)*Quaternion.Euler(13*Sin(u*PI),0,0);
                        models[i].rotation=Quaternion.Slerp(models[i].rotation,bow,dt*3);
                    }
                }
                models[i].position=Sites[i]+Y*(bloom[i]*h)+step;
            }
        }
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
        Exchange(Island,-1);
        foreach(var mesh in toys)Free(mesh);
        Free(screen);
        Release(petal);
        foreach(var tr in models)Release(tr);
        foreach(var tr in returned)Release(tr);
        Free(script);Free(ink);
    }
}
