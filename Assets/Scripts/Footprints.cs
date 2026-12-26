using UnityEngine;
using UnityEngine.Rendering;

// Reuse one mesh. Fit a small grid to each sole so heel and toe can lie on
// different ground triangles, especially on the lip of a watercourse.
public sealed class Footprints {
    const int Capacity=144;
    const int Columns=3,Rows=5;
    public const int PatchPoints=Columns*Rows;
    readonly Vector3[] points=new Vector3[Capacity*PatchPoints];
    readonly Vector2[] uv=new Vector2[Capacity*PatchPoints];
    readonly Color32[] colors=new Color32[Capacity*PatchPoints];
    readonly Material material;
    readonly Mesh mesh;
    readonly IslandPools lakes;
    readonly IslandPaths paths;
    sealed class Track {
        public Vector3 last;
        public bool touching,valid;
        public int planted;
        public float wet;
    }
    readonly Track local=new Track(),remote=new Track();
    int cursor;
    float clock;
    bool dirty;
    public Footprints(Meadow world){
        lakes=world.pools;paths=world.trees.paths;
        var obj=new GameObject("Footprints");
        mesh=new Mesh{name="Contact marks"};mesh.MarkDynamic();
        mesh.vertices=points;
        var triangles=new int[Capacity*(Columns-1)*(Rows-1)*6];
        int f=0;
        for(int i=0;i<Capacity;i++)
        for(int row=1;row<Rows;row++)
        for(int col=1;col<Columns;col++){
            int k=i*PatchPoints+row*Columns+col;
            triangles[f++]=k-Columns-1;triangles[f++]=k-1;triangles[f++]=k;
            triangles[f++]=k-Columns-1;triangles[f++]=k;triangles[f++]=k-Columns;
        }
        mesh.triangles=triangles;
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=obj.AddComponent<MeshRenderer>();r.shadowCastingMode=ShadowCastingMode.Off;
        r.sharedMaterial=material=new Material(Resources.Load<Shader>("Footprint"));
    }
    void Stamp(Track trail,Spirit who,int side){
        Vector3 foot=who.Sole(side);
        if(!Physics.Raycast(foot+Vector3.up*.10f,Vector3.down,out var h,.198f,
            1<<IslandContact.Layer,QueryTriggerInteraction.Ignore)||h.normal.y<.59f)return;
        var lake=lakes.At(h.point);
        if(lake!=null && h.point.y<lake.level+.012f)return;
        string type=h.collider.name;
        bool soft=type.StartsWith("Field",System.StringComparison.Ordinal)||type==HiddenCove.Name;
        if(!soft && h.point.y>130){
            int haven=CloudHavens.Nearby(h.point);
            soft=haven>=0 && type==CloudHavens.Names[haven];
        }
        if(type=="The sky gate and hanging gardens"){
            for(int i=0;i<SkyIslands.Ledges.Length;i++){
                var d=h.point-SkyIslands.Ledges[i];
                if(Mathf.Abs(d.y)<.06f && d.sqrMagnitude<SkyIslands.Radii[i]*SkyIslands.Radii[i]*1.5f){
                    soft=true;break;
                }
            }
        }
        bool wood=type=="RootSpan"||type=="避风栈桥";
        if(!soft&&!wood && trail.wet<.035f)return;
        float shore=lake!=null?Mathf.Clamp01(1-(h.point.y-lake.level)*2):0;
        float wear=type==HiddenCove.Name?IslandPaths.Cove.Wear(h.point):
            soft && type.Length==6 && type[5]>='0' && type[5]<='5'?paths.Route(type[5]-'0').Wear(h.point):0;
        float wet=Mathf.Max(trail.wet,shore);
        float duration=soft?Mathf.Lerp(6+wear*9,24,wet):wood?6:4;
        float depth=soft?.44f+.18f*wear+.20f*wet:wood?.22f+.34f*wet:.55f*wet;
        var forward=Vector3.ProjectOnPlane(who.root.forward,h.normal).normalized;
        var right=Vector3.Cross(h.normal,forward);
        int start=cursor*PatchPoints;
        var surface=h.collider;
        for(int j=0;j<PatchPoints;j++){
            float x=(j%Columns)*(2f/(Columns-1))-1,z=(j/Columns)*(2f/(Rows-1))-1;
            var point=h.point+right*(x*.078f)+forward*(z*.148f);
            float opacity=depth;
            if(j!=PatchPoints/2){
                var ray=new Ray(point+h.normal*.062f,-h.normal);
                if(surface.Raycast(ray,out var sample,.124f) && Vector3.Dot(sample.normal,h.normal)>.71f)
                    point=sample.point;
                else opacity=0;
            }
            points[start+j]=point+h.normal*.0028f;
            uv[start+j]=new Vector2(clock,duration);
            colors[start+j]=new Color(x*(side==0?1:-1)*.5f+.5f,z*.5f+.5f,wet,opacity);
        }
        cursor=(cursor+1)%Capacity;dirty=true;
    }
    void Trace(Track trail,Spirit who,bool ground){
        var p=who.root.position;
        bool cut=!trail.valid || (p-trail.last).sqrMagnitude>9;
        if(cut){trail.wet=0;trail.touching=false;trail.planted=0;}
        trail.valid=true;trail.last=p;
        var l=lakes.At(p);
        if(l!=null&&p.y<l.level+.12f&&p.y>l.level-2){trail.wet=1;ground=false;}
        var ahead=who.root.forward;
        bool self=trail==local;
        int planted=0;
        for(int i=0;i<2;i++){
            var q=who.Sole(i);
            var key=self?(i==0?"_SoleL":"_SoleR"):(i==0?"_GuestL":"_GuestR");
            Shader.SetGlobalVector(key,new Vector4(q.x,q.y,q.z,i==0?ahead.x:ahead.z));
            if(!ground)continue;
            int bit=1<<i;
            if(who.Planted(i))planted|=bit;
            // Stamp once at heel strike, never on every frame of support.
            if(!cut && (!trail.touching || ((planted&~trail.planted)&bit)!=0))Stamp(trail,who,i);
        }
        trail.planted=planted;
        trail.touching=ground;
    }
    public void Step(float dt,Spirit self,bool grounded,Spirit guest,bool paired,bool guestGrounded){
        clock+=dt;local.wet=Mathf.Max(0,local.wet-dt*.16f);remote.wet=Mathf.Max(0,remote.wet-dt*.16f);
        Trace(local,self,grounded);
        if(paired)Trace(remote,guest,guestGrounded);else remote.valid=false;
        if(dirty){
            mesh.vertices=points;mesh.colors32=colors;mesh.uv=uv;mesh.RecalculateBounds();dirty=false;
        }
        material.SetFloat("_Now",clock);
    }
}
