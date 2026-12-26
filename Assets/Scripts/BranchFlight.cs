using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class ForestMesh {
    internal readonly List<BranchFlight.Limb> limbs=new List<BranchFlight.Limb>();

    // Keep the whole painted sweep. Only the thick continuous base goes into
    // the static collider. Follow the actual rings and cap both ends.
    public void Bough(Vector3[] nodes,float[] radii,Color bark,int sides,int kind,bool solid=true){
        int first=p.Count,stride=sides+1,last=0;
        Sweep(nodes,radii,bark,sides,kind);
        for(int j=1;j<nodes.Length;j++){
            if(solid && j==last+1 && (radii[j]>=.114f || radii[j-1]>=.181f))last=j;
            else limbs.Add(new BranchFlight.Limb(nodes[j-1],nodes[j],radii[j-1]));
        }
        if(last==0)return;
        int At(int row,int i)=>first+row*stride+i%sides;
        for(int j=0;j<last;j++)for(int i=0;i<sides;i++){
            int a=At(j,i),b=At(j,i+1),c=At(j+1,i+1),d=At(j+1,i);
            Hull(a,b,c);Hull(a,c,d);
        }
        for(int i=1;i<sides-1;i++){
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
    // Stay just inside the controller skin. A cast starting inside a surface
    // would miss it on the frame the player tries to fly away from a fork.
    static bool Probe(Vector3 feet,Vector3 dir,float distance,out RaycastHit hit)=>
        Physics.CapsuleCast(feet+Vector3.up*.51f,feet+Vector3.up*1.43f,.476f,
            dir,out hit,distance,Mask,QueryTriggerInteraction.Ignore);
    static float Room(Vector3 feet,Vector3 dir)=>Probe(feet,dir,1.6f,out var hit)?hit.distance:1.6f;
    Vector3 previous,command,escape,anchor;
    float stuck,hold;
    Vector3 carry;
    internal float Brush {get;private set;}
    // Low flight gives way to the tips without adding a vertical impulse.
    // The height controller continues to own every rise and descent.
    internal Vector3 ThroughLeaves(Vector3 feet,Vector3 velocity,float dt){
        var center=feet+Vector3.up*1.02f;
        float contact=0;
        if(cells.TryGetValue(Cell(feet),out var list)){
            for(int i=0;i<list.Count;i++){
                var limb=limbs[list[i]];
                if(center.y<Min(limb.a.y,limb.b.y)-2 || center.y>Max(limb.a.y,limb.b.y)+2)continue;
                contact=Max(contact,Clamp01(1-limb.From(center).sqrMagnitude/2.25f));
            }
        }
        Brush=MoveTowards(Brush,contact,dt*(contact>Brush?9:3.6f));
        float drag=1-.18f*Brush;
        return new Vector3(velocity.x*drag,velocity.y,velocity.z*drag);
    }
    internal bool NearestBough(Vector3 target,out Vector3 point){
        point=default;
        if(!cells.TryGetValue(Cell(target),out var indices))return false;
        float best=8*8;
        foreach(int i in indices){
            var delta=limbs[i].From(target);
            if(delta.sqrMagnitude>=best)continue;
            best=delta.sqrMagnitude;
            point=target-delta;
        }
        return best<8*8;
    }
    readonly Collider[] overlaps=new Collider[16];

    // Old midair saves (and a return from a ride) can be inside wood that
    // previously had no hull. Find room under the same branch before the
    // controller is enabled. Ordinary movement must never use this search.
    internal Vector3 OpenStart(Vector3 feet){
        var y=Vector3.up;
        int count=Physics.OverlapCapsuleNonAlloc(feet+y*.52f,feet+y*1.42f,.94f,
            overlaps,Mask,QueryTriggerInteraction.Ignore);
        bool inside=false;
        for(int i=0;i<count;i++)inside|=trees.Contains(overlaps[i]);
        if(!inside)return feet;
        if(!Physics.CheckCapsule(feet+y*.51f,feet+y*1.43f,.52f,Mask,QueryTriggerInteraction.Ignore)){
            // A narrow air pocket is not a valid arrival point unless a
            // capsule can leave it. Keep valid poses beside an open branch.
            int exits=0;
            for(int k=0;k<8;k++)if(Room(feet,ForestMesh.Rad(k*PI/4))>1.32f)exits++;
            if(exits>=7)return feet;
        }
        bool Open(Vector3 p)=>!Physics.CheckCapsule(p+y*.50f,p+y*1.44f,.94f,
            IslandContact.Obstacles,QueryTriggerInteraction.Ignore);
        // Walk down in small increments before considering a sideways
        // exit. At ground level leave enough headroom without crossing it.
        float limit=3.62f;
        if(Physics.Raycast(feet+y*.09f,-y,out var floor,limit+.18f,Mask,QueryTriggerInteraction.Ignore))
            limit=Min(limit,Max(0,feet.y-floor.point.y-.14f));
        for(float drop=.21f;drop<=limit;drop+=.21f)
            if(Open(feet-y*drop))return feet-y*drop;
        for(int step=1;step<=11;step++){
            float span=step*.38f;
            for(int k=0;k<12;k++){
                var d=ForestMesh.Rad(k*PI/6);
                var p=feet+d*span;
                var lower=p-y*Min(limit,span);
                if(Open(lower))return lower;
                if(Open(p))return p;
            }
        }
        return feet;
    }
    readonly Collider[] support=new Collider[6];
    internal bool OnLimb(Vector3 feet){
        // Test the lower hemisphere, including side contacts on sloping bark.
        int count=Physics.OverlapSphereNonAlloc(feet+Vector3.up*.51f,.56f,support,Mask,QueryTriggerInteraction.Ignore);
        for(int i=0;i<count;i++)if(trees.Contains(support[i]))return true;
        return false;
    }

    internal void Reset(){
        stuck=hold=Brush=0;
        command=escape=carry=Vector3.zero;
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
        float look=Clamp(speed*.31f,1.5f,4);
        bool blocked=Probe(feet,dir,look,out var hit) && trees.Contains(hit.collider);
        // Net progress matters: tiny left/right oscillations inside a fork
        // can add up to plenty of travel without actually leaving the fork.
        if(!blocked || stuck==0 || Vector3.Dot(feet-anchor,command)>.36f){
            anchor=feet;stuck=0;
        }
        if(blocked)stuck+=dt;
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
            if(Abs(dir.y)<.45f && Abs(tangent.y)>.8f*tangent.magnitude)
                tangent.y=0;
            bool trapped=stuck>=.25f;
            if(hold<=0 || trapped){
                var side=Vector3.Cross(Vector3.up,dir).normalized;
                if(side.sqrMagnitude<.1f)side=Vector3.right;
                var axis=feet-hit.collider.transform.position;
                axis.y=0;
                if(!trapped && Abs(dir.y)<.5f && axis.sqrMagnitude<25){
                    // Aim beyond the outer elbow. Adjacent facets of the same
                    // fork may point in opposite directions; keep one flank.
                    float lateral=Vector3.Dot(axis,side);
                    if(Abs(lateral)<.16f)lateral=Vector3.Dot(hit.normal,side);
                    escape=lateral<0?-side:side;
                }
                else if(tangent.sqrMagnitude>.08f && !trapped)escape=tangent.normalized;
                else{
                    float left=Room(feet,-side),right=Room(feet,side);
                    float bias=Vector3.Dot(feet-hit.collider.bounds.center,side);
                    escape=right>left || (right==left && bias>=0)?side:-side;
                    if(Abs(dir.y)>.9f){
                        // Vertical take-off under a beam: prefer its narrow axis.
                        Vector3 cross=Vector3.Cross(Vector3.up,side);
                        float a=Room(feet,cross),b=Room(feet,-cross);
                        var size=hit.collider.bounds.size;
                        if(Max(a,b)>Max(left,right) || (Max(a,b)==Max(left,right) && size.z<size.x))
                            escape=a>=b?cross:-cross;
                    }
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
                hold=trapped?.42f:.15f;
            }
            float blend=SmoothStep(.32f,1,1-hit.distance/look);
            if(Vector3.Dot(dir,escape)<-.8f)blend=1;
            offset=(escape-dir)*blend;
            carry=offset;
        }else{
            // Let the last correction wash out over a few frames so the
            // pilot clears the tip without snapping straight back into it.
            carry=Vector3.MoveTowards(carry,Vector3.zero,dt*8);
            if(carry.sqrMagnitude>offset.sqrMagnitude)offset=carry;
        }
        hold=Max(0,hold-dt);
        if(offset.sqrMagnitude<.00001f)return motion;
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
#if UNITY_EDITOR
    // Run from the isolated forest smoke scene, far outside play space.
    // Fly through the actual baked trunk and fork hulls, independent of LOD.
    internal static void CheckRoutes(IslandPools water){
        var root=new GameObject("Canopy check");
        var center=new Vector3(800,6,800);
        var motor=new SpiritMotor(root.transform,water);
        Mesh mesh=null;
        int passed=0;
        try{
            var bole=new GameObject("Test trunk"){layer=IslandContact.Layer};
            bole.transform.SetParent(root.transform,false);
            bole.transform.position=center;
            var collider=bole.AddComponent<MeshCollider>();
            for(int variant=0;variant<6;variant++)for(int isle=0;isle<6;isle++){
                var tree=IslandWoods.Tree(isle,variant,false);
                mesh=tree.Bake("Check boughs",true);
                collider.sharedMesh=mesh;
                motor.branches=new BranchFlight();
                motor.branches.Register(collider,tree.limbs);
                Physics.SyncTransforms();
                float height=isle==4?12:isle==0?9:4;
                for(int k=0;k<8;k++){
                    var dir=Quaternion.Euler(0,k*45,0)*Vector3.forward;
                    motor.pilot=dir;
                    var start=motor.Reset(center+Vector3.up*height-dir*5,false);
                    var p=start;
                    bool landed=false;
                    float up=0;
                    for(int frame=0;frame<100;frame++)
                        p=motor.Move(dir*13,1f/60,false,false,ref landed,ref up,44);
                    if(Vector3.Dot(p-start,dir)<=9)
                        throw new System.InvalidOperationException($"Tree snag: island {isle}, form {variant}, heading {k*45}");
                    passed++;
                }
                collider.sharedMesh=null;
                Object.DestroyImmediate(mesh);
            }
            Debug.Log($"Canopy check passed {passed} flight paths");
        }finally{
            Object.DestroyImmediate(root);
            if(mesh)Object.DestroyImmediate(mesh);
        }
    }
#endif

    internal void Dispose(){
        Shader.SetGlobalVector(Wake,Vector4.zero);
        if(leaf)Object.Destroy(leaf);
    }
}
