using UnityEngine;
using static UnityEngine.Mathf;

// One local clock for light, framing and sound. The traveller never leaves
// the rope. The wide shot looks down at the actual seven island positions.
internal static class RainFinale {
    public const float Duration=22.6f, Bronze=1.42f, Wide=5.15f, Return=14.15f;
    public const float Drop=16.25f, Shower=17.45f;
    public static float Ease(float t,float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,t));
    public static float Beat(int i)=>5.72f+i*.88f;
    public static string Reply(int i){
        switch(i){
            case 0:return "我自己来。";
            case 1:return "是真心的。";
            case 2:return "灯留着。";
            case 3:return "我还记得。";
            case 4:return "明天见。";
            case 5:return "听见了。";
            default:return "替我关门吧。";
        }
    }
    public static bool Overhead(float t)=>t>=Wide && t<Return;
    public static float Release(float t)=>Ease(t,Drop,Shower);
    public static float Hush(RainRitual act){
        if(act.Stage==RainRitual.Act.Listen)return Ease(act.PageAge,0,.87f);
        if(act.Stage==RainRitual.Act.Choice)return 1;
        if(!act.Performing)return 0;
        float t=act.PageAge;
        return 1-.34f*(Ease(t,2.2f,6)-Ease(t,11,13.9f))-Ease(t,18.6f,Duration);
    }
    // The same attenuation covers both cuts. No white flash.
    public static float Blink(float t)=>Max(1-Ease(Abs(t-Wide),0,.49f),1-Ease(Abs(t-Return),0,.58f));
    public static Vector4 Weather(RainRitual act){
        if(act.Stage==RainRitual.Act.Confess)
            return new Vector4(.43f*Ease(act.SceneAge,0,2.1f),0,0,0);
        if(!act.Performing)return new Vector4(.52f*Hush(act),0,0,0);
        float t=act.PageAge;
        return new Vector4((.52f+.48f*Ease(t,0,1.38f))*(1-Ease(t,7,14.6f)),
            Ease(t,4.4f,7.3f)-Ease(t,14.2f,16.4f),
            Ease(t,8,13.2f)-Ease(t,16.8f,Duration),
            Lerp(28,490*IslandRelief.Reach,Ease(t,4.55f,13.4f)));
    }
    // Fly poses normally suppress grounded gestures. Drive the arms and
    // gaze directly, leaving the flight motor, foot contacts and partner alone.
    public static SpiritGestures.Pose Acting(float t,bool together){
        var pose=new SpiritGestures.Pose();
        float reach=Ease(t,14.6f,16.09f)-Ease(t,18.08f,20.13f);
        float other=together?Ease(t,14.98f,16.5f)-Ease(t,18.36f,20.29f):reach*.31f;
        float open=Ease(t,17.4f,19.62f)-Ease(t,20.27f,22.34f);
        float bow=Ease(t,0,.69f)-Ease(t,1.18f,2.79f);
        float catchDrop=Ease(t,15.45f,16.83f)-Ease(t,18.04f,19.56f);
        pose.right.Add(reach,74,39,-4,-10,6,48,.65f,16);
        pose.left.Add(other,68,42,-2,-11,4,50,.69f,18);
        pose.right.Add(catchDrop,0,0,0,5,0,22,.34f);
        pose.left.Add(catchDrop*other,0,0,0,6,0,17,.28f);
        pose.left.Add(open,35,7,42,-6,5,11,.77f);
        pose.right.Add(open,42,11,48,-5,-7,16,.87f);
        pose.bend=6*bow+4*reach-4*open;
        pose.twist=4*reach-3*open;pose.sway=-.45f*reach;
        pose.attention=Max(reach,Max(bow,open));
        pose.pitch=-12*bow-17*reach+8*open;
        pose.yaw=13*reach;
        pose.close=bow+.77f*(Ease(t,17.76f,18.33f)-Ease(t,18.62f,19.33f));
        pose.smile=Ease(t,16.27f,17.68f)-Ease(t,20.47f,22.36f);
        return pose;
    }
    public static float Turn(float t)=>115*(Ease(t,12.27f,14.94f)-Ease(t,19.03f,22.42f));
    // Keep the lower third clear for subtitles. The camera alone leaves the
    // close boom, never the character, and only while input is in dialogue.
    public static void Compose(RainRitual act,Vector3 p,float aspect,ref Vector3 eye,ref Vector3 focus,ref float lens){
        var tower=RainRitual.Bell(p);
        var up=Vector3.up;
        if(act.Stage==RainRitual.Act.Confess){
            float a=Ease(act.SceneAge,0,1.94f);
            float close=Ease(act.CloseAge,0,2.48f);
            float orbit=Ease(act.SceneAge,0,10);
            var wide=tower+new Vector3(-17-orbit*4,.3f+orbit*4,-26+orbit*2);
            var target=tower+new Vector3(-1.95f,2.66f,-3.8f);
            var knot=RainRitual.Start(p);
            var shoulder=Vector3.Lerp(p,knot,.42f)+new Vector3(-5.3f,1.07f,-4.8f);
            var hand=Vector3.Lerp(p,knot,.5f)+up*.48f;
            float portrait=Max(1,1.4f/Max(aspect,.65f));
            var look=Vector3.Lerp(target,hand,close);
            var from=Vector3.Lerp(wide,shoulder,close);
            eye=Vector3.Lerp(eye,look+(from-look)*portrait,a);
            focus=Vector3.Lerp(focus,look,a);
            lens=Lerp(lens,Lerp(56,43,close),a);
            return;
        }
        bool live=act.Performing && !act.Encore && act.PageAge<1.29f;
        if(act.Stage==RainRitual.Act.Listen || act.Stage==RainRitual.Act.Choice || live){
            // Sweep past the side of the loop between the knocks, then
            // let the second one land on the traveller's expression.
            float k=live?1:.83f*Ease(act.SceneAge,0,1.02f)+.17f*Ease(act.SceneAge,.78f,2.03f);
            var forward=Vector3.ProjectOnPlane(tower-p,up).normalized;
            var right=Vector3.Cross(up,forward);
            // Orbit instead of interpolating straight through the actor.
            float theta=k*2.68f;
            var offset=Sin(theta)*right-Cos(theta)*forward;
            var to=p+up*.96f+right*.13f;
            var start=focus;
            focus=Vector3.Lerp(start,to,k);
            eye=focus+offset*Lerp(FlightRules.Close*Cos(17*Deg2Rad),3.25f,k)
                +up*Lerp(FlightRules.Close*Sin(17*Deg2Rad),.56f,k);
            lens=Lerp(62,40,k);
        }
        if(act.Performing)Frame(act.PageAge,p,aspect,ref eye,ref focus,ref lens);
    }
    public static void Frame(float t,Vector3 p,float aspect,ref Vector3 eye,ref Vector3 focus,ref float fov){
        float blend=Ease(t,0,1.29f)-Ease(t,19.85f,Duration);
        var tower=RainRitual.Bell(p);
        Vector3 target,position;
        float lens;
        if(t<Wide){
            float k=Ease(t,1.25f,5.85f);
            target=Vector3.Lerp((p+tower)*.5f+Vector3.up*3.25f,tower+Vector3.up*5.55f,k);
            position=tower+new Vector3(12+6*k,9-6*k,-16-12*k);
            lens=53-6*k;
        }else if(t<Return){
            float k=InverseLerp(Wide,Return,t);
            position=Vector3.Lerp(new Vector3(-77,650,-260),new Vector3(-128,598,-296),k)*IslandRelief.Reach;
            target=new Vector3(-18,87,-16)*IslandRelief.Reach;
            lens=Max(62-2*k,2*Rad2Deg*Atan(.79f/Max(.65f,aspect)));
        }else{
            float k=Ease(t,Return,20.4f);
            var toBell=Vector3.ProjectOnPlane(tower-p,Vector3.up);
            if(toBell.sqrMagnitude<.01f)toBell=Vector3.forward;
            toBell.Normalize();
            var side=Vector3.Cross(Vector3.up,toBell);
            target=p+Vector3.up*Lerp(1.54f,1.12f,k);
            position=p+Vector3.up*(1.22f+.45f*k)-toBell*(2.63f+3*k)+side*(1.83f+1.35f*k);
            lens=42+9*k;
        }
        eye=Vector3.Lerp(eye,position,blend);
        focus=Vector3.Lerp(focus,target,blend);
        fov=Lerp(fov,lens,blend);
    }
}

// The shower follows the finale clock, including pauses, independently
// of the deliberate silence before the first drops.
internal sealed class RainSound : System.IDisposable {
    readonly AudioSource door,bronze,hiss;
    float previous=-1;
    bool paused;
    public RainSound(GameObject host){
        AudioSource Make(){
            var a=host.AddComponent<AudioSource>();
            a.playOnAwake=false;a.spatialBlend=0;
            return a;
        }
        door=Make();bronze=Make();hiss=Make();
        bronze.pitch=.57f;
        hiss.clip=Resources.Load<AudioClip>("Sound/World/Shower");
        hiss.loop=true;hiss.volume=0;
    }
    public bool Cross(float at,float t)=>previous<at && t>=at;
    public void Step(RainRitual act,bool pause,AudioClip wood,AudioClip metal,AudioClip bell,int ending,float volume){
        if(!act.Performing){
            if(previous>=0){door.Stop();bronze.Stop();hiss.Stop();previous=-1;}
            paused=false;
            return;
        }
        door.volume=bronze.volume=volume;
        if(pause!=paused){
            paused=pause;
            if(pause){door.Pause();bronze.Pause();hiss.Pause();}
            else{door.UnPause();bronze.UnPause();hiss.UnPause();}
        }
        if(pause)return;
        float t=act.PageAge;
        if(Cross(0,t))door.PlayOneShot(wood,.81f);
        if(Cross(RainFinale.Bronze,t))bronze.PlayOneShot(metal,.85f);
        if(Cross(11.96f,t))bronze.PlayOneShot(metal,.43f);
        if(Cross(RainFinale.Drop,t))door.PlayOneShot(bell,.29f);
        if(ending==2 && Cross(RainFinale.Drop+.38f,t))door.PlayOneShot(bell,.17f);
        if(Cross(RainFinale.Shower,t))hiss.Play();
        hiss.volume=.48f*volume*(RainFinale.Ease(t,RainFinale.Shower,18.68f)-RainFinale.Ease(t,20.4f,RainFinale.Duration));
        previous=t;
    }
    public void Dispose(){
        Object.Destroy(door);Object.Destroy(bronze);Object.Destroy(hiss);
    }
}
