using UnityEngine;
using static UnityEngine.Mathf;
using static VillageMesh;

internal sealed partial class Islander : System.IDisposable {
    static readonly int[] coats={0x849057,0x7d8b99,0x50637a,0xf79e9c,0x9e4a38,0x334461,0x96bfb9};
    static readonly int[] linings={0x384e35,0x304362,0x303e4e,0xffdcc6,0x653f2d,0x212c4c,0x2b4357};
    static readonly int[] bands={0xb8b575,0x90a7bb,0xac8a5a,0x94b58a,0xb48356,0xd2b578,0x597d83};
    static readonly int[] faces={0xf6cfaf,0xf0ccaf,0xcc9169,0xffd8bd,0xd09370,0xf6c8ad,0xffcfa6};
    static readonly int[] tresses={0x292623,0x332622,0x948a7e,0x4b2e2a,0x3d2c25,0xd6d2d0,0x28272a};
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
    readonly Vector3 irisAnchor;
    internal Vector3 Eyes=>eyes.TransformPoint(irisAnchor);
    internal Vector3 Foot=>root.position;
    internal Vector3 Forward=>root.forward;
    internal Vector3 Hand=>tool.position;
    internal Vector3 WickPosition=>tool.TransformPoint(lanternOffset);
    float HeadSize=>id switch{0=>.72f,1=>.611f,2=>.741f,3=>1.173f,4=>.715f,5=>.782f,_=>.687f};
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
        irisAnchor=Vector3.forward*(Front(EyeSpacing,0)+.0128f);
        BindSmile(mat);
        upper=Piece(spine,Arm(1),"右袖",m=>Sleeve(m,1));
        elbow=Piece(upper,Bend(1),"腕与指节",m=>Cuff(m,1),(t,m,p)=>BindHand(1,t,m,p));
        other=Piece(spine,Arm(-1),"左袖",m=>Sleeve(m,-1));
        palm=Piece(other,Bend(-1),"招手",m=>Cuff(m,-1),(t,m,p)=>BindHand(-1,t,m,p));
        tool=Piece(Wrist(ToolSide),ToolOrigin,"手艺 · "+IslandFolk.Roles[id],Craft);
        head.localScale=Vector3.one*HeadSize;
        neck=head.localPosition;
        root.localScale=Vector3.one*scale;
    }

    float attention,gesture,talk,salute,offer,unfold;
    Vector3 lastGrip,gripSpeed,sway,swaySpeed;
    bool trackingGrip;

    // The hands anticipate a task, hold it, then settle. Each clock has a
    // quiet interval so the seven residents never all move on the same beat.
    static float Phrase(float t,float start,float high,float release,float end)=>
        SmoothStep(0,1,InverseLerp(start,high,t))*(1-SmoothStep(0,1,InverseLerp(release,end,t)));

    void ResetMotion(){
        attention=gesture=talk=salute=offer=unfold=0;
        trackingGrip=false;
    }

    internal void Pose(float t,float dt,Vector3 visitor,bool listening,float speech,bool show,float callAge=10){
        if(dt<=0)return;
        var v=root.InverseTransformPoint(visitor);
        float look=v.z>-.74f?1-SmoothStep(0,1,InverseLerp(3.37f,7.4f,v.magnitude)):0;
        float blend=1-Exp(-dt*6.1f);
        float hello=Phrase(callAge,0,.36f,1.15f,1.83f);
        salute=Lerp(salute,listening?0:hello,1-Exp(-11*dt));
        attention=Lerp(attention,listening?1:Max(look,salute),blend);
        gesture=Lerp(gesture,show?1:0,blend);
        talk=Lerp(talk,speech,1-Exp(-dt*10));
        float tempo=id switch{0=>.91f,1=>1.04f,2=>.85f,3=>1.24f,4=>1.09f,5=>.78f,_=>1.13f};
        float clock=t*tempo+id*1.73f;
        float breath=Sin(clock*1.84f)+.18f*Sin(clock*3.19f);
        float phase=Repeat(clock,6.8f);
        float work=Equipped?(1-attention)*(1-walk):0;
        float inspect=Phrase(phase,.28f,1.37f,2.86f,4.14f)*work;
        float glance=Phrase(phase,.02f,.93f,2.48f,3.82f);
        float strike=id==4?work*(Phrase(phase,.32f,.93f,1.06f,1.31f)+
            .82f*Phrase(phase,1.39f,1.87f,1.93f,2.17f)):0;
        // A slow look precedes the lift. The hand presents the work
        // before the elbow relaxes. Each job has its own up-beat.
        float prepare=work*Phrase(phase,.03f,.38f,.47f,1.08f);
        float settle=work*Phrase(phase,2.23f,3.21f,3.45f,4.41f);
        float cue=id switch{
            0=>inspect-.21f*prepare+.24f*settle,     // trim the wick
            1=>inspect+.19f*settle,                  // ease the scroll open
            2=>.6f*inspect+.33f*settle,             // plant the oar
            3=>inspect+.3f*prepare-.17f*settle,     // bring the bloom close
            4=>strike,                               // two hammer blows
            5=>inspect-.16f*prepare,                 // turn towards the stars
            _=>inspect+.35f*settle                   // let the key settle
        };
        offer=Lerp(offer,cue,1-Exp(-dt*(id==4?21:10)));
        unfold=Lerp(unfold,offer,1-Exp(-dt*(id==4?19:8)));
        float answer=Repeat(clock,2.73f);
        float accent=talk*(Phrase(answer,.06f,.32f,.39f,.84f)+
            .58f*Phrase(answer,1.1f,1.38f,1.55f,2.03f));
        float near=gesture*Phrase(Repeat(clock,3.93f),.35f,.95f,1.48f,2.31f);
        float yaw=Clamp(Atan2(v.x,Max(.02f,v.z))*Rad2Deg,-54,54);
        float pitch=Clamp(Atan2(1.829f+.234f*HeadSize-v.y,Max(.03f,new Vector2(v.x,v.z).magnitude))*Rad2Deg,-17,18);
        float down=id switch{
            0=>6+13*glance,1=>8+16*glance,2=>3+4*breath,3=>14-12*glance,
            4=>12+5*glance-9*strike,5=>14-38*glance,_=>7+14*glance
        };
        float aside=id switch{
            0=>8+17*glance,1=>7-16*glance,2=>-19+31*glance,3=>-10+18*glance,
            4=>11+4*glance,5=>7-24*glance,_=>19+6*glance
        };
        float stoop=(elder?5.2f:1.1f)+.81f*breath+3.1f*walk;
        float nod=salute*(Paired?8:4)*Sin(callAge*4.2f)+accent*(elder?3.8f:5.4f);
        float bow=salute*Phrase(callAge,.08f,.43f,.51f,1.04f)*(elder?8:Paired?6:3);
        float shift=Sin(clock*1.13f)*(1-walk);
        // Let the head find a visitor first. Shoulders follow more slowly
        // and rotate against the leading leg while walking.
        float chestYaw=attention*yaw*.26f+work*aside*.36f+5.4f*roll+turnLead*5;
        float bend=stoop+work*(down-8)*.18f+.53f*nod+gesture*(id==3?5:2)-strike*5+bow+prepare*2.27f;
        float tilt=shift*1.97f-lean*.92f-turnLead*2.4f+(id==3?-3.1f:0)*gesture;
        spine.localRotation=Quaternion.Slerp(spine.localRotation,Quaternion.Euler(bend,chestYaw,tilt),1-Exp(-dt*8));
        head.localPosition=neck+Y*(.007f*breath+stepRise);
        float gaze=Lerp(Equipped?aside:shift*7,yaw*.74f,attention);
        float chin=Lerp(Equipped?down:4,pitch,attention);
        float cant=(id==3?4.6f:2.4f)*Sin(clock*1.37f)-gesture*3.4f-tilt*.48f;
        var focus=Quaternion.Euler(chin-stoop+nod+11*near-.54f*bow,
            gaze+(Paired?0:ToolSide*17)*near+turnLead*10-3*roll,cant);
        head.localRotation=EaseJoint(head.localRotation,focus,dt,14,312);
        float blink=Repeat(t+id*.7f,3.19f+id*.179f);
        float close=100*Max(Phrase(blink,.01f,.087f,.132f,.245f),Phrase(callAge,.25f,.327f,.363f,.48f));
        if(Abs(lids.GetBlendShapeWeight(0)-close)>.01f)lids.SetBlendShapeWeight(0,close);

        float wave=salute*(elder?.82f:1);
        float flick=wave*(Sin((callAge-.27f)*12.3f)+.24f*Sin(callAge*19));
        if(!Equipped){
            trackingGrip=false;
            LooseArm(1,upper,elbow,breath,0,0,accent,dt);
            LooseArm(-1,other,palm,breath,wave,flick,.35f*accent,dt);
            return;
        }
        if(Paired){
            // Both pivots share Y and Z. Rotating only around their common
            // X axes keeps both grip points exact even when the torso turns.
            float reach=gesture*(id==3?17:11)+2.6f*breath+salute*5+accent*4+offer*(id==5?6:4);
            foreach(var w in handBones)w.localRotation=Quaternion.RotateTowards(w.localRotation,Quaternion.identity,dt*218);
            float raise=unfold*(id==1?16:id==5?13:9)+gesture*(id==1?11:7)+salute*8+accent*3;
            TakeInBothHands(Quaternion.Euler(-reach,0,0),Quaternion.Euler(reach-raise,0,0),dt);
            tool.localRotation=Quaternion.identity;
            return;
        }
        var sleeve=ToolSide>0?upper:other;
        var wrist=ToolSide>0?elbow:palm;
        float amplitude=id switch{0=>23,2=>6,4=>27,_=>31};
        float lift=amplitude*gesture+offer*(id==0?16:id==6?26:id==4?35:4)+accent*(id==2?1:4);
        float swing=ToolSide*roll*(id==2?2:8);
        var shoulder=Quaternion.Euler(swing-1.8f*breath-lift*.54f,0,ToolSide*(lift*.14f+2*salute));
        var forearm=Quaternion.Euler(-lift-1.8f*Sin(clock*1.49f),
            ToolSide*(1.5f*breath-lift*.37f),id==6?inspect*8:0);
        sleeve.localRotation=EaseJoint(sleeve.localRotation,shoulder,dt,17,242);
        wrist.localRotation=EaseJoint(wrist.localRotation,forearm,dt,id==4?23:12,264);
        var tip=Wrist(ToolSide);
        var aim=Quaternion.Euler((id==4?-12:id==6?-6:4)*unfold+1.14f*breath,ToolSide*3*accent,
            id==0?5*unfold:id==6?-7*unfold:2*gesture);
        tip.localRotation=EaseJoint(tip.localRotation,aim,dt,id==4?18:10,138);
        LooseArm(-ToolSide,ToolSide>0?other:upper,ToolSide>0?palm:elbow,
            breath,wave,flick,accent+.38f*gesture,dt);

        if(id==0 || id==6)Suspend(tip,dt,breath,unfold);
        else if(id==2){
            // A long oar should stay nearly vertical as the boatman turns.
            tool.localRotation=Quaternion.Inverse(tip.rotation)*root.rotation*
                Quaternion.Euler(1.8f*roll+2.2f*inspect,3*breath,-1.4f);
        }else tool.localRotation=Quaternion.identity;
    }

    void TakeInBothHands(Quaternion arms,Quaternion wrists,float dt){
        if(!tool.gameObject.activeSelf){
            // Finish the longer reach at the same time as the shorter one.
            // Using the current pose also handles a pickup interrupted by a wave.
            float gap=Max(Max(Quaternion.Angle(upper.localRotation,arms),Quaternion.Angle(other.localRotation,arms)),
                          Max(Quaternion.Angle(elbow.localRotation,wrists),Quaternion.Angle(palm.localRotation,wrists)));
            float step=Min(470,140+gap*7)*dt;
            if(gap>step){
                float k=step/gap;
                upper.localRotation=Quaternion.Slerp(upper.localRotation,arms,k);
                other.localRotation=Quaternion.Slerp(other.localRotation,arms,k);
                elbow.localRotation=Quaternion.Slerp(elbow.localRotation,wrists,k);
                palm.localRotation=Quaternion.Slerp(palm.localRotation,wrists,k);
                return;
            }
            foreach(var w in handBones)if(Quaternion.Angle(w.localRotation,Quaternion.identity)>.01f)return;
            tool.gameObject.SetActive(true);
        }
        upper.localRotation=other.localRotation=arms;
        elbow.localRotation=palm.localRotation=wrists;
    }

    static Quaternion EaseJoint(Quaternion from,Quaternion target,float dt,float rate,float limit){
        return Quaternion.RotateTowards(from,Quaternion.Slerp(from,target,1-Exp(-rate*dt)),dt*limit);
    }
    void LooseArm(int side,Transform shoulder,Transform forearm,float breath,float wave,
                  float flick,float accent,float dt){
        var rest=Equipped?Quaternion.identity:Quaternion.FromToRotation(Grip(side)-Bend(side),
            V(.154f*side,-1,Paired?.465f:.328f));
        float swing=side*roll*(elder?13:id==3?23:19)*(1-wave);
        float lead=side>0?.73f:1;
        float curl=salute*(elder?.91f:1);
        var arm=Quaternion.Euler(swing-1.9f*breath-33*wave-11*accent,0,
            side*(3+17*wave+6*accent+1.4f*breath));
        var hand=Quaternion.Euler(-92*wave-26*accent-3*breath-6*walk,
            -side*(wave*9+accent*13),side*(wave*6-flick*12-accent*6))*rest;
        // Let the wave travel through the sleeve, elbow and wrist. The
        // upper arm is quiet during the return flick at the fingertips.
        shoulder.localRotation=EaseJoint(shoulder.localRotation,arm,dt,18,248);
        forearm.localRotation=EaseJoint(forearm.localRotation,hand,dt,12.8f,349);
        var tip=Wrist(side);
        var finish=Quaternion.Euler(-8*wave+6*accent+3*breath*lead+3*side*roll,
            side*6*accent,-side*(15*flick+4*curl));
        tip.localRotation=EaseJoint(tip.localRotation,finish,dt,10,177);
    }

    // Integrate the hanging lamp and key in world space. A change in grip
    // velocity drives the swing, so constant-speed travel does not tilt it.
    void Suspend(Transform wrist,float dt,float breath,float inspect){
        Vector3 grip=tool.position;
        var delta=(grip-lastGrip)/scale;
        lastGrip=grip;
        if(!trackingGrip || dt>.12f || delta.sqrMagnitude>.16f){
            trackingGrip=true;
            gripSpeed=sway=swaySpeed=Vector3.zero;
        }else{
            Vector3 speed=Vector3.ClampMagnitude(delta/dt,3);
            swaySpeed+=Vector3.ClampMagnitude(gripSpeed-speed,1.6f);
            gripSpeed=speed;
            swaySpeed.y=0;
            float length=id==0?.392f:.209f;
            int steps=CeilToInt(dt*90);
            float h=dt/steps;
            for(int k=0;k<steps;k++){
                swaySpeed-=h*(sway*(9.81f/length)+swaySpeed*4.9f);
                sway+=swaySpeed*h;
            }
        }
        var lag=root.InverseTransformDirection(sway)*(id==0?81:166);
        lag=Vector3.ClampMagnitude(lag,id==0?9:18);
        tool.localRotation=Quaternion.Inverse(wrist.rotation)*root.rotation*
            Quaternion.Euler(-lag.z,3*breath+(id==6?26:5)*inspect,lag.x);
    }

    public void Dispose(){
        if(!root)return;
        foreach(var part in root.GetComponentsInChildren<MeshFilter>(true))IslandResources.Free(part.sharedMesh);
        foreach(var part in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))IslandResources.Free(part.sharedMesh);
        IslandResources.Free(facePaint);
        IslandResources.Free(root.gameObject);
    }
}
