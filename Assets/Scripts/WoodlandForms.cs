using UnityEngine;
using static ForestMesh;

// Continuous rings with a transported frame keep grooves on the same side of
// each bend. Shared geometry, split UV seam, no caps between successive rings.
internal sealed partial class ForestMesh {
    public void Sweep(Vector3[] nodes,float[] radii,Color bark,int sides,int kind=0,bool solid=false,float groove=.065f){
        Vector3 axis=(nodes[1]-nodes[0]).normalized;
        Vector3 x=Vector3.Cross(axis,Mathf.Abs(axis.y)>.9f?Vector3.right:Vector3.up).normalized;
        int stride=sides+1,first=p.Count;
        float height=0;
        int repeat=Mathf.Max(1,Mathf.RoundToInt(2*Mathf.PI*radii[0]/1.63f));
        for(int j=0;j<nodes.Length;j++){
            int prev=Mathf.Max(j-1,0),next=Mathf.Min(j+1,nodes.Length-1);
            if(j>0)height+=Vector3.Distance(nodes[j],nodes[j-1]);
            Vector3 tangent=(nodes[next]-nodes[prev]).normalized;
            x=Quaternion.FromToRotation(axis,tangent)*x;
            axis=tangent;
            Vector3 z=Vector3.Cross(axis,x);
            float slope=(radii[prev]-radii[next])/Mathf.Max(.001f,Vector3.Distance(nodes[prev],nodes[next]));
            for(int i=0;i<=sides;i++){
                float t=i/(float)sides;
                float a=i==sides?0:t*Mathf.PI*2;
                float flute=groove*(Mathf.Cos(a*5+.35f*height)+.57f*Mathf.Cos(a*3-.14f*height));
                Vector3 n=x*Mathf.Cos(a)+z*Mathf.Sin(a);
                // Differentiate both windings of the bark for grazing light.
                float around=groove*(-5*Mathf.Sin(a*5+.35f*height)-1.71f*Mathf.Sin(a*3-.14f*height));
                var normal=n-Vector3.Cross(axis,n)*(around/Mathf.Max(.1f,1+flute))+axis*(slope*(1+flute));
                int k=Point(nodes[j]+radii[j]*(1+flute)*n,normal.normalized,bark*(1+flute*.8f),kind);
                uv[k]=new Vector2(kind,1);grain[k]=new Vector2(t*repeat,height*.42f);
                if(i==0 || j==0)continue;
                Face(k-stride-1,k-stride,k,solid);Face(k-stride-1,k,k-1,solid);
            }
        }
        int top=first+(nodes.Length-1)*stride;
        bool split=detail!=Detail.Distant && (radii[0]>=.065f || detail==Detail.Close);
        Cap(first,1,sides,(nodes[0]-nodes[1]).normalized,bark,kind,true,split);
        Cap(top,1,sides,(nodes[nodes.Length-1]-nodes[nodes.Length-2]).normalized,bark,kind,false,split);
        if(solid)for(int i=1;i<sides-1;i++){
            Hull(first,first+i+1,first+i);
            Hull(top,top+i,top+i+1);
        }
    }
    // A curved, folded vane with a raised midrib and two tapered ends.
    public void Vane(Vector3 root,Vector3 length,Vector3 half,Vector3 bend,Color baseColor,Color tip,int kind){
        const int rows=8,cols=4;
        Vector3 ridge=FacetNormal(length,half)*(half.magnitude*.27f);
        for(int j=0;j<=rows;j++){
            float t=j/(float)rows,w=j==0||j==rows?0:Mathf.Sin(Mathf.PI*t);
            float slope=Mathf.PI*Mathf.Cos(Mathf.PI*t);
            var stem=root+length*t+bend*(4*t*(1-t));
            for(int i=0;i<=cols;i++){
                float u=i*.5f-1,fold=1-Mathf.Abs(u);
                var rib=half*u+ridge*fold;
                var along=length+bend*(4-8*t)+rib*slope;
                var cross=half-ridge*(u==0?0:Mathf.Sign(u));
                Color tint=Color.Lerp(baseColor,tip,t*.86f+fold*.14f);
                int k=Point(stem+rib*w,FacetNormal(along,cross),tint,kind);
                if(j==0||i==0)continue;
                if(j>1)Face(k-cols-2,k-1,k-cols-1,false);
                if(j<rows)Face(k-cols-1,k-1,k,false);
            }
        }
    }
    // Built in the creature's local frame (+Z gaze), including the lower
    // iris, a dark limbal ring and two convex reflections.
    public void Iris(Vector3 center,Vector3 size,Color dark,Color iris,Color gleam,int kind,int lit){
        int count=detail==Detail.Close?20:12;
        int first=p.Count;
        for(int j=0;j<=8;j++){
            float a=j==0?0:j==1?.39f:j==2?.47f:j==3?.82f:j==4?.91f:
                Mathf.Lerp(.91f,Mathf.PI,(j-4)*.25f);
            float radius=j==8?0:Mathf.Sin(a);
            for(int i=0;i<count;i++){
                float angle=i*(2*Mathf.PI/count);
                var d=new Vector3(radius*Mathf.Cos(angle),radius*Mathf.Sin(angle),Mathf.Cos(a));
                var n=new Vector3(d.x/size.x,d.y/size.y,d.z/size.z).normalized;
                float glint=(j==2||j==3)?(.5f-.45f*Mathf.Sin(angle)):0;
                int k=Point(center+Vector3.Scale(size,d),n,Color.Lerp(dark,iris,glint),kind);
                if(j==0)continue;
                int next=first+j*count+(i+1)%count;
                if(j>1)Face(k-count,k,next-count,false);
                if(j<8)Face(k,next,next-count,false);
            }
        }
        Oval(center+Vector3.Scale(size,new Vector3(-.29f,.37f,.86f)),size*.239f,gleam,lit,7,5);
        Oval(center+Vector3.Scale(size,new Vector3(.31f,-.26f,.89f)),size*.095f,gleam,lit,6,4);
    }
    public void StemArc(Vector3 a,Vector3 b,Vector3 c,float r,float end,Color color,int sides=6,int kind=0,bool solid=false){
        Sweep(new[]{a,a*.25f+b*.68f+c*.07f,b*.44f+c*.56f,c},
              new[]{r,r*.81f+end*.19f,r*.42f+end*.58f,end},color,sides,kind,solid);
    }

    // Four cutout boughs in the same atlas as the old growth. Each blade
    // uses two planes meeting along a ridge, with its own pinned stem.
    public void Spray(Vector3 start,Vector3 length,Vector3 halfWidth,Color tint,int tile){
        Vector3 up=Vector3.Cross(length,halfWidth).normalized;
        int first=p.Count;
        // Long fans used to be just two broad quads. A point contact in
        // the middle then had no vertex to carry it to either side.
        bool close=detail!=Detail.Distant;
        int rows=close?Mathf.Clamp(Mathf.CeilToInt(length.magnitude/1.18f),1,3):1;
        int columns=close && halfWidth.sqrMagnitude>1.03f?4:2;
        int stride=columns+1;
        for(int j=0;j<=rows;j++){
            float t=j/(float)rows;
            for(int i=0;i<=columns;i++){
                float u=i/(float)columns,side=u*2-1;
                var n=(up+.31f*side*halfWidth.normalized).normalized;
                var pos=start+t*length+side*halfWidth+up*(.17f*halfWidth.magnitude*(1-side*side));
                int k=Point(pos,n,tint*(.76f+.34f*t),1);
                uv[k]=new Vector2(1,2);
                grain[k]=new Vector2((tile%2+u)*.5f,(tile/2+1-t)*.5f);
                if(i==0 || j==0)continue;
                Face(k-stride-1,k-1,k-stride,false);Face(k-stride,k-1,k,false);
            }
        }
        if(close)AttachLeaf(first,start);
    }
    // Folded individual leaves, used where a repeating canopy would be too coarse.
    public void Blade(Vector3 basePoint,Vector3 direction,Vector3 width,Color c){
        var axis=FacetNormal(direction,width);
        if(axis.y<0)axis=-axis;
        Vector3 mid=basePoint+direction*.46f;
        Vector3 ridge=mid+axis*(width.magnitude*.38f);
        Vector3 tip=basePoint+direction;
        var wing=width.normalized*.42f;
        int i=Point(basePoint,axis,c*.69f,5);
        Point(mid-width,(axis-wing).normalized,c*.87f,5);
        Point(ridge,axis,Color.Lerp(c,C(0xffde89),.14f),5);
        Point(mid+width,(axis+wing).normalized,c*.94f,5);
        Point(tip,(axis+direction.normalized*.22f).normalized,Color.Lerp(c,C(0xffefb8),.19f),5);
        Face(i,i+1,i+2,false);Face(i,i+2,i+3,false);
        Face(i+1,i+4,i+2,false);Face(i+2,i+4,i+3,false);
    }
}

// Undergrowth uses a separate random stream. Changing a rosette must never
// displace a trunk, a solid root or the reflection-only cherry blossom.
internal sealed partial class IslandWoods {
    static readonly Vector3 Up=Vector3.up;
    static void Flare(ForestMesh m,int isle,int variant,float r,Color bark){
        int count=isle==1?5:isle==2?8:7;
        for(int j=0;j<count;j++){
            Vector3 d=Rad(j*6.283185f/count+variant*.71f+.13f*Mathf.Cos(j*2.1f));
            Vector3 side=Vector3.Cross(Up,d);
            float length=Mathf.Max(.99f,r*(2.1f+.62f*Mathf.Sin(5*j+variant)));
            float thick=r*(isle==1?.44f:.35f);
            float h=r*(1.18f+.8f*Mathf.Cos(j*4.7f));
            Vector3 a=d*r*.59f+Up*h;
            Vector3 b=d*r*.94f+Up*(.54f*h)+side*r*.15f;
            Vector3 c=d*(.5f*r+.45f*length)+side*(.28f*r*Mathf.Cos(j*1.4f))+Up*(.16f*r);
            Vector3 e=d*length+side*(r*.34f);
            var curve=new[]{a,b,c,Vector3.Lerp(c,e,.64f)-Up*.076f,e-Up*(.49f+.11f*r)};
            m.Sweep(curve,new[]{thick*.94f,thick,thick*.75f,thick*.43f,.018f},bark,8,0,true,.09f);
            var fork=c+side*(.46f*length)+d*.52f;
            m.StemArc(c,c+side*.34f,fork-Up*.48f,.53f*thick,.01f,bark*.84f,5);
        }
    }

    static void Undergrowth(ForestMesh m,int isle,int variant,float r,Color bark){
        var rng=new System.Random(460+isle*71+variant*523);
        float Next()=>(float)rng.NextDouble();
        if(isle==1||isle==4){
            // Shelf fungi with a raised cap, pale pore surface and scalloped lip.
            for(int j=0;j<5;j++){
                var d=Rad(variant*2.2f-.8f+j*.37f);var side=Vector3.Cross(Up,d);
                var at=d*r*.84f+Up*(.39f+.17f*j+.08f*Next());
                float size=(.16f+Next()*.17f)*(isle==4?2:1);
                Vector3 Shell(int k,float radius,float height){
                    float u=(k-4)*.367f;
                    return at+size*(radius*(d*Mathf.Cos(u)+side*(1.22f*Mathf.Sin(u)))+Up*(height+.046f*Mathf.Sin(6*u+j)));
                }
                for(int k=0;k<8;k++){
                    m.Quad(Shell(k,.09f,.22f),Shell(k,.88f,.06f),Shell(k+1,.88f,.06f),Shell(k+1,.09f,.22f),C(0xa46a42),5);
                    m.Quad(Shell(k,.88f,.06f),Shell(k,1,-.04f),Shell(k+1,1,-.04f),Shell(k+1,.88f,.06f),C(0xe9ba82),5);
                    m.Quad(Shell(k,1,-.04f),Shell(k,.09f,-.16f),Shell(k+1,.09f,-.16f),Shell(k+1,1,-.04f),C(0xb7855c),5);
                }
            }
        }
        if(isle==5){
            // Bleached splinters, brine crystals and broken leaders, not foliage.
            for(int j=0;j<5;j++){
                var d=Rad(variant+2.4f*j);
                var start=d*r*.46f+Up*(.69f+.29f*j);
                var end=start+d*(.38f+.33f*Next())+Up*(.2f+.42f*Next());
                m.StemArc(start,Vector3.Lerp(start,end,.55f)-Up*.1f,end,.116f,.042f,bark,7);
                for(int k=0;k<4;k++){
                    var axis=d+Rad(2.4f*k)*.47f+Up*Next();
                    m.Tube(end-d*.08f,end+axis*(.057f+.12f*Next()),.033f,.002f,C(0xc7b593),4,5,false);
                }
                for(int k=0;k<5;k++){
                    var foot=d*(r+.22f*Next())+Rad(2.4f*k)*.09f-Up*.12f;
                    var hue=Color.Lerp(C(0x6e95a4),C(0xadc7c7),Next());
                    m.Tube(foot,foot+Up*(.29f+.46f*Next())+d*.16f,.084f,.011f,hue,5,5,false);
                }
            }
            return;
        }
        for(int j=0;j<(isle==4?6:4);j++){
            var outDir=Rad(j*2.4f+variant);var foot=outDir*(r*1.27f+.09f)-Up*.106f;
            int amount=isle==4?7:12;
            for(int k=0;k<amount;k++){
                Vector3 dir=Rad(2.4f*k+.7f*j);Vector3 side=Vector3.Cross(dir,Up);
                float reach=.44f+.38f*Next();
                var color=Color.Lerp(C(0x23483b),C(isle==1?0x999745:isle==3?0xad7373:0x639746),Next());
                if(isle==4){
                    Vector3 Mid(float u)=>foot+reach*(dir*u+Up*(.76f*u+.37f*Mathf.Sin(u*3.8f)));
                    for(int n=0;n<7;n++){
                        float t=n/7f;var a=Mid(t);var b=Mid(t+.145f);
                        m.Quad(a-side*.01f,b-side*.005f,b+side*.005f,a+side*.01f,color,5);
                        if(n==0)continue;
                        for(int s=-1;s<=1;s+=2){
                            var tip=a+(side*s*(.21f-.16f*t)+dir*.18f)*reach;
                            m.Quad(a,tip-dir*.045f,tip,b,color*(.68f+.4f*t),5);
                        }
                    }
                }else{
                    var tip=(dir*.69f+Up*(.55f+.62f*Next()))*reach*(isle==2?1:.57f);
                    m.Blade(foot,tip,side*(isle==2?.127f:.049f),color);
                }
            }
        }
    }
    static void Epiphytes(ForestMesh m,int isle,int variant,int j,Vector3 b,Vector3 c,Color bark,Color leaves){
        Vector3 d=(c-b).normalized;
        Vector3 side=Vector3.Cross(d,Up).normalized;
        if(isle==2){
            // Descending roots follow distinct curves. The thick primary root
            // carries collision. Fine tendrils hang freely above the ground.
            for(int k=0;k<4;k++){
                Vector3 root=Vector3.Lerp(b,c,.14f+k*.21f);
                float span=k==0?root.y+.93f:root.y*(.38f+.13f*k+.16f*Mathf.Sin(j*3.1f+k));
                var pts=new Vector3[8];var sizes=new float[8];
                for(int n=0;n<8;n++){
                    float t=n/7f;
                    pts[n]=root-Up*(t*span)+Rad(t*6.6f+j*1.67f+k)*(.16f*Mathf.Sin(t*3.14f))+
                           side*(t*.25f*Mathf.Sin(1.8f*j+k));
                    sizes[n]=k==0?.119f+.082f*t*t*t:.044f*(1-.84f*t);
                }
                m.Sweep(pts,sizes,bark*(k==0?.94f:.79f),k==0?7:4,0,k==0);
                if(k==0){
                    for(int n=2;n<7;n++){
                        m.StemArc(pts[n-1]+d*.097f,pts[n]+side*.14f,pts[n+1]-d*.08f,.044f,.033f,bark*1.2f,4);
                        m.Blade(pts[n],side*(n%2==0?.41f:-.38f)-Up*.16f,d*.084f,leaves*1.1f);
                    }
                }
            }
        }
        if(isle==3||isle==5){
            // Open silhouettes. The living cherry only blooms in its reflection.
            for(int k=0;k<3;k++){
                var a=Vector3.Lerp(b,c,.23f+k*.26f);
                var f=Rad(variant+j*2.39f+k*1.98f);
                var elbow=a+f*.54f+d*.25f;
                var tip=elbow+Up*(.54f+.18f*k)+f*.31f;
                m.StemArc(a,elbow,tip,.081f,.021f,bark,7);
                for(int n=0;n<3;n++){
                    var dir=Rad(1.7f*n+j*.6f);
                    var fork=tip+dir*(.25f+n*.14f)+Up*(isle==3?.35f:.62f);
                    m.StemArc(tip-Up*.046f,tip+dir*.32f,fork,.026f,.004f,bark*.92f,4);
                    if(isle==3 && n==1)m.Tube(fork,fork+Up*.064f,.022f,.007f,C(0xb87e7a),5,5,false);
                }
            }
        }else{
            for(int k=0;k<6;k++){
                var axis=Rad(j*2.41f+k*1.07f);
                float extent=isle==1?.98f:1.95f;
                var basePt=c+axis*(extent*.64f);
                var len=(axis*.93f-Up*(.68f+.26f*Mathf.Cos(k)))*extent;
                m.Spray(basePt,len,Vector3.Cross(axis,Up)*(.49f*extent),leaves*(.78f+.043f*k),(j+k)%4);
                if(isle==1){
                    var q=basePt+len*.62f;
                    m.Tube(q,q-Up*.24f,.022f,.012f,C(0xdb9a45),5,5,false);
                }
            }
        }
    }
}
