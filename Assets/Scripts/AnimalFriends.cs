using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class AnimalDay {
    internal static readonly int Clock=Shader.PropertyToID("_WindTime");
    internal static readonly int Wings=Shader.PropertyToID("_WindClock");
    Renderer skin;
    Transform showpiece;
    Vector3 origin;
    Quaternion angle;
    // Keep the original pose of a procession or a perch, including its
    // parent's motion. Never add this frame's offset to last frame's.
    internal void Perch(AnimalDays life,Transform tr,float range,float size,string label,bool ray=false){
        if(showpiece!=tr){
            showpiece=tr;origin=tr.localPosition;angle=tr.localRotation;
        }
        var home=tr.parent.TransformPoint(origin);
        var pos=Drift(home,life.Player,range);
        var rot=tr.parent.rotation*angle*Quaternion.Euler(.58f*Nod,Sin(Pulse*1.2f)*12,Tilt);
        tr.SetPositionAndRotation(pos,rot);
        Dress(life,tr,true,ray);
        Show(life,tr,0,size,label);
    }
    internal void Dress(AnimalDays life,Transform tr,bool air,bool ray=false){
        if(!skin || skin.transform!=tr)skin=tr.GetComponent<Renderer>();
        var pose=life.uniform;
        skin.GetPropertyBlock(pose);
        if(ray)pose.SetFloat(Wings,travel);
        else{
            pose.SetFloat(Clock,travel);
            pose.SetVector(Pose,Shape);
            pose.SetVector(Gait,Stride(air));
        }
        skin.SetPropertyBlock(pose);
    }
    internal void AtHome(AnimalDays life,Transform tr,Vector3 home,float range,string label,bool hover=false){
        bool air=kind>=AnimalKind.Finch;
        int id=(int)kind;
        float growth=tr.localScale.x/WildSize.Pet(id);
        float size=WildSize.Radius(id)*growth;
        float height=WildSize.Centre(id)*growth;
        var at=Walk(home,life.Player,range,air?1.37f:.88f,size,air);
        if(air){
            float flying=hover?.96f:0;
            at.y=home.y+flying+(.14f*Sin(travel*1.9f)+.21f*Bounce)*(1-Tuck)-flying*(.65f*Tuck+.77f*taste);
        }else at.y+=.014f+(kind==AnimalKind.Hare?Skip:0);
        var turn=Quaternion.LookRotation(Facing)*Quaternion.Euler(air?Nod*.56f:0,0,Tilt*.63f);
        tr.SetPositionAndRotation(at,turn);
        Dress(life,tr,air);
        Ground(life,tr,height,size,label);
    }
}

public sealed partial class IslandGame {
    void VisitAnimals(){
        if(wildlife==null || (vistaId!=2 && vistaId!=5))return;
        bool ray=vistaId==2;
        for(int i=0;i<vista.childCount;i++){
            var animal=wildlife.Get(InkId.Of(InkId.Event,vistaId,i),ray?AnimalKind.Ray:AnimalKind.Whale);
            animal.Perch(wildlife,vista.GetChild(i),ray?1.78f:1.23f,1.22f,ray?"云鳐":"小鲸",ray);
        }
    }
}

public sealed partial class WindGarden {
    // Ease an unmounted ray onto the shared saddle trajectory before either
    // passenger gets close enough to board. The wing rhythm stays individual.
    void Glide(int i,Vector3 p,bool paired,Vector3 guest,ref RayVoyage.Frame pose){
        var day=Habits.Get(InkId.Of(InkId.Ray,0,i),AnimalKind.Ray);
        float range=Vector3.Distance(p,pose.center);
        if(paired)range=Min(range,Vector3.Distance(guest,pose.center));
        float free=SmoothStep(0,1,InverseLerp(4,15,range));
        pose.center=day.Drift(pose.center,p,1.65f*free);
        pose.rotation*=Quaternion.Euler(day.Nod*.37f*free,0,day.Tilt*free);
        day.Dress(Habits,school[i],true,true);
        day.FeedOnRoute(pose.center+pose.rotation*Vector3.forward*(3.9f*pose.scale),1.65f);
        Habits.See(day,pose.center+Vector3.up*.43f,1.65f,"云鳐");
    }
}
