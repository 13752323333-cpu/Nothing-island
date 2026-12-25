using UnityEngine;

// A short history in world space lets a blade finish its bend after a player
// passes. Nothing gets attached to the camera or allocated in the frame loop.
public sealed class MeadowWake {
    sealed class Trail {
        readonly Vector4[] samples=new Vector4[16];
        int cursor;
        public bool valid;
        public Vector3 last;
        public float energy,age,lastDrop;
        public Vector4 Past(int n)=>samples[(cursor-n)&15];
        public void Update(Vector3 p,float dt){
            Vector3 diff=p-last;
            if(!valid || diff.sqrMagnitude>9){
                for(int i=0;i<samples.Length;i++)samples[i]=new Vector4(p.x,p.y,p.z,0);
                valid=true;energy=age=lastDrop=0;
            }else{
                float speed=new Vector2(diff.x,diff.z).magnitude/Mathf.Max(.001f,dt);
                energy=Mathf.MoveTowards(energy,Mathf.Clamp01(speed*.23f),dt*(speed>1?11:3));
                age+=dt;
                while(age>=.035f){
                    cursor=(cursor+1)&15;
                    samples[cursor]=new Vector4(p.x,p.y,p.z,energy);
                    age-=.035f;
                }
            }
            last=p;
        }
        public Vector4 Now=>new Vector4(last.x,last.y,last.z,energy);
    }
    readonly Trail local=new Trail(),guest=new Trail();
    readonly Vector4[] drops=new Vector4[8];
    int drop;
    float lastRipple=-5;
    public Vector3 Heading {get;private set;}
    public float Delta {get;private set;}
    public Vector3 Nearest(Vector3 q,Vector3 p)=>guest.valid &&
        (q-guest.last).sqrMagnitude<(q-p).sqrMagnitude?guest.last:p;
    Material water;
    IslandPools lakes;
    public void Bind(Material pool,IslandPools basins){water=pool;lakes=basins;Clear();}
    public void Clear(){
        local.valid=guest.valid=false;
        System.Array.Clear(drops,0,drops.Length);
        Publish();
    }
    void Trace(Trail trail,Vector3 p,float t,float dt){
        var lake=lakes.At(p);
        bool entering=lake!=null && trail.valid && trail.last.y>lake.level+.16f;
        trail.Update(p,dt);
        trail.lastDrop-=dt;
        if(lake==null || p.y>lake.level+.16f || p.y<lake.level-1.52f)return;
        if(trail.lastDrop>0 || (!entering && trail.energy<.13f))return;
        drops[drop]=new Vector4(p.x,p.z,t,entering?1:trail.energy);
        lastRipple=t;drop=(drop+1)%drops.Length;
        trail.lastDrop=.155f;
    }
    public void Tick(float t,float dt,Vector3 p,bool paired,Vector3 other){
        Delta=dt;
        var path=p-local.last;path.y=0;
        Heading=local.valid && path.sqrMagnitude<9?path.normalized:Vector3.zero;
        Trace(local,p,t,dt);
        if(paired)Trace(guest,other,t,dt);
        else guest.valid=false;
        water.SetFloat("_HasRipples",t-lastRipple<1.15f?1:0);
        Publish();
    }
    void Publish(){
        var off=new Vector4(0,-500,0,0);
        Shader.SetGlobalVector("_BrushNow",local.valid?local.Now:off);
        Shader.SetGlobalVector("_BrushNear",local.valid?local.Past(3):off);
        Shader.SetGlobalVector("_BrushFar",local.valid?local.Past(9):off);
        Shader.SetGlobalVector("_BrushGuest",guest.valid?guest.Now:off);
        Shader.SetGlobalVector("_BrushTail",guest.valid?guest.Past(5):off);
        water.SetVectorArray("_Ripples",drops);
    }

    // UV0.x is flexibility, UV0.y the maximum bend in metres. World grass
    // contains independent triangular blades and flower fans in a single mesh.
    public static void Prepare(string name,Mesh mesh,Vector3[] p,int[] indices){
        bool grass=name.StartsWith("Grass"),cap=name=="Mistcap"||name=="Honeycap";
        if(!grass&&!cap&&name!="Fern"&&name!="Sedge")return;
        var bend=new Vector2[p.Length];
        if(grass){
            // Flower heads follow the tip. Mark only the two matching low
            // endpoints of each blade/stem as fixed, regardless of index order.
            for(int i=0;i<p.Length;i++)bend[i]=new Vector2(1,.29f);
            for(int i=0;i<indices.Length;i+=3){
                for(int j=0;j<3;j++){
                    int a=indices[i+j],b=indices[i+(j+1)%3],tip=indices[i+(j+2)%3];
                    if(Mathf.Abs(p[a].y-p[b].y)>.0001f || Mathf.Abs(p[a].z-p[b].z)>.0001f)continue;
                    float height=p[tip].y-p[a].y;
                    if(height<.06f)continue;
                    bend[a]=bend[b]=Vector2.zero;
                    if(Mathf.Abs(p[a].x-p[b].x)>.05f)bend[tip]=new Vector2(1,height*.86f);
                    break;
                }
            }
        }else{
            float extent=cap?.85f:name=="Fern"?.42f:.53f;
            for(int i=0;i<p.Length;i++)
                bend[i]=new Vector2(Mathf.SmoothStep(0,1,p[i].y/extent),cap?.155f:.41f);
        }
        mesh.uv=bend;
        var box=mesh.bounds;box.Expand(1.1f);mesh.bounds=box;
    }
}
