using UnityEngine;
using static UnityEngine.Mathf;

// The key travels farther than the normal swimming camera can follow.
// Track it until the two knocks, then cut to the listener. Neither shot
// changes the swimming direction, the capsule or a partner's viewpoint.
internal sealed class TideResponseCamera {
    TideMoment visit;
    bool letGo,joined;
    float joining;
    static float Curve(float x,float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,x));
    public void Duet(TideMoment at){
        visit=at;joined=true;letGo=false;joining=0;
    }
    public void Reset(){
        visit=null;letGo=joined=false;joining=0;
    }
    internal static float Knock(float seconds){
        float Pulse(float t)=>t<0?0:Exp(-6.4f*t)*Sin(t*15);
        return Pulse(seconds)+Pulse(seconds-.92f);
    }
    internal static void Compose(Vector3 center,Vector3 toward,float distance,float height,float fraction,
                                float aspect,ref Vector3 eye,ref Vector3 target,ref float lens){
        if(fraction<=0)return;
        float span=height*Max(1,1.42f/Max(.6f,aspect));
        var back=toward.normalized;
        var reach=Max(.45f,IslandContact.Reach(center,back,distance,.135f));
        var to=center+back*reach;
        // Interpolate on the viewing sphere so a glance from the other
        // shoulder cannot take the eye straight through the focal point.
        var prior=eye-target;
        target=Vector3.Lerp(target,center,fraction);
        float length=Lerp(prior.magnitude,reach,fraction);
        var axis=Vector3.Slerp(prior.normalized,back,fraction).normalized;
        if(fraction<1)length=Min(length,Max(.29f,IslandContact.Reach(target,axis,length,.135f)));
        eye=target+axis*length;
        lens=Lerp(lens,Clamp(2*Atan2(.5f*span,reach)*Rad2Deg,22,78),fraction);
    }
    internal void Frame(DeepSea sea,RainRitual act,float dt,Vector3 feet,float face,bool manual,float aspect,
                        ref Vector3 eye,ref Vector3 focus,ref float lens){
        var scene=sea.Story;
        if(visit!=scene){Reset();visit=scene;}
        if(act.AtKey){
            if(!letGo && act.KeyKnocks && act.SceneAge<1.64f && scene.Rise<.62f){
                FollowKey(sea,act,aspect,ref eye,ref focus,ref lens);
            }else{
                float answer=act.WaitingForWind||act.KeyAnswered?Curve(act.PageAge,0,1.17f):0;
                if(act.KeyAnswered)answer=1;
                var front=Quaternion.Euler(0,face,0);
                var center=feet+Vector3.up*(1.089f-.14f*answer)+front*new Vector3(.203f,0,.153f);
                Compose(center,front*new Vector3(.47f-.21f*answer,.017f+.136f*answer,1),
                    3.47f-.69f*answer,2.33f-.25f*answer,1,aspect,ref eye,ref focus,ref lens);
            }
            return;
        }
        if(!scene.Released && !joined)return;
        if(manual)letGo=true;
        if(letGo)return;
        if(scene.Released && scene.Rise<.28f)FollowKey(sea,act,aspect,ref eye,ref focus,ref lens);
        if(joined && sea.Duet && joining<7.4f){
            joining+=dt;
            var shot=sea.Study(false);
            var grade=Curve(joining,0,1.44f)*(1-Curve(joining,5.95f,7.4f));
            // The eye line already includes part of the approaching calf.
            // Leave enough room below it for the adult during the first turn.
            float settle=Curve(joining,1,5.5f);
            var offset=Vector3.up*Lerp(.63f,.21f,settle);
            Compose(shot.center+offset,shot.direction,shot.reach+1.71f,shot.height+Lerp(4.81f,1.38f,settle),
                grade,aspect,ref eye,ref focus,ref lens);
        }
    }
    static void FollowKey(DeepSea sea,RainRitual act,float aspect,ref Vector3 eye,
                          ref Vector3 focus,ref float lens){
        float f=sea.Story.Rise;
        float climb=Curve(f,0,.29f);
        float beat=act.KeyKnocks?Knock(act.SceneAge):0;
        var back=Quaternion.Euler(8-17*climb,17+168*f,0)*Vector3.back;
        var aim=sea.Encounter-Vector3.up*(.134f+.19f*climb);
        Compose(aim,back,5.63f-.59f*climb,5.56f-.48f*climb-.147f*beat,
            Curve(f,0,.106f),aspect,ref eye,ref focus,ref lens);
    }
}

public sealed partial class IslandGame {
    readonly TideResponseCamera tideResponse=new TideResponseCamera();
    void SeaCamera(float dt,ref Vector3 eye,ref Vector3 focus){
        if(!deep.Active || passage.Returning || study.Showing){
            tideResponse.Reset();return;
        }
        if(deep.Isle!=TideMoment.Bubbles && deep.Isle!=TideMoment.Whale)return;
        bool steer=travelSpeed>1.2f || Input.GetMouseButton(0) || Input.GetMouseButton(1) ||
            Input.GetKey(KeyCode.LeftArrow)||Input.GetKey(KeyCode.RightArrow)||
            Input.GetKey(KeyCode.UpArrow)||Input.GetKey(KeyCode.DownArrow);
        float field=view.fieldOfView;
        tideResponse.Frame(deep,ritual,menu||journalOpen?0:dt,p,face,steer,view.aspect,ref eye,ref focus,ref field);
        view.fieldOfView=field;
    }
}
