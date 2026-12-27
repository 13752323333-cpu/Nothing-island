using UnityEngine;
using static UnityEngine.Mathf;

// Frame the actual prop in its own light. No second collection scene, actor
// movement, inventory change or progress flag is needed to look at it.
internal readonly struct RelicView {
    internal readonly RelicSubject subject;
    public readonly Vector3 center,direction,rearOffset;
    public readonly float reach,height;
    internal RelicView(Vector3 center,Vector3 towardEye,float reach,float height,
        Vector3 rearOffset=default,RelicSubject subject=default){
        this.subject=subject;
        this.center=center;direction=towardEye.normalized;
        this.reach=reach;this.height=height;this.rearOffset=rearOffset;
    }
    internal RelicView Of(RelicSubject item)=>new RelicView(center,direction,reach,height,rearOffset,item);
    internal static RelicView Interpolate(RelicView a,RelicView b,float v)=>
        new RelicView(Vector3.Lerp(a.center,b.center,v),Vector3.Slerp(a.direction,b.direction,v),
            Lerp(a.reach,b.reach,v),Lerp(a.height,b.height,v),Vector3.Lerp(a.rearOffset,b.rearOffset,v),a.subject);
}

public sealed partial class DeepSea {
    internal RelicSubject Subject=>Isle==TideMoment.Whale?
        new RelicSubject(animals[0],companion):new RelicSubject(setting,moving,detail);
    internal RelicView Study(bool detailShot)=>Plan(detailShot).Of(Subject);
    RelicView Plan(bool detailShot){
        var center=Encounter;
        var front=-Z;
        bool close=detailShot;
        switch(Isle){
            case TideMoment.Shell:
                if(close && Story.Opening>.47f)return new RelicView(detail.position+Y*.783f-X*.311f+Z*.263f,
                    front+Y*.232f,5.26f,3.52f);
                var lift=Story.Opening;
                return close?new RelicView(center+X*.68f+Y*.38f,front+Y*.82f,5.11f,2.78f):
                    new RelicView(center+Y*(.21f+.71f*lift),front-X*.17f+Y*(.65f-.44f*lift),9.81f,6.17f);
            case TideMoment.Letter:
                float f=SmoothStep(0,1,unroll);
                if(close && f>.2f)return new RelicView(unfolded.TransformPoint(X*1.075f),-unfolded.forward,3.49f,2.426f);
                if(close)return new RelicView(moving.TransformPoint(Y*.29f-Z*.719f),-moving.forward,2.77f,1.631f);
                return new RelicView(center+X*(.619f*f)+Y*.29f-Z*.336f,front+X*.162f+Y*.104f,6.56f,5.27f);
            case TideMoment.Ship:
                return close?new RelicView(moving.position,front+X*.163f-Y*.017f,2.36f,1.972f):
                    new RelicView(center-Y*.162f,front-X*.084f+Y*.046f,5.51f,4.23f);
            case TideMoment.Bubbles:
                if(close)return new RelicView(moving.TransformPoint(-Y*.958f+X*.232f),-moving.forward,2.21f,1.511f);
                return new RelicView(center,.22f*X+front+Y*.071f,5.27f,4.36f);
            case TideMoment.Pearl:
                if(close)return new RelicView(moving.position-Y*.277f,front-X*.63f+Y*.118f,4.213f,3.147f);
                return new RelicView(center-Y*.048f,front+X*.234f+Y*.221f,7.451f,5.96f);
            case TideMoment.Whale:
                var singer=animals[0];
                if(close)return new RelicView(singer.TransformPoint(new Vector3(-.907f,.13f,1.036f)),
                    -singer.right+singer.forward*.593f+Y*.094f,8.84f,6.011f);
                if(Duet)center=Vector3.Lerp(center,companion.position,.29f);
                return new RelicView(center,-singer.right+singer.forward*.222f+Y*.083f,19.96f,14.056f);
            default:
                if(close && Story.Opening>.72f)
                    return new RelicView(Origin+anchor+Y*1.37f+Z*3.65f,front+Y*.112f+X*.073f,6.17f,3.72f);
                if(close)return new RelicView(moving.TransformPoint(X*2.23f+Y*2.52f-Z*.438f),
                    -moving.forward+moving.right*.147f+Y*.057f,3.183f,2.312f);
                return new RelicView(center+Y*1.397f,front+X*.142f+Y*.069f,12.282f,9.45f);
        }
    }
}

internal sealed partial class ShoreKin {
    internal RelicView Study(int id,bool close)=>Plan(id,close).Of(new RelicSubject(models[id]));
    RelicView Plan(int id,bool close){
        if(Toy(id) && !Living(id))return ToyView(id,close);
        if(Living(id)){
            var animal=models[id];
            int species=id==0?0:id==3?3:1;
            float size=WildSize.Radius(species);
            var head=animal.TransformPoint(id switch{
                0=>new Vector3(0,.457f,.329f),
                3=>new Vector3(0,.982f,.266f),
                _=>new Vector3(0,1.488f,.68f)
            });
            var aim=close?head:Subject(id);
            var toward=animal.forward+animal.right*(id==3?.87f:.71f)+Y*(close?.142f:.335f);
            return new RelicView(aim,toward,Max(.56f,size*(close?1.97f:3.36f)),
                size*(close?1.34f:2.82f));
        }
        var center=Subject(id);
        var origin=models[id];
        var front=Front(id);
        var across=Vector3.Cross(Y,front);
        if(!close){
            if(id==8 && Island==6)return new RelicView(center+Y*.294f,front+across*.236f+Y*.171f,4.96f,3.83f);
            bool post=id==2 || id==5;
            return new RelicView(center+across*(post?.225f:0),front+across*(id==3?.763f:-.172f)+Y*.173f,
                post?4.799f:4.036f,post?3.676f:id==0?3.23f:id==7?3.196f:3.087f);
        }
        switch(id){
            case 0:return new RelicView(origin.TransformPoint(0,1.157f,.25f),front+across*.337f,2.111f,1.919f);
            case 1:return new RelicView(center+Y*.286f,front+Y*.11f,2.447f,1.436f);
            case 2:return new RelicView(center+Y*.014f,front+across*.206f+Y*.069f,2.571f,1.657f);
            case 3:return new RelicView(center+front*.194f,front+across*.697f+Y*.098f,2.051f,1.771f);
            case 4:return new RelicView(center+Y*.315f,front+across*.313f+Y*.119f,2.505f,1.43f);
            case 5:return new RelicView(center-Y*.297f+front*.11f,front+Y*.126f,2.178f,1.283f);
            case 6:return new RelicView(center+Y*.279f+front*.57f,front+Y*.124f+across*.4f,2.336f,1.705f);
            case 7:return new RelicView(center+Y*.285f,front+Y*.797f,2.379f,1.768f);
            default:
                if(Island==6)return new RelicView(origin.TransformPoint(.685f,.943f,-.158f),
                    front-across*.663f+Y*.129f,1.59f,1.281f);
                return new RelicView(origin.TransformPoint(0,1.563f,.416f),front+Y*.115f,2.12f,1.226f);
        }
    }
}

// Only the surfaces belonging to the object under examination may lie
// between its focus and the eye. A terrain shelf, a neighbouring prop or
// the back wall of a cave can still shorten the camera arm.
// The shared raycast buffer holds only value data. Reach reads precisely
// the hit count returned by the current query, even across play sessions.
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
internal readonly struct RelicSubject {
    readonly Transform body,hinge,inlay;
    internal RelicSubject(Transform body,Transform hinge=null,Transform inlay=null){
        this.body=body;this.hinge=hinge;this.inlay=inlay;
    }
    bool Owns(Transform tr)=>(body && tr.IsChildOf(body)) || (hinge && tr.IsChildOf(hinge)) ||
        (inlay && tr.IsChildOf(inlay));
    static RaycastHit[] scan=new RaycastHit[24];
    internal float Reach(Vector3 origin,Vector3 direction,float distance){
        const float radius=.135f;
        if(!body && !hinge && !inlay)return IslandContact.Reach(origin,direction,distance,radius);
        int count;
        // Compound shells and the moving bones of a whale can contribute
        // several hits. Never rely on the order of a truncated query.
        while((count=Physics.SphereCastNonAlloc(origin,radius,direction,scan,distance,
            IslandContact.Obstacles,QueryTriggerInteraction.Ignore))==scan.Length)
            scan=new RaycastHit[scan.Length*2];
        float length=distance;
        for(int i=0;i<count;i++){
            ref var h=ref scan[i];
            if(h.distance<length && !Owns(h.collider.transform))length=Max(0,h.distance-.035f);
        }
        return length;
    }
}

internal sealed class RelicLens {
    public bool Showing=>Site>=0;
    public int Site {get;private set;}=-1;
    public bool Close {get;private set;}
    float spin,tilt,zoom,blend,limiter,rise;
    public bool Reverse=>Abs(spin)>121;
    public void Leave(){Site=-1;}
    public void Turn(int site,bool switchView,float yaw,float pitch,float magnify,float dt){
        if(Site!=site){
            Site=site;Close=false;
            blend=limiter=spin=tilt=zoom=rise=0;
        }
        if(switchView){
            Close=!Close;
            spin=tilt=zoom=0;
        }
        spin=Repeat(spin+yaw+180,360)-180;
        tilt=Clamp(tilt+pitch,-46,63);
        zoom=Clamp(zoom+magnify,-.44f,.27f);
        blend=MoveTowards(blend,Close?1:0,dt*2.81f);
    }
    // Focus may be inside the chosen prop, the near plane may not.
    // At ground level keep the azimuth the player chose. First pull
    // back past a wide rim, then lift just enough to clear the floor.
    static bool Open(Vector3 at)=>!Physics.CheckSphere(at,.143f,IslandContact.Obstacles,
        QueryTriggerInteraction.Ignore);
    static float TryAngle(RelicSubject subject,Vector3 focus,Vector3 dir,float length,float minimum){
        float far=length+Clamp(.36f*length,.54f,1.72f);
        float room=subject.Reach(focus,dir,far)-.034f;
        if(room<minimum)return 0;
        float arm=Min(length,room);
        if(Open(focus+dir*arm))return arm;
        // A door jamb may end just beyond the requested orbit. Move
        // around it instead of slipping through a thin board.
        for(float q=arm+.16f;q<=room;q+=.16f)if(Open(focus+dir*q))return q;
        return 0;
    }
    float Arm(RelicSubject subject,Vector3 focus,float arc,float pitch,float height,float length,float dt,
        out Vector3 toward){
        float minimum=Max(Max(.57f*length,.645f*height),.48f);
        length=Max(length,minimum+.05f);
        float start=Min(76,pitch+MoveTowards(rise,0,dt*57));
        float best=0,angle=start;
        toward=Quaternion.Euler(-start,arc,0)*Vector3.forward;
        for(float next=start;;next=Min(76,next+6)){
            var direction=Quaternion.Euler(-next,arc,0)*Vector3.forward;
            float reach=TryAngle(subject,focus,direction,length,minimum);
            if(reach>0){
                best=reach;angle=next;toward=direction;
                break;
            }
            if(next>=76)break;
        }
        if(angle>start){
            float low=Max(start,angle-6);
            for(int j=0;j<4;j++){
                float mid=(low+angle)*.5f;
                var dir=Quaternion.Euler(-mid,arc,0)*Vector3.forward;
                float room=TryAngle(subject,focus,dir,length,minimum);
                if(room<=0)low=mid;
                else{best=room;angle=mid;toward=dir;}
            }
        }
        // A lintel overhead may leave more space just below the eye.
        if(best<=0){
            for(float a=start-6;a>=-65;a-=6){
                var dir=Quaternion.Euler(-a,arc,0)*Vector3.forward;
                float room=TryAngle(subject,focus,dir,length,minimum);
                if(room<=0)continue;
                best=room;angle=a;toward=dir;break;
            }
        }
        rise=angle-pitch;
        if(best<=0)best=Max(.29f,subject.Reach(focus,toward,length)-.034f);
        float rate=best/length;
        float step=limiter<=0?rate:Min(rate,limiter+dt*2.44f);
        if(step<rate && (length*step<minimum || !Open(focus+toward*(length*step))))step=rate;
        limiter=step;
        return length*step;
    }
    public void Place(RelicView wide,RelicView close,float aspect,float dt,ref Vector3 eye,
        ref Vector3 focus,out float field){
        var view=RelicView.Interpolate(wide,close,SmoothStep(0,1,blend));
        float arc=Atan2(view.direction.x,view.direction.z)*Rad2Deg+spin;
        float pitch=Clamp(Asin(Clamp(view.direction.y,-1,1))*Rad2Deg+tilt,-65,72);
        focus=view.center+view.rearOffset*SmoothStep(0,1,InverseLerp(74,142,Abs(spin)));
        float fit=view.height*(1+zoom)*Max(1,1.39f/Max(.6f,aspect));
        float reach=Arm(view.subject,focus,arc,pitch,fit,view.reach,dt,out var toward);
        eye=focus+toward*reach;
        field=Clamp(2*Atan2(fit*.5f,reach)*Rad2Deg,14,88);
    }
}
