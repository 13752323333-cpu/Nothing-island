using UnityEngine;

// A firefly shares a drawn mesh with its neighbours. Only the selected
// light needs an anchor, discarded when its rolling grid cell is recycled.
internal sealed class InkGlimmer {
    int seen;
    internal Vector3 At {get;private set;}
    internal bool Live=>seen>0 && seen>=Time.frameCount-1;
    internal void Move(Vector3 at,int frame){At=at;seen=frame;}
}

// Query the populations already drawn by each island. Stable keys survive
// a new body on the next visit, while the live references below never save.
internal interface IInkPopulation {
    bool Owns(int key,Transform body);
}
internal readonly struct InkHost {
    internal readonly Transform Body;
    internal readonly object Identity;
    internal readonly string Name;
    internal readonly float Height,Radius;
    readonly Vector3 perch;
    internal readonly int Key,Mood;
    internal InkHost(Transform body,string name,int key,float height,float radius,object identity=null,int mood=-1,Vector3 perch=default){
        Body=body;Name=name;Key=key;Height=height;Radius=radius;Identity=identity??body;Mood=mood;
        this.perch=perch;
    }
    internal InkHost(InkGlimmer fly,int key,int mood):this(null,"萤火虫",key,0,.28f,fly,mood){}
    internal bool Live=>Identity is InkGlimmer fly?fly.Live:Body && Body.gameObject.activeInHierarchy &&
        (!(Identity is IInkPopulation pool) || pool.Owns(Key,Body));
    internal Vector3 Point=>Identity is InkGlimmer fly?fly.At:
        (perch==Vector3.zero?Body.position:Body.TransformPoint(perch))+Vector3.up*Height;
}
internal sealed class InkSearch {
    internal const float Reach=26,Alarm=8;
    // Threat is independent of aim. A close animal behind the player still
    // notices them, while a ranged opening follows the camera.
    internal InkHost Threat {get;private set;}
    internal InkHost Aim {get;private set;}
    float near,centered;
    internal InkHost Pick {get;private set;}
    internal InkHost Trail {get;private set;}
    internal bool Present {get;private set;}
    // This limits the cost of extra wisps, never the number of animals.
    internal readonly InkHost[] Nearby=new InkHost[6];
    internal int Count {get;private set;}
    DewLedger life;
    InkHost prior;
    Vector3 eye,gaze;
    float best,range,closest;
    bool manual;
    internal void Begin(DewLedger ledger,Vector3 player,Vector3 forward,bool focus,InkHost current,bool closeOnly=false){
        life=ledger;eye=player+Vector3.up;gaze=forward;manual=focus;prior=current;
        best=float.MinValue;closest=float.MaxValue;range=closeOnly?Alarm:focus?Reach:20;Pick=Trail=Aim=Threat=default;Present=false;
        near=Alarm*Alarm;centered=float.MinValue;
        bestGap=0;Candidate=0;
        if(Count>0)System.Array.Clear(Nearby,0,Count);
        Count=0;
    }
    // Survey only when establishing a new wave. An accessible wildlife
    // host may fill its island's place instead of a shore resident.
    internal int Candidate {get;private set;}
    float bestGap;
    internal void BeginSurvey(){Candidate=0;bestGap=32*32;}
    internal void Offer(Transform tr,string name,int key,float height=0,float radius=.5f,object identity=null,Vector3 perch=default){
        if(!tr || !tr.gameObject.activeInHierarchy)return;
        var delta=tr.position+Vector3.up*height-eye;
        if((key>>24)!=InkId.Shore && delta.sqrMagnitude>48*48)return;
        if(bestGap>0){
            float gap=delta.sqrMagnitude;
            if(gap>10*10 && gap<bestGap && key>>24!=InkId.Shore && DewLedger.PersistentHost(key) &&
               !Physics.Linecast(eye,eye+delta,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore)){
                Candidate=key;bestGap=gap;
            }
            return;
        }
        int mood=life.StainOf(key);
        if(mood>=0)Consider(new InkHost(tr,name,key,height,radius,identity,mood,perch));
    }
    internal void Light(ref InkGlimmer fly,int key,Vector3 point,int frame){
        if(bestGap>0)return;
        var d=point-eye;
        if(d.sqrMagnitude<1 || d.sqrMagnitude>11*11)return;
        int mood=life.StainOf(key);
        if(mood<0)return;
        fly??=new InkGlimmer();fly.Move(point,frame);
        Consider(new InkHost(fly,key,mood));
    }
    void Consider(InkHost host){
        var d=host.Point-eye;
        bool fly=host.Identity is InkGlimmer;
        float gap=d.sqrMagnitude;
        if(gap<closest){Trail=host;closest=gap;}
        bool same=host.Key==prior.Key && host.Body==prior.Body && ReferenceEquals(prior.Identity,host.Identity);
        if(gap>range*range && (!same || gap>Reach*Reach))return;
        if(Count<Nearby.Length)Nearby[Count++]=host;
        // Probe above the animal so low plants and shallow water do not mask
        // the ink. A wall blocks casting but still allows directional hints.
        Vector3 top=host.Point+Vector3.up*(fly?.12f:host.Radius+.48f);
        if(Physics.Linecast(eye,top,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore) ||
           Physics.Linecast(top,eye,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore))return;
        if(same)Present=true;
        if(gap<=near){Threat=host;near=gap;}
        float alignment=Vector3.Dot(gaze,d.normalized);
        if(alignment>.86f || gap<2.5f*2.5f && alignment>=0){
            float rank=alignment*26-d.magnitude*.28f;
            if(rank>centered){centered=rank;Aim=host;}
        }
        float weight=Vector3.Dot(gaze,d.normalized)*(manual?14:5)-d.magnitude*.52f-(fly?12:0);
        if(weight<=best)return;
        best=weight;Pick=host;
    }
}

public sealed partial class Meadow {
    internal void SeekFirefly(InkSearch search)=>life.SeekFirefly(search);
    internal void SeekInk(InkSearch search){
        life.SeekInk(search);
        for(int i=0;i<birds.Length;i++)search.Offer(birds[i]?.root,"雨燕",InkId.Of(InkId.Flight,0,i),0,.23f);
    }
}
public sealed partial class WoodLife : IInkPopulation {
    bool IInkPopulation.Owns(int key,Transform body){
        int slot=key&0xfffff;
        return slot<animals.Count && animals[slot].visible && animals[slot].body?.root==body;
    }
    internal void SeekFirefly(InkSearch search){
        int frame=Time.frameCount;
        for(int i=0;i<swarm.Length;i++){
            ref var f=ref swarm[i];
            if(f.seen>0 && f.seen>=frame-1)
                search.Light(ref f.link,InkId.Firefly(f.island-1,f.x,f.z),f.lit,f.seen);
        }
    }
    static readonly string[] InkNames={"苔蛙","刺猬","露蜗牛","雨燕"};
    internal void SeekInk(InkSearch search){
        // The same pooled body can be reissued at another nest. The animal,
        // not its borrowed mesh, owns the outstanding invitation.
        for(int i=0;i<animals.Count;i++){
            var a=animals[i];
            if(a.visible && a.body!=null)
                search.Offer(a.body.root,InkNames[a.kind],InkId.Of(InkId.Forest,a.isle,i),
                    WildSize.ForestCentre(a.kind,a.body.root.localScale.x),
                    WildSize.Grip(WildSize.ForestRadius(a.kind,a.body.root.localScale.x)),this);
        }
    }
}
internal sealed partial class ShoreKin {
    static readonly string[] ChickNames={"青羽雏鸟","桃羽雏鸟","蓝羽雏鸟","蓝羽雏鸟","青羽雏鸟","枫羽雏鸟"};
    internal bool CanHost(int site)=>Island>=0 && Living(site);
    internal InkHost Witness(int site)=>new InkHost(models[site],ShoreVoice.Name(site),
        InkId.Of(InkId.Shore,Island,site/3),WildSize.Centre(site==3?3:site==6?1:0),
        WildSize.Grip(WildSize.Radius(site==3?3:site==6?1:0)));
    internal void SeekInk(InkSearch search){
        if(Island<0)return;
        for(int i=0;i<9;i+=3){
            if(!Living(i))continue;
            var resident=Witness(i);
            search.Offer(resident.Body,resident.Name,resident.Key,resident.Height,resident.Radius);
        }
        if(HasVisit(0)){
            float growth=WildSize.Kit/WildSize.Rabbit;
            search.Offer(returned[0],"小雪兔",InkId.Of(InkId.Return,0,0),
                WildSize.Centre(0)*growth,WildSize.Grip(WildSize.Radius(0)*growth));
        }
        // Three chicks share each baked mesh. Reuse their exact perches
        // but give each chick its own saved state, independent of its nest.
        if((Island==3 || Island==5) && HasVisit(Island)){
            for(int i=0;i<3;i++)
                search.Offer(returned[Island],ChickNames[(Island==3?0:3)+i],
                    InkId.Of(InkId.Return,Island,i),.039f,.115f,perch:RelicWork.ChickFoot(Island,i));
        }
    }
}
public sealed partial class DeepSea {
    internal void SeekInk(InkSearch search){
        if(!Active)return;
        for(int j=0;j<animals.Length;j++){
            bool fry=j>=26 || isle==TideMoment.Whale && j>0;
            bool adult=!fry && isle==TideMoment.Whale;
            search.Offer(animals[j],fry?"引路鱼":Fauna[isle],InkId.Of(InkId.Ocean,isle,j),adult?1.3f:0,adult?2.48f:fry?.35f:.77f);
        }
        for(int i=0;i<residents.Length;i++)search.Offer(residents[i],Neighbors[isle],InkId.Of(InkId.Ocean,isle,256+i),0,.68f);
        search.Offer(companion,"小星纹鲸",InkId.Of(InkId.Ocean,isle,512),.68f,1.35f);
    }
}
public sealed partial class TideGardens {
    internal void SeekInk(InkSearch search){
        for(int i=0;i<beds.Length;i++){
            var bed=beds[i];
            if(bed!=null && bed.root.gameObject.activeInHierarchy)bed.SeekInk(search,i);
        }
    }
    sealed partial class Bed {
        internal void SeekInk(InkSearch search,int slot){
            for(int j=0;j<shoal.Length;j++)
                search.Offer(shoal[j],!l.shallow && id==5 && j>=10?"星水母":"流光鱼",InkId.Of(InkId.Pool,id,slot*64+j),0,.38f);
        }
    }
}
public sealed partial class WindGarden {
    internal void SeekInk(InkSearch search){
        for(int i=0;i<school.Length;i++)search.Offer(school[i],"云鳐",InkId.Of(InkId.Ray,0,i),.43f,1.65f);
    }
}
internal sealed partial class SkyShoal : IInkPopulation {
    bool IInkPopulation.Owns(int key,Transform body){
        int slot=key&127,route=(key&0xfffff)>>7;
        foreach(var family in active)if(family.route==route && slot<family.fish.Length){
            var koi=family.fish[slot];
            return koi.body==body && koi.view.enabled && body.localScale.x>.08f;
        }
        return false;
    }
    internal void SeekInk(InkSearch search){
        foreach(var family in active){
            if(family.route<0)continue;
            for(int i=0;i<family.fish.Length;i++){
                var koi=family.fish[i];
                if(koi.view.enabled && koi.body.localScale.x>.08f)
                    search.Offer(koi.body,"云锦鲤",InkId.Of(InkId.Koi,0,family.route*128+i),.16f,.71f,this);
            }
        }
    }
}
internal sealed partial class DewCraft {
    internal void SeekInk(InkSearch search){
        for(int i=0;i<visitors.Length;i++)search.Offer(visitors[i],DewLedger.Animals[i],InkId.Of(InkId.Buddy,0,i),
            WildSize.Centre(i),WildSize.Grip(WildSize.Radius(i)));
    }
}
public sealed partial class IslandGame {
    readonly InkSearch inkSearch=new InkSearch();
    readonly InkSearch inkAlarm=new InkSearch();
    void FindInk(bool focus,InkSearch close=null){
        var inkSearch=close??this.inkSearch;
        inkSearch.Begin(dew,p,view.transform.forward,focus,close==null?wash.Host:default,close!=null);
        if(dew.inkLives.Count>0)SurveyInk(inkSearch);
    }
    void SurveyInk(InkSearch inkSearch){
        if(deep.Active)deep.SeekInk(inkSearch);
        else{
            plots?.SeekInk(inkSearch);
            wildlife?.pasture.SeekInk(inkSearch);
            if(p.y<95){
                meadow.SeekInk(inkSearch);
                kin.SeekInk(inkSearch);
                reefs.SeekInk(inkSearch);
                craft.SeekInk(inkSearch);
                if(returnedTo==3 && keepsake && keepsake.childCount>0)
                    inkSearch.Offer(keepsake.GetChild(keepsake.childCount-1),"青羽雀",InkId.Of(InkId.Return,3,3),
                        WildSize.Centre(3),WildSize.Grip(WildSize.Radius(3)));
            }
            if(p.y>45)meadow.wild.ports.shoal.SeekInk(inkSearch);
            if(p.y>90)winds.SeekInk(inkSearch);
        }
        if(buddy && petId>=0)inkSearch.Offer(buddy,DewLedger.Animals[petId],InkId.Of(InkId.Buddy,0,petId),
            WildSize.Centre(petId),WildSize.Grip(WildSize.Radius(petId)));
        if(vista && (vistaId==2 || vistaId==5))
            for(int i=0;i<vista.childCount;i++)inkSearch.Offer(vista.GetChild(i),vistaId==2?"云鳐":"小鲸",InkId.Of(InkId.Event,vistaId,i),0,1.22f);
        if(!deep.Active && p.y<45)meadow.SeekFirefly(inkSearch);
    }
}
