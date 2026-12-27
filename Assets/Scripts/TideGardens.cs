using System;
using UnityEngine;
using static ForestMesh;
using Pool=IslandPools.Pool;
using Object=UnityEngine.Object;

// One garden per real basin. The central dive lane stays clear as the
// capsule and camera follow the same stonework on both sides of the water.
public sealed partial class TideGardens : IDisposable {
    public static readonly string[] Titles={"候潮花","昨日时钟","相思枝","送花亭","守夜灯","星镜","苇间潭"};
    static readonly int[] Deep={0x0e5264,0x235775,0x174e47,0x2a5261,0x134253,0x183052,0x0b493c,0x1c524a};
    static readonly int[] Kelp={0x27bea9,0x4bbac0,0x45b78a,0x9878c3,0x189898,0x456cce,0x518457};
    static readonly int[] Bloom={0xa6fff4,0xffce6d,0xff7661,0xff99cd,0xffae47,0xc7acff,0x8bffbb,0x87b38f};
    static readonly int[] Heart={0xffe293,0xfff7cc,0xffdda0,0xffeee2,0xfff599,0x7feaff,0xe7d6ac};
    static readonly Vector3 x=Vector3.right,y=Vector3.up,z=Vector3.forward;
    const float Tau=2*Mathf.PI;
    readonly IslandPools pools;
    readonly Meadow owner;
    readonly Bed[] beds;
    TideLens lens;

    public TideGardens(Meadow world){
        owner=world;pools=world.pools;beds=new Bed[pools.all.Count];
    }
    public string Caption(Vector3 p){
        var lake=pools.At(p);
        return lake==null?"":IslandWoods.Themes[lake.isle]+" · "+(lake.shallow?"浅水":Titles[lake.isle]);
    }
    public void Play(Vector3 p,float t){
        var lake=pools.At(p);
        int index=lake==null?-1:pools.all.IndexOf(lake);
        if(index>=0)beds[index]?.Chime(p,t);
    }
    public void Step(float t,Vector3 p,Transform cam,int resident,Vector3? guest=null){
        Pool here=pools.At(cam.position);
        bool wet=here!=null && cam.position.y<here.level;
        if(wet){
            if(!lens)lens=cam.gameObject.AddComponent<TideLens>();
            lens.Show(Mathf.Clamp01((here.level-cam.position.y)*2.6f));
        }else if(lens)lens.enabled=false;
        for(int i=0;i<beds.Length;i++){
            Pool l=pools.all[i];
            bool local=resident==l.isle || (l.isle==HiddenCove.Index && HiddenCove.Above(p) && Mathf.Abs(p.y-l.level)<16);
            bool near=local && Mathf.Abs(l.x-p.x)<l.rx+23 && Mathf.Abs(l.z-p.z)<l.rz+23;
            if(near && beds[i]==null)beds[i]=new Bed(l,i);
            if(beds[i]==null)continue;
            var go=beds[i].root.gameObject;
            if(near!=go.activeSelf)go.SetActive(near);
            if(near)beds[i].Swim(t,p,owner.Sound,guest,owner.Habits,i);
        }
    }
    public void Dispose(){
        if(lens)IslandResources.Free(lens);
        foreach(var bed in beds)bed?.Dispose();
    }

    sealed partial class Bed {
        readonly Pool l;
        readonly int id;
        readonly Color dark,leaf,bud,glow;
        readonly Material mat,moonBell;
        public readonly Transform root;
        readonly Transform[] shoal;
        readonly Renderer[][] fins;
        readonly MaterialPropertyBlock stroke=new MaterialPropertyBlock();
        static readonly int FinBeat=Shader.PropertyToID("_FinBeat");
        readonly Vector3[] prior;
        readonly Vector3 focus;
        readonly Transform relic;
        readonly SwimCourse[] courses;
        readonly WaterBody fitting;
        float bell=-100,lastTime=-100,attention,still;
        Vector3 last;
        Vector3 At(float angle,float radius){
            var a=l.At(angle,radius);
            if(l.stream){
                float v=(a.z-l.z)/l.rz;
                a.x+=l.rx*(.53f*Mathf.Sin(v*4.8f)+.21f*Mathf.Sin(v*8.4f));
            }
            return a;
        }
        Vector3 Floor(Vector3 a){
            float bottom=IslandContact.Surface(a-y*.015f,0);
            if(bottom<l.level-l.depth-2 || bottom>l.level)bottom=l.Bed(a.x,a.z,l.level,l.Radius(a.x,a.z));
            a.y=bottom;return a;
        }
        public Bed(Pool lake,int seed){
            l=lake;id=l.isle;
            dark=C(Deep[id]);leaf=C(Kelp[id]);bud=C(Bloom[id]);glow=C(Heart[id]);
            mat=new Material(Resources.Load<Shader>("Tide"));
            if(id==5 && !l.shallow)moonBell=new Material(Resources.Load<Shader>("MoonBell"));
            mat.SetColor("_Deep",dark);mat.SetColor("_GlowTint",bud);mat.SetFloat("_Level",l.level);
            mat.SetVector("_Echo",new Vector4(0,0,0,bell));
            var m=new ForestMesh(6205+317*seed);
            focus=Floor(l.spring?At(.97f,.457f):At(1.57f,l.shallow?0:Mathf.Min(.4f,2.46f/l.rz)));
            Plant(m);
            var moving=new ForestMesh(125+seed);
            if(!l.shallow){
                Monument(m,moving,seed);
                m.SolidSkin(0,ForestMesh.Skin.Pool,.083f);
            }
            root=m.Place("水庭 · "+IslandWoods.Themes[id],mat,Vector3.zero,!l.shallow);
            if(!l.shallow){
                // The clock hands and brass orbits have open gaps. Keep
                // their real contours; the drifting petals remain yielding.
                if(id!=3)moving.SolidSkin(0,ForestMesh.Skin.Structure,.017f);
                relic=moving.Place(Titles[id],mat,focus,id!=3);
                relic.SetParent(root,true);
                if(id!=3)fitting=new WaterBody(relic,WaterBody.Gauge(root),2.49f,IslandContact.MovingLayer);
            }
            shoal=new Transform[l.shallow?6:16];prior=new Vector3[shoal.Length];
            courses=new SwimCourse[shoal.Length];
            fins=new Renderer[shoal.Length][];
            for(int j=0;j<shoal.Length;j++){
                bool lantern=!l.shallow && id==5 && j>=10;
                int sample=lantern?10:j%2;
                if(j!=sample)shoal[j]=Object.Instantiate(shoal[sample]);
                else if(lantern){
                    var a=new ForestMesh(930+j);
                    new DewFriends(a).Jelly(true);
                    shoal[j]=a.Place("星水母",moonBell,focus,false);
                }else shoal[j]=Fish(j==0?bud:glow);
                shoal[j].SetParent(root,true);
                float size=l.shallow?Mathf.Clamp(l.depth*1.37f,.17f,.46f):j==0?1.19f:m.Range(.59f,.97f);
                shoal[j].localScale=Vector3.one*(lantern?size*.303f:l.shallow?size*.32f:size*.217f);
                if(!lantern)fins[j]=shoal[j].GetComponentsInChildren<Renderer>();
            }
        }
        void Blade(ForestMesh m,Vector3 origin,float a,float h,float w,Color color,float arch){
            int first=m.VertexCount;
            var side=Rad(a+Tau*.25f);var dir=Rad(a);
            var v=origin;var u=origin;
            for(int i=1;i<=6;i++){
                float f=i/6f;
                var q=origin+y*(h*f*(1-.28f*arch*f))+dir*h*(arch*f*f+.078f*Mathf.Sin(6*f));
                var edge=side*(.006f+w*Mathf.Sin(f*Mathf.PI));
                m.Quad(v,u,q+edge,q-edge,Color.Lerp(color*.44f,color,f),1);
                v=q-edge;u=q+edge;
            }
            m.Aquatic(first,origin,1);
        }
        void Fan(ForestMesh m,Vector3 a,Vector3 dir,int n,float r,Color color){
            var b=a+dir;
            m.Tube(a,b,r,r*.68f,color,6,0,false);
            if(n==0){m.Oval(b,Vector3.one*r*1.48f,glow,2,5,3);return;}
            for(int k=-1;k<=1;k+=2){
                Vector3 next=Quaternion.Euler(m.Range(-18,18),m.Range(-14,14),k*m.Range(18,43))*dir;
                Fan(m,b,next*.76f+y*dir.magnitude*.19f,n-1,r*.67f,Color.Lerp(color,bud,.3f));
            }
        }
        void Plant(ForestMesh m){
            int count=l.shallow?(l.rx>15?155:36):122;
            for(int j=0;j<count;j++){
                float a=m.Range(0,Tau),r=m.Range(l.shallow?.28f:.4f,.87f);
                Vector3 q=Floor(At(a,r));
                float h=l.level-q.y;
                if(h<.044f)continue;
                float f=l.shallow?Mathf.Min(.38f,h*1.45f):Mathf.Min(m.Range(.37f,1.3f),h*.74f);
                if(!l.shallow && Mathf.Sin(a)<-.68f)f*=.41f;
                var rock=Color.Lerp(dark,C(0x64829a),m.Range(.04f,.74f));
                m.Oval(q,new Vector3(1,.53f,1.39f)*f*m.Range(.13f,.49f),rock,0,7,4);
                if(!l.shallow && j%6==0){
                    Fan(m,q,y*f*.3f+Rad(a)*f*.096f,3,f*.049f,Color.Lerp(dark,bud,.6f));continue;
                }
                for(int k=0;k<5;k++)Blade(m,q,a+k*2.44f,f*m.Range(.54f,1.23f),f*m.Range(.033f,.096f),
                    Color.Lerp(leaf,k==2?bud:glow,m.Range(.01f,.48f)),m.Range(.17f,.69f));
                if(j%3==0){
                    var top=q+y*f*.77f;
                    m.Tube(q,top,.015f,.01f,leaf,5,0,false);
                    for(int k=0;k<5;k++)m.Oval(top+Rad(k*Tau/5)*f*.057f,Vector3.one*f*.049f,bud,2,5,3);
                    m.Oval(top+y*.05f*f,Vector3.one*f*.04f,glow,2,5,3);
                }
            }
            if(l.shallow)return;
            // Scatter shell fans and trails of luminous plankton on the
            // actual seabed, including the open strip beneath the swimmer.
            for(int j=0;j<123;j++){
                float a=j*2.39996f;
                var q=Floor(At(a,m.Range(.12f,.53f)));
                var side=Rad(a+1.57f);
                float r=m.Range(.058f,.185f);
                if(j%6==0){
                    for(int k=-3;k<=3;k++){
                        var d=(Rad(a)+side*(k*.34f)).normalized;
                        var tip=q+d*r*1.56f+y*(r*(.91f-.06f*k*k));
                        m.Tube(q,tip,.017f,.044f,Color.Lerp(leaf,bud,1-Mathf.Abs(k)*.23f),5,0,false);
                    }
                    m.Oval(q+y*r*.44f,Vector3.one*r*.32f,glow,2,6,4);
                }else{
                    m.Oval(q,new Vector3(1,.55f,.7f)*r,Color.Lerp(dark,leaf,m.Range(.12f,.61f)),0,6,4);
                    for(int k=0;k<3;k++)Blade(m,q,a+k*2.23f,r*m.Range(.97f,1.91f),r*.24f,leaf,.6f);
                }
            }
            for(int j=0;j<113;j++){
                float f=j/112f;
                var q=Floor(At(f*Tau*1.72f,.15f+.39f*f));
                m.Oval(q+y*.043f,Vector3.one*m.Range(.009f,.034f),j%5==0?bud:glow,2,5,3);
            }
            for(int j=0;j<260;j++){
                var q=At(m.Range(0,Tau),m.Range(.07f,.7f));
                float d=l.level-Floor(q).y;
                if(d<.7f)continue;
                q.y-=m.Range(.29f,d-.22f);
                float s=m.Range(.007f,.026f);
                if(id==3 && j%4==0)m.Oval(q,new Vector3(.081f,.024f,.041f),bud,3,6,3);
                else m.Oval(q,Vector3.one*s,j%3==0?glow:bud,3,4,2);
            }
        }
        // The paired templates are shared within a pond. Keep the fins,
        // tail and corneas in the same motion space as the offshore fry.
        Transform Fish(Color color){
            Transform Level(bool near){
                var fish=ReefAnimal.Make(5,near,color,glow,leaf);
                var tr=fish.Place(near?"流光鱼":"流光鱼 · 远景",mat,focus,false);
                var mesh=tr.GetComponent<MeshFilter>().sharedMesh;
                var bounds=mesh.bounds;bounds.Expand(.24f);mesh.bounds=bounds;
                return tr;
            }
            var detail=Level(true);
            var distant=Level(false);
            distant.SetParent(detail,true);
            var lod=detail.gameObject.AddComponent<LODGroup>();
            lod.SetLODs(new[]{
                new LOD(.086f,new Renderer[]{detail.GetComponent<Renderer>()}),
                new LOD(0,new Renderer[]{distant.GetComponent<Renderer>()})
            });
            lod.RecalculateBounds();
            return detail;
        }
        void Monument(ForestMesh m,ForestMesh mobile,int seed){
            var a=focus;
            var pearl=C(0xfff3ca);var metal=C(0xdca85d);
            m.Oval(a,new Vector3(1.27f,.27f,.9f),Color.Lerp(dark,leaf,.27f),0,14);
            for(int j=0;j<17;j++){
                var p=a+Rad(j*Tau/17)*m.Range(.8f,1.52f);
                m.Oval(p,new Vector3(.275f,m.Range(.12f,.38f),.24f),Color.Lerp(leaf,dark,m.Range(.28f,.93f)),0,7,4);
                if(j%3==0)Fan(m,p,y*.22f,2,.04f,bud);
            }
            void Star(Vector3 o,float r){
                mobile.Oval(o,Vector3.one*r,glow,2,14,9);
                mobile.Hoop(o,x,z,r*1.59f,.014f,pearl,2);
            }
            if(id==0){
                // A seed between two whorls of translucent-looking sepals.
                int petals=8+seed;
                for(int k=0;k<petals*2;k++){
                    float u=k*Tau/petals+(k>=petals?.31f:0);
                    float r=k>=petals?.71f:1;
                    var side=Rad(u+Tau*.25f);
                    var p=a+y*.22f;var q=p;
                    for(int j=1;j<=7;j++){
                        float f=j/7f;
                        var b=a+y*(.22f+(1.68f-r)*f*f)+Rad(u)*r*1.39f*f;
                        var w=side*(.35f*r*Mathf.Sin(f*Mathf.PI));
                        m.Quad(p,q,b+w,b-w,Color.Lerp(leaf,bud,f),j>=6?2:0);
                        p=b-w;q=b+w;
                    }
                }
                // The four springs show stages of the same bloom.
                if(seed==1 || seed==3){
                    for(int j=0;j<2+seed;j++){
                        var dir=Rad(j*Tau/(seed+2));
                        var b=Floor(At(j*Tau/(seed+2),.34f));
                        var tip=b+y*(1.01f+.47f*Mathf.Cos(j*1.22f));
                        m.StemArc(b,b+dir*.41f+y*.56f,tip,.062f,.028f,leaf,6,0);
                        for(int k=0;k<7;k++)Blade(m,tip,k*Tau/7,.58f,.131f,bud,1.08f);
                        m.Oval(tip+y*.23f,Vector3.one*.126f,glow,2);
                    }
                }
                if(seed>=2){
                    mobile.Hoop(y*1.19f,x,z,.88f,.014f,bud,2);
                    mobile.Hoop(y*1.19f,x,(z-y*.39f).normalized,.92f,.012f,bud,2);
                }
                Star(y*1.18f,.246f);
                for(int j=0;j<12;j++)mobile.Oval(y*(1.18f+.34f*Mathf.Sin(j*Tau/6))+Rad(j*Tau/12)*.63f,Vector3.one*.036f,bud,2,6,4);
            }else if(id==1){
                var o=a+y*1.42f;
                m.Hoop(o,x,y,1.21f,.079f,metal,0,52);m.Hoop(o,x,y,1.05f,.017f,glow,2);
                for(int k=0;k<60;k++){
                    var b=x*Mathf.Cos(k*Tau/60)+y*Mathf.Sin(k*Tau/60);
                    m.Tube(o+b*(k%5==0?.76f:.91f),o+b*.995f,.011f,k%5==0?.041f:.014f,bud,6,2,false);
                }
                var center=Vector3.zero;
                mobile.Tube(center,center+y*.91f,.042f,.007f,glow,7,2,false);
                mobile.Tube(center,center+x*.52f,.056f,.014f,bud,7,2,false);
                mobile.Oval(center,Vector3.one*.113f,metal,2);
            }else if(id==2){
                for(int k=-1;k<=1;k+=2){
                    var b=a+x*.84f*k;
                    m.StemArc(b,b+y*1.59f+x*k*.25f,a+y*1.81f-x*k*.32f,.156f,.075f,bud,8,0);
                    Fan(m,b+y*.86f,x*.29f*k+y*.39f,3,.081f,bud);
                    Fan(m,a+y*1.8f-x*k*.32f,-x*.18f*k+y*.31f,2,.074f,bud);
                    Star(y*1.06f+x*k*.28f,.134f);
                }
                for(int k=-9;k<=9;k++)m.Oval(a+x*k*.122f+y*(1.42f+.007f*k*k),Vector3.one*.041f,glow,2,6,4);
            }else if(id==3){
                for(int k=-1;k<=1;k+=2){
                    var b=a+x*k;
                    m.Tube(b,b+y*2.15f,.12f,.081f,dark,9,0,false);
                    m.Tube(b+y*1.86f,b+y*2.05f,.177f,.109f,metal,8,0,false);
                    m.StemArc(b+y*1.99f,b+y*1.91f+x*k*.3f,b+y*2.4f+x*k*.71f,.12f,.019f,bud,7,0);
                    for(int j=0;j<5;j++)Blade(m,b+y*2,j*2.5f,.55f,.17f,bud,1.05f);
                }
                m.StemArc(a-x*1.12f+y*2,a+y*2.27f,a+x*1.12f+y*2,.112f,.112f,metal,8,0);
                for(int j=0;j<35;j++){
                    var b=y*(.32f+1.51f*j/35)+Rad(j*2.4f)*(.17f+.53f*j/35);
                    mobile.Oval(b,new Vector3(.118f,.034f,.062f),j%5==0?glow:bud,3,7,4);
                }
            }else if(id==4){
                for(int k=-1;k<=1;k+=2){
                    var b=a+x*.815f*k;float h=k>0?1.64f:1.09f;
                    m.Tube(b,b+y*h,.17f,.098f,dark,8,0,false);
                    b+=y*h;m.Tube(b,b+y*.14f,.46f,.32f,metal,8,0,false);
                    for(int j=0;j<6;j++){
                        var post=b+Rad(j*Tau/6)*.32f;
                        m.Tube(post,post+y*.73f,.03f,.025f,metal,6,0,false);
                    }
                    m.Tube(b+y*.71f,b+y*1.05f,.57f,.027f,dark,8,0,false);
                    m.Hoop(b+y*.71f,x,z,.56f,.026f,bud,2);
                    Star(b-a+y*.412f,.195f);
                }
            }else if(id==HiddenCove.Index){
                for(int j=0;j<18;j++){
                    float angle=Tau*j/18;
                    float h=m.Range(.77f,1.82f);
                    Blade(m,a+Rad(angle)*.54f,angle,h,.092f,leaf,.43f);
                }
                Star(y*.91f,.12f);
            }else{
                var o=a+y*1.49f;
                m.Hoop(o,x,y,1.32f,.083f,leaf,0,60);
                m.Hoop(o,x,y,1.21f,.022f,glow,2,60);
                for(int j=0;j<16;j++){
                    var v=x*Mathf.Cos(j*Tau/16)+y*Mathf.Sin(j*Tau/16);
                    m.Oval(o+v*1.32f,Vector3.one*(j%4==0?.116f:.052f),bud,2,7,5);
                }
                Star(y*1.49f,.17f);
                mobile.Hoop(y*1.49f,(x+z).normalized,y,.86f,.022f,bud,2);
                mobile.Hoop(y*1.49f,(x-z).normalized,y,.73f,.017f,glow,2);
            }
        }
        public void Chime(Vector3 p,float t){
            bell=t;mat.SetVector("_Echo",new Vector4(p.x,p.y,p.z,t));
        }
        public void Swim(float t,Vector3 p,IslandSound audio,Vector3? guest,AnimalDays habits,int slot){
            mat.SetFloat("_T",t);
            if(moonBell)moonBell.SetFloat("_WindTime",t);
            float dt=t-lastTime;
            bool jump=dt<=0||dt>.4f;
            bool diving=l.Radius(p.x,p.z)<.89f && p.y<l.level-(l.shallow?-.1f:.58f);
            still=!jump && diving && (p-last).sqrMagnitude<.25f*dt*dt?Mathf.Min(still+dt,4):0;
            float answer=Mathf.Clamp01(1-(t-bell)*.21f);
            float approach=diving?Mathf.Clamp01((5.2f-Vector3.Distance(focus+y,p+y))*.42f):0;
            attention=Mathf.MoveTowards(attention,Mathf.Max(answer,id==0?Mathf.Clamp01(still*.56f):approach),jump?1:dt*.79f);
            if(relic){
                float turn=id==1?-(t*9-185*attention):id==2||id==4?0:t*19+60*attention;
                relic.rotation=Quaternion.Euler(0,id==1?0:turn,id==1?turn:0);
                relic.position=focus+y*(id==1?1.42f:.077f*Mathf.Sin(1.38f*t)+(id==0||id==3?.57f*attention:0));
                if(id==2)relic.localScale=new Vector3(1-.55f*attention,1,1);
                fitting?.Float(p,guest,jump?-1:dt,1.32f,id==0?.29f:0);
                if(fitting!=null)Physics.SyncTransforms();
            }
            for(int j=0;j<shoal.Length;j++){
                bool jelly=id==5 && !l.shallow && j>=10;
                var day=habits?.Get(InkId.Of(InkId.Pool,id,slot*64+j),jelly?AnimalKind.Jelly:AnimalKind.Fish);
                float swim=day?.travel??t;
                float phase=j*2.4f+swim*(.29f+.03f*(j%3));
                float a=id==2?(j/2)*2.4f+swim*.33f+(j%2)*(.103f+.22f*(1-attention)):phase;
                if(id==1)a-=attention*1.88f;
                var q=At(a,.29f+.044f*(j%6)+.019f*Mathf.Sin(phase*3));
                q.y-=l.shallow?l.depth*.46f:l.depth*(.38f+.17f*Mathf.Sin(phase*1.43f+j));
                if(!l.shallow){
                    var dest=q;
                    if(id==0)dest=focus+Rad(a)*1.34f+y*(1.69f+.38f*Mathf.Sin(phase*2));
                    if(id==2)dest=focus+Rad(a)*(1.37f+.27f*(j%2))+y*(1.24f+.58f*Mathf.Cos(a));
                    if(id==3){dest=At(a,.61f);dest.y-=.42f+.24f*Mathf.Cos(phase);}
                    if(id==4)dest=p+y*(1.13f+.69f*Mathf.Sin(phase+j*1.83f))+Rad(a)*(1.42f+.28f*(j%4));
                    if(id==5 && j==0)dest=new Vector3(2*l.x-p.x,p.y+1.17f,2*l.z-p.z);
                    if(id==5 && j>=10)q.y+=.24f*Mathf.Sin(phase*4);
                    q=Vector3.Lerp(q,dest,attention);
                    if(day!=null)q=day.Drift(q,p,.47f-.26f*attention);
                    float r=l.Radius(q.x,q.z);
                    if(r>.66f){q.x=l.x+(q.x-l.x)*.66f/r;q.z=l.z+(q.z-l.z)*.66f/r;}
                    float floor=Floor(new Vector3(q.x,l.level,q.z)).y;
                    q.y=Mathf.Min(l.level-.29f,Mathf.Max(q.y,floor+.29f));
                }
                if(l.shallow && day!=null){
                    float depth=q.y;
                    q=day.Drift(q,p,.127f);q.y=depth;
                }
                float size=shoal[j].localScale.x;
                q=courses[j].Follow(t,q,p,guest,Rad(phase),size*(jelly?.81f:.77f),
                    l.shallow?0:size*.17f,true);
                var v=q-prior[j];prior[j]=q;
                if(!jump && diving && (q-p).sqrMagnitude<2.3f && v.sqrMagnitude>.00006f)
                    audio?.Play(IslandSound.Fx.Shoal,q,.11f,11,1.8f,1.26f);
                var fish=shoal[j];fish.position=q;
                if(jelly){
                    if(day!=null){
                        fish.rotation=Quaternion.Euler(day.Nod,phase*15,day.Tilt);
                        day.Dress(habits,fish,true);
                        day.Show(habits,fish,0,size*.69f,"星水母");
                    }
                    continue;
                }
                if(jump)v=Rad(a+Tau*.25f);
                if(v.sqrMagnitude>.0000001f){
                    var rot=Quaternion.LookRotation(v);
                    if(day!=null)rot*=Quaternion.Euler(day.Nod*.47f,0,day.Tilt);
                    fish.rotation=jump?rot:Quaternion.Slerp(fish.rotation,rot,1-Mathf.Exp(-dt*8));
                }
                day?.Swim(habits,fish,fish.position-fish.forward*(.105f*size),size*.587f,"流光鱼");
                stroke.SetVector(FinBeat,new Vector4(7.61f*swim+j*2.43f,day?.Excited??0,j*.037f,size));
                foreach(var fin in fins[j])fin.SetPropertyBlock(stroke);
            }
            lastTime=t;last=p;
        }
        public void Dispose(){
            IslandResources.FreeMeshes(root,true);
            IslandResources.Free(moonBell);IslandResources.Free(mat);
        }
    }
}
