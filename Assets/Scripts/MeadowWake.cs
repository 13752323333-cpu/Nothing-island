using UnityEngine;

// A short history in world space lets a blade finish its bend after a player
// passes. Nothing gets attached to the camera or allocated in the frame loop.
public sealed class MeadowWake {
    sealed class Trail {
        const float Interval=.045f;
        readonly Vector4[] samples=new Vector4[24];
        int cursor;
        public bool valid;
        public Vector3 last,heading;
        public float energy,age,lastDrop;
        public Vector4 Past(int n)=>samples[(cursor-n+samples.Length)%samples.Length];
        public bool Update(Vector3 p,float dt){
            Vector3 diff=p-last;
            bool cut=!valid || dt>.25f || diff.sqrMagnitude>9;
            if(cut){
                for(int i=0;i<samples.Length;i++)samples[i]=new Vector4(p.x,p.y,p.z,0);
                valid=true;energy=age=lastDrop=0;heading=Vector3.zero;
            }else if(dt>0){
                heading=new Vector3(diff.x,0,diff.z).normalized;
                float speed=diff.magnitude/dt;
                energy=Mathf.MoveTowards(energy,Mathf.Clamp01(speed*.23f),dt*(speed>1?11:3));
                age+=dt;
                while(age>=Interval){
                    age-=Interval;
                    var sample=p-diff*(age/dt);
                    cursor=(cursor+1)%samples.Length;
                    samples[cursor]=new Vector4(sample.x,sample.y,sample.z,energy);
                }
            }
            last=p;
            return !cut;
        }
        public Vector4 Now=>new Vector4(last.x,last.y,last.z,energy);
    }
    readonly Trail local=new Trail(),guest=new Trail();
    readonly Vector4[] drops=new Vector4[16];
    int drop;
    float lastRipple=-5;
    public float Delta {get;private set;}
    internal bool Guest(out Vector3 p){p=guest.last;return guest.valid;}
    internal Vector3 Nearest(Vector3 q,Vector3 p,out Vector3 heading){
        bool friend=guest.valid && (q-guest.last).sqrMagnitude<(q-p).sqrMagnitude;
        heading=friend?guest.heading:local.heading;
        return friend?guest.last:p;
    }
    Material water;
    IslandPools lakes;
    public void Bind(Material pool,IslandPools basins){water=pool;lakes=basins;Clear();}
    public void Clear(){
        local.valid=guest.valid=false;
        lastRipple=-5;drop=0;
        System.Array.Clear(drops,0,drops.Length);
        if(water)water.SetFloat("_HasRipples",0);
        Publish();
    }
    void Trace(Trail trail,Vector3 p,float t,float dt){
        var lake=lakes.At(p);
        bool entering=lake!=null && trail.valid && trail.last.y>lake.level+.16f;
        if(!trail.Update(p,dt) || dt<=0)return;
        trail.lastDrop-=dt;
        if(lake==null || p.y>lake.level+.16f || p.y<lake.level-1.52f)return;
        if(trail.lastDrop>0 || (!entering && trail.energy<.08f))return;
        Ripple(p,t,entering?1:trail.energy);
        trail.lastDrop=.155f;
    }
    // The rider's feet are above water. Sample the moving blade instead
    // of widening the threshold and treating low flight as swimming.
    internal void Ripple(Vector3 p,float t,float energy){
        drops[drop]=new Vector4(p.x,p.z,t,energy);
        lastRipple=t;drop=(drop+1)%drops.Length;
    }
    public void Tick(float t,float dt,Vector3 p,bool paired,Vector3 other){
        // The guest clock is aligned to the host on join. Never replay old
        // splashes later when the new clock catches up.
        if(t<lastRipple)Clear();
        Delta=dt;
        Trace(local,p,t,dt);
        if(paired)Trace(guest,other,t,dt);
        else guest.valid=false;
        water.SetFloat("_HasRipples",t-lastRipple<1.15f?1:0);
        Publish();
    }
    void Publish(){
        var off=new Vector4(0,-500,0,0);
        Shader.SetGlobalFloat("_WakeActors",guest.valid?2:local.valid?1:0);
        Shader.SetGlobalVector("_BrushNow",local.valid?local.Now:off);
        Shader.SetGlobalVector("_BrushNear",local.valid?local.Past(2):off);
        Shader.SetGlobalVector("_BrushFar",local.valid?local.Past(8):off);
        Shader.SetGlobalVector("_BrushEnd",local.valid?local.Past(18):off);
        Shader.SetGlobalVector("_BrushGuest",guest.valid?guest.Now:off);
        Shader.SetGlobalVector("_BrushTail",guest.valid?guest.Past(2):off);
        Shader.SetGlobalVector("_GuestFar",guest.valid?guest.Past(8):off);
        Shader.SetGlobalVector("_GuestEnd",guest.valid?guest.Past(18):off);
        if(water)water.SetVectorArray("_Ripples",drops);
    }

    public static void Prepare(string name,Mesh mesh,Vector3[] p){
        bool cap=name=="Mistcap"||name=="Honeycap";
        bool pad=name=="Pads";
        if(!cap&&!pad&&name!="Fern"&&name!="Sedge")return;
        var bend=new Vector2[p.Length];
        float extent=cap?.85f:name=="Fern"?.42f:.53f;
        for(int i=0;i<p.Length;i++)
            bend[i]=pad?new Vector2(1,.21f):new Vector2(Mathf.SmoothStep(0,1,p[i].y/extent),cap?.155f:.41f);
        mesh.uv=bend;
        var box=mesh.bounds;box.Expand(1.35f);mesh.bounds=box;
    }
}
