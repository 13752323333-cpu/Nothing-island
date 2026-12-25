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
        public Library(Mesh[] all){
            var data=Resources.Load<TextAsset>("LumenMotion");
            if(!data)return;
            using(var r=new BinaryReader(new MemoryStream(data.bytes))){
                if(r.ReadUInt32()!=0x50534957 || r.ReadInt32()!=4)throw new InvalidDataException("Lumen motion header");
                for(int i=0;i<4;i++){
                    var n=Encoding.ASCII.GetString(r.ReadBytes(16)).TrimEnd('\0');
                    Mesh mesh=Array.Find(all,o=>o.name==n);
                    int count=r.ReadInt32(),number=r.ReadInt32();
                    if(!mesh || !mesh.isReadable || count!=mesh.vertexCount || number<1 || number>120)
                        throw new InvalidDataException("Lumen motion mismatch: "+n);
                    bool hair=n=="BreezeHead",top=n=="Lumen",fold=n=="Folded";
                    var p=new Pattern{label=n,socket=new Vector3[number],end=new Vector3[number],
                        weights=new BoneWeight[count],bind=new Matrix4x4[2*number+1],
                        flex=hair?.36f:top?.105f:fold?.15f:.41f,
                        limit=hair?.52f:top?.17f:fold?.24f:.57f,frequency=hair?12f:top?21f:fold?17f:14f};
                    p.bind[0]=Matrix4x4.identity;
                    for(int k=0;k<number;k++){
                        var a=p.socket[k]=Point(r);
                        var b=p.end[k]=Point(r);
                        p.bind[2*k+1]=Matrix4x4.Translate(-Vector3.Lerp(a,b,.13f));
                        p.bind[2*k+2]=Matrix4x4.Translate(-Vector3.Lerp(a,b,.57f));
                    }
                    var points=mesh.vertices;
                    for(int v=0;v<count;v++){
                        int k=r.ReadByte()-1;
                        if(k>=number)throw new InvalidDataException("Invalid motion group: "+n);
                        if(k<0){p.weights[v]=Pair(0,0,0);continue;}
                        Vector3 axis=p.end[k]-p.socket[k];
                        float u=Vector3.Dot(points[v]-p.socket[k],axis)/Mathf.Max(.00001f,axis.sqrMagnitude);
                        p.weights[v]=u<.39f?Pair(0,2*k+1,(u-.09f)/.3f):Pair(2*k+1,2*k+2,(u-.39f)/.45f);
                    }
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
        public float phase,stiffness,flex;
    }
    sealed class Set {
        public Transform parent;
        public Pattern pattern;
        public Leaf[] leaves;
        public bool active;
    }
    readonly List<Set> sets=new List<Set>(4);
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
                axis=(b-a).normalized,phase=2.39996f*k,stiffness=.96f+.085f*Mathf.Sin(4.34f*k)};
            // The shorter forehead locks should never swing through the eyes.
            f.flex=pattern.label=="BreezeHead"&&b.z>0?.32f:1;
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
    public void Tick(float time){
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
            var air=new Vector3(.38f*Mathf.Sin(1.85f*time),-9.81f,.29f*Mathf.Cos(2.35f*time));
            var matrix=tr.localToWorldMatrix;
            foreach(Leaf f in set.leaves){
                var anchor=matrix.MultiplyPoint3x4(f.mid);
                var motion=jump||!set.active?Vector3.zero:Vector3.ClampMagnitude((anchor-f.previous)/Mathf.Max(.0001f,elapsed),16);
                f.previous=anchor;
                // World-space gravity and drag include angular velocity measured
                // at each midrib. A small pressure change travels across the tips.
                Vector3 force=inverse*(air-motion*1.85f);
                force.x+=.44f*Mathf.Sin(time*3.64f+f.phase);
                Vector3 target=Vector3.Cross(f.axis,force)*(.1f*p.flex*f.flex);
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
