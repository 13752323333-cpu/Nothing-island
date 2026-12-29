using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// A continuous, repeating flight space. All geometry is generated once. The
// same chart and clock drive the currents and animals for both travellers.
public sealed partial class WindGarden : IDisposable {
    sealed class Form {
        readonly List<Vector3> vertices=new List<Vector3>();
        readonly List<Vector2> uv=new List<Vector2>();
        readonly List<Color> colors=new List<Color>();
        readonly List<int> indices=new List<int>();
        public void Surface(int rows,int cols,Func<float,float,Vector3> pos,Func<float,float,Color> ink,int kind=0){
            int first=vertices.Count;
            for(int r=0;r<=rows;r++)for(int j=0;j<=cols;j++){
                float a=r/(float)rows,b=j/(float)cols;
                vertices.Add(pos(a,b));colors.Add(ink(a,b));
                uv.Add(new Vector2(kind,a));
                if(r==0||j==0)continue;
                int k=first+r*(cols+1)+j;
                indices.Add(k-cols-2);indices.Add(k-1);indices.Add(k);
                indices.Add(k-cols-2);indices.Add(k);indices.Add(k-cols-1);
            }
        }
        public void Cord(int n,Func<float,Vector3> curve,Func<float,float> radius,Color color,int kind=0){
            Surface(n,8,(t,v)=>{
                var tangent=(curve(t+.001f)-curve(t-.001f)).normalized;
                var side=Vector3.Cross(tangent,Mathf.Abs(tangent.z)>.94f?Vector3.up:Vector3.forward).normalized;
                return curve(t)+radius(t)*(side*Mathf.Cos(v*Tau)+Vector3.Cross(tangent,side)*Mathf.Sin(v*Tau));
            },(t,v)=>color,kind);
        }
        public void Jewel(Vector3 where,Vector3 size,Color c,int kind=1){
            Surface(kind==2?12:9,kind==2?18:14,(u,v)=>where+Vector3.Scale(size,new Vector3(Mathf.Sin(u*Mathf.PI)*Mathf.Cos(v*Tau),
                Mathf.Cos(u*Mathf.PI),Mathf.Sin(u*Mathf.PI)*Mathf.Sin(v*Tau))),(u,v)=>c,kind);
        }
        public Mesh Frame(){
            // Silhouettes seen from either direction need a matching face.
            // Keep the motes inside the playable opening out of the hull.
            var mesh=new Mesh { name="Wind harp frame",indexFormat=IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            int n=indices.Count;
            for(int i=0;i<n;i+=3){
                indices.Add(indices[i]);indices.Add(indices[i+2]);indices.Add(indices[i+1]);
            }
            mesh.SetTriangles(indices,0);
            indices.RemoveRange(n,n);
            return mesh;
        }
        public Mesh Bake(string name){
            var m=new Mesh { name=name,indexFormat=IndexFormat.UInt32 };
            m.SetVertices(vertices);m.SetUVs(0,uv);m.SetColors(colors);m.SetTriangles(indices,0);
            m.RecalculateNormals();
            var b=m.bounds;b.Expand(19);m.bounds=b;
            m.UploadMeshData(true);return m;
        }
    }
    const float Tau=Mathf.PI*2;
    static readonly Color Pearl=new Color(.995f,.95f,.81f),Gold=new Color(1,.647f,.19f),
        Jade=new Color(.067f,.38f,.50f),Light=new Color(.59f,1,.98f);
    static Vector3 Arc(float a)=>new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
    readonly Vector3[] pendants=new Vector3[6];
    Mesh Harp(out Mesh frame){
        var m=new Form();
        // The two tapered branches meet at the foot and unfurl into a lyre.
        for(int j=-1;j<=1;j+=2){
            int side=j;
            Vector3 Rad(float t)=>Arc(-Mathf.PI*.5f+side*t*2.78f);
            Vector3 Bow(float t)=>Rad(t)*(15.2f+.64f*Mathf.Cos(t*7));
            m.Cord(57,Bow,t=>.08f+1.12f*Mathf.Sin(t*Mathf.PI),Jade);
            m.Cord(57,t=>Bow(t)-Rad(t)*(.16f+1.12f*Mathf.Sin(t*Mathf.PI)),t=>.145f,Gold);
            m.Cord(57,t=>Bow(t)+Rad(t)*(.12f+1.12f*Mathf.Sin(t*Mathf.PI)),t=>.18f,Pearl,1);
            m.Cord(42,t=>Rad(t)*12.86f,t=>.055f,Light,1);
            for(int k=0;k<9;k++){
                float a=.093f+.091f*k;
                float length=1.64f+4.47f*Mathf.Pow(Mathf.Sin(a*Mathf.PI),2);
                var stem=Bow(a);
                var normal=Rad(a);
                var tangent=(Rad(a+.01f)-normal).normalized;
                m.Surface(10,6,(u,v)=>{
                    var mid=stem+normal*length*(.68f*u+.28f*Mathf.Sin(u*Mathf.PI))+tangent*u*u*5;
                    float span=Mathf.Sin(Mathf.PI*u)*1.13f;
                    return mid+span*(tangent*Mathf.Cos(v*Tau)+Vector3.forward*.32f*Mathf.Sin(v*Tau));
                },(u,v)=>Color.Lerp(k%3==0?Gold:Jade,Pearl,u));
                // Set the stone in a bezel on the actual tapered bow.
                float depth=.08f+1.12f*Mathf.Sin(a*Mathf.PI);
                var seat=stem-Vector3.forward*depth;
                m.Jewel(seat,new Vector3(.43f,.43f,.18f),Gold,0);
                m.Jewel(seat-Vector3.forward*.13f,Vector3.one*.31f,k%2==0?Light:Gold);
                m.Cord(4,t=>Vector3.Lerp(stem,normal*12.86f,t),t=>.064f,Gold);
            }
            m.Jewel(Bow(1),Vector3.one*.6f,Gold);
            m.Cord(20,t=>Bow(1)*(1-t)+Vector3.up*(17.46f*t+.51f*Mathf.Sin(t*Mathf.PI)),t=>.13f+.08f*t,Gold);
            m.Cord(16,t=>Bow(1)+new Vector3(side*3*t,6*t-3*t*t,0),t=>.45f*(1-t),Gold,1);
            for(int f=0;f<3;f++){
                var pin=Bow(.042f+.057f*f);
                var drop=new Vector3(pin.x,-19+f*.28f,0);
                pendants[(side<0?0:3)+f]=drop;
                m.Jewel(pin,new Vector3(.26f,.25f,.31f),Gold);
                m.Cord(2,t=>Vector3.Lerp(pin,drop,t),t=>.044f,Gold,1);
                m.Jewel(drop,new Vector3(.27f,1.43f,.27f),Light);
            }
        }
        m.Jewel(new Vector3(0,-15.64f,0),new Vector3(1.13f,2.56f,1.07f),Gold);
        m.Jewel(new Vector3(0,15.6f,0),new Vector3(.83f,3.17f,.83f),Gold);
        frame=m.Frame();
        for(int k=0;k<27;k++){
            var p=Arc(k*Tau/27)*11.53f;
            m.Jewel(p,Vector3.one*(k%3==0?.163f:.08f),Pearl);
        }
        return m.Bake("Wind harp");
    }
    // The lower jewels are offset to both sides of the bow. The frame
    // tilts with the route, so world down does not locate the strings.
    internal void ListenToHarp(IslandSound audio,Vector3 feet){
        if(!root || !root.activeSelf)return;
        foreach(var harp in gates){
            if((harp.position-feet).sqrMagnitude>46*46)continue;
            var local=harp.InverseTransformPoint(feet);
            float best=24*24;
            int pin=-1;
            for(int j=0;j<pendants.Length;j++){
                float d=(local-pendants[j]).sqrMagnitude;
                if(d<best){best=d;pin=j;}
            }
            if(pin>=0)audio.Play(IslandSound.Fx.Chimes,harp.TransformPoint(pendants[pin]),.084f,26,6.7f,.84f-.053f*(pin%3));
        }
    }
    static Mesh Manta(bool near){
        var m=new Form();
        var ink=new Color(.066f,.178f,.372f);
        // A butterfly ray. The bowed leading edge, notched trailing edge and
        // paired spiracles stay attached as the wings undulate in the shader.
        for(int s=-1;s<=1;s+=2){
            int side=s;
            Vector3 Wing(float u,float v){
                float x=u*13;
                float sweep=4.31f-3.8f*u-3.9f*u*u;
                float width=10.78f*Mathf.Pow(Mathf.Max(0,1-u),.74f);
                return new Vector3(side*x,1.54f*Mathf.Sin(u*Mathf.PI)-u*u*1.62f+
                    (1-u)*(.55f*Mathf.Sin(Mathf.PI*v)-.44f*v),sweep-v*width);
            }
            m.Surface(near?72:40,near?32:20,Wing,(u,v)=>Color.Lerp(Color.Lerp(ink,Jade,v),Light,u*u*.84f),2);
            // The ocelli follow the bowed membrane through each wingbeat.
            for(int k=0;k<(near?3:0);k++){
                float center=.41f+.175f*k,span=.067f-.009f*k;
                Vector3 Spot(float t,float r)=>Wing(center+r*span*Mathf.Cos(Tau*t),
                    .395f+r*.122f*Mathf.Sin(Tau*t))+Vector3.up*.027f;
                m.Cord(32,t=>Spot(t,1),t=>.031f,Gold,2);
                m.Cord(26,t=>Spot(t,.68f),t=>.024f,Light,2);
                m.Jewel(Spot(0,0),new Vector3(.145f,.088f,.225f),Pearl,2);
            }
            int segments=near?64:36;
            m.Cord(segments,t=>Wing(t,0),t=>.19f*(1-.83f*t),Gold,2);
            m.Cord(segments,t=>Wing(t,.045f),t=>.068f,Pearl,2);
            m.Cord(segments,t=>Wing(t,1),t=>.121f*(1-.89f*t),Light,2);
            for(int k=1;k<12;k+=near?1:2){
                float f=k/12f;
                var q=Wing(f,.25f+.09f*Mathf.Cos(f*12));
                if(near)m.Jewel(q+Vector3.up*.05f,new Vector3(.16f,.073f,.28f)*(1-f*.6f),Pearl,2);
                m.Cord(14,t=>Wing(f*(.6f+.4f*t),.46f+.54f*t)+Vector3.up*.033f,
                    t=>.037f*(1-t*.62f),new Color(.51f,.84f,.87f),2);
            }
            m.Cord(14,t=>new Vector3(side*(1.35f+1.46f*t-.81f*t*t),.7f*t*t,2.8f+t*3.67f),
                t=>.42f*(1-t*.93f),Pearl,2);
            var eye=new Vector3(1.32f*side,.44f,2.53f);
            m.Jewel(eye,new Vector3(.22f,.16f,.26f),Gold,2);
            m.Jewel(eye+new Vector3(side*.09f,.034f,.087f),new Vector3(.165f,.138f,.203f),ink,2);
            m.Jewel(eye+new Vector3(side*.187f,.103f,.166f),Vector3.one*.054f,Pearl,2);
            m.Cord(42,t=>new Vector3(side*(.69f+.77f*t+.69f*Mathf.Sin(t*8)),.3f+1.21f*t,-3.81f-t*16.6f),
                t=>.125f*(1-.87f*t),Light,2);
        }
        m.Surface(near?48:32,near?36:24,(u,v)=>{
            float w=Mathf.Pow(Mathf.Max(0,Mathf.Sin(Mathf.PI*u)),.61f)*(1.11f+u*1.19f);
            return new Vector3(w*Mathf.Cos(v*Tau),.12f+w*.62f*Mathf.Sin(v*Tau),u*11.2f-6.38f);
        },(u,v)=>Color.Lerp(Pearl,ink,Mathf.SmoothStep(0,1,.53f+.72f*Mathf.Sin(v*Tau))),2);
        return m.Bake("Inkwing");
    }
    readonly Transform[] gates=new Transform[CloudFlight.Harps.Length],school=new Transform[RayVoyage.Count];
    // Keep a short history in seconds rather than frames. Clear the line on
    // a wrap, respawn or lost partner instead of drawing across the map.
    sealed class Ribbon {
        readonly Vector3[] chain=new Vector3[96];
        readonly float[] times=new float[96];
        readonly LineRenderer line;
        int first,count;
        public Ribbon(Transform parent,Material paint,bool local){
            var o=new GameObject("Wing ribbon");o.transform.SetParent(parent,false);
            line=o.AddComponent<LineRenderer>();
            line.sharedMaterial=paint;line.shadowCastingMode=ShadowCastingMode.Off;
            line.positionCount=0;line.useWorldSpace=true;
            line.startWidth=.062f;line.endWidth=.002f;
            line.startColor=local?new Color(1,.884f,.556f,.78f):new Color(.59f,.95f,1,.9f);
            line.endColor=new Color(.93f,.99f,1,0);
        }
        public void Clear(){first=count=line.positionCount=0;}
        public void Step(float time,Vector3 q,bool glide,int side){
            if(count>0 && (time<times[first] || (chain[first]-q).sqrMagnitude>121))Clear();
            while(count>0 && time-times[(first+count-1)%96]>.65f)count--;
            if(glide && (count==0 || (chain[first]-q).sqrMagnitude>.028f)){
                first=(first+95)%96;
                chain[first]=q;times[first]=time;
                count=Mathf.Min(96,count+1);
            }
            line.positionCount=count;
            for(int j=0;j<count;j++){
                int k=(first+j)%96;
                float t=time-times[k];
                var fall=new Vector3(.53f*side+.56f*Mathf.Sin(times[k]*4),-.92f+.47f*Mathf.Cos(times[k]*7),.1f);
                line.SetPosition(j,chain[k]+fall*t*t);
            }
        }
    }
    readonly Ribbon[] trails=new Ribbon[4];
    GameObject root;
    public readonly CloudHavens havens=new CloudHavens();
    Mesh gate,frame,animal,farAnimal;
    readonly MeshFilter[] rayMeshes=new MeshFilter[RayVoyage.Count];
    Material silk,trace;
    MaterialPropertyBlock rayMask;
    readonly MeshRenderer[] rays=new MeshRenderer[RayVoyage.Count];
    Transform Show(Mesh m,Transform parent,Mesh hull=null){
        var go=new GameObject(m.name);
        go.transform.SetParent(parent,false);
        // A new MeshCollider first tries the mesh already on the filter.
        // The harp artwork has no CPU copy in the Windows player.
        if(hull){
            go.layer=IslandContact.Layer;
            go.AddComponent<MeshCollider>().sharedMesh=hull;
        }
        go.AddComponent<MeshFilter>().sharedMesh=m;
        var r=go.AddComponent<MeshRenderer>();
        r.sharedMaterial=silk;r.shadowCastingMode=ShadowCastingMode.Off;
        return go.transform;
    }
    // Young rays follow the same wingbeat as the larger, rideable ones.
    internal Transform PassingRays(Transform owner){
        if(!root)Create();
        var pod=new GameObject("云鳐过境").transform;
        pod.SetParent(owner,false);
        for(int i=0;i<6;i++){
            var ray=Show(farAnimal,pod);
            float angle=i*60+9*Mathf.Sin(i*3);
            var course=Quaternion.Euler(0,angle,0);
            ray.localPosition=course*new Vector3(-18-i%3*4.1f,1.2f+i*1.24f,0);
            ray.localRotation=course*Quaternion.Euler(-3,0,-17);
            ray.localScale=Vector3.one*(.26f+.046f*(i%3));
        }
        return pod;
    }
    void Create(){
        root=new GameObject("风眠云海");
        silk=new Material(Resources.Load<Shader>("WindSilk"));
        trace=new Material(Resources.Load<Shader>("WindTrail"));
        rayMask=new MaterialPropertyBlock();
        gate=Harp(out frame);animal=Manta(true);farAnimal=Manta(false);
        for(int i=0;i<gates.Length;i++){
            gates[i]=Show(gate,root.transform,frame);
        }
        for(int i=0;i<school.Length;i++){
            school[i]=Show(farAnimal,root.transform);
            rayMeshes[i]=school[i].GetComponent<MeshFilter>();
            rays[i]=school[i].GetComponent<MeshRenderer>();
        }
        for(int i=0;i<trails.Length;i++)trails[i]=new Ribbon(root.transform,trace,i<2);
    }
    public void Step(float clock,Vector3 p,float heading,float speed,
                     bool paired=false,Vector3 other=default,float otherFace=0,float otherSpeed=0){
        havens.Step(p,clock,paired?other:null);
        if(p.y<74){
            if(root && root.activeSelf){
                foreach(var trail in trails)trail.Clear();
                root.SetActive(false);
            }
            return;
        }
        if(!root)Create();
        bool sync=!root.activeSelf;
        if(sync)root.SetActive(true);
        silk.SetFloat("_WindClock",clock);
        silk.SetFloat("_Reveal",Mathf.SmoothStep(0,1,Mathf.InverseLerp(74,115,p.y)));
        for(int i=0;i<gates.Length;i++){
            var center=CloudFlight.Nearest(CloudFlight.Harps[i],p);
            if(gates[i].position==center)continue;
            gates[i].SetPositionAndRotation(center,Quaternion.LookRotation(CloudFlight.Normal(i)));
            sync=true;
        }
        for(int i=0;i<school.Length;i++){
            var pose=RayVoyage.Sample(i,clock,p);
            float free=riders?.OnCourse(i)??1;
            if(Habits!=null && free>.65f)Glide(i,p,paired,other,ref pose);
            rays[i].enabled=free>.001f;
            school[i].SetPositionAndRotation(pose.center,pose.rotation);
            school[i].localScale=Vector3.one*(pose.scale*free);
            if(free<=.001f)continue;
            // Both silhouettes use the same deformation and complementary
            // pixels. Keep the rideable ray and its interaction pose intact.
            float d=(pose.center-p).magnitude/Mathf.Max(.01f,pose.scale);
            float fine=1-VistaFade.Rise(86,122,d);
            var target=fine>0?animal:farAnimal;
            if(rayMeshes[i].sharedMesh!=target)rayMeshes[i].sharedMesh=target;
            bool blend=fine>0 && fine<1;
            if(blend){
                VistaFade.Set(rayMask,0,fine);
                rays[i].SetPropertyBlock(rayMask);
                VistaFade.DrawRidge(silk,farAnimal,school[i],rayMask,fine);
            }else if(rays[i].HasPropertyBlock())rays[i].SetPropertyBlock(null);
        }
        if(sync)Physics.SyncTransforms();
        for(int i=0;i<trails.Length;i++){
            var t=trails[i];
            bool own=i<2;
            var who=own?p:other;
            var pos=who+Quaternion.Euler(0,own?heading:otherFace,0)*new Vector3(i%2==0?-.69f:.69f,1.48f,-.38f);
            if(!own&&!paired){t.Clear();continue;}
            t.Step(clock,pos,who.y>113 && (own?speed:otherSpeed)>8,i%2==0?-1:1);
        }
    }
    public void Dispose(){
        havens.Dispose();
        IslandResources.Free(root);IslandResources.Free(gate);IslandResources.Free(frame);
        IslandResources.Free(animal);IslandResources.Free(farAnimal);
        IslandResources.Free(silk);IslandResources.Free(trace);
    }
}
