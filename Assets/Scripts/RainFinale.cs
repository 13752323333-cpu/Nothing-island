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
        if(!act.Performing)return new Vector4(.52f*Hush(act),0,0,0);
        float t=act.PageAge;
        return new Vector4((.52f+.48f*Ease(t,0,1.38f))*(1-Ease(t,7,14.6f)),
            Ease(t,4.4f,7.3f)-Ease(t,14.2f,16.4f),
            Ease(t,8,13.2f)-Ease(t,16.8f,Duration),
            Lerp(28,535,Ease(t,4.55f,13.4f)));
    }
    // Fly poses normally suppress grounded gestures. Drive the arms and
    // gaze directly, leaving the flight motor, foot contacts and partner alone.
    public static SpiritGestures.Pose Acting(float t,bool together){
        var pose=new SpiritGestures.Pose();
        float reach=Ease(t,14.6f,16.09f)-Ease(t,18.08f,20.13f);
        float other=together?Ease(t,14.98f,16.5f)-Ease(t,18.36f,20.29f):reach*.31f;
        float open=Ease(t,17.4f,19.62f)-Ease(t,20.27f,22.34f);
        float bow=Ease(t,0,.69f)-Ease(t,1.18f,2.79f);
        pose.right.Add(reach,78,44,-9,-13,19);
        pose.left.Add(other,71,48,-7,-17,-18);
        pose.left.Add(open,40,10,52,-4,10);
        pose.right.Add(open,43,8,52,-5,-11);
        pose.attention=Max(reach,Max(bow,open));
        pose.pitch=-18*bow-23*reach+12*open;
        pose.yaw=13*reach;
        pose.close=bow+.77f*(Ease(t,17.76f,18.33f)-Ease(t,18.62f,19.33f));
        pose.smile=Ease(t,16.27f,17.68f)-Ease(t,20.47f,22.36f);
        return pose;
    }
    public static float Turn(float t)=>115*(Ease(t,12.27f,14.94f)-Ease(t,19.03f,22.42f));
    public static void Frame(float t,Vector3 p,float aspect,ref Vector3 eye,ref Vector3 focus,ref float fov){
        float blend=Ease(t,0,1.29f)-Ease(t,19.85f,Duration);
        var tower=RainRitual.Bell(p);
        Vector3 target,position;
        float lens;
        if(t<Wide){
            float k=Ease(t,1.25f,5.85f);
            target=Vector3.Lerp(p+Vector3.up*1.2f,tower+Vector3.up*5.3f,k);
            position=tower+new Vector3(-5-10*k,12-8*k,-15-21*k);
            lens=48+8*k;
        }else if(t<Return){
            float k=InverseLerp(Wide,Return,t);
            position=Vector3.Lerp(new Vector3(-77,650,-260),new Vector3(-128,598,-296),k);
            target=new Vector3(-18,87,-16);
            lens=Max(58-4*k,2*Rad2Deg*Atan(.75f/Max(.65f,aspect)));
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

// Foley only. Reuse the old door and bronze recordings; the shower is
// filtered noise with short, sparse impacts, made once per game.
internal sealed class RainSound : System.IDisposable {
    readonly AudioSource door,bronze,hiss;
    readonly AudioClip shower;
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
        var rng=new System.Random(7607);
        const int hz=22050;
        var data=new float[hz*5];
        float low=0,mid=0,drop=0;
        for(int j=0;j<data.Length;j++){
            float v=(float)rng.NextDouble()*2-1;
            low+=.065f*(v-low);mid+=.59f*(v-mid);
            drop*=.975f;
            if(rng.NextDouble()<.0017)drop=.09f+.46f*(float)rng.NextDouble();
            data[j]=(mid-low)*(.145f+drop)*Min(1,Min(j,data.Length-j)/420f);
        }
        shower=AudioClip.Create("第一场雨",data.Length,1,hz,false);
        shower.SetData(data,0);hiss.clip=shower;hiss.loop=true;
    }
    public bool Cross(float at,float t)=>previous<at && t>=at;
    public void Step(RainRitual act,bool pause,AudioClip wood,AudioClip metal,AudioClip bell,int ending){
        if(!act.Performing){
            if(previous>=0){door.Stop();bronze.Stop();hiss.Stop();previous=-1;}
            paused=false;
            return;
        }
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
        hiss.volume=.59f*(RainFinale.Ease(t,17.45f,18.68f)-RainFinale.Ease(t,20.4f,RainFinale.Duration));
        previous=t;
    }
    public void Dispose(){
        Object.Destroy(door);Object.Destroy(bronze);Object.Destroy(hiss);Object.Destroy(shower);
    }
}
