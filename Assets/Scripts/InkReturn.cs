using UnityEngine;
using static UnityEngine.Mathf;

// The travelling stain, the released ink and the brief flower after cleansing
// are three states of the same encounter. No animal has health or damage logic.
internal sealed class InkWash {
    internal InkHost Host {get;private set;}
    internal InkSearch Area;
    internal Vector3 At {get;private set;}
    internal Vector3 BloomAt {get;private set;}
    internal int Ticket {get;private set;}=-1;
    internal int Mood=>Host.Mood;
    internal bool Waiting {get;private set;}
    internal float Delay,Poll,Fade,Watch;
    internal bool Revealed=>Waiting && Host.Live;
    internal bool Tether=>Host.Live && (Host.Point-At).sqrMagnitude<15*15;
    internal void Invite(InkHost animal,int cleared){
        Host=animal;Ticket=cleared;
        At=animal.Point;Waiting=true;
    }
    internal void Unbind(InkHost witness,Vector3 position){
        Waiting=false;Fade=0;Host=witness;At=position;Area=null;
    }
    internal void Leave(float wait){
        Area=null;Delay=wait;Fade=Poll=Watch=0;Waiting=false;Ticket=-1;Host=default;
    }
    internal void Release(Vector3 position){
        var animal=Host;
        bool nearby=Tether;
        Leave(2.5f);
        BloomAt=nearby?animal.Point:position;
        Fade=2.46f;
    }
}

public sealed partial class IslandGame {
    readonly InkWash wash=new InkWash();
    int firstGift,waterAtStart;
    bool inkRequest;
    bool CanSeekInk=>FreeToVisit && !landscaping && !sailing && !dewOpen && !passage.Returning &&
        (!deep.Active || !deep.Story.Reading) && transfer<0 && trial==null;
    void CheckInkWave(){
        long now=DewLedger.InkNow;
        bool due=dew.InkDue(now);
        if(!due && !dew.NeedsPasture)return;
        int candidate=0;
        if(due && !dew.LegacyInk){
            var survey=new InkSearch();
            survey.Begin(dew,p,view.transform.forward,false,default);
            survey.BeginSurvey();
            SurveyInk(survey);
            candidate=survey.Candidate;
        }
        bool changed=dew.RefreshInk(now,candidate);
        if(!dew.SpreadInk(meadow) && !changed)return;
        wash.Leave(Max(1.2f,wash.Delay));
        dew.Save();
    }
    void StepWash(float dt){
        if(dew==null || menu || journalOpen || dewOpen || takingPhoto)return;
        if(wash.Fade>0)wash.Fade=Max(0,wash.Fade-dt);
        if(duel.Active)return;
        if(!CanSeekInk){
            if(wash.Waiting || wash.Area!=null)wash.Leave(1.2f);
            return;
        }
        CheckInkWave();
        if(dew.inkLives.Count==0)return;
        wash.Delay=Max(0,wash.Delay-dt);
        wash.Poll-=dt;
        wash.Watch-=dt;
        // Both passes are read-only. The fast one catches fly-bys.
        if(wash.Poll>0){
            if(wash.Delay>0 || wash.Watch>0 || !CanFaceInk)return;
            wash.Watch=Clamp(2.5f/Max(1,Max(travelSpeed,Abs(up))),.08f,.19f);
            FindInk(true,inkAlarm);
            if(inkAlarm.Threat.Live)CallInk(inkAlarm.Threat,true);
            return;
        }
        wash.Poll=.72f;wash.Watch=.12f;
        FindInk(false);
        wash.Area=inkSearch;
        if(wash.Delay>0)return;
        if(CanFaceInk && inkSearch.Threat.Live){
            CallInk(inkSearch.Threat,true);return;
        }
        if(inkSearch.Pick.Live){
            bool greet=!wash.Revealed;
            wash.Invite(inkSearch.Pick,dew.purifications);
            if(greet)CloseSound(IslandSound.Fx.String,.19f,.73f);
        }else if(wash.Waiting)wash.Leave(0);
    }
    float inkSide,inkTilt,guardianRoom;
    float GuardianArm=>!duel.Active || !duel.Guardian?0:
        duel.Chapter==0?2.38f:duel.Giant?1.71f:duel.Sky?1.27f:.94f;
    readonly Vector3[] inkViews=new Vector3[3];
    // A clear boom can still leave a side knot behind a rock. Test the
    // actual opening formation from both shoulders before settling the lens.
    // Only run this on entry / explicit refocus, never during free orbit.
    void ComposeInk(float angle){
        var pivot=p+Vector3.up*(deep.Active?1.04f:1.54f);
        float boomLength=FlightRules.Close*(deep.Active?.9f:1)+GuardianArm;
        float center=yaw,level=pitch,best=float.NegativeInfinity;
        for(int i=0;i<duel.Count;i++)inkViews[i]=duel.Opening(i);
        void Try(float side,float orbit,float height){
            float turn=center-side*orbit;
            float slope=Clamp(level+height,-57,60);
            var back=Quaternion.Euler(slope,turn,0)*Vector3.back;
            float reach=IslandContact.CameraReach(pivot,back,boomLength);
            var eye=pivot+back*reach;
            var right=Quaternion.Euler(0,turn,0)*Vector3.right;
            var aim=(-back+right*(side*.155f)).normalized;
            var upAxis=Vector3.Cross(aim,right).normalized;
            bool Clear(Vector3 to,float radius){
                var d=to-eye;
                return !Physics.SphereCast(eye,radius,d.normalized,out _,Max(0,d.magnitude-.18f),
                    1<<IslandContact.Layer,QueryTriggerInteraction.Ignore);
            }
            float score=reach*3-height*.036f-Abs(orbit-angle)*.037f;
            if(reach<2.2f)score-=10;
            if(!Clear(p+Vector3.up*.76f,.19f))score-=4;
            if(wash.Tether && !Clear(wash.Host.Point,.18f))score-=5;
            float tilt=0;
            for(int i=0;i<duel.Count;i++){
                if(duel.Foes[i].Hearts==0)continue;
                var point=inkViews[i];
                if(!Clear(point,.36f))score-=18;
                var gap=point-eye;
                float z=Max(.01f,Vector3.Dot(gap,aim));
                float x=Vector3.Dot(gap,right)/z,y=Vector3.Dot(gap,upAxis)/z;
                // Leave room above the head for the ears when the first
                // guardian springs forward. Orbit stays in the user's hands.
                if(duel.Guardian && duel.Chapter==0)y+=2.75f/z;
                tilt=Max(tilt,Atan(y)*Rad2Deg-(duel.Guardian && duel.Chapter==0?20:15));
                score-=Max(0,Abs(x)-view.aspect*.49f)*12;
                if(Abs(x+side*.155f)<.14f && y<.2f)score-=3;
            }
            score-=tilt*.063f;
            if(score<=best)return;
            yaw=turn;pitch=slope;inkSide=side;inkTilt=Min(tilt,37);
            best=score;
        }
        Try(1,angle,0);Try(-1,angle,0);
        if(best<boomLength*3-1){
            Try(1,angle+14,9);Try(-1,angle+14,9);
            Try(1,angle,24);Try(-1,angle,24);
        }
    }
    void LookAtInk(Vector3 point,bool shoulder=false){
        var d=point-(p+Vector3.up);
        float flat=Sqrt(d.x*d.x+d.z*d.z);
        if(flat>.04f)face=yaw=Atan2(d.x,d.z)*Rad2Deg;
        if(shoulder){
            float angle=duel.Count>1?Clamp(59/(flat+1),7,17):Clamp(102/(flat+1),13,32);
            pitch=Clamp(2-Atan2(d.y-(deep.Active?.2f:.55f),Max(flat+1,3))*Rad2Deg,deep.Active?-52:-22,58);
            ComposeInk(angle);
        }else pitch=Clamp(8-Atan2(d.y,Max(flat,3))*Rad2Deg,deep.Active?-52:-21,58);
        opening=0;boom=0;
    }
    void FrameInk(Vector3 eye,ref Vector3 focus){
        if(inkSide==0)return;
        float blend=duel.Active?1:SmoothStep(0,1,Clamp01(wash.Fade/.98f));
        if(blend<=0){inkSide=0;return;}
        var direction=focus-eye;
        var side=Vector3.Cross(Vector3.up,direction).normalized;
        direction+=side*(inkSide*direction.magnitude*.155f*blend);
        focus=eye+Quaternion.AngleAxis(-inkTilt*blend,side)*direction;
        view.fieldOfView=Lerp(view.fieldOfView,69,blend);
    }
    bool SeekInk(){
        if(!CanSeekInk)return false;
        CheckInkWave();
        if(dew.inkLives.Count==0){Say("本轮已清净    ·    "+InkCountdown());return true;}
        FindInk(true);
        if(!wash.Revealed || !inkSearch.Present){
            if(!inkSearch.Pick.Live){
                var trail=inkSearch.Trail;
                var clearing=NearestClearing(trail.Live?(trail.Point-p).sqrMagnitude:float.MaxValue);
                if(clearing!=null && clearing.key!=trail.Key)Say(InkDestination(true,clearing));
                else if(trail.Live){
                    LookAtInk(trail.Point);
                    float gap=Vector3.Distance(trail.Point,p+Vector3.up);
                    string hint=gap<=InkSearch.Reach?"绕开遮挡后按 X":"靠近按 X";
                    Say("循墨    ·    "+trail.Name+"沾上了"+dew.ThreatFor(trail.Key,trail.Mood).Title+"    ·    "+RoundToInt(gap)+" m    ·    "+hint);
                }else Say(InkDestination(true));
                return true;
            }
            wash.Invite(inkSearch.Pick,dew.purifications);
        }
        return CallInk(wash.Host,false);
    }
    bool CallInk(InkHost host,bool keepView){
        if(!CanSeekInk || !host.Live || host.Mood<0 || dew.StainOf(host.Key)!=host.Mood)return false;
        wash.Invite(host,dew.purifications);
        Vector3 center=host.Point;
        // Pull very high / distant ink towards the traveller. The anchor is
        // local to the encounter and remains after its animal swims away.
        Vector3 chest=p+Vector3.up;
        Vector3 offset=Vector3.ClampMagnitude(center-chest,11);
        offset.y=Clamp(offset.y,deep.Active?-6:-2,4.5f);
        var at=chest+offset;
        BeginClash(InkDuel.Roaming,at,keepView:keepView);
        return true;
    }
    void StartWash(int chapter,Vector3 origin,int gift,bool keepView){
        firstGift=gift;waterAtStart=deep.Isle;
        var host=chapter==InkDuel.Roaming?wash.Host:
            (chapter==0 || chapter==5) && kin.Island==chapter?kin.Witness(ShoreVisit.Heart(chapter)):default;
        wash.Unbind(host,origin);
        var aim=origin-p;
        inkSide=inkTilt=0;
        // The dialogue camera can be looking sideways when the bell scene
        // ends. Arrange the wings across the bell platform, not that old view.
        if(chapter==InkDuel.Bell)aim=Vector3.forward;
        else if(aim.x*aim.x+aim.z*aim.z<.01f)aim=view.transform.forward;
        aim.y=0;
        duel.Begin(chapter,origin,p,aim,new InkArts(dew),host.Mood,dew?.inkRounds??0,
            chapter==InkDuel.Roaming?dew.ThreatFor(host.Key,host.Mood):default);
        if(!duel.Wild)duel.AwakenGuard(p);
        duel.StarLotus=FlightRules.Star(rain);
        duel.Breaking=FlightRules.Shatter(rain);
        duel.TideStrike=rain.Wander && rain.Free(6);
        vitals.Join(duel);
        duel.Carry(signs);
        witnessLens.Clear();
        if(keepView)return;
        Vector3 target=chapter switch{
            0=>origin+Vector3.up*2.38f,
            _ when duel.Giant=>duel.RestingCore,
            InkDuel.Roaming=>origin+Vector3.up*(duel.Count>1?2.19f:1.78f),
            InkDuel.Bell=>origin+Vector3.forward*2+Vector3.up*2.6f,
            _=>origin+aim.normalized*3+Vector3.up*(chapter==5?3.3f:2.2f)
        };
        LookAtInk(target,true);
    }
    void FreeInk(InkDuel.End result){
        bool cleared=result==InkDuel.End.Cleared || result==InkDuel.End.Soothed;
        int ticket=wash.Ticket,key=wash.Host.Key;
        if(!cleared){wash.Leave(6);return;}
        var at=duel.Origin+Vector3.up*1.4f;
        for(int i=0;i<duel.Count;i++)if(duel.Foes[i].Flash>0){at=duel.Foes[i].Position;break;}
        string name=wash.Host.Name;
        wash.Release(at);
        signs.echoes.Start(InkEchoes.Kind.Clear,at,at-p,duel.Mood+1,result==InkDuel.End.Soothed?2:1,2.16f);
        CloseSound(IslandSound.Fx.Drops,.33f,1.22f);
        if(!duel.Wild)return;
        Ring();self.Cue(SpiritGestures.Gesture.Wonder);
        if(ticket<0 || ticket!=dew.purifications || !rain.Wander || dew.StainOf(key)!=duel.Mood)return;
        int rounds=dew.inkRounds;
        int gift=dew.PurgeWild(ticket,key,duel.Mood,out var remedy);
        if(dew.purifications==ticket)return;
        dew.Save();
        string reward=gift>0?"雨露 +"+gift:"雨露已满";
        string plant=remedy.count>0?DewLedger.Herbs[remedy.kind]+" ×"+remedy.count:"药草已满";
        Say(name+" · "+InkMood.Names[duel.Mood]+"已净化  "+(dew.inkRounds>rounds?"七绪圆满  ":"")+reward+"  "+plant+
            (dew.inkLives.Count==0?"  本轮已清净":"  剩余 "+dew.inkLives.Count+" 只"));
        narrator.Listen(InkMood.After[duel.Mood]);
    }
}
