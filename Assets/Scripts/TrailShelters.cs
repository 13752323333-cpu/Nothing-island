using UnityEngine;
using System.Collections.Generic;
using static ForestMesh;

// Local +Z points inside the cottage. Each porch is accessible from the ground.
// These are fixed clearings in the existing chart, not new islands or save slots.
internal sealed partial class TrailShelters {
    static Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    static readonly Vector3[] Sites={
        P(-15,.51f,-14),P(14,-.35f,-5),P(6,.25f,-23),
        P(-11,-.05f,-11),P(6,.34f,-23),P(10.75f,.24f,-16.2f)
    };
    static readonly int[] Heading={-63,48,41,-50,38,180};
    static readonly string[] Titles={"Moss keeper's hut","Binder's cottage","Wind gallery",
        "Rain pavilion","Woodworker's lodge","Moon landing"};
    static readonly int[] Roof={0x426a58,0x98512d,0x526940,0x6d5866,0x533a34,0x32455a};
    static readonly int[] Frame={0x76422b,0x794629,0x60452d,0x954740,0x894025,0x5f5046};
    static readonly int[] Glass={0xffbb62,0xffcf78,0xff9e45,0xff91a1,0xff8d39,0x83dfff};
    static readonly Color Brass=C(0xd69947),Dark=C(0x392920),Stone=C(0x756e64);
    readonly Transform[] sites=new Transform[6];
    readonly List<Mobile> mobiles=new List<Mobile>();
    readonly Vector4[] lightA=new Vector4[6],lightB=new Vector4[6];
    readonly AudioClip[] porcelain=new AudioClip[3];
    static readonly int LightA=Shader.PropertyToID("_PorchA"),LightB=Shader.PropertyToID("_PorchB");
    readonly Material mat;
    // Two waylights guide a traveller without placing a marker over the view.
    static readonly Vector3[] Guides={
        P(-7.35f,0,-16.62f),P(-10.52f,0,-19.45f),
        P(12.7f,0,-26.5f),P(12,0,-17),
        P(2.8f,0,-33.4f),P(3.1f,0,-19.5f),
        P(-2.6f,0,-22.35f),P(-6.3f,0,-16),
        P(2.7f,0,-18),P(-5,0,-15.5f),
        P(3.7f,0,-25.5f),P(7.33f,0,-27.9f)
    };
    void Waylights(Meadow world,int id){
        var m=new ForestMesh(622+id);
        var center=world.chart.islands[id].P;
        for(int k=0;k<2;k++){
            var foot=Guides[2*id+k];
            float ground=IslandContact.Surface(center+foot,2.3f);
            foot.y=(ground>center.y-3.8f?ground:world.chart.islands[id].Floor(center+foot))-center.y;
            var dir=Rad(1.47f*k+.87f*id+.12f);
            var tip=foot+Y*(k==1?3.46f:3.14f);
            m.Tube(foot-Y*1.36f,foot+Y*.41f,.28f,.205f,Stone,9,6);
            m.Tube(foot,tip,.138f,.085f,C(Frame[id]),10);
            Beam(m,tip-Y*.29f-dir*.18f,tip-Y*.24f+dir*1.13f,.072f,C(Frame[id]));
            Beam(m,tip-Y*.96f,tip-Y*.245f+dir*.58f,.059f,Brass,7);
            m.Tube(tip-Y*.08f,tip+Y*.14f,.178f,.016f,Brass,8,7,false);
            Lamp(m,id,tip-Y*.24f+dir*.9f,k==1?.27f:.15f,.81f);
            for(int n=0;n<5;n++){
                var b=foot+Y*.43f+Rad(n*1.257f)*.126f;
                m.Blade(b,Rad(n*1.257f)*.27f-Y*.186f,Rad(n*1.257f+1.57f)*.073f,C(0x74934e));
            }
        }
        m.Place("Lights along the path "+id,mat,center);
    }
    int active=-1;
    sealed class Mobile {
        public Transform root;
        public HangingBell joint;
        public AudioSource sound;
        public int id;
        public float phase,next,age=20,reply=-1;
        public bool welcomes;
        public bool near;
    }
    public static Vector3 Site(Chart map,int id)=>map.islands[id].P+Sites[id];
    public static bool Beneath(Chart map,Place a){
        int id=a.isle;
        if(id<0)return false;
        var q=Quaternion.Euler(0,-Heading[id],0)*(a.P-Site(map,id));
        if(id==5)return Mathf.Abs(q.x)<1.76f && q.z>=-5.8f && q.z<=5.1f;
        return Mathf.Abs(q.x)<(id==2?2.36f:2.89f) && q.z>=-3.4f && q.z<=2.57f;
    }
    internal Transform Anchor(int id)=>sites[id];
    public TrailShelters(Meadow world){
        mat=world.trees.wood;
        for(int i=0;i<porcelain.Length;i++)porcelain[i]=Tinkle(i);
        for(int i=0;i<6;i++){
            var m=new ForestMesh(7435+73*i);
            Vector3 center=Site(world.chart,i);
            Quaternion rotation=Quaternion.Euler(0,Heading[i],0);
            var timber=C(Frame[i]);
            Vector3 front,other;
            if(i==5){
                Pier(m,timber,out front,out other);
            }else{
                float w=i==2?2.22f:2.76f;
                Deck(m,w,timber,center,rotation);
                if(i==2||i==3)Pavilion(m,i,w,timber,out front,out other);
                else Cottage(m,i,timber,out front,out other);
            }
            // Batch the body and furniture. Only the bell parts move.
            var root=m.Place(Titles[i],mat,center);
            root.rotation=rotation;sites[i]=root;
            Waylights(world,i);
            lightA[i]=LampPosition(root,front);
            lightB[i]=LampPosition(root,other);
            if(i==5){
                Chime(i,P(1.47f,3.16f,-2.1f),0);
            }else if(i==2){
                for(int k=-2;k<=2;k++)Chime(i,P(.79f*k,3.88f-.18f*Mathf.Abs(k),-1.98f),k+2);
            }else if(i==3){
                Chime(i,P(-.84f,3.33f,-2.26f),0);
                Chime(i,P(.84f,3.33f,-2.26f),1);
            }else Chime(i,P(.56f,3.45f,-3.07f),0);
        }
        Focus(-1);
    }
    static Vector4 LampPosition(Transform root,Vector3 local){
        var p=root.TransformPoint(local);
        return new Vector4(p.x,p.y,p.z,1);
    }
    public void Focus(int id){
        Shader.SetGlobalVector(LightA,id<0?Vector4.zero:lightA[id]);
        Shader.SetGlobalVector(LightB,id<0?Vector4.zero:lightB[id]);
    }
    // A short, inharmonic ceramic impact. One shared clip per shell size.
    static AudioClip Tinkle(int k){
        const int rate=24000;
        var data=new float[rate*2];
        float hz=1271-117*k;
        for(int n=0;n<data.Length;n++){
            float t=n/(float)rate,phase=t*6.2831853f*hz;
            float ring=.32f*Mathf.Sin(phase)+.11f*Mathf.Sin(phase*1.013f);
            float strike=.21f*Mathf.Sin(phase*2.497f)+.08f*Mathf.Sin(phase*3.78f);
            data[n]=Mathf.Min(1,t*1350)*Mathf.Exp(-3.6f*t)*(ring+strike*Mathf.Exp(-12*t));
        }
        var clip=AudioClip.Create("Porcelain wind "+k,data.Length,1,rate,false);
        clip.SetData(data,0);return clip;
    }
    void Chime(int id,Vector3 at,int ordinal){
        var cup=new ForestMesh(38+ordinal,ForestMesh.Detail.Close);
        var color=Color.Lerp(C(Glass[id]),C(0xfff4d6),.4f);
        cup.Tube(Vector3.zero,-Y*.31f,.013f,.013f,Dark,5,0,false);
        float size=.147f+.024f*((id+ordinal)%3);
        cup.Tube(-Y*.31f,-Y*.38f,.04f,size*.8f,Brass,14,7,false);
        cup.Tube(-Y*.38f,-Y*.58f,size*.8f,size,color,18,9,false);
        cup.Tube(-Y*.58f,-Y*.62f,size*1.07f,size*1.09f,Brass,18,7,false);
        cup.Tube(-Y*.62f,-Y*.625f,size*.89f,size*.89f,Dark,16,0,false);
        cup.Hoop(-Y*.571f,X,Z,size,.008f,Brass,7,32);
        int petals=5+id;
        for(int k=0;k<petals;k++){
            var d=Rad(k*6.283185f/petals);
            cup.Vane(d*(.85f*size)-Y*.39f,d*(.16f*size)-Y*.154f,
                Vector3.Cross(d,Y)*size*.213f,d*.011f,C(Roof[id]),Brass,7);
        }
        cup.SolidSkin(0,ForestMesh.Skin.Structure,.014f);
        var t=cup.Place("A porcelain bell",mat,Vector3.zero);
        t.SetParent(sites[id],false);t.localPosition=at;
        var tail=new ForestMesh(104,ForestMesh.Detail.Close);
        tail.Tube(Vector3.zero,-Y*.18f,.017f,.017f,Brass,6,7,false);
        tail.Tube(-Y*.1f,-Y*.19f,.056f,.048f,Brass,9,7,false);
        for(int k=0;k<5;k++){
            var a=-Y*(.18f+.094f*k)+Z*(.035f*Mathf.Sin(k));
            var b=-Y*(.18f+.094f*(k+1))+Z*(.035f*Mathf.Sin(k+1));
            tail.Quad(a-X*.066f,a+X*.066f,b+X*.066f,b-X*.066f,k==3?Brass:color,k==3?7:9);
        }
        var striker=tail.Place("Silk wish",mat,Vector3.zero,false);
        striker.SetParent(t,false);striker.localPosition=-Y*.585f;
        WaterBody.Pill(striker,-Y*.102f,.058f,.205f);
        var joint=new HangingBell(t,WaterBody.Gauge(sites[id]),1.235f,size*1.09f,striker);
        var sound=t.gameObject.AddComponent<AudioSource>();
        sound.playOnAwake=false;sound.spatialBlend=1;sound.minDistance=2;sound.maxDistance=17;
        sound.rolloffMode=AudioRolloffMode.Linear;sound.dopplerLevel=0;
        sound.clip=porcelain[(id+ordinal)%porcelain.Length];
        mobiles.Add(new Mobile{root=t,joint=joint,sound=sound,id=id,phase=id*1.27f+ordinal*2.36f,welcomes=ordinal==(id==2?2:0)});
    }
    public void Call(int id,Vector3 player,float t){
        Mobile closest=null;
        float distance=16;
        foreach(var m in mobiles){
            if(m.id!=id)continue;
            float d=Vector3.Distance(m.root.position,player);
            if(d<distance){distance=d;closest=m;}
        }
        if(closest!=null && closest.reply<0)closest.reply=t+.52f+.053f*distance;
    }
    public void Step(int id,Vector3 player,float t,float dt,float volume=1,Vector3? guest=null){
        bool arrived=active!=id;
        active=id;
        float calm=Shader.GetGlobalFloat("_GroveCalm");
        foreach(var m in mobiles){
            if(m.id!=id){
                if(arrived){m.near=false;m.reply=-1;if(m.sound.isPlaying)m.sound.Stop();}
                continue;
            }
            float d=(m.root.position-player).sqrMagnitude;
            if(arrived){m.next=t+3.7f+Mathf.Abs(Mathf.Sin(m.phase))*6;m.age=30;}
            if(d>900 && (!guest.HasValue || (m.root.position-guest.Value).sqrMagnitude>900)){m.near=false;m.reply=-1;continue;}
            m.sound.volume=(id==2?.092f:.23f)*(1-.81f*calm)*volume;
            float phase=t*1.43f+m.phase;
            float wind=(.5f+.5f*Mathf.Sin(phase*.47f))*(1-.84f*calm);
            if(dt>0){
                m.age+=dt;
                bool approach=m.welcomes && d<22 && !m.near && m.age>2;
                if(d>38)m.near=false;
                if(d<22)m.near=true;
                bool answer=m.reply>=0 && t>=m.reply;
                if(answer)m.reply=-1;
                if(d<256 && (answer || (m.reply<0 && (approach || (t>m.next && wind>.62f))))){
                    m.age=0;m.next=t+8+6*Mathf.Abs(Mathf.Sin(phase));
                    m.sound.Play();
                }
            }
            float kick=Mathf.Exp(-m.age*1.67f)*Mathf.Sin(m.age*8.6f);
            float sway=wind*6*Mathf.Sin(phase*1.32f);
            if(m.joint.Step(dt,player,guest,sway+kick*14,1.6f*sway-19*kick,
                wind*3*Mathf.Sin(phase),6*wind*Mathf.Cos(phase)) && m.age>.43f){
                m.sound.Play();m.age=0;m.next=t+8;
            }

        }
    }
}
