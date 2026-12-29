using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// The mouth faces local +Z. Separate jaw, wings, tail and feet share one
// material so the same advancing light travels over every moving joint.
internal sealed partial class InkSculpture : System.IDisposable {
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    static readonly Color ink=C(0x111328),shale=C(0x29304a),slate=C(0x505776),stone=C(0x7a8496),
        ivory=C(0xffe7bb),ash=C(0xaa8d72),coal=C(0x120d19),mouth=C(0x481929),
        gilt=C(0xe7b56b),copper=C(0x976039),amber=C(0xffab42),pale=C(0xfff1c4),
        kelp=C(0x14435a),fin=C(0x3d8496),teal=C(0x53c4c2),plume=C(0x534367),haze=C(0x886f9f);
    readonly InkForm form;
    readonly Transform root,body,face,jaw,tail,plate;
    readonly Transform[] limbs=new Transform[4],joint=new Transform[4],foot=new Transform[4];
    readonly Mesh[] pool=new Mesh[24];
    int count;
    readonly Material coat;
    internal int Vertices {get;private set;}
    internal bool Visible=>root && root.gameObject.activeSelf;
    internal InkSculpture(InkForm species){
        form=species;
        root=new GameObject(new InkThreat(InkWeight.Great,form).Name).transform;
        root.gameObject.SetActive(false);
        coat=new Material(Resources.Load<Shader>("BlackTide")){name="浓墨 · 玄甲"};
        if(form==InkForm.Crag){
            body=Build(root,"狻猊 · 腰身",CragBody);
            face=Build(root,"狻猊 · 兽面",CragHead);
            jaw=Build(face,"狻猊 · 下颌",CragJaw);
            plate=Build(body,"狻猊 · 叠甲",CragCoat);
            tail=Build(body,"狻猊 · 云尾",CragTail);
            for(int i=0;i<4;i++){
                limbs[i]=Build(root,"狻猊 · 肩",i<2?Shoulder:Haunch,i%2==0);
                joint[i]=Build(limbs[i],"狻猊 · 胫",i<2?Shin:Hock,i%2==0);
                foot[i]=Build(joint[i],"狻猊 · 爪",Paw,i%2==0);
            }
        }else if(form==InkForm.Gale){
            body=Build(root,"鸮 · 胸羽",GaleBody);
            face=Build(root,"鸮 · 面盘",GaleHead);
            jaw=Build(face,"鸮 · 喙",GaleJaw);
            tail=Build(body,"鸮 · 尾翎",GaleTail);
            plate=Build(body,"鸮 · 披肩",GaleCoat);
            for(int i=0;i<2;i++){
                limbs[i]=Build(body,"鸮 · 覆羽",GaleWing,i==0);
                joint[i]=Build(limbs[i],"鸮 · 初级飞羽",GaleHand);
                foot[i]=Build(body,"鸮 · 趾爪",Talon,i==0);
            }
        }else{
            body=Build(root,"鲛 · 脊背",ReefBody);
            face=Build(root,"鲛 · 吻",ReefHead);
            jaw=Build(face,"鲛 · 齿",ReefJaw);
            tail=Build(body,"鲛 · 尾柄",ReefStem);
            plate=Build(body,"鲛 · 逆鳞",ReefCoat);
            joint[0]=Build(tail,"鲛 · 尾鳍",ReefTail);
            for(int i=0;i<2;i++)limbs[i]=Build(body,"鲛 · 胸鳍",ReefFin,i==0);
        }
    }
    Transform Build(Transform parent,string title,System.Action<ForestMesh> draw,bool mirror=false){
        var m=new ForestMesh(41+count);
        draw(m);
        var mesh=pool[count++]=m.Bake(title);
        Vertices+=mesh.vertexCount;
        var tr=new GameObject(title).transform;
        tr.SetParent(parent,false);
        if(mirror)tr.localScale=new Vector3(-1,1,1);
        tr.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=tr.gameObject.AddComponent<MeshRenderer>();
        r.sharedMaterial=coat;
        r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.TwoSided;
        return tr;
    }
    public void Dispose(){
        if(root)IslandResources.Free(root.gameObject);
        for(int i=0;i<count;i++)if(pool[i])IslandResources.Free(pool[i]);
        if(coat)IslandResources.Free(coat);
    }
    internal void Hide(){if(Visible)root.gameObject.SetActive(false);}
    // Recessed, upward tapering socket. An angled polished cornea and slit
    // sit inside the lids, with a smaller translucent ember visible in profile.
    static void Eye(ForestMesh m,Vector3 center,float r,float sweep=0){
        float side=Sign(center.x);
        var outward=new Vector3(side,.37f,-sweep).normalized;
        var front=new Vector3(side*sweep,0,1).normalized;
        var high=Vector3.Cross(front,outward)*side;
        Vector3 P(float x,float y,float z)=>center+r*(outward*x+high*y+front*z);
        void Lens(float span,float wide,float thick,float z,Color c,int type){
            m.Carve(high,c,c,type,16,.09f,
                new Rib(P(-span,-.11f,z-.29f),.03f*r,.01f*r),
                new Rib(P(-.55f*span,-.045f,z-.06f),r*wide*.78f,r*thick*.8f),
                new Rib(P(-.16f*span,0,z),r*wide,r*thick),
                new Rib(P(.39f*span,.042f,z-.03f),r*wide*.84f,r*thick*.91f),
                new Rib(P(.77f*span,.11f,z-.18f),r*wide*.44f,r*thick*.59f),
                new Rib(P(span,.18f,z-.38f),.01f*r,.01f*r));
        }
        Lens(1.81f,1.11f,1.03f,-.13f,coal,6);
        Lens(1.52f,.754f,.73f,.346f,copper,4);
        Lens(1.36f,.592f,.47f,.635f,amber,7);
        m.Oval(P(-.096f,0,1.068f),new Vector3(.135f*r,.467f*r,.112f*r),coal,6,12,10);
        m.Oval(P(-.31f,.22f,1.09f),Vector3.one*(r*.106f),pale,3,8);
        m.Tusk(P(-1.51f,.12f,.824f),P(-.14f,1.27f,1.42f),P(1.95f,.43f,.21f),r*.226f,ink,gilt,4);
        m.Tusk(P(-1.37f,-.3f,.76f),P(.06f,-1.18f,.91f),P(1.58f,.03f,.33f),r*.13f,shale,ash,2);
    }
    static void Knot(ForestMesh m,Vector3 where,float size){
        m.Oval(where,new Vector3(.9f,1.17f,.65f)*size,copper,4,12,8);
        m.Scute(where+size*(Z*.3f-Y*1.48f),Y*size*3,X*size*.84f,Z*size*.33f,size*.39f,gilt,pale,4);
        m.Scute(where+size*(Z*.89f-Y*1.02f),Y*size*2.01f,X*size*.56f,Z*size*.21f,size*.28f,amber,pale,3);
    }
    static void Pin(Transform tr,Vector3 pos,float pitch=0,float yaw=0,float roll=0){
        tr.SetLocalPositionAndRotation(pos,Quaternion.Euler(pitch,yaw,roll));
    }
    internal void Pose(InkDuel duel){
        float live=duel.Morph;
        if(live<.005f){Hide();return;}
        if(!Visible)root.gameObject.SetActive(true);
        var foe=duel.Foes[0];
        float t=duel.Age,f=duel.Charge,release=duel.Exhaust/.63f;
        float lift=SmoothStep(0,1,Clamp01(live*1.1f));
        float open=duel.Broken>0?Min(1,Min(duel.Broken*3,(InkDuel.Exposed-duel.Broken)*6)):0;
        float hit=Clamp01(foe.Flash/.28f);
        var move=duel.Forecast.Move;
        float wind=move==InkBlow.Sweep?Sin(PI*f)*22-19*release:0;
        float shout=Sin(PI*Clamp01(.69f*f+.31f*release));
        float pull=f*f;
        root.SetPositionAndRotation(Vector3.Lerp(duel.Origin,duel.BodyBase,lift),Quaternion.LookRotation(duel.BeastAxis));
        root.localScale=new Vector3(.21f+.79f*lift,.075f+.925f*lift,.21f+.79f*lift);
        coat.SetColor("_Resin",C(duel.Threat.Hue));
        coat.SetFloat("_Heat",duel.Raging?1:0);
        coat.SetFloat("_Charge",f);
        coat.SetFloat("_Broken",open);
        coat.SetFloat("_Bruise",hit);
        coat.SetFloat("_Flow",t);
        if(plate.gameObject.activeSelf!=(open<.83f))plate.gameObject.SetActive(open<.83f);
        var at=Quaternion.Inverse(root.rotation)*(foe.Position-duel.BodyBase);
        at=Vector3.Lerp(Y*duel.CoreHeight+Z*duel.Throat,at,lift);
        float idle=Sin(t*2.4f);
        float clench=Sin(t*6)*.04f*hit;
        var dip=10*release-12*pull+17*open-11*hit;
        Pin(face,at-Z*.21f,dip+idle*1.7f,wind+2*Sin(t*1.7f),clench*55-5*hit);
        float breath=Clamp01(.08f+.044f*idle+.58f*shout+.72f*release+.17f*open);
        if(form==InkForm.Crag){
            Pin(body,Y*(1.62f+.04f*idle-.39f*open-.1f*release),4*release-6*pull,wind*.42f);
            Pin(plate,Y*(.19f*open));
            Pin(jaw,new Vector3(0,-.24f,.34f),32*breath);
            Pin(tail,new Vector3(0,.23f,-1.41f),8*idle,21*Sin(t*2.03f));
            for(int i=0;i<4;i++){
                float s=i%2==0?-1:1;
                bool front=i<2;
                float run=move==InkBlow.Rush?SmoothStep(0,1,InverseLerp(.64f,.96f,f)):0;
                float raise=front && move==InkBlow.Sweep && s>0?Sin(f*PI):0;
                float step=Sin(run*PI*2+(front?0:PI)+s*.46f)*Sin(run*PI);
                float stride=.32f*step+.09f*pull;
                float leg=front?1.35f:1.28f;
                var hip=new Vector3(.73f*s,leg-.21f*open-.1f*release,front?.73f:-1.01f);
                var heel=new Vector3(.84f*s,0,hip.z+(front?.38f:-.21f)+stride);
                var ground=root.TransformPoint(heel);
                float floor=IslandContact.Surface(ground,1.1f);
                float h=floor>ground.y-.76f?Clamp(floor-ground.y,-.52f,.58f):0;
                heel.y=.22f+h+.84f*raise+.29f*Max(0,step);
                var knee=Vector3.Lerp(hip,heel,.49f)+Z*(front?-.19f:.28f);
                knee.z+=.28f*raise;
                var a=limbs[i];var b=joint[i];
                Pin(a,hip);
                a.localRotation=Quaternion.FromToRotation(-Y,(knee-hip).normalized);
                a.localScale=new Vector3(s,Max(.55f,(knee-hip).magnitude/.62f),1);
                var mid=a.InverseTransformPoint(root.TransformPoint(knee));
                var end=a.InverseTransformPoint(root.TransformPoint(heel));
                Pin(b,mid);b.localRotation=Quaternion.FromToRotation(-Y,(end-mid).normalized);
                b.localScale=new Vector3(1,Max(.47f,(end-mid).magnitude/.62f),1);
                foot[i].position=root.TransformPoint(heel);
                foot[i].rotation=root.rotation*Quaternion.Euler(-24*raise,s*8,0);
            }
        }else if(form==InkForm.Gale){
            Pin(body,at-Z*1.21f-Y*.79f,9+6*idle+dip*.43f,wind*.32f,4*Sin(3*t));
            Pin(plate,Y*(.18f*open));
            Pin(jaw,new Vector3(0,-.27f,.52f),28*breath);
            Pin(tail,new Vector3(0,-.42f,-1.02f),-16+idle*8,9*Sin(t*2.4f));
            for(int i=0;i<2;i++){
                float s=i==0?-1:1;
                float wave=Sin(t*4.43f+.3f);
                float bank=21+wave*19+(move==InkBlow.Rush?-36:28)*f-27*open-21*release;
                Pin(limbs[i],new Vector3(.74f*s,.25f,.22f),9+wave*9,-8*s+wind+(move==InkBlow.Rush?54*s*pull:0),s*bank);
                Pin(joint[i],new Vector3(1.52f,.36f,-.24f),4,19*pull+6*idle,-22+17*Sin(t*4.43f-.52f)-21*release);
                Pin(foot[i],new Vector3(.46f*s,-.69f,.13f),28-44*release+11*idle);
            }
        }else{
            Pin(body,at-Z*1.31f+Y*.06f,dip*.45f,8*Sin(t*2.1f)+.5f*wind,7*Cos(t*1.7f));
            Pin(plate,Y*(.19f*open));
            Pin(jaw,new Vector3(0,-.25f,.04f),28*breath);
            Pin(tail,new Vector3(0,0,-1.3f),-5*idle,25*Sin(t*2.43f-.6f));
            Pin(joint[0],new Vector3(0,0,-1.51f),3*idle,31*Sin(t*2.43f-1.2f));
            for(int i=0;i<2;i++){
                float s=i==0?-1:1;
                Pin(limbs[i],new Vector3(.82f*s,-.27f,.23f),9,12*s,s*(-8+12*Sin(t*2.7f)+18*f));
            }
        }
    }
}
