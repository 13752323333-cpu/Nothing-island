using UnityEngine;

internal sealed partial class DewLedger {
    public int reefOpened,reefTaken;
    internal bool BreakReef(int i){
        if((uint)i>=7 || (reefOpened&(1<<i))!=0)return false;
        reefOpened|=1<<i;return true;
    }
    internal bool LiftReef(int i){
        if((uint)i>=7 || (reefOpened&(1<<i))==0 || (reefTaken&(1<<i))!=0)return false;
        reefTaken|=1<<i;Grant(10);return true;
    }
}

public sealed partial class DeepSea {
    // The target lies inside the shell, pearl, hull or door. Hitting its own
    // solid skin counts, while the cave wall and ruin still block the shot.
    internal bool IsRelic(Transform hit)=>Active && hit && (
        setting && hit.IsChildOf(setting) || moving && hit.IsChildOf(moving) || detail && hit.IsChildOf(detail));
}

public sealed partial class IslandGame {
    RainVista rainVista;
    bool ReefSide=>deep.Active && dew!=null && (dew.reefTaken&(1<<deep.Isle))==0;
    bool ReefSplit=>ReefSide && (dew.reefOpened&(1<<deep.Isle))!=0;
    Vector3 ReefAt=>deep.Passage(.84f)+Vector3.up*.18f;
    bool ReleasedSeal=>deep.Active && (rain.Free(deep.Isle) || deep.Story.Released ||
        deep.Story.Reading || deep.Story.DoorOpen || deep.Story.Answered);
    bool SealReady=>deep.Active && !ReleasedSeal && deep.Story.InReach && rain.CanDive(deep.Isle) &&
        (deep.Isle!=TideMoment.Whale || deep.EchoWindow);
    bool AimingAt(Vector3 at,float reach,float cosine,bool relic=false){
        Vector3 start=p+Vector3.up;
        var gap=at-start;
        if(gap.sqrMagnitude>=reach*reach || gap.sqrMagnitude>=1.2f &&
            Vector3.Dot(view.transform.forward,gap.normalized)<=cosine)return false;
        if(!Physics.Linecast(start,at,out var hit,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore))return true;
        return relic && deep.IsRelic(hit.collider.transform);
    }
    bool TargetingSeal(){
        if(SealReady && AimingAt(deep.Encounter,14,.53f,true))return true;
        if(ReefSide && !ReefSplit && FlightRules.Shatter(rain) && AimingAt(ReefAt,14,.54f))return true;
        if(!rain.LocalGoal(route.Island) || route.Sea!=deep.Active || NotesSuspended)return false;
        for(int k=0;k<3;k++)if(route.Task(k)==RainRoute.Action.Strike &&
            (rain.Chord(route.Island,route.Sea)&(1<<k))==0 &&
            route.Contact(k,windClock,p+Vector3.up,view.transform.forward,false,true,false,FlightRules.Shatter(rain)))return true;
        return false;
    }
    bool TideCache(bool press){
        if(!ReefSide)return false;
        int island=deep.Isle;
        var q=ReefAt;
        if(!ReefSplit){
            if(!FlightRules.Shatter(rain) || !primaryFire || !AimingAt(q,14,.54f) ||
                !dew.BreakReef(island))return false;
            rainVista?.Cache(q,true,true);
            dew.Save();GlowBreak(q,2);
            sound.Play(IslandSound.Fx.ShellRupture,q,.53f,29);
            for(int k=-2;k<=2;k++)signs.echoes.Start(InkEchoes.Kind.Shatter,q+Vector3.right*(k*2),q-p,life:1.22f);
            Say("碎墨重击    ·    礁后的星核显现了");return true;
        }
        q+=Vector3.forward*3.3f;
        if(press && (p+Vector3.up-q).sqrMagnitude<=16 && dew.LiftReef(island)){
            GlowBreak(q,1);dew.Save();Say(DeepSea.Caves[island]+"    ·    星核化为 10 雨露");return true;
        }
        return false;
    }
    void ShowCurrents(float dt){
        LocateNotes();
        rainVista??=new RainVista(meadow);
        bool mute=ritual.Talking || study.Showing || Visiting || TalkingToLocal || trial!=null ||
            passage.Cover>.12f || landscaping || transfer>=0 || ritual.Performing;
        rainVista.Above(rain,p,windClock,sunrise?flareIsle:-1,flareAge,deep.Active || ritual.Performing);
        rainVista.Landmarks(route,rain,p,kin.Heart,deep.Active?deep.Encounter:default,
            route.Target(rain,chosenNote),windClock,mute || duel.Active || ride.Active || GuidedSide || WildWalk || FindingResident || deep.Charting,ReleasedSeal);
        rainVista.CastWing(self,!rain.Wander && !mute && !ride.Active,windClock);
        rainVista.Storm(InStorm,stormStep,p);
        float fall=rain.LocalGoal(current) && !deep.Active && !aloft && !mute && !Visiting &&
            !Physics.Raycast(p+Vector3.up*1.9f,Vector3.up,4.7f,1<<IslandContact.Layer,QueryTriggerInteraction.Ignore)
            ?(1-.34f*rain.MainSteps(current)):0;
        if(sunrise)fall=.39f*(1-Mathf.SmoothStep(0,1,flareAge/1.7f));
        rainVista.Weather(p,InStorm,fall,sunrise && !deep.Active?flareIsle:-1,flareAge);
        ShineMementos();
        bool reef=ReefSide;
        rainVista.Cache(reef?ReefAt:default,reef,ReefSplit);
    }
}
