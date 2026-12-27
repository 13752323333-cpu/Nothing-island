using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// One clock and a local neighbourhood per game. A slot is sampled by the
// system that already places it. Unloaded islands do no work each frame.
internal sealed partial class AnimalDays {
    readonly DewLedger book;
    internal readonly MaterialPropertyBlock uniform=new MaterialPropertyBlock();
    readonly Dictionary<int,AnimalDay> byKey=new Dictionary<int,AnimalDay>();
    List<AnimalDay> previous=new List<AnimalDay>(192);
    internal List<AnimalDay> LastFrame=>previous;
    internal List<AnimalDay> nearby=new List<AnimalDay>(192);
    internal Vector3 Player {get;private set;}
    internal float Dt {get;private set;}
    internal int Frame {get;private set;}
    internal AnimalDay portrait;
    internal double Time=>book.animalTime;
    internal double SolarOffset {get;private set;}
    internal AnimalDays(DewLedger ledger){
        book=ledger;ledger.StartInk();
        foreach(var d in ledger.days)byKey[d.key]=d;
    }
    internal void Begin(float dt,Vector3 at,float minutes=-1){
        Frame++;Player=at;Dt=dt;book.animalTime+=dt;
        SolarOffset=minutes<0?DayPlan.First:minutes-Time*DayPlan.Rate;
        var temp=previous;previous=nearby;nearby=temp;nearby.Clear();
    }
    internal void Forget(int key){
        if(!WildPasture.Resident(key) && byKey.Remove(key,out var day))book.days.Remove(day);
        book.ForgetPen(key);
    }
    internal AnimalDay Get(int id,AnimalKind kind){
        if(!byKey.TryGetValue(id,out var d)){
            d=new AnimalDay();byKey.Add(id,d);book.days.Add(d);
        }
        if(!d.known){
            d.Identify(id,kind,book.inkSeed);
            d.known=true;
        }
        if(d.frame!=Frame)d.Think(this,book.StainOf(id));
        return d;
    }
    // The fireflies are a rolling grid, much larger than the local fauna.
    // Keep only one mind per rendered cell. Regenerate its routine from the
    // same key and world time when it comes back into range.
    internal AnimalDay Light(ref AnimalDay d,int key){
        d??=new AnimalDay();
        if(d.key!=key){
            d.Identify(key,AnimalKind.Firefly,book.inkSeed);
            d.ResetCell();
        }
        if(d.frame!=Frame)d.Think(this,book.StainOf(key));
        return d;
    }
    internal AnimalDay Peer(AnimalDay self){
        float best=64;
        AnimalDay friend=null;
        foreach(var other in previous){
            if(other==self || other.kind==AnimalKind.Firefly || other.shown<Frame-1)continue;
            float d=(other.point-self.point).sqrMagnitude;
            if(d<.03f || other.kind!=self.kind && d>16)continue;
            if(other.kind!=self.kind)d+=18;
            if(d>=best)continue;
            best=d;friend=other;
        }
        return friend;
    }
    internal void See(AnimalDay d,Vector3 point,float size,string name=null,Vector3 face=default){
        d.point=point;d.radius=size;d.name=name;d.bearing=face;
        if(d.shown==Frame || (point-Player).sqrMagnitude>44*44)return;
        d.shown=Frame;
        nearby.Add(d);
    }
}

internal sealed partial class AnimalDay {
    internal int mood=-1,frame=-1,shown=-1;
    internal bool known;
    internal float time,rest,play,taste,relief,radius,deckHeight;
    internal string name;
    internal Vector3 point,food,bearing;
    internal AnimalDay other;
    float dt,seekFriend,temper;
    bool found;
    internal bool InReach=>found && Hungry;
    internal bool Dining=>InReach && age>=SeekTime;
    internal float Pulse=>time*beat+phase;
    internal float Tuck=>Max(rest,mood==InkMood.Blame?.73f:mood==InkMood.Grief?.91f:0);
    internal float Bite=>taste*(.73f+.27f*Cos(Pulse*7.4f));
    internal float Fright=>mood==InkMood.Fear?(.57f+.39f*Sin(Pulse*3.3f)):0;
    internal float Excited=>mood switch{
        InkMood.Anger=>1,InkMood.Haste=>.83f,InkMood.Envy=>.56f,_=>play*.71f
    };
    internal float Tempo=>Pace(mood)*beat;
    internal float Bounce=>Max(relief*Abs(Sin(relief*PI*2)),play*Max(0,Sin(Pulse*6)));
    internal float Nod=>Bite*23+Tuck*17+Fright*5+Sin(Pulse*1.8f)*1.45f
        +(mood==InkMood.Anger?8*Sin(Pulse*7):mood==InkMood.Alone?-9:0);
    internal float Tilt=>mood switch{
        InkMood.Haste=>9*Sin(Pulse*8),InkMood.Anger=>5*Sin(Pulse*6),
        InkMood.Fear=>3*Sin(Pulse*27),_=>7*play*Sin(Pulse*3)+Tuck*5
    };
    internal void ResetCell(){
        frame=shown=driftFrame=-1;turn=0;mood=-1;other=null;found=false;
        rest=play=taste=temper=relief=0;
    }
    internal void Think(AnimalDays world,int stain){
        bool fresh=frame!=world.Frame-1;
        dt=world.Dt;time=(float)(world.Time%86400);solarOffset=world.SolarOffset;
        if(stain!=mood){
            if(mood>=0 && stain<0)relief=1;
            mood=stain;temper=0;
        }
        frame=world.Frame;
        var last=turn;
        Advance(world.Time,mood,found);
        if(turn!=last || !Hungry)found=false;
        // Only a social activity needs a neighbour. Unloaded residents and
        // lights on the rolling grid never start a search from a stale point.
        bool social=task==Habit.Play || mood==InkMood.Alone || mood==InkMood.Envy;
        if(!social || fresh || shown<frame-1 || kind==AnimalKind.Firefly){
            other=null;seekFriend=0;
        }else{
            if(other!=null && (other.shown<frame-1 || (other.point-point).sqrMagnitude>121))other=null;
            if((seekFriend-=dt)<=0){
                other=world.Peer(this);
                seekFriend=.68f+.44f*Draw(8);
            }
        }
        relief=Max(0,relief-dt*.65f);
        temper=Min(1,temper+dt*3.3f);
        float ease=fresh?1:dt*2.63f;
        bool low=mood==InkMood.Blame || mood==InkMood.Grief;
        bool asleep=task==Habit.Rest && (mood<0 || low || mood==InkMood.Alone);
        rest=MoveTowards(rest,asleep?1:0,ease);
        play=MoveTowards(play,task==Habit.Play && mood<0?1:0,ease);
        taste=MoveTowards(taste,Dining?1:0,ease*1.6f);
    }
    // A forage starts with a walk to a patch. Only contact can start the
    // nibble animation and relieve hunger. The plant is not a player pickup.
    internal void Reach(Vector3 patch,float gap=0,float reach=.26f){
        food=patch;
        found=Hungry && gap<reach && (mood!=InkMood.Haste || Sin(Pulse*3)>.18f) &&
            (mood!=InkMood.Fear || Fright<.43f);
    }
    static Vector3 Flat(Vector3 v){v.y=0;return v;}
    internal Vector3 Aim(Vector3 anchor,Vector3 viewer,float radius,bool flat=true){
        var rival=other!=null?other.point:viewer;
        var toPeer=rival-anchor;
        var close=viewer-anchor;
        if(flat){toPeer=Flat(toPeer);close=Flat(close);}
        var forward=close.sqrMagnitude>.001f?close.normalized:ForestMesh.Rad(phase);
        var across=Vector3.Cross(Vector3.up,forward);
        float a=Pulse;
        var step=task switch{
            Habit.Forage=>ForestMesh.Rad(Heading)*.78f,
            Habit.Rest=>ForestMesh.Rad(phase)*.22f,
            Habit.Play=>Vector3.ClampMagnitude(toPeer,.5f)*.84f+ForestMesh.Rad(a*1.68f)*.73f,
            _=>ForestMesh.Rad(Heading+Sin(a*.55f)*1.3f)*.59f
        };
        if(mood>=0){
            var response=mood switch{
                InkMood.Fear=>-forward*(.61f+.38f*Fright)+across*(.17f*Sin(a*4)),
                InkMood.Anger=>forward*(.15f+.84f*Clamp(Sin(a*2.92f)*2,-1,1))+across*.16f,
                InkMood.Alone=>Vector3.ClampMagnitude(toPeer*.62f,.79f)+across*(.08f*Sin(a*2)),
                InkMood.Haste=>across*(.91f*Sin(a*4.3f))+forward*(.28f*Sin(a*7.7f)),
                InkMood.Envy=>Vector3.ClampMagnitude(toPeer,.68f)+ForestMesh.Rad(a*2.5f)*.59f,
                InkMood.Blame=>-forward*.19f+across*(.046f*Sin(a*2.8f)),
                _=>ForestMesh.Rad(phase)*.34f+forward*(.052f*Cos(a*.83f))
            };
            step=Vector3.Lerp(step,response,temper);
        }
        return anchor+Vector3.ClampMagnitude(step,1)*radius;
    }
    // The school or flight route supplies a moving local frame. Ease
    // between activities within it, keeping the foraging target ahead of
    // the animal until it has actually caught up with its food.
    Vector3 offset,remaining;
    int driftFrame=-1;
    internal Vector3 Drift(Vector3 center,Vector3 viewer,float reach){
        var wanted=Aim(center,viewer,reach,false)-center;
        if(driftFrame<frame-1)offset=Vector3.zero;
        if(driftFrame!=frame){
            float speed=(mood==InkMood.Haste?3.72f:mood==InkMood.Anger?2.63f:
                Hungry?.928f:task==Habit.Play?1.76f:.76f)*beat;
            offset=Vector3.MoveTowards(offset,wanted,dt*speed*Max(reach,.087f));
            offset=Vector3.ClampMagnitude(offset,reach);
            driftFrame=frame;
        }
        remaining=Hungry?wanted-offset:Vector3.zero;
        float y=.33f*play*Sin(Pulse*3.75f)-.28f*Tuck-.31f*Bite;
        y+=mood==InkMood.Fear?.49f:mood==InkMood.Haste?.24f*Cos(Pulse*6):0;
        return center+offset+Vector3.up*(y*reach);
    }
    internal void FeedOnRoute(Vector3 at,float scale){
        var gap=driftFrame==frame?remaining:Vector3.zero;
        Reach(at+gap,gap.magnitude,Max(.009f,scale*.21f));
    }
    internal void Show(AnimalDays life,Transform tr,float height,float scale,string label=null)=>
        Swim(life,tr,tr.position+Vector3.up*height,scale,label);
    internal void Swim(AnimalDays life,Transform tr,Vector3 center,float scale,string label){
        // Distances from each mesh's tracking centre, in tracking radii.
        // Local up follows the body when it rolls. Seahorses feed above
        // the centre, while the mouth of an octopus sits among its arms.
        var snout=kind switch{
            AnimalKind.Crab=>new Vector2(.39f,-.147f),
            AnimalKind.SeaAngel=>new Vector2(.105f,.74f),
            AnimalKind.Moray=>new Vector2(.91f,-.027f),
            AnimalKind.FlyingFish=>new Vector2(.74f,.014f),
            AnimalKind.Puffer=>new Vector2(.862f,-.051f),
            AnimalKind.Octopus=>new Vector2(.107f,-.51f),
            AnimalKind.SeaDragon=>new Vector2(.824f,-.369f),
            AnimalKind.Seahorse=>new Vector2(.478f,.425f),
            AnimalKind.Ray=>new Vector2(.782f,-.04f),
            AnimalKind.Turtle=>new Vector2(.802f,-.018f),
            AnimalKind.Jelly=>new Vector2(0,-.437f),
            AnimalKind.Whale=>new Vector2(.829f,-.079f),
            AnimalKind.Fish=>new Vector2(.897f,-.102f),
            _=>new Vector2(.91f,-.25f)
        };
        FeedOnRoute(center+(tr.forward*snout.x+tr.up*snout.y)*scale,scale);
        life.See(this,center,scale,label,tr.forward);
    }
}

public sealed partial class IslandGame {
    AnimalDays wildlife;
    void StepWildlife(float dt){
        if(dew==null || meadow==null || kin==null || craft==null)return;
        if(wildlife==null){
            wildlife=new AnimalDays(dew);
            meadow.Habits=meadow.wild.ports.shoal.Habits=kin.Habits=deep.Habits=
                winds.Habits=craft.Habits=wildlife;
        }
        wildlife.Begin(PackBlocking || menu || dewOpen || journalOpen || takingPhoto || TalkingToLocal || ritual.Performing?0:dt,p,villageTime);
        bool land=!deep.Active && !sailing && !swimming && !aloft && !Visiting;
        wildlife.pasture.Step(meadow,craft,dew,wildlife,land?current:-1,land && (dew.lured==0 || NearGround));
    }
}
public sealed partial class Meadow {
    internal AnimalDays Habits {get=>life.Habits;set=>life.Habits=value;}
}
public sealed partial class WoodLife {internal AnimalDays Habits;}
internal sealed partial class ShoreKin {internal AnimalDays Habits;}
public sealed partial class DeepSea {internal AnimalDays Habits;}
public sealed partial class WindGarden {internal AnimalDays Habits;}
internal sealed partial class SkyShoal {internal AnimalDays Habits;}
internal sealed partial class DewCraft {internal AnimalDays Habits;}
