using UnityEngine;
using static UnityEngine.Mathf;
using Ink=WispCanvas.Ink;

// The dioramas are placed in world space on the pond or in front of the
// viewing camera. Build in local metres for both, with one draw per stage.
internal sealed class Radiance : System.IDisposable {
    internal readonly WispCanvas canvas;
    readonly Transform stage;
    readonly Vector3[] trail=new Vector3[33];
    public Radiance(Transform parent){
        stage=parent;
        canvas=new WispCanvas("萤火与倒影",896,"BreezeGlow",stage);
    }
    public void Begin(Camera eye,float t)=>canvas.Begin(stage.InverseTransformPoint(eye.transform.position),t);
    public void Dot(Vector3 q,float size,Color color,float alpha,int kind=0){
        switch(kind){
            case 1:canvas.Mark(q,size*.71f,color,alpha*.824f,Ink.Star);break;
            case 2:canvas.Mark(q,size,color,alpha,Ink.Shade);break;
            case 3:canvas.Mark(q,size,color,alpha,Ink.Mirror);break;
            default:canvas.Mark(q,size,color,alpha*.632f);break;
        }
    }
    internal void Ring(Vector3 origin,float radius,float angle,float span,float width,
        Color color,float alpha,int steps=28){
        canvas.Arc(origin,Vector3.right,Vector3.up,radius,angle,span,width,color,alpha,angle*.219f,steps);
    }
    internal void Beam(Vector3 a,Vector3 b,Vector3 bow,Color from,Color to,float opacity,float width,float phase=0){
        if((a-b).sqrMagnitude<.0001f || opacity<.002f)return;
        for(int i=0;i<=16;i++){
            float u=i/16f;
            trail[i]=Vector3.Lerp(a,b,u)+bow*Sin(u*PI);
        }
        canvas.Stroke(trail,17,width,from,to,opacity,phase);
    }
    internal void Ember(BreezeTrial trial,float from,float to,Color shade,Color tip,float width,float power){
        if(to-from<.013f)return;
        for(int i=0;i<=32;i++){
            float u=Lerp(from,to,i/32f);
            trail[i]=(Vector3)trial.Ember(u)-Vector3.forward*.466f;
        }
        canvas.Stroke(trail,33,width,shade,tip,power);
    }
    public void Draw(){
        canvas.Flush();
#if UNITY_EDITOR
        if(Application.isBatchMode)canvas.Check();
#endif
    }
    public void Dispose()=>canvas.Dispose();
}
