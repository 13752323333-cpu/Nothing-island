using UnityEngine;
using static ForestMesh;

// The old door waits for the player's reply, independent of light seeds.
internal sealed class IslandStories {
    readonly Meadow world;
    readonly Material mat;
    public readonly TrailShelters shelters;
    internal Vector3 TeaTable {get;private set;}
    readonly Transform bell,clapper,doorLatch;
    readonly Light lamplight;
    readonly AudioSource knock,chime;
    internal AudioClip DoorKnock=>knock.clip;
    internal AudioClip BronzeVoice=>chime.clip;
    readonly MaterialPropertyBlock doorLight=new MaterialPropertyBlock();
    MeshRenderer doorPanel;
    Transform lilies;
    internal Vector3 LilyRoot=>spots[0]+P(-.86f,-.06f,-.34f);
    float warmth;
    readonly Transform[] steam=new Transform[4];
    public readonly Vector3[] spots=new Vector3[6];
    float untilKnock=.83f,untilBell=1.85f,swing=5,knockAge=1;
    int hits;
    int last=-1;
    static Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
    Vector3 Ground(int island,float x,float z){
        var pos=world.chart.islands[island].P+P(x,0,z);
        float surface=IslandContact.Surface(pos,4.2f);
        pos.y=surface>-70?surface:world.chart.islands[island].Floor(pos);
        return pos;
    }
    public IslandStories(Meadow m){
        world=m;mat=m.trees.wood;
        spots[0]=Ground(0,-1.44f,-1.18f);
        spots[1]=Ground(1,-2.02f,-21.5f);
        spots[2]=Ground(2,-2.96f,-18.68f);
        spots[3]=Ground(3,.47f,-10.42f);
        spots[4]=Ground(4,0,-9.78f);
        spots[5]=m.pools.all.Find(l=>l.isle==5&&l.mirror).At(0,0);
        doorLatch=OldDoor(spots[0]);
        knock=Sound(doorLatch,false);
        var birch=IslandWoods.Tree(1,1,false);
        birch.Place("A closing eye",mat,spots[1]);
        var banyan=IslandWoods.Tree(2,0,false);
        banyan.Place("The old banyan",mat,spots[2]);
        bell=Bell(spots[2],out clapper);
        chime=Sound(bell,true);
        Cherry(spots[3]);
        lamplight=Hollow(spots[4]);
        Understory();
        world.trees.BakeContact(world.chart,spots);
        shelters=new TrailShelters(m);
    }
    Transform OldDoor(Vector3 at){
        var mesh=new ForestMesh(48);var timber=C(0x725642);var iron=C(0x443f38);
        for(int i=0;i<9;i++){
            var off=P((i-4)*.157f,1.18f,0);
            mesh.Box(off,P(.151f,mesh.Range(2.29f,2.38f),.095f),timber*mesh.Range(.78f,1.14f));
        }
        for(int side=-1;side<=1;side+=2){
            mesh.Box(P(.791f*side,1.07f,0),P(.163f,2.98f,.234f),C(0x514437));
            mesh.Box(P(-.36f,1.14f+.79f*side,-.08f),P(.82f,.084f,.06f),iron,2,false);
            mesh.Box(P(0,1.12f+.8f*side,.095f),P(1.43f,.125f,.105f),timber);
        }
        mesh.Box(P(0,2.498f,0),P(1.96f,.167f,.35f),C(0x544735));
        for(int i=0;i<16;i++)mesh.Crown(P(mesh.Range(-.95f,.95f),2.6f,0),P(.18f,.073f,.16f),C(0x576842),6);
        GroveCarvings.Threshold(mesh);
        var door=mesh.Place("Door in the mist",mat,at);
        doorPanel=door.GetComponent<MeshRenderer>();
        doorLight.SetFloat("_Door",1);
        doorPanel.SetPropertyBlock(doorLight);
        var latch=new ForestMesh(2);
        latch.Tube(Vector3.zero,Vector3.back*.137f,.085f,.065f,C(0xa2854b),12,2,false);
        for(int i=0;i<14;i++){
            Vector3 Circle(int k)=>P(Mathf.Sin(k*Mathf.PI/7)*.104f,Mathf.Cos(k*Mathf.PI/7)*.104f-.1f,-.127f);
            latch.Tube(Circle(i),Circle(i+1),.018f,.018f,C(0xb9995b),6,2,false);
        }
        return latch.Place("Knocker",mat,at+P(.49f,1.11f,-.05f),false);
    }
    // One non-colliding sprig at the threshold. The bells hang from the
    // arch in decreasing sizes, with six curved tips around each opening.
    Transform LilyOfTheValley(){
        var m=new ForestMesh(312);
        var stem=C(0x91b960);
        Vector3 Arch(float u)=>P(.21f*u-.74f*u*u,1.82f*u-.87f*u*u*u,-.16f*u);
        for(int k=0;k<16;k++)m.Tube(Arch(k/16f),Arch((k+1)/16f),.016f-k*.00055f,.0155f-k*.00055f,stem,6,5,false);
        for(int i=0;i<5;i++){
            Vector3 dir=Rad(i*2.4f),side=Vector3.Cross(dir,Vector3.up);
            Vector3 Leaf(float t,float s){
                float width=.123f*Mathf.Sin(Mathf.PI*t)+.002f;
                return dir*(.11f*t+.45f*t*t)+side*(width*s)+Vector3.up*
                    ((1.56f-.11f*i)*t-.89f*t*t+width*.32f*Mathf.Abs(s));
            }
            for(int j=0;j<10;j++)for(int s=-1;s<1;s++){
                float a=j*.1f,b=a+.1f;
                m.Quad(Leaf(a,s),Leaf(a,s+1),Leaf(b,s+1),Leaf(b,s),Color.Lerp(C(0x276454),C(0x9dc56a),b),5);
            }
        }
        for(int i=0;i<6;i++){
            var tip=Arch(.46f+i*.106f);
            var bud=tip+P(-.074f,-.079f,i%2==0?-.11f:.083f);
            m.StemArc(tip,bud+Vector3.up*.128f,bud,.009f,.006f,stem,5,5);
            float r=.098f-.007f*i;
            Vector3 Rim(int j,int ring){
                float a=2*Mathf.PI*j/24,flare=.5f+.5f*Mathf.Cos(a*6);
                float w=ring==0?.16f:ring==1?.72f:ring==2?.94f:ring==3?.78f:.8f+.2f*flare;
                float drop=ring==0?0:ring==1?.31f:ring==2?.82f:ring==3?1.22f:1.28f+.27f*flare;
                return bud+(Rad(a)*w-Vector3.up*drop)*r;
            }
            for(int j=0;j<24;j++)for(int b=0;b<4;b++)
                m.Quad(Rim(j,b),Rim(j+1,b),Rim(j+1,b+1),Rim(j,b+1),Color.Lerp(C(0xb1dda6),C(0xfff8de),b*.5f),9);
            m.Oval(bud-Vector3.up*(1.28f*r),Vector3.one*(.27f*r),C(0xffc153),10,7,4);
        }
        return m.Place("Bells at the threshold",mat,LilyRoot,false);
    }
    Transform Bell(Vector3 at,out Transform tongue){
        Vector3 link=at+P(1.34f,2.65f,-1.65f);
        var roots=new ForestMesh(6);
        var branch=at+P(0,4.53f,0);
        roots.Tube(branch,link+Vector3.up*1.84f,.29f,.164f,C(0x544634));
        roots.Tube(link+Vector3.up*1.84f,link,.045f,.028f,C(0x655137),7,0,false);
        for(int i=-1;i<=1;i+=2){
            var q=link+P(i*.74f,1.84f,.21f);
            roots.Tube(q-P(i*.74f,0,.21f),q,.18f,.1f,C(0x685239));
            for(int k=0;k<4;k++){
                var v=q+P(.083f*k,0,k*.056f);
                roots.Tube(v,v+P(-i*.073f,-5.36f,.25f),.033f,.063f,C(0x725f46),6,0,k==0);
            }
        }
        roots.Place("Aerial roots",mat,Vector3.zero);
        var bronze=C(0xb88b4e);var b=new ForestMesh(71);
        b.Tube(Vector3.zero,Vector3.down*.14f,.057f,.123f,bronze,14,7,false);
        b.Tube(Vector3.down*.14f,Vector3.down*.49f,.14f,.28f,C(0xb77a40),18,7,false);
        b.Tube(Vector3.down*.49f,Vector3.down*.55f,.32f,.33f,C(0xffcb70),18,7,false);
        var hanger=b.Place("The windless bell",mat,link,false);
        var bead=new ForestMesh(71);
        bead.Tube(Vector3.zero,Vector3.down*.32f,.026f,.04f,bronze,8,2,false);
        bead.Tube(Vector3.down*.26f,Vector3.down*.37f,.077f,.074f,bronze,10,2,false);
        bead.Quad(P(-.04f,-.36f,0),P(.04f,-.36f,0),P(.07f,-.97f,.11f),P(-.03f,-.96f,.07f),C(0xe78543),9);
        tongue=bead.Place("Clapper",mat,link-Vector3.up*.33f,false);
        tongue.SetParent(hanger,true);return hanger;
    }
    void Cherry(Vector3 at){
        GroveCarvings.WeepingBoughs(at,mat);
        IslandWoods.Tree(3,2,false).Place("The winter cherry",mat,at);
        var flower=IslandWoods.Tree(3,2,false,true).Place("Spring in the water",mat,at,false);
        flower.gameObject.layer=IslandMirror.BlossomLayer;
        flower.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        var path=new ForestMesh(12);
        for(int i=0;i<7;i++){
            float z=-23.97f+i*.44f;
            var q=Ground(3,-.39f+.14f*Mathf.Sin(i*.61f),z);
            q.y=world.chart.islands[3].y-1.33f+i*.15f;
            path.Box(q+Vector3.down*.145f,P(2.22f-.043f*i,.29f,.445f),C(0x8e8780)*path.Range(.87f,1.09f),6);
        }
        path.Place("Seven wet steps",mat,Vector3.zero);
    }
    Light Hollow(Vector3 at){
        var tree=new ForestMesh(45);var red=C(0x82452b);
        // A shell of curved staves leaves a real opening and a walkable cavity.
        for(int k=0;k<30;k++){
            float a=k*Mathf.PI/15;
            var d=Rad(a);
            bool gap=d.z<-.74f;
            var start=d*3.43f+Vector3.up*(gap?3.75f-.35f*Mathf.Abs(d.x):-1.5f);
            tree.Tube(start,d*2.82f+Vector3.up*7.3f,.56f,.47f,red*tree.Range(.77f,1.14f),8);
            if(!gap&&k%2==0)tree.Tube(d*3+Vector3.up*2.5f,d*5.21f-Vector3.up*.74f,.51f,.29f,red,7);
        }
        tree.Tube(Vector3.up*6.9f,Vector3.up*40,3.2f,.58f,red,27);
        for(int i=0;i<22;i++){
            Vector3 top=Rad(2.399f*i)*tree.Range(1,4.8f)+Vector3.up*(24+i*.71f);
            tree.Crown(top,P(4.8f,2.49f,4.67f),C(0x385844),13);
        }
        GroveCarvings.Hearth(tree);
        tree.Place("Two cups beneath a redwood",mat,at);
        var q=Ground(4,0,-9.63f);
        var shelf=new ForestMesh(186);
        shelf.Tube(P(0,-.35f,0),P(0,.68f,0),.72f,.59f,C(0x673f30),19);
        shelf.Tube(P(0,.68f,0),P(0,.78f,0),.91f,.92f,C(0xb17a50),24);
        TeaTable=q+P(0,.78f,-.354f);
        var bulb=P(0,1.28f,.23f);
        var metal=C(0x89633e);
        shelf.Tube(P(0,.78f,.23f),bulb-Vector3.up*.2f,.187f,.12f,metal,14,2,false);
        shelf.Tube(bulb-Vector3.up*.2f,bulb+Vector3.up*.22f,.171f,.15f,C(0xffcd76),16,3,true);
        shelf.Tube(bulb+Vector3.up*.22f,bulb+Vector3.up*.36f,.279f,.078f,metal,14,2,false);
        for(int i=0;i<4;i++){
            var stem=bulb+Rad(i*1.571f)*.18f;
            shelf.Tube(stem-Vector3.up*.22f,stem+Vector3.up*.22f,.017f,.017f,metal,6,2,false);
        }
        shelf.Place("Tea for two",mat,q);
        var lamp=new GameObject("A light left burning").AddComponent<Light>();
        lamp.transform.position=q+bulb;lamp.type=LightType.Point;lamp.range=5.7f;lamp.color=C(0xffac5e);
        lamp.shadows=LightShadows.None;lamp.enabled=false;
        Shader.SetGlobalVector("_TeaLamp",q+bulb);
        for(int i=0;i<4;i++){
            steam[i]=world.Panel(false);steam[i].position=q+P(i%2==0?.346f:-.346f,1.04f,-.354f);
            steam[i].gameObject.SetActive(false);
        }
        return lamp;
    }
    void Understory(){
        // Fallen birch leaves and fern rosettes are batched per island.
        for(int id=1;id<=4;id++){
            var m=new ForestMesh(950+id);
            var origin=world.chart.islands[id];
            for(int k=0;k<(id==1?1250:id==2?270:id==4?195:0);k++){
                float d=m.Range(1,origin.s*.83f);
                var q=Ground(id,d*Mathf.Sin(2.4f*k),d*Mathf.Cos(2.4f*k));
                if(world.pools.At(q)!=null||Mathf.Abs(q.y-origin.y)>3.7f)continue;
                var dir=Rad(k*.94f);var w=Vector3.Cross(Vector3.up,dir);
                if(id!=4){
                    var leaf=q+Vector3.up*.032f;
                    m.Quad(leaf-dir*.14f,leaf+w*.062f,leaf+dir*.13f,leaf-w*.064f,
                        Color.Lerp(C(0x916138),C(0xeabe68),m.Range(0,1)),1);
                }else for(int f=0;f<8;f++){
                    dir=Rad(f*.7854f+k);w=Vector3.Cross(Vector3.up,dir);
                    var mid=q+dir*.42f+Vector3.up*.69f;
                    m.Quad(q,mid+w*.134f,q+dir*.96f+Vector3.up*.51f,mid-w*.134f,C(0x4b743a),1);
                }
            }
            if(id!=3)m.Place("Understory "+id,mat,Vector3.zero,false);
        }
    }
    static AudioSource Sound(Transform anchor,bool bronze){
        var source=anchor.gameObject.AddComponent<AudioSource>();
        source.playOnAwake=false;source.spatialBlend=1;source.rolloffMode=AudioRolloffMode.Linear;
        source.minDistance=3.8f;source.maxDistance=bronze?27:34;source.dopplerLevel=0;
        const int rate=24000;
        var samples=new float[bronze?rate*3:rate/3];
        var rng=new System.Random(53);
        for(int i=0;i<samples.Length;i++){
            float t=i/(float)rate,u=2*Mathf.PI*t;
            float hit=(float)(rng.NextDouble()-.5)*Mathf.Exp(-160*t);
            samples[i]=bronze?.39f*Mathf.Exp(-1.74f*t)*(Mathf.Sin(927*u)+.53f*Mathf.Sin(1412*u)+.16f*Mathf.Sin(2563*u))+.16f*hit:
                .53f*Mathf.Exp(-24*t)*(Mathf.Sin(136*u)+.46f*Mathf.Sin(313*u))+.32f*hit;
        }
        var clip=AudioClip.Create(bronze?"Bronze":"Knock",samples.Length,1,rate,false);
        clip.SetData(samples,0);source.clip=clip;source.volume=bronze?.31f:.55f;return source;
    }
    public void Step(int isle,Vector3 p,float t,float dt,bool delivered=false){
        if(isle>=0 && dt>0 && Input.GetKeyDown(KeyCode.E))shelters.Call(isle,p,t);
        shelters.Step(isle,p,t,dt);
        if(isle!=last){untilKnock=.82f;untilBell=1.74f;hits=0;last=isle;}
        if(isle==0){
            knock.volume=.55f*(1-.79f*Shader.GetGlobalFloat("_GroveCalm"));
            float d=Vector3.Distance(p,spots[0]);
            if(delivered && warmth<1){
                if(!lilies)lilies=LilyOfTheValley();
                warmth=Mathf.MoveTowards(warmth,1,dt*.52f);
                lilies.localScale=Vector3.one*Mathf.SmoothStep(.01f,1,warmth);
                doorLight.SetFloat("_Door",1+Mathf.SmoothStep(0,1,warmth)*1.48f);
                doorPanel.SetPropertyBlock(doorLight);
            }
            if(lilies)lilies.localRotation=Quaternion.Euler(0,0,2.6f*Mathf.Sin(t*1.7f));
            if(!delivered && d<20 && (untilKnock-=dt)<=0){
                knock.Play();knockAge=0;hits++;
                untilKnock=hits%2==0?11.28f:.34f;
            }
            knockAge+=dt;
            doorLatch.localRotation=Quaternion.Euler(31*Mathf.Exp(-12*knockAge)*Mathf.Sin(31*knockAge),0,0);
        }
        if(isle==2){
            if((p-spots[2]).sqrMagnitude<324 && (untilBell-=dt)<=0){
                chime.Play();swing=0;untilBell=11.75f;
            }
            swing+=dt;
            bell.localRotation=Quaternion.Euler(0,0,14*Mathf.Sin(swing*5.7f)*Mathf.Exp(-1.16f*swing));
            clapper.localRotation=Quaternion.Euler(0,0,23*Mathf.Sin(swing*9.1f)*Mathf.Exp(-1.47f*swing));
        }
        bool warm=isle==4&&(p-spots[4]).sqrMagnitude<196;
        lamplight.enabled=warm;
        if(warm)lamplight.intensity=1.44f+.06f*Mathf.Sin(t*5)+.039f*Mathf.Cos(t*8);
        for(int i=0;i<steam.Length;i++){
            var w=steam[i];
            if(w.gameObject.activeSelf!=warm)w.gameObject.SetActive(warm);
            if(!warm)continue;
            float u=Mathf.Repeat(t*.68f+i*.25f,1);
            w.position=lamplight.transform.position+P((i%2==0?.346f:-.346f)+.043f*Mathf.Sin(6*u+t),-.24f+.53f*u,-.584f);
            w.localScale=Vector3.one*(.086f*Mathf.Sin(u*Mathf.PI));
        }
    }
}
