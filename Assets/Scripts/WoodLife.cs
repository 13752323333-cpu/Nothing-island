using System.Collections.Generic;
using UnityEngine;

// Animate the forest in world space. All the light sprites share one dynamic mesh.
public sealed partial class WoodLife {
    sealed class Animal {
        public ForestFriends.Body body;
        public Transform shadow;
        public Vector3 home,foot,start,goal,normal,mealPatch;
        public int mealTurn=-1;
        public float wait,hop,alert,yaw,size;
        public bool visible;
        public int kind,isle;
        public float phase;
    }
    readonly Meadow meadow;
    readonly Stack<(ForestFriends.Body body,Transform shadow)>[] pooled={
        new(),new(),new(),new()
    };
    readonly List<Animal> animals=new List<Animal>();
    readonly List<Place> colonies=new List<Place>();
    readonly Chart chart;
    internal IslandSound Sound {get;set;}
    readonly MeadowWake wake;
    readonly IslandPools pools;
    readonly Vector4[] flecks=new Vector4[48];
    struct Track { public Vector3 previous;public float carried;public bool valid; }
    Track self,friend;
    int nextFleck;
    readonly Mesh mesh=new Mesh { name="Forest light" };
    readonly List<Vector3> points=new List<Vector3>(4096),uv=new List<Vector3>(4096);
    readonly List<Color32> colors=new List<Color32>(4096);
    readonly List<int> indices=new List<int>(6144);
    readonly Color honey=new Color(1,.68f,.16f),aqua=new Color(.17f,.93f,.93f);
    Vector3 right,up;
    public WoodLife(Meadow world) {
        meadow=world;chart=world.chart;
        wake=world.wake;pools=world.pools;
        var root=new GameObject("Glow and pollen");
        mesh.MarkDynamic();
        root.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=root.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=new Material(Resources.Load<Shader>("Spore"));
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        foreach(var a in chart.props)
            if(a.isle!=0 && (a.n=="Mistcap"||a.n=="Honeycap"))colonies.Add(a);
        void Spawn(int i,int kind,float x,float z,float size){
            bool west=i==HiddenCove.Index;
            var home=(west?HiddenCove.Center:chart.islands[i].P)+new Vector3(x,0,z);
            home.y=west?HiddenCove.Floor(home):chart.islands[i].Floor(home);
            if(home.y< -75 || west && !HiddenCove.Above(home))return;
            animals.Add(new Animal{home=home,kind=kind,isle=i,phase=animals.Count*2.17f,size=size});
        }
        Spawn(0,0,-4.57f,-13.18f,.76f);
        Spawn(0,1,3.52f,-13.11f,.75f);
        Spawn(0,2,-5.44f,-12.6f,.69f);
        Spawn(0,1,-2,2,1);Spawn(0,2,3.5f,6,1);Spawn(0,0,1,13,1.28f);
        for(int i=1;i<chart.islands.Length;i++){
            Spawn(i,0,2,-4,1.27f);Spawn(i,1,-3,3,1.14f);Spawn(i,2,-2,-5,1.1f);
        }
        for(int i=0;i<chart.islands.Length;i++){
            for(int j=0;j<10;j++){
                float a=j*2.4f,dist=chart.islands[i].s*(.44f+.10f*(j%5));
                Spawn(i,j%3,dist*Mathf.Sin(a),dist*Mathf.Cos(a),1.08f);
            }
        }
    }
#if UNITY_EDITOR
    public void ValidateLights(int island){
        int low=0,high=0,shafts=0;
        for(int i=0;i<uv.Count;i+=4){
            float kind=uv[i].z;
            if(kind==3)shafts++;
            if(kind<=3.5f)continue;
            if(island<0)throw new System.Exception("Firefly outside the forest");
            Vector3 pos=(points[i]+points[i+2])*.5f;
            float floor=chart.islands[island].Floor(pos);
            var pool=pools.At(pos);
            if(pool!=null)floor=Mathf.Max(floor,pool.level);
            if(pos.y-floor<.29f)low++;
            else high++;
        }
        if(island>=0 && (low==0||high==0||shafts==0))
            throw new System.Exception("Missing firefly layer or shafts on island "+island);
        if(island<0 && shafts!=0)throw new System.Exception("Forest shafts outside island");
    }
#endif
    void Quad(Vector3 a,Vector3 b,Vector3 w,Color c,float kind,float endWidth=1){
        int i=points.Count;
        points.Add(a-w);points.Add(a+w);points.Add(b+w*endWidth);points.Add(b-w*endWidth);
        uv.Add(new Vector3(-1,-1,kind));uv.Add(new Vector3(1,-1,kind));
        uv.Add(new Vector3(1,1,kind));uv.Add(new Vector3(-1,1,kind));
        Color32 tint=c;
        colors.Add(tint);colors.Add(tint);colors.Add(tint);colors.Add(tint);
        // Every light uses the same two triangles, even as their number varies.
        if(i*3>=indices.Count*2){
            indices.Add(i);indices.Add(i+1);indices.Add(i+2);
            indices.Add(i);indices.Add(i+2);indices.Add(i+3);
        }
    }
    void Glow(Vector3 p,float r,Color c,float strength,float mode=0){
        c.a=strength;Quad(p-up*r,p+up*r,right*r,c,mode);
    }
    // Ground motes leave the path sideways, then rise briefly in the wake.
    // Store their release point so they never slide around with the camera.
    void Scatter(float t,Vector3 p,ref Track trail){
        Vector3 travel=p-trail.previous;
        trail.previous=p;
        if(!trail.valid || travel.sqrMagnitude>5.76f){
            trail.carried=0;trail.valid=true;return;
        }
        travel.y=0;
        float distance=travel.magnitude;
        var lake=pools.At(p);
        if(distance>.001f && p.y-IslandContact.Surface(p)<.19f &&
            (lake==null || p.y>lake.level+.1f)){
            trail.carried+=distance;
            while(trail.carried>.34f){
                trail.carried-=.34f;
                Vector3 side=Vector3.Cross(travel.normalized,Vector3.up)*(nextFleck%2==0?.27f:-.27f);
                Vector3 q=p+side-travel.normalized*trail.carried;
                flecks[nextFleck]=new Vector4(q.x,q.y+.08f,q.z,t+1);
                nextFleck=(nextFleck+1)%flecks.Length;
            }
        }
    }
    void Pollen(float t,Vector3 p){
        Scatter(t,p,ref self);
        if(wake.Guest(out var guest) && (guest-p).sqrMagnitude<1225)Scatter(t,guest,ref friend);
        else friend.valid=false;
        for(int i=0;i<flecks.Length;i++){
            var a=flecks[i];
            float age=(t+1-a.w)/.87f;
            if(a.w<=0 || age<0 || age>=1)continue;
            float u=age*(2-age);
            var q=new Vector3(a.x+.43f*u*Mathf.Cos(5*i),a.y+u*(.32f+.094f*(i%5)),a.z+.43f*u*Mathf.Sin(5*i));
            Glow(q,.109f+.032f*(i%3),i%3==1?aqua:honey,.84f*(1-age*age));
        }
    }
    internal int Settle(WildAtlas atlas){
        int count=animals.Count;
        foreach(var land in atlas.regions)foreach(var site in land.sites){
            bool flies=site.feature==WildAtlas.Feature.Birdhouse || site.feature==WildAtlas.Feature.Kites ||
                site.feature==WildAtlas.Feature.Pipes;
            int kind=site.feature switch {
                WildAtlas.Feature.Nursery=>0,
                WildAtlas.Feature.MossLog or WildAtlas.Feature.Apiary=>1,
                WildAtlas.Feature.StoneGate or WildAtlas.Feature.Tidal=>2,
                _=>flies?3:site.seed%3
            };
            if(land.id==5 && kind==0)kind=3;
            if(site.feature==WildAtlas.Feature.Cairn && site.seed%3==0)kind=3;
            int family=kind==3?2+site.seed%3:site.feature==WildAtlas.Feature.Nursery?2:1;
            for(int j=0;j<family;j++){
                float phase=(site.seed%628+96*j)*.01f;
                float size=(kind==2?.814f:1.063f)*(j==0?1:.79f);
                var nest=site.Door;
                if(kind==3){
                    // Leave enough room to bank past the sails, towers and kites.
                    float outside=site.feature==WildAtlas.Feature.Refuge?12.62f:7.14f;
                    var q=site.point+site.rotation*Vector3.forward*outside;
                    if(land.Edge(q)<2.78f)q=site.point+(land.origin-site.point).normalized*outside;
                    nest=q;
                }else{
                    var step=site.rotation*Vector3.right*((j%2==0?-1:1)*site.size);
                    nest+=step;
                    if(land.Edge(nest)<1.72f || land.Wet(nest))nest=site.point-step*1.92f;
                }
                nest.y=land.Surface(nest);
                if(land.Edge(nest)<1.34f || nest.y< -75)continue;
                animals.Add(new Animal{kind=kind,isle=land.id,home=nest,phase=phase,size=size});
            }
        }
        return animals.Count-count;
    }
    void Arrive(Animal a){
        var pool=pooled[a.kind];
        if(pool.Count>0)(a.body,a.shadow)=pool.Pop();
        else{
            a.body=meadow.friends.Spawn(a.kind,a.home);
            if(a.kind!=3)a.shadow=meadow.Panel(true);
        }
        float scale=WildSize.Forest(a.kind,a.size);
        a.body.root.localScale=Vector3.one*scale;
        if(a.shadow){
            a.shadow.localScale=Vector3.one*scale*(a.kind==0?.93f:1.49f);
            a.shadow.gameObject.SetActive(true);
        }
        a.body.root.gameObject.SetActive(true);a.visible=true;
    }
    void Depart(Animal a){
        a.body.root.gameObject.SetActive(false);
        if(a.shadow)a.shadow.gameObject.SetActive(false);
        pooled[a.kind].Push((a.body,a.shadow));
        a.body=null;a.shadow=null;a.visible=false;
    }
    void Wheel(Animal a,Vector3 p,Vector3 eye,float t,float dt,AnimalDay day){
        t=day?.travel??t;
        // A flock circles its own ridge. A passing traveller widens the
        // circle and lifts the flock before it settles above the nest.
        var visitor=wake.Nearest(a.home,p,out _);
        float d=(visitor-a.home).sqrMagnitude;
        float target=Mathf.InverseLerp(117,4,d);
        a.alert=Mathf.MoveTowards(a.alert,target,dt*(target>a.alert?1.67f:.396f));
        float phase=t*(.649f+.036f*Mathf.Cos(a.phase))+a.phase;
        float r=4.27f+.826f*Mathf.Sin(a.phase)+a.alert*2.77f;
        float height=4.71f+.673f*Mathf.Sin(a.phase)+.616f*Mathf.Sin(phase*2)+4.16f*a.alert;
        var q=a.home+new Vector3(Mathf.Cos(phase)*r,height,Mathf.Sin(phase)*r*.74f);
        if(day!=null)q=day.Drift(q,p,1.16f);
        float y=a.isle==HiddenCove.Index?HiddenCove.Floor(q):chart.islands[a.isle].Floor(q);
        q.y=Mathf.Max(q.y,y+2.62f);
        var v=new Vector3(-Mathf.Sin(phase)*r,1.23f*Mathf.Cos(phase*2),Mathf.Cos(phase)*r*.74f);
        a.body.root.SetPositionAndRotation(q,Quaternion.LookRotation(v)*Quaternion.Euler(day?.Nod??0,0,19+13*Mathf.Sin(phase)+(day?.Tilt??0)));
        a.body.Pose(t+a.phase,0,a.alert,(q-eye).sqrMagnitude,day?.Shape??default);
        day?.Show(Habits,a.body.root,0,.221f,InkNames[3]);
        if(Sound!=null && (q-p).sqrMagnitude<26*26){
            Sound.Play(IslandSound.Fx.Swift,q,.153f,29,6.72f,1/a.size);
            if(a.alert>.1f)Sound.Play(IslandSound.Fx.Flap,q,.107f,15,2.32f,1.26f/a.size);
        }
    }
    bool Support(Vector3 point,int isle,out Vector3 ground,out Vector3 normal){
        bool west=isle==HiddenCove.Index;
        float h=west?HiddenCove.Floor(point):chart.islands[isle].Floor(point);
        ground=point;ground.y=h;normal=Vector3.up;
        if(h< -75 || west && !HiddenCove.Above(point))return false;
        var lake=pools.At(ground);
        if(lake!=null && !lake.spring && h<lake.level+.18f){ground.y=lake.level;return true;}
        if(!Physics.Raycast(ground+Vector3.up*.52f,Vector3.down,out var hit,2.37f,1<<IslandContact.Layer,
                QueryTriggerInteraction.Ignore) || hit.normal.y<.68f)return false;
        ground=hit.point;normal=hit.normal;
        return true;
    }
    Vector3 FeedingGround(Animal a,AnimalDay day,Vector3 patch,int isle){
        if(!day.Hungry || day.mood>=0){a.mealTurn=-1;return patch;}
        if(a.mealTurn==day.turn)return a.mealPatch;
        a.mealTurn=day.turn;
        var start=a.foot;
        var to=Vector3.ProjectOnPlane(patch-start,Vector3.up);
        // Leave the leaf where it was found. A slower snail cannot cross
        // a clearing during a single meal, so pick within a short crawl.
        float span=a.kind==2?.016f:a.kind==0?.67f:.92f;
        float margin=a.kind==2?.036f:a.kind==0?.066f:.13f;
        if(to.sqrMagnitude>.0000001f){
            float room=IslandContact.Reach(start+Vector3.up*(margin+.083f),to.normalized,span,margin);
            to=Vector3.ClampMagnitude(to,Mathf.Max(0,room-.006f));
        }
        for(int i=0;i<4;i++,to*=.55f){
            if(!Support(start+to,isle,out var spot,out _) || Mathf.Abs(spot.y-start.y)>.18f)continue;
            var pool=pools.At(spot);
            if(a.kind!=0 && pool!=null && spot.y<=pool.level+.013f)continue;
            return a.mealPatch=spot;
        }
        return a.mealPatch=start;
    }
    void Roam(float t,Vector3 p,int index,float vista,Vector3 eye){
        if(index<0 && HiddenCove.Above(p) && Mathf.Abs(p.y-HiddenCove.Floor(p))<15)index=HiddenCove.Index;
        float dt=Mathf.Clamp(wake.Delta,0,.08f);
        for(int slot=0;slot<animals.Count;slot++){
            var a=animals[slot];
            float range=a.kind==3?52:31;
            if(a.visible)range+=3;
            bool show=a.isle==index && (a.home-p).sqrMagnitude<range*range && (vista<.36f||a.home.z< -7);
            if(!show){
                if(a.visible)Depart(a);
                continue;
            }
            var day=Habits?.Get(InkId.Of(InkId.Forest,a.isle,slot),(AnimalKind)((int)AnimalKind.Frog+a.kind));
            if(day!=null)dt=Habits.Dt;
            if(a.kind==3){
                if(!a.visible)Arrive(a);
                Wheel(a,p,eye,t,dt,day);
                continue;
            }
            if(!a.visible){
                if(!Support(a.home,index,out a.foot,out a.normal))continue;
                Arrive(a);
                a.start=a.goal=a.foot;a.wait=Mathf.Repeat(a.phase,2.64f)+.39f;
                a.hop=1;a.yaw=125+a.phase*24;a.alert=0;a.mealTurn=-1;
            }
            var nearest=wake.Nearest(a.foot,p,out var path);
            var delta=a.foot-nearest;
            float alert=Mathf.InverseLerp(a.kind==2?1.91f:2.8f,.62f,delta.magnitude);
            bool spring=a.alert<.25f && alert>=.25f;
            a.alert=Mathf.MoveTowards(a.alert,alert,dt*(alert>a.alert?5:1.68f));
            delta.y=0;path.y=0;
            float phase=(day?.travel??t)+a.phase;
            var away=(delta.normalized+Vector3.Cross(path,Vector3.up)*Mathf.Sign(Mathf.Sin(a.phase+1))*.67f).normalized;
            float leap=0;
            bool airborne=a.hop<1;
            var last=a.foot;
            var patch=day?.Aim(a.home,nearest,a.kind==2?.026f:a.kind==0?.56f:.84f)??a.home;
            if(day!=null)patch=FeedingGround(a,day,patch,index);
            Vector3 direction;
            if(a.kind==0){
                a.wait-=dt*(day?.Tempo??1);
                if(day!=null && (day.Hungry && !day.InReach || day.Excited>.3f))a.wait=Mathf.Min(a.wait,.34f);
                if(a.hop>=1 && (spring || a.wait<=0 && !(day?.InReach??false) && (day?.rest??0)<.74f)){
                    // Sample the landing once. Pausing beside a frog cannot
                    // suspend it halfway up a jump or flip the arc mid-air.
                    a.wait=2.13f+Mathf.Repeat(phase,1.87f);
                    var target=day!=null?patch:a.home+ForestMesh.Rad(phase*1.36f)*.73f;
                    if((spring || day==null || !day.Hungry) && alert>.12f && (a.foot-a.home).sqrMagnitude<2.25f)target=a.foot+away*.81f;
                    var to=target-a.foot;to.y=0;
                    float reach=IslandContact.Reach(a.foot+Vector3.up*.32f,to.normalized,to.magnitude,.175f);
                    target=a.foot+to.normalized*reach;
                    if(reach>.075f && Support(target,index,out var dest,out _) && Mathf.Abs(dest.y-a.foot.y)<.65f){
                        a.start=a.foot;a.goal=dest;a.hop=0;
                    }
                }
                direction=a.goal-a.start;
                a.hop=Mathf.Min(1,a.hop+dt*2.11f);
                a.foot=Vector3.Lerp(a.start,a.goal,a.hop);
                leap=4*a.hop*(1-a.hop);
            }else{
                bool snail=a.kind==2;
                float f=t*(snail?.119f:.67f)+a.phase;
                var target=a.home+new Vector3(Mathf.Sin(f),0,.84f*Mathf.Cos(f))*(snail?.56f:1.12f);
                float speed=snail?.007f*(1-a.alert):.41f+.67f*a.alert;
                if(day!=null){
                    target=patch;
                    speed*=day.InReach || day.rest>.66f?0:Mathf.Max(.18f,day.Tempo);
                }
                if(!snail && day?.Hungry!=true)target+=away*(.64f*a.alert);
                direction=target-a.foot;direction.y=0;
                var step=Vector3.ClampMagnitude(direction,speed*dt);
                float margin=snail?.036f:.13f;
                if(step.sqrMagnitude>1e-12f && IslandContact.Reach(a.foot+Vector3.up*(margin+.083f),direction.normalized,step.magnitude,margin)>=step.magnitude*.95f)
                    a.foot+=step;
            }
            bool supported=Support(a.foot,index,out var floor,out var normal);
            if(a.kind!=0 && (!supported || Mathf.Abs(floor.y-last.y)>.17f)){
                // A dry bank, a cliff, or the edge of a root can cease to
                // support a paw. Keep the last valid contact and turn back.
                a.foot=last;
                direction=a.home-last;
                direction.y=0;
            }else if(supported){
                a.normal=Vector3.Slerp(a.normal,normal,Mathf.Clamp01(dt*13));
                if(leap==0)a.foot=floor;
                a.shadow.SetPositionAndRotation(floor+normal*.003f,Quaternion.FromToRotation(Vector3.back,normal));
            }
            if(direction.sqrMagnitude>.0001f)
                a.yaw=Mathf.MoveTowardsAngle(a.yaw,Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg,dt*(a.kind==2?38:389));
            var tilt=Quaternion.FromToRotation(Vector3.up,Vector3.Lerp(a.normal,Vector3.up,leap).normalized);
            var turn=Quaternion.Euler(0,a.yaw,0);
            a.body.root.SetPositionAndRotation(a.foot+Vector3.up*(leap*.26f+.002f),tilt*turn);
            if(Sound!=null && (a.foot-p).sqrMagnitude<169){
                var lake=pools.At(a.foot);
                bool wet=lake!=null && a.foot.y<=lake.level+.03f;
                if(a.kind==0){
                    if(airborne && a.hop>=1)Sound.Play(wet?IslandSound.Fx.Ripple:IslandSound.Fx.Grass,a.foot,.12f,11,.45f,1.37f);
                    if(a.hop>=1 && !spring)Sound.Play(IslandSound.Fx.Frog,a.foot,.15f,16,8.7f);
                }else if((last-a.foot).sqrMagnitude>.0000001f){
                    if(a.kind==1 && spring)Sound.Play(IslandSound.Fx.Nose,a.foot,.15f,8,2.4f);
                    Sound.Play(wet?IslandSound.Fx.Ripple:IslandSound.Fx.Leaves,a.foot,
                        a.kind==2?.026f:.068f,a.kind==2?6:9,a.kind==2?3.3f:.92f,1.38f);
                }
            }
            a.body.Pose(phase,leap,a.alert,(a.foot-eye).sqrMagnitude,day?.Shape??default);
            if(day!=null){
                float scale=a.body.root.localScale.x;
                float size=WildSize.ForestRadius(a.kind,scale);
                if(!day.Hungry)patch=a.foot;
                var food=patch+turn*Vector3.forward*(size*.86f)+Vector3.up*(size*.17f);
                day.Reach(food,leap+(patch-a.foot).magnitude,a.kind==2?.009f:a.kind==0?.087f:.062f);
                Habits.See(day,a.body.root.position+Vector3.up*WildSize.ForestCentre(a.kind,scale),size,InkNames[a.kind],a.body.root.forward);
            }
        }
    }
    // Deterministic cells belong to the island. Only the visible neighbourhood
    // is generated, so the open world needs no permanent swarm of GameObjects.
    // A rolling grid keeps the same world seeds and draw order on every
    // crossing. Only the moving lights need a fresh ground sample each frame.
    const int Span=21,Half=Span/2;
    const float Pitch=2.13f;
    struct Firefly {
        public Vector3 origin,lit;
        public int seen;
        public InkGlimmer link;
        public AnimalDay day;
        public int x,z,island;
        public float phase,way,rate,blink,glint,dustX;
    }
    readonly Firefly[] swarm=new Firefly[Span*Span];
    float Surface(Place island,Vector3 q){
        float floor=island.Floor(q);
        if(floor< -90)return floor;
        var pool=pools.At(q);
        return pool==null?floor:Mathf.Max(floor,pool.level);
    }
    void Fireflies(float t,Vector3 p,int index,float presence,Vector3 eye){
        int frame=Time.frameCount;
        var island=chart.islands[index];
        Vector3 local=p-island.P;
        int cx=Mathf.RoundToInt(local.x/Pitch),cz=Mathf.RoundToInt(local.z/Pitch);
        for(int x=cx-Half;x<=cx+Half;x++)for(int z=cz-Half;z<=cz+Half;z++){
            ref var f=ref swarm[((x%Span+Span)%Span)*Span+(z%Span+Span)%Span];
            if(f.island!=index+1 || f.x!=x || f.z!=z){
                f.island=index+1;f.x=x;f.z=z;
                f.link=null;f.seen=-1;
                float seed=x*43.539f+z*12.374f+index*4.331f;
                f.phase=seed+1.53f*Mathf.Sin(2.6f*seed);
                f.way=Mathf.Sin(f.phase*3.41f);
                f.rate=.54f+.16f*Mathf.Cos(seed);
                f.blink=1.67f+.46f*Mathf.Sin(seed);
                f.glint=Mathf.Cos(f.phase*1.809f);
                f.dustX=.71f*Mathf.Cos(f.phase);
                f.origin=island.P+new Vector3(Pitch*x+.96f*Mathf.Sin(seed),0,Pitch*z+.96f*Mathf.Cos(seed*3));
                if(f.way<=-.17f)f.origin.y=Surface(island,f.origin);
            }
            float phase=f.phase,way=f.way,drift=phase+t*f.rate;
            bool airborne=way>-.17f;
            Vector3 q=f.origin;
            if(airborne)q+=new Vector3(.66f*Mathf.Cos(drift),0,.54f*Mathf.Sin(drift*1.43f));
            Vector3 delta=p-q;
            float d2=delta.x*delta.x+delta.z*delta.z;
            if(d2>380)continue;
            float floor=airborne?Surface(island,q):q.y;
            if(floor< -90)continue;
            float blink=.5f+.5f*Mathf.Sin(t*f.blink+phase*2.42f);
            float fade=presence*Mathf.Clamp01((380-d2)/208)*Mathf.SmoothStep(.16f,1,d2*.86f);
            float pulse=.36f+.64f*blink*blink;
            float glint=f.glint;
            bool insect=glint>-.27f;
            Color light=glint<-.81f?new Color(.56f,.93f,.91f):new Color(1,.73f+.14f*glint,.26f);
            float lift=airborne?.64f+2.67f*way*way+.34f*Mathf.Sin(drift*1.6f):.092f+.09f*blink;
            q.y=floor+lift;
            bool inspect=insect && (eye-q).sqrMagnitude<1.44f;
            if(!inspect && !airborne && insect){
                Glow(q,.48f,light,.22f*pulse*fade,1);
                q.y+=.046f*Mathf.Sin(phase+t);
            }
            if(insect && fade>.17f){
                if(Habits!=null){
                    var day=Habits.Light(ref f.day,InkId.Firefly(index,x,z));
                    var target=day.Drift(q,p,airborne?.54f:.15f);
                    target.y=Mathf.Max(floor+.064f,Mathf.Lerp(target.y,floor+.116f,Mathf.Max(day.taste,day.Tuck)));
                    q=Vector3.Lerp(q,target,Mathf.Clamp01((fade-.17f)*4));
                    pulse*=.94f-.53f*day.Tuck+.19f*day.Excited;
                    day.FeedOnRoute(q-Vector3.up*.057f,.029f);
                    var course=Quaternion.Euler(9+day.Nod,phase*24+day.time*12,day.Tilt);
                    Habits.See(day,q,.012f,"萤火虫",course*Vector3.forward);
                    if(inspect && (eye-q).sqrMagnitude<.73f){
                        meadow.friends.Flash(q,course,pulse,airborne?1:.26f,day);
                        var lightAt=q+course*new Vector3(0,-.0011f,-.0037f);
                        Glow(lightAt,.012f,light,.31f*pulse,1);
                    }else inspect=false;
                }
                f.lit=q;f.seen=frame;
                f.link?.Move(q,frame);
            }
            if(inspect && Habits!=null && f.seen==frame)continue;
            float size=(insect?.235f:.123f)*(.83f+.32f*blink);
            Glow(q,size,light,fade*pulse*(insect?1:.79f),insect?4+.24f*Mathf.Sin(t*23+phase):0);
            if(airborne && insect){
                // Fine suspended dust drifts slowly past a few of the brighter lights.
                Vector3 dust=q+new Vector3(f.dustX,.42f*Mathf.Sin(t*.36f+phase),.74f);
                Glow(dust,.105f,light,fade*(.48f-.29f*blink));
            }
        }
    }

    // Same sun-space openings as GroundLight. Depth testing splits each
    // shaft at real branches; its foot stays fixed on the path as we orbit.
    // The same 9 x 9 grid is visited on every orbit. Cache only the static
    // footprint, never the moving sun, camera-facing edge or flicker.
    struct Shaft {
        public Vector3 foot;
        public int island,x,z;
        public float phase,gain,width;
        public bool onLand;
    }
    readonly Shaft[] shafts=new Shaft[9*9];
    void Shafts(float t,Transform cam,Vector3 p,int index,float presence){
        var island=chart.islands[index];
        Vector3 sun=Shader.GetGlobalVector("_IslandSun");
        Vector3 ray=sun/Mathf.Max(.27f,sun.y);
        Vector3 side=Vector3.Cross(cam.forward,sun);
        Color tint=Shader.GetGlobalColor("_IslandLight");
        float power=index==5?.042f:index==4?.178f:index==3?.079f:index==1?.102f:.139f;
        float strength=power*presence*side.magnitude;
        if(strength<.004f)return;
        side.Normalize();
        int cx=Mathf.RoundToInt((p.x-island.x)/8),cz=Mathf.RoundToInt((p.z-island.z)/8);
        for(int x=cx-4;x<=cx+4;x++)for(int z=cz-4;z<=cz+4;z++){
            ref var beam=ref shafts[((x%9+9)%9)*9+(z%9+9)%9];
            if(beam.island!=index+1 || beam.x!=x || beam.z!=z){
                float a=x*1.71f+z*4.23f,b=x*3.42f+z*1.23f;
                beam.island=index+1;beam.x=x;beam.z=z;
                beam.foot=island.P+new Vector3(x*8+1.6f*Mathf.Sin(a)+.9f,0,z*8+1.6f*Mathf.Cos(b));
                beam.phase=2.8f*a-1.3f*b;
                beam.gain=.59f+.41f*Mathf.Cos(beam.phase);
                beam.width=2.21f+.46f*Mathf.Cos(b);
                beam.onLand=island.Floor(beam.foot)>= -90;
            }
            Vector3 q=beam.foot;
            float r=(q-p).sqrMagnitude;
            if(!beam.onLand || r>=870)continue;
            float weight=strength*beam.gain*(.91f+.09f*Mathf.Sin(.51f*t+beam.phase));
            tint.a=weight*Mathf.Clamp01((870-r)/544);
            if(tint.a<.008f)continue;
            Vector3 basePoint=q-ray*5.2f,top=q+ray*15;
            float width=beam.width;
            Quad(basePoint,top,side*width,tint,3,.33f);
            tint.a*=.52f;
            Vector3 edge=side*(width*.58f);
            Quad(basePoint+edge,top+edge*.33f,side*.36f,tint,3,.33f);
        }
    }
    public void Tick(float t,Transform cam,Vector3 p,float presence,int index,float vista){
        Roam(t,p,index,vista,cam.position);
        points.Clear();colors.Clear();uv.Clear();
        right=cam.right;up=cam.up;
        bool underTrees=index>=0 || (p.y<45 && p.y> -12 && HiddenCove.Above(p));
        if(underTrees)Pollen(t,p);else friend.valid=self.valid=false;
        var lake=pools.At(p);
        if(lake!=null && p.y<lake.level-.31f){
            for(int i=0;i<19;i++){
                float u=Mathf.Repeat(t*(.32f+.021f*(i%6))+i*.618f,1);
                float a=i*5.67f;
                float h=lake.level-p.y;
                var q=p+new Vector3((.28f+.56f*u)*Mathf.Sin(a+u),u*h,(.33f+.32f*u)*Mathf.Cos(a-u));
                Glow(q,.084f+.068f*u,aqua,Mathf.Sin(u*Mathf.PI)*.78f);
            }
        }
        else if(index>=0 && presence>.001f){
            Fireflies(t,p,index,presence,cam.position);
            Shafts(t,cam,p,index,presence);
        }
        float aura=!underTrees?Mathf.Lerp(1,.085f,CloudFlight.Sky(p.y)):.13f;
        if(aura>0){
            Glow(p+Vector3.up*1.15f,1.86f,new Color(.56f,1,1),.23f*aura,1);
            Glow(p+Vector3.up*.25f,.84f,aqua,.32f*aura,1);
        }
        foreach(var a in colonies){
            if(a.isle!=index || index==5)continue;
            float d=(p-a.P).sqrMagnitude;
            if(d>625)continue;
            Color col=a.n=="Honeycap"?honey:aqua;
            float size=a.s*(.26f+.16f*Mathf.PerlinNoise(a.x,a.z));
            Glow(a.P+Vector3.up*.74f*size,size*1.51f,col,(.24f+.08f*Mathf.Sin(t*1.91f+a.x)+.17f*Mathf.Clamp01(1-d/3.6f))*(1-d/625),1);
        }
        mesh.Clear();mesh.SetVertices(points);mesh.SetUVs(0,uv);mesh.SetColors(colors);
        mesh.SetTriangles(indices,0,points.Count/4*6,0);
    }
}
