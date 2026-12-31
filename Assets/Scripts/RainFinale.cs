using UnityEngine;
using static UnityEngine.Mathf;

// One local clock for light, framing and sound. The traveller never leaves
// the rope. The wide shot looks down at the actual seven island positions.
internal static class RainFinale {
    public const float Duration=22.6f, Bronze=1.42f, Wide=5.15f, Return=14.15f;
    public const float Drop=16.25f, Shower=17.45f;
    public static float Ease(float t,float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,t));
    public static float Beat(int i)=>5.72f+i*.88f;
    // The four-sea cut uses the full wide shot without revealing a reply
    // from an island the traveller has not restored yet.
    internal static float Beat(RainStory story,int i){
        if(!story.Free(i))return -1;
        int ordinal=DewLedger.Count(story.Mask&((1<<i)-1));
        return Beat(0)+Spacing(story)*ordinal;
    }
    internal static float Spacing(RainStory story)=>(Beat(6)-Beat(0))/Max(1,story.Count-1);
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
        float Arc(float a,float b,float c,float d)=>Ease(t,a,b)-Ease(t,c,d);
        float listen=Arc(0,.76f,1.17f,2.52f);
        float ring=Arc(.63f,1.36f,1.53f,2.77f);
        float release=Arc(Bronze,1.78f,2.41f,3.91f);
        float turn=Arc(Return-.32f,14.87f,15.12f,16.33f);
        float open=Arc(Shower,19.64f,20.08f,22.21f);
        float first=Arc(14.55f,16,17.74f,19.51f);
        void Catch(ref SpiritGestures.Arm arm,float hit,float strength){
            // The gaze leads the shoulder. Turn the palm up just before
            // the drop, yield to contact, then unfold the fingers.
            float dt=hit-Drop;
            float raise=Arc(hit-1.66f,hit-.19f,hit+1.58f,hit+3.28f)*strength;
            float fold=Arc(hit-1.46f,hit-.43f,hit+1.31f,hit+3.12f)*strength;
            float cup=Arc(hit-1.08f,hit-.07f,hit+1.48f,hit+2.89f)*strength;
            float touch=Arc(hit,hit+.19f,hit+.26f,hit+.79f)*strength;
            float give=Arc(Shower+dt,19.29f+dt,20.17f+dt,Duration-.63f+dt);
            arm.Add(raise,74,0,-5,0,0,0,.13f,14);
            arm.Add(fold,0,39,0,0,0,36,.24f,4);
            arm.Add(cup,0,0,0,-9,5,29,.58f);
            arm.Add(touch,-5,-3,1,7,-3,-3,-.26f);
            arm.Add(give,39,9,47,-6,5,14,.78f);
        }
        pose.right.Add(ring,47,29,5,-5,3,16,.4f,9);
        pose.right.Add(release,16,7,26,8,5,14,.56f);
        pose.left.Add(listen,13,31,9,-8,-4,17,.32f);
        pose.left.Add(turn,12,27,5,-3,2,11,.21f,10);
        Catch(ref pose.right,Drop,1);
        Catch(ref pose.left,Drop+.38f,together?.95f:.29f);
        pose.bend=7*listen-4*release+4*first-5*open;
        pose.twist=-6*ring+6*release-7*turn+5*first-3*open;
        pose.sway=-.48f*first+.45f*turn+.38f*ring;
        pose.attention=Max(first,Max(listen,Max(turn,open)));
        pose.pitch=-10*listen-14*release-16*first+8*open;
        pose.yaw=7*ring-12*turn+14*first-(together?19:0)*Arc(16.19f,16.69f,17.2f,18.11f);
        pose.close=listen+.77f*Arc(17.76f,18.33f,18.62f,19.33f);
        pose.smile=Arc(16.28f,17.68f,20.43f,22.36f);
        pose.wing=.34f*release+.47f*open;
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
