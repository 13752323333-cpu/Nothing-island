using UnityEngine;
using static UnityEngine.Mathf;

// Minutes on the village clock. Each shore can reconstruct the same day
// from a single instant, even if its houses have not been visited yet.
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
internal static class DayPlan {
    internal const float Rate=1.5f;
    internal const int Day=1440, Cycle=14*Day, First=550;
    internal const int Walk=12, Flight=3, Voyage=2*(Walk+Flight)+2, Settle=5;
    internal readonly struct Shift {
        internal readonly int rise,leave,commute,lunch,back,home,bed;
        internal readonly string task;
        internal Shift(int wake,int outAt,int journey,int eat,int again,int arrive,int sleep,string job){
            rise=wake;leave=outAt;commute=journey;lunch=eat;back=again;home=arrive;bed=sleep;task=job;
        }
    }
    internal static readonly Shift[] Jobs={
        //    rise  out  walk  lunch  out home   bed
        new Shift(348, 392, 27, 709, 836,1028,1294,"提灯照料新苔"),
        // Allow for the 21 m walk across the birch meadow at the same gait.
        new Shift(422, 482, 24, 718, 852,1056,1360,"理纸装订旧信"),
        new Shift(315, 355, 32, 695, 830,1013,1258,"撑桨照看渡口"),
        new Shift(365, 418, 23, 712, 842,1040,1307,"分拣花枝"),
        new Shift(384, 437, 25, 700, 835,1035,1320,"开炉调铃"),
        new Shift(488, 524, 63, 721, 848,1068,1416,"校准星盘"),
        new Shift(396, 453, 28, 716, 840,1050,1339,"刨木配榫")
    };
    internal enum State { Sleeping,Rising,Home,Out,Work,Returning,ToBed,SettingOff,Away,ComingBack,Hosting }

    // Rotate three pairs around a seventh person. The latter has a lunch
    // guest. Every pair meets in a week and trades places the following week.
    internal readonly struct Visit {
        internal readonly int host,guest,start,end;
        internal Visit(int day,int slot){
            int pivot=(day+6)%7;
            int a=(pivot+slot)%7,b=(pivot+(slot==0?2:7-slot))%7;
            bool swap=day>=7 && slot!=0;
            host=swap?b:a;guest=swap?a:b;
            start=slot==0?757:1092+slot*12;
            end=start+(slot==0?37:78);
        }
        internal bool Includes(float time)=>time>=start-Voyage && time<end+Voyage;
        internal bool Chat(float time)=>time>=start && time<end;
        internal bool AtDoor(float time)=>time>=start-Walk-Flight && time<end+Walk+Flight;
        internal float ToGate(float time)=>Clamp01(Max(start-time,time-end)/Walk);
        internal float Wind(float time)=>Clamp01((Max(start-time,time-end)-Walk)/Flight);
    }

    internal readonly struct Moment {
        internal readonly State state;
        internal readonly Visit visit;
        internal readonly float time,trip,sleep,wind;
        internal readonly int day,change;
        internal bool OnDuty=>state==State.Work;
        internal bool InBed=>state==State.Sleeping || state==State.ToBed || state==State.Rising;
        internal bool Abroad=>state==State.Away;
        internal bool Travelling=>state==State.SettingOff || state==State.ComingBack;
        internal bool WithGuest=>state==State.Hosting && visit.AtDoor(time);
        internal bool Chat=>WithGuest && visit.Chat(time);
        internal Moment(int id,float stamp){
            this=default;
            var j=Jobs[id];
            day=FloorToInt(stamp/Day);
            float m=time=stamp-day*Day;
            if(m<j.rise || m>=j.bed){state=State.Sleeping;sleep=1;change=j.rise;return;}
            if(m<j.rise+Settle){
                state=State.Rising;sleep=1-(m-j.rise)/Settle;change=j.rise+Settle;return;
            }
            if(m>=j.bed-Settle){
                state=State.ToBed;sleep=1-(j.bed-m)/Settle;change=j.bed;return;
            }
            bool morning=m<j.lunch;
            int leave=morning?j.leave:j.back;
            int home=morning?j.lunch:j.home;
            if(m>=leave && m<home){
                if(m<leave+j.commute){
                    state=State.Out;trip=(m-leave)/j.commute;change=leave+j.commute;
                }else if(m>=home-j.commute){
                    state=State.Returning;trip=(home-m)/j.commute;change=home;
                }else{state=State.Work;trip=1;change=home-j.commute;}
                return;
            }
            state=State.Home;
            change=m<j.leave?j.leave:m<j.back?j.back:j.bed-Settle;
            for(int slot=0;slot<4;slot++){
                var v=new Visit(day,slot);
                if(v.host!=id && v.guest!=id)continue;
                if(m<v.start-Voyage){change=Min(change,v.start-Voyage);break;}
                if(!v.Includes(m))continue;
                visit=v;
                change=v.end+Voyage;
                if(v.host==id){
                    state=State.Hosting;
                    if(m<v.start)change=v.start;
                    else if(m<v.end)change=v.end;
                }else{
                    if(m<v.start-Voyage+Walk+Flight){
                        state=State.SettingOff;change=v.start-Voyage+Walk+Flight;
                        trip=Clamp01((m-v.start+Voyage)/Walk);
                        wind=Clamp01((m-v.start+Voyage-Walk)/Flight);
                    }else if(m>=v.end+Voyage-Walk-Flight){
                        state=State.ComingBack;
                        trip=Clamp01((v.end+Voyage-m)/Walk);
                        wind=Clamp01((v.end+Voyage-m-Walk)/Flight);
                    }else state=State.Away;
                }
                break;
            }
        }
    }
    internal static string Hour(int minute){
        minute%=Day;
        return (minute/60).ToString("00")+":"+(minute%60).ToString("00");
    }
    internal static int NextHost(int id,float stamp){
        int day=FloorToInt(stamp/Day);
        for(int d=day;d<=day+7;d++)for(int slot=0;slot<4;slot++){
            var visit=new Visit(d%14,slot);
            int start=d*Day+visit.start;
            if(visit.host==id && start>stamp)return start;
        }
        return -1;
    }
}
