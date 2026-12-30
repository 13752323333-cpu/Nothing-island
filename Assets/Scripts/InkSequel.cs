using UnityEngine;
using static UnityEngine.Mathf;
using static InkSigns;

// Duration follows the traveller across the first step into combat.
// The bamboo intercepts only a thorn that would actually wound them.
internal struct InkBlessings {
    internal float dream,fire,screen,starlight;
    internal int leaves;
    internal InkPairs pair;
    internal void Tick(float dt){
        pair.Tick(dt);starlight=Max(0,starlight-dt);
        dream=Max(0,dream-dt);fire=Max(0,fire-dt);screen=Max(0,screen-dt);
        if(screen==0)leaves=0;
    }
    internal void Sync(InkArts arts){
        pair.Sync(arts);
        if(!arts.Grants(Comet))starlight=0;
        if(!arts.Grants(Dream))dream=0;
        if(!arts.Grants(Ember))fire=0;
        if(!arts.Grants(Bamboo)){screen=0;leaves=0;}
    }
    internal void Apply(int id,float duration){
        if(id==Dream)dream=duration;
        if(id==Ember)fire=duration;
        if(id==Bamboo){screen=duration;leaves=2;}
    }
    internal bool Block(){
        if(leaves<=0)return false;
        if(--leaves==0)screen=0;
        return true;
    }
}

internal sealed partial class InkSigns {
    internal InkBlessings blessings;

    // In empty air the bolt descends on a point on the sightline. Clamp
    // its height under a roof and never project a strike behind a wall.
    void SkyStrike(Vector3 hand,Vector3 dir){
        int i=0;
        while(i<shots.Length && shots[i].time>0)i++;
        if(i==shots.Length)return;
        int mask=1<<IslandContact.Layer;
        float reach=Min(12,InkSearch.Reach);
        if(Physics.Raycast(hand,dir,out var wall,reach,mask,QueryTriggerInteraction.Ignore))reach=Max(0,wall.distance-.08f);
        var end=hand+dir*reach;
        if(Physics.Raycast(end,Vector3.down,out var floor,3.2f,mask,QueryTriggerInteraction.Ignore))
            end=floor.point+Vector3.up*.05f;
        float height=5.7f;
        if(Physics.Raycast(end,Vector3.up,out var roof,height,mask,QueryTriggerInteraction.Ignore))height=Max(0,roof.distance-.06f);
        shots[i]=new Light{at=end+Vector3.up*height,end=end,aim=Vector3.down,sign=Thunder,time=1.22f};
        if(floor.collider){
            shots[i].normal=floor.normal;
            shots[i].material=echoes.Material(floor);
        }
    }
}

internal sealed partial class InkDuel {
    internal InkBlessings blessings;
    internal bool LitStrike {get;private set;}
    void Interrupt(Shade foe){
        if(Giant)return; // Only a broken shell cancels a committed giant attack.
        foe.Charging=false;
        foe.Next=Max(foe.Next,1.45f);
    }

    bool ContinueScroll(int id,Vector3 hand,Vector3 aim,InkTechnique technique){
        switch(id){
            case Thunder:
                var high=Foes[Target].Position+Vector3.up*5.7f;
                return Emit(high,Vector3.down*29,Target,true,(int)technique.Power,sign:id,relay:blessings.pair.Next==id);
            case Crane:
            case Comet:{
                int count=(int)technique.Power,free=0;
                foreach(var dart in Sparks)if(dart.Life<=0)free++;
                if(free<count)return false;
                int at=Target;
                for(int k=0;k<count;k++){
                    float dx=k-(count-1)*.5f;
                    var spread=id==Crane?right*(dx*11)+Vector3.up*(5+4*Abs(dx))+aim*6:
                        right*(dx*7)+Vector3.up*(27-Abs(dx)*5)+aim*4;
                    Emit(hand,spread,at,true,1,swing:true,sign:id,satellite:k!=0);
                    at=NextOpen(at);
                }
                return true;
            }
            case Tide:{
                Dissolve(Tide);
                Scar(4);
                // Resolve the pulse simultaneously. A core that was sealed
                // when the wave started stays protected for the entire cast.
                bool sealedCore=Protected,lead=true;
                for(int i=0;i<Count;i++){
                    var mask=Foes[i];
                    if(mask.Hearts<=0 || i==0 && sealedCore)continue;
                    int chord=lead?ChordHit(InkCadence.Scroll+Tide):0;
                    lead=false;
                    mask.Hearts=Max(0,mask.Hearts-(int)technique.Power-chord);
                    mask.Flash=.28f;Hit=true;
                    echoes?.Start(InkEchoes.Kind.Strike,mask.Position,mask.Position-hand,Tide,2,.9f);
                }
                Gather(1);
                return true;
            }
            case Dream:
                BindInk(technique.Power);
                goto case Bamboo;
            case Ember:
            case Bamboo:
                blessings.Apply(id,technique.Power);
                return true;
        }
        return false;
    }
}
