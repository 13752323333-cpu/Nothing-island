using UnityEngine;
using static ForestMesh;

internal sealed partial class ForestMesh {
    // Adjacent quads share position and normal. The winding, diagonal and
    // sample positions match the collision grid on both sides of the vault.
    public void Vault(int runs,int arcs,System.Func<int,int,bool,Vector3> at,Color tint,bool outer){
        int start=p.Count,row=arcs+1;
        for(int k=0;k<=runs;k++)for(int j=0;j<=arcs;j++){
            float shade=.95f+.08f*Mathf.Cos(j*.41f+k*.15f);
            Point(at(k,j,outer),Vector3.zero,tint*shade,0);
        }
        void Triangle(int i,int j,int k){
            Face(i,j,k,true);
            var n=Vector3.Cross(p[j]-p[i],p[k]-p[i]);
            normals[i]+=n;normals[j]+=n;normals[k]+=n;
        }
        for(int k=0;k<runs;k++)for(int j=0;j<arcs;j++){
            int i=start+k*row+j;
            Triangle(i,i+(outer?1:row),i+row+1);
            Triangle(i,i+row+1,i+(outer?row:1));
        }
        for(int i=start;i<p.Count;i++)normals[i]=normals[i].normalized;
    }

    // The bed is a one metre grid. Stamp only the few texels under a
    // formation, including in caverns where a sky projection sees the roof.
    public void FootShade(Vector3 at,float r){
        if(bedStride==0)return;
        int radius=bedStride/2;
        int left=Mathf.Max(-radius,Mathf.FloorToInt(at.x-r));
        int right=Mathf.Min(radius,Mathf.CeilToInt(at.x+r));
        int low=Mathf.Max(-radius,Mathf.FloorToInt(at.z-r));
        int high=Mathf.Min(radius,Mathf.CeilToInt(at.z+r));
        for(int z=low;z<=high;z++)for(int x=left;x<=right;x++){
            int i=bedStart+(z+radius)*bedStride+x+radius;
            var offset=p[i]-at;
            float a=Mathf.Clamp01(1-offset.sqrMagnitude/(r*r));
            if(a>0)colors[i]=(Color)colors[i]*(1-.53f*a*a);
        }
    }

    // Bake the short throw of the guide lights into the static vertices.
    // UV.y on kelp is reserved for motion. No per-frame light list.
    public void LightPools(System.Collections.Generic.List<Vector3> lamps){
        if(lamps.Count==0)return;
        for(int i=0;i<p.Count;i++){
            int kind=(int)uv[i].x;
            if(kind>2 && kind!=5 && kind!=16)continue;
            Vector3 pos=p[i];
            if(Mathf.Abs(pos.x)>24 || pos.z< -50 || pos.z>78)continue;
            float energy=0;
            for(int j=0;j<lamps.Count;j++){
                Vector3 d=lamps[j]-pos;
                float r=d.sqrMagnitude;
                if(r>24)continue;
                float incident=Mathf.Abs(Vector3.Dot(d,normals[i]))/Mathf.Sqrt(.08f+r);
                float edge=1-r/24;
                energy+=edge*edge*(.23f+.77f*incident)/(1+.71f*r);
            }
            uv[i]=new Vector2(kind,energy);
        }
    }

    // A continuous turned rim avoids the hard end caps of many adjacent tubes.
    public void SeaRing(Vector3 center,Vector3 across,Vector3 up,float radius,float wire,
                        Color color,int kind,int steps=36,int sides=6){
        int start=p.Count;
        Vector3 axis=Vector3.Cross(across,up).normalized;
        for(int j=0;j<steps;j++){
            float a=j*2*Mathf.PI/steps;
            var outwards=across*Mathf.Cos(a)+up*Mathf.Sin(a);
            for(int i=0;i<sides;i++){
                float b=i*2*Mathf.PI/sides;
                var n=outwards*Mathf.Cos(b)+axis*Mathf.Sin(b);
                Point(center+radius*outwards+n*wire,n,color,kind);
                int k=start+j*sides+i,delta=(i+1)%sides-i;
                int next=start+(j+1)%steps*sides+i;
                Face(k,next,next+delta,false);Face(k,next+delta,k+delta,false);
            }
        }
    }

    // Cup corals have a recessed centre, an upturned, scalloped lip and
    // a darker underside. Each ring shares its edge with the next one.
    public void SeaCup(Vector3 hold,float radius,float phase,Color baseTint,Color edgeTint){
        int first=p.Count;
        const int sides=14;
        var tilt=Rad(phase);
        int lobes=3+Mathf.FloorToInt(Mathf.Abs(phase)*3)%3;
        for(int row=0;row<5;row++){
            float r=row==0?.08f:row==1?.58f:row==2?1:row==3?.94f:.045f;
            float h=row==0?-.06f:row==1?.22f:row==2?.37f:row==3?.22f:-.4f;
            float shade=row==0?.08f:row==1?.34f:row==2?1:row==3?.72f:.11f;
            for(int i=0;i<sides;i++){
                float a=i*2*Mathf.PI/sides;
                float fold=Mathf.Cos(a*lobes+phase);
                var ray=Rad(a);
                var rim=ray*r*(.93f+.12f*fold+.08f*Mathf.Sin(2*a-phase));
                var pos=rim+Vector3.up*(h+.25f*Vector3.Dot(rim,tilt)+.095f*r*r*fold);
                var n=row<2?Vector3.up-.41f*ray-.25f*tilt:
                    row==2?ray*.7f+Vector3.up:ray*.46f-Vector3.up;
                var c=Color.Lerp(baseTint,edgeTint,shade)*(.91f+.09f*fold);
                int k=Point(hold+radius*pos,n.normalized,c,16);
                if(row==0)continue;
                int next=k+((i+1)%sides-i);
                Face(k-sides,next,k,false);Face(k-sides,next-sides,next,false);
            }
        }
    }

    // Low fan-shaped flagstones with a real worn bevel. Visual only.
    public void Paving(Vector3 o,float inner,float outer,float a,float b,Color col){
        Vector3 Top(float r,float phi)=>o+Rad(phi)*r;
        var l=Top(inner+.046f,a+.006f);var r=Top(inner+.046f,b-.006f);
        var x=Top(outer-.05f,b-.006f);var y=Top(outer-.05f,a+.006f);
        var down=Vector3.down*.068f;
        var u=Top(inner,a)+down;var v=Top(inner,b)+down;
        var w=Top(outer,b)+down;var z=Top(outer,a)+down;
        Quad(l,r,x,y,col,2);
        Quad(l,u,v,r,col*.78f,2);Quad(r,v,w,x,col*.88f,2);
        Quad(x,w,z,y,col*.76f,2);Quad(y,z,u,l,col*.9f,2);
    }
}

public sealed partial class DeepSea {
    // Keep new ornament out of the collision stream and of all gameplay RNGs.
    static readonly int[] ReefTint={0xeba787,0xe4a158,0xdf7356,0xeb9bb2,0xe6a65e,0x8ca9d2,0xa3b977};
    static readonly Color SeaBronze=C(0xcc9953);
    void Shelf(ForestMesh m,Vector3 at,float scale,float phase){
        var lip=C(ReefTint[isle]);
        m.Oval(at+Y*.18f*scale,new Vector3(.58f,.61f,.49f)*scale,stone*.94f,0,7,4);
        int plates=scale>.98f?5:3;
        for(int j=0;j<plates;j++){
            float f=j/(float)plates;
            var d=Rad(phase+2.4f*j);
            var foot=at+scale*(d*(.29f+.14f*Sin(phase+j))+Y*(.26f+.50f*f));
            float width=scale*(.78f-.44f*f)*(.88f+.14f*Cos(j*2+phase));
            m.SeaCup(foot,width,phase+j,Color.Lerp(stone,lip,.64f),Color.Lerp(lip,C(0xffebbc),.12f+.19f*f));
        }
        for(int k=0;k<6;k++){
            var d=Rad(phase+k*2.4f);
            m.Blade(at+d*(.46f*scale),d,scale*(.9f+.48f*Sin(phase+k*5)),scale*.073f,
                Color.Lerp(green,C(0x76b6a3),.46f),.58f);
        }
    }
    readonly System.Collections.Generic.List<Vector3> guideLights=new System.Collections.Generic.List<Vector3>(32);
    void ShellLamp(ForestMesh m,Vector3 basePoint,float size){
        var socket=basePoint+Y*size*.23f;
        guideLights.Add(socket+Y*size*.55f);
        m.Tube(basePoint-Y*.09f,socket,size*.77f,size*.55f,SeaBronze,9,5,false);
        m.SeaRing(socket,X,Z,size*.67f,size*.084f,SeaBronze,5,12,4);
        m.Oval(socket+Y*(size*.55f),new Vector3(.49f,.76f,.49f)*size,light,17,10,7);
        for(int j=0;j<5;j++){
            var d=Rad(Tau*j/5+basePoint.z);
            var tip=socket+size*(d*.52f+Y*1.14f);
            m.StemArc(socket+d*(size*.34f),socket+size*(d*.98f+Y*.45f),tip,
                      size*.118f,size*.022f,SeaBronze,4,5);
        }
    }
    void Mosaic(ForestMesh m,Vector3 o,float outer,int cuts){
        var pale=Color.Lerp(stone,C(0xe3d7ac),.54f);
        for(int i=0;i<cuts;i++){
            float a=Tau*i/cuts,b=Tau*(i+1)/cuts,angle=(a+b)*.5f;
            float wear=.83f+.13f*Sin(i*13.37f+isle);
            m.Paving(o+Y*(.051f+.012f*Cos(i*1.3f)),outer*.58f,outer,a+.005f,b-.005f,pale*wear);
            var d=Rad(angle);var side=Rad(angle+Mathf.PI*.5f);
            var center=o+Y*.073f;
            var mid=center+d*(outer*.79f);
            var point=center+d*(outer*(i%3==0?.48f:.65f));
            var rim=center+d*outer*.95f;
            m.Quad(point,mid+side*.11f,rim,mid-side*.11f,SeaBronze,5);
        }
        m.SeaRing(o+Y*.072f,X,Z,outer*.56f,.044f,SeaBronze,5,cuts*2,5);
        m.SeaRing(o+Y*.066f,X,Z,outer*.38f,.024f,bud,4,cuts*2,4);
    }
    // Grow plates directly from sampled points on the inside of the vault.
    // The curtains stay at the wall, beyond the clear centre of the tunnel.
    void WallGarden(ForestMesh m,Vector3 wall,int side,float phase){
        var inward=-side*X;
        float scale=.89f+.46f*Sin(phase*2.73f);
        var shelf=wall+inward*scale*.31f;
        var tip=Color.Lerp(bud,C(0x86d5cf),.5f);
        for(int i=0;i<3;i++){
            var at=shelf+scale*(Z*Cos(i*2.4f+phase)*.44f+Y*(i*.36f));
            m.SeaCup(at,scale*(.92f-.17f*i),phase+i,stone,tip);
        }
        var bent=Z*Sin(phase)*.6f;
        for(int j=0;j<3;j++){
            float h=scale*(1.1f+.58f*Cos(phase+j*4));
            var start=shelf+Z*(j-1)*.24f;
            var tail=start+inward*.44f-Y*h+bent*.43f;
            m.StemArc(start,start+inward*1.19f-Y*h*.34f,tail,.074f,.019f,green,4,3);
            m.Oval(tail,new Vector3(.074f,.15f,.074f)*scale,tip,4,5,3);
        }
    }
    void Encrust(ForestMesh m,ForestMesh bed){
        var center=altar+Y*4;
        Mosaic(m,altar+Y*.76f,6.42f,36);
        // An antique compass cradle under the first echo.
        m.SeaRing(center,X,Y,1.48f,.085f,SeaBronze,5,48);
        m.SeaRing(center,(X+.45f*Z).normalized,(Y+.55f*Z-.2475f*X).normalized,1.05f,.035f,SeaBronze,5,40);
        for(int j=0;j<8;j++){
            var v=Rad(Tau*j/8);var d=X*v.x+Y*v.z;
            m.Tube(center+d*1.33f,center+d*(j%2==0?1.94f:1.63f),.125f,.012f,SeaBronze,6,5,false);
        }
        var chamber=Route(.54f);
        Mosaic(m,chamber+Y*.61f,2.39f,24);
        var pivot=chamber+Y*4;
        m.SeaRing(pivot-Z*.14f,X,Y,3.15f,.048f,SeaBronze,5,64);
        m.SeaRing(pivot-Z*.125f,X,Y,3.04f,.022f,bud,4,64,4);
        m.SeaRing(pivot,X,(Y+Z*.73f).normalized,1.26f,.042f,SeaBronze,5,40);
        m.SeaRing(pivot,Z,(X+Y*.35f).normalized,1.12f,.029f,SeaBronze,5,40);
        for(int k=0;k<48;k++){
            float a=k*Tau/48;
            var v=X*Cos(a)+Y*Sin(a);
            var pos=pivot+v*3.13f-Z*.14f;
            m.Tube(pos,pos+v*.26f,k%4==0?.064f:.023f,.022f,SeaBronze,4,5,false);
        }
        // Use the ledges flanking the main swim lane. Leave the encounter
        // clearing, the six-metre passage and the spring arrival unobstructed.
        for(int side=-1;side<=1;side+=2){
            for(int j=0;j<12;j++){
                float z=-19.5f+j*2.94f+1.07f*Sin(j*11+side);
                float x=(j%3==0?5.5f:8.2f)+1.7f*Sin(j*3.5f+side+isle);
                if(z< -11)x=Mathf.Max(x,StoryMargin+.6f);
                var rock=Bottom(side*x,z);
                float dist=(rock-altar).magnitude;
                if(dist<6.86f)rock+=Y*.76f;
                else if(dist<7.93f)rock+=Y*.38f;
                float size=.64f+.37f*(1+Sin(j*4+side+isle));
                Shelf(m,rock-Y*.08f,size,x+z);
                bed.FootShade(rock,size*1.7f);
            }
            for(int j=0;j<12;j++){
                float t=(j+.48f+.29f*Sin(j*7+side+isle))/12;
                float d=CaveRadius-2.08f+.86f*Cos(j*5+side);
                var hold=Route(t)+X*(side*d);
                Shelf(m,hold,1.05f+.47f*Sin(j*2.47f),t*12+side);
                bed.FootShade(hold,1.85f);
            }
            for(int j=0;j<4;j++){
                var d=Rad(j*1.83f+1.04f);
                var site=chamber+new Vector3(side*(4.85f+d.x*.85f),0,-2.2f+j*1.64f);
                Shelf(m,site,.92f+.4f*Sin(j*2.33f),site.z);
                bed.FootShade(site,1.71f);
            }
        }
    }
}
