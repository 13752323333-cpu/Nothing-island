using UnityEngine;
using UnityEngine.Rendering;
using System;
using System.Collections.Generic;
using System.IO;

[Serializable] public class Place {
    public string n;
    public float x,y,z,s,r,h;
    public Vector3 P => new Vector3(x,y,z);
    public float Floor(Vector3 p) {
        float a=p.x-x,b=p.z-z,d=Mathf.Sqrt(a*a+b*b);
        if(d>s)return -100;
        return y+.56f*Mathf.Cos(a*.21f+b*.09f)+.43f*Mathf.Sin(b*.32f-a*.13f)+
            .8f*Mathf.Sin(.15f*a)*Mathf.Sin(.19f*b)-1.24f*Mathf.Pow(d/s,7);
    }
}
[Serializable] public class Chart {
    public Place[] islands,props,seeds;
    public float Floor(Vector3 p,out int index) {
        index=-1;
        for(int i=0;i<islands.Length;i++) {
            float y=islands[i].Floor(p);if(y>-90){ index=i;return y; }
        }
        return -100;
    }
}
public sealed class Meadow {
    readonly Dictionary<string,Mesh> shapes=new Dictionary<string,Mesh>();
    readonly Material[] ink=new Material[5];
    readonly List<Transform> mills=new List<Transform>();
    readonly List<Transform> clouds=new List<Transform>();
    readonly Transform[] petals=new Transform[90],birds=new Transform[14];
    readonly Transform[] seeds,halos;
    public readonly Chart chart;
    readonly Mesh quad;
    readonly Material glow,shadow;
    public Meadow() {
        chart=JsonUtility.FromJson<Chart>(Resources.Load<TextAsset>("Isles").text);
        var bytes=Resources.Load<TextAsset>("Meadow").bytes;
        using(var r=new BinaryReader(new MemoryStream(bytes))) {
            int count=r.ReadInt32();
            for(int j=0;j<count;j++){
                string name=System.Text.Encoding.ASCII.GetString(r.ReadBytes(16)).TrimEnd('\0');
                int nv=r.ReadInt32(),ni=r.ReadInt32();
                var p=new Vector3[nv];var c=new Color32[nv];var t=new int[ni];
                for(int k=0;k<nv;k++){
                    p[k]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                    c[k]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
                }
                Buffer.BlockCopy(r.ReadBytes(ni*4),0,t,0,ni*4);
                var mesh=new Mesh {name=name,indexFormat=nv>65534?IndexFormat.UInt32:IndexFormat.UInt16};
                mesh.vertices=p;mesh.colors32=c;mesh.triangles=t;mesh.RecalculateBounds();mesh.UploadMeshData(true);
                shapes.Add(name,mesh);
            }
        }
        for(int i=0;i<5;i++) {
            ink[i]=new Material(Resources.Load<Shader>("Painted"));ink[i].SetFloat("_Kind",i);
        }
        RenderSettings.skybox=new Material(Resources.Load<Shader>("Dawn"));
        quad=new Mesh();
        quad.vertices=new[]{new Vector3(-.5f,-.5f),new Vector3(.5f,-.5f),new Vector3(.5f,.5f),new Vector3(-.5f,.5f)};
        quad.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};
        quad.triangles=new[]{0,1,2,0,2,3};
        glow=new Material(Resources.Load<Shader>("Haze"));glow.SetColor("_Tint",new Color(1,.90f,.42f,.87f));
        shadow=new Material(glow);shadow.SetColor("_Tint",new Color(.06f,.14f,.29f,.89f));
        foreach(var a in chart.props){
            Transform o=Part(a.n,null,a.P);
            o.localScale=new Vector3(a.s,a.h,a.s);o.eulerAngles=new Vector3(0,a.r,0);
            if(a.n=="Sails")mills.Add(o);
            if(a.n=="Cloud")clouds.Add(o);
        }
        int l=chart.seeds.Length;seeds=new Transform[l];halos=new Transform[l];
        for(int k=0;k<l;k++) {
            seeds[k]=Part("Seed",null,chart.seeds[k].P);
            halos[k]=Panel(false);halos[k].localScale=Vector3.one*3.8f;
        }
        for(int j=0;j<birds.Length;j++)birds[j]=Part("Swift",null,Vector3.zero);
        for(int j=0;j<petals.Length;j++)petals[j]=Part("Petal",null,Vector3.zero);
    }
    public Transform Part(string n,Transform parent,Vector3 pos){
        int kind=n.StartsWith("Grass")?1:n=="Ribbon"?2:n=="Cloud"?3:n=="Seed"?4:0;
        var t=Make(n,shapes[n],ink[kind]);t.SetParent(parent,false);t.localPosition=pos;return t;
    }
    Transform Make(string n,Mesh m,Material mat){
        var g=new GameObject(n);
        g.AddComponent<MeshFilter>().sharedMesh=m;
        var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=mat;
        r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
        return g.transform;
    }
    public Transform Panel(bool dark) => Make("Mist",quad,dark?shadow:glow);
    public void Step(float t,Transform cam,Vector3 p,int mask) {
        Shader.SetGlobalFloat("_Dusk",.5f-.5f*Mathf.Cos(t*.021f));
        Shader.SetGlobalFloat("_Breeze",t);
        foreach(var m in mills)m.localRotation=Quaternion.Euler(0,m.position.x<0?-12:0,t*13);
        int idx=0;
        foreach(var a in chart.props)if(a.n=="Cloud") {
            clouds[idx++].position=a.P+Vector3.right*(5*Mathf.Sin(.031f*t+a.z));
        }
        for(int k=0;k<seeds.Length;k++) {
            bool live=(mask&(1<<k))==0;
            seeds[k].gameObject.SetActive(live);halos[k].gameObject.SetActive(live);
            if(!live)continue;
            var q=chart.seeds[k].P+Vector3.up*(.18f*Mathf.Sin(2*t+k));
            seeds[k].SetPositionAndRotation(q,Quaternion.Euler(0,t*53,0));
            halos[k].SetPositionAndRotation(q,cam.rotation);
        }
        for(int i=0;i<birds.Length;i++) {
            float angle=t*.14f+i*.093f+i/5*2.3f;
            float radius=30+(i%5)*2.3f;
            var q=new Vector3(radius*Mathf.Sin(angle),13+i%5+1.7f*Mathf.Sin(2*angle),18+radius*Mathf.Cos(angle));
            birds[i].SetPositionAndRotation(q,Quaternion.Euler(0,90+angle*Mathf.Rad2Deg,15*Mathf.Sin(t+i)));
        }
        for(int i=0;i<petals.Length;i++) {
            float x=Mathf.Repeat(37.21f*i+t*1.05f-p.x,26)-13+p.x;
            float z=Mathf.Repeat(53.77f*i-p.z+.6f*Mathf.Sin(t+i),26)-13+p.z;
            float y=Mathf.Repeat(17.21f*i-.72f*t-p.y,12)-3+p.y;
            petals[i].SetPositionAndRotation(new Vector3(x,y,z),Quaternion.Euler(43*i,60*t+i,54*t));
        }
    }
}
public sealed class Hare {
    public readonly Transform root;
    readonly Transform body,kite,scarf,shadow;
    readonly Transform[] feet=new Transform[2],ears=new Transform[2],arms=new Transform[2];
    public Hare(Meadow world,bool guest=false) {
        root=new GameObject(guest?"Companion":"Courier").transform;
        body=world.Part("Hare",root,Vector3.zero);
        for(int i=0;i<2;i++){
            float s=i*2-1;string k=i==0?"L":"R";
            ears[i]=world.Part("Ear"+k,body,new Vector3(s*.178f,1.51f,0));
            feet[i]=world.Part("Boot"+k,body,new Vector3(s*.164f,.35f,0));
            arms[i]=world.Part("Arm"+k,body,new Vector3(s*.327f,.787f,0));
        }
        scarf=world.Part("Ribbon",body,new Vector3(.32f,.93f,-.313f));
        kite=world.Part("Kite",body,new Vector3(0,2.36f,0));
        if(guest)world.Part("Petal",ears[1],new Vector3(.1f,.31f,-.11f)).localScale=Vector3.one*2;
        shadow=world.Panel(true);shadow.SetParent(root,false);
    }
    public void Put(Vector3 p,float heading,float speed,int mode,float t,float floor){
        bool air=mode==1,rest=mode==2;
        root.SetPositionAndRotation(p,Quaternion.Euler(0,heading,0));
        float walk=Mathf.Min(1,speed/5),phase=t*11;
        body.localPosition=Vector3.up*(rest?-.21f:air?0:.015f*Mathf.Sin(t*2)+.083f*walk*Mathf.Abs(Mathf.Sin(phase)));
        body.localEulerAngles=new Vector3(air?14:rest?-7:6*walk,0,0);
        for(int i=0;i<2;i++){
            float s=i*2-1,w=s*walk*Mathf.Sin(phase);
            feet[i].localEulerAngles=new Vector3(air?35:rest?-80:43*w,0,0);
            arms[i].localEulerAngles=new Vector3(-37*w,0,s*(air?122:9));
            ears[i].localEulerAngles=new Vector3((air?-42:-7)-walk*10+5*Mathf.Sin(3*t+s),0,s*4);
        }
        kite.gameObject.SetActive(air);kite.localEulerAngles=new Vector3(-26,0,0);
        scarf.localEulerAngles=new Vector3(air?6:-32+23*walk,9*Mathf.Sin(4*t),0);
        shadow.gameObject.SetActive(floor>-90);
        shadow.position=new Vector3(p.x,floor+.085f,p.z);
        shadow.eulerAngles=new Vector3(90,0,0);shadow.localScale=Vector3.one*2.47f;
    }
}
