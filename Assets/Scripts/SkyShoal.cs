using System;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
using static ForestMesh;

// The chart always holds the same 108 schools. Only the nearest ones
// borrow renderers. A pair of pilots can each lead their own school.
internal sealed partial class SkyShoal:IDisposable {
    const int Hosts=8,Size=6;
    const float Range=191,Leash=87;
    internal const int Lanes=6;
    internal sealed class Pass {
        internal Vector3 home,along,across;
        internal int number,port;
        internal float phase;
    }
    internal readonly Pass[] routes=new Pass[RimSurface.Count*Lanes];
    readonly SkyPorts ports;
    readonly Mesh[] shapes=new Mesh[4];
    readonly Material dye=new Material(Resources.Load<Shader>("CloudKoi"));
    readonly MaterialPropertyBlock motion=new MaterialPropertyBlock();
    static readonly int Tail=Shader.PropertyToID("_Shoal"),Pattern=Shader.PropertyToID("_KoiTint");
    static readonly Color[] tints={C(0xd4623c),C(0x367568),C(0xdd8c45),C(0xd07054),C(0x426a79),C(0xa04834)};
    static readonly Color Dew=C(0xc7dac2),Honey=C(0xf1c17b);
    sealed class Swimmer {
        internal MeshRenderer view;
        internal MeshFilter mesh;
        internal Transform body;
        internal Vector3 position,velocity;
        internal float flap,beat,scale,response;
        internal int pilot;
        internal Vector3 seek,heading;
        internal int livery;
    }
    sealed class Family {
        internal int route=-1;
        internal readonly Swimmer[] fish=new Swimmer[Size];
        internal bool newPass;
        internal void Release(){
            if(route<0)return;
            foreach(var f in fish)f.view.enabled=false;
            route=-1;
        }
    }
    readonly Family[] active=new Family[Hosts];
    readonly int[] nearest=new int[Hosts];
    readonly float[] distance=new float[Hosts];
    readonly Vector3[] stream=new Vector3[9];
    readonly int[] lead={-1,-1};
    readonly float[] lastVoice={-16,-16};
    internal SkyShoal(Chart chart,SkyPorts ports,Transform parent){
        this.ports=ports;
        for(int i=0;i<shapes.Length;i++){
            var model=shapes[i]=CloudKoi.Make(i%2==1,i>=2);
            model.UploadMeshData(true);
        }
        for(int i=0;i<RimSurface.Count;i++){
            var a=chart.rim[i].landing;var b=chart.rim[(i+1)%RimSurface.Count].landing;
            for(int j=0;j<Lanes;j++){
                int id=i*Lanes+j;
                bool crossing=j<3;
                float t=j switch {0=>.238f,1=>.5f,2=>.762f,3=>.483f,4=>.714f,_=>.868f};
                var q=crossing?Lerp(a,b,t):a*t;
                var dir=ProjectOnPlane(crossing?b-a:a,up).normalized;
                var side=Cross(up,dir);
                if(Dot(side,q)<0)side=-side;
                // Pass on the inside of the freight lane. Crossing the
                // dotted map line always remains possible at either height.
                q+=side*(j==1?-4.21f:4.86f*Sin(id*2.39f));
                q.y=(j==0 || j==3?81.3f:j==5?92.16f:102.1f)+5.971f*Sin(id*3.754f);
                routes[id]=new Pass{home=q,along=dir,across=side,phase=id*2.3961f,number=id,port=crossing?i:-1};
            }
        }
        for(int i=0;i<Hosts;i++){
            var school=active[i]=new Family();
            for(int j=0;j<Size;j++){
                var o=new GameObject("云锦 · 游鳞");
                o.transform.SetParent(parent,false);
                var f=school.fish[j]=new Swimmer{body=o.transform,mesh=o.AddComponent<MeshFilter>(),
                    view=o.AddComponent<MeshRenderer>()};
                f.view.sharedMaterial=dye;
                f.view.lightProbeUsage=LightProbeUsage.Off;
                f.view.reflectionProbeUsage=ReflectionProbeUsage.Off;
                f.view.enabled=false;
            }
        }
    }
    void Assign(Vector3 eye){
        int n=0;
        if(eye.y>-11 && eye.y<266){
            for(int id=0;id<routes.Length;id++){
                var q=routes[id];
                float d=(q.home-eye).sqrMagnitude;
                if(d>=Range*Range || n==Hosts && d>=distance[Hosts-1])continue;
                int k=Min(n,Hosts-1);
                while(k>0 && d<distance[k-1]){
                    nearest[k]=nearest[k-1];distance[k]=distance[k-1];k--;
                }
                nearest[k]=id;distance[k]=d;
                n=Min(Hosts,n+1);
            }
        }
        foreach(var f in active)if(f.route>=0){
            int match=Array.IndexOf(nearest,f.route,0,n);
            if(match<0)f.Release();
            else nearest[match]=-1;
        }
        int slot=0;
        for(int j=0;j<n;j++)if(nearest[j]>=0){
            while(active[slot].route>=0)slot++;
            var family=active[slot++];
            int id=family.route=nearest[j];
            family.newPass=true;
            for(int k=0;k<Size;k++){
                var fish=family.fish[k];
                fish.livery=(id+k*5)%tints.Length;
                fish.response=0;fish.pilot=-1;fish.heading=routes[id].along;
                fish.scale=k==0?1.19f:.714f+.23f*Sin(k*3.71f+id);
                fish.flap=k*3.8f+id;fish.beat=k*1.743f+id;
                fish.view.enabled=true;
            }
        }
    }
    int FindPilot(int actor,Vector3 p){
        if(p.y<57 || p.y>139)return -1;
        int id=-1;
        float best=71*71;
        foreach(var family in active){
            if(family.route<0)continue;
            float d=(routes[family.route].home-p).sqrMagnitude;
            if(family.route==lead[actor] && d<Leash*Leash)return family.route;
            if(d>=best)continue;
            id=family.route;best=d;
        }
        return id;
    }
    internal void Step(Vector3 eye,Vector3 p,MeadowWake wake,float t,IslandSound audio){
        Assign(eye);
        lead[0]=FindPilot(0,p);
        bool pair=wake.Guest(out var guest);
        lead[1]=pair?FindPilot(1,guest):-1;
        float dt=Clamp(wake.Delta,0,.086f);
        foreach(var family in active){
            if(family.route<0)continue;
            var lane=routes[family.route];
            bool local=lead[0]==family.route,other=lead[1]==family.route;
            for(int j=0;j<Size;j++){
                // Split into two flights when both visitors come close.
                int pilot=local && (!other || j%2==0)?0:other?1:-1;
                var f=family.fish[j];
                if(pilot>=0){
                    var at=pilot==0?p:guest;
                    wake.Nearest(at,p,out var direction);
                    if(pilot!=f.pilot && lastVoice[pilot]+4.3f<t){
                        audio?.Play(IslandSound.Fx.Swoop,lane.home,.143f,79,.547f,.968f);
                        lastVoice[pilot]=t;
                    }
                    if(direction.sqrMagnitude>.5f){
                        float turn=SignedAngle(f.heading,direction,up);
                        f.heading=Quaternion.AngleAxis(Clamp(turn,-279*dt,279*dt),up)*f.heading;
                    }
                    f.seek=at;
                }
                f.pilot=pilot;
                f.response=MoveTowards(f.response,pilot<0?0:1,dt*(pilot<0?.873f:1.56f));
                Move(family,j,lane,eye,p,guest,pair,dt,t);
            }
            family.newPass=false;
        }
    }
    static Vector3 Orbit(Pass lane,int j,float t){
        float phase=lane.phase+1.021f*j;
        float a=t*.476f+lane.phase-.437f*j;
        return lane.home+lane.along*(23.5f*Sin(a)+2.64f*Sin(2*a+phase))
            +lane.across*((11.61f+j*.875f)*Cos(a)+2.561f*Sin(3*a+phase))
            +up*(4.53f*Sin(2*a+phase)+1.67f*Cos(3.61f*a+j)+.861f*(j-2.5f));
    }
    static Vector3 Companion(Swimmer f,int j,float t){
        float phase=1.856f*t+j*2.317f;
        var side=Cross(up,f.heading);
        float wing=(j%2==0?1:-1)*(4.04f+1.315f*(j/2)+.827f*Sin(phase));
        var q=f.seek+side*wing+f.heading*(11.37f-1.645f*j+2.173f*Cos(phase));
        q.y=Clamp(f.seek.y+2.15f+.76f*(j%3)+2.18f*Sin(phase),70,139);
        return q;
    }
    static void Avoid(ref Vector3 pos,Vector3 obstacle,float radius){
        var away=pos-obstacle;
        float d=away.sqrMagnitude;
        if(d<radius*radius)pos=obstacle+(d<1e-7f?up:away/Sqrt(d))*radius;
    }
    // A school can leave its normal orbit to follow either visitor. Bias
    // the destination away from a structure first, and only trim a corner
    // if inertia would carry a swimmer through it. No per-fish physics query.
    static Vector3 AroundTerraces(Vector3 q,float reach){
        // Ledge tops range from y=62 to 79. Higher fish are already clear
        // of the spires, even including the longest tail.
        if(q.y>127 || q.y<30)return q;
        // The first two islands straddle the broken sky gate. Keep the
        // annulus open between the small orrery and the outer sun rays.
        var gate=q-SkyIslands.Axis;
        if(Abs(gate.z)<reach+10 && Abs(gate.x)<68){
            float r=Sqrt(gate.x*gate.x+gate.y*gate.y);
            float rim=reach+4.22f-Max(0,Max(37-r,r-58));
            float core=reach+8.91f-Max(0,r-15.52f);
            float gap=Max(rim,core);
            if(Abs(gate.z)<gap)q.z=SkyIslands.Axis.z+Sign(gate.z)*gap;
        }
        for(int k=0;k<SkyIslands.HighGardens;k++){
            var center=SkyIslands.Ledges[k];
            float r=SkyIslands.Radii[k];
            var d=q-center;
            float far=r*1.22f+reach+18;
            if(Abs(d.x)>far || Abs(d.z)>far)continue;
            float radius=Sqrt(d.x*d.x+d.z*d.z);
            if(radius>far)continue;
            // Climb gradually over the meadow edge and the ankle-high rim.
            d.y=Max(d.y,reach+r*.084f-Max(0,radius-1.11f*r-reach)*.87f);
            // A rounded wall, in island radii. The mill includes the full
            // disc swept by its vanes; the other landmarks are static.
            var profile=k switch{
                0=>new Vector4(.41f,.306f,.238f,1.21f),
                1=>new Vector4(.43f,.512f,.248f,1.26f),
                2=>new Vector4(.534f,.439f,.19f,1.02f),
                3=>new Vector4(.72f,.439f,.164f,.91f),
                4=>new Vector4(.421f,.439f,.237f,1.41f),
                5=>new Vector4(.571f,.376f,.31f,1.22f),
                _=>new Vector4(.137f,.439f,.339f,1.09f)
            };
            profile*=r;
            var wall=new Vector3(Clamp(d.x,-profile.x,profile.x),Clamp(d.y,0,profile.w),profile.y);
            var delta=d-wall;
            float safe=profile.z+reach;
            // The west pier almost touches the outer ring. At that pinch
            // point a fish on the near side must leave round the pier.
            if(k==0 && gate.z<0 && delta.z>0 && delta.sqrMagnitude<safe*safe)delta.z=0;
            if(delta.sqrMagnitude<safe*safe){
                if(delta.sqrMagnitude<1e-6f)delta=back;
                d=wall+delta.normalized*safe;
            }
            q=center+d;
        }
        return q;
    }
    void Move(Family family,int j,Pass route,Vector3 eye,Vector3 p,Vector3 guest,bool pair,float dt,float t){
        var f=family.fish[j];
        var day=Habits?.Get(InkId.Of(InkId.Koi,0,family.route*128+j),AnimalKind.Koi);
        float flight=day?.travel??t;
        var start=Orbit(route,j,flight);
        float w=SmoothStep(0,1,f.response);
        Vector3 goal=w==0?start:Lerp(start,Companion(f,j,t),w);
        if(day!=null)goal=day.Drift(goal,p,Mathf.Lerp(1.26f,.42f,w));
        float clearance=Max(2.96f,3.03f*f.scale);
        goal=AroundTerraces(goal,clearance+1.55f);
        var old=f.position;
        if(family.newPass){
            f.position=start;f.velocity=(Orbit(route,j,flight+.02f)-start)*(50*(day?.Tempo??1));
        }else if(dt>0){
            // Vary speed before banking. A flyer that changes course never
            // drags an entire shoal sideways in the space of one frame.
            var desired=ClampMagnitude((goal-old)*(3.42f+5.143f*w),39.6f);
            f.velocity=MoveTowards(f.velocity,desired,dt*(67+103*w));
            f.position+=f.velocity*dt;
        }
        if(route.port>=0){
            var dock=ports.docks[route.port];
            var away=f.position-dock.origin;
            if(away.y> -8 && away.y<35){
                var q=ProjectOnPlane(away,up);
                if(q.sqrMagnitude<19*19)f.position+=-q+(q.sqrMagnitude<.001f?-route.across:q.normalized)*19;
            }
        }
        Avoid(ref f.position,p+up*1.12f,2.841f);
        if(pair)Avoid(ref f.position,guest+up*1.12f,2.841f);
        var free=AroundTerraces(f.position,clearance);
        var deflection=free-f.position;
        if(deflection.sqrMagnitude>.000001f){
            var normal=deflection.normalized;
            f.velocity-=normal*Min(0,Dot(normal,f.velocity));
            f.position=free;
        }
        float dist=Distance(f.position,eye);
        bool front=dist<(f.view.shadowCastingMode==ShadowCastingMode.Off?31:36);
        var mesh=shapes[(f.livery%2)*2+(front?1:0)];
        if(mesh!=f.mesh.sharedMesh){
            f.mesh.sharedMesh=mesh;
            f.view.shadowCastingMode=front?ShadowCastingMode.TwoSided:ShadowCastingMode.Off;
        }
        var dir=f.velocity.sqrMagnitude<.1f?route.along:f.velocity.normalized;
        if(Abs(dir.y)>.93f)dir=(ProjectOnPlane(dir,up)+route.along*.29f+up*Sign(dir.y)*.7f).normalized;
        float speed=f.velocity.magnitude;
        float bank=18.21f*Sin(flight*.91f+j+route.phase)+(day?.Tilt??0);
        var turn=Quaternion.LookRotation(dir)*Quaternion.Euler(day?.Nod??0,0,bank);
        var yaw=family.newPass?turn:Quaternion.RotateTowards(f.body.rotation,turn,dt*314);
        f.body.SetPositionAndRotation(f.position,yaw);
        float fade=SmoothStep(.014f,1,InverseLerp(Range,Range-33,Distance(route.home,eye)));
        fade*=riders?.Wild(CloudSaddle.Shoal+family.route*Size+j)??1;
        f.view.enabled=fade>.0001f;
        f.body.localScale=one*(f.scale*fade);
        float wing=.21f+.79f*SmoothStep(0,1,InverseLerp(-.39f,.57f,Sin(.827f*t+j+route.phase)));
        if(day!=null){
            wing*=1-.91f*day.Tuck;
            if(fade>.21f)day.Show(Habits,f.body,.16f,.71f,"云锦鲤");
        }
        f.flap=Repeat(f.flap+dt*(6.34f+.097f*speed),2*PI);
        f.beat=Repeat(f.beat+dt*(4.19f+.127f*speed),2*PI);
        motion.SetVector(Tail,new Vector4(f.flap,f.beat,wing,w));
        motion.SetColor(Pattern,tints[f.livery]);
        f.view.SetPropertyBlock(motion);
        if(dist>69 || fade<.91f)return;
        var art=ports.wakeArt;
        float alpha=.11f+.251f*w;
        for(int k=0;k<stream.Length;k++){
            float u=k/(stream.Length-1f);
            stream[k]=f.position+yaw*new Vector3(.441f*Sin(f.beat-3.7f-3.5f*u),.317f*u*Sin(t*4+j),
                -1.636f-(1.927f+.067f*speed)*u)*f.scale;
        }
        art.Stroke(stream,stream.Length,.039f,Honey,Dew,alpha,f.flap);
        for(int s=-1;s<=1;s+=2){
            float u=Repeat(f.flap/(2*PI)+j*.323f+s*.165f,1);
            art.Mark(f.position+yaw*new Vector3(s*(1.12f+.48f*u),.36f*Sin(t*2.71f+j),-.69f-3.1f*u)*f.scale,
                .085f,Honey,.59f*w*Sin(PI*u),WispCanvas.Ink.Foil,u*PI,.412f);
        }
    }
    public void Dispose(){
        foreach(var m in shapes)IslandResources.Free(m);
        IslandResources.Free(dye);
    }
}
