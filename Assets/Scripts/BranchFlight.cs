using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class ForestMesh {
    internal readonly List<BranchFlight.Limb> limbs=new List<BranchFlight.Limb>();

    // Keep the whole painted sweep. Only the thick continuous base goes into
    // the static collider. Reuse four vertices from each ring, cap both ends.
    public void Bough(Vector3[] nodes,float[] radii,Color bark,int sides,int kind,bool solid=true){
        int first=p.Count,stride=sides+1,last=0;
        Sweep(nodes,radii,bark,sides,kind);
        for(int j=1;j<nodes.Length;j++){
            if(solid && j==last+1 && radii[j]>=.20f)last=j;
            else limbs.Add(new BranchFlight.Limb(nodes[j-1],nodes[j],radii[j-1]));
        }
        if(last==0)return;
        int At(int row,int i)=>first+row*stride+((i%4)*sides+2)/4;
        for(int j=0;j<last;j++)for(int i=0;i<4;i++){
            int a=At(j,i),b=At(j,i+1),c=At(j+1,i+1),d=At(j+1,i);
            Hull(a,b,c);Hull(a,c,d);
        }
        for(int i=1;i<3;i++){
            Hull(At(0,0),At(0,i+1),At(0,i));
            Hull(At(last,0),At(last,i),At(last,i+1));
        }
    }
}

// Per world, independent of render LOD. Only a local pilot samples this index.
internal sealed class BranchFlight {
    internal readonly struct Limb {
        internal readonly Vector3 a,b;
        internal readonly float radius;
        internal Limb(Vector3 start,Vector3 end,float thickness){a=start;b=end;radius=thickness;}
        internal Vector3 From(Vector3 q){
            Vector3 ab=b-a;
            return q-a-ab*Clamp01(Vector3.Dot(q-a,ab)/Max(.0001f,ab.sqrMagnitude));
        }
    }

    readonly HashSet<Collider> trees=new HashSet<Collider>();
    readonly List<Limb> limbs=new List<Limb>();
    readonly Dictionary<Vector2Int,List<int>> cells=new Dictionary<Vector2Int,List<int>>();
    static Vector2Int Cell(Vector3 p)=>new Vector2Int(FloorToInt(p.x/8),FloorToInt(p.z/8));
    internal void Register(Collider tree,List<Limb> soft){
        if(!tree)return;
        trees.Add(tree);
        var tr=tree.transform;
        if(soft==null){
            // Sculpted elders already ship with a bole-only hull.
            var basePoint=tr.position;
            var crown=basePoint+Vector3.up*Max(7,tree.bounds.size.y*.66f);
            for(int j=0;j<6;j++){
                var end=Quaternion.Euler(0,60*j,0)*Vector3.forward*4;
                Index(new Limb(crown,crown+end+Vector3.up*(j%3),.04f));
            }
            return;
        }
        var matrix=tr.localToWorldMatrix;
        foreach(var limb in soft)
            Index(new Limb(matrix.MultiplyPoint3x4(limb.a),matrix.MultiplyPoint3x4(limb.b),limb.radius*tr.lossyScale.x));
    }
    void Index(Limb limb){
        // Include the maximum prediction distance and the leaf brush radius.
        var min=Cell(Vector3.Min(limb.a,limb.b)-Vector3.one*5.5f);
        var max=Cell(Vector3.Max(limb.a,limb.b)+Vector3.one*5.5f);
        for(int x=min.x;x<=max.x;x++)for(int y=min.y;y<=max.y;y++){
            var key=new Vector2Int(x,y);
            if(!cells.TryGetValue(key,out var list))cells.Add(key,list=new List<int>());
            list.Add(limbs.Count);
        }
        limbs.Add(limb);
    }

    const int Mask=1<<IslandContact.Layer;
    static bool Probe(Vector3 feet,Vector3 dir,float distance,out RaycastHit hit)=>
        Physics.CapsuleCast(feet+Vector3.up*.51f,feet+Vector3.up*1.43f,.506f,
            dir,out hit,distance,Mask,QueryTriggerInteraction.Ignore);
    static float Room(Vector3 feet,Vector3 dir)=>Probe(feet,dir,1.6f,out var hit)?hit.distance:1.6f;
    Vector3 previous,command,escape;
    float stuck,hold,lastSpeed;
    internal float Brush {get;private set;}
    internal void Reset(){
        stuck=hold=lastSpeed=Brush=0;
        command=escape=Vector3.zero;
    }

    // Adjust the requested step only. Never write to the input velocity, warp
    // the controller, change its collision layer or borrow the camera heading.
    internal Vector3 Guide(Vector3 feet,Vector3 motion,Vector3 input,float dt,float ceiling){
        float speed=motion.magnitude;
        if(speed<.15f || input.sqrMagnitude<.01f || Vector3.Dot(motion,input)<=0){Reset();return motion;}
        var dir=motion/speed;
        var delta=feet-previous;
        if(Vector3.Dot(command,input.normalized)<.8f || delta.sqrMagnitude>16)Reset();
        previous=feet;command=input.normalized;
        float look=Clamp(speed*.22f,1.5f,4);
        bool blocked=Probe(feet,dir,look,out var hit) && trees.Contains(hit.collider);
        stuck=blocked && lastSpeed>0 && delta.magnitude<lastSpeed*dt*.18f?stuck+dt:0;
        lastSpeed=speed;
        var center=feet+Vector3.up*1.04f;
        var ahead=center+dir*Min(look,2);
        var offset=Vector3.zero;
        float touch=0,weight=0;
        if(cells.TryGetValue(Cell(feet),out var list)){
            for(int i=0;i<list.Count;i++){
                var limb=limbs[list[i]];
                if(center.y<Min(limb.a.y,limb.b.y)-4 || center.y>Max(limb.a.y,limb.b.y)+4)continue;
                float near=limb.From(center).sqrMagnitude;
                touch=Max(touch,Clamp01(1-near/2.25f));
                if(limb.radius<.10f)continue;
                var diff=limb.From(ahead);
                float w=Clamp01(1-diff.sqrMagnitude/1.7f);
                if(w<=weight || diff.sqrMagnitude>=near)continue;
                weight=w;
                offset=Vector3.ProjectOnPlane(diff,dir).normalized*(w*.23f);
            }
        }
        Brush=MoveTowards(Brush,touch,dt*(touch>Brush?10:3));
        if(blocked){
            var tangent=Vector3.ProjectOnPlane(dir,hit.normal);
            bool trapped=stuck>=.25f;
            if(hold<=0 || trapped){
                var side=Vector3.Cross(Vector3.up,dir).normalized;
                if(side.sqrMagnitude<.1f)side=Vector3.right;
                if(tangent.sqrMagnitude>.08f && !trapped)escape=tangent.normalized;
                else{
                    float left=Room(feet,-side),right=Room(feet,side);
                    escape=right>=left?side:-side;
                    if(trapped){
                        // Probe alternate exits only on a stall. The motor still
                        // sweeps each step against roofs, ground and the ceiling.
                        float best=Max(left,right);
                        if(input.y>=0 && Min(ceiling-feet.y,Room(feet,Vector3.up))>best+.05f)
                            escape=Vector3.up;
                        else if(input.y<=0 && Room(feet,Vector3.down)>best+.05f)
                            escape=Vector3.down;
                        else if(best<.18f && Room(feet,-dir)>.35f)escape=-dir;
                        stuck=0;
                    }
                }
                hold=trapped?.24f:.15f;
            }
            float blend=SmoothStep(.22f,1,1-hit.distance/look);
            if(Vector3.Dot(dir,escape)<-.8f)blend=1;
            offset=(escape-dir)*blend;
        }
        hold=Max(0,hold-dt);
        var result=(dir+offset).normalized*speed;
        if(input.y>0)result.y=Max(0,result.y);
        if(input.y<0)result.y=Min(0,result.y);
        if(input.y==0)result.y=Clamp(result.y,-3,3);
        result.y=Min(result.y,Max(0,(ceiling-feet.y)*4));
        return result;
    }

    // Eight slots shared by every tree. No GameObjects or physics per leaf.
    readonly Vector3[] leaves=new Vector3[8];
    readonly float[] life=new float[8];
    static readonly int Wake=Shader.PropertyToID("_BranchWake");
    Mesh leaf;
    float next;
    int slot;
    internal void Draw(Vector3 p,float speed,float time,float dt,Material wood,bool active){
        var center=p+Vector3.up*1.14f;
        Shader.SetGlobalVector(Wake,new Vector4(center.x,center.y,center.z,active?1:0));
        if(!active || speed<.2f)Reset();
        if(active && Brush>.35f && speed>8 && time>=next){
            if(!leaf){
                var mesh=new ForestMesh(548);
                mesh.Vane(Vector3.zero,Vector3.forward*.155f,Vector3.right*.049f,Vector3.up*.032f,
                    new Color(.21f,.38f,.12f),new Color(.62f,.69f,.24f),1);
                leaf=mesh.Bake("Loose leaf");
            }
            next=time+.17f;
            leaves[slot]=center+new Vector3(.38f*Sin(slot*13),.56f,.31f*Cos(slot*4));
            life[slot]=1.27f;
            slot=(slot+1)%life.Length;
        }
        for(int j=0;j<life.Length;j++){
            if(life[j]<=0)continue;
            life[j]-=dt;
            float t=time*6+j*17;
            leaves[j]+=new Vector3(.43f*Sin(t),-.75f,.32f*Cos(t))*dt;
            var pose=Matrix4x4.TRS(leaves[j],Quaternion.Euler(54*Sin(t),t*28,47*Cos(t)),Vector3.one*Clamp01(life[j]*4));
            Graphics.DrawMesh(leaf,pose,wood,0,null,0,null,UnityEngine.Rendering.ShadowCastingMode.Off,false);
        }
    }
    internal void Dispose(){
        Shader.SetGlobalVector(Wake,Vector4.zero);
        if(leaf)Object.Destroy(leaf);
    }
}
