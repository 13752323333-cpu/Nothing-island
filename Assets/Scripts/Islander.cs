using UnityEngine;
using static UnityEngine.Mathf;
using static VillageMesh;

internal sealed partial class Islander : System.IDisposable {
    static readonly int[] coats={0x879359,0x758599,0x4e657b,0xf69b9d,0xa34c3b,0x313f64,0x93bdb3};
    static readonly int[] linings={0x384e35,0x304362,0x303e4e,0xffdcc6,0x653f2d,0x212c4c,0x2b4357};
    static readonly int[] bands={0xb8b575,0x90a7bb,0xac8a5a,0x94b58a,0xb48356,0xd2b578,0x597d83};
    static readonly int[] faces={0xf6cfaf,0xf0ccaf,0xdb9467,0xffd8bd,0xd09370,0xf6c8ad,0xffcfa6};
    static readonly int[] tresses={0x352e24,0x342622,0x948a7e,0x4b2e2a,0x3d2c25,0xd6d2d0,0x28272a};
    static readonly Color gold=Dye(0xc69855),pearl=Dye(0xffedcd),dark=Dye(0x271e20),
        wood=Dye(0x996138),jade=Dye(0x65946c),indigo=Dye(0x202b3d),ochre=Dye(0xa87548);
    readonly Color skin,hair,robe,accent,lining;
    readonly int id;
    readonly bool female,elder;
    internal readonly Transform root;
    readonly Transform spine,head,eyes,upper,elbow,other,palm,tool,hat;
    readonly Vector3 neck;
    internal readonly Texture2D facePaint;
    internal readonly float scale;
    internal Vector3 Face=>eyes.position;
    internal Vector3 Foot=>root.position;
    internal Vector3 Forward=>root.forward;
    internal Vector3 Hand=>tool.position;
    internal Vector3 WickPosition=>tool.TransformPoint(lanternOffset);
    float HeadSize=>id switch{0=>.715f,1=>.574f,2=>.712f,3=>1.199f,4=>.638f,5=>.751f,_=>.662f};
    float Stance=>id switch{0=>.11f,1=>.144f,2=>.177f,3=>.091f,4=>.199f,5=>.124f,_=>.155f};
    bool Paired=>id==1 || id==3 || id==5;
    int ToolSide=>id==2?-1:1;
    internal Islander(int island,Material mat){
        id=island;
        female=id==0 || id==3 || id==5;
        elder=id==2 || id==5;
        robe=Dye(coats[id]);lining=Dye(linings[id]);accent=Dye(bands[id]);
        hair=Dye(tresses[id]);skin=Dye(faces[id]);
        scale=id switch{0=>.962f,2=>.947f,3=>.718f,4=>1.039f,5=>.896f,_=>1f};
        leftFoot=new Feet(-1,Stance);
        rightFoot=new Feet(1,Stance);
        var body=new VillageMesh();
        Lower(body);
        root=body.Place(null,Vector3.zero,"岛民 · "+IslandFolk.Names[id],mat,BindLegs);
        Transform Piece(Transform parent,Vector3 point,string label,System.Action<VillageMesh> draw,
                        System.Action<Transform,Mesh,Material> rig=null){
            var part=new VillageMesh();
            draw(part);
            return part.Place(parent,point,label,mat,rig);
        }
        spine=Piece(root,Y*1.19f,"衣襟与佩饰",Jacket);
        head=Piece(spine,Y*1.829f,"面容与发髻",m=>{Portrait(m);Coiffure(m);});
        facePaint=PaintPortrait();
        var portrait=new MaterialPropertyBlock();
        portrait.SetTexture("_Portrait",facePaint);
        head.GetComponent<MeshRenderer>().SetPropertyBlock(portrait);
        if(id==2)hat=Piece(head,Y*1.829f,"斗笠",StrawHat);
        eyes=Piece(head,H,"眼睑",m=>Gaze(m,false),BindBlink);
        BindSmile(mat);
        upper=Piece(spine,Arm(1),"右袖",m=>Sleeve(m,1));
        elbow=Piece(upper,Bend(1),"腕与指节",m=>Cuff(m,1),id==4?BindElbow:null);
        other=Piece(spine,Arm(-1),"左袖",m=>Sleeve(m,-1));
        palm=Piece(other,Bend(-1),"招手",m=>Cuff(m,-1),id==4?BindElbow:null);
        tool=Piece(ToolSide==1?elbow:palm,ToolOrigin,"手艺 · "+IslandFolk.Roles[id],Craft);
        head.localScale=Vector3.one*HeadSize;
        neck=head.localPosition;
        root.localScale=Vector3.one*scale;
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
        float pitch=Clamp(Atan2(1.829f+.234f*HeadSize-v.y,Max(.03f,new Vector2(v.x,v.z).magnitude))*Rad2Deg,-17,18);
        // Her eye follows a star, his follows the oar. Closer to the lens,
        // each speaker alternates attention between their work and the visitor.
        float near=gesture*SmoothStep(0,1,InverseLerp(.2f,.85f,Cos(wave*1.28f)));
        float down=id switch{
            0=>13+5*breath,1=>22-12*beat,2=>3+6*Sin(t*.741f),3=>16-14*beat,
            4=>17+4*Sin(wave*3)*beat,5=>15-37*beat,_=>19+4*Cos(wave)
        };
        float aside=id switch{2=>-13+12*Cos(t*.43f),5=>7-21*beat,1 or 3=>8-13*beat,_=>16+7*Sin(.79f*t+id)};
        float stoop=(elder?5.2f:1.1f)+.78f*breath+3.15f*walk;
        float nod=salute*Sin(callAge*5)*(Paired?6:3);
        spine.localRotation=Quaternion.Euler(stoop+work*(down-8)*.157f+nod,attention*yaw*.24f+work*aside*.29f,
            1.2f*Sin(.79f*wave)+lean*.59f+(id==3?-2.32f:0)*gesture);
        head.localPosition=neck+Y*(.0068f*breath);
        head.localRotation=Quaternion.Euler(Lerp(down,pitch,attention)-stoop+
            2.12f*talk*Sin(t*5.94f)+12*near,Lerp(aside,yaw*.74f,attention)+(Paired?0:ToolSide*17)*near,Sin(t*1.176f)*2.56f-gesture*3.51f);
        float phase=Repeat(t+id*.7f,3.19f+id*.179f);
        float blink=SmoothStep(0,1,InverseLerp(.012f,.102f,Abs(phase-.113f)));
        float close=100*(1-blink);
        if(Abs(lids.GetBlendShapeWeight(0)-close)>.01f)lids.SetBlendShapeWeight(0,close);

        if(!tool.gameObject.activeSelf){
            // Away from the workbench the prop is put away. Redirect both
            // forearms from their actual bind angles to an easy walking pose.
            void Loose(int s,Transform sleeveJoint,Transform forearmJoint){
                float greet=s<0?salute:0;
                var hang=V(.119f*s,-.893f+.48f*talk,.281f+.31f*talk);
                sleeveJoint.localRotation=Quaternion.Euler(12*s*roll-22*greet,0,s*(2+10*greet));
                forearmJoint.localRotation=Quaternion.Euler(-108*greet+2*breath,0,11*greet*Sin(callAge*11))*
                    Quaternion.FromToRotation(Grip(s)-Bend(s),hang);
            }
            Loose(1,upper,elbow);
            Loose(-1,other,palm);
            return;
        }
        // Both wrists rotate about the same two transverse axes. A scroll,
        // basket or star globe stays seated in both hands even during a bow.
        float beatLift=work*beat;
        if(Paired){
            float extend=gesture*(id==3?13:10)+2.3f*breath;
            float present=salute*6+beatLift*(id==1?9:6)+gesture*4;
            upper.localRotation=other.localRotation=Quaternion.Euler(-extend,0,0);
            elbow.localRotation=palm.localRotation=Quaternion.Euler(extend-present,0,0);
            tool.localRotation=Quaternion.identity;
            return;
        }

        var sleeve=ToolSide>0?upper:other;
        var wrist=ToolSide>0?elbow:palm;
        var freeArm=ToolSide>0?other:upper;
        var freeWrist=ToolSide>0?palm:elbow;
        float amplitude=id switch{0=>16,2=>7,4=>26,_=>21};
        float strike=id==4?beatLift*(7+6*Sin(3*wave)):0;
        float lift=gesture*amplitude+strike+beatLift*5;
        float swing=ToolSide*roll*(id==2?2:6);
        sleeve.localRotation=Quaternion.Euler(swing-1.6f*breath-lift*.54f,0,ToolSide*lift*.11f);
        wrist.localRotation=Quaternion.Euler(-lift-1.8f*Sin(wave*.81f),ToolSide*(1.5f*Sin(wave)-lift*.38f),0);
        float helloLift=salute*(elder?.78f:1);
        freeArm.localRotation=Quaternion.Euler(-ToolSide*roll*12-2*breath-26*helloLift,
            0,-ToolSide*(10*helloLift+1.5f*Sin(wave)));
        freeWrist.localRotation=Quaternion.Euler(-111*helloLift-gesture*8-2*breath,
            ToolSide*8*helloLift,ToolSide*helloLift*(17*Sin(callAge*11)-6));
        if(id==0 || id==2){
            // The lantern is suspended and the paddle is planted upright.
            var hang=Quaternion.Inverse(wrist.rotation)*root.rotation;
            tool.localRotation=hang*Quaternion.Euler(id==2?1.8f*roll:2.4f*Sin(wave)+4*roll,
                3*Sin(wave*.7f),id==2?-1.4f:1.3f*breath);
        }else tool.localRotation=Quaternion.Euler(-strike*.45f,3*Sin(wave),0);
    }

    public void Dispose(){
        if(!root)return;
        foreach(var part in root.GetComponentsInChildren<MeshFilter>(true))IslandResources.Free(part.sharedMesh);
        foreach(var part in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))IslandResources.Free(part.sharedMesh);
        IslandResources.Free(facePaint);
        IslandResources.Free(root.gameObject);
    }
}
