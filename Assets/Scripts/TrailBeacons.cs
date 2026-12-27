using UnityEngine;
using static ForestMesh;
using static UnityEngine.Mathf;

// The old footpaths lead to four instruments per island. Their feet sit
// outside the junction so all four approaches remain clear. Only their
// lightweight moving parts turn, with the same response for both travellers.
internal sealed class TrailBeacons : System.IDisposable {
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    static readonly string[] Names={"回风车","悬月弦","萤花灯","小星仪"};
    static readonly string[] Lines={
        "看，风车又转起来了。你一靠近，它就知道风从哪儿来。",
        "月亮缺了一小块，正好能挂上这几根弦。",
        "原来萤火虫睡着了，花会替它们守一盏灯。",
        "最小的那颗星也有自己的路。我们再陪它转一圈吧。"
    };
    const int Count=(HiddenCove.Index+1)*FarTrails.Spokes;
    static readonly float[] Height={3.9f,2.47f,2.68f,2.87f};
    static readonly int Center=Shader.PropertyToID("_Center"),Enamel=Shader.PropertyToID("_Enamel");
    readonly Transform root=new GameObject("远岸环径").transform;
    readonly Material paint=new Material(Resources.Load<Shader>("TrailRelic"));
    readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
    readonly Transform[] dials=new Transform[Count];
    readonly Renderer[,] parts=new Renderer[Count,4];
    readonly Vector3[] sites=new Vector3[Count];
    readonly bool[] within=new bool[Count],visited=new bool[Count];
    internal Vector3 Point(int index)=>sites[index];
    internal string Name(int index)=>Names[index%FarTrails.Spokes];
    internal bool Seen(int index)=>visited[index];
    internal void Mark(int index)=>visited[index]=true;
    readonly float[] wakeAt=new float[Count];
    readonly float[] phase=new float[Count];
    // Integrate a short torque pulse. Retain the current phase on a second
    // approach, even when the previous turn has not yet finished.
    float Offset(int i,float t){
        float travel=i%4==0?144:i%4==2?24:73;
        float x=Max(0,t-wakeAt[i])*2.9f;
        return phase[i]+travel*(1-(1+x)*Exp(-x));
    }
    internal TrailBeacons(Chart map){
        var bases=new Mesh[8];var gears=new Mesh[8];var shells=new Mesh[4];
        for(int j=0;j<8;j++){
            BeaconForge.Create(j%4,j<4,out bases[j],out gears[j]);
            if(j<4)shells[j]=Shell(j);
        }
        for(int i=0;i<Count;i++){
            int id=i/4,arm=i%4;
            bool cove=id==HiddenCove.Index;
            var land=cove?null:map.islands[id];
            var center=cove?HiddenCove.Center:land.P;
            float radius=cove?HiddenCove.Size:land.s;
            var offset=FarTrails.Instrument(id,radius,arm);
            var site=center+offset;
            site.y=cove?HiddenCove.Floor(site):land.Floor(site);
            sites[i]=site;wakeAt[i]=-100;
            var body=new GameObject(Names[arm]){layer=IslandContact.Layer}.transform;
            body.SetParent(root,false);
            body.SetPositionAndRotation(site,Quaternion.LookRotation(-offset,Y));
            body.gameObject.AddComponent<MeshCollider>().sharedMesh=shells[arm];
            var pivot=new GameObject("转芯").transform;
            pivot.SetParent(body,false);
            pivot.localPosition=Y*Height[arm]+Z*(arm==0?.43f:0);
            dials[i]=pivot;
            for(int j=0;j<4;j++){
                bool moving=(j&1)!=0;
                int model=arm+(j>=2?4:0);
                var part=new GameObject(j>=2?"远景":"近景");
                part.transform.SetParent(moving?pivot:body,false);
                part.AddComponent<MeshFilter>().sharedMesh=moving?gears[model]:bases[model];
                var r=part.AddComponent<MeshRenderer>();
                r.sharedMaterial=paint;
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.TwoSided;
                parts[i,j]=r;
            }
            var group=body.gameObject.AddComponent<LODGroup>();
            group.SetLODs(new[]{
                new LOD(.171f,new[]{parts[i,0],parts[i,1]}),
                new LOD(.014f,new[]{parts[i,2],parts[i,3]})
            });
            group.localReferencePoint=Y*2.24f;
            group.size=5.6f;
            SetFinish(i);
        }
    }
    void SetFinish(int i){
        var o=sites[i]+Y*(Height[i%4]+(i%4==2?.277f:0));
        block.SetVector(Center,new Vector4(o.x,o.y,o.z,wakeAt[i]));
        block.SetColor(Enamel,C(RainBell.Pigment(i/4)));
        for(int j=0;j<4;j++)parts[i,j].SetPropertyBlock(block);
    }
    // Only the stationary load-bearing parts block the path. Do not cook
    // copper wire, thin petals or a turning sail into the physics mesh.
    static Mesh Shell(int type){
        var shape=new ForestMesh(672+type,ForestMesh.Detail.Distant);
        void Column(Vector3 a,Vector3 b,float r,float end)=>shape.Tube(a,b,r,end,Color.white,16,1);
        Column(-Y*1.50f,Y*.29f,1.09f,1);
        Column(Y*.29f,Y*.59f,.886f,.817f);
        if(type==1){
            foreach(int j in new[]{-1,1}){
                var p=X*(.555f*j)+Y*.58f;
                Column(p,p+Y*.88f,.18f,.13f);
            }
        }else{
            Column(Y*.58f,Y*1.31f,.51f,.224f);
            if(type==0)Column(Y*1.30f,Y*4.03f,.19f,.133f);
            if(type==2){
                Column(Y*1.30f,Y*1.89f,.204f,.24f);
                Column(Y*1.89f,Y*2.17f,.26f,.665f);
            }
            if(type==3)Column(Y*1.30f,Y*1.51f,.24f,.42f);
        }
        return shape.Bake(Names[type]+" solid",true);
    }
    internal string Nearby(int region,Vector3 player){
        if(region<0 || region>HiddenCove.Index)return null;
        for(int j=0;j<4;j++)if((sites[region*4+j]-player).sqrMagnitude<81)return Lines[j];
        return null;
    }
    internal void Step(float t,Vector3 player,MeadowWake wake,IslandSound sound=null){
        paint.SetFloat("_T",t);
        for(int i=0;i<Count;i++){
            var q=sites[i];
            bool near=(q-wake.Nearest(q,player,out _)).sqrMagnitude<81;
            if(near && !within[i]){
                Mark(i);
                phase[i]=Repeat(Offset(i,t),360);
                wakeAt[i]=t;
                var voice=(i%4) switch {
                    0=>IslandSound.Fx.Axle,1=>IslandSound.Fx.String,
                    2=>IslandSound.Fx.Chimes,_=>IslandSound.Fx.Clock
                };
                sound?.Play(voice,q+Y*1.6f,.204f,19,.6f);
                SetFinish(i);
            }
            within[i]=near;
            int type=i%4;
            if(type==1)continue;
            float spin=t*(type==0?19:type==2?3:14)+Offset(i,t);
            dials[i].localRotation=Quaternion.AngleAxis(spin,type==0?Z:Y);
        }
    }
    public void Dispose(){IslandResources.FreeMeshes(root,true);IslandResources.Free(paint);}
}
