using UnityEngine;
using UnityEngine.Rendering;

// Small terrain-aligned contact marks. Reuse a single mesh and a fixed number
// of quads. Each foot gets its own surface test on slopes and at shorelines.
public sealed class Footprints {
    const int Capacity=144;
    readonly Vector3[] points=new Vector3[Capacity*4];
    readonly Vector2[] uv=new Vector2[Capacity*4];
    readonly Color32[] colors=new Color32[Capacity*4];
    readonly Material material;
    readonly Mesh mesh;
    readonly IslandPools lakes;
    readonly Chart chart;
    sealed class Track {
        public Vector3 last;
        public bool touching;
        public float wet;
    }
    readonly Track local=new Track(),remote=new Track();
    int cursor;
    float clock;
    bool dirty;
    public Footprints(Meadow world){
        lakes=world.pools;chart=world.chart;
        var obj=new GameObject("Footprints");
        mesh=new Mesh{name="Contact marks"};mesh.MarkDynamic();
        mesh.vertices=points;
        var triangles=new int[Capacity*6];
        for(int i=0;i<Capacity;i++){
            int f=i*6,k=i*4;
            triangles[f]=k;triangles[f+1]=k+2;triangles[f+2]=k+1;
            triangles[f+3]=k;triangles[f+4]=k+3;triangles[f+5]=k+2;
        }
        mesh.triangles=triangles;
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=obj.AddComponent<MeshRenderer>();r.shadowCastingMode=ShadowCastingMode.Off;
        r.sharedMaterial=material=new Material(Resources.Load<Shader>("Footprint"));
    }
    void Stamp(Track trail,Spirit who,int side){
        Vector3 foot=who.Sole(side);
        if(!Physics.Raycast(foot+Vector3.up*.14f,Vector3.down,out var h,.32f,
            1<<IslandContact.Layer,QueryTriggerInteraction.Ignore)||h.normal.y<.59f)return;
        var lake=lakes.At(h.point);
        if(lake!=null && h.point.y<lake.level+.012f)return;
        string type=h.collider.name;
        bool soft=type.StartsWith("Field"),wood=type=="RootSpan";
        if(!soft&&!wood && trail.wet<.035f)return;
        float shore=lake!=null?Mathf.Clamp01(1-(h.point.y-lake.level)*2):0;
        bool path=false;
        if(soft){
            chart.Floor(h.point,out int index);
            if(index>=0){
                var a=chart.islands[index];
                path=Mathf.Abs(h.point.x-a.x-1.47f*Mathf.Sin((h.point.z-a.z)*.32f))<1.35f;
            }
        }
        float wet=Mathf.Max(trail.wet,shore);
        float duration=soft?Mathf.Lerp(path?15:6,24,wet):wood?6:4;
        float depth=soft?(path?.59f:.34f)+.26f*wet:wood?.36f+.22f*wet:.48f*wet;
        var forward=Vector3.ProjectOnPlane(who.root.forward,h.normal).normalized;
        var right=Vector3.Cross(h.normal,forward);
        int start=cursor*4;
        for(int j=0;j<4;j++){
            float x=(j==0||j==3)?-1:1,z=j<2?-1:1;
            points[start+j]=h.point+h.normal*.009f+right*(x*.073f)+forward*(z*.15f);
            uv[start+j]=new Vector2(clock,duration);
            colors[start+j]=new Color(x*(side==0?1:-1)*.5f+.5f,z*.5f+.5f,wet,depth);
        }
        cursor=(cursor+1)%Capacity;dirty=true;
    }
    void Trace(Track trail,Spirit who,bool ground){
        var p=who.root.position;
        var l=lakes.At(p);
        if(l!=null&&p.y<l.level+.12f){trail.wet=1;ground=false;}
        if(ground && (!trail.touching || (p-trail.last).sqrMagnitude>.78f*.78f)){
            Stamp(trail,who,0);Stamp(trail,who,1);trail.last=p;
        }
        trail.touching=ground;
    }
    public void Step(float dt,Spirit self,bool grounded,Spirit guest,bool paired,bool guestGrounded){
        clock+=dt;local.wet=Mathf.Max(0,local.wet-dt*.16f);remote.wet=Mathf.Max(0,remote.wet-dt*.16f);
        Trace(local,self,grounded);
        if(paired)Trace(remote,guest,guestGrounded);else remote.touching=false;
        if(dirty){
            mesh.vertices=points;mesh.colors32=colors;mesh.uv=uv;mesh.RecalculateBounds();dirty=false;
        }
        material.SetFloat("_Now",clock);
    }
}
