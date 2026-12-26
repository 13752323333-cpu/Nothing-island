using UnityEngine;
using System.Collections.Generic;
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
    public void LightPools(List<Vector3> lamps){
        if(lamps.Count==0)return;
        // The throw is sqrt(24) metres. Index the tiles touched by each
        // lamp once, so distant quays cost nothing in the cave and vice versa.
        int Tile(float x)=>Mathf.FloorToInt(x*.125f);
        var tiles=new Dictionary<Vector2Int,List<Vector3>>();
        foreach(var lamp in lamps){
            for(int x=Tile(lamp.x-5);x<=Tile(lamp.x+5);x++)
                for(int z=Tile(lamp.z-5);z<=Tile(lamp.z+5);z++){
                    var cell=new Vector2Int(x,z);
                    if(!tiles.TryGetValue(cell,out var list))tiles.Add(cell,list=new List<Vector3>());
                    list.Add(lamp);
                }
        }
        for(int i=0;i<p.Count;i++){
            int kind=(int)uv[i].x;
            if(kind>2 && kind!=5 && kind!=16 && kind!=20 && kind!=21 && kind!=23)continue;
            Vector3 pos=p[i];
            if(!tiles.TryGetValue(new Vector2Int(Tile(pos.x),Tile(pos.z)),out var nearby))continue;
            float energy=0;
            for(int j=0;j<nearby.Count;j++){
                Vector3 d=nearby[j]-pos;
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
            var radial=across*Mathf.Cos(a)+up*Mathf.Sin(a);
            var tangent=up*Mathf.Cos(a)-across*Mathf.Sin(a);
            var outwards=Vector3.Cross(tangent,axis).normalized;
            for(int i=0;i<sides;i++){
                float b=i*2*Mathf.PI/sides;
                var n=outwards*Mathf.Cos(b)+axis*Mathf.Sin(b);
                Point(center+radius*radial+n*wire,n,color,kind);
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


}

public sealed partial class DeepSea {
    // Keep new ornament out of the collision stream and of all gameplay RNGs.
    static readonly int[] ReefTint={0xeba787,0xe4a158,0xdf7356,0xeb9bb2,0xe6a65e,0x8ca9d2,0xa3b977};
    static readonly Color SeaBronze=C(0xcc9953);
    void Shelf(ForestMesh m,Vector3 at,float scale,float phase){
        var lip=C(ReefTint[isle]);
        m.Oval(at+Y*.18f*scale,new Vector3(.58f,.61f,.49f)*scale,stone*.94f,0,7,4);
        int plates=scale>.98f?4:2;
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
    // Grow plates directly from sampled points on the inside of the vault.
    // The curtains stay at the wall, beyond the clear centre of the tunnel.
    void WallGarden(ForestMesh m,Vector3 wall,int side,float phase){
        var inward=-side*X;
        float scale=.89f+.46f*Sin(phase*2.73f);
        var shelf=wall+inward*scale*.31f;
        var tip=Color.Lerp(bud,C(0x86d5cf),.5f);
        for(int i=0;i<2;i++){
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
        var chamber=Route(.54f);
        // Use the ledges flanking the main swim lane. Leave the encounter
        // clearing, the six-metre passage and the spring arrival unobstructed.
        for(int side=-1;side<=1;side+=2){
            for(int j=0;j<12;j++){
                float z=-19.5f+j*2.94f+1.07f*Sin(j*11+side);
                float x=(j%3==0?5.5f:8.2f)+1.7f*Sin(j*3.5f+side+isle);
                if(z< -11)x=Mathf.Max(x,StoryMargin+.6f);
                var rock=Bottom(side*x,z);
                if(Mathf.Abs(z-altar.z)<4.3f && x<6.35f)rock+=Y*.35f;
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
