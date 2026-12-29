using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;

// The static landmark and the playable instrument share the same pivot.
// Fine carving and soft petals never add blockers on the approach.
public sealed partial class CloudHavens {
    const int Bronze=7,Silk=8,Fire=9,Enamel=10,Stream=11;
    static readonly Color bronze=C(0xb67538),teal=C(0x187f85),cream=C(0xffedc4);

    static void FluteRoof(ForestMesh m,Vector3 o){
        const int panels=8, tiles=6;
        Vector3 Tile(int side,float u,float span){
            float a=side*Tau/panels+PI/8;
            var p=Vector3.Lerp(Rad(a),Rad(a+Tau/panels),u);
            float hip=Pow(Abs(2*u-1),3);
            float r=.53f+span*7.47f;
            float high=7.28f+4.76f*(1-span)*(1-span)+hip*Pow(span,3)*1.57f;
            return o+p*r+up*high;
        }
        for(int j=0;j<panels;j++){
            for(int k=0;k<5;k++){
                float t=k*.2f,v=t+.2f;
                for(int i=0;i<tiles;i++){
                    float a=(float)i/tiles,b=(i+1f)/tiles;
                    var u=Tile(j,a,t);var w=Tile(j,b,t);
                    var p=Tile(j,a,v);var q=Tile(j,b,v);
                    var tint=Color.Lerp(ink,teal,.33f+.45f*v)*(i%2==0?1:.86f);
                    m.Quad(u,w,q,p,tint,12,true);
                    m.Tube(u,p,i==0?.153f:.073f,i==0?.169f:.081f,i==0?gold:teal,5,i==0?Bronze:12,false);
                    if(k==4){
                        m.Quad(p,q,q-up*.29f,p-up*.29f,bronze,Bronze);
                        var l=o+(p-o-up*(p.y-o.y))*.815f+up*6.63f;
                        var r=o+(q-o-up*(q.y-o.y))*.815f+up*6.63f;
                        m.Quad(p-up*.29f,q-up*.29f,r,l,ink,12);
                        m.Tube(p,q,.112f,.112f,gold,6,Bronze,false);
                        m.Tube(p-up*.26f,q-up*.26f,.067f,.067f,teal,5,Enamel,false);
                    }
                }
            }
            var tip=Tile(j,0,1);
            var d=Rad(j*Tau/panels+PI/8);
            var side=Vector3.Cross(d,up);
            var nose=tip+d*.98f+up*1.23f;
            m.Quill(tip-d*.9f-up*.53f,nose,side*.49f,up*.21f,gold,Bronze);
            var q0=o+d*5.37f;
            m.Tube(q0+up*5.71f,tip-up*.13f,.14f,.114f,teal,6,12,false);
            for(int i=0;i<3;i++){
                var start=q0+up*(5.67f-.34f*i);
                m.Quill(start,tip-up*.25f-d*(.68f+i*.41f),side*.33f,up*.17f,i==1?gold:teal,Bronze);
            }
            // Long pennants reveal the direction of the gust at a distance.
            var hook=tip+d*.18f;
            var socket=hook-up*1.66f;
            m.Tube(hook,socket,.037f,.028f,gold,4,Bronze,false);
            m.Oval(socket,new Vector3(.24f,.49f,.24f),cream,Fire,8,5);
            Streamer(m,socket-up*.45f,side*.28f,d*(.92f+Sin(j)*.26f)-up*(2.97f+.53f*Cos(j)),j%2==0?teal:C(0x3377a8));
            m.Tube(q0+up*.6f,q0+up*.77f,.525f,.518f,gold,8,Bronze,false);
            m.Tube(q0+up*.79f,q0+up*1.39f,.48f,.47f,teal,8,12,false);
            m.Tube(q0+up*1.31f,q0+up*1.39f,.5f,.49f,gold,8,Bronze,false);
        }
        var spire=o+up*11.9f;
        m.Tube(spire,spire+up*.89f,.86f,.19f,bronze,10,Bronze);
        m.Hoop(spire+up*1.85f,x,up,1.27f,.097f,gold,Bronze,30);
        m.Tube(spire+up*.57f,spire+up*1.77f,.12f,.09f,gold,6,Bronze,false);
        m.Oval(spire+up*1.85f,Vector3.one*.42f,cream,Fire,10,6);
        m.Tube(spire+up*3.03f,spire+up*4.48f,.21f,.016f,gold,6,Bronze,false);
    }

    static void Streamer(ForestMesh m,Vector3 root,Vector3 side,Vector3 drop,Color dye){
        Vector3 Point(float f,float s)=>root+drop*f+side*((1-.21f*f)*s+.65f*Sin(f*7)*f);
        for(int k=0;k<8;k++){
            float a=k/8f,b=a+.125f;
            m.Quad(Point(a,-1),Point(a,1),Point(b,1),Point(b,-1),
                k==6?cream:dye,Silk);
        }
    }

    static void Bell(ForestMesh m){
        // A flared bell with a dark, open bore and a visible clapper.
        var profile=new Vector2[]{
            new(.17f,0),new(.28f,.37f),new(.85f,.74f),new(.98f,1.17f),
            new(1.02f,1.79f),new(1.17f,2.24f),new(1.39f,2.44f),new(1.41f,2.57f),
            new(1.26f,2.57f),new(.95f,2.21f),new(.82f,1.18f),new(.01f,.8f)
        };
        for(int i=0;i<28;i++){
            float a=i*Tau/28,b=(i+1)*Tau/28;
            Vector3 P(int k,float t)=>Rad(t)*profile[k].x-up*profile[k].y;
            for(int k=0;k<profile.Length-1;k++){
                var color=k>7?ink:k==3?teal:k==6 || k==7?gold:bronze;
                m.Quad(P(k,a),P(k,b),P(k+1,b),P(k+1,a),color,Bronze);
            }
        }
        m.Hoop(-up*2.51f,x,z,1.412f,.062f,cream,Fire);
        m.Hoop(-up*1.13f,x,z,.98f,.055f,gold,Bronze);
        m.Hoop(-up*1.81f,x,z,1.033f,.047f,gold,Bronze);
        for(int i=0;i<14;i++){
            var d=Rad(i*Tau/14);
            m.Quill(d*1.04f-up*1.72f,d*1.01f-up*1.17f,Vector3.Cross(d,up)*.17f,d*.091f,cream,Fire);
        }
        m.Tube(-up*.78f,-up*2.88f,.082f,.067f,bronze,6,Bronze,false);
        m.Oval(-up*2.86f,Vector3.one*.31f,cream,Fire,10,6);
        m.SolidSkin(0,Skin.Structure,.039f);
    }

    // A spoon-shaped petal folds inward along the vein and curls back
    // at the outer edge. Both halves share their spine and bend weights.
    static void Spoon(ForestMesh m,Vector3 o,Vector3 d,float length,float width,float rise,
                      Color root,Color tip,int kind){
        var side=Vector3.Cross(d,up);
        Vector3 Petal(float t,int s){
            float f=Sin(t*PI);
            float rolled=.19f*Abs(s)*width*f;
            float lift=rise*(t+.23f*f)-.13f*length*Sin(t*PI*1.4f)+rolled;
            float span=(.023f+f*(.58f+.74f*t))*width;
            return o+d*(length*t)+side*(s*span)+up*lift;
        }
        for(int j=0;j<8;j++){
            float a=j*.125f,b=a+.125f;
            var tint=Color.Lerp(root,tip,SmoothStep(0,1,a+.06f));
            for(int s=-1;s<=1;s+=2)
                m.HavenPanel(Petal(a,0),Petal(a,s),Petal(b,s),Petal(b,0),
                    tint*(s==1?1:.94f),kind,a,b);
        }
    }

    static void BlossomShade(ForestMesh m,ForestMesh mobile,Vector3 o){
        var baseAt=up*4.89f;
        var dark=C(0xc84264);var pale=C(0xffe5be);
        for(int k=0;k<10;k++){
            var d=Rad(Tau*k/10);
            var start=baseAt+d*.33f;
            Spoon(mobile,start,d,5.07f,1.41f,1.98f,dark,C(0xffadb4),13);
            var u=Rad(Tau*(k+.53f)/10);
            Spoon(mobile,baseAt+u*.28f+up*.25f,u,3.91f,1.31f,3.68f,C(0xef7a79),pale,13);
            Spoon(mobile,baseAt+d*.42f-up*.19f,d,2.64f,.793f,.34f,C(0xee8094),pale,13);
            var bud=baseAt+d*1.8f+up*3.75f;
            mobile.Tube(baseAt+d*.53f,bud,.053f,.032f,gold,4,Bronze,false);
            mobile.Oval(bud,new Vector3(.124f,.32f,.124f),cream,Fire,6,4);
            var peg=start-up*.12f;
            var bead=peg+d*.57f-up*(k%2==0?.61f:1.13f);
            mobile.Tube(peg,bead,.032f,.019f,bronze,4,Bronze,false);
            mobile.Oval(bead,new Vector3(.114f,.211f,.114f),cream,Fire,6,4);
        }
        mobile.Hoop(baseAt-up*.25f,x,z,.97f,.057f,gold,Bronze,30);
        mobile.Oval(baseAt-up*.24f,new Vector3(.89f,.64f,.89f),C(0xffc76e),Fire,10,6);
        // A canopy of two bowed branches. Keep the central garden clear.
        for(int s=-1;s<=1;s+=2){
            var start=o+x*(s*8.74f)+z*8.41f;
            var crown=o+up*11.4f+z*3.37f;
            var elbow=start+up*12.9f;
            m.StemArc(start-up,elbow,crown,.68f,.18f,C(0x754354),8,5,true);
            m.StemArc(start-x*s*.23f,elbow-x*s*.45f,crown-up*.26f,.153f,.084f,C(0xb37068),6,Bronze,false);
            for(int k=1;k<=7;k++){
                float u=k/8f;
                var p=Vector3.Lerp(Vector3.Lerp(start-up,elbow,u),Vector3.Lerp(elbow,crown,u),u);
                var b=p+Rad(k*.74f)*1.48f+up*(1.03f+.65f*Sin(k));
                m.Tube(p,b,.17f,.047f,C(0x624053),5,5,false);
                m.Crown(b,new Vector3(1.71f,.75f,1.79f),Color.Lerp(dark,pale,k*.119f),9,2);
                for(int n=0;n<16;n++){
                    var at=b+Rad(n*2.4f+u)*(1.14f+.33f*Sin(4*n))+up*(.53f*Cos(3.3f*n));
                    var d=Rad(n*2.4f+u);
                    for(int j=0;j<4;j++){
                        var dir=Rad(j*PI*.5f+u);
                        m.BankLeaf(at,dir*.39f-d*.09f-up*.2f,Vector3.Cross(dir,up)*.205f,
                            Color.Lerp(dark,pale,.5f+.4f*Sin(n)),2);
                    }
                }
                if(k<2)continue;
                var e=b-up*(1.96f+.29f*k);
                m.Tube(b,e,.032f,.019f,bronze,4,Bronze,false);
                for(int j=0;j<9;j++){
                    var basePoint=Vector3.Lerp(b,e,.12f*j);
                    var dir=Rad(2.4f*j);
                    m.Quill(basePoint,basePoint+dir*.47f-up*.69f,Vector3.Cross(dir,up)*.24f,
                        up*.095f,Color.Lerp(dark,pale,j*.114f),2);
                }
                m.Oval(e,new Vector3(.129f,.205f,.129f),cream,Fire,6,4);
            }
        }
    }

    static void LotusBowl(ForestMesh m,Vector3 o){
        // Four fluted spillways between the moving reeds and the rim.
        for(int k=0;k<18;k++){
            var d=Rad(Tau*k/18);var side=Vector3.Cross(d,up);
            Spoon(m,o+d*2.89f+up*.45f,d,1.42f,.66f,k%2==0?.83f:.47f,
                C(0x1e9695),C(0xacebd4),Enamel);
            var socket=o+d*3.48f+up*.67f;
            m.Quill(socket-up*.38f,socket+up*.39f,side*.22f,d*.14f,gold,Bronze);
        }
        m.Hoop(o+up*.77f,x,z,3.48f,.081f,gold,Bronze,48);
        m.Hoop(o+up*.86f,x,z,3.19f,.064f,cream,Fire,48);
        m.Hoop(o+up*.91f,x,z,3.08f,.035f,C(0xacffeb),Fire,48);
    }
    // A parabolic jet carries its own arc length. Flow moves from each
    // nozzle to the catch basin, including on the rising half of the arc.
    static void Jet(ForestMesh m,int k){
        var d=Rad(k*Tau/14);
        var side=Vector3.Cross(d,up);
        var start=z*5+up*1.05f+d*3.27f;
        float lift=1.71f+.53f*Cos(k*2.3f);
        var end=z*5+d*5.08f+up*.146f;
        Vector3 Path(float t)=>Vector3.Lerp(start,end,t)+up*(4*t*(1-t)*lift);
        Vector3 Lip(float t,int j){
            var dir=end-start+up*(4*(1-2*t)*lift);
            var radial=Vector3.Cross(side,dir).normalized;
            var edge=radial*Cos(Tau*j/5)+side*Sin(Tau*j/5);
            return Path(t)+edge*(.084f-.047f*t);
        }
        m.Tube(start-up*.42f,start,.144f,.109f,bronze,7,Bronze,false);
        float stretch=0;
        for(int n=0;n<20;n++){
            float a=n*.05f,b=a+.05f;
            float next=stretch+(Path(a)-Path(b)).magnitude;
            for(int j=0;j<5;j++)
                m.HavenPanel(Lip(a,j),Lip(a,j+1),Lip(b,j+1),Lip(b,j),C(0x92e7f2),Stream,-stretch,-next);
            stretch=next;
        }
        for(int j=0;j<5;j++){
            var p=end+Rad(Tau*j/5)*.14f;
            m.Oval(p,new Vector3(.102f,.13f+.06f*Sin(k+j),.101f),cream,4,5,3);
        }
    }
    static void Moat(ForestMesh m,Vector3 o){
        const int n=84;
        Vector3 Ring(int j,float r)=>o+Rad(Tau*j/n)*r+up*.15f;
        for(int j=0;j<n;j++)m.HavenPanel(Ring(j,4.39f),Ring(j+1,4.39f),
            Ring(j+1,5.46f),Ring(j,5.46f),C(0x44cdd2),Stream,0,-.99f,true);
        m.Hoop(o+up*.16f,x,z,4.39f,.042f,bronze,Bronze,n);
        m.Hoop(o+up*.16f,x,z,5.46f,.035f,gold,Bronze,n);
    }
    readonly struct Spillway {
        internal readonly Vector3 side,brink;
        readonly Vector3 direction,start,axis;
        readonly int number;
        readonly float scale;
        public Spillway(int k){
            number=k;
            float angle=k*1.53f+.072f;
            direction=Rad(angle);side=Vector3.Cross(direction,up);
            start=z*5+direction*5.26f;
            brink=direction*(Rim(angle,2)+.34f);
            axis=brink-start;
            scale=1/Vector3.Dot(axis,direction);
        }
        float Bend(float u)=>Sin(u*PI)*(number==3?4.28f:1.38f*Sin(5.4f*u+number));
        static float Breadth(float u)=>.47f+.93f*u;
        internal static float Level(float u)=>.135f-.24f*u-1.37f*u*u;
        internal Vector3 Bed(float u,float bank)=>
            start+axis*u+side*(Bend(u)+bank*Breadth(u))+up*Level(u);
        internal float Distance(Vector3 p,out float u){
            u=Vector3.Dot(p-start,direction)*scale;
            if(u<0 || u>1.19f)return float.PositiveInfinity;
            return Abs(Vector3.Dot(p-start-axis*u,side)-Bend(u))-Breadth(u);
        }
    }
    static class Channels {
        internal static readonly Spillway[] paths={
            new Spillway(0),new Spillway(1),new Spillway(2),new Spillway(3)
        };
    }
    static bool InChannel(Vector3 p,float margin){
        foreach(var path in Channels.paths)if(path.Distance(p,out _)<margin)return true;
        return false;
    }
    // Carve the soil under the same gently descending line that drives
    // the water, including the steep ground at the brink.
    static float BankHeight(Vector3 p,float soil){
        foreach(var path in Channels.paths){
            float bank=path.Distance(p,out float u);
            if(bank>4.71f)continue;
            float weight=1-SmoothStep(0,1,InverseLerp(1.19f,4.71f,bank));
            return Lerp(soil,Spillway.Level(u)-.135f,weight);
        }
        return soil;
    }
    internal static Vector3 WaterLine(int path,float t)=>Channels.paths[path].Bed(t,0);
    int firstChannel,lastChannel;
    void Waterways(ForestMesh m,Vector3 o){
        firstChannel=m.CollisionFaces;
        Moat(m,o);
        for(int k=0;k<veils;k++){
            var way=Channels.paths[k];var brink=way.brink;
            var side=way.side;var d=Vector3.Cross(up,side);
            Vector3 Bed(float f,float bank)=>way.Bed(f,bank);
            int n=CeilToInt((o-brink).magnitude*1.65f);
            for(int j=0;j<n;j++){
                float a=(float)j/n,b=(j+1f)/n;
                var p=Bed(a,-1);var q=Bed(a,1);var r=Bed(b,1);var s=Bed(b,-1);
                m.HavenPanel(p,q,r,s,C(0x41bfd3),Stream,-j*.67f,-(j+1)*.67f,true);
                for(int sign=-1;sign<=1;sign+=2){
                    var u=sign==1?q:p;var v=sign==1?r:s;
                    m.Quad(u,v,v-up*.34f,u-up*.34f,teal,Stream);
                    if(j%2==1){
                        var edge=u+side*(sign*.159f);
                        float size=.22f+.13f*Sin(j*3.78f+k);
                        m.Oval(edge-up*.09f,new Vector3(size,.172f,.419f),slate,1,6,4);
                        if(j%4==1)m.Quill(edge,edge+side*(.32f*sign)+up*.44f,d*.19f,up*.11f,
                            C(0x6fb96c),2);
                    }
                }
            }
            for(int j=0;j<11;j++){
                var q=Bed(.991f,j*.2f-1);
                m.Oval(q,new Vector3(.26f,.16f,.35f),C(0xd5fffc),4,6,4);
            }
        }
        lastChannel=m.CollisionFaces;
    }
    void Fall(ForestMesh m,int stream,int strand){
        float a=stream*1.53f+.072f;
        int slot=stream*strands+strand;
        var q=springs[slot];
        var outwards=Rad(a);
        var left=Vector3.Cross(outwards,up);
        float length=drops[slot];
        var dye=Color.Lerp(C(0x37acda),C(0xd8fff4),.41f+.32f*Sin(a*197));
        Vector3 Lip(float u,float sign){
            float reach=.71f*(1-Exp(-u*18))+.41f*Sin(6*u+a)*u;
            var drift=left*(u*Sin(3*u+strand*.91f)*.66f);
            return q+outwards*reach-up*(length*u)+drift+left*(.292f-.15f*u)*sign;
        }
        for(int j=0;j<13;j++){
            float u=j/13f,v=(j+1)/13f;
            m.HavenPanel(Lip(u,-1),Lip(u,1),Lip(v,1),Lip(v,-1),dye,Stream,-u*length,-v*length);
        }
        if(strand%3==0){
            for(int j=0;j<16;j++){
                var p=Lip((j+1f)/16,.33f)+outwards*(.43f+.32f*Cos(j*2.51f+strand));
                m.Oval(p,new Vector3(.077f,.23f,.077f),C(0xe3ffff),4,5,3);
            }
        }
    }

    static void Daybreak(ForestMesh m,ForestMesh mobile,Vector3 o){
        // A pierced crescent with two real edges and a continuous reveal.
        // Set it behind the moving rings, outside their entire swept volume.
        var baseAt=o+z*8.57f;
        var hub=baseAt+up*8.63f;
        Vector3 Point(float t,float w,float front){
            float a=Lerp(-1.75f,2.09f,t);
            float swell=Pow(Max(0,Sin(t*PI)),.83f);
            float r=8.67f-w*(.06f+2.51f*swell);
            return hub+(up*Sin(a)-x*Cos(a))*r+z*front*(.061f+.51f*swell);
        }
        for(int j=0;j<40;j++){
            float a=j*.025f,b=(j+1)*.025f;
            for(int i=-1;i<=1;i+=2){
                m.Quad(Point(a,0,i),Point(b,0,i),Point(b,1,i),Point(a,1,i),i==1?ink:slate,12,true);
                float r=i==1?0:1;
                m.Quad(Point(a,r,-1),Point(a,r,1),Point(b,r,1),Point(b,r,-1),bronze,Bronze,true);
                m.Tube(Point(a,r,-1),Point(b,r,-1),.088f,.088f,i==1?gold:cream,5,i==1?Bronze:Fire,false);
            }
            if(j<3 || j>36 || j%3!=0)continue;
            var p=Point(a,.14f,-1);
            var q=Point(a,.85f,-1);
            m.Quill(p,q,(Point(b,.5f,-1)-Point(a,.5f,-1))*.47f,-z*.14f,j%2==0?gold:C(Bud[3]),Fire);
        }
        m.Tube(baseAt-up*.85f,baseAt+up*.48f,3.31f,2.55f,slate,12,1);
        m.Tube(baseAt+up*.48f,baseAt+up*.55f,2.57f,2.38f,gold,12,Bronze,false);
        var tip=Point(1,.5f,0);
        var star=tip-up*3.8f;
        m.Tube(tip,star,.043f,.031f,gold,4,Bronze,false);
        for(int i=0;i<8;i++){
            var d=x*Cos(i*PI/4)+up*Sin(i*PI/4);
            m.Quill(star,star+d*(i%2==0?1.49f:.73f),Vector3.Cross(d,z)*.24f,-z*.13f,cream,Fire);
        }
        var pole=up*6.8f;
        mobile.Hoop(pole,x,z,1.83f,.049f,bronze,Bronze,32);
        mobile.Hoop(pole,x,up,1.83f,.057f,gold,Bronze,32);
        for(int j=0;j<16;j++){
            float a=Tau*j/16;
            var d=x*Cos(a)+up*Sin(a);
            var foot=pole+d*1.68f;
            mobile.Quill(foot,foot+d*(j%2==0?1.36f:.77f),Vector3.Cross(d,z)*.23f,-z*.235f,
                j%2==0?cream:gold,Fire);
        }
        for(int j=0;j<4;j++){
            var d=Rad(j*1.07f);
            var q=pole+d*(3.74f+j*.53f);
            if(j==0 || j==3)mobile.Hoop(q,d,Vector3.Cross(up,d),.721f,.054f,gold,Bronze,18);
        }
    }

    static void StarPost(ForestMesh m,Vector3 o,int k){
        var dir=Rad(-PI*.5f+(k+.5f)*Tau/7);
        var across=Vector3.Cross(dir,up);
        var v=o+dir*6.41f;
        float h=2.21f+.64f*(.5f+.5f*Sin(2.45f*k));
        m.Tube(v,v+up*h,.51f,.25f,slate,7,1);
        m.Tube(v+up*.38f,v+up*.52f,.54f,.49f,gold,7,Bronze,false);
        var head=v+up*h;
        m.Tube(head-up*.24f,head,.27f,.51f,bronze,7,Bronze,false);
        m.Hoop(head+up*.66f,across,up,.63f,.057f,gold,Bronze,18);
        m.Oval(head+up*.66f,new Vector3(.26f,.46f,.26f),C(Bud[3]),Fire,8,5,true);
        m.Quill(head+up*1.22f,head+up*1.97f,across*.23f,dir*.177f,gold,Bronze);
    }
}

// UV1 supplies either a bend weight from the attached edge, or the
// longitudinal distance and width of a strip of falling water.
internal sealed partial class ForestMesh {
    internal void HavenPanel(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint,int kind,float from,float to,bool solid=false){
        int first=p.Count;
        Quad(a,b,c,d,tint,kind,solid);
        if(kind==11){
            grain[first]=new Vector2(0,from);grain[first+1]=new Vector2(1,from);
            grain[first+2]=new Vector2(1,to);grain[first+3]=new Vector2(0,to);
        }else{
            grain[first]=grain[first+1]=new Vector2(from,0);
            grain[first+2]=grain[first+3]=new Vector2(to,0);
        }
    }
}
