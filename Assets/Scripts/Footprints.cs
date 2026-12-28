using UnityEngine;
using UnityEngine.Rendering;

// An air wake follows the middle of the glide. Conform its soft patches to
// the ground and reuse the mesh across both players, even at the waterline.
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
    readonly Chart chart;
    sealed class Track {
        public Vector3 last,centre;
        public bool touching,valid;
        public float wet;
        public readonly int[] contacts=new int[2];
    }
    readonly Track local=new Track(),remote=new Track();
    int cursor;
    float clock;
    bool dirty;
    public Footprints(Meadow world){
        lakes=world.pools;paths=world.trees.paths;chart=world.chart;
        var obj=new GameObject("Footprints");
        mesh=new Mesh{name="Hover wake"};mesh.MarkDynamic();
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
    void Sweep(Track trail,Spirit who,FootTravel.Leg foot=null){
        bool stamp=foot!=null;
        var centre=stamp?foot.sole+foot.soleTurn*Vector3.forward*.048f:who.root.position;
        if(!Physics.Raycast(centre+Vector3.up*.18f,Vector3.down,out var h,.32f,
            1<<IslandContact.Layer,QueryTriggerInteraction.Ignore)||h.normal.y<.59f)return;
        var lake=lakes.At(h.point);
        if(lake!=null && h.point.y<lake.level+.012f)return;
        string type=h.collider.name;
        bool soft=type.StartsWith("Field",System.StringComparison.Ordinal)||type==HiddenCove.Name;
        if(!soft && h.point.y>130){
            int haven=CloudHavens.Nearby(h.point);
            soft=haven>=0 && type==CloudHavens.Names[haven] ||
                type.StartsWith("Upper garden ",System.StringComparison.Ordinal) && SkyIslands.Nearby(h.point)>=0;
        }
        if(type=="The sky gate and hanging gardens"){
            for(int i=0;i<SkyIslands.HighGardens;i++){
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
        if(soft && type.StartsWith("FieldFar",System.StringComparison.Ordinal)){
            int i=RimSurface.Near(chart,h.point,.22f);
            if(i>=0)wear=chart.rim[i].Wear(h.point);
        }
        float wet=Mathf.Max(trail.wet,shore);
        float duration=soft?Mathf.Lerp(.67f+wear*.23f,1.14f,wet):wood?.62f:.48f;
        float depth=soft?.18f+.056f*wear+.13f*wet:wood?.13f+.16f*wet:.18f*wet;
        if(stamp)duration*=2.05f;
        var forward=Vector3.ProjectOnPlane(stamp?foot.soleTurn*Vector3.forward:who.root.forward,h.normal).normalized;
        var right=Vector3.Cross(h.normal,forward);
        float width=stamp?.075f*foot.side:.26f;
        float length=stamp?.136f:.38f;
        // Two non-overlapping ranges in the existing wetness channel
        // distinguish individual footprints from the broad flight wake.
        float surfaceMark=wet*.46f+(stamp?.54f:0);
        int start=cursor*PatchPoints;
        var surface=h.collider;
        for(int j=0;j<PatchPoints;j++){
            float x=(j%Columns)*(2f/(Columns-1))-1,z=(j/Columns)*(2f/(Rows-1))-1;
            var point=h.point+right*(x*width)+forward*(z*length);
            float opacity=depth;
            if(j!=PatchPoints/2){
                var ray=new Ray(point+h.normal*.062f,-h.normal);
                if(surface.Raycast(ray,out var sample,.124f) && Vector3.Dot(sample.normal,h.normal)>.71f)
                    point=sample.point;
                else opacity=0;
            }
            points[start+j]=point+h.normal*.0028f;
            uv[start+j]=new Vector2(clock,duration);
            colors[start+j]=new Color(x*.5f+.5f,z*.5f+.5f,surfaceMark,opacity);
        }
        cursor=(cursor+1)%Capacity;dirty=true;
    }
    void Trace(Track trail,Spirit who,bool ground){
        var p=who.root.position;
        bool cut=!trail.valid || (p-trail.last).sqrMagnitude>9;
        if(cut){trail.wet=0;trail.touching=false;}
        trail.valid=true;trail.last=p;
        var l=lakes.At(p);
        if(l!=null&&p.y<l.level+.12f&&p.y>l.level-2){trail.wet=1;ground=false;}
        bool self=trail==local;
        for(int i=0;i<2;i++){
            var foot=who.stride.feet[i];
            if(ground && !cut && who.Walking && foot.planted && trail.contacts[i]!=foot.serial)
                Sweep(trail,who,foot);
            trail.contacts[i]=foot.serial;
            var side=who.CostumeRig.sides[i];
            var q=side.Heel;
            var segment=side.Tip-q;
            var ends=self?(i==0?"_ToesL":"_ToesR"):(i==0?"_OtherToesL":"_OtherToesR");
            var key=self?(i==0?"_SoleL":"_SoleR"):(i==0?"_GuestL":"_GuestR");
            Shader.SetGlobalVector(key,new Vector4(q.x,q.y,q.z,1f/Mathf.Max(.001f,segment.sqrMagnitude)));
            Shader.SetGlobalVector(ends,new Vector4(segment.x,segment.y,segment.z,1));
        }
        if(!ground || !trail.touching)trail.centre=p;
        var delta=p-trail.centre;
        delta.y=0;
        if(ground && !who.Walking && delta.sqrMagnitude>.26f*.26f){
            Sweep(trail,who);
            trail.centre=p;
        }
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
