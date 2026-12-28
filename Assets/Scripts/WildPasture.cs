using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// Forest slots below 0x80000 belong to WoodLife. A clearing in the upper
// half has a permanent address (8 bits per axis and 3 bits for species).
internal sealed class WildPasture {
    internal const float Reach=24;
    const int Pitch=15;
    internal static bool Resident(int id)=>id>>24==InkId.Forest && ((id>>20)&15)<=HiddenCove.Index &&
        (id&0x80000)!=0 && (id&7)<5;
    internal static int Identity(int isle,int x,int z,int seed){
        int kind=(x*2+z+((seed&255)+isle+400))%5;
        return InkId.Of(InkId.Forest,isle,0x80000|((x+128)<<11)|((z+128)<<3)|kind);
    }
    sealed class ResidentView {
        internal Transform body;
        internal int key,kind;
        internal Vector3 home;
    }
    readonly List<ResidentView> models=new List<ResidentView>(18);
    int island=-2,occupancy=-1;
    Vector3 last;
    internal void Withdraw(int id){
        foreach(var v in models)if(v.key==id){
            v.body.gameObject.SetActive(false);v.key=0;
        }
        island=-2;
    }
    ResidentView Show(DewCraft art,int id,Vector3 point){
        ResidentView idle=null;
        foreach(var v in models){
            if(v.key==id)return v;
            if(v.key==0 && v.kind==(id&7))idle=v;
        }
        if(idle==null){
            idle=new ResidentView{body=art.Pet(id&7),kind=id&7};
            models.Add(idle);
        }
        idle.key=id;idle.home=point;idle.body.gameObject.SetActive(true);
        return idle;
    }
    internal static Vector3 Origin(Meadow world,int isle)=>
        isle==HiddenCove.Index?HiddenCove.Spawn:world.chart.Home(isle);
    internal static Vector3 Center(Meadow world,int key){
        int isle=(key>>20)&15,x=((key>>11)&255)-128,z=((key>>3)&255)-128;
        return Origin(world,isle)+new Vector3(x*Pitch,0,z*Pitch);
    }
    internal static bool Locate(Meadow world,int key,out Vector3 point){
        point=default;
        return Resident(key) && Clearing(world,(key>>20)&15,key,Center(world,key),out point);
    }
    static bool Clearing(Meadow world,int isle,int id,Vector3 center,out Vector3 at){
        bool cove=isle==HiddenCove.Index;
        for(int n=0;n<5;n++){
            uint bits=AnimalDay.Mix((uint)id+7919u*(uint)n);
            var q=center+new Vector3(((bits&255)-127.5f)*.045f,0,(((bits>>8)&255)-127.5f)*.045f);
            q.y=cove?HiddenCove.Floor(q):world.chart.islands[isle].Floor(q);
            if(q.y<.15f || world.pools.At(q)!=null)continue;
            if(!Physics.Raycast(q+Vector3.up*1.3f,Vector3.down,out var hit,2.6f,1<<IslandContact.Layer,
                QueryTriggerInteraction.Ignore) || hit.normal.y<.80f || hit.point.y<.16f)continue;
            if(Physics.CheckCapsule(hit.point+Vector3.up*.75f,hit.point+Vector3.up*1.6f,.51f,
                IslandContact.Obstacles,QueryTriggerInteraction.Ignore))continue;
            at=hit.point;return true;
        }
        at=default;return false;
    }
    void Survey(Meadow world,DewCraft art,DewLedger book,Vector3 p,int isle){
        bool changed=island!=isle;
        island=isle;last=p;occupancy=book.nests.Count;
        foreach(var v in models){
            if(v.key==0 || v.key==book.lured)continue;
            if(changed || (v.home-p).sqrMagnitude>36*36 || book.Housed(v.key)){
                v.key=0;v.body.gameObject.SetActive(false);
            }
        }
        if(isle<0)return;
        var origin=Origin(world,isle);
        int cx=RoundToInt((p.x-origin.x)/Pitch),cz=RoundToInt((p.z-origin.z)/Pitch);
        for(int x=cx-2;x<=cx+2;x++)for(int z=cz-2;z<=cz+2;z++){
            if(x< -128 || x>127 || z< -128 || z>127)continue;
            int id=Identity(isle,x,z,book.inkSeed);
            if(id==book.lured || book.Housed(id))continue;
            bool live=false;
            foreach(var v in models)if(v.key==id){live=true;break;}
            if(live)continue;
            var center=origin+new Vector3(x*Pitch,0,z*Pitch);
            if(Clearing(world,isle,id,center,out var point) && (point-p).sqrMagnitude<=31*31)
                Show(art,id,point);
        }
    }
    internal void Step(Meadow world,DewCraft art,DewLedger book,AnimalDays life,int isle,bool onLand){
        var p=life.Player;
        if(island!=isle || occupancy!=book.nests.Count || (last-p).sqrMagnitude>=16)
            Survey(world,art,book,p,isle);
        var trail=p;
        if(book.lured!=0 && onLand){
            float floor=IslandContact.Surface(p);
            if(Abs(floor-p.y)<2)trail.y=floor;
            Show(art,book.lured,trail);
        }
        foreach(var v in models){
            if(v.key==0)continue;
            bool follows=v.key==book.lured;
            if(follows && !onLand){v.body.gameObject.SetActive(false);continue;}
            if(!v.body.gameObject.activeSelf)v.body.gameObject.SetActive(true);
            var day=life.Get(v.key,(AnimalKind)v.kind);
            var anchor=follows?day.Trail(trail):v.home;
            day.AtHome(life,v.body,anchor,follows?1.32f:2.6f,DewLedger.Animals[v.kind],true);
        }
    }
    internal int Closest(DewLedger book,Vector3 p,int kind,out float distance,out bool ink){
        distance=Reach;ink=false;
        int best=0;
        foreach(var v in models){
            if(v.kind!=kind || v.key==0 || !v.body.gameObject.activeSelf || book.Housed(v.key))continue;
            float d=(v.body.position-p).magnitude;
            if(d>distance)continue;
            if(book.StainOf(v.key)>=0){ink=true;continue;}
            best=v.key;distance=d;
        }
        return best;
    }
    internal void SeekInk(InkSearch search){
        foreach(var v in models)if(v.key!=0)
            search.Offer(v.body,DewLedger.Animals[v.kind],v.key,WildSize.Centre(v.kind),
                WildSize.Grip(WildSize.Radius(v.kind)));
    }
}

internal sealed partial class AnimalDay {
    // Keep the first target within walking range, even when called from
    // across the clearing. Rejoin after a crossing or a long flight.
    internal Vector3 Trail(Vector3 p){
        if(lastWalk!=frame-1 || (foot-p).sqrMagnitude>35*35)return p;
        var q=Vector3.MoveTowards(foot,p,3.4f);
        if(q==p)return q;
        float h=IslandContact.Surface(q,1.4f);
        if(h>.1f && Abs(h-q.y)<1.6f)q.y=h;
        return q;
    }
}

internal sealed partial class AnimalDays {
    internal readonly WildPasture pasture=new WildPasture();
}
