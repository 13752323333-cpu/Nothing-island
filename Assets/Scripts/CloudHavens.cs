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
public sealed class CloudHavens : IDisposable {
    public static readonly string[] Names={"听风台","绯花屿","落泉岛","星轨庭"};
    public static readonly string[] Themes={"自由","欢喜","平静","向往"};
    public static readonly Vector3[] Places={
        new Vector3(62,202,61),new Vector3(-124,209,117),new Vector3(213,201,-94),new Vector3(-67,245,-251)
    };
    public static readonly float[] Radius={27,36,31,34};
    static readonly int[] Meadow={0x75ba79,0x7dbc91,0x54ac9d,0x657eab};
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
    int tuned=-1;
    float chime=-100;
    readonly Vector3[] petals=new Vector3[164];
    Vector3 reed,heardAt;
    Quaternion heardTurn;
    int heard=-1;
    // Read the resolved transform after collision handling. A blocked bell
    // or gear does not keep sounding just because its target is moving.
    internal void ListenToShrine(IslandSound audio,int i,Vector3 feet){
        if(i<0 || !mobile[i] || !mobile[i].gameObject.activeInHierarchy){heard=-1;return;}
        var part=mobile[i];
        var turn=part.localRotation;
        var pos=part.localPosition;
        bool moved=heard==i && ((pos-heardAt).sqrMagnitude>.0000001f || Quaternion.Angle(heardTurn,turn)>.01f);
        var previous=heardTurn;
        float rise=pos.y-heardAt.y;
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
            if(rise<-.012f)audio.Play(IslandSound.Fx.Drops,part.TransformPoint(reed),.101f,15,3.94f,1.29f);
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
    public bool Play(Vector3 p,float clock){
        int id=Nearby(p);
        if(id<0 || (Shrine(id,p)-p).sqrMagnitude>64)return false;
        chime=clock;tuned=id;return true;
    }
    static float Height(Vector3 p,int i){
        float radius=Mathf.Sqrt(p.x*p.x+p.z*p.z);
        float rim=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.45f,1,radius/Radius[i]));
        float rise=Mathf.SmoothStep(0,1,Mathf.InverseLerp(11,16,radius));
        return rim*(.98f*Mathf.Sin(p.x*.37f+i)+.61f*Mathf.Cos(p.z*.49f)-.61f)
            +rise*IslandRelief.Humus(p.x,p.z,i);
    }
    static float Rim(float a,int i)=>Radius[i]*(1+.056f*Mathf.Sin(5*a+i)+.071f*Mathf.Sin(3*a)+.039f*Mathf.Cos(7*a));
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
        for(int j=0;j<steps;j++){
            Vector3 Layer(int seg,int k){
                var q=rim[seg%steps];float h=seg*Tau/steps;
                float wobble=1+.06f*Mathf.Cos(9*h+2*k);
                if(k==0)return q;
                if(k==1)return q-up*(1.02f+.48f*Mathf.Sin(13*h));
                if(k==2)return q*(.88f*wobble)-up*(5+1.7f*Mathf.Cos(h*7));
                if(k==3)return q*(.69f*wobble)-up*(12+Mathf.Cos(h*5)*3);
                if(k==4)return q*.31f-up*(19+Mathf.Sin(h*11)*4);
                return -up*(Radius[i]*.97f);
            }
            for(int k=0;k<5;k++){
                var a=Layer(j,k);var b=Layer(j+1,k);var c=Layer(j+1,k+1);var d=Layer(j,k+1);
                var tint=k==0?C(Meadow[i])*.71f:Color.Lerp(slate,ink,k*.19f)*m.Range(.77f,1.2f);
                m.Facet(a,b,d,tint,1,true);
                if(k!=4)m.Facet(b,c,d,tint*.91f,1,true);
            }
            if(j%2==0){
                var a=Layer(j,2);
                m.Tube(a-up*m.Range(4,15),a+up*2,.05f,m.Range(.7f,2.6f),slate,6,1);
            }
            for(int v=0;v<3;v++){
                var q=rim[j]+Rad(j*Tau/steps)*.13f;
                float len=m.Range(1.3f,8.4f);
                var end=q-up*len+Rad(j*.35f+v)*.8f;
                m.Tube(q,end,.066f,.012f,C(0x3c856e),4,2,false);
                for(int k=0;k<8;k++){
                    var u=Vector3.Lerp(q,end,k/8f);
                    var d=Rad(k*2.39f);
                    m.BankLeaf(u,d*.41f-up*.79f,Vector3.Cross(up,d)*.11f,C(Meadow[i])*m.Range(.74f,1.18f),2);
                }
            }
        }
    }
    static void Garden(ForestMesh m,int i){
        for(int j=0;j<655;j++){
            float a=j*2.39996f;
            var q=Rad(a)*(Mathf.Sqrt(m.Range(.016f,.96f))*Rim(a,i));
            if((q-z*5).magnitude<7 || Mathf.Abs(q.x-1.3f*Mathf.Sin(q.z*.22f))<2.75f)continue;
            q.y=Height(q,i)-.092f;
            float h=m.Range(.28f,1.07f);
            for(int k=0;k<8;k++){
                var d=Rad(k*2.4f+a);
                var b=q+d*m.Range(.1f,1.11f);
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
            Disk(6.62f,6.82f,7,gold);
            m.Tube(o+up*6.8f,o+up*9.84f,7,.62f,slate,16,1,false);
            m.Tube(o+up*9.8f,o+up*13,.57f,.032f,gold,8,3,false);
            // The bell turns on the pin at the roof, leaving its mouth
            // free to sway without pulling the neck through the tiles.
            m.Tube(o+up*6.36f,o+up*6.7f,.238f,.319f,ink,12,1,false);
            m.SolidSkin(structure,ForestMesh.Skin.Structure,.047f);
            moving.Tube(-up*2.58f,Vector3.zero,1.33f,.46f,gold,24,1,false);
            moving.Hoop(-up*2.53f,x,z,1.34f,.11f,stone,3);
            moving.Hoop(-up*1.83f,x,z,1.09f,.042f,slate,1);
            moving.Hoop(-up*1.71f,x,z,1.052f,.023f,stone,3);
            moving.Tube(-up*2.57f,-up*2.88f,.083f,.065f,ink,10,1,false);
            moving.Oval(-up*2.88f,Vector3.one*.35f,C(Bud[i]),3);
            moving.SolidSkin(0,ForestMesh.Skin.Structure,.037f);
        }else if(i==1){
            firstBough=m.CollisionFaces;
            for(int k=0;k<8;k++){
                float a=k*Tau/8+.4f;
                var foot=o+Rad(a)*m.Range(8,14);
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
                    m.Crown(b,new Vector3(2.87f,1.98f,2.93f),Color.Lerp(C(0xe56588),C(0xffdec9),m.Range(.13f,.96f)),13,2);
                    for(int f=0;f<46;f++){
                        var basePoint=b+Rad(f*2.4f)*m.Range(1.55f,3.1f)+up*m.Range(-1.42f,1.52f);
                        var tint=Color.Lerp(C(0xd65479),C(0xffedda),m.Range(.11f,.99f));
                        for(int j2=0;j2<5;j2++){
                            var d=Rad(j2*Tau/5+f);
                            var w=Vector3.Cross(d,up)*.27f;
                            m.BankLeaf(basePoint,d*.6f-up*.27f,w,tint,2);
                        }
                    }
                }
            }
            for(int k=0;k<petals.Length;k++){
                var v=Rad(k*2.4f)*m.Range(1,11)+up*m.Range(.75f,9.3f);
                petals[k]=v;
                moving.BankLeaf(v,x*.16f+z*.11f+up*.07f,Rad(k*.13f)*.065f,C(Bud[i]),3);
            }
        }else if(i==2){
            Disk(.14f,.82f,3.47f,slate);Disk(.82f,.87f,3.13f,C(0x5fe2ec),4);
            for(int j=0;j<15;j++){
                var v=Rad(j*2.4f)*m.Range(.3f,2.62f)+up*.86f;
                if(j==0)reed=v;
                float h=m.Range(2,9);var d=v+Rad(j*2.4f)*1.36f+up*h;
                // The reeds telescope into brass sockets below the waterline.
                moving.Tube(v-up*.737f,v,.438f,.482f,slate,10,1,false);
                moving.Hoop(v,x,z,.503f,.055f,gold,1,22);
                moving.Tube(v,d,.53f,.35f,C(0x2ab1bc),5,1,false);
                moving.Tube(Vector3.Lerp(v,d,.83f),Vector3.Lerp(v,d,.86f),.405f,.406f,gold,5,3,false);
                moving.Tube(d,d+up*1.7f,.36f,.004f,C(Bud[i]),5,3,false);
            }
            moving.SolidSkin(0,ForestMesh.Skin.Structure,.047f);
            for(int k=0;k<14;k++){
                var r=Rad(k*Tau/14);
                var u=o+up*.86f+r*2.91f;
                m.StemArc(u,u+up*7+r*2.44f,o+r*5.31f,.063f,.028f,C(Bud[i]),6,4,false);
                for(int j=0;j<6;j++){
                    moving.Oval(r*m.Range(3.4f,5.6f)+up*m.Range(.5f,4.02f),Vector3.one*m.Range(.039f,.12f),C(Bud[i]),3,5,3);
                }
            }
            for(int k=0;k<veils;k++){
                float a=k*1.53f;
                for(int j=0;j<strands;j++){
                    var v=Rad(a+.012f*j)*(Rim(a+.012f*j,i)+.48f);
                    v.y=Height(v,i);
                    int slot=k*strands+j;
                    springs[slot]=v;drops[slot]=m.Range(24,41);
                    m.Tube(v-up*drops[slot],v,.12f,.42f,j%3==0?C(0xadeef5):C(0x55beeb),5,4,false);
                }
            }
        }else{
            for(int k=0;k<7;k++){
                var v=o+Rad(.31f+k*Tau/7)*6.41f;
                m.Tube(v,v+up*3,.5f,.28f,slate,7,1);
                m.Oval(v+up*3.4f,new Vector3(.36f,.82f,.36f),gold,3,solid:true);
            }
            var h=up*6.8f;
            moving.Oval(h,Vector3.one*1.79f,C(0xffcd74),3,20,14);
            for(int j=0;j<4;j++){
                var d=Rad(j*1.07f);
                moving.Hoop(h,d,Vector3.Slerp(up,Vector3.Cross(d,up),j*.26f),3.74f+j*.53f,j==1?.14f:.085f,j==1?stone:gold,1,56);
                moving.Oval(h+d*(3.74f+j*.53f),Vector3.one*.46f,C(Bud[i]),3);
            }
        }
    }
    static void LowGrass(ForestMesh m,int i){
        // Let windflowers rise from short patches with bare gaps, keeping
        // the approach and the circular stone dais clear.
        for(int j=0;j<1350;j++){
            float a=j*2.39996f;
            var q=Rad(a)*(Mathf.Sqrt(m.Range(.006f,.93f))*Rim(a,i));
            if((q-z*5).sqrMagnitude<39 || (q.z<4 && Mathf.Abs(q.x-1.29f*Mathf.Sin(q.z*.22f))<1.24f))continue;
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
            float echo=i==tuned?Mathf.Exp(-Mathf.Max(0,t-chime)*.53f):0;
            mobile[i].localRotation=i==0?Quaternion.Euler(0,0,(1+4*echo)*Mathf.Sin(t*2.9f)):
                Quaternion.Euler(0,t*(i==1?6:11)+130*(1-echo),0);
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
        if(paint){paint.SetFloat("_T",t);paint.SetVector("_Call",tuned<0?Vector4.zero:
            new Vector4(Places[tuned].x,Places[tuned].y,Places[tuned].z+5,chime));}
    }
    public void Dispose(){
        foreach(var a in land)IslandResources.FreeMeshes(a,true);
        IslandResources.Free(paint);
    }
}
