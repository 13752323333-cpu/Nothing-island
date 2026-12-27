using UnityEngine;
using static ForestMesh;

public sealed partial class DeepSea {
    readonly Transform[] animals=new Transform[38];
    static readonly string[] Fauna={"月冠水母","琥珀蝶鱼","双尾海马","飞花鳐","灯背海龟","星纹鲸","苇叶鱼"};
    // Largest resident in each water column. The measure is bell width,
    // nose to tail, crown to coil, disc span, turtle length, whale and fish.
    // Mesh extents are checked in metres by CheckShoals.
    static readonly float[] AdultSize={.139f,.083f,.043f,.797f,.341f,2.46f,.091f};
    static readonly float[] DockScale={.058f,.0133f,.271f,.131f,.179f,.164f,.131f};
    static float SchoolScale(int species,int slot,bool fry){
        if(fry)return .136f+.028f*Sin(slot*3.21f);
        return AdultSize[species]*(slot==0?1:.822f+.169f*Sin(slot*24.18f));
    }
    static readonly float[] Cruise={.29f,.19f,.063f,.76f,.59f,1,.26f};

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
    static readonly float[] DockRadius={1.264f,1.087f,2.134f,1.42f,.972f,1.366f,1.533f};
    static readonly float[] FinOffset={0,-.23f,.13f,-.94f,.1f,0,-.28f};
    void School(float t,Vector3 p){
        var camera=Camera.main;
        Vector3? eye=camera?(Vector3?)camera.transform.position:null;
        float elapsed=previousTime<0?1:t-previousTime;
        for(int j=0;j<animals.Length;j++){
            bool adult=isle==TideMoment.Whale && j==0;
            bool small=j>=26 || isle==TideMoment.Whale && j>0;
            var species=small?AnimalKind.Fish:adult?AnimalKind.Whale:isle==0?AnimalKind.Jelly:
                isle==2?AnimalKind.Seahorse:isle==3?AnimalKind.Ray:isle==4?AnimalKind.Turtle:AnimalKind.Fish;
            var day=Habits?.Get(InkId.Of(InkId.Ocean,isle,j),species);
            // The mother's path times the call and the return of her calf.
            float swim=adult?t:(day?.travel??t)*(small?.375f:Cruise[isle]);
            var a=SwimPath(j,swim,p);
            var delta=SwimPath(j,swim+.13f,p)-a;
            var actor=animals[j];
            float scale=actor.localScale.x;
            float size=adult?8.48f:(small?.77f:FinRadius[isle])*scale;
            if(day!=null){
                float range=adult?.65f:Mathf.Clamp(size*1.9f,.112f,1.41f);
                a=day.Drift(Origin+a,Origin+p,range)-Origin;
                a.y=Mathf.Max(a.y,Ground(a.x,a.z)+3.31f);
            }
            if(j<26 && isle==0)delta=Z;
            if(delta.sqrMagnitude<.000001f)delta=X;
            if(isle==5 && j==0){
                delta.y*=.36f;
                var arc=Quaternion.LookRotation(delta);
                if(day!=null)arc*=Quaternion.Euler(day.Nod*.21f,0,day.Tilt*.48f);
                adultBody.Swim(t,Origin+a,arc,Origin+p,partner);
                day?.Swim(Habits,actor,actor.TransformPoint(-.682f*Z),size,Fauna[isle]);
                continue;
            }
            // Seahorses carry the head over the trunk even when rising.
            if(!small && isle==2)delta.y=0;
            else if(small || isle==1 || isle==6){
                // Follow a steep path without making a resting fish stand
                // on its snout when the route turns sharply between rocks.
                float grade=.39f*Mathf.Sqrt(delta.x*delta.x+delta.z*delta.z);
                delta.y=Mathf.Clamp(delta.y,-grade,grade);
            }
            var facing=Quaternion.LookRotation(delta.sqrMagnitude>.000001f?delta.normalized:actor.forward);
            if(day!=null)facing*=Quaternion.Euler(day.Nod*.58f,0,day.Tilt);
            if(elapsed>=0 && elapsed<=.32f)
                facing=Quaternion.Slerp(actor.rotation,facing,1-Mathf.Exp(-elapsed*9));
            var shift=facing*(small?-Z*.11f:isle==0?-Y*1.19f:Z*FinOffset[isle])*scale;
            var center=routes[j].Follow(t,Origin+a+shift,Origin+p,partner,Rad(j*2.4f),
                size,Mathf.Min(size*.67f,.86f),false,Habits?.portrait==null?eye:null);
            actor.SetPositionAndRotation(center-shift,facing);
            Stroke(j,small?5:isle,t,elapsed,center,Origin+p,size,day?.Tempo??1);
            day?.Swim(Habits,actor,center,size,small?"引路鱼":Fauna[isle]);
        }
    }
}
