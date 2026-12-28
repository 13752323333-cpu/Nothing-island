using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Feature=WildAtlas.Feature;

// The interaction map uses the actual foundations, including each outlying
// island's scale. Doorways, standing room and the object itself are distinct.
internal sealed partial class HearthMap : System.IDisposable {
    internal enum Use {
        Enter,Leave,Up,Down,Sit,Read,Tea,Chimes,Stoke,Look,Grind,Weave,Write,
        Rig,Play,Light,Print,Chart,Clay,Birds,Honey,Row,Kite
    }
    internal sealed class Spot {
        internal House house;
        internal Use use;
        internal string verb;
        internal Vector3 at,mark,goal,front;
        internal int volume=-1;
        internal float radius;
        internal Ladder ladder;
        internal Transform swing,piece;
        internal bool Stairs=>ladder!=null;
        internal bool Passage=>use==Use.Enter || use==Use.Leave;
        internal bool Sitting=>use==Use.Sit || use==Use.Row;
        internal bool Reading=>use==Use.Read;
        internal bool Lens=>use==Use.Look;
    }
    internal sealed class House {
        internal readonly string name;
        internal readonly Transform origin;
        internal readonly List<Spot> items=new List<Spot>(8);
        internal readonly WildPlaces.Scene wild;
        internal int shelter=-1;
        internal Transform[] doors;
        internal float swing;
        internal Quaternion heading;
        internal Vector3 center;
        internal float reach;
        internal bool landmark;
        internal House(string title,Transform anchor,float near,WildPlaces.Scene scene){
            name=title;origin=anchor;center=anchor.position;heading=anchor.rotation;reach=near*near;wild=scene;landmark=near>7;
        }
        internal Vector3 At(Vector3 q)=>origin.TransformPoint(q);
        internal Spot Place(Use verb,string label,Vector3 feet,Vector3 mark,float reach=1.65f,int volume=-1){
            var s=new Spot{house=this,use=verb,verb=label,at=At(feet),mark=At(mark),radius=reach,volume=volume};
            s.goal=s.at;
            s.front=Vector3.ProjectOnPlane(s.mark-s.at,Y).normalized;
            if(s.front.sqrMagnitude<.5f)s.front=origin.forward;
            items.Add(s);
            return s;
        }
        internal Spot Bench(Vector3 hip,Vector3 outward,float deck,int volume=-1,string label="坐上长凳"){
            var s=Place(Use.Sit,label,new Vector3(hip.x,deck,hip.z)+outward*1.12f,hip,1.28f,volume);
            s.front=origin.TransformDirection(outward);
            return s;
        }
        internal void Door(Vector3 outside,Vector3 inside,string label){
            var mark=(inside+outside)*.5f+Y*1.28f;
            var a=Place(Use.Enter,label,outside,mark,1.8f);a.goal=At(inside);
            var b=Place(Use.Leave,"走出去",inside,mark,1.56f);b.goal=a.at;
        }
    }
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    static readonly string[] shelters={"守苔小屋","白桦装帧屋","听风长廊","绯雨茶亭","木匠小屋","月台栈桥"};
    internal readonly List<House> houses=new List<House>();
    readonly Material wood;
    internal HearthMap(Meadow world,bool residential=true){
        wood=world.trees.wood;
        for(int id=0;id<6;id++)Shelter(world.stories.shelters.Anchor(id),id);
        world.wild.OpenAisles();
        world.wild.VisitBuildings(this);
        RestoreCrafts();
        foreach(var dock in world.wild.ports.docks)Cabin(dock.filter.transform);
        if(residential)BuildAddresses(world.chart);
        Physics.SyncTransforms();
        foreach(var h in houses)if(h.wild!=null && !h.wild.Large){
            foreach(var spot in h.items)FitPath(spot,world.canopy);
            if(h.items[0].Passage){
                var a=h.items[0];var b=h.items[1];
                a.goal=b.at;b.goal=a.at;
            }
        }
    }
    // Small camps and arches sit on sloping ground. Resolve an approach
    // on real soil beside the prop, allowing room to step away from it.
    static void FitPath(Spot s,BranchFlight branches){
        var root=s.house.origin;
        var desired=s.at;
        Vector3 best=desired;
        float cost=100;
        for(int i=0;i<=36;i++){
            var q=desired;
            if(i>0){
                float a=(i-1)*PI/6;
                var offset=ForestMesh.Rad(a)*(.43f*(1+(i-1)/12));
                if(s.Passage)offset.x*=.41f;
                q+=root.rotation*offset;
            }
            float y=IslandContact.Surface(q,1.15f);
            if(Abs(y-desired.y)>1.4f)continue;
            q.y=y;
            if(Physics.CheckCapsule(q+Y*.649f,q+Y*1.474f,.508f,IslandContact.Obstacles,QueryTriggerInteraction.Ignore))continue;
            float weight=(q-desired).sqrMagnitude;
            if(branches!=null && (branches.OpenStart(q+Y*.046f)-q).sqrMagnitude>.18f)weight+=4;
            if(weight>=cost)continue;
            cost=weight;best=q;
            if(cost<.196f)break;
        }
        s.at=best;
    }
    House Add(string name,Transform origin,float reach,WildPlaces.Scene scene=null){
        var h=new House(name,origin,reach,scene);
        houses.Add(h);
        return h;
    }
    void Shelter(Transform t,int id){
        var h=Add(shelters[id],t,11);
        h.shelter=id;
        if(id==5){
            h.Door(V(0,0,-5.14f),V(0,0,-2.16f),"踏上栈桥");
            h.Place(Use.Chimes,"轻叩瓷铃",V(.57f,0,-2.1f),V(1.33f,2.5f,-2.1f));
            h.Place(Use.Rig,"收起缆绳",V(-.21f,0,2.57f),V(-1.09f,.58f,2.74f));
            h.Bench(V(0,.01f,4.69f),Z,0,5,"坐在栈桥边").at=h.At(V(0,0,3.83f));
            return;
        }
        bool pavilion=id==2 || id==3;
        h.Door(V(0,0,-2.93f),V(0,0,-.63f),pavilion?"走进亭中":"推门进屋");
        if(!pavilion)MakeDoors(h,id);
        for(int side=-1;side<=1;side+=2){
            float x=pavilion?id==2?1.58f:2.12f:1.936f;
            var seat=V(side*x,pavilion?.575f:.791f,.2f);
            h.Bench(seat,-side*X,0,id,pavilion?"倚栏坐下":"坐到窗边");
        }
        if(id==0 || id==1){
            h.Place(Use.Read,id==0?"翻开守苔日记":"读装帧师的书",V(-.28f,0,.43f),V(-.51f,1,1.49f),1.53f,id);
            if(id==1)h.Place(Use.Read,"从架上取书",V(.36f,0,.52f),V(.64f,1.72f,1.69f),1.38f,6);
        }
        if(id==2){
            h.Place(Use.Chimes,"拨响五枚风铃",V(0,0,-1.38f),V(0,2.73f,-1.98f),1.59f);
        }else{
            h.Place(Use.Tea,"斟一杯茶",V(.3f,0,.39f),V(.44f,1.02f,1.45f),1.34f);
        }
        if(id==4)h.Place(Use.Stoke,"添柴暖手",V(.94f,0,.36f),V(1.62f,.74f,1.01f),1.35f);
        if(!pavilion)Loft(h,V(4.34f,3.49f,.1f),-Z,id);
    }
    internal void Wayside(WildPlaces.Scene scene){
        if(scene.post>=0){Outer(scene);return;}
        var t=scene.filter.transform;
        if(scene.Large){Refuge(Add(scene.Name,t,13,scene),scene.stop.island);return;}
        var kind=scene.stop.feature;
        if(kind==Feature.Ledge){
            Add(scene.Name,t,5,scene).Bench(V(-.12f,.389f,.207f),Z,0,-1,"坐上苔石");
            return;
        }
        if(kind==Feature.Tea){
            var h=Add(scene.Name,t,6,scene);
            h.Place(Use.Tea,"煮茶歇脚",V(.38f,0,1.97f),V(.53f,.55f,.66f),1.87f);
            h.Place(Use.Read,"借阅篷里的书",V(-.39f,0,1.95f),V(.48f,.82f,-.25f),1.8f,14+scene.stop.island%3);
            h.Bench(V(-.221f,.28f,1.016f),Z,0,-1,"坐进茶篷");
            return;
        }
        Use use;
        string name;
        switch(kind){
            case Feature.Apiary:use=Use.Honey;name="轻收蜂蜜";break;
            case Feature.Birdhouse:use=Use.Birds;name="添一把谷子";break;
            case Feature.Pipes:case Feature.Conch:use=Use.Play;name=kind==Feature.Conch?"听潮音":"试奏风琴";break;
            case Feature.Kites:use=Use.Kite;name="轻拽风筝线";break;
            case Feature.Tidal:use=Use.Row;name="坐进木舟";break;
            case Feature.Dial:use=Use.Chart;name="读日影";break;
            case Feature.Arch:use=Use.Enter;name="穿过石拱";break;
            case Feature.StoneGate:use=Use.Enter;name="穿过花门";break;
            default:return;
        }
        var site=Add(scene.Name,t,6,scene);
        if(kind==Feature.StoneGate || kind==Feature.Arch)site.Door(Z*1.58f,-Z*1.58f,name);
        else if(kind==Feature.Tidal){
            // Leave the coil on the other thwart free. Step over the
            // gunwale from the shore and sit facing the open bow.
            var seat=site.Place(use,name,V(-.84f,0,1.62f),V(-.914f,.459f,.048f),1.94f);
            seat.front=-t.right;
        }
        else site.Place(use,name,Z*1.62f,Y*1.01f,2.04f);
    }
    void Refuge(House h,int id){
        h.Door(V(0,.12f,2.96f),V(0,.28f,id==1?-.32f:.49f),id==4?"走到台下":"走进"+h.name);
        switch(id){
            case 0:
                h.Place(Use.Read,"读桌上摊开的书",V(0,.28f,-.07f),V(0,1.29f,-1.29f),1.73f,7);
                for(int s=-1;s<=1;s+=2)
                    h.Place(Use.Read,s<0?"翻阅左侧书架":"翻阅右侧书架",V(s*1.22f,.28f,.39f),
                        V(s*2.13f,1.7f,.29f),1.67f,s<0?8:9);
                break;
            case 1:
                h.Place(Use.Grind,"摇磨碾麦",V(0,.3f,-.51f),V(0,1,-1.34f),1.58f);
                break;
            case 2:
                h.Place(Use.Weave,"穿梭织锦",V(0,.28f,.18f),V(0,1.41f,-.92f),1.89f);
                break;
            case 3:
                h.Place(Use.Read,"读檐下的信",V(-.51f,.28f,.17f),V(-.56f,1.01f,-1.24f),1.68f,10);
                h.Place(Use.Write,"写一张风笺",V(.51f,.28f,.17f),V(.46f,1.18f,-1.22f),1.67f);
                break;
            case 4:
                Tower(h);
                h.Place(Use.Look,"用望远镜看远岛",V(.11f,7.6f,.02f),V(.39f,9.14f,1.04f),1.9f);
                h.Bench(V(-.347f,8.287f,-.477f),-Z,7.6f,11,"坐上观星凳");
                break;
            case 5:
                h.Place(Use.Rig,"拉紧桅索",V(-.5f,.28f,-.63f),V(-.58f,1.38f,-1.77f),1.96f);
                h.Place(Use.Read,"读航海日志",V(.78f,.28f,.22f),V(1.91f,1.14f,-.17f),1.56f,12);
                break;
            case 6:
                h.Place(Use.Play,"奏响螺声剧场",V(0,.28f,.12f),V(0,1.13f,-1.35f),2.17f);
                h.Bench(V(1.63f,.31f,2.58f),Z,.27f,13,"坐在台沿听潮").at=h.At(V(1.64f,.28f,1.67f));
                break;
        }
    }
    void Cabin(Transform deck){
        var h=Add(deck.name,deck,12);
        const float aft=-3.96f;
        h.Door(Z*(aft+4.14f),Z*(aft+1.55f),"走进茶舱");
        for(int s=-1;s<=1;s+=2){
            for(int j=-1;j<=1;j+=2)
                h.Bench(V(2.08f*s,.514f,aft+1.34f*j),-X*s,0,12,"在舷窗边坐下");
            h.Place(Use.Tea,"沏一盏船茶",V(.99f*s,0,aft),V(1.96f*s,.89f,aft),1.54f);
        }
        h.Place(Use.Look,"在船首眺望",Z*6.9f,V(0,1.44f,8.16f),1.47f);
    }
    void Outer(WildPlaces.Scene s){
        int i=s.post;
        var h=Add(s.Name,s.filter.transform,13,s);
        h.Place(Use.Read,"读信箱里的手札",V(0,0,2.53f),V(0,1.1f,1.75f),1.91f,17+i);
        switch(i%6){
            case 0:
                Loft(h,V(2.43f,4.39f+i/6*.671f,-.45f),X,i);
                h.Place(Use.Light,"校准灯塔",V(2.34f,4.39f+i/6*.671f,-.45f),V(.73f,5.2f+i/6*.671f,-.45f),1.57f).at=h.items[2].at;
                break;
            case 1:
                Loft(h,V(-.78f,3.7f+i/6*.41f,-1.94f),-Z,i);
                h.Place(Use.Rig,"系紧风帆",V(-.78f,3.7f+i/6*.41f,-1.89f),V(-.78f,4.29f+i/6*.41f,-.31f),1.71f);
                break;
            case 2:
                h.Place(Use.Print,"印一方花布",V(-1.03f,0,1.15f),V(-.59f,1.06f,.13f),2.17f);
                break;
            case 3:
                h.Place(Use.Chart,"拨动星盘",V(1.21f,0,.33f),V(.26f,2.61f,-.55f),2.34f);
                break;
            case 4:
                h.Place(Use.Clay,"上釉开窑",V(.97f,0,.95f),V(.86f,1.12f,.16f),2.33f);
                break;
            default:
                Loft(h,V(0,3.57f+i/6*.313f,-2.66f),-Z,i);
                h.Place(Use.Birds,"为候鸟添食",V(0,3.57f+i/6*.313f,-2.6f),V(0,4.1f+i/6*.313f,-1.19f),1.68f);
                break;
        }
    }
}

// Include the tea awnings and working structures on remote shores as well
// as those on the main trails. No scene name or proximity search at startup.
internal sealed partial class WildPlaces {
    // Some trees (notably the willows on Hidden Cove) are installed after
    // the atlas. Turn the entrance towards open ground before registering
    // a visit. Keep the existing landmark, tree, collision and guide aligned.
    internal void OpenAisles(){
        Physics.SyncTransforms();
        var hits=new Collider[12];
        for(int id=0;id<areas.Length;id++){
            var region=atlas.regions[id];
            for(int j=0;j<areas[id].Length;j++){
                var scene=areas[id][j];var stop=scene.stop;
                bool gate=stop.feature==Feature.StoneGate || stop.feature==Feature.Arch;
                if(!gate && stop.feature!=Feature.Tea)continue;
                bool Clear(Vector3 at,Quaternion turn){
                    for(int k=gate?-4:1;k<=4;k++){
                        var floor=at+turn*Vector3.forward*(k*.582f*stop.size);
                        floor.y=region.Surface(floor);
                        if(Abs(floor.y-at.y)>1.16f || region.Wet(floor))return false;
                        int count=Physics.OverlapCapsuleNonAlloc(floor+Vector3.up*.81f,
                            floor+Vector3.up*1.54f,.682f,hits,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore);
                        for(int n=0;n<count;n++)if(hits[n]!=scene.solid)return false;
                    }
                    return true;
                }
                if(Clear(scene.where,stop.rotation))continue;
                bool done=false;
                for(int shift=0;shift<=3 && !done;shift++)for(int k=0;k<12;k++){
                    float angle=((k+1)/2)*(k%2==0?-30:30);
                    var turn=stop.rotation*Quaternion.Euler(0,angle,0);
                    // The clear portion of a slope can run across the
                    // original path rather than along the new opening.
                    var q=stop.point+stop.rotation*Vector3.forward*(shift*.86f);
                    q.y=region.Surface(q);
                    if(region.Edge(q)<3 || region.Wet(q) || Abs(q.y-stop.point.y)>.71f || !Clear(q,turn))continue;
                    scene.where=q;
                    scene.stop=region.sites[j]=new WildAtlas.Stop(q,turn,stop.feature,id,stop.seed,stop.size);
                    scene.filter.transform.SetPositionAndRotation(q,turn);
                    done=true;break;
                }
            }
        }
        Physics.SyncTransforms();
    }
    internal void VisitBuildings(HearthMap map){
        foreach(var region in all)foreach(var scene in region)map.Wayside(scene);
    }
}
