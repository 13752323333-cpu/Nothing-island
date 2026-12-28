using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static ForestMesh;
using static EchoPassage;

// An isolated excursion. Only one set of rooms is resident. The world motor,
// the entrance and the player's saved shore position stay exactly where they were.
internal sealed partial class EchoGrotto : IDisposable {
    internal static readonly Vector3 Origin=new Vector3(4096,0,4096);
    internal readonly EchoPassage plan;
    readonly List<Mesh> owned=new List<Mesh>();
    readonly Material stone,air;
    readonly Transform root;
    readonly MeshRenderer[] beacons=new MeshRenderer[Heart+1];
    readonly float[] charged=new float[Heart+1];
    readonly MaterialPropertyBlock state=new MaterialPropertyBlock();
    readonly Transform[] corolla=new Transform[12];
    static readonly int Glow=Shader.PropertyToID("_Charge"),Listen=Shader.PropertyToID("_Listen"),
        Flow=Shader.PropertyToID("_RiverHead"),TimeKey=Shader.PropertyToID("_EchoClock");
    readonly ForestMesh haze;
    readonly Color rock,shale,water,leaf,light,spark;
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    static readonly Color Rim=C(0xc6a469),Gilt=C(0xffd98a);
    internal int Triangles {get;private set;}
    internal int Hulls {get;private set;}
    internal GameObject Owner=>root.gameObject;
    internal EchoGrotto(EchoPassage route){
        plan=route;
        bool violet=plan.Amethyst;
        rock=C(violet?0x344465:0x274950);shale=C(violet?0x59658a:0x466569);
        water=C(violet?0x235c85:0x187272);leaf=C(violet?0x616da3:0x53806a);
        light=C(violet?0x82ddff:0x76f6cd);spark=C(violet?0xe99af6:0xffbd67);
        rock=Color.Lerp(rock,ShoreTint*.52f,.18f);
        shale=Color.Lerp(shale,ShoreTint*.59f,.26f);
        leaf=Color.Lerp(leaf,ShoreTint*.65f,.46f);
        light=Color.Lerp(light,ShoreTint,.27f);
        spark=Color.Lerp(spark,ShoreTint,.37f);
        root=new GameObject(Title(plan.id)).transform;
        root.position=Origin;
        try{
            stone=Paint("EchoStone");
            air=Paint("EchoAir");
            haze=new ForestMesh(route.seed+1,Detail.Distant);
            Sculpt();
            DressBanks();
            ShoreDetails();
            Lamps();
            Place("水雾与萤火",haze,false,true);
            Step(0,0);
            Physics.SyncTransforms();
        }catch{Dispose();throw;}
    }
    Material Paint(string name){
        var shader=Resources.Load<Shader>(name);
        if(!shader || !shader.isSupported)throw new InvalidOperationException(name+" is unavailable");
        var paint=new Material(shader);
        paint.SetVector("_Cavern",new Vector4(Origin.x,Origin.z,plan.Bank,plan.Amethyst?1:0));
        if(name=="EchoStone")paint.SetColor("_ShoreGlow",ShoreTint);
        return paint;
    }
    MeshRenderer Place(string name,ForestMesh m,bool solid=false,bool translucent=false){
        var g=new GameObject(name);
        g.transform.SetParent(root,false);
        var mesh=m.Bake(name);
        owned.Add(mesh);
        Triangles+=(int)mesh.GetIndexCount(0)/3;
        g.AddComponent<MeshFilter>().sharedMesh=mesh;
        var show=g.AddComponent<MeshRenderer>();
        show.sharedMaterial=translucent?air:stone;
        show.shadowCastingMode=ShadowCastingMode.Off;show.receiveShadows=false;
        show.lightProbeUsage=LightProbeUsage.Off;show.reflectionProbeUsage=ReflectionProbeUsage.Off;
        if(solid){
            var hull=m.Bake(name+" · 碰撞",true);owned.Add(hull);
            Hulls+=(int)hull.GetIndexCount(0)/3;
            g.layer=IslandContact.Layer;
            g.AddComponent<MeshCollider>().sharedMesh=hull;
        }
        return show;
    }
    static void Drop(UnityEngine.Object item){
        if(!item)return;
        if(Application.isPlaying)UnityEngine.Object.Destroy(item);
        else UnityEngine.Object.DestroyImmediate(item);
    }
    public void Dispose(){
        if(root){root.gameObject.SetActive(false);Drop(root.gameObject);}
        foreach(var mesh in owned)Drop(mesh);
        owned.Clear();Drop(stone);Drop(air);
    }

    // The walkable bed and the arch use the same ring endpoints. UV-free
    // world coordinates in the rock shader bridge the facets across sections.
    void Sculpt(){
        const int bank=20,arch=22,rings=120;
        const int loop=bank+arch;
        var prior=new Vector3[loop];
        var row=new Vector3[loop];
        var m=new ForestMesh(plan.seed,Detail.Distant);
        for(int i=0;i<=rings;i++){
            float z=Lerp(Start,End,i/(float)rings),w=plan.Radius(z);
            for(int j=0;j<=bank;j++)row[j]=plan.Ground(w*(2f*j/bank-1),z);
            var center=new Vector3(plan.Spine(z),plan.Rise(z)-.78f,z);
            for(int k=1;k<arch;k++){
                float a=k*PI/arch;
                float fold=1+.076f*Sin(11*a+Sin(.17f*z))+.048f*Sin(5*a-.26f*z)+m.Range(-.026f,.025f);
                row[bank+k]=center+new Vector3(w*Cos(a),plan.Height(z)*Sin(a),0)*fold;
            }
            if(i==0 || i==rings){
                var c=center+Y*plan.Height(z)*.36f;
                for(int k=0;k<loop;k++){
                    var a=row[k];var b=row[(k+1)%loop];
                    if(i==0)m.EchoCap(c,a,b,rock);else m.EchoCap(c,b,a,rock);
                }
            }
            if(i>0){
                for(int j=0;j<loop;j++){
                    int next=(j+1)%loop;
                    bool floor=j<bank;
                    Color face=floor?shale:Color.Lerp(rock,shale,.25f+.21f*Sin(.46f*z+3*j));
                    m.Quad(prior[j],row[j],row[next],prior[next],face*(floor?1:m.Range(.92f,1.08f)),floor?1:0,true);
                }
                for(int side=0;side<=1;side++){
                    int j=side==0?0:bank;
                    Vector3 Lip(Vector3 q,float f)=>new Vector3(Lerp(plan.Spine(q.z),q.x,f),plan.Rise(q.z)-.315f,q.z);
                    var p=prior[j];var q=row[j];
                    if(side==0)m.Quad(Lip(p,1.04f),Lip(q,1.04f),Lip(q,.43f),Lip(p,.43f),water,2);
                    else m.Quad(Lip(p,.43f),Lip(q,.43f),Lip(q,1.04f),Lip(p,1.04f),water,2);
                }
            }
            (row,prior)=(prior,row);
        }
        Place("熔蚀穹顶与双溪",m,true);
    }

    Vector3 BankPoint(float z,float v)=>plan.Ground(plan.Radius(z)*v,z);
    void DressBanks(){
        var m=new ForestMesh(plan.seed+7,Detail.Distant);
        for(int s=-1;s<=1;s+=2){
            for(float z=Start+2;z<End-1;z+=m.Range(1.7f,3.55f)){
                float h=plan.Height(z),size=m.Range(.71f,1.34f);
                var baseRock=BankPoint(z,s*m.Range(.885f,.99f));
                float rise=h*m.Range(.18f,.71f);
                var crown=baseRock+Y*rise;
                float wide=Min(plan.Radius(z)*.19f,m.Range(1.55f,3.3f));
                m.Tube(baseRock-Y,crown,wide*1.21f,wide*.74f,Color.Lerp(rock,shale,m.Range(.1f,.7f)),7,0,true);
                m.Tube(crown,crown+Y*size*.34f,wide*.77f,wide*.66f,leaf,7,3,false);
                for(int j=0;j<3;j++){
                    float u=m.Range(.1f,.85f)*s;
                    var top=BankPoint(z,u)+Y*(h*Sqrt(1-u*u)+1.94f);
                    float length=Min(h-3,h*m.Range(.18f,.49f)+2.1f);
                    var tip=top-Y*length+X*m.Range(-.49f,.49f);
                    m.Tube(top,tip,Min(1.48f,.204f*length),.04f,rock,6,0,false);
                    if(j==0 && h>11){
                        m.Tube(tip+Y*1.1f,tip-Y*.61f,.183f,.013f,light,5,4,false);
                        haze.EchoHalo(tip,light,.84f);
                    }
                }
                var foot=BankPoint(z,s*m.Range(.69f,.91f));
                m.Crown(foot,Y*.94f+new Vector3(1.05f,.62f,1.9f)*size,shale,7,0);
                if(m.Range(0,1)>.49f)Cluster(m,foot+Y*1.1f,size*2.33f);
                float ledge=s*m.Range(.46f,.57f);
                var bank=BankPoint(z,ledge);
                float low=m.Range(.48f,1.51f);
                m.Crown(bank,new Vector3(1.07f,.53f,1.25f)*low,leaf,7,3);
                if(m.Range(0,1)>.58f)Cluster(m,bank+Y*.24f,low);
                for(int n=0;n<11;n++){
                    var d=Rad(n*2.39f+z);
                    float length=m.Range(.27f,1.05f)*low;
                    m.Quad(bank+Y*.19f,bank+d*.28f+Y*length,
                        bank+d*.61f+Y*length*1.06f,bank+Vector3.Cross(d,Y)*.21f+Y*.18f,leaf*m.Range(.9f,1.35f),3);
                }
                var dot=BankPoint(z,s*m.Range(.24f,.77f))+Y*m.Range(1.15f,5.6f);
                haze.EchoHalo(dot,light,m.Range(.024f,.08f),1);
            }
        }
        for(int step=0;step<=Chambers;step++){
            float z=Depth(step);
            // Limestone ribs in the neck of each hall. The centre is
            // always wide enough for a winged traveller and a trailing eye.
            float throat=z-17;
            var gate=plan.Ground(0,throat);
            for(int k=0;k<12;k++){
                Vector3 Arch(int n)=>gate+X*(5.13f*Cos(PI*n/12))+Y*(1.52f+5.63f*Sin(PI*n/12));
                var a=Arch(k);var b=Arch(k+1);
                if(k==0)m.Tube(a-Y*3,a,.88f,.72f,shale,8,0);
                if(k==11)m.Tube(b-Y*3,b,.88f,.72f,shale,8,0);
                m.Tube(a,b,.71f,.74f,shale,8,0);
                m.Tube(a-Z*.732f,b-Z*.732f,.046f,.046f,Rim,6,6,false);
                if(k>3 && k<9){
                    var end=a-Y*m.Range(.99f,1.93f);
                    m.Tube(a,end,.044f,.037f,Rim,5,6,false);
                    m.Tube(end+Y*.3f,end,.153f,.027f,light,5,4,false);
                    haze.EchoHalo(end,light,.87f);
                }
            }
            for(int s=-1;s<=1;s+=2){
                SpringLip(m,s,z+1);
                var well=BankPoint(z,s*.25f);
                haze.EchoVeil(well-X*4.5f,well+X*4.5f,Y*plan.Height(z)-X*(s*2.7f),light,2);
                haze.EchoVeil(well-Z*5,well+Z*5,Y*plan.Height(z)-X*(s*2.7f),light,2);
                Cluster(m,BankPoint(z+6,s*.65f),m.Range(4.3f,7.3f));
            }
            for(int n=0;n<90;n++){
                float v=m.Range(-.91f,.91f);
                var q=BankPoint(z+m.Range(-11,11),v)+Y*m.Range(.81f,Min(13,plan.Height(z)*.62f));
                haze.EchoHalo(q,n%4==0?spark:light,m.Range(.022f,.106f),1);
            }
        }
        Fringe(Place("石门、垂乳与发光岩床",m,true));
    }
    void Fringe(MeshRenderer show){
        state.Clear();
        state.SetFloat("_Fringe",1);
        show.SetPropertyBlock(state);
        state.Clear();
    }
    void Cluster(ForestMesh m,Vector3 at,float size){
        for(int i=0;i<5;i++){
            float h=size*(i==0?1:m.Range(.31f,.84f));
            var d=Rad(i*2.4f+at.z);
            var start=at+(i==0?Vector3.zero:d*size*.28f)-Y*.21f*size;
            var end=start+Y*h+d*(i==0?.09f:.34f)*h;
            var tint=Color.Lerp(light,spark,m.Range(.07f,.93f));
            if(plan.Amethyst){
                m.Tube(start,end,h*.19f,h*.164f,tint*.77f,6,4,h>2.1f);
                m.Tube(end,end+(end-start)*.23f,h*.164f,0,tint,6,4,false);
            }else{
                m.Tube(start,end,h*.111f,h*.072f,shale,7,0,h>2.1f);
                m.Tube(end-Y*.04f*h,end+Y*.023f*h,h*.078f,h*.38f,tint,10,4,false);
                m.Tube(end+Y*.023f*h,end+Y*.19f*h,h*.38f,h*.23f,tint*.83f,10,4,false);
                m.Tube(end+Y*.19f*h,end+Y*.23f*h,h*.23f,.023f,tint,10,4,false);
            }
            if(i==0)haze.EchoHalo(end,tint,h*.93f);
        }
    }
}

internal sealed partial class ForestMesh {
    internal void EchoCap(Vector3 at,Vector3 b,Vector3 c,Color tint){
        var n=FacetNormal(b-at,c-at);
        Face(Point(at,n,tint,0),Point(b,n,tint,0),Point(c,n,tint,0),true);
    }
    internal void EchoHalo(Vector3 at,Color color,float radius,int kind=0)=>EchoVeil(at,at,Vector3.zero,color,kind,radius);
    internal void EchoVeil(Vector3 a,Vector3 b,Vector3 span,Color color,int kind,float radius=1){
        int start=p.Count;
        for(int i=0;i<4;i++){
            bool right=i==1 || i==2,high=i>=2;
            int v=Point((right?b:a)+(high?span:Vector3.zero),Vector3.up,color,kind);
            grain[v]=new Vector2(right?radius:-radius,high?radius:-radius);
        }
        Face(start,start+1,start+2,false);Face(start,start+2,start+3,false);
    }
}
