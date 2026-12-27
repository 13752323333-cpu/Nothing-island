using System;
using UnityEngine;
using static UnityEngine.Mathf;

// Shared modelling primitives for the living residents. Sections are
// specified along the animal's spine, positive Z towards the muzzle.
internal abstract partial class CreatureArt {
    protected static Vector4 Section(float z,float h,float width,float height)=>new Vector4(z,h,width,height);
    protected static float Ramp(float low,float high,float x)=>SmoothStep(0,1,InverseLerp(low,high,x));
    protected static Vector4 CrossSection(Vector4[] controls,float t){
        float w=Clamp01(t)*(controls.Length-1);
        int i=Min(controls.Length-2,FloorToInt(w));
        var a=controls[Max(0,i-1)];var b=controls[i];
        var c=controls[i+1];var d=controls[Min(controls.Length-1,i+2)];
        float u=w-i;
        return b+.5f*u*((c-a)+u*((2*a-5*b+4*c-d)+u*(-a+3*b-3*c+d)));
    }
    protected void Loft(int skin,int joint,int rows,int sides,Func<float,float,Color> tint,
        params Vector4[] controls){
        Vector3 Sample(float t,float a){
            var r=CrossSection(controls,t);
            return V(Max(0,r.z)*Cos(a),r.y+Max(0,r.w)*Sin(a),r.x);
        }
        m.Coat(skin,close?rows:Max(6,rows/2),close?sides:Max(8,sides/2),Sample,tint,joint);
    }
    // The top and underside travel at different speeds as the ribs meet
    // the neck. A section turns from vertical at the rump to nearly
    // horizontal at the nape without an intersecting shoulder sphere.
    protected static (Vector4,float) Rib(float backZ,float backY,float chestZ,float chestY,float width)
        =>(new Vector4(backZ,backY,chestZ,chestY),width);
    protected void TrunkSkin(int skin,int joint,int rows,int sides,Func<float,float,Color> tint,
        params (Vector4 contour,float width)[] ribs){
        var guides=new Vector4[ribs.Length];
        var widths=new Vector4[ribs.Length];
        for(int i=0;i<ribs.Length;i++){
            guides[i]=ribs[i].contour;
            widths[i].x=ribs[i].width;
        }
        m.Coat(skin,rows,sides,(t,a)=>{
            var r=CrossSection(guides,t);
            float w=Max(0,CrossSection(widths,t).x);
            float v=.5f+.5f*Sin(a);
            return V(w*Cos(a),Lerp(r.w,r.y,v),Lerp(r.z,r.x,v));
        },tint,joint);
    }
    // A feather narrows at the base, widens on the trailing side and
    // curls along its rachis. The narrow central ridge catches skylight.
    protected void Feather(int skin,int joint,Vector3 root,Vector3 arc,Vector3 tip,
        Vector3 across,Color baseTint,Color endTint,int rows=8){
        var axis=across.normalized;
        Vector3 At(float u,float a){
            var f=Vector3.Lerp(arc-root,tip-arc,u).normalized;
            var n=Vector3.Cross(f,axis).normalized;
            var w=Vector3.Cross(n,f);
            float span=across.magnitude*Pow(Max(0,Sin(PI*u)),.57f)*(.78f+.41f*u);
            float v=Cos(a);
            var center=Vector3.Lerp(Vector3.Lerp(root,arc,u),Vector3.Lerp(arc,tip,u),u);
            return center+span*(w*(v-.14f*v*v)+n*(.089f*Sin(a)+.134f*(1-v*v)));
        }
        m.Coat(skin,close?rows:5,close?8:4,At,(t,a)=>{
            var tint=Color.Lerp(baseTint,endTint,Ramp(.36f,.98f,t));
            return Color.Lerp(tint,Snow,.113f*(1-Ramp(0,.33f,Abs(Cos(a)))));
        },joint);
    }
    protected void Bristle(Vector3 root,Vector3 arc,Vector3 tip,float width,Color color,int skin,int joint){
        var axis=Abs((tip-root).normalized.y)>.84f?X:Y;
        Limb(skin,root,arc,tip,axis,t=>Vector2.one*(width*Lerp(1,.105f,t)),
            (t,a)=>color,9,5,joint);
    }
}
