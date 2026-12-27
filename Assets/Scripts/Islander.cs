using UnityEngine;
using static UnityEngine.Mathf;
using static VillageMesh;

internal sealed partial class Islander : System.IDisposable {
    static readonly int[] coats={0x287065,0x466288,0x375467,0xb65456,0x813c2d,0x37476b,0x467564};
    static readonly int[] linings={0x163f40,0x522e25,0x6d482b,0xf1c79b,0x413638,0x25304e,0x214657};
    static readonly int[] bands={0xb5492b,0xcc873a,0xb85730,0x864351,0xc5914e,0x5b988f,0xc96035};
    static readonly int[] faces={0xf2c4a0,0xe8ad81,0xcd906b,0xf5c5a3,0xd69768,0xe7b590,0xebb589};
    static readonly int[] tresses={0x382e32,0x34272a,0x968775,0x43292a,0x332a25,0xb4b1aa,0x302e31};
    static readonly Color red=Dye(0xae3928),gold=Dye(0xdba855),pearl=Dye(0xffedd0),dark=Dye(0x312731),
        wood=Dye(0x904628),jade=Dye(0x68b89f),indigo=Dye(0x243340),ochre=Dye(0xa66536);
    readonly Color skin,hair,robe,accent,lining;
    readonly int id;
    readonly bool female,elder;
    internal readonly Transform root;
    readonly Transform spine,head,eyes,upper,elbow,other,palm,tool,hat;
    readonly Vector3 neck;
    internal readonly float scale;
    internal Vector3 Face=>eyes.position;
    internal Vector3 Foot=>root.position;
    internal Vector3 Forward=>root.forward;
    internal Vector3 Hand=>tool.position;
    internal Vector3 WickPosition=>tool.TransformPoint(-Y*.371f);
    internal Islander(int island,Material mat){
        id=island;
        female=id==0 || id==3 || id==5;
        elder=id==2 || id==5;
        robe=Dye(coats[id]);lining=Dye(linings[id]);accent=Dye(bands[id]);
        hair=Dye(tresses[id]);skin=Dye(faces[id]);
        scale=id==2?.969f:id==4?1.031f:id==5?.909f:female?.942f:.991f;
        var body=new VillageMesh();
        Lower(body);
        root=body.Place(null,Vector3.zero,"岛民 · "+IslandFolk.Names[id],mat,BindLegs);
        Transform Piece(Transform parent,Vector3 point,string label,System.Action<VillageMesh> draw){
            var part=new VillageMesh();
            draw(part);
            return part.Place(parent,point,label,mat);
        }
        spine=Piece(root,Y*1.19f,"衣襟与佩饰",Jacket);
        head=Piece(spine,Y*1.829f,"面容与发髻",m=>{Portrait(m);Coiffure(m);});
        if(id==2)hat=Piece(head,Y*1.829f,"斗笠",StrawHat);
        eyes=Piece(head,H,"眼睑",Gaze);
        BindSmile(mat);
        upper=Piece(spine,Arm(1),"右袖",m=>Sleeve(m,1));
        elbow=Piece(upper,Bend(1),"腕与指节",m=>Cuff(m,1));
        other=Piece(spine,Arm(-1),"左袖",m=>Sleeve(m,-1));
        palm=Piece(other,Bend(-1),"招手",m=>Cuff(m,-1));
        tool=Piece(elbow,Grip(1),"手艺 · "+IslandFolk.Roles[id],Craft);
        neck=head.localPosition;
        root.localScale=Vector3.one*scale;
    }

    Vector3 Arm(int sign)=>V(sign*Shoulder,1.621f);
    Vector3 Bend(int sign)=>V(sign*(Shoulder+.093f),1.258f,sign>0?.066f:.116f);
    Vector3 Grip(int sign)=>sign<0?V(id==4?-.256f:id==1?-.088f:id==5?-.091f:-.155f,
            id==4?1.138f:id==0?1.196f:id==3?1.276f:1.247f,id==4?.366f:.343f):
        V(Shoulder+(id==2?.137f:id==3?.052f:id==1?.086f:.104f),
                id==4?1.257f:id==2?1.276f:id==3||id==5?1.211f:id==6?1.238f:1.331f,.443f);

    void Sleeve(VillageMesh m,int sign){
        var a=Arm(sign);var b=Bend(sign);
        var baseColor=id==1?Dye(0x8199a6):id==6?Dye(0xa6ad8a):robe;
        // Build the shoulder cap, outer sleeve and elbow as a single
        // continuous panel. A shallow gusset folds under the armpit.
        var axis=(b-a).normalized;
        var right=Vector3.Cross(Z,axis).normalized;
        var front=Vector3.Cross(axis,right);
        Vector3 ArmPanel(float u,float v){
            float angle=Tau*u;
            float along=Clamp01((v-.208f)/.584f);
            float pole=(v-.208f-.584f*along)*7.534f;
            float hem=Cos(pole);
            float thick=id==4?1.107f:id==1?.919f:1;
            float squeeze=Sin(PI*along);
            float fold=.005f*Sin(angle*9+v*PI)+.004f*Cos(29*v+angle*3);
            float radius=thick*(.123f+.018f*squeeze+fold*(.21f+squeeze));
            float x=(radius-.011f*along)*Cos(angle);
            float z=(radius+.005f*along)*Sin(angle);
            var center=Vector3.Lerp(a,b,along)+X*(sign*.028f*squeeze);
            return center+axis*(Sin(pole)*.118f)+(right*x+front*z)*hem;
        }
        Color Cloth(float u,float t){
            float side=.5f-.5f*Cos(Tau*u)*sign;
            float dye=.973f+.067f*Sin(8*Tau*u+t*4)+.068f*Cos(26*t-3*Tau*u)-side*side*.14f;
            return Color.Lerp(baseColor,robe,SmoothStep(0,1,InverseLerp(.51f,.926f,t)))*dye;
        }
        m.Surface(31,31,ArmPanel,baseColor,Linen,Cloth);
        if(id==1 || id==6 || id==4){
            for(int j=0;j<3;j++){
                float cut=(id==1?.733f:.582f)+j*.029f;
                m.Line(u=>ArmPanel(u,cut),j==1?.01f:.0087f,j==1?.01f:.0087f,
                    j==1?ochre:id==6?lining:id==1?indigo:hide,Linen,36,7);
            }
        }
    }
    void Cuff(VillageMesh m,int sign){
        var a=Bend(sign);var b=Grip(sign);var dir=(b-a).normalized;
        var side=Vector3.Cross(Y,dir).normalized;
        var up=Vector3.Cross(dir,side);
        var wrist=b-dir*.123f;
        float span=id==3?.132f:id==0||id==5?.14f:id==1?.117f:.087f;
        bool wraps=id==4 || id==6;
        float width=wraps?.069f:id==2?.084f:.101f;
        var cuff=wraps?(id==4?hide:indigo):id==3?Dye(0xf2c3a8):accent;
        m.Sweep(t=>Vector3.Lerp(a,wrist,t)-Y*(.043f*Sin(PI*t)),t=>new Vector2(Lerp(.122f,width,t),Lerp(.127f,span,t)+.017f*Sin(PI*t)),
            side,robe,Silk,18,25,(u,t)=>Color.Lerp(robe,lining,t*t)*(.93f+.13f*Sin(Tau*u*9+1.29f*t)));
        if(wraps){
            for(int j=0;j<5;j++){
                float t=.278f+j*.115f;
                float x=Lerp(.122f,width,t),y=Lerp(.127f,span,t)+.017f*Sin(PI*t);
                var loop=Vector3.Lerp(a,wrist,t)-Y*(.043f*Sin(PI*t));
                m.Ring(loop,side*x+dir*(.026f*(j%2==0?1:-1)),up*y,.013f,j==3?ochre:cuff,Linen,25);
            }
        }
        m.Sweep(t=>Vector3.Lerp(wrist-dir*.076f,wrist+dir*.014f,t),t=>new Vector2(width+.006f,span+.006f),
            side,cuff,Silk,4,25);
        foreach(float d in new[]{-.072f,.014f})m.Ring(wrist+dir*d,side*(width+.007f),up*(span+.007f),.0064f,wraps?ochre:gold);
        // The cuff is lined right up to its rolled edge. Keep the first
        // sleeve fold within the opening and close the exposed wrist.
        var edge=wrist+dir*.022f;
        m.Egg(edge,V(width+.008f,span+.006f,.022f),lining,Felt,28,13,Quaternion.LookRotation(dir,up));
        m.Egg(edge+dir*.013f,V(width*.79f,span-.023f,.019f),dark,Felt,24,12,Quaternion.LookRotation(dir,up));
        if(!wraps)for(int j=0;j<11;j++){
            float angle=Tau*j/11;
            var mark=wrist+dir*.029f+side*((width-.005f)*Sin(angle))+up*((span-.005f)*Cos(angle));
            m.Egg(mark,Vector3.one*.0059f,gold,Gold,8,6);
        }
        m.Sweep(t=>Vector3.Lerp(wrist-dir*.05f,b-dir*.036f,t),
            t=>new Vector2(.055f-.012f*t,.052f-.014f*t),side,skin,Skin,8,19,
            (u,t)=>Color.Lerp(skin*.53f,skin,t));
        if(id==3 || id==0 || id==5)m.Ring(b-dir*.068f,side*.051f,up*.046f,.0071f,id==5?jade:gold,Glaze,18);
        m.Egg(b-dir*.05f,V(.047f,.044f,.051f),skin,Skin,19,11,Quaternion.LookRotation(dir,up));

        if(sign>0){
            m.Egg(b+V(.035f,0,-.018f),V(.041f,.074f,.065f),skin,Skin);
            for(int k=0;k<4;k++){
                var at=b+Y*(.039f-.026f*k);
                var start=at+X*.057f;
                var tip=at+V(-.03f+.006f*k,-.006f,.018f);
                m.Sweep(t=>Arc(start,at+V(.012f,.003f,.117f),tip,t),t=>new Vector2(.015f,.016f)*(1-.26f*t),Y,skin,Skin,14,9);
                m.Egg(tip,Vector3.one*.011f,skin,Skin,10,7);
            }
            m.Curve(b+V(.026f,.036f,-.041f),b+V(-.059f,.058f,-.039f),b+V(-.037f,.035f,.017f),
                .022f,.014f,skin,Skin);
            m.Egg(b+V(-.037f,.035f,.017f),Vector3.one*.0142f,skin,Skin,12,8);
        }else{
            m.Egg(b-dir*.029f,V(.066f,.031f,.086f),skin,Skin,21,14,Quaternion.LookRotation(dir));
            for(int k=0;k<4;k++){
                var start=b+side*(.041f-.026f*k);
                float size=.094f-.008f*Abs(k-1);
                var tip=start+dir*size-Y*.042f;
                m.Curve(start,start+dir*(size*.84f)+Y*.007f,tip,.015f,.0103f,skin,Skin);
                m.Egg(tip,Vector3.one*.0103f,skin,Skin,10,8);
            }
            m.Curve(b-side*.04f-dir*.046f,b-side*.087f,b-side*.064f+Y*.029f+dir*.036f,.023f,.013f,skin,Skin);
        }
    }

    float attention,gesture,talk,salute;
    internal void Pose(float t,float dt,Vector3 visitor,bool listening,float speech,bool show,float callAge=10){
        var v=root.InverseTransformPoint(visitor);
        float look=v.z>-.74f?1-SmoothStep(0,1,InverseLerp(3.37f,7.4f,v.magnitude)):0;
        float blend=1-Exp(-dt*6.1f);
        float hello=SmoothStep(0,1,InverseLerp(0,.375f,callAge))*(1-SmoothStep(0,1,InverseLerp(1.06f,1.63f,callAge)));
        salute=Lerp(salute,listening?0:hello,1-Exp(-11*dt));
        attention=Lerp(attention,listening?1:Max(look,salute),blend);
        gesture=Lerp(gesture,show?1:0,blend);
        talk=Lerp(talk,speech,1-Exp(-dt*17));
        float wave=t*1.84f+id*3.17f;
        float breath=Sin(wave);
        float work=tool.gameObject.activeSelf?1-attention:0;
        float beat=SmoothStep(0,1,InverseLerp(.32f,.83f,Cos(wave*.48f)));
        float yaw=Clamp(Atan2(v.x,Max(.02f,v.z))*Rad2Deg,-54,54);
        float pitch=Clamp(Atan2(2.06f-v.y,Max(.03f,new Vector2(v.x,v.z).magnitude))*Rad2Deg,-17,18);
        // Her eye follows a star, his follows the oar. Closer to the lens,
        // each speaker alternates attention between their work and the visitor.
        float near=gesture*SmoothStep(0,1,InverseLerp(.2f,.85f,Cos(wave*1.28f)));
        float down=id switch{
            0=>17+6*breath,1=>23-13*beat,2=>4+8*Sin(t*.741f),3=>19-14*beat,
            4=>17+4*Sin(wave*3)*beat,5=>15-37*beat,_=>19+4*Cos(wave)
        };
        float aside=id switch{2=>17*Cos(t*.43f),5=>21-35*beat,3=>22-17*beat,_=>16+7*Sin(.79f*t+id)};
        float stoop=(elder?5.7f:1.1f)+.78f*breath+3.15f*walk;
        float nod=salute*Sin(callAge*5)*3;
        spine.localRotation=Quaternion.Euler(stoop+work*(down-8)*.157f+nod,attention*yaw*.24f+work*aside*.29f,
            1.2f*Sin(.79f*wave)+lean*.59f+(id==3?-2.32f:0)*gesture);
        head.localPosition=neck+Y*(.0068f*breath);
        head.localRotation=Quaternion.Euler(Lerp(down,pitch,attention)-stoop+
            2.12f*talk*Sin(t*5.94f)+12*near,Lerp(aside,yaw*.74f,attention)+18*near,Sin(t*1.176f)*2.56f-gesture*3.51f);
        float phase=Repeat(t+id*.7f,3.19f+id*.179f);
        float blink=SmoothStep(0,1,InverseLerp(.012f,.102f,Abs(phase-.113f)));
        eyes.localScale=V(1,Lerp(.072f,1,blink),1);

        float idle=id switch{
            0=>13*Sin(wave*.7f),1=>23*beat,2=>-9*Cos(wave*.43f),3=>45*beat,
            4=>20*beat*(.67f+.75f*Sin(wave*3)),5=>44*beat,_=>13*Sin(wave)
        };
        float lift=gesture*(id switch{
            1=>31-4*Cos(wave),2=>13,3=>32,4=>22+12*Sin(wave*2),5=>21,6=>34,_=>24
        })+3.6f*Sin(.637f*wave)+work*idle;
        if(id==2 || id==3 || id==5)lift*=.46f;
        lift+=attention*(id switch{0=>14,1=>9,2=>-4,3=>6,4=>-7,5=>5,_=>-6});
        float offer=id switch{0=>9,1=>-4,2=>5,3=>-6,4=>14,5=>-4,_=>-2};
        upper.localRotation=Quaternion.Euler(-2.4f*breath+(id==2?1.2f:4.3f)*roll-gesture*(id==2?2:8),1.6f*Sin(wave*.7f),gesture*2.4f);
        float tilt=id switch{0=>8*Sin(t),1=>-26*beat,2=>-11,3=>-30*beat,4=>7,5=>-14*beat,_=>-13};
        elbow.localRotation=Quaternion.Euler(-lift,offer+gesture*(id==2?3:9)+2.54f*Sin(.83f*wave)+work*tilt,-3);
        // One hand stays on the tool. The other forearm has its own pivot
        // for a raised palm, a quiet nod or a small turn towards the visitor.
        float waveUp=salute*(elder?.68f:1f);
        // The free hand shields the lamp, steadies a folded page, rests
        // beside a tool belt or cradles the head of the bouquet.
        float rest=id switch{0=>-27,1=>8,2=>-46,3=>9,4=>-35,5=>4,_=>-21};
        float reach=id switch{0=>31,1=>5,2=>22,3=>7,4=>15,5=>13,_=>30};
        float fan=id switch{0=>-14,1=>6,2=>-24,3=>11,4=>-26,5=>-3,_=>-17};
        float open=1-waveUp;
        other.localRotation=Quaternion.Euler(-1.74f*breath-11*roll-gesture*5-waveUp*21,2*Sin(wave)-gesture*4,2*Cos(wave)-waveUp*12);
        palm.localRotation=Quaternion.Euler(0,0,waveUp*(15*Sin(callAge*11)-8))*
            Quaternion.Euler(-69*waveUp-open*(rest+gesture*(reach+4*Sin(wave))),0,0)*
            Quaternion.Euler(0,-48*waveUp+open*fan,open*(id==1?13:id==5?6:0));
        if(!tool.gameObject.activeSelf){
            upper.localRotation=Quaternion.Euler(14*roll,0,1.5f);
            elbow.localRotation=Quaternion.Euler(53-23*talk+2*breath,-11,-4);
            if(waveUp<.03f)palm.localRotation=Quaternion.Euler(35-8*talk,23,5);
        }
        tool.localRotation=Quaternion.Euler(lift*(id==4?.38f:.904f),id==5?wave*13:(id==1||id==6?24:7)*Sin(wave*.78f),3*Sin(.636f*wave)+(id==4?-12:id==6?-8:id==2?-4:0));
    }

    public void Dispose(){
        if(!root)return;
        foreach(var part in root.GetComponentsInChildren<MeshFilter>(true))IslandResources.Free(part.sharedMesh);
        IslandResources.Free(expression.sharedMesh);
        IslandResources.Free(lowerMesh);
        IslandResources.Free(root.gameObject);
    }
}
