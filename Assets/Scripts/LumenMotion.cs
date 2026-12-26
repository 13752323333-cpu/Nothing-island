using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using UnityEngine;

// Two damped angular springs per lock or petal. Fixed roots, a flexible midrib
// and a lighter tip. Motion is local to each player; only poses travel over LAN.
public sealed class LumenMotion {
    internal sealed class Pattern {
        public string label;
        public Vector3[] socket,end;
        public BoneWeight[] weights;
        public Matrix4x4[] bind;
        public float flex,limit,frequency;
    }
    public sealed class Library {
        readonly Dictionary<string,Pattern> groups=new Dictionary<string,Pattern>();
        static Vector3 Point(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        static BoneWeight Pair(int a,int b,float t){
            t=Mathf.SmoothStep(0,1,t);
            if(t>.5f){int swap=a;a=b;b=swap;t=1-t;}
            return new BoneWeight{boneIndex0=a,boneIndex1=b,weight0=1-t,weight1=t};
        }
        // Attach dew to actual scallops after consuming the original WISP
        // indices. Each pearl uses its anchor's exact pair of spring weights.
        static void Dew(Mesh mesh,Pattern pattern,Vector3[] points,byte[] tags){
            var centers=new List<int>();
            for(int k=0;k<pattern.end.Length;k++){
                var axis=pattern.end[k]-pattern.socket[k];
                if(axis.sqrMagnitude<.001f)continue;
                var side=Vector3.ProjectOnPlane(Vector3.up,axis).normalized;
                for(int j=0;j<4;j++){
                    int best=-1;
                    float peak=0;
                    for(int i=0;i<points.Length;i++){
                        if(tags[i]!=k+1)continue;
                        var rel=points[i]-pattern.socket[k];
                        float t=Vector3.Dot(rel,axis)/axis.sqrMagnitude;
                        if(Mathf.Abs(t-(.32f+.177f*j))>.029f)continue;
                        float height=Vector3.Dot(rel,side)*(axis.y>0?1:-1);
                        if(height>peak){best=i;peak=height;}
                    }
                    if(best>=0)centers.Add(best);
                }
            }
            if(centers.Count==0)return;
            const int sides=10,rows=6;
            var normals=mesh.normals;var colors=mesh.colors32;var indices=new List<int>(mesh.triangles);
            int first=points.Length;
            int total=first+centers.Count*((rows-1)*sides+2);
            if(total>65534)return;
            Array.Resize(ref points,total);Array.Resize(ref normals,total);
            Array.Resize(ref colors,total);Array.Resize(ref pattern.weights,total);
            foreach(int anchor in centers){
                float size=.0075f+.0035f*Mathf.Abs(points[anchor].z);
                int v=first;
                void Vertex(Vector3 n){
                    points[v]=points[anchor]+size*n;
                    normals[v]=n;pattern.weights[v]=pattern.weights[anchor];
                    colors[v++]=n.y>.2f?new Color32(255,254,234,255):new Color32(149,234,248,255);
                }
                void Tri(int a,int b,int c){indices.Add(a);indices.Add(b);indices.Add(c);}
                Vertex(Vector3.up);Vertex(Vector3.down);
                for(int row=1;row<rows;row++){
                    float angle=Mathf.PI*row/rows;
                    int start=v;
                    for(int i=0;i<sides;i++){
                        int a=v,b=start+(i+1)%sides;
                        Vertex(ForestMesh.Rad(2*Mathf.PI*i/sides)*Mathf.Sin(angle)+Vector3.up*Mathf.Cos(angle));
                        if(row==1)Tri(a,first,b);
                        else{Tri(a-sides,b-sides,a);Tri(a,b-sides,b);}
                        if(row==rows-1)Tri(a,b,first+1);
                    }
                }
                first=v;
            }
            mesh.vertices=points;mesh.normals=normals;mesh.colors32=colors;
            mesh.SetTriangles(indices,0,true);
        }
        public Library(Mesh[] all){
            var data=Resources.Load<TextAsset>("LumenMotion");
            if(!data)return;
            using(var r=new BinaryReader(new MemoryStream(data.bytes))){
                if(r.ReadUInt32()!=0x50534957)throw new InvalidDataException("Lumen motion header");
                int groupsInFile=r.ReadInt32();
                if(groupsInFile!=4 && groupsInFile!=5 && groupsInFile!=6)throw new InvalidDataException("Motion group count");
                for(int i=0;i<groupsInFile;i++){
                    var n=Encoding.ASCII.GetString(r.ReadBytes(16)).TrimEnd('\0');
                    Mesh mesh=Array.Find(all,o=>o.name==n);
                    int count=r.ReadInt32(),number=r.ReadInt32();
                    if(!mesh || !mesh.isReadable || count!=mesh.vertexCount || number<1 || number>120)
                        throw new InvalidDataException("Lumen motion mismatch: "+n);
                    bool wing=n=="VeilL"||n=="VeilR",hair=n=="BreezeHead" || n=="Fall",top=n=="Lumen",fold=n=="Folded";
                    var p=new Pattern{label=n,socket=new Vector3[number],end=new Vector3[number],
                        weights=new BoneWeight[count],bind=new Matrix4x4[2*number+1],
                        flex=wing?.155f:hair?.38f:top?.17f:fold?.13f:.37f,
                        limit=wing?.24f:hair?.46f:top?.18f:fold?.2f:.49f,
                        frequency=wing?17:hair?12f:top?19f:fold?16f:13f};
                    p.bind[0]=Matrix4x4.identity;
                    for(int k=0;k<number;k++){
                        var a=p.socket[k]=Point(r);
                        var b=p.end[k]=Point(r);
                        p.bind[2*k+1]=Matrix4x4.Translate(-Vector3.Lerp(a,b,.13f));
                        p.bind[2*k+2]=Matrix4x4.Translate(-Vector3.Lerp(a,b,.57f));
                    }
                    var points=mesh.vertices;
                    var tags=wing?new byte[count]:null;
                    for(int v=0;v<count;v++){
                        int k=r.ReadByte()-1;
                        if(wing)tags[v]=(byte)(k+1);
                        if(k>=number)throw new InvalidDataException("Invalid motion group: "+n);
                        if(k<0){p.weights[v]=Pair(0,0,0);continue;}
                        Vector3 axis=p.end[k]-p.socket[k];
                        float u=Vector3.Dot(points[v]-p.socket[k],axis)/Mathf.Max(.00001f,axis.sqrMagnitude);
                        p.weights[v]=u<.39f?Pair(0,2*k+1,(u-.09f)/.3f):Pair(2*k+1,2*k+2,(u-.39f)/.45f);
                    }
                    if(wing)Dew(mesh,p,points,tags);
                    mesh.bindposes=p.bind;mesh.boneWeights=p.weights;groups.Add(n,p);
                }
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Trailing motion tags");
            }
        }
        internal bool TryGet(string n,out Pattern pattern)=>groups.TryGetValue(n,out pattern);
    }
    struct Spring {
        public Vector3 angle,velocity;
        public void Advance(Vector3 target,float w,float dt,float cap){
            // Stable semi-implicit integration at 120 Hz with a constrained cone.
            velocity+=((target-angle)*(w*w)-velocity*(1.28f*w))*dt;
            angle+=velocity*dt;
            if(angle.sqrMagnitude>cap*cap){
                angle=angle.normalized*cap;
                velocity-=Vector3.Project(velocity,angle);
            }
        }
        public Quaternion Rotation(){
            float r=angle.magnitude;
            return r<.00001f?Quaternion.identity:Quaternion.AngleAxis(r*Mathf.Rad2Deg,angle/r);
        }
    }
    sealed class Leaf {
        public Transform joint,tip;
        public Vector3 axis,root,mid,previous;
        public Spring stem,fringe;
        public float phase,stiffness,flex,lag;
    }
    sealed class Set {
        public Transform parent;
        public Pattern pattern;
        public Leaf[] leaves;
        public bool active;
    }
    readonly List<Set> sets=new List<Set>(6);
    float lastTime=-100;
    Vector3 lastRoot;
    readonly Transform root;
    public LumenMotion(Transform root){this.root=root;}
    internal Renderer Attach(Pattern pattern,Transform parent,Mesh mesh){
        var links=new Transform[pattern.bind.Length];
        links[0]=parent;
        var set=new Set{parent=parent,pattern=pattern,leaves=new Leaf[pattern.end.Length]};
        for(int k=0;k<set.leaves.Length;k++){
            var a=pattern.socket[k];var b=pattern.end[k];
            var f=set.leaves[k]=new Leaf{root=Vector3.Lerp(a,b,.13f),mid=Vector3.Lerp(a,b,.57f),
                axis=(b-a).normalized,phase=a.x*4.2f+a.y*2.9f+a.z*3.2f,
                stiffness=1.11f-.28f*Mathf.Clamp01((a-b).magnitude/.49f)+.033f*Mathf.Sin(4.34f*k)};
            // The shorter forehead locks should never swing through the eyes.
            f.flex=1;
            if(pattern.label=="BreezeHead"){
                // Firm temples and nape keep the flexible tips above the ear
                // rims. The long swept crown retains the full spring range.
                f.flex=b.z>0?.22f:Mathf.Lerp(.18f,1,Mathf.InverseLerp(.16f,.299f,b.y));
                f.stiffness*=Mathf.Lerp(1.35f,1,f.flex);
            }
            if(pattern.label=="VeilL"||pattern.label=="VeilR"){
                f.lag=k==0?.08f:.52f;
                f.stiffness=k==0?1.3f:.98f;
            }
            f.joint=links[k*2+1]=new GameObject("Base "+k).transform;
            f.tip=links[k*2+2]=new GameObject("Tip "+k).transform;
            f.joint.SetParent(parent,false);f.joint.localPosition=f.root;
            f.tip.SetParent(f.joint,false);f.tip.localPosition=f.mid-f.root;
        }
        sets.Add(set);
        var surface=new GameObject("Silk "+pattern.label).transform;
        surface.SetParent(parent,false);
        var renderer=surface.gameObject.AddComponent<SkinnedMeshRenderer>();
        renderer.sharedMesh=mesh;renderer.bones=links;renderer.rootBone=parent;renderer.quality=SkinQuality.Bone2;
        var box=mesh.bounds;box.Expand(.64f);renderer.localBounds=box;
        return renderer;
    }
    static readonly int GroveCalm=Shader.PropertyToID("_GroveCalm");
    public void Tick(float time,float seated=0,float phaseWing=0,float effort=0,float leafBrush=0){
        // Sample one gust for the whole silhouette. The short cape, petals,
        // locks and the four wing lobes lag by their respective spring lengths.
        float quiet=Mathf.Max(seated,Mathf.Clamp01(Shader.GetGlobalFloat(GroveCalm)));
        float phase=time*1.81f+root.position.x*.23f+root.position.z*.17f;
        float strength=(1-.84f*quiet)*(1.64f+.78f*Mathf.Sin(phase)+.54f*Mathf.Sin(.62f*phase));
        Vector3 air=new Vector3(strength,.44f*strength*Mathf.Sin(phase*1.36f),-.76f*strength);
        air+=leafBrush*(Vector3.up*.76f-root.forward*2.2f);
        float elapsed=time-lastTime;
        bool jump=elapsed<0 || elapsed>.22f || (root.position-lastRoot).sqrMagnitude>9;
        if(elapsed==0 && !jump)return;
        lastTime=time;lastRoot=root.position;
        int steps=jump?0:Mathf.Clamp(Mathf.CeilToInt(elapsed*120),1,27);
        float dt=steps==0?0:elapsed/steps;
        foreach(var set in sets){
            Transform tr=set.parent;
            if(!tr.gameObject.activeInHierarchy){set.active=false;continue;}
            Pattern p=set.pattern;
            var inverse=Quaternion.Inverse(tr.rotation);
            bool hair=p.label=="BreezeHead",wing=p.label=="VeilL"||p.label=="VeilR";
            float gravity=wing?1.35f:hair?3.36f:9.81f;
            Vector3 forceBase=inverse*(air+Vector3.down*gravity);
            var matrix=tr.localToWorldMatrix;
            foreach(Leaf f in set.leaves){
                var anchor=matrix.MultiplyPoint3x4(f.mid);
                var motion=jump||!set.active?Vector3.zero:Vector3.ClampMagnitude((anchor-f.previous)/Mathf.Max(.0001f,elapsed),16);
                f.previous=anchor;
                // World-space gravity and drag include angular velocity measured
                // at each midrib. A small pressure change travels across the tips.
                Vector3 force=forceBase-inverse*motion*(wing?.82f:1.48f);
                force.x+=.38f*(1-.82f*quiet)*Mathf.Sin(time*3.16f+f.phase);
                Vector3 target=Vector3.Cross(f.axis,force)*(.1f*p.flex*f.flex);
                if(wing){
                    // A pressure pulse reaches the lower lobe later. Vertex
                    // weights fade to zero at the shared, rigid wing socket.
                    float sign=p.label=="VeilL"?1:-1;
                    target.y+=sign*effort*.156f*Mathf.Sin(phaseWing-f.lag-.69f);
                    target.x+=effort*.067f*Mathf.Cos(phaseWing-f.lag);
                }
                float cap=p.limit*f.flex;
                target=Vector3.ClampMagnitude(target,cap);
                if(jump||!set.active){
                    f.stem=new Spring{angle=target*.42f};
                    f.fringe=new Spring{angle=target*.58f};
                }else for(int step=0;step<steps;step++){
                    float w=p.frequency*f.stiffness;
                    f.stem.Advance(target*.42f,w,dt,cap*.52f);
                    f.fringe.Advance(target*.58f-f.stem.velocity*.036f,w*.76f,dt,cap*.69f);
                }
                f.joint.localRotation=f.stem.Rotation();
                f.tip.localRotation=f.fringe.Rotation();
            }
            set.active=true;
        }
    }
}
