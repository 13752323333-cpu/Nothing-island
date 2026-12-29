using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using Mark=WispCanvas.Ink;
using Kind=InkEchoes.Kind;
using Echo=InkEchoes.Echo;
using static InkSigns;

// One additional dynamic mesh, including both travellers. It always submits
// before the separate danger/targeting pass. No emitters or lights per cast.
internal sealed partial class InkPainter : System.IDisposable {
    const float Circle=2*PI;
    const int Capacity=5376;
    readonly WispCanvas pen=new WispCanvas("风 · 卷中万象",Capacity,"ScrollInk");
    readonly Vector3[] nodes=new Vector3[48];
    static readonly Vector3 Up=Vector3.up,East=Vector3.right,North=Vector3.forward;
    static readonly Color white=C(0xfff9de),honey=C(0xffaf2a),sun=C(0xff5123),mint=C(0x18ffd5),
        sea=C(0x00acff),blue=C(0x4867f4),violet=C(0x9951ff),pink=C(0xff276a),blush=C(0xff91ba),
        ice=C(0x62e4ff),jade=C(0x41e471),indigo=C(0x5342b0);
    Transform camera;
    Vector3 right,up,eye;
    float time;
    internal int Count=>pen.Count;
    bool Room(int n)=>pen.Count+n<=Capacity;
    internal void Show(bool visible)=>pen.Show(visible);
    public void Dispose()=>pen.Dispose();
#if UNITY_EDITOR
    internal void Validate()=>pen.Check();
#endif

    static float Rise(float u)=>1-(1-u)*(1-u)*(1-u);
    static float Fade(float u,float hold=.43f)=>1-SmoothStep(0,1,InverseLerp(hold,1,u));
    static float Envelope(float u,float attack=.11f,float hold=.48f)=>SmoothStep(0,1,u/attack)*Fade(u,hold);
    static float Noise(int n)=>Repeat(Sin(n*45.19f+3.236f)*341.717f,1);
    static Vector3 Polar(Vector3 x,Vector3 y,float a)=>x*Cos(a)+y*Sin(a);
    static Vector3 Plane(Vector3 dir){
        dir.y=0;return dir.sqrMagnitude>.002f?dir.normalized:North;
    }
    static Vector3 Across(Vector3 axis)=>Vector3.Cross(Up,Plane(axis));
    static Color Pigment(int id)=>C(Tints[id]);
    bool Visible(Vector3 at,float radius){
        var delta=at-eye;
        return delta.sqrMagnitude<72*72 && Vector3.Dot(delta,camera.forward)>-radius;
    }
    void Stamp(Vector3 at,float radius,Color tint,float a,Mark shape=Mark.Glow,float turn=0,float aspect=1)=>
        pen.Mark(at,radius,tint,a,shape,turn,aspect);
    void Flash(Vector3 at,float size,Color tint,float a,float angle=0){
        Stamp(at,size,tint,.62f*a);
        Stamp(at,size*.67f,tint,a,Mark.Star,angle);
        Stamp(at,size*.27f,white,a);
    }
    void Ring(Vector3 at,Vector3 x,Vector3 y,float r,float w,Color c,float a,int steps=32)=>
        pen.Arc(at,x,y,r,0,Circle,w,c,a,0,steps);
    void Petal(Vector3 start,Vector3 delta,Vector3 bend,Vector3 half,Color from,Color to,float a,float phase=0,int steps=7)=>
        pen.Lobe(start,delta,bend,half,from,to,a,phase,steps);
    void Sweep(Vector3 center,Vector3 x,Vector3 y,float r,float start,float span,
        float w,Color c,Color tip,float a,float flare=0,float lift=0,int steps=22){
        for(int i=0;i<=steps;i++){
            float f=i/(float)steps;
            nodes[i]=center+Polar(x,y,start+span*f)*(r+flare*f)+Up*(lift*f);
        }
        pen.Stroke(nodes,steps+1,w,c,tip,a,start);
    }
    void Beam(Vector3 start,Vector3 end,Vector3 bow,float width,Color color,Color tip,float alpha,int segments=8){
        for(int k=0;k<=segments;k++){
            float f=k/(float)segments;
            nodes[k]=start+(end-start)*f+bow*(4*f*(1-f));
        }
        pen.Stroke(nodes,segments+1,width,color,tip,alpha);
    }
    void Rainfall(Vector3 at,float u,Color c,Mark shape,int count,float size,float radius,float lift,float spin=0,float fade=1){
        for(int k=0;k<count;k++){
            float seed=Noise(k+34),v=Clamp01((u-.19f*seed)*1.25f);
            if(v<=0 || v>=1)continue;
            float b=2.4f*k;
            float turn=b+spin*v;
            var offset=Rad(turn)*(radius*(.17f+Rise(v))*(.37f+.62f*Noise(k)));
            offset.y=lift*(v*(.82f+.87f*seed)-v*v*.77f)+.15f*Sin(b*2);
            float a=Envelope(v,.13f,.5f)*fade;
            Stamp(at+offset,size*(.64f+.5f*seed),k%7==0?white:c,a,shape,turn+v*(k%2==0?5:-4),.74f+.27f*Sin(13*v+b));
            if(k%6==0)Stamp(at+offset,size*2,c,a*.52f);
        }
    }

    internal void Draw(Transform lens,float t,Vector3 pos,Spirit actor,InkDuel fight,Spirit partner){
        camera=lens;right=lens.right;up=lens.up;eye=lens.position;time=t;
        pen.Begin(eye,t);
        var hands=actor?.Signs;
        if(fight!=null && fight.Active){
            Enemy(fight);
            if(fight.Retry<=0)Boon(pos+Up,fight.blessings,fight);
        }
        if(hands!=null){
            if(hands.hold.Held)Charge(actor,hands.hold.Fill);
            if(fight==null || !fight.Active)Boon(pos+Up,hands.blessings,null);
            if(hands.Cold>0)Cold(pos+Up,hands.Cold,.41f);
            foreach(var bolt in hands.shots)
                if(bolt.time>.17f && Visible(bolt.at,2) && Room(84))
                    Bolt(bolt.at,bolt.aim,bolt.sign,bolt.force,1.22f-bolt.time);
            Play(hands.echoes);
        }
        if(partner?.Signs!=null && Visible(partner.root.position,5) &&
            (partner.root.position-eye).sqrMagnitude<42*42){
            if(partner.Signs.hold.Held && Room(256))Charge(partner,partner.Signs.hold.Fill);
            Play(partner.Signs.echoes,true);
        }
        pen.Flush();
    }
    void Play(InkEchoes stream,bool guest=false){
        // The newest release always takes priority over old embers.
        for(int i=stream.Count-1;i>=0;i--){
            var e=stream.items[i];
            if(!Visible(e.at,9))continue;
            if(!Room(720)){
                if(Room(3))Flash(e.at,.48f,Pigment(e.sign),Fade(e.Phase));
                continue;
            }
            switch(e.kind){
                case Kind.Cast:
                    if(e.sign==0)Cut(e);
                    else if(e.sign<=InkManual.Bloom)First(e);
                    else Second(e,guest);
                    break;
                case Kind.Strike:Contact(e);break;
                case Kind.Guard:case Kind.Leaf:case Kind.Return:case Kind.Hurt:Deflect(e);break;
                case Kind.Clear:Depart(e);break;
                case Kind.Splash:Droplets(e);break;
                case Kind.Surface:Chips(e);break;
                case Kind.Pair:Flourish(e);break;
                case Kind.Fork:Lightning(e.at,e.at+e.axis*e.span,e.Phase,Fade(e.Phase,.29f));break;
                case Kind.Lesson:Inscription(e);break;
                default:Resonate(e);break;
            }
        }
    }
}

internal sealed partial class WindMotes {
    readonly InkPainter combatInk=new InkPainter();
}
