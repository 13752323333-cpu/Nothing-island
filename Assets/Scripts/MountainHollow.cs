using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;

// A rocky overhang built into the uphill side of the existing soil. Both
// skins and the lip are collidable, the floor is the island's own field.
internal static class MountainHollow {
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    static readonly Color Basalt=C(0x5a6470), Shale=C(0x807668), Moss=C(0x839046), Fern=C(0x386349);
    static readonly int[] Strata={0x596766,0xaa754d,0x697754,0x865b6a,0x964e35,0x4f6084,0x4d706f};
    static readonly int[] Lichen={0x63854d,0xb98732,0x529847,0xa15271,0xb4662c,0x4d7091,0x388672};
    internal static void Shape(ForestMesh m,int shore,int slot,System.Func<float,float,float> floor,MaterialPropertyBlock lamps){
        bool vault=slot==4;
        var stone=Color.Lerp(Basalt,C(Strata[shore]),.62f);
        int id=EchoPassage.Id(shore,slot);
        var vein=EchoMinerals.In(id);
        var gem=vein.bloom;
        var leaf=C(Lichen[shore]);
        int slope=(shore%2==0?1:-1)*(vault?1:-1);
        float seam=shore*.83f;
        // Keep corresponding joints on both sides of a seam identical.
        const int sections=7, ribs=13;
        var inner=new Vector3[sections,ribs+1];
        var outer=new Vector3[sections,ribs+1];
        for(int i=0;i<sections;i++){
            float z=-2.25f+i*(vault?1.4f:1.206f);
            float ground=floor(0,z);
            float breadth=2.12f+.34f*Sin(.86f*i+shore)+.096f*i;
            float lean=.18f*Sin(shore+i*1.3f);
            float high=3.88f+.38f*Sin(i*.92f+3*shore)+(vault?.43f:0);
            for(int j=0;j<=ribs;j++){
                float a=(j-1)*PI/(ribs-2);
                float u=Cos(a),v=Sin(a);
                if(j==0 || j==ribs){u=j==0?1:-1;v=-.63f;}
                var lip=i==sections-1;
                float x=lean+u*breadth+m.Range(-.147f,.147f);
                float y=ground+.56f+v*high+m.Range(-.22f,.22f);
                float edge=z+m.Range(-.17f,.17f)+(lip?.32f*Sin(shore+j*.74f):0);
                float xx=x+u*m.Range(1.9f,3.34f);
                float zz=edge-(lip?m.Range(.45f,1.72f):.42f);
                float yy=Max(y+.83f,ground+v*(high+m.Range(1.4f,3.3f))+.68f);
                // Only bend the exterior strata above the walkway. Preserve
                // the rounded inner shell and the headroom on sloping soil.
                float rise=Max(0,v);
                float cap=vault?rise*rise:rise;
                xx+=cap*slope*(vault?1.44f:.67f);
                yy+=cap*(vault?1.32f+.96f*Sin(seam+i*.65f):.24f+u*slope*1.25f);
                zz+=cap*(vault?-.52f:.53f);
                if(j==0 || j==ribs){
                    y=Min(y,floor(x,edge)-1.05f);
                    yy=floor(xx,zz)-1.42f;
                }
                inner[i,j]=V(x,y,edge);
                outer[i,j]=V(xx,yy,zz);
            }
        }
        Color Rock(float light)=>Color.Lerp(stone,leaf,m.Range(0,.24f))*(light*m.Range(.82f,1.12f));
        void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color pigment){
            m.SailPanel(a,b,c,d,pigment,4);
        }
        for(int i=1;i<sections;i++){
            for(int j=0;j<ribs;j++){
                Face(inner[i-1,j],inner[i-1,j+1],inner[i,j+1],inner[i,j],Rock(.68f+.056f*i));
                Face(outer[i,j],outer[i,j+1],outer[i-1,j+1],outer[i-1,j],Rock(j<3 || j>9?.97f:1.17f));
            }
        }
        for(int j=0;j<ribs;j++){
            int k=sections-1;
            Face(inner[k,j],inner[k,j+1],outer[k,j+1],outer[k,j],Rock(1.16f));
        }
        // Shut the back, then carry the outer shell down into the bank.
        var spine=new Vector3[ribs+1];
        for(int j=0;j<=ribs;j++){
            var a=outer[0,j];
            float z=a.z-4.4f;
            spine[j]=V(a.x*.72f,floor(a.x*.72f,z)-1.25f,z);
            if(j>0)Face(outer[0,j],outer[0,j-1],spine[j-1],spine[j],Rock(1.08f));
        }
        for(int j=0;j<ribs/2;j++)
            Face(inner[0,j],inner[0,ribs-j],inner[0,ribs-j-1],inner[0,j+1],Rock(.62f));
        // Interlock side spurs, crown slabs and fallen flakes. The
        // narrower face looks down the same walkable line as the box.
        for(int side=-1;side<=1;side+=2){
            float mass=side==((slot+shore)%2==0?1:-1)?1:.68f;
            for(int i=0;i<7;i++){
                float x=side*m.Range(3.86f,4.54f);
                float z=-3.3f+1.49f*i;
                float h=(1-Abs(2.5f-i)*.18f)*m.Range(5f,7.66f)*mass;
                m.Outcrop(V(x,floor(x,z)-.23f,z),m.Range(1.45f,1.99f),m.Range(1.93f,2.64f),h,Rock(1.14f),leaf);
            }
            for(int i=0;i<16;i++){
                float x=side*m.Range(2.46f,5.82f);
                float z=inner[6,0].z+m.Range(-.9f,2.10f);
                float r=m.Range(.29f,Min(1.54f,Abs(x)-1.76f));
                m.Outcrop(V(x,floor(x,z)-.12f,z),r,r*m.Range(.91f,1.34f),r*m.Range(.77f,1.97f),Rock(1.19f),leaf);
            }
            for(int i=0;i<9;i++){
                float x=side*m.Range(1.91f,2.15f);
                float z=m.Range(-.79f,inner[6,0].z-.1f);
                float r=m.Range(.18f,.56f);
                m.Outcrop(V(x,floor(x,z)-.07f,z),r,r*1.37f,r*m.Range(.85f,2.62f),Rock(.99f),leaf);
            }
        }
        for(int k=0;k<7;k++){
            float f=1-Abs(3-k)/5f;
            var lip=inner[6,k+3];
            var outwards=outer[6,k+3];
            var at=Vector3.Lerp(lip,outwards,.47f);
            // Recess the crown behind the carved rim on steep banks.
            float recess=1-Abs(3-k)/4f;
            at.z-=recess*.34f;
            m.Outcrop(at,m.Range(.95f,1.57f),m.Range(1.36f,1.97f)*(1-.34f*recess),m.Range(.98f,1.73f)*f,Rock(1.22f),leaf);
        }
        for(int i=0;i<6;i++){
            var summit=outer[i,6];
            m.Outcrop(summit-Y*.74f,m.Range(2.22f,3.23f),2.5f,m.Range(1,2.75f),Rock(1.14f),leaf);
        }
        for(int i=0;i<48;i++){
            int k=4+i%6;
            var tip=Vector3.Lerp(inner[6,k],outer[6,k],m.Range(.04f,.41f));
            tip.x+=m.Range(-.14f,.14f);
            m.BankLeaf(tip,Z*m.Range(.24f,.84f)-Y*m.Range(.28f,.88f),
                X*m.Range(.053f,.184f),Color.Lerp(leaf,Moss,m.Range(.03f,.46f)),6);
        }
        // Moss bunches spring from the stone itself. The hanging stems
        // stay at the outer corners, outside the central sightline.
        for(int j=2;j<=11;j++){
            var root=Vector3.Lerp(outer[6,j],inner[6,j],m.Range(.22f,.88f));
            float reach=(j<5 || j>8)?m.Range(.45f,1.57f):m.Range(.13f,.47f);
            for(int u=0;u<3;u++){
                var p=root+X*m.Range(-.27f,.27f);
                var d=-Y*(m.Range(.14f,.23f)*reach);
                for(int k=0;k<6;k++){
                    var q=p+d+X*(Sin(j+k)*.052f)+Z*.038f;
                    m.Tube(p,q,.021f,.014f,leaf,5,5,false);
                    m.BankLeaf(q,X*(k%2==0?.166f:-.196f)+Z*.117f-Y*.139f,
                        Y*.064f+X*.028f,Color.Lerp(leaf,Moss,m.Range(.1f,.81f)),6);
                    p=q;
                }
            }
        }
        for(int i=0;i<2;i++){
            int sign=i==0?1:-1;
            for(int j=0;j<19;j++){
                float x=sign*m.Range(1.58f,1.93f);
                float z=m.Range(-1.22f,inner[6,1].z+1.45f);
                var p=V(x,floor(x,z)-.034f,z);
                float r=m.Range(.046f,.144f);
                var stem=Y*r*m.Range(1.3f,2.97f)+X*r*sign*.52f;
                m.Tube(p,p+stem,r*.37f,r*.25f,C(0xd09654),7,0,false);
                if(vault){
                    m.EchoShard(p,p+stem*1.33f,r*.84f,gem,9,false);
                }else m.Oval(p+stem,V(r,.48f*r,r),gem,8,9,5);
            }
        }
        // Mineral veins and fungi grow from actual rock seams and the
        // downhill bank, leaving a wide channel between the two markers.
        for(int side=-1;side<=1;side+=2){
            for(int k=0;k<4;k++){
                float z=k==0?inner[6,1].z+1.88f:k==1?inner[6,1].z+.12f:k==2?2.65f:.14f;
                float x=side*(k<2?1.64f:1.48f);
                var root=V(x,floor(x,z)-.052f,z);
                float scale=k==0?1.04f:k==1?.88f:.63f;
                Bouquet(m,root,side,scale,gem,vault,floor);
                if(k==0 || k==3){
                    var lamp=root+Y*(scale*.81f);
                    string key=k==0?(side<0?"_GateA":"_GateB"):(side<0?"_HeartA":"_HeartB");
                    lamps.SetVector(key,new Vector4(lamp.x,lamp.y,lamp.z,1));
                }
            }
            for(int i=0;i<5;i++){
                if((i+shore+side)%3==0)continue;
                int j=side>0?2:11;
                var root=Vector3.Lerp(inner[i,j],inner[i,j-side],m.Range(.07f,.81f));
                var axis=-side*X;
                float r=m.Range(.084f,.158f);
                // Embed a flake along the seam, with a dark lower edge. A
                // small colony grows into the rock instead of hovering over it.
                var shelf=root+axis*.035f;
                m.Outcrop(shelf-Y*r*1.45f,r*2.44f,r*3.27f,r*1.77f,stone*.89f,leaf,false);
                for(int k=-1;k<=1;k++){
                    var start=shelf+Z*k*r*1.18f;
                    var end=start+(axis*(1.72f-Abs(k)*.51f)+Y*m.Range(.54f,1.38f)+Z*k*.36f)*r;
                    if(vault){
                        m.EchoShard(start-Y*r*.59f,end+Y*r*(k==0?1.42f:.54f),r*(k==0?.77f:.52f),gem,9,false);
                    }else{
                        m.Tube(start-Y*r*.41f,end,r*.39f,r*.26f,Shale,6,4,false);
                        float cap=r*(k==0?1.2f:.73f);
                        m.Oval(end,V(cap,.51f*cap,cap*.94f),gem,8,8,4);
                    }
                }
            }
        }
        Portal(m,id,inner,floor,lamps,vein);
        BackLight(m,id,vein);
        lamps.SetVector("_CaveLight",new Vector4(gem.r,gem.g,gem.b,1));
    }
    // Stitch the new carved moulding to the surveyed rock lip. All positions
    // below are in the mouth's own sloping frame; the passage is unchanged.
    static void Portal(ForestMesh m,int id,Vector3[,] rim,System.Func<float,float,float> floor,
                       MaterialPropertyBlock lamps,EchoMinerals vein){
        bool quartz=(id&1)!=0;
        var copper=C(0xcc9952);
        var rimDye=Color.Lerp(vein.wall,Shale,.28f);
        float front=quartz?6.94f:5.93f;
        float ground=floor(0,front);
        var top=V(0,ground+(quartz?5.22f:4.86f),front+1.03f);
        lamps.SetVector("_CrestLamp",new Vector4(top.x,top.y,top.z,front));
        lamps.SetColor("_EchoWarm",vein.ember);

        Vector3 Rim(float a,float lift){
            float t=PI*a;
            float h=quartz?3.29f:3.05f;
            var offset=quartz?Abs(.5f-a)*.81f:.124f*Sin(4*t);
            return V(Cos(t)*(2.48f+lift),ground+1.13f+Sin(t)*(h+lift)+offset,front+.21f*Sin(t));
        }
        int cuts=quartz?12:18;
        for(int i=0;i<cuts;i++){
            float a=(i+.016f)/cuts,b=(i+.984f)/cuts;
            var p=Rim(a,-.14f);var q=Rim(b,-.14f);
            var r=Rim(b,.46f);var s=Rim(a,.46f);
            var tint=rimDye*(1+.16f*Sin(7*i+id));
            m.Quad(p,q,r,s,tint,4);
            var rear=Z*1.56f;
            m.Quad(p,q,q-rear,p-rear,tint*.79f,4);
            m.Quad(r,s,s-rear,r-rear,tint*1.14f,4);
            m.Quad(p,s,s-rear,p-rear,tint*.52f,4);
            m.Quad(q,r,r-rear,q-rear,tint*.68f,4);
            m.Tube(p,q,.038f,.04f,vein.bloom,5,8,false);
            m.Tube(r,s,.057f,.057f,copper,5,1,false);
            var edge=(p+q)*.5f+Z*.038f;
            var outwards=(r+s)*.5f+Z*.05f;
            m.Quill(edge,outwards,(p-q)*.34f,Z*.14f,i%3==0?vein.bloom:copper,i%3==0?8:1);
        }
        // Outer fans grow in pairs through the shoulder seams. Keep the
        // sharper, more exposed points away from head and wing clearance.
        for(int side=-1;side<=1;side+=2){
            var foot=Rim(side==1?0:1,.18f);
            var toe=V(foot.x,floor(foot.x,foot.z)-.82f,foot.z);
            m.Tube(toe,foot,.68f,.39f,rimDye,6,4,false);
            var root=V(side*2.96f,ground+1.84f,front+.11f);
            for(int j=0;j<7;j++){
                float a=-.23f+j*.269f;
                float scale=1.45f+.79f*Cos((j-3)*.64f);
                var radial=Y*Cos(a)+X*side*Sin(a);
                var tip=root+radial*scale+Z*(.21f+.14f*Cos(j));
                if(quartz)m.EchoShard(root,tip,.264f,Color.Lerp(vein.bloom,vein.ember,j*.14f),9,false);
                else{
                    var bend=Vector3.Cross(radial,Z);
                    m.Quill(root,tip,bend*.42f,Z*.23f,Color.Lerp(vein.moss,vein.bloom,j*.109f),6);
                    m.Tube(root+Z*.09f,tip,.03f,.01f,vein.ember,4,8,false);
                }
            }
            var pod=Rim(side==1?.232f:.768f,-.17f)+Z*.18f;
            var drop=pod-Y*(side==1?.63f:.85f);
            m.Tube(pod-Z*.31f,pod,.051f,.05f,copper,5,1,false);
            m.Tube(pod,drop,.03f,.018f,copper,4,1,false);
            if(quartz)m.EchoShard(drop+Y*.15f,drop-Y*.51f,.13f,vein.bloom,8,false);
            else{
                m.BellCap(drop,.27f,vein.bloom,8,true);
                m.Oval(drop-Y*.12f,V(.132f,.23f,.132f),vein.ember,8,6,4);
            }
            // A second line of light strands connects the relief to the box.
            for(int k=0;k<5;k++){
                var u=Vector3.Lerp(rim[k,side==1?4:9],rim[k,side==1?3:10],.51f);
                var v=Vector3.Lerp(rim[k+1,side==1?4:9],rim[k+1,side==1?3:10],.51f);
                Vector3 Inset(Vector3 p)=>p-X*(side*.14f)-Y*.09f;
                m.Tube(u+Y*.31f,Inset(u),.055f,.044f,copper,4,1,false);
                m.Tube(Inset(u),Inset(v),.032f,.032f,vein.bloom,4,8,false);
                if(k==0 || k%2==0){
                    var w=Inset(v)-Y*.41f;
                    m.Tube(Inset(v),w,.032f,.018f,copper,4,1,false);
                    m.Oval(w,V(.099f,.169f,.099f),vein.ember,8,6,4);
                }
            }
        }
        m.Tube(top-Z*2.57f,top,.98f,1.17f,vein.deep,quartz?8:14,4,false);
        m.Tube(top,top+Z*.09f,1.19f,1.11f,copper,quartz?8:14,1,false);
        m.Tube(top+Z*.087f,top+Z*.13f,1.06f,1.032f,vein.deep*.71f,quartz?8:14,4,false);
        _=new EchoRelief(m,id,top+Z*.18f,X*.91f,Y*.94f,Z,true);
        for(int j=-6;j<=6;j++){
            var dir=Y*Cos(j*.24f)+X*Sin(j*.24f);
            m.Quill(top+dir*.96f,top+dir*(j%2==0?1.73f:1.37f),Vector3.Cross(dir,Z)*.22f,
                Z*.16f,j%2==0?vein.bloom:copper,j%2==0?8:1);
        }
    }
    static void BackLight(ForestMesh m,int id,EchoMinerals vein){
        // This opening is a relief behind the chest, outside the swing of
        // the lid. The blades of the iris light up as a visitor steps closer.
        var p=V(0,1.74f,-1.42f);
        var copper=Color.Lerp(C(0xbc8651),vein.ember,.28f);
        bool gem=id%2==1;
        int n=gem?12:24;
        m.Tube(p-Z,p,1.47f,1.39f,vein.deep*.82f,n,4,false);
        for(int i=0;i<n;i++){
            float a=i*2*PI/n,b=(i+1)*2*PI/n;
            var r=X*Cos(a)+Y*Sin(a);
            var s=X*Cos(b)+Y*Sin(b);
            var v=(r+s).normalized;
            var u=Vector3.Cross(v,Z);
            m.Tube(p+r*1.41f,p+s*1.41f,.097f,.097f,copper,5,1,false);
            m.Tube(p+r*.63f+Z*.08f,p+s*.63f+Z*.08f,.034f,.034f,vein.bloom,4,10,false);
            var from=p+v*.46f+Z*.16f;
            var end=p+v*(i%2==0?1.34f:1.12f)+Z*.13f;
            m.Quill(from,end,u*(gem?.281f:.153f),Z*.15f,
                i%2==0?vein.bloom:vein.ember,10);
        }
        m.Quill(p-Y*.44f+Z*.14f,p+Y*.44f+Z*.14f,X*.25f,Z*.19f,vein.bloom,10);
        for(int side=-1;side<=1;side+=2){
            var bottom=p+X*side*1.36f-Y*2.18f;
            m.Tube(bottom,bottom+Y*2.24f,.33f,.163f,vein.wall,6,4,false);
            m.Tube(bottom+Y*1.54f,bottom+Y*1.66f,.27f,.29f,copper,6,1,false);
        }
    }
    static void Bouquet(ForestMesh m,Vector3 root,int side,float scale,Color light,bool vault,System.Func<float,float,float> floor){
        var stem=Color.Lerp(C(0x78412e),light,.34f);
        for(int i=-2;i<=2;i++){
            float height=scale*(1.29f-.36f*Abs(i))*m.Range(.83f,1.18f);
            float r=scale*(.19f-.033f*Abs(i));
            var baseAt=root+Z*(i*.136f*scale)+X*(side*Abs(i)*.073f);
            baseAt.y=floor(baseAt.x,baseAt.z)-.075f;
            var dir=(Y+Z*i*.28f+X*side*m.Range(-.16f,.34f)).normalized;
            var tip=baseAt+dir*height;
            if(vault){
                m.EchoShard(baseAt,tip,r,light,9,false);
            }else{
                m.Tube(baseAt,tip,r*.41f,r*.24f,stem,7,0,false);
                m.BellCap(tip,r*1.47f,light,8,true);
            }
        }
    }
    internal static void Bed(ForestMesh m,int shore,int slot){
        bool cave=slot>=3;
        var leaf=Color.Lerp(Fern,Moss,shore%4*.19f);
        // Weathered rock under all four feet, descending into the hillside.
        m.Tube(-Y*.62f,Y*.036f,1.13f,.92f,Color.Lerp(Basalt,Shale,.57f),11,4,true);
        m.Tube(Y*.036f,Y*.086f,.924f,.87f,Shale,11,4,true);
        for(int i=0;i<32;i++){
            float a=PI*2*i/32;
            var d=Rad(a);
            if(d.z>.48f)continue;
            var p=d*m.Range(.98f,1.20f)-Y*.056f;
            float r=m.Range(.086f,.232f);
            m.Oval(p-Y*r*.31f,V(r*1.37f,r,r),Color.Lerp(Shale,leaf,m.Range(.12f,.82f)),5,8,5);
            for(int n=0;n<4;n++){
                float h=m.Range(.17f,slot==1?.98f:.56f);
                var v=d*m.Range(.15f,.51f)+Y*h+X*m.Range(-.12f,.12f);
                var span=Vector3.Cross(Y,d)*m.Range(.039f,.099f);
                m.BankLeaf(p,v,span,Color.Lerp(leaf,Moss,m.Range(.1f,.9f)),6);
            }
            if(i%3!=0 || cave)continue;
            var tip=p+Y*m.Range(.25f,.42f);
            m.Tube(p,tip,.017f,.012f,leaf,5,5,false);
            for(int k=0;k<5;k++)
                m.Oval(tip+Rad(k*.4f*PI)*.046f,V(.046f,.032f,.046f),CacheArt.Gem(shore),2,7,4);
        }
    }
}

// Broken bedding layers give each outcrop an irregular, sloping shoulder.
// Both the outer hull and its collision follow the same ledges.
internal sealed partial class ForestMesh {
    internal void Outcrop(Vector3 bottom,float width,float depth,float height,Color stone,Color moss,bool fixedRock=true){
        const int sides=11;
        float seed=Range(-8,8);
        var lean=Rad(seed)*.19f;
        var last=new Vector3[sides];
        var next=new Vector3[sides];
        void Triangle(Vector3 a,Vector3 b,Vector3 c,Color tone){
            int i=p.Count;
            var n=FacetNormal(b-a,c-a);
            Point(a,n,tone,4);Point(b,n,tone,4);Point(c,n,tone,4);
            Face(i,i+1,i+2,fixedRock);
            if(fixedRock)Hull(i,i+2,i+1);
        }
        for(int ring=0;ring<=5;ring++){
            float t=ring switch{0=>-.68f,1=>.11f,2=>.55f,3=>.76f,4=>.91f,_=>1};
            float r=ring switch{0=>.76f,1=>1,2=>.91f,3=>.82f,4=>.68f,_=>.40f};
            for(int j=0;j<sides;j++){
                float a=2*PI*j/sides;
                var v=Rad(a);
                float radius=r*(.95f+.096f*Sin(a*3+seed)+.072f*Sin(a*4+.3f*ring+seed));
                float y=t+Cos(seed+a)*.13f+Sin(j*4+ring+seed)*.041f;
                var d=v*radius+lean*y;
                next[j]=bottom+new Vector3(d.x*width,y*height,d.z*depth);
            }
            for(int j=0;j<sides;j++){
                int k=(j+1)%sides;
                if(ring==0)Triangle(next[j],next[k],bottom-Vector3.up*height,stone*.5f);
                else{
                    float wet=SmoothStep(0,1,InverseLerp(.67f,1.26f,t+.27f*Sin(j*.64f+seed)));
                    var tone=Color.Lerp(stone,moss,wet)*(.67f+.41f*t+.12f*Cos(j+seed));
                    Triangle(last[j],next[j],next[k],tone);
                    Triangle(last[j],next[k],last[k],tone*1.02f);
                }
                if(ring==5)Triangle(next[j],bottom+new Vector3(width*lean.x,height*1.05f,depth*lean.z),next[k],moss);
            }
            var swap=last;last=next;next=swap;
        }
    }
}
