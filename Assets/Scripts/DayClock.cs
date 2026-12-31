using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class IslandGame {
    const string DaySave="Kongling.VillageClock.1";
    static readonly int Daylight=Shader.PropertyToID("_VillageLight");
    double ownDay=-1;
    float villageTime=DayPlan.First;
    bool newDayView;
    void StepVillageTime(float dt){
        if(ownDay<0){
            float saved=PlayerPrefs.GetFloat(DaySave,DayPlan.First);
            ownDay=saved>=0 && saved<DayPlan.Cycle?saved:DayPlan.First;
        }
        // Local pauses stop conversations. A visiting player follows the
        // host instead, without writing that visit into their own calendar.
        if(Rear){
            var peer=room.Friend;
            float goal=peer.hasDay?peer.village:Repeat(DayPlan.First+peer.time*DayPlan.Rate,DayPlan.Cycle);
            float lead=Repeat(villageTime+dt*DayPlan.Rate,DayPlan.Cycle);
            villageTime=Abs(lead-goal)>.43f?goal:Lerp(lead,goal,1-Exp(-dt*6));
        }else{
            if(room.Paired || !(menu || journalOpen || dewOpen || TalkingToLocal || ritual.Performing))
                ownDay=(ownDay+dt*DayPlan.Rate)%DayPlan.Cycle;
            villageTime=(float)ownDay%DayPlan.Cycle;
        }
        VillageLight();
    }
    void RememberDay(){
        if(ownDay<0 || !Application.isPlaying)return;
        PlayerPrefs.SetFloat(DaySave,(float)ownDay%DayPlan.Cycle);
    }
    void EndVillageTime(){
        if(ownDay<0)return;
        RememberDay();
        Shader.SetGlobalVector(Daylight,Vector4.zero);
    }
    void VillageLight(){
        float hour=(villageTime%DayPlan.Day)/60;
        float dark=SmoothStep(0,1,InverseLerp(6.85f,4.85f,hour))+
                   SmoothStep(0,1,InverseLerp(17.91f,20.27f,hour));
        float amber=SmoothStep(0,1,InverseLerp(8.46f,6.27f,hour))+
                    SmoothStep(0,1,InverseLerp(15.76f,18.36f,hour));
        float roomLight=0;
        if(current>=0 && current<7 && hearths?.addresses[current]!=null){
            var q=hearths.addresses[current].origin.InverseTransformPoint(p);
            roomLight=SmoothStep(0,1,InverseLerp(4.5f,1.93f,q.magnitude));
        }
        float land=deep.Active || ritual.Performing?0:1-SmoothStep(0,1,InverseLerp(92,151,p.y));
        float sunbreak=Sunbreak;
        dark*=1-sunbreak;
        amber=Lerp(amber,.25f,sunbreak);
        meadow.villageDusk=amber*land;
        Shader.SetGlobalVector(Daylight,new Vector4(dark*land,amber*(1-dark)*land,roomLight,
            ((hour+6)%24-6)*.1396f));
    }
}
