using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class AnimalDay {
    internal static readonly int Pose=Shader.PropertyToID("_Habit");
    internal static readonly int Gait=Shader.PropertyToID("_DewStep");
    internal Vector4 Shape=>new Vector4(Tuck,Bite,Excited,Fright);
    internal Vector4 Stride(bool flying)=>new Vector4(stride,walk,0,flying?1:0);
    Vector3 foot,goal,forward;
    float stride,walk,nextPath;
    int pathTurn=-1,lastWalk=-1;
    internal Vector3 Facing=>forward;
    internal float Skip=>.087f*walk*Max(0,Sin(stride*1.6f))+.125f*Bounce;

    // Store steps relative to the clearing only while the animal is in view.
    // A new mesh or a teleport never inherits the old occupant's footfall.
    internal Vector3 Walk(Vector3 home,Vector3 viewer,float range,float speed,float body,bool flying=false){
        bool cut=lastWalk!=frame-1 || (foot-home).sqrMagnitude>25;
        if(cut){
            foot=home;forward=ForestMesh.Rad(Heading);
            nextPath=walk=stride=0;
        }
        lastWalk=frame;
        nextPath-=dt;
        if(cut || nextPath<=0 || pathTurn!=turn){
            nextPath=mood>=0 || task==Habit.Play?.12f:.38f;
            pathTurn=turn;
            var d=Aim(home,viewer,range)-home;
            if(!flying && d.sqrMagnitude>.0001f){
                float margin=Clamp(body*.4f,.1f,.34f);
                float free=IslandContact.Reach(home+Vector3.up*(margin+.18f),d.normalized,d.magnitude,margin);
                d=Vector3.ClampMagnitude(d,Max(0,free-.055f));
            }
            goal=home+d;
            if(!flying && d.sqrMagnitude>.0001f){
                float h=IslandContact.Surface(goal,.69f);
                if(Abs(h-home.y)>.42f)goal=home;
                else goal.y=h;
            }
        }
        var before=foot;
        var toward=Flat(goal-foot);
        float pace=Max(InReach?.17f:.48f,Tempo);
        if((foot-home).sqrMagnitude>(range+.36f)*(range+.36f))pace=Max(2.62f,pace);
        float amount=dt*pace*speed;
        if(toward.sqrMagnitude>.0004f){
            var next=Vector3.MoveTowards(foot,goal,amount);
            if(!flying){
                float level=IslandContact.Surface(next,.58f);
                if(Abs(level-foot.y)>.29f){next=before;goal=home;}
                else next.y=level;
            }
            foot=next;
        }
        float step=Flat(foot-before).magnitude;
        walk=MoveTowards(walk,Clamp01(step/Max(.001f,dt*speed*.72f)),dt*9);
        stride=Repeat(stride+step*7.5f,PI*2);
        var look=toward;
        if(look.sqrMagnitude<.004f && !Hungry && Tuck<.24f && (viewer-foot).sqrMagnitude<28)look=Flat(viewer-foot);
        if(mood==InkMood.Blame || mood==InkMood.Fear)look=Flat(foot-viewer);
        if(look.sqrMagnitude>.001f)
            forward=Vector3.RotateTowards(forward,look.normalized,dt*(3.7f+2.8f*Excited),0);
        return foot;
    }
    internal void Ground(AnimalDays life,Transform tr,float height,float size,string label=null){
        var at=tr.position;
        var d=Flat(goal-at);
        var direction=d.sqrMagnitude>.01f?d.normalized:tr.forward;
        var patch=goal+direction*WildSize.Nose((int)kind)*tr.localScale.x/WildSize.Pet((int)kind)+Vector3.up*Max(.018f,size*.088f);
        Reach(patch,d.magnitude,Max(.046f,size*.29f));
        life.See(this,at+Vector3.up*height,size,label,tr.forward);
    }
}

internal sealed partial class ShoreKin {
    static readonly int[] Perch={
        Shader.PropertyToID("_ChickA"),Shader.PropertyToID("_ChickB"),Shader.PropertyToID("_ChickC")
    };
    // Keep story markers fixed. Only a witness's own feet leave the marker.
    void Routine(int site,float t,float dt,Vector3 player,Vector3? guest,float free){
        bool small=site==9,bird=site==3,deer=site==6;
        var kind=bird?AnimalKind.Finch:deer?AnimalKind.Deer:AnimalKind.Hare;
        int id=small?InkId.Of(InkId.Return,0,0):InkId.Of(InkId.Shore,Island,site/3);
        var a=Habits.Get(id,kind);
        var tr=small?returned[0]:models[site];
        var start=small?smallHare:Sites[site];
        float size=WildSize.Radius((int)kind)*(small?WildSize.Kit/WildSize.Rabbit:1);
        float height=WildSize.Centre((int)kind)*(small?WildSize.Kit/WildSize.Rabbit:1);
        float range=(small?.74f:bird?1.34f:deer?.83f:1.06f)*free;
        var next=a.Walk(start,player,range,bird?1.56f:.83f,size,bird);
        float lift=bird?(.75f+.22f*Sin(a.Pulse*3)+.36f*a.Bounce)*(1-.95f*a.Tuck-.86f*a.taste):
            deer?0:a.Skip*(small?.74f:1);
        var dir=a.Facing;
        if(free<.4f && (player-start).sqrMagnitude<25){dir=player-start;dir.y=0;}
        if(dir.sqrMagnitude>.001f)
            tr.rotation=Quaternion.Slerp(tr.rotation,Quaternion.LookRotation(dir),1-Exp(-dt*9));
        tr.position=GiveRoom(site,next,Max(0,free*lift),t,player,guest);
        props.SetVector(AnimalDay.Pose,a.Shape);
        props.SetVector(AnimalDay.Gait,a.Stride(bird));
        if(deer){
            footing[site]=Footing(site);
            props.SetVector("_Floor",footing[site]);
        }
        if(bird){
            props.SetVector(AnimalDay.Gait,a.Stride(false));
            props.SetFloat("_Lift",Clamp01(lift*1.8f));
        }
        a.Ground(Habits,tr,height,size,small?"小雪兔":ShoreVoice.Name(site));
    }
    void Youngsters(Vector3 player){
        var nest=returned[Island];
        var view=nest.GetComponent<Renderer>();
        view.GetPropertyBlock(props);
        for(int i=0;i<3;i++){
            var a=Habits.Get(InkId.Of(InkId.Return,Island,i),AnimalKind.Chick);
            var at=nest.TransformPoint(RelicWork.ChickFoot(Island,i));
            var dir=nest.InverseTransformDirection(a.Aim(at,player,.16f)-at);
            float stir=dir.x*(2+a.Excited)+.08f*Sin(a.Pulse*4)*(1-a.Tuck);
            var lean=new Vector4(stir,a.Bite,a.Tuck,.081f*a.Bounce+.026f*a.Fright);
            props.SetVector(Perch[i],lean);
            a.Reach(at-nest.forward*.037f+Vector3.up*.034f);
            Habits.See(a,at+Vector3.up*.039f,.058f,ChickNames[(Island==3?0:3)+i],-nest.forward);
        }
        view.SetPropertyBlock(props);
        props.Clear();
    }
}
