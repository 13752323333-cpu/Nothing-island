using UnityEngine;
using static ForestMesh;

public sealed partial class DeepSea {
    readonly Transform[] animals=new Transform[38];
    static readonly string[] Fauna={"月冠水母","琥珀蝶鱼","双尾海马","飞花鳐","灯背海龟","星纹鲸","苇叶鱼"};
    // Preserve each silhouette, but let small animals travel in shoals at
    // a scale that leaves room for the diver to see beyond them.
    static readonly float[] AdultSize={.43f,.39f,.19f,.71f,.39f,1.72f,.34f};

    float SchoolSpeed=>isle==0?.13f:isle==1?.36f:isle==5?.097f:.22f;
    Vector3 SwimPath(int j,float t,Vector3 p){
        if(j>=26){
            float u=(j-26)/12f;
            return Route(u)+new Vector3(2.79f*Sin(8*u+t*.62f),3.12f+1.39f*Cos(j*2+t),1.3f*Sin(t+j));
        }
        float time=t*SchoolSpeed;
        if(j>=10){
            float u=time+j*2.31f;
            float x=(j%2==0?-1:1)*(29+15*Cos(u));
            float z=46*Sin(u)+9;
            return AboveGardens(new Vector3(x,Mathf.Max(Ground(x,z)+5,-23+7*Cos(2*u+j)),z));
        }
        int k=isle==2?j/2:j;
        float a=time+k*2.4f;
        float f=Sin(.43f*t+j);
        Vector3 q=altar+new Vector3(Sin(a)*9.3f,6.5f+2.8f*Sin(a*2+k),-11+Cos(a)*4.1f);
        if(isle==0)q.y+=1.1f*f;
        if(isle==1)q.x=9.2f*Sin(k*1.93f+2.21f*Sin(time));
        if(isle==2)q+=X*((j%2-.5f)*1.89f)+Y*(j%2)*.72f;
        if(isle==3)q.y+=7*S(-.9f,1,Sin(time*.8f+j));
        if(isle==4 && j<3 && p.z<16 && p.z> -64 && Mathf.Abs(p.x)<12)
            q=Vector3.Lerp(q,p+new Vector3((j==0?-1:1)*(3+j*.86f),1.4f+f,2.7f+j),1-S(11,22,(p-q).magnitude));
        if(isle==5 && j==0){
            q.x=7*Sin(t*.13f);
            q.y=altar.y+14+1.5f*f;
            q.z=-25+Cos(t*.13f)*3.5f;
        }
        q.y=Mathf.Max(q.y,Ground(q.x,q.z)+3.31f);
        return q;
    }
    readonly SwimCourse[] routes=new SwimCourse[38],berths=new SwimCourse[4];
    // Ranges include the tail stroke, spreading wings and trailing tentacles.
    static readonly float[] FinRadius={2.56f,1.51f,1.94f,2.94f,2.45f,0,1.51f};
    static readonly float[] DockRadius={1.19f,1.14f,2.36f,1.67f,1.31f,1.32f,1.73f};
    static readonly float[] FinOffset={0,-.23f,.13f,-.94f,.1f,0,-.28f};
    void School(float t,Vector3 p){
        var camera=Camera.main;
        Vector3? eye=camera?(Vector3?)camera.transform.position:null;
        float elapsed=previousTime<0?1:t-previousTime;
        for(int j=0;j<animals.Length;j++){
            var a=SwimPath(j,t,p);
            var delta=SwimPath(j,t+.13f,p)-a;
            if(j<26 && isle==0)delta=Z;
            if(delta.sqrMagnitude<.000001f)delta=X;
            if(isle==5 && j==0){
                delta.y*=.36f;
                adultBody.Swim(t,Origin+a,Quaternion.LookRotation(delta),Origin+p,partner);
                continue;
            }
            bool small=j>=26 || isle==TideMoment.Whale;
            var actor=animals[j];
            float scale=actor.localScale.x;
            var facing=Quaternion.LookRotation(delta.normalized);
            if(elapsed>=0 && elapsed<=.32f)
                facing=Quaternion.Slerp(actor.rotation,facing,1-Mathf.Exp(-elapsed*9));
            var shift=facing*(small?-Z*.11f:isle==0?-Y*1.19f:Z*FinOffset[isle])*scale;
            float size=(small?.77f:FinRadius[isle])*scale;
            var center=routes[j].Follow(t,Origin+a+shift,Origin+p,partner,Rad(j*2.4f),
                size,Mathf.Min(size*.67f,.86f),false,eye);
            actor.SetPositionAndRotation(center-shift,facing);
            Stroke(j,small?5:isle,t,elapsed,center,Origin+p,size);
        }
    }
}
