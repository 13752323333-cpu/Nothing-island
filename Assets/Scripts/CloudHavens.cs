using System;
using UnityEngine;
using static ForestMesh;

// Small reusable surfaces for both the sky meadows and the sunken gardens.
internal sealed partial class ForestMesh {
    internal int CollisionFaces=>hard.Count/3;
    // A nearly level, worn tread with individually chipped shoulders.
    internal void Flagstone(Vector3 center,float phase,Color tint){
        const int count=14;
        var up=Vector3.up;
        var along=Rad(.19f*Mathf.Sin(phase));
        var across=Vector3.Cross(along,up);
        float w=.92f+.17f*Mathf.Cos(phase*1.7f);
        int cap=Point(center+up*.049f,up,tint,1);
        for(int i=0;i<count;i++){
            float a=i*(2*Mathf.PI/count);
            float bump=1+.096f*Mathf.Cos(3*a+phase)+.053f*Mathf.Sin(5*a-phase);
            var r=(along*(w*Mathf.Cos(a))+across*(.43f*Mathf.Sin(a)))*bump;
            var n=r.normalized;
            Point(center+r*.85f+up*(.041f+.007f*Mathf.Sin(a*5)),up,tint*.92f,1);
            Point(center+r+up*.016f,(n+up).normalized,tint*.71f,1);
            Point(center+r*1.04f-up*.081f,n,tint*.39f,1);
        }
        for(int i=0;i<count;i++){
            int a=cap+1+i*3,b=cap+1+((i+1)%count)*3;
            Face(cap,b,a,true);
            for(int j=0;j<2;j++,a++,b++){
                Face(a,b,a+1,true);Face(a+1,b,b+1,true);
            }
        }
    }
    public void Facet(Vector3 a,Vector3 b,Vector3 c,Color col,int kind,bool solid=false){
        Vector3 n=FacetNormal(b-a,c-a);
        int k=Point(a,n,col,kind);Point(b,n,col,kind);Point(c,n,col,kind);
        Face(k,k+1,k+2,solid);
    }
    public void Oval(Vector3 center,Vector3 size,Color tint,int kind,int sides=9,int rows=6,bool solid=false){
        float radius=Mathf.Max(size.x,Mathf.Max(size.y,size.z));
        if(detail==Detail.Close || (detail==Detail.World && radius>=.35f && sides>=8)){
            sides+=sides/2;rows+=rows/2;
        }
        Vector3 inv=new Vector3(1/Mathf.Max(.00001f,size.x),1/Mathf.Max(.00001f,size.y),1/Mathf.Max(.00001f,size.z));
        int north=Point(center+Vector3.up*size.y,Vector3.up,tint,kind);
        int south=Point(center-Vector3.up*size.y,Vector3.down,tint,kind);
        int first=p.Count;
        for(int j=1;j<rows;j++){
            float a=j*Mathf.PI/rows;
            float r=Mathf.Sin(a),h=Mathf.Cos(a);
            for(int i=0;i<sides;i++){
                Vector3 n=Rad(i*2*Mathf.PI/sides)*r+Vector3.up*h;
                int k=Point(center+Vector3.Scale(n,size),Vector3.Scale(n,inv).normalized,tint,kind);
                int next=first+(j-1)*sides+(i+1)%sides;
                if(j==1)Face(k,north,next,solid);
                else{
                    Face(k-sides,next-sides,k,solid);
                    Face(k,next-sides,next,solid);
                }
                if(j==rows-1)Face(k,next,south,solid);
            }
        }
    }
    public void Hoop(Vector3 center,Vector3 x,Vector3 y,float r,float thickness,Color tint,int kind,int steps=36){
        SeaRing(center,x,y,r,thickness,tint,kind,steps,detail==Detail.Close?10:7);
    }
}
public sealed partial class CloudHavens : IDisposable {
    public static readonly string[] Names={"听风台","绯花屿","落泉岛","星轨庭"};
    public static readonly string[] Themes={"自由","欢喜","平静","向往"};
    public static readonly Vector3[] Places={
        new Vector3(62,202,61),new Vector3(-124,209,117),new Vector3(213,201,-94),new Vector3(-67,245,-251)
    };
    public static readonly float[] Radius={27,36,31,34};
    static readonly int[] Meadow={0x8dbc59,0x78aa77,0x4db4a1,0x6481b7};
    static readonly int[] Bud={0xffdc77,0xff98af,0x87fff4,0xdaaaff};
    static readonly Color stone=C(0xd2c6a3),gold=C(0xfab044),slate=C(0x456381),ink=C(0x2c435d);
    static readonly Vector3 up=Vector3.up,z=Vector3.forward,x=Vector3.right;
    const float Tau=2*Mathf.PI;
    readonly Transform[] land=new Transform[Places.Length],mobile=new Transform[Places.Length];
    Material paint;
    readonly WaterBody[] instruments=new WaterBody[Places.Length];
    readonly float[] seen=new float[Places.Length];
    readonly int[] soilFaces=new int[Places.Length];
    int firstBough;
    const int veils=4,strands=13;
    readonly Vector3[] springs=new Vector3[veils*strands];
    readonly float[] drops=new float[veils*strands];
    internal void NearestFall(Vector3 at,ref float nearest,ref Vector3 point){
        if(!land[2] || !land[2].gameObject.activeInHierarchy)return;
        var local=at-land[2].position;
        if(local.sqrMagnitude>90*90)return;
        for(int j=0;j<springs.Length;j++){
            var q=springs[j];
            q.y=Mathf.Clamp(local.y,q.y-drops[j],q.y);
            float d=(q-local).sqrMagnitude;
            if(d>=nearest*nearest)continue;
            nearest=Mathf.Sqrt(d);point=q+land[2].position;
        }
    }
    readonly Vector3[] petals=new Vector3[164];
    Vector3 reed,heardAt;
    Quaternion heardTurn=Quaternion.identity;
    int heard=-1;
    // Read the resolved transform after collision handling. A blocked bell
    // or gear does not keep sounding just because its target is moving.
    internal void ListenToShrine(IslandSound audio,int i,Vector3 feet){
        if(i<0 || !mobile[i] || !mobile[i].gameObject.activeInHierarchy){heard=-1;return;}
        var part=mobile[i];
        var turn=part.localRotation;
        var pos=part.localPosition;
        // Tiny sub-degree turns still cross the bell's neutral point at 120 Hz.
        var previous=heardTurn;
        var delta=Quaternion.Inverse(previous)*turn;
        bool moved=heard==i && ((pos-heardAt).sqrMagnitude>.0000001f ||
            delta.x*delta.x+delta.y*delta.y+delta.z*delta.z>7.6e-9f);
        bool falling=heardAt.y>=.35f && pos.y<.35f;
        heard=i;heardAt=pos;heardTurn=turn;
        if(!moved)return;
        if(i==0){
            if((previous*up).x*(turn*up).x<=0)
                audio.Play(IslandSound.Fx.Chimes,part.TransformPoint(-up*2.88f),.13f,28,7.1f,.84f);
        }else if(i==1){
            var local=part.InverseTransformPoint(feet);
            float best=float.PositiveInfinity;
            Vector3 nearest=default;
            foreach(var petal in petals){
                float d=(local-petal).sqrMagnitude;
                if(d<best){best=d;nearest=petal;}
            }
            audio.Play(IslandSound.Fx.Leaves,part.TransformPoint(nearest),.116f,19,3.6f);
        }else if(i==2){
            if(falling)audio.Play(IslandSound.Fx.Drops,part.TransformPoint(reed),.101f,15,3.94f,1.29f);
        }else audio.Play(IslandSound.Fx.Clock,part.TransformPoint(up*6.8f),.098f,18,3.25f,.69f);
    }
    public static Vector3 Center(int i,Vector3 p)=>CloudFlight.Nearest(Places[i],p);
    public static int Nearby(Vector3 p,float extra=0){
        if(p.y<130)return -1;
        for(int i=0;i<Places.Length;i++){
            var d=p-Center(i,p);
            if(d.y< -3 || d.y>4+extra)continue;
            if(d.x*d.x+d.z*d.z<Mathf.Pow(Radius[i]*1.14f+extra,2))return i;
        }
        return -1;
    }
    public static Vector3 Shrine(int i,Vector3 p)=>Center(i,p)+z*5;
    // A second strike starts at the actual angle. In particular, beginning
    // the old 130-degree ease by resetting its progress could teleport a
    // moving collider through the rider standing beside it.
    struct ChimeMotion {
        bool struck;
        float start,angle,rate,lift,force;
        public float Age(float clock)=>struck?Mathf.Max(0,clock-start):100;
        public float Pulse(float clock){
            float t=Age(clock);
            return t>=7?0:(lift+force*t)*Mathf.Exp(-2.36f*t);
        }
        public float Evaluate(int i,float clock,out float speed){
            speed=0;
            if(!struck)return 0;
            float t=Mathf.Max(0,clock-start);
            if(i==0){
                const float swing=3.54f,loss=.89f;
                float c=Mathf.Cos(swing*t),s=Mathf.Sin(swing*t),fall=Mathf.Exp(-loss*t);
                float b=(rate+loss*angle)/swing;
                float pos=fall*(angle*c+b*s);
                speed=fall*swing*(b*c-angle*s)-loss*pos;
                return pos;
            }
            const float damping=1.36f,travel=118;
            float fade=Mathf.Exp(-damping*t);
            float residual=rate-travel*damping;
            speed=(rate-damping*residual*t)*fade;
            return angle+travel*(1-fade)+residual*t*fade;
        }
        public void Strike(int i,float clock){
            float current=Evaluate(i,clock,out float velocity);
            angle=i==0?current:Mathf.Repeat(current,360);
            rate=i==0?Mathf.Clamp(velocity+16,-21,21):velocity;
            lift=Pulse(clock);
            force=Mathf.Max(0,6.4f-4.1f*lift);
            start=clock;struck=true;
        }
    }
    readonly ChimeMotion[] response=new ChimeMotion[Places.Length];
    public bool Play(Vector3 p,float clock){
        int id=Nearby(p);
        if(id<0 || (Shrine(id,p)-p).sqrMagnitude>64)return false;
        response[id].Strike(id,clock);
        return true;
    }
    static float Height(Vector3 p,int i){
        float radius=Mathf.Sqrt(p.x*p.x+p.z*p.z);
        float rim=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.45f,1,radius/Radius[i]));
        float rise=Mathf.SmoothStep(0,1,Mathf.InverseLerp(11,16,radius));
        float h=rim*(.98f*Mathf.Sin(p.x*.37f+i)+.61f*Mathf.Cos(p.z*.49f)-.61f)
            +rise*IslandRelief.Humus(p.x,p.z,i);
        return i==2?BankHeight(p,h):h;
    }
    static float PathWear(Vector3 q){
        float distance=Mathf.Abs(q.x-1.29f*Mathf.Sin(q.z*.22f));
        return Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.91f,.47f,distance))
            *Mathf.SmoothStep(0,1,Mathf.InverseLerp(6,1,q.z));
    }
    // The paths, steps, roots and shrine all share a collider. Use the
    // actual face hit by the foot, including the gaps between paving stones.
    internal IslandSound.Fx Footing(int i,RaycastHit hit){
        var q=hit.point-Center(i,hit.point);
        if(hit.triangleIndex<soilFaces[i])
            return PathWear(q)>.56f?IslandSound.Fx.Soil:IslandSound.Fx.Grass;
        if(i==1 && hit.triangleIndex>=firstBough)return IslandSound.Fx.Bark;
        if(i==2 && hit.transform==land[i] && hit.triangleIndex>=firstChannel && hit.triangleIndex<lastChannel)
            return IslandSound.Fx.Ripple;
        if(i==2 && Mathf.Abs(q.y-.87f)<.025f && q.x*q.x+(q.z-5)*(q.z-5)<3.13f*3.13f)
            return IslandSound.Fx.Ripple;
        return IslandSound.Fx.Rock;
    }
    void Shape(ForestMesh m,int i){
        const int steps=64;
        Vector3 Top(float a,float radius){
            var p=Rad(a)*(Rim(a,i)*radius/Radius[i]);
            return p+up*Height(p,i);
        }
        var rim=new Vector3[steps];
        for(int j=0;j<steps;j++)rim[j]=Top(j*Tau/steps,Radius[i]);
        ForestFloor.Grid(rim,Radius[i],.77f,Top,out var top,out var faces);
        var trail=new Vector2[top.Length];
        for(int j=0;j<top.Length;j++)trail[j].y=PathWear(top[j]);
        var turf=C(Meadow[i]);
        m.AddSoil(top,faces,trail,turf*.76f,turf*1.21f);
        soilFaces[i]=m.CollisionFaces;
        Undercroft(m,rim,i);
    }
    static void Garden(ForestMesh m,int i){
        for(int j=0;j<655;j++){
            float a=j*2.39996f;
            var q=Rad(a)*(Mathf.Sqrt(m.Range(.016f,.96f))*Rim(a,i));
            if((q-z*5).magnitude<7 || Mathf.Abs(q.x-1.3f*Mathf.Sin(q.z*.22f))<2.75f)continue;
            if(i==2 && InChannel(q,.72f))continue;
            q.y=Height(q,i)-.092f;
            float h=m.Range(.28f,1.07f);
            for(int k=0;k<8;k++){
                var d=Rad(k*2.4f+a);
                var b=q+d*m.Range(.1f,1.11f);
                if(i==2 && InChannel(b,.16f))continue;
                b.y=Height(b,i)-.046f;
                var w=Vector3.Cross(d,up)*(.021f+.047f*h);
                m.BankLeaf(b,up*h*m.Range(.55f,1.1f)+d*.39f,w,C(Meadow[i])*m.Range(.75f,1.29f),2,true);
            }
            if(j%3==0){
                var tip=q+up*h;
                int start=m.VertexCount;
                m.Tube(q,tip,.026f,.018f,C(0x457b68),4,2,false);
                for(int k=0;k<5;k++){
                    var dir=Rad(k*Tau/5);
                    m.BankLeaf(tip,dir*.23f+up*.094f,Vector3.Cross(dir,up)*.084f,C(Bud[i]),3);
                }
                m.RootFrom(start,q,h);
            }
            if(j%19==0)m.Oval(q,new Vector3(1.24f,.69f,.94f),slate*m.Range(.68f,1.33f),1,solid:true);
        }
        // Lean windflowers, with a different blossom color for each skyline.
        for(int j=0;j<230;j++){
            var q=Rad(j*2.39996f)*m.Range(7.5f,Radius[i]*.83f);
            if((q-z*5).magnitude<6.7f || Mathf.Abs(q.x)<2.12f)continue;
            q.y=Height(q,i);
            for(int k=0;k<4;k++){
                var b=q+Rad(k*2.41f+j)*m.Range(.28f,1);
                if(i==2 && InChannel(b,.16f))continue;
                b.y=Height(b,i)-.046f;
                var top=b+up*m.Range(.38f,.99f)+x*.14f;
                int start=m.VertexCount;
                m.Tube(b,top,.018f,.009f,C(0x337350),4,2,false);
                for(int f=0;f<2;f++){
                    var dir=Rad(j*1.31f+k+f*2.8f);
                    m.BankLeaf(Vector3.Lerp(b,top,.23f+.21f*f),dir*.18f+up*.114f,Vector3.Cross(dir,up)*.043f,C(Meadow[i]),2);
                }
                for(int f=0;f<5;f++){
                    var d=Rad(f*Tau/5+j);
                    var w=Vector3.Cross(d,up)*.084f;
                    m.BankLeaf(top,d*.224f+up*.12f,w,k==2?C(0xffefd2):C(Bud[i]),3);
                }
                m.Oval(top+up*.036f,new Vector3(.047f,.032f,.047f),C(0xe7a233),3,6,3);
                m.RootFrom(start,b,top.y-b.y);
            }
        }
        for(int n=0;n<19;n++){
            float t=2-n*.99f;
            Vector3 q=z*t+x*(1.29f*Mathf.Sin(t*.22f));
            q.y=Height(q,i);
            if(i==2 && InChannel(q,-.21f))q.y+=.155f;
            m.Flagstone(q,n*2.4f+i,stone*m.Range(.86f,1.13f));
        }
    }
    void Landmark(ForestMesh m,ForestMesh moving,int i){
        var o=z*5;
        void Disk(float a,float b,float r,Color c,int kind=1)=>m.Tube(o+a*up,o+b*up,r,r,c,32,kind);
        Disk(-.05f,.084f,5.92f,stone);Disk(.084f,.1f,5.3f,slate);Disk(.1f,.125f,4.89f,C(0x98b3b0));
        m.Hoop(o+.14f*up,x,z,4.1f,.059f,gold,3,72);
        m.Hoop(o+.14f*up,x,z,3.21f,.022f,gold,1,72);
        int marks=12+4*i;
        for(int k=0;k<marks;k++){
            var d=Rad(Tau*k/marks);
            var across=Vector3.Cross(d,up);
            var root=o+d*3.26f+up*.142f;
            m.Vane(root,d*.76f,across*.207f,up*.017f,ink,C(Bud[i]),1);
            m.Vane(root+d*.91f,d*(k%2==0?.59f:.32f),across*.135f,up*.018f,gold,stone,1);
            m.Oval(root+across*.287f+d*.4f,new Vector3(.058f,.022f,.058f),gold,3,8,5);
        }
        Apron(m,i);
        int structure=m.SkinStart;
        if(i==0){
            for(int k=0;k<8;k++){
                var q=o+Rad(k*Tau/8+Mathf.PI/8)*5.37f;
                m.Tube(q,q+up*6.5f,.45f,.28f,stone,10,1);
                m.Tube(q+up*5.98f,q+up*6.41f,.58f,.61f,gold,10,1,false);
                m.Tube(q,q+up*.51f,.76f,.55f,slate,9,1);
                var b=q+up*6.64f;
                var c=o+Rad((k+1)*Tau/8+Mathf.PI/8)*5.37f+up*6.64f;
                m.Tube(b,c,.34f,.34f,ink,7,1,false);
                for(int j=1;j<=3;j++){
                    var hook=Vector3.Lerp(b,c,j/4f);var tip=hook-up*(1.03f+j*.42f);
                    m.Tube(hook,tip,.024f,.024f,gold,5,1,false);
                    m.Tube(tip,tip+.53f*up,.244f,.088f,gold,8,1,false);
                    m.Oval(tip-.105f*up,Vector3.one*.096f,C(Bud[i]),3,6,4);
                }
            }
            Disk(6.62f,6.82f,6.73f,Color.Lerp(bronze,ink,.43f));
            m.Hoop(o+up*6.58f,x,z,4.6f,.104f,bronze,Bronze,48);
            m.Hoop(o+up*6.56f,x,z,3.7f,.052f,teal,Fire,48);
            // The bell turns on the pin at the roof, leaving its mouth
            // free to sway without pulling the neck through the tiles.
            m.Tube(o+up*6.36f,o+up*6.7f,.238f,.319f,ink,12,1,false);
            m.SolidSkin(structure,ForestMesh.Skin.Structure,.047f);
            FluteRoof(m,o);
            Bell(moving);
        }else if(i==1){
            firstBough=m.CollisionFaces;
            for(int k=0;k<8;k++){
                float a=k*Tau/8+(k==0?.047f:k==4?.088f:.4f);
                var foot=o+Rad(a)*m.Range(8.7f,14);
                if(k==0 || k==4)foot=o+Rad(a)*14.51f;
                var head=foot+up*m.Range(5,9)+Rad(a+1.7f)*2.4f;
                // Keep the stone approach open even at full canopy height.
                if(foot.z<o.z){
                    float side=foot.x<0?-1:1;
                    foot.x=side*Mathf.Max(4.3f,Mathf.Abs(foot.x));
                    head.x=side*Mathf.Max(4.65f,Mathf.Abs(head.x));
                }
                m.StemArc(foot-up,foot+up*4,head,.81f,.33f,C(0x694354),9,5,true);
                for(int j=0;j<6;j++){
                    var d=Rad(j*2.4f+a);
                    var end=foot+d*(1.66f+.53f*Mathf.Sin(a+j));
                    end.y=Height(end,i)-.15f;
                    m.StemArc(foot+up*.84f,foot+d*.67f+up*.16f,end,.37f,.047f,C(0x654a49),6,5,true);
                }
                for(int j=0;j<8;j++){
                    var b=head+Rad(j*2.4f)*m.Range(1.43f,4.3f)+up*m.Range(-.7f,2.4f);
                    // Splay the inward limbs beside the approach. Account
                    // for the width of the blossoms as well as the trunk.
                    float side=head.x<0?-1:1;
                    float room=4.73f+.37f*Mathf.Cos(a+2.3f*j);
                    if(b.z<o.z+3.66f && b.x*side<room){
                        float lean=room-side*b.x;
                        b.x=side*(room+.23f*lean);
                        b.z+=Mathf.Sign(b.z-head.z)*Mathf.Min(lean,1.61f);
                    }
                    m.Tube(head-up,b,.32f,.08f,C(0x694354),6,5);
                    m.Crown(b,new Vector3(2.53f,1.34f,2.73f),Color.Lerp(C(0xe56588),C(0xffdec9),m.Range(.13f,.96f)),13,2);
                    for(int f=0;f<26;f++){
                        var edge=Rad(f*2.4f+a);
                        var basePoint=b+edge*m.Range(1.68f,2.55f)+up*m.Range(-.89f,.59f);
                        var tint=Color.Lerp(C(0xd65479),C(0xffedda),m.Range(.11f,.99f));
                        var w=Vector3.Cross(edge,up);
                        var axis=(edge-up*(f%2==0?.39f:1.42f)).normalized;
                        for(int j2=0;j2<5;j2++){
                            float phase=j2*Tau/5+f;
                            var d=w*Mathf.Cos(phase)+Vector3.Cross(w,axis)*Mathf.Sin(phase);
                            m.BankLeaf(basePoint,d*.39f+axis*.21f,Vector3.Cross(axis,d)*.21f,tint,2);
                        }
                        m.Oval(basePoint+axis*.11f,Vector3.one*.081f,cream,Fire,5,3);
                    }
                }
            }
            BlossomShade(m,moving,o);
            for(int k=0;k<petals.Length;k++){
                var v=Rad(k*2.4f)*m.Range(1,11)+up*m.Range(.75f,9.3f);
                petals[k]=v;
                moving.BankLeaf(v,x*.16f+z*.11f+up*.07f,Rad(k*.13f)*.065f,C(Bud[i]),3);
            }
        }else if(i==2){
            Disk(.118f,.82f,3.47f,slate);Disk(.82f,.87f,3.13f,C(0x5fe2ec),4);
            LotusBowl(m,o);
            Waterways(m,o);
            for(int j=0;j<15;j++){
                // Graduated organ pipes in three alternating tiers.
                float a=j<3?j*Tau/3:j<8?(j-3)*Tau/5+.33f:(j-8)*Tau/7+.21f;
                var v=Rad(a)*(j<3?.57f:j<8?1.54f:2.45f)+up*.86f;
                if(j==0)reed=v;
                float h=(j<3?8.6f:j<8?5.71f:3.04f)+.83f*Mathf.Cos(j*2.21f);
                var d=v+Rad(a)*(j<3?.61f:j<8?.77f:1.07f)+up*h;
                // The reeds telescope into brass sockets below the waterline.
                moving.Tube(v-up*.737f,v,.438f,.482f,slate,10,1,false);
                moving.Hoop(v,x,z,.503f,.055f,gold,1,22);
                var stem=(d-v).normalized;
                var across=Vector3.Cross(stem,Rad(a)).normalized;
                var face=Vector3.Cross(stem,across);
                moving.Tube(v,d,.39f,.23f,Color.Lerp(teal,slate,j<3?.54f:j<8?.31f:.12f),8,Enamel,false);
                var joint=Vector3.Lerp(v,d,.64f);
                moving.Tube(joint-stem*.061f,joint+stem*.061f,.307f,.307f,gold,8,Bronze,false);
                moving.Quill(v+stem*.17f-face*.407f,joint-face*.301f,across*.17f,-face*.081f,cream,Fire);
                moving.Quill(joint-face*.23f,d-stem*.14f-face*.35f,across*.11f,-face*.15f,bronze,Bronze);
                moving.Tube(d-stem*.37f,d,.26f,.412f,bronze,9,Bronze,false);
                moving.Hoop(d,across,face,.41f,.043f,gold,Bronze,12);
                moving.Oval(d+stem*.39f,new Vector3(.19f,.52f,.19f),C(Bud[i]),Fire,6,4);
                for(int s=-1;s<=1;s+=2){
                    var tip=d+stem*.91f+across*(s*.28f);
                    moving.Quill(d+across*(s*.31f),tip,face*.18f,across*(s*.09f),teal,Enamel);
                }
            }
            moving.SolidSkin(0,ForestMesh.Skin.Structure,.047f);
            for(int k=0;k<14;k++){
                var r=Rad(k*Tau/14);
                Jet(m,k);
                for(int j=0;j<6;j++){
                    moving.Oval(r*m.Range(3.4f,5.6f)+up*m.Range(.5f,4.02f),Vector3.one*m.Range(.039f,.12f),C(Bud[i]),3,5,3);
                }
            }
            for(int k=0;k<veils;k++){
                for(int j=0;j<strands;j++){
                    var v=Channels.paths[k].Bed(1,2f*j/(strands-1)-1);
                    int slot=k*strands+j;
                    springs[slot]=v;drops[slot]=m.Range(24,41);
                    Fall(m,k,j);
                }
            }
        }else{
            for(int k=0;k<7;k++)StarPost(m,o,k);
            var h=up*6.8f;
            moving.Oval(h,Vector3.one*1.79f,C(0xffcd74),3,20,14);
            for(int j=0;j<4;j++){
                var d=Rad(j*1.07f);
                moving.Hoop(h,d,Vector3.Slerp(up,Vector3.Cross(d,up),j*.26f),3.74f+j*.53f,j==1?.14f:.085f,j==1?stone:gold,1,56);
                moving.Oval(h+d*(3.74f+j*.53f),Vector3.one*.46f,C(Bud[i]),Fire);
            }
            Daybreak(m,moving,o);
        }
    }
    static void LowGrass(ForestMesh m,int i){
        // Let windflowers rise from short patches with bare gaps, keeping
        // the approach and the circular stone dais clear.
        for(int j=0;j<1350;j++){
            float a=j*2.39996f;
            var q=Rad(a)*(Mathf.Sqrt(m.Range(.006f,.93f))*Rim(a,i));
            if((q-z*5).sqrMagnitude<39 || (q.z<4 && Mathf.Abs(q.x-1.29f*Mathf.Sin(q.z*.22f))<1.24f))continue;
            if(i==2 && InChannel(q,.18f))continue;
            float vigor=Mathf.PerlinNoise(q.x*.28f+26,q.z*.28f+37);
            if(vigor<.36f)continue;
            var green=Color.Lerp(C(0x397350),C(Meadow[i]),vigor*.96f);
            for(int k=0;k<6;k++){
                var d=Rad(k*2.4f+a);
                var b=q+d*m.Range(.02f,.23f);
                b.y=Height(b,i)-.031f;
                float h=m.Range(.11f,.38f)*vigor;
                m.BankLeaf(b,(up+d*m.Range(.43f,1.07f))*h,Vector3.Cross(d,up)*(.006f+h*.043f),green*m.Range(.85f,1.22f),2,true);
            }
        }
    }
    void Build(int i){
        var shape=new ForestMesh(377+i).TrackHulls();
        var motion=new ForestMesh(97+i,Detail.Close);
        Shape(shape,i);Garden(shape,i);Landmark(shape,motion,i);LowGrass(shape,i);
        land[i]=shape.Place(Names[i],paint,Places[i]);
        if(i==3)motion.SolidSkin(0,ForestMesh.Skin.Structure,.041f);
        mobile[i]=motion.Place("Breeze",paint,Places[i]+5*z,i!=1);
        mobile[i].SetParent(land[i],true);
        var state=new MaterialPropertyBlock();
        Finish(state,land[i],i,false);
        Finish(state,mobile[i],i,true);
        if(i!=1){
            var gauge=WaterBody.Gauge(land[i]);
            instruments[i]=new WaterBody(mobile[i],gauge,i==0?3.34f:i==2?12.6f:13,
                IslandContact.MovingLayer);
        }
        seen[i]=float.NegativeInfinity;
    }
    public void Step(Vector3 p,float t,Vector3? guest=null){
        bool sync=false;
        for(int i=0;i<Places.Length;i++){
            var center=Center(i,p);
            bool visible=p.y>48 && (p-center).sqrMagnitude<425*425;
            if(visible && !land[i]){
                if(!paint)paint=new Material(Resources.Load<Shader>("Haven"));
                Build(i);sync=true;
            }
            if(!land[i])continue;
            if(land[i].gameObject.activeSelf!=visible){land[i].gameObject.SetActive(visible);sync=true;}
            if(!visible){seen[i]=float.NegativeInfinity;continue;}
            if(land[i].position!=center){land[i].position=center;seen[i]=float.NegativeInfinity;sync=true;}
            float angle=response[i].Evaluate(i,t,out _);
            mobile[i].localRotation=i==0?Quaternion.Euler(0,0,angle+Mathf.Sin(t*2.9f)):
                Quaternion.Euler(0,t*(i==1?6:11)+130+angle,0);
            mobile[i].localPosition=z*5+up*(i==0?6.53f:i==2?.35f+.32f*Mathf.Sin(t):.32f*Mathf.Sin(t));
            if(instruments[i]!=null){
                // An instrument is one assembly. Stop all its parts at the
                // same angle, including when the echo accelerates its return.
                float dt=t-seen[i];
                bool near=(p-center).sqrMagnitude<29*29 ||
                    guest.HasValue && (guest.Value-center).sqrMagnitude<29*29;
                if(!near || float.IsInfinity(dt))instruments[i].Reset();
                else instruments[i].Float(p,guest,Mathf.Clamp(dt,0,.1f),2,0);
                seen[i]=t;
                sync|=near;
            }
        }
        if(sync)Physics.SyncTransforms();
        if(paint){
            // Give each stop its own echo, even with two visitors.
            Vector4 ages=default,lift=default;
            for(int i=0;i<Places.Length;i++){
                ages[i]=response[i].Age(t);
                lift[i]=response[i].Pulse(t);
            }
            paint.SetFloat("_T",t);paint.SetVector("_Ages",ages);paint.SetVector("_Lift",lift);
        }
    }
    public void Dispose(){
        foreach(var a in land)IslandResources.FreeMeshes(a,true);
        IslandResources.Free(paint);
    }
}
