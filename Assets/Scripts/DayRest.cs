using UnityEngine;
using static UnityEngine.Mathf;
using static VillageMesh;

internal sealed partial class Islander {
    Transform cover;
    SkinnedMeshRenderer skirt;
    bool tucked;
    readonly Quaternion[] atBed=new Quaternion[8];
    internal bool Equipped {get;private set;}=true;
    internal void Equip(bool useTool){
        if(Equipped==useTool)return;
        trackingGrip=false;
        Equipped=useTool;
        // Paired props appear only after the two hands have closed around them.
        tool.gameObject.SetActive(useTool && !Paired);
    }
    internal void Wake(){
        root.localScale=Vector3.one*scale;
        if(!tucked)return;
        tucked=false;
        if(hat)hat.gameObject.SetActive(true);
        if(cover)cover.gameObject.SetActive(false);
        if(skirt)skirt.enabled=true;
        drape.localScale=eyes.localScale=Vector3.one;
        drape.localRotation=Quaternion.identity;
        head.localPosition=neck;
        ResetMotion();
    }
    internal void StepTo(Vector3 at,Vector3 ahead,Vector3 aim,float pace,float dt){
        if(dt<=0)return;
        basePoint=at;
        FaceTo(aim,dt);
        Gait(dt);
    }
    // Each quilt is cut for its owner's stature and embroidered with their
    // coat colours. A curved top and hanging sides leave the pillow free.
    void Stitch(Material fabric){
        var cloth=new VillageMesh();
        skirt=root.GetComponent<SkinnedMeshRenderer>();
        Color blue=Color.Lerp(robe,jade,.21f),thread=Color.Lerp(accent,pearl,.55f);
        Vector3 Fold(float u,float t){
            float f=2*u-1,angle=f*PI*.5f;
            float curve=Max(0,Cos(angle));
            float seam=.013f*Sin(11*PI*u+3*t)+.011f*Cos(14*t+2*u);
            float drape=SmoothStep(0,1,InverseLerp(0,.119f,t));
            float hem=2.028f-2.24f/scale;
            float height=.431f+.289f*curve+.047f*Cos(angle*2)*Sin(t*PI);
            height+=.057f*Sin(PI*t)+.044f*SmoothStep(0,1,InverseLerp(.64f,.84f,t));
            height+=.041f*SmoothStep(0,1,InverseLerp(.68f,.91f,t))-.072f*SmoothStep(0,1,InverseLerp(.86f,1,t));
            return V(Sin(angle)*.597f/scale,Lerp(hem,1.483f-.044f*f*f,t),
                     -.335f/scale+height*Pow(curve,.21f)*drape+seam);
        }
        Color Pattern(float u,float t){
            float border=SmoothStep(0,1,InverseLerp(.893f,.937f,t));
            float diamonds=Cos(Tau*(7*u+9*t))*Cos(Tau*(7*u-9*t));
            return Color.Lerp(blue*(.97f+.046f*diamonds+.04f*Sin(t*61+u)),thread,border);
        }
        cloth.Surface(37,44,Fold,blue,Linen,Pattern,false);
        foreach(float seam in new[]{.14f,.858f,.897f,.996f})
            cloth.Line(u=>Fold(u,seam)+Z*.006f,.008f,.008f,seam>.91f?pearl:gold,Silk,46,6);
        for(int j=0;j<5;j++){
            float u=.236f+j*.132f;
            cloth.Line(t=>Fold(u+.039f*Cos(Tau*t),.814f+.024f*Sin(Tau*t))+Z*.006f,.0041f,.0041f,thread,Silk,18,5);
        }
        cover=cloth.Place(null,Vector3.zero,"夜被",fabric);
        cover.SetParent(root,false);
    }
    // Bend at the hips first, then lower the shoulders onto the pillow.
    // All the existing skinned leg bones stay in the same skeleton.
    internal void Sleep(HearthMap.House room,float amount,float t,Material fabric){
        if(!tucked){
            if(gait==null)Arrive();
            tucked=true;
            atBed[6]=spine.localRotation;atBed[7]=head.localRotation;
            atBed[0]=upper.localRotation;atBed[1]=other.localRotation;
            atBed[2]=elbow.localRotation;atBed[3]=palm.localRotation;
            atBed[4]=Wrist(1).localRotation;atBed[5]=Wrist(-1).localRotation;
            Equip(false);
            if(hat)hat.gameObject.SetActive(false);
            ResetStance();
            if(!cover)Stitch(fabric);
            Speak(null,0,false,1);
            drape.localScale=Vector3.one;
            drape.localRotation=Quaternion.identity;
        }
        float sit=SmoothStep(0,1,InverseLerp(.012f,.407f,amount));
        float lie=SmoothStep(0,1,InverseLerp(.36f,.96f,amount));
        float breath=Sin(t*(elder?1.14f:1.43f)+id*1.7f);
        float shift=Sin(t*.356f+id*.937f);
        var flat=Quaternion.LookRotation(Y,Z);
        var turn=Quaternion.Slerp(Quaternion.LookRotation(X),flat,lie);
        // Settle on the near edge before turning onto the bed. Turn
        // around the pelvis, not the shoes, so the back clears the edge.
        var hip=V(-1.02f-.51f*scale*sit,Lerp(HipCentre.y*scale,.76f,sit),.44f);
        var pillow=V(-2.263f,.875f,1.554f);
        var rest=pillow-Z*((2.028f-HipCentre.y)*scale);
        var feet=Vector3.Lerp(hip,rest,lie)-turn*HipCentre*scale;
        root.SetPositionAndRotation(room.At(feet),room.heading*turn);
        void RestLeg(Feet leg){
            // Hold the shoe at its starting point until the near leg
            // comes up. A shorter resident's feet can leave the floor.
            float u=SmoothStep(0,1,InverseLerp(.357f+leg.sign*.035f,.905f+leg.sign*.039f,amount));
            float up=Max(0,.76f-.902f*scale)*sit;
            var axis=(leg.ankle-leg.hip)*scale+Y*(HipCentre.y*scale-hip.y+up)+Z*(.51f*scale*sit);
            var data=leg.leg;
            data.Fit(axis,axis.magnitude,Quaternion.identity,Z+X*(leg.sign*.19f),
                out var thigh,out var shin,out _,out _);
            float arc=4*u*(1-u);
            thigh=Quaternion.Slerp(thigh,Quaternion.Euler(-4,leg.sign*3,0),u)*Quaternion.Euler(-20*arc,0,0);
            shin=Quaternion.Slerp(shin,Quaternion.Euler(3,0,0),u)*Quaternion.Euler(-11*arc,0,0);
            leg.thigh.localRotation=thigh;
            leg.shin.SetLocalPositionAndRotation(leg.hip+thigh*(leg.knee-leg.hip),shin);
            leg.shoe.SetLocalPositionAndRotation(leg.shin.localPosition+shin*(leg.ankle-leg.knee),
                Quaternion.Euler(17*u-6*arc,leg.sign*(7+6*u),0));
        }
        RestLeg(leftFoot);RestLeg(rightFoot);
        float support=Phrase(amount,0,.21f,.354f,.62f);
        float ease=SmoothStep(0,1,InverseLerp(.13f,.85f,amount));
        float bend=SmoothStep(0,1,InverseLerp(0,.19f,amount));
        spine.localRotation=Quaternion.Slerp(atBed[6],
            Quaternion.Euler(3.4f+14*support+.64f*breath,4*support,lie*1.24f*shift),bend);
        head.localPosition=neck;
        float side=id%2==0?-1:1;
        head.localRotation=Quaternion.Slerp(atBed[7],
            Quaternion.Euler(6+3*lie-7*support,side*lie*(21+4*shift+breath),side*4*lie),bend);
        float shut=SmoothStep(0,1,InverseLerp(.48f,.87f,amount));
        eyes.localScale=V(1,Lerp(1,.062f,shut),1);
        lids.SetBlendShapeWeight(0,100*shut);
        upper.localRotation=Quaternion.Slerp(atBed[0],Quaternion.Euler(-3-17*support,0,-8-1.1f*breath),sit);
        other.localRotation=Quaternion.Slerp(atBed[1],Quaternion.Euler(-4+19*support,0,7+1.3f*breath),sit);
        elbow.localRotation=Quaternion.Slerp(atBed[2],Quaternion.Euler(32,-62,8+shift),ease);
        palm.localRotation=Quaternion.Slerp(atBed[3],Quaternion.Euler(22,49,2),ease);
        Wrist(1).localRotation=Quaternion.Slerp(atBed[4],Quaternion.Euler(7,2,-5),ease);
        Wrist(-1).localRotation=Quaternion.Slerp(atBed[5],Quaternion.Euler(-5,3,7),ease);
        bool spread=amount>.65f;
        if(skirt.enabled!=(amount<.94f))skirt.enabled=amount<.94f;
        if(cover.gameObject.activeSelf!=spread)cover.gameObject.SetActive(spread);
        if(spread){
            cover.localScale=V(1,SmoothStep(.02f,1,InverseLerp(.65f,.954f,amount)),1+.024f*breath);
        }
    }
}
