using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// One dynamic mesh per layer. All centres are in world space. A stamp
// expands in the camera plane, while a ribbon has real 3D edges at its
// joints. Both share an immutable index buffer and the same depth test.
internal sealed class WispCanvas : System.IDisposable {
    internal enum Ink {
        Glow, Fog, Rain, Star, Petal, Feather, Bubble, Drop, Moth, Leaf, Chord,
        Bee, Spark, Scroll, Eclipse, Seed, Ribbon, Wave, Foil, Barrier, Shade, Mirror
    }
    [StructLayout(LayoutKind.Sequential)]
    struct Sample {
        internal Vector3 position;
        internal Color32 tint;
        internal Vector2 uv;
        internal Vector4 shape;
        internal Sample(Vector3 p,Color32 color,float u,float v,Vector4 data){
            position=p;tint=color;uv=new Vector2(u,v);shape=data;
        }
    }
    const MeshUpdateFlags Update=MeshUpdateFlags.DontValidateIndices|MeshUpdateFlags.DontRecalculateBounds;
    static readonly int Clock=Shader.PropertyToID("_WindTime");
    readonly GameObject root;
    readonly Material mat;
    readonly Mesh mesh;
    readonly MeshRenderer view;
    readonly Sample[] samples;
    readonly Vector3[] curve=new Vector3[81];
    Vector3 eye,low,high;
    int total;
    float time;
    bool enabled;
    internal int Count=>total;
    internal int Dropped {get;private set;}
    internal WispCanvas(string label,int capacity,string shader="Wisp",Transform stage=null){
        if(capacity<1 || capacity>16383)throw new System.ArgumentOutOfRangeException(nameof(capacity));
        mat=new Material(Resources.Load<Shader>(shader)){name=label};
        root=new GameObject(label);
        if(stage){
            root.transform.SetParent(stage,false);
            mat.SetFloat("_BreezeStage",1);
        }
        mesh=new Mesh{name=label};
        mesh.MarkDynamic();
        samples=new Sample[capacity*4];
        var indices=new ushort[capacity*6];
        for(int i=0;i<capacity;i++){
            int j=i*6,k=i*4;
            indices[j]=indices[j+3]=(ushort)k;indices[j+1]=(ushort)(k+1);
            indices[j+2]=indices[j+4]=(ushort)(k+2);indices[j+5]=(ushort)(k+3);
        }
        mesh.SetVertexBufferParams(samples.Length,
            new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
            new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1,VertexAttributeFormat.Float32,4));
        mesh.SetIndexBufferParams(indices.Length,IndexFormat.UInt16);
        mesh.SetIndexBufferData(indices,0,0,indices.Length,Update);
        mesh.subMeshCount=1;
        mesh.SetSubMesh(0,new SubMeshDescriptor(0,0),Update);
        root.AddComponent<MeshFilter>().sharedMesh=mesh;
        view=root.AddComponent<MeshRenderer>();view.enabled=false;
        view.sharedMaterial=mat;view.shadowCastingMode=ShadowCastingMode.Off;
        view.receiveShadows=false;view.lightProbeUsage=LightProbeUsage.Off;
        view.reflectionProbeUsage=ReflectionProbeUsage.Off;
        view.motionVectorGenerationMode=MotionVectorGenerationMode.Camera;
    }
    internal void Begin(Vector3 camera,float seconds){
        eye=camera;time=seconds;total=Dropped=0;
        low=Vector3.positiveInfinity;high=Vector3.negativeInfinity;
    }
    internal void Vectors(int id,Vector4[] values)=>mat.SetVectorArray(id,values);
    void Include(Vector3 p,float margin){
        var pad=Vector3.one*margin;
        low=Vector3.Min(low,p-pad);high=Vector3.Max(high,p+pad);
    }
    // Bent blades use the same leaf mask and index buffer as airborne
    // petals. A zero sprite radius leaves these vertices in world space.
    internal void Blade(Vector3 root,Vector3 tip,Vector3 across,Color tint,float alpha){
        if(alpha<=.002f || across.sqrMagnitude<1e-10f)return;
        int i=total*4;
        if(i+7>=samples.Length){Dropped+=2;return;}
        var shape=new Vector4(0,(float)Ink.Leaf,0,1);
        var bend=Vector3.Lerp(root,tip,.49f)+Vector3.up*(tip.y-root.y)*.21f;
        var shade=tint*.61f;
        shade.a=tint.a=Clamp01(alpha);
        samples[i]=new Sample(root-across,shade,-1,-1,shape);
        samples[i+1]=new Sample(root+across,shade,1,-1,shape);
        samples[i+2]=samples[i+5]=new Sample(bend+across,tint,1,0,shape);
        samples[i+3]=samples[i+4]=new Sample(bend-across,tint,-1,0,shape);
        samples[i+6]=new Sample(tip+across,tint,1,1,shape);
        samples[i+7]=new Sample(tip-across,tint,-1,1,shape);
        Include(bend,(tip-root).magnitude+across.magnitude);total+=2;
    }
    // Modelled surfaces share the fixed quad index buffer. The per-corner
    // coordinates remain attached to the object while the camera moves.
    internal void Sheet(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color root,Color tip,
        float alpha,Vector4 shape,float x0,float x1,float y0,float y1){
        int i=total*4;
        if(i+3>=samples.Length){Dropped++;return;}
        root.a=tip.a=Clamp01(alpha);
        Color32 bottom=root,top=tip;
        samples[i]=new Sample(a,bottom,x0,y0,shape);
        samples[i+1]=new Sample(b,bottom,x1,y0,shape);
        samples[i+2]=new Sample(c,top,x1,y1,shape);
        samples[i+3]=new Sample(d,top,x0,y1,shape);
        Include(a,0);Include(b,0);Include(c,0);Include(d,0);
        total++;
    }
    internal void Mark(Vector3 p,float radius,Color color,float opacity=1,Ink kind=Ink.Glow,
        float angle=0,float aspect=1){
        if(opacity<=.002f || radius<=.0001f)return;
        int i=total*4;
        if(i>=samples.Length){Dropped++;return;}
        color.a=Clamp01(opacity);
        Color32 tint=color;
        var stamp=new Vector4(radius,(float)kind,angle,aspect);
        samples[i]=new Sample(p,tint,-1,-1,stamp);
        samples[i+1]=new Sample(p,tint,1,-1,stamp);
        samples[i+2]=new Sample(p,tint,1,1,stamp);
        samples[i+3]=new Sample(p,tint,-1,1,stamp);
        Include(p,radius*(1+Abs(aspect)));total++;
    }
    internal void Stroke(Vector3[] path,int length,float width,Color start,Color end,
        float alpha,float phase=0,bool wave=false,bool loop=false){
        if(alpha<=.002f || width<=.0001f || length<2)return;
        if((total+length-1)*4>samples.Length){Dropped+=length-1;return;}
        var shape=new Vector4(0,(float)(wave?Ink.Wave:Ink.Ribbon),phase,loop?1:0);
        Sample left=default,right=default;
        Vector3 previous=Vector3.zero;
        for(int j=0;j<length;j++){
            var p=path[j];
            var tangent=path[j+1<length?j+1:loop?1:j]-path[j>0?j-1:loop?length-2:0];
            var across=Vector3.Cross(eye-p,tangent);
            float sq=across.sqrMagnitude;
            if(sq<.000001f)across=j==0?Vector3.up:previous;
            else across/=Sqrt(sq);
            if(j>0 && Vector3.Dot(previous,across)<0)across=-across;
            previous=across;
            float u=j/(length-1f);
            var col=Color.Lerp(start,end,u);
            float fade=loop?1:Clamp01(Min(u*5,(1-u)*5));
            col.a=Clamp01(alpha*fade);
            var span=across*(width*(loop?1:.19f+.81f*Sin(PI*u)));
            var a=new Sample(p-span,col,u,-1,shape);
            var b=new Sample(p+span,col,u,1,shape);
            if(j!=0){
                int i=total++*4;
                samples[i]=left;samples[i+1]=a;samples[i+2]=b;samples[i+3]=right;
            }
            left=a;right=b;Include(p,width);
        }
    }
    internal void Arc(Vector3 center,Vector3 x,Vector3 y,float radius,float start,float sweep,
        float width,Color color,float opacity,float phase=0,int steps=30){
        if(opacity<=.002f || radius<=.0001f || Abs(sweep)<.004f)return;
        steps=Clamp(steps,4,curve.Length-1);
        bool loop=Abs(Abs(sweep)-2*PI)<.001f;
        for(int j=0;j<=steps;j++){
            float a=start+sweep*(j/(float)steps);
            curve[j]=center+(x*Cos(a)+y*Sin(a))*radius;
        }
        if(loop)curve[steps]=curve[0];
        Stroke(curve,steps+1,width,color,color,opacity,phase,true,loop);
    }
    // A double-curved membrane. The two halves meet on a raised midrib.
    // Both the tip and the outer vein move with the authored joints.
    internal void Lobe(Vector3 root,Vector3 delta,Vector3 bend,Vector3 halfSpan,
        Color baseColor,Color tipColor,float opacity,float phase,int steps=11){
        if(opacity<=.002f || delta.sqrMagnitude<1e-6f)return;
        steps=Clamp(steps,4,34);
        if((total+steps*2)*4>samples.Length){Dropped+=steps*2;return;}
        var shape=new Vector4(0,(float)Ink.Foil,phase,1);
        Vector3 normal=Vector3.Cross(delta,halfSpan).normalized*(halfSpan.magnitude*.19f);
        Sample first=default,middle=default,last=default;
        for(int k=0;k<=steps;k++){
            float u=k/(float)steps;
            float wave=Max(0,Sin(u*PI));
            float spread=(.72f+.47f*u)*Sqrt(wave)+.009f;
            var mid=root+delta*u+bend*wave;
            var fold=normal*(wave*(1+.29f*Sin(phase+u*6.28f)));
            var a=mid-halfSpan*spread;
            var b=mid+halfSpan*spread;
            var col=Color.Lerp(baseColor,tipColor,u);
            col.a=Clamp01(opacity);
            var left=new Sample(a,col,u,-1,shape);
            var rib=new Sample(mid+fold,col,u,0,shape);
            var right=new Sample(b,col,u,1,shape);
            if(k!=0){
                int i=total*4;total+=2;
                samples[i]=first;samples[i+1]=left;samples[i+2]=rib;samples[i+3]=middle;
                samples[i+4]=middle;samples[i+5]=rib;samples[i+6]=right;samples[i+7]=last;
            }
            first=left;middle=rib;last=right;
            Include(mid,halfSpan.magnitude*1.42f);
        }
    }
    // A faceted bell shield. Only its rim is opaque enough to catch
    // highlights. Positions and intersections are in the scene, so an
    // incoming spark passes behind the near side and in front of the far side.
    internal void Shell(Vector3 center,float radius,float spin,Color hue,float opacity){
        const int bands=9,slices=22;
        if(opacity<=.002f || radius<=0)return;
        if((total+bands*slices)*4>samples.Length){Dropped+=bands*slices;return;}
        var towards=(eye-center).normalized;
        hue.a=Clamp01(opacity);
        Color32 tint=hue;
        Sample Node(int j,int k){
            float u=k/(float)slices,v=j/(float)bands;
            float a=u*2*PI+spin,vAngle=(v-.5f)*2.841f;
            var n=new Vector3(Cos(a)*Cos(vAngle),Sin(vAngle),Sin(a)*Cos(vAngle));
            var shape=new Vector4(0,(float)Ink.Barrier,Vector3.Dot(n,towards),spin);
            return new Sample(center+n*radius,tint,u,v,shape);
        }
        for(int j=0;j<bands;j++){
            var a=Node(j,0);var b=Node(j+1,0);
            for(int k=1;k<=slices;k++){
                var c=Node(j,k);var d=Node(j+1,k);
                int i=total++*4;
                samples[i]=a;samples[i+1]=c;samples[i+2]=d;samples[i+3]=b;
                a=c;b=d;
            }
        }
        Include(center,radius);
    }
    internal void Flush(){
        if(enabled!=(total>0))view.enabled=enabled=total>0;
        if(total==0)return;
        mat.SetFloat(Clock,time);
        var box=new Bounds();box.SetMinMax(low,high);
        mesh.SetVertexBufferData(samples,0,0,total*4,0,Update);
        mesh.SetSubMesh(0,new SubMeshDescriptor(0,total*6){bounds=box,vertexCount=total*4},Update);
        mesh.bounds=box;
    }
#if UNITY_EDITOR
    internal void Check(){
        if(Dropped>0 || total*4>samples.Length || view.enabled!=(total>0))
            throw new System.InvalidOperationException(mat.name+" overflow or stale frame: "+Dropped);
        if(total==0)return;
        if(mesh.GetIndexCount(0)!=6*total)
            throw new System.InvalidOperationException(mat.name+" index range");
        var box=mesh.bounds;
        box.Expand(.017f);
        for(int i=0;i<total*4;i++){
            var point=samples[i];
            if(!box.Contains(point.position) || !(point.shape.sqrMagnitude<float.MaxValue) ||
                !(point.uv.sqrMagnitude<float.MaxValue))
                throw new System.InvalidOperationException(mat.name+" non-finite vertex or invalid bounds");
        }
    }
#endif
    internal void Show(bool value){if(root.activeSelf!=value)root.SetActive(value);}
    public void Dispose(){
        if(root)root.SetActive(false);
        IslandResources.Free(root);IslandResources.Free(mesh);IslandResources.Free(mat);
    }
}
