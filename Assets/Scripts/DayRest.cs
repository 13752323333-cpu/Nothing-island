using UnityEngine;
using static UnityEngine.Mathf;
using static VillageMesh;

internal sealed partial class Islander {
    Transform cover;
    SkinnedMeshRenderer skirt;
    bool tucked;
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
        drape.localRotation=spine.localRotation=head.localRotation=Quaternion.identity;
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
            tucked=true;
            Equip(false);
            if(hat)hat.gameObject.SetActive(false);
            ResetStance();
            if(!cover)Stitch(fabric);
            Speak(null,0,false,1);
            drape.localScale=Vector3.one;
            drape.localRotation=Quaternion.identity;
        }
        float sit=SmoothStep(0,1,InverseLerp(0,.44f,amount));
        float lie=SmoothStep(0,1,InverseLerp(.32f,.96f,amount));
        float breath=Sin(t*(elder?1.14f:1.43f)+id*1.7f);
        var flat=Quaternion.LookRotation(Y,Z);
        var turn=Quaternion.Slerp(Quaternion.LookRotation(X),flat,lie);
        var hip=Vector3.Lerp(V(-1.02f,1.098f*scale,.44f),V(-1.72f,.76f,.48f),sit);
        var pillow=V(-2.263f,.875f,1.554f);
        var feet=Vector3.Lerp(hip-turn*Y*(1.098f*scale),pillow-Z*(2.028f*scale),lie);
        root.SetPositionAndRotation(room.At(feet),room.heading*turn);
        float bend=82*sit*(1-lie);
        void RestLeg(Feet leg){
            var thigh=Quaternion.Euler(-bend,leg.sign*lie*3,0);
            leg.thigh.localRotation=thigh;
            leg.shin.SetLocalPositionAndRotation(leg.hip+thigh*(leg.knee-leg.hip),Quaternion.identity);
            leg.shoe.SetLocalPositionAndRotation(leg.shin.localPosition+leg.ankle-leg.knee,
                Quaternion.Euler(lie*16,leg.sign*lie*13,0));
        }
        RestLeg(leftFoot);RestLeg(rightFoot);
        spine.localRotation=Quaternion.Euler(6*(1-lie)+(3.93f+.64f*breath)*lie,0,0);
        head.localPosition=neck;
        head.localRotation=Quaternion.Euler(6+3*lie,-lie*(25+2*breath),-4*lie);
        eyes.localScale=V(1,Lerp(1,.062f,SmoothStep(0,1,InverseLerp(.43f,.86f,amount))),1);
        upper.localRotation=Quaternion.Euler(-3,0,-8);
        other.localRotation=Quaternion.Euler(0,0,7);
        elbow.localRotation=Quaternion.Euler(34,-65,9);
        palm.localRotation=Quaternion.Euler(22,49,0);
        bool spread=amount>.65f;
        if(skirt.enabled!=(amount<.94f))skirt.enabled=amount<.94f;
        if(cover.gameObject.activeSelf!=spread)cover.gameObject.SetActive(spread);
        if(spread){
            cover.localScale=V(1,SmoothStep(.02f,1,InverseLerp(.65f,.954f,amount)),1+.024f*breath);
        }
    }
}
