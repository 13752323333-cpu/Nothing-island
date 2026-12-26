using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// These responses belong to the local forest. No inventory, save or network state.
public sealed class QuietGrove {
    readonly List<Vector3> trees=new List<Vector3>();
    readonly List<Twig> twigs=new List<Twig>();
    readonly AudioSource hollow;
    readonly IslandSound sound;
    readonly Transform deadwood;
    readonly AudioClip knock;
    float still,delay,cooldown;
    int call;
    Vector3 reply;
    static readonly int Wind=Shader.PropertyToID("_GroveCalm");
    public float Calm { get; private set; }
    sealed class Twig {
        public Vector3 a,b,c,d;
        public Transform shoot;
        public float progress;
    }
    public QuietGrove(Meadow world){
        sound=world.Sound;
        deadwood=new GameObject("Grove | windfall").transform;
        foreach(var t in world.chart.props)
            if((t.n=="Elder"||t.n=="Fir") && t.isle==0)trees.Add(t.P);
        Plant(world);
        ContactShade(world.forest.rootContact);
        hollow=new GameObject("Grove | hollow in the canopy").AddComponent<AudioSource>();
        hollow.playOnAwake=false;hollow.spatialBlend=1;hollow.dopplerLevel=0;
        hollow.rolloffMode=AudioRolloffMode.Linear;
        hollow.minDistance=6;hollow.maxDistance=39;hollow.spread=27;
        knock=WoodSound();
        hollow.clip=knock;
        Leave();
    }
    // A damped hollow-wood impact with a short tail of dry leaf noise.
    // The existing bell remains the only source of the player's chime.
    static AudioClip WoodSound(){
        const int rate=22050;
        var samples=new float[rate];
        var random=new System.Random(4701);
        float low=0,body=0;
        for(int i=0;i<samples.Length;i++){
            float t=i/(float)rate;
            float noise=2*(float)random.NextDouble()-1;
            low+=.29f*(noise-low);body+=.038f*(low-body);
            float attack=Mathf.Min(1,t*460);
            float tap=(.47f*Mathf.Sin(1908*t+1.1f*(1-Mathf.Exp(-78*t)))+
                .21f*Mathf.Sin(4351*t)*Mathf.Exp(-19*t)+.22f*low)*attack*Mathf.Exp(-11*t);
            float rustle=(low-body)*.086f*Mathf.Min(1,t*7)*Mathf.Exp(-3.6f*t);
            samples[i]=(tap+rustle)*(1-Mathf.SmoothStep(0,1,(t-.84f)/.16f));
        }
        var clip=AudioClip.Create("Hollow wood",rate,1,rate,false);
        clip.SetData(samples,0);
        return clip;
    }
    // Called by the E key alone. Repeated taps cannot queue a chorus.
    public void Listen(Vector3 player,Vector3 look){
        if(delay>0 || cooldown>0)return;
        look.y=0;
        var target=player+Quaternion.Euler(0,call%2==0?29:-41,0)*look.normalized*13;
        float best=float.MaxValue;
        foreach(var tree in trees){
            var delta=tree-player;delta.y=0;
            if(delta.sqrMagnitude<64 || delta.sqrMagnitude>441)continue;
            float score=(tree-target).sqrMagnitude;
            if(score>=best)continue;
            best=score;reply=tree+Vector3.up*4.2f;
        }
        if(best==float.MaxValue)return;
        delay=1.28f+.14f*(call++%4);
    }
    public void Leave(){
        still=delay=cooldown=Calm=0;
        Shader.SetGlobalFloat(Wind,0);
        if(hollow && hollow.isPlaying)hollow.Stop();
        if(deadwood)deadwood.gameObject.SetActive(false);
    }
    public void Dispose(){
        Leave();
        if(Application.isPlaying && knock)Object.Destroy(knock);
    }
    public void Step(float dt,Vector3 feet,bool sitting,bool onFoot,bool here,Vector3 guest=default,bool visitor=false,float volume=1){
        if(!here){
            if(deadwood.gameObject.activeSelf || delay>0)Leave();
            return;
        }
        if(!deadwood.gameObject.activeSelf)deadwood.gameObject.SetActive(true);
        still=Mathf.MoveTowards(still,sitting?1:0,dt/(sitting?4.25f:2.15f));
        Calm=Mathf.SmoothStep(0,1,still);
        Shader.SetGlobalFloat(Wind,Calm);
        hollow.volume=.19f*volume;
        cooldown=Mathf.Max(0,cooldown-dt);
        if(delay>0 && (delay-=dt)<=0){
            hollow.transform.position=reply;
            hollow.pitch=.93f+.035f*(call%4);
            if(Application.isPlaying)hollow.Play();
            cooldown=1.04f;
#if UNITY_EDITOR
            Replies++;
#endif
        }
        foreach(var t in twigs){
            if(t.progress>=1)continue;
            if(t.progress==0){
                bool Contact(Vector3 p)=>(p-t.b).sqrMagnitude<=2.25f &&
                    (Touches(p,t.a,t.b)||Touches(p,t.b,t.c)||Touches(p,t.b,t.d));
                if(!(onFoot && Contact(feet)) && !(visitor && Contact(guest)))continue;
                sound?.Play(IslandSound.Fx.Twig,t.b,.165f,14,.46f);
                t.shoot.gameObject.SetActive(true);
            }
            t.progress=Mathf.Min(1,t.progress+dt/1.56f);
            float y=Mathf.SmoothStep(.01f,1,t.progress);
            float w=Mathf.SmoothStep(.01f,1,(t.progress-.18f)/.82f);
            t.shoot.localScale=new Vector3(w,y,w);
        }
    }
    // Lower end of the walking capsule. A branch beyond the character's
    // reach, directly underneath a bridge or below a flying player stays dry.
    static bool Touches(Vector3 feet,Vector3 a,Vector3 b){
        var q=feet+Vector3.up*.38f;
        Vector3 ab=b-a;
        var nearest=a+ab*Mathf.Clamp01(Vector3.Dot(q-a,ab)/Mathf.Max(.00001f,ab.sqrMagnitude));
        return (q-nearest).sqrMagnitude<.465f*.465f;
    }
    // Merge short contact shadows into the existing root texture once.
    // No extra transparent planes, depth sorting or per-frame terrain passes.
    void ContactShade(Texture2D atlas){
        if(!atlas.isReadable)return;
        var pixels=atlas.GetPixelData<byte>(0);
        int n=atlas.width;
        void Dab(Vector3 p,float amount){
            float u=(p.x/160+.5f)*n-.5f,v=(p.z/160+.5f)*n-.5f;
            int x=Mathf.RoundToInt(u),y=Mathf.RoundToInt(v);
            for(int j=y-3;j<=y+3;j++)for(int i=x-3;i<=x+3;i++){
                if(i<0||j<0||i>=n||j>=n)continue;
                float r=(i-u)*(i-u)+(j-v)*(j-v);
                int a=j*n+i;
                pixels[a]=(byte)Mathf.Max(pixels[a],amount*Mathf.Exp(-r*.79f));
            }
        }
        foreach(var t in twigs)
            for(int k=0;k<=18;k++){
                float w=k/18f;
                Dab(Vector3.Lerp(t.a,t.b,w),161-40*w);
                Dab(Vector3.Lerp(t.b,t.c,w),121-29*w);
            }
        atlas.Apply(true,true);
    }
    void Plant(Meadow world){
        var bark=new Geometry();
        var bud=Shoot();
        var material=new Material(world.forest.Surface(19)){name="Grove | windfall and shoots",enableInstancing=true};
        material.EnableKeyword("GROVE_STUDY");
        material.SetTexture("_BarkColor",Resources.Load<Texture2D>("OldElder/BarkColor"));
        material.SetTexture("_Litter",Resources.Load<Texture2D>("OldElder/Litter"));
        material.SetFloat("_Kind",20);
        var rng=new System.Random(847);
        float R()=>(float)rng.NextDouble();
        Vector3 Ground(Vector3 p){
            p.y=world.chart.islands[0].Floor(p);
            float y=IslandContact.Surface(p,.53f);
            return new Vector3(p.x,y,p.z);
        }
        void Drop(float x,float z,float yaw){
            var b=Ground(new Vector3(x,0,z));
            if(b.y< -9 || world.pools.At(b)!=null)return;
            foreach(var tree in trees)if((tree-b).sqrMagnitude<6.25f)return;
            foreach(var t in twigs)if((t.b-b).sqrMagnitude<9)return;
            Vector3 side=Quaternion.Euler(0,yaw,0)*Vector3.right;
            Vector3 off=Vector3.Cross(side,Vector3.up);
            float length=.78f+R()*.41f;
            Vector3 a=Ground(b-side*(.56f*length)+off*.091f);
            Vector3 c=Ground(b+side*(.51f*length)-off*.12f);
            if(Mathf.Max(Mathf.Abs(a.y-b.y),Mathf.Abs(c.y-b.y))>.27f)return;
            if(world.pools.At(a)!=null || world.pools.At(c)!=null)return;
            a.y+=.018f;b.y+=.101f;c.y+=.066f+.086f*R();
            Vector3 d=b+side*(.13f+.13f*R())+Vector3.up*(.27f+.09f*R())+off*(.1f+.14f*R());
            var elbow=Vector3.Lerp(b,d,.6f)-side*.064f;
            var end=c+side*.22f+Vector3.up*.097f;
            var kink=off*(.027f*Mathf.Sin(6.22f*b.z));
            var stub=Vector3.Lerp(a,b,.47f)+kink-Vector3.up*.024f;
            var spur=Vector3.Lerp(b,c,.61f)-kink+Vector3.up*.03f;
            float width=.043f*length;
            var wood=new Color(.336f+.13f*R(),.245f+.065f*R(),.159f);
            bark.Stick(a,stub,width,width*.93f,wood);
            bark.Stick(stub,b,width*.97f,width*.7f,wood*.96f);
            bark.Stick(b,spur,width*.76f,.021f,wood);
            bark.Stick(spur,c,.022f,.018f,wood*.88f);
            if(Mathf.Sin(4*b.z)>.22f)bark.Stick(spur,spur-off*.144f+Vector3.up*.086f,.012f,.003f,wood);
            bark.Stick(c,end,.019f,.005f,wood);
            bark.Stick(b,elbow,.026f,.017f,wood);
            bark.Stick(elbow,d,.018f,.009f,wood);
            bark.Stick(stub,stub+off*.194f+Vector3.up*.079f,.023f,.012f,wood);
            bark.Stick(elbow,elbow-side*.116f+Vector3.up*.07f,.011f,.005f,wood);
            var shoot=Render("Unfolding bud",bud,material);
            shoot.SetPositionAndRotation(d,Quaternion.Euler(0,yaw,0));
            shoot.localScale=Vector3.zero;
            shoot.gameObject.SetActive(false);
            twigs.Add(new Twig{a=a,b=b,c=c,d=d,shoot=shoot});
        }
        Drop(1.48f,7.42f,-17);
        Drop(-1.6f,-2.18f,146);
        Drop(1.65f,-23.9f,-31);
        for(int i=0;i<20;i++){
            float z=-65+i*6.57f;
            Drop(1.47f*Mathf.Sin(.32f*z)+(i%2==0?-1:1)*(1.02f+.4f*R()),z,360*R());
        }
        for(int i=0;i<48;i++){
            float radius=8+54*R(),a=i*2.39996f;
            Drop(radius*Mathf.Sin(a),radius*Mathf.Cos(a),360*R());
        }
        Render("Windfall",bark.Finish("Dry twigs"),material);
    }
    Transform Render(string label,Mesh mesh,Material material){
        var o=new GameObject(label);
        o.transform.SetParent(deadwood,false);
        o.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=o.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=material;
        renderer.shadowCastingMode=ShadowCastingMode.TwoSided;
        return o.transform;
    }
    static Mesh Shoot(){
        var m=new Geometry();
        var green=new Color(.464f,.629f,.162f);
        m.Stick(Vector3.zero,Vector3.up*.128f,.0086f,.0034f,green);
        for(int j=0;j<3;j++){
            var dir=Quaternion.Euler(0,j*146-16,0)*Vector3.right;
            var side=Vector3.Cross(dir,Vector3.up);
            var start=Vector3.up*(.063f+j*.03f);
            float size=.155f-j*.03f;
            for(int k=0;k<=7;k++){
                float u=k/7f;
                float width=(.0004f+.34f*Mathf.Pow(Mathf.Max(0,Mathf.Sin(Mathf.PI*u)),.76f))*size;
                Vector3 mid=start+size*(dir*u+Vector3.up*(u*(.42f+.27f*j)+.34f*Mathf.Sin(2.71f*u)));
                var c=Color.Lerp(new Color(.219f,.497f,.086f),new Color(.737f,.827f,.234f),u);
                int idx=m.Point(mid-side*width-Vector3.up*width*.25f,c);
                m.Point(mid,c*1.16f);
                m.Point(mid+side*width-Vector3.up*width*.38f,c*.84f);
                if(k==0)continue;
                m.Quad(idx-3,idx-2,idx+1,idx);
                m.Quad(idx-2,idx-1,idx+2,idx+1);
            }
        }
        return m.Finish("Folded spring leaves");
    }
    sealed class Geometry {
        readonly List<Vector3> v=new List<Vector3>();
        readonly List<int> indices=new List<int>();
        readonly List<Color32> tint=new List<Color32>();
        public int Point(Vector3 p,Color c){v.Add(p);tint.Add(c);return v.Count-1;}
        public void Quad(int a,int b,int c,int d){indices.Add(a);indices.Add(b);indices.Add(c);indices.Add(a);indices.Add(c);indices.Add(d);}
        public void Stick(Vector3 a,Vector3 b,float width,float tip,Color color){
            Vector3 axis=(b-a).normalized;
            Vector3 x=Vector3.Cross(axis,Mathf.Abs(axis.y)>.91f?Vector3.forward:Vector3.up).normalized;
            Vector3 z=Vector3.Cross(axis,x);
            int start=v.Count;
            const int n=7;
            for(int i=0;i<n;i++){
                float u=i*(2*Mathf.PI/n);
                Vector3 normal=x*Mathf.Cos(u)+z*Mathf.Sin(u);
                Point(a+normal*width*(1+.09f*Mathf.Cos(18*u)),color*(.64f+.21f*(i%3)));
                Point(b+normal*tip,color*(.79f+.16f*(i%3)));
                int k=start+i*2,j=start+(i+1)%n*2;
                Quad(k,j,j+1,k+1);
                if(i>0 && i<n-1){
                    indices.Add(start);indices.Add(j);indices.Add(k);
                    indices.Add(start+1);indices.Add(k+1);indices.Add(j+1);
                }
            }
        }
        public Mesh Finish(string name){
            var mesh=new Mesh{name=name};
            mesh.SetVertices(v);mesh.SetColors(tint);mesh.SetTriangles(indices,0);
            mesh.UploadMeshData(true);return mesh;
        }
    }
#if UNITY_EDITOR
    public int Replies {get;private set;}
    public Vector3 ReplyPoint=>reply;
    public int TwigCount=>twigs.Count;
    public Vector3 FirstTwig=>twigs[0].b;
    public float FirstGrowth=>twigs[0].progress;
#endif
}
