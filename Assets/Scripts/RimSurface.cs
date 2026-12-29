using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;
using static UnityEngine.Vector3;

// The small, previously identical satellites have no story IDs. An islet's
// support, trail, visible coast and collision skin come from the same samples.
internal sealed partial class RimSurface {
    internal readonly Place shelf,tree;
    readonly Place rock;
    internal Place Bedrock=>rock;
    internal readonly int index,season;
    internal readonly float radius;
    internal readonly Vector3 facing,east,lodge,landing,channel;
    internal readonly Quaternion rotation;
    internal Vector3 Box=>lodge+rotation*new Vector3(0,1.097f,1.483f)*PostScale;
    internal Vector3 Center=>shelf.P;
    internal static readonly string[] Names={
        "白浪灯屿","鹭羽港","木棉织坊","九曜台","绿瓷坞","鹤巢",
        "黄昏灯屿","鹿角湾","蓝染坊","冬星台","苔火窑","雁栖洲",
        "萤海灯屿","月牙港","夕锦坊","观潮台","花釉坞","燕归林"
    };
    internal static readonly int[] Palettes={6,0,3,5,2,1, 1,4,6,0,2,5, 2,6,4,0,3,1};
    internal const int Count=18;
    internal RimSurface(int id,Place a,Place b,Place trunk,float sourceRadius,Vector3 bank){
        index=id;shelf=a;rock=b;tree=trunk;
        season=Palettes[id];radius=sourceRadius*a.s;
        facing=Quaternion.Euler(0,Sin(id*3.89f)*17,0)*ProjectOnPlane(-a.P,up).normalized;
        east=Cross(up,facing);
        bearing=Atan2(facing.z,facing.x);
        rotation=Quaternion.LookRotation(facing);
        // Give the lowest arrivals room above the multiplayer abyss
        // check. Keep all three exported transforms together.
        float lift=Max(0,-8.4f-a.y);
        a.y+=lift;b.y+=lift;trunk.y+=lift;
        a.n="FieldFar"+id;b.n="RockFar"+id;
        float offset=Max(radius*.39f,6.1f);
        lodge=Center+facing*offset;
        landing=lodge+facing*Min(6.67f,radius*.295f);
        trunk.y=a.y-.046f;
        // Fly above the channel between the two beaches, clear of the roofs.
        var toward=ProjectOnPlane(bank-Center,up);
        channel=Center+(toward+toward.normalized*radius)*.5f;
        channel.y=Max(a.y,bank.y);
    }
    internal static List<Vector3> Banks(Chart chart,int samples){
        var banks=new List<Vector3>(samples*(chart.islands.Length+1));
        for(int i=0;i<samples;i++){
            float angle=i*(Tau/samples);
            var dir=Rad(angle);
            banks.Add(HiddenCove.Center+dir*HiddenCove.Coast(angle));
            foreach(var land in chart.islands)banks.Add(land.P+dir*land.relief.Coast(dir.x,dir.z));
        }
        return banks;
    }
    // Approach along the original bearing. The first contact with a circle
    // around any bank leaves the same channel even beside a narrow headland.
    static Vector3 MoveInshore(List<Vector3> banks,Place field,Place cliff,Place tree,float radius){
        var p=ProjectOnPlane(field.P,up);
        var dir=p.normalized;
        var side=Cross(up,dir);
        float reach=radius+55,outer=0;
        var nearest=zero;
        foreach(var bank in banks){
            float across=Dot(side,bank);
            if(Abs(across)>=reach)continue;
            float along=Dot(dir,bank)+Sqrt(reach*reach-across*across);
            if(along<=outer)continue;
            outer=along;nearest=bank;
        }
        var shift=p-dir*outer;
        field.x-=shift.x;field.z-=shift.z;
        cliff.x-=shift.x;cliff.z-=shift.z;
        tree.x-=shift.x;tree.z-=shift.z;
        return nearest;
    }
    internal static RimSurface[] Layout(Chart chart){
        float sourceRadius=chart.islands[1].relief.SourceRadius;
        var list=new List<RimSurface>();
        var fields=chart.outliers;
        var banks=Banks(chart,256);
        foreach(var a in chart.props){
            if(a.isle>=0 || a.n!="Field1")continue;
            Place cliff=null,tree=null;
            foreach(var b in chart.props){
                if(b.isle>=0 || Abs(b.x-a.x)>.01f || Abs(b.z-a.z)>.01f)continue;
                if(b.n=="Rock1")cliff=b;
                if(b.n=="Laurel")tree=b;
            }
            if(cliff==null || tree==null || list.Count>=Count)throw new System.IO.InvalidDataException("Missing islet shell");
            var bank=MoveInshore(banks,a,cliff,tree,sourceRadius*a.s);
            var rim=new RimSurface(list.Count,a,cliff,tree,sourceRadius,bank);
            fields.Add(a);
            rim.Sow();
            list.Add(rim);
        }
        if(list.Count!=Count)throw new System.IO.InvalidDataException("Missing islet");
        return list.ToArray();
    }
    internal sealed class Growth {
        public readonly Place prop;
        public readonly int species,seed;
        public Transform view;
        int detail=-1;
        public Growth(Place a,int id,int form){prop=a;species=id;seed=form;}
        public void Show(IslandWoods woods,Vector3 eye){
            int level=(prop.P-eye).sqrMagnitude switch {<55*55=>0,<137*137=>1,_=>2};
            if(level==detail || !view)return;
            detail=level;
            woods.Bind(view,prop,level==2);
            if(level==1)woods.BindApproach(view,prop);
        }
    }
    internal readonly List<Growth> grove=new List<Growth>();
    void Copse(Vector3[] guide){
        int id=season==6?2:season;
        tree.r=index*137.51f;
        float h=radius*(id==4?.023f:id==0?.031f:.054f);
        tree.h=Clamp(h,.51f,1.362f);
        tree.s=Clamp(tree.h*.95f,.48f,1.273f);
        grove.Add(new Growth(tree,id,index*5+3));
        var rng=new System.Random(7358+index*117);
        float Roll()=>(float)rng.NextDouble();
        int total=Max(1,RoundToInt((radius-13)*.42f)+index%3);
        for(int j=0;j<total*57 && grove.Count<=total;j++){
            float a=(.217f+.579f*Roll())*Tau;
            var d=facing*Cos(a)+east*Sin(a);
            var q=d*(Roll()<.54f?radius*(.269f+.133f*Roll()):Coast(Atan2(d.z,d.x))*(.716f+.153f*Roll()));
            if(Lane(q)<2.61f || q.magnitude<4.912f || OnPath(guide,q,id==2?3.97f:2.94f))continue;
            var p=OnGround(Center+q);
            bool free=(p-lodge).sqrMagnitude>51;
            foreach(var stop in sites)if((p-stop.point).sqrMagnitude<23)free=false;
            foreach(var sprout in grove)if((p-sprout.prop.P).sqrMagnitude<23.7f)free=false;
            if(!free)continue;
            float incline=0;
            for(int k=0;k<6;k++)incline=Max(incline,Abs(p.y-Surface(p+Rad(k*Tau/6)*.83f)));
            if(incline>.654f)continue;
            int kind=id;
            if(id==3 || id==5)kind=grove.Count%3==0?id:id==3?1:0;
            if(id==4 && grove.Count%2==1)kind=1;
            float size=(.493f+.472f*Roll())*(kind==0?.52f:kind==4?.374f:1);
            var trunk=new Place{n="Laurel",isle=-1,x=p.x,y=p.y-.056f,z=p.z,r=Roll()*360,
                h=size*(.917f+.163f*Roll()),s=size};
            grove.Add(new Growth(trunk,kind,rng.Next(6)));
        }
    }
    // Pre-baked in the spare UV channel. A contact patch is present even
    // when the moving sun is too far away for the shadow cascade.
    float Occlusion(Vector3 local){
        float Spot(Vector3 v,float r){
            float d=v.x*v.x+v.z*v.z;
            return d>3*r*r?0:Exp(-1.27f*d/(r*r));
        }
        var p=Center+local;
        var coord=Quaternion.Inverse(rotation)*(p-lodge)/PostScale;
        float shade=Max(.84f*Spot(coord,2.17f),Spot(coord-forward*1.483f,.719f));
        // Tighten contact at the outer feet of the actual workshop. This
        // goes in the existing occlusion channel, not an extra texture.
        float x=coord.x,z=coord.z;
        float Contact(float a,float b,float radius)=>Spot(new Vector3(a,0,b),radius);
        float edge=(index%6) switch {
            1=>Contact(Abs(x)-2.08f,z-.66f,.817f),
            2=>Contact(Abs(x)-1.84f,Abs(z)-1.06f,.721f),
            4=>Max(Contact(x+.745f,z+.575f,1.63f),Contact(Abs(x-1.237f)-.756f,z+.394f,.728f)),
            5=>Contact(Abs(x)-1.552f,z-.099f,.729f),
            _=>Contact(x,z+.527f,1.676f)
        };
        shade=Max(shade,edge);
        foreach(var item in grove)shade=Max(shade,.91f*Spot(p-item.prop.P,2.413f*item.prop.s));
        foreach(var stop in sites)shade=Max(shade,.97f*Spot(p-stop.point,1.78f*stop.size));
        return shade;
    }
    const float Tau=2*PI;
    static float Ease(float a,float b,float x)=>SmoothStep(0,1,InverseLerp(a,b,x));
    internal float Coast(float a){
        float seed=1.472f*index;
        float edge=Bay(bearing-a)+.024f*Sin(7*a+seed)+.014f*Cos(17*a-2*seed);
        edge=Clamp(edge,index==13?.601f:.69f,1.198f);
        // Keep the lawn beyond the front steps wide enough for a touchdown.
        float approach=Vector3.Dot(facing,Rad(a));
        return radius*Lerp(edge,Max(edge,1.033f),Ease(.76f,.918f,approach));
    }
    internal bool Contains(Vector3 world,float margin=0){
        var q=world-Center;
        return q.x*q.x+q.z*q.z<=Pow(Coast(Atan2(q.z,q.x))+margin,2);
    }
    float Height(Vector3 q){
        float r=Sqrt(q.x*q.x+q.z*q.z),u=r/radius;
        float x=Vector3.Dot(q,east),z=Vector3.Dot(q,facing);
        float gate=Ease(2.9f*PostScale,6.73f,Abs(x))*Ease(-1,4,z);
        float back=Ease(1,-5,z);
        float ridge=Max(gate,back)*Ease(1.61f,4.26f,r);
        float f=PerlinNoise(q.x*.136f+118+index*17,q.z*.136f+316);
        float big=PerlinNoise(q.x*.058f+76,q.z*.058f+41+index*11);
        float folds=Relief(x/radius,z/radius,u,big,f);
        float lawn=1-Ease(.83f,3.91f,Lane(q));
        float shelfFall=Ease(.8f,1,r/Coast(Atan2(q.z,q.x)));
        float rise=folds*(1-.454f*lawn)+IslandRelief.Humus(q.x,q.z,index%6);
        return Clamp(rise*ridge-.889f*shelfFall,-2.08f,6.23f);
    }
    internal float Surface(Vector3 p)=>shelf.y+Height(p-Center);
    internal Vector3 OnGround(Vector3 p){p.y=Surface(p);return p;}
    internal float Lane(Vector3 d){
        float s=Vector3.Dot(d,east),z=Vector3.Dot(d,facing);
        float ring=Track(s,z);
        float path=Abs(Sqrt(s*s+z*z)-ring);
        return Min(path,z>radius*.303f?Abs(s):100);
    }
    internal float Wear(Vector3 p){
        var q=p-Center;
        float edge=Coast(Atan2(q.z,q.x))-Sqrt(q.x*q.x+q.z*q.z);
        return Ease(1.55f,.35f,Lane(q))*Ease(.63f,2.01f,edge);
    }
    internal void Bake(Dictionary<string,Mesh> shapes,IslandContact contact){
        int count=Max(120,CeilToInt(radius*Tau/.71f));
        Vector3 Sample(float a,float r){
            var v=Rad(a)*(r*Coast(a)/radius);
            v.y=Height(v);
            return v;
        }
        var rim=new Vector3[count];
        for(int i=0;i<count;i++)rim[i]=Sample(i*Tau/count,radius);
        ForestFloor.Grid(rim,radius,.55f,Sample,out var bed,out var bedFaces);
        var marks=new Vector2[bed.Length];
        var colours=new Color32[bed.Length];
        for(int j=0;j<bed.Length;j++){
            var q=bed[j];
            float edge=Coast(Atan2(q.z,q.x))-Sqrt(q.x*q.x+q.z*q.z);
            float trail=Wear(Center+q);
            float light=.85f+.32f*PerlinNoise(16+q.x*.156f,54+q.z*.147f);
            float fringe=Ease(3.04f,.27f,edge);
            var ground=Color.Lerp(Dyes.grass,Dyes.shore,fringe*.94f);
            colours[j]=Color.Lerp(ground,Dyes.path,trail*.281f)*light;
            marks[j]=new Vector2(Occlusion(q),trail);
        }
        void Put(Place transform,Vector3[] points,Color32[] colors,int[] faces,Vector2[] paths=null){
            var local=new Vector3(1/transform.s,1/transform.h,1/transform.s);
            for(int i=0;i<points.Length;i++)points[i]=Vector3.Scale(points[i],local);
            contact.Read(transform.n,points,faces,colors);
            var result=new Mesh{name=transform.n,vertices=points,triangles=faces,colors32=colors};
            if(paths!=null)result.uv2=paths;
            result.RecalculateNormals();
            result.UploadMeshData(true);
            shapes.Add(transform.n,result);
        }
        Put(shelf,bed,colours,bedFaces,marks);

        // The upper cliff strip reuses the exact shore vertices. Scalloped
        // columns, dark interbeds and fluted keels close the underside.
        float[] widths={1,1.019f,1.008f,.962f,.953f,.97f,.894f,.817f,.82f,.727f,.52f,.44f,.206f};
        float[] depths={0,.031f,.071f,.132f,.152f,.199f,.32f,.411f,.454f,.556f,.665f,.72f,.884f};
        int last=(widths.Length-1)*count;
        var points=new Vector3[last+count+1];
        var ink=new Color32[points.Length];
        var faces=new int[(last*2+count)*3];
        int at=0;
        // Deep fluted lighthouse rocks, shallow harbour shelves and
        // alternating beds of fired clay have different cut profiles.
        int craft=index%6;
        float keel=radius*((craft switch{0=>1.036f,1=>.516f,2=>.65f,3=>.874f,4=>.721f,_=>.542f})+.031f*(index/6));
        for(int i=0;i<count;i++){
            float angle=i*Tau/count;
            var v=rim[i];
            float moss=Sin(6*angle+index);
            float flutes=.23f*Sin(8*angle+index)+.114f*Cos(19*angle)+.087f*Sin(37*angle-index);
            float tufa=.22f*Cos(4*angle+index*3)+.134f*Sin(11*angle+index)+.138f*Cos(31*angle);
            float slope=craft switch{
                0=>-.116f+.091f*Cos(angle*12),
                1=>-.124f*Sin(angle+index),
                2=>.076f*Cos(angle*5+index),
                3=>-.216f+.031f*Sin(angle*9),
                4=>.024f+.051f*Cos(5*angle+index),
                _=>-.125f+.05f*Cos(10*angle)
            };
            for(int j=0;j<widths.Length;j++){
                int k=j*count+i,next=j*count+(i+1)%count;
                float u=depths[j],fold=Sin(u*PI);
                float radial=widths[j]+fold*(.157f*tufa+slope);
                if(craft==4)radial+=fold*.073f*Sin(u*30.25f);
                var q=v*Max(.118f,radial);
                q.y=v.y*(1-u)-keel*u*(1+fold*flutes*.636f);
                points[k]=q;
                bool seam=j==4 || j==8 || j==10;
                var tint=Color.Lerp(Dyes.cliff,Dyes.shore,Ease(.22f,.03f,u+.051f*moss));
                float band=craft==4?.58f:craft==3?.41f:.22f;
                if(j==5 || j==9)tint=Color.Lerp(tint,Dyes.shore,band);
                ink[k]=tint*((seam?.62f:1.031f)*(.95f+tufa*.21f-.427f*u));
                if(j==0)continue;
                faces[at++]=k;faces[at++]=next;faces[at++]=next-count;
                faces[at++]=k;faces[at++]=next-count;faces[at++]=k-count;
            }
            faces[at++]=last+count;faces[at++]=last+(i+1)%count;faces[at++]=last+i;
        }
        points[last+count]=down*keel*1.15f;
        ink[last+count]=Dyes.cliff*.37f;
        Put(rock,points,ink,faces);
    }
    internal static int Near(Chart chart,Vector3 p,float margin){
        if(chart.rim==null || p.y< -40 || p.y>130)return -1;
        foreach(var island in chart.rim){
            float span=island.radius*1.21f+margin;
            if(Abs(island.shelf.x-p.x)>span || Abs(island.shelf.z-p.z)>span)continue;
            if(island.Contains(p,margin))return island.index;
        }
        return -1;
    }
}

internal sealed partial class IslandWoods {
    readonly Dictionary<Place,RimSurface> strandDyes=new();
    readonly Dictionary<Place,RimSurface.Growth> outerTrees=new Dictionary<Place,RimSurface.Growth>();
    internal void RootRims(Chart chart){
        var list=new List<Place>(chart.props);
        foreach(var rim in chart.rim){
            strandDyes[rim.shelf]=rim;
            strandDyes[rim.Bedrock]=rim;
        }
        foreach(var rim in chart.rim)foreach(var item in rim.grove){
            int id=item.species;
            int model=id==0?item.seed%3:3+(id-1)*Forms+item.seed%Forms;
            if(item.prop!=rim.tree)list.Add(item.prop);
            variants[item.prop]=model;
            outerTrees[item.prop]=item;
        }
        chart.props=list.ToArray();
    }
    internal void BindRim(Place a,Transform t){
        if(strandDyes.TryGetValue(a,out var island)){
            var property=new MaterialPropertyBlock();
            island.Light(property,true);
            t.GetComponent<MeshRenderer>().SetPropertyBlock(property);
            return;
        }
        if(!outerTrees.TryGetValue(a,out var item))return;
        item.view=t;item.Show(this,Vector3.zero);
    }
}
