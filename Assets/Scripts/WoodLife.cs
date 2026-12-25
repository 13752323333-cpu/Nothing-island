using System.Collections.Generic;
using UnityEngine;

// Animate the forest in world space. All the light sprites share one dynamic mesh.
public sealed class WoodLife {
    sealed class Animal {
        public Transform model,shadow;
        public Vector3 home,escape;
        public int kind,isle;
        public float phase,scale;
    }
    readonly List<Animal> animals=new List<Animal>();
    readonly List<Place> colonies=new List<Place>();
    readonly Chart chart;
    readonly MeadowWake wake;
    readonly Vector4[] flecks=new Vector4[24];
    Vector3 previous;
    float carried;
    int nextFleck;
    readonly Mesh mesh=new Mesh { name="Forest light" };
    readonly List<Vector3> points=new List<Vector3>(4096),uv=new List<Vector3>(4096);
    readonly List<Color32> colors=new List<Color32>(4096);
    readonly List<int> indices=new List<int>(6144);
    readonly Vector3[] lights=new Vector3[1320];
    readonly Color honey=new Color(1,.68f,.16f),aqua=new Color(.17f,.93f,.93f);
    Vector3 right,up;
    public readonly Vector3 amberCap;
    public static Vector3 Guide(float time)=>new Vector3(-1.17f,2.53f+.1f*Mathf.Sin(time*2),-12.78f);

    // Five tapered cards share the existing additive pollen draw. The anchors
    // stay in world space when the camera turns and narrow at the opening.
    static readonly float[] offsets={-2.82f,-1.26f,-.24f,.85f,2.05f};
    static readonly float[] widths={.98f,.48f,1.19f,.71f,.35f};
    void Skylight(Vector3 player,Vector3 look,float t,float amount){
        // Fade out at the cell boundary before changing openings.
        float x=Mathf.Round(player.x/24)*24,z=Mathf.Round((player.z+13)/24)*24-13;
        var land=new Vector3(x,0,z);
        land.y=chart.islands[0].Floor(land);
        float edge=Mathf.Max(Mathf.Abs(player.x-x),Mathf.Abs(player.z-z));
        float opacity=amount*Mathf.SmoothStep(0,1,Mathf.InverseLerp(12,7,edge));
        if(land.y< -50 || opacity<.001f)return;
        Vector3 top=land+new Vector3(7.13f,7.37f,4);
        var gold=new Color(.91f,1,.57f);
        float pulse=.94f+.06f*Mathf.Sin(.47f*t);
        Glow(top,2.57f,gold,.65f*opacity*pulse,1);
        Glow(top,.96f,new Color(1,1,.78f),.96f*opacity*pulse,1);
        for(int i=0;i<5;i++){
            Vector3 a=land+new Vector3(-2.38f+offsets[i],-.86f,offsets[i]*.42f);
            Vector3 b=top+new Vector3(offsets[i]*.14f,.08f*i,0);
            var side=Vector3.Cross(look,b-a);
            float profile=Mathf.Clamp01(side.magnitude*.23f);
            side=side.normalized*widths[i];
            gold.a=opacity*profile*(.122f+.019f*Mathf.Sin(.52f*t+1.37f*i));
            Quad(a,b,side,gold,3,.24f);
        }
    }
    public WoodLife(Meadow world) {
        chart=world.chart;
        wake=world.wake;
        var root=new GameObject("Glow and pollen");
        mesh.MarkDynamic();
        root.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=root.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=new Material(Resources.Load<Shader>("Spore"));
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        amberCap=Vector3.down*100;
        var bridgeEnd=new Vector3(-4.4f,1,-12.33f);
        foreach(var a in chart.props)if(a.n=="Mistcap"||a.n=="Honeycap"){
            colonies.Add(a);
            if(a.n=="Honeycap" && a.isle==0 && (a.P-bridgeEnd).sqrMagnitude<(amberCap-bridgeEnd).sqrMagnitude)
                amberCap=a.P+Vector3.up*.74f*a.s;
        }
        string[] names={"MossFrog","Bramble","DewSnail"};
        void Spawn(int i,int kind,float x,float z,float size){
            var home=chart.islands[i].P+new Vector3(x,0,z);
            var a=new Animal{home=home,kind=kind,isle=i,phase=animals.Count*2.17f,scale=size};
            a.model=world.Part(names[kind],null,home);
            a.shadow=world.Panel(true);
            a.shadow.eulerAngles=new Vector3(90,0,0);
            a.shadow.localScale=Vector3.one*size*1.54f;
            animals.Add(a);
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
        var rng=new System.Random(341);
        float Next()=>(float)rng.NextDouble();
        for(int i=0;i<lights.Length;i++){
            var a=chart.islands[i<660?0:i<1000?1:2+i%4];
            float angle=i*2.4f,r=a.s*.975f*Mathf.Sqrt(Next());
            Vector3 q=a.P+new Vector3(r*Mathf.Cos(angle),0,r*Mathf.Sin(angle));
            if(i<185)q=new Vector3(Next()*11-5.5f,0,Next()*17-17);
            q.y=a.Floor(q)+.075f+.145f*Next();
            lights[i]=q;
        }
    }
    void Quad(Vector3 a,Vector3 b,Vector3 w,Color c,float kind,float endWidth=1){
        int i=points.Count;
        points.Add(a-w);points.Add(a+w);points.Add(b+w*endWidth);points.Add(b-w*endWidth);
        uv.Add(new Vector3(-1,-1,kind));uv.Add(new Vector3(1,-1,kind));
        uv.Add(new Vector3(1,1,kind));uv.Add(new Vector3(-1,1,kind));
        for(int j=0;j<4;j++)colors.Add(c);
        indices.Add(i);indices.Add(i+1);indices.Add(i+2);
        indices.Add(i);indices.Add(i+2);indices.Add(i+3);
    }
    void Glow(Vector3 p,float r,Color c,float strength,float mode=0){
        c.a=strength;Quad(p-up*r,p+up*r,right*r,c,mode);
    }
    // Ground motes leave the path sideways, then rise briefly in the wake.
    // Store their release point so they never slide around with the camera.
    void Scatter(float t,Vector3 p){
        Vector3 travel=p-previous;
        previous=p;
        travel.y=0;
        float distance=travel.magnitude;
        if(distance>2.4f){
            System.Array.Clear(flecks,0,flecks.Length);carried=0;
        }else if(distance>.001f && p.y-IslandContact.Surface(p)<.35f &&
            !(Mathf.Abs(p.x)<8.36f && Mathf.Abs(p.z+13)<9.36f && p.y<-.5f)){
            carried+=distance;
            while(carried>.34f){
                carried-=.34f;
                Vector3 side=Vector3.Cross(travel.normalized,Vector3.up)*(nextFleck%2==0?.27f:-.27f);
                Vector3 q=p+side-travel.normalized*carried;
                flecks[nextFleck]=new Vector4(q.x,q.y+.08f,q.z,t+1);
                nextFleck=(nextFleck+1)%flecks.Length;
            }
        }
        for(int i=0;i<flecks.Length;i++){
            var a=flecks[i];
            float age=(t+1-a.w)/.87f;
            if(a.w<=0 || age<0 || age>=1)continue;
            float u=age*(2-age);
            var q=new Vector3(a.x+.43f*u*Mathf.Cos(5*i),a.y+u*(.32f+.094f*(i%5)),a.z+.43f*u*Mathf.Sin(5*i));
            Glow(q,.109f+.032f*(i%3),i%3==1?aqua:honey,.84f*(1-age*age));
        }
    }
    void Roam(float t,Vector3 p,int index,float vista){
        foreach(var a in animals){
            bool show=a.isle==index&&(a.home-p).sqrMagnitude<1024&&(vista<.36f||a.home.z< -7);
            if(a.model.gameObject.activeSelf!=show){
                a.model.gameObject.SetActive(show);a.shadow.gameObject.SetActive(show);
            }
            if(!show)continue;
            bool frog=a.kind==0,snail=a.kind==2;
            float u=t*(frog?.33f:snail?.18f:.59f)+a.phase;
            float cycle=Mathf.Repeat(u,1),step=Mathf.Clamp01((cycle-.77f)/.23f);
            float f=frog?Mathf.Floor(u)+step:u;
            Vector3 q=a.home+new Vector3((snail?.48f:.93f)*Mathf.Sin(f),0,.63f*Mathf.Cos(f));
            float floor=chart.Floor(q,out _);
            q.y=floor;
            Vector3 delta=q-wake.Nearest(q,p);
            float alert=Mathf.InverseLerp(snail?1.65f:2.72f,.52f,delta.magnitude);
            delta.y=0;
            float leap=frog?4*step*(1-step):0;
            if(alert>0 && a.escape.sqrMagnitude<.004f){
                // Choose one side as the spirit approaches. Do not reverse
                // halfway through a hop when it overtakes the animal.
                Vector3 path=wake.Heading;
                Vector3 side=Vector3.Cross(path,Vector3.up);
                if(Vector3.Dot(delta,side)<0)side=-side;
                a.escape=(delta.normalized+side*1.65f).normalized*.065f;
            }
            if(a.escape.sqrMagnitude>0){
                var dir=a.escape.normalized;
                float range=snail?.84f:frog?1.55f:1.21f;
                float target=alert*range;
                float amount=Mathf.MoveTowards(a.escape.magnitude,target,wake.Delta*(target>a.escape.magnitude?(snail?1.2f:6.8f):1.55f));
                a.escape=dir*amount;
                var offset=dir*IslandContact.Reach(q+Vector3.up*.32f,dir,amount,.14f);
                var next=q+offset;
                float support=IslandContact.Surface(next,.39f);
                if(Mathf.Abs(support-floor)<.52f){q=next;floor=support;}
                delta=dir;
                if(frog)leap=Mathf.Max(leap,Mathf.Sin(amount/range*Mathf.PI));
            }
            a.shadow.position=new Vector3(q.x,floor+.056f,q.z);
            q.y=floor+leap*.64f;
            float yaw=90+f*Mathf.Rad2Deg;
            if(frog)yaw=148+Mathf.Sin(f)*38;
            if(alert>0)yaw=Mathf.LerpAngle(yaw,Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg,alert);
            float sway=a.kind==1?4*Mathf.Sin(t*9+a.phase):0;
            a.model.SetPositionAndRotation(q,Quaternion.Euler(0,yaw,sway));
            a.model.localScale=new Vector3(1,1+.045f*Mathf.Sin(4*t+a.phase)+leap*.14f,1)*a.scale;
        }
    }
    public void Tick(float t,Transform cam,Vector3 p,float woods,int index,float vista){
        Roam(t,p,index,vista);
        points.Clear();indices.Clear();colors.Clear();uv.Clear();
        right=cam.right;up=cam.up;
        if(index>=0)Scatter(t,p);
        float aura=index==0?1-woods:1;
        if(aura>0){
            Glow(p+Vector3.up*1.15f,1.86f,new Color(.56f,1,1),.23f*aura,1);
            Glow(p+Vector3.up*.25f,.84f,aqua,.32f*aura,1);
        }
        foreach(var a in colonies){
            if(a.isle!=index)continue;
            float d=(p-a.P).sqrMagnitude;
            if(d>625)continue;
            Color col=a.n=="Honeycap"?honey:aqua;
            Glow(a.P+Vector3.up*.74f*a.s,a.s*1.55f,col,(.42f+.08f*Mathf.Sin(t*1.91f+a.x)+.31f*Mathf.Clamp01(1-d/3.6f))*(1-d/625),1);
        }
        for(int i=0;i<lights.Length;i++){
            int owner=i<660?0:i<1000?1:2+i%4;
            if(owner!=index)continue;
            if(vista>.52f && i%4!=0)continue;
            var q=lights[i];
            float d=(q-p).sqrMagnitude;
            if(d>784)continue;
            float phase=i*23.711f,beat=.5f+.5f*Mathf.Sin(t*(1.31f+.142f*(i%8))+phase);
            bool hover=i%3==0;
            if(hover){
                q.y+=.56f+2.94f*Mathf.Repeat(i*.3714f,1)+.39f*Mathf.Sin(t*.81f+phase);
                q.x+=.7f*Mathf.Cos(t*.64f+phase);q.z+=.53f*Mathf.Sin(t*.73f+phase);
            }else {
                float rise=Mathf.InverseLerp(4,0,d);
                q+=new Vector3(.23f*Mathf.Cos(phase),.69f,.23f*Mathf.Sin(phase))*rise;
                q.y+=.041f*beat;
            }
            Glow(q,(hover?.31f:.19f)*(.68f+beat*.49f),i%5==1?aqua:honey,(.41f+.59f*beat)*Mathf.Clamp01((784-d)/423));
        }
        if(woods>.001f && vista<.98f){
            // A stable jittered grid prevents popping while the player crosses between groves.
            int cx=Mathf.FloorToInt(p.x/2),cz=Mathf.FloorToInt(p.z/2);
            for(int ix=cx-7;ix<=cx+7;ix++)for(int iz=cz-7;iz<=cz+7;iz++){
                float h=ix*43.539f+iz*12.374f;
                var q=new Vector3(2*ix+Mathf.Sin(h),0,2*iz+Mathf.Cos(h*3));
                q.y=chart.Floor(q,out int owner);
                if(owner!=index)continue;
                float fade=Mathf.Clamp01((190-(p-q).sqrMagnitude)*.011f);
                float b=.5f+.5f*Mathf.Sin(t*1.86f+h);
                bool hover=(ix+iz)%3==0;
                q.y+=hover?1.59f+1.14f*Mathf.Cos(h+.68f*t):.126f+b*.09f;
                if(hover)q.x+=.59f*Mathf.Sin(t+h);
                Glow(q,hover?.24f:.15f,(ix-iz)%5==0?aqua:honey,fade*(.27f+.67f*b)*woods*(1-vista));
            }
        }
        if(woods>.001f){
            var island=chart.islands[index==1?1:0];
            if(index==0&&(p-new Vector3(0,1,-13)).sqrMagnitude<1600){
                for(int k=0;k<47;k++){
                    float f=k/46f;
                    var q=k==0?Guide(t):new Vector3(-1.17f+f*8,2.53f+.1f*Mathf.Sin(t*2+f*12)+f*f*2.95f,-12.78f+f*2);
                    float glow=k==0?1:.63f+.37f*Mathf.Sin(2.2f*t-35*f);
                    Glow(q,k==0?.64f:.136f+.081f*glow,honey,glow);
                    if(k==0)Glow(q,.96f,honey,.6f,1);
                    if(k%7==0){
                        Vector3 w=right*(k==0?.094f:.047f);
                        Vector3 flap=up*(.04f+.031f*Mathf.Cos(t*20+k));
                        for(int side=-1;side<=1;side+=2)Glow(q+w*side+flap,.119f,honey,.81f);
                    }
                }
            }
            if(index==0)Skylight(p,cam.forward,t,woods);
            else for(int i=0;i<22;i++){
                float x=i<4? -3.08f+i*.91f:Mathf.Sin(i*9.27f)*island.s*.84f;
                float z=i<4?-12.97f+i*.49f:Mathf.Cos(i*3.77f)*island.s*.84f;
                Vector3 start=island.P+new Vector3(x,0,z);
                start.y=island.Floor(start)-1.4f;if(start.y< -50)continue;
                Vector3 span=new Vector3(15.7f,15,3.1f);
                Vector3 side=Vector3.Cross(cam.forward,span).normalized;
                Color color=new Color(.79f,1,.57f,woods*(.128f+.026f*Mathf.Cos(.56f*t+i)));
                Quad(start,start+span,side*(i%3==0?1.44f:.44f),color,2);
                Glow(start+Vector3.up*1.47f,1.62f,color,.25f*woods,1);
            }
        }
        mesh.Clear();mesh.SetVertices(points);mesh.SetUVs(0,uv);mesh.SetColors(colors);
        mesh.SetTriangles(indices,0);
    }
}
