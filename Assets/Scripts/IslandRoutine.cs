using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class IslandFolk {
    sealed class Outing {
        internal Vector3 door,stop,gaze;
        internal float pause;
        internal bool back,going;
    }
    readonly Outing[] errands=new Outing[7];

    // Choose a short, clear stretch of the same bank as the workshop.
    // Both the hem and the extended hand need room during a half turn.
    static Outing FindWalk(Meadow world,ShoreKin kin,int island,Vector3 door,Vector3 facing,Vector3 table){
        var journey=new Outing{door=door,stop=door,gaze=facing,pause=5.8f+island*.51f};
        bool bank=island==HiddenCove.Index;
        var origin=bank?HiddenCove.Spawn:world.chart.Home(island);
        var route=world.trees.paths.Route(island);
        var ground=bank?HiddenCove.Name:"Field"+island;
        var pointOfInterest=kin.Sites[ShoreVisit.Heart(island)];
        if(bank)pointOfInterest=HiddenCove.Center;
        else if(island==2 || island==3 || island==5){
            float best=float.PositiveInfinity;
            foreach(var lake in world.pools.all){
                if(lake.isle!=island || lake.stream)continue;
                var shore=new Vector3(lake.x,lake.level,lake.z);
                float distance=Horizontal(door,shore);
                if(distance>=best)continue;
                pointOfInterest=shore;
                best=distance;
            }
        }
        float top=float.NegativeInfinity;
        for(int j=0;j<18;j++){
            var dir=Quaternion.Euler(0,(j%2==1?-1:1)*((j+1)/2)*20,0)*facing;
            for(int k=1;k<=7;k++){
                var p=door+dir*(k*.312f);
                if(!Physics.Raycast(p+Vector3.up*1.72f,Vector3.down,out var hit,3.46f,1<<IslandContact.Layer,
                         QueryTriggerInteraction.Ignore) || hit.collider.name!=ground || hit.normal.y<.955f)break;
                p=hit.point;
                if(world.pools.At(p)!=null || island==1 && WetPaper(world,p) || route.Wear(p)>.54f ||
                        Horizontal(p,origin)<12.6f || Abs(p.y-door.y)>.47f)break;
                bool free=true;
                foreach(var site in kin.Sites)if(Horizontal(site,p)<21){free=false;break;}
                if(!free)break;
                if(island!=0 && island!=2 && Horizontal(table,p)<(island==1 || island==6?2.76f:2.13f))break;
                var up=Vector3.up;
                if(Physics.CheckCapsule(p+up*1.084f,p+up*1.873f,.941f,IslandContact.Obstacles,
                    QueryTriggerInteraction.Ignore))break;
                float height=0;
                for(int n=0;n<6;n++){
                    var q=p+ForestMesh.Rad(n*PI/3)*.31f;
                    height=Max(height,Abs(IslandContact.Surface(q,.42f)-p.y));
                }
                if(height>.073f)break;
                if(k<4)continue;
                var watch=Toward(p,pointOfInterest);
                float weight=k*.226f+.45f*Vector3.Dot(watch,dir)+(.12f-Abs(Vector3.Dot(dir,facing))*.18f)-height*3;
                if(weight<=top)continue;
                top=weight;
                journey.stop=p;
                journey.gaze=watch.sqrMagnitude>.8f?watch:facing;
            }
        }
        return journey;
    }

    void Routine(Vector3 visitor,bool notice,bool available,float dt,Vector3? friend){
        var route=errands[Index];
        var at=Actor.Foot;
        float space=Horizontal(visitor,at);
        if(friend.HasValue)space=Min(space,Horizontal(friend.Value,at));
        bool working=available && !Speaking && space>5.72f*5.72f;
        var point=route.back?route.door:route.stop;
        float speed=0;
        var aim=notice?Toward(at,visitor):route.back?route.gaze:facing[Index];
        if(working && Horizontal(route.stop,route.door)>.75f){
            if(!route.going){
                route.pause-=dt;
                if(route.pause<=0)route.going=true;
            }
            if(route.going){
                if(Horizontal(point,at)>.0001f){
                    aim=Toward(at,point);
                    if(Vector3.Dot(aim,Actor.Forward)>.965f)
                        speed=Index==5?.663f:Index==2?.756f:Index==3?1.026f:.889f;
                }else{
                    route.going=false;
                    route.back=!route.back;
                    route.pause=route.back?5.6f+.36f*Index:14.18f+1.29f*Index;
                    aim=route.back?route.gaze:facing[Index];
                }
            }
        }
        // Once someone reaches the stall we leave both the player and
        // their companion an open approach. Resume the errand after they go.
        if(space<=3.39f || Speaking || !available || aim.sqrMagnitude<.81f)aim=Actor.Forward;
        Actor.Advance(aim,point,speed,dt);
        var foot=Actor.Foot;
        Shader.SetGlobalVector(Steps,new Vector4(foot.x,foot.y,foot.z,1));
    }
}

internal sealed partial class Islander {
    internal void Advance(Vector3 aim,Vector3 goal,float pace,float dt){
        if(dt<=0)return;
        if(pace>0){
            var at=Vector3.MoveTowards(basePoint,goal,dt*pace);
            at.y=IslandContact.Surface(at,.621f);
            if(Abs(at.y-basePoint.y)<.215f)basePoint=at;
        }
        if(pace>0 || Vector3.Dot(Forward,aim)<.9997f)FaceTo(aim,dt);
        Gait(dt,goal,aim,pace);
    }
}
