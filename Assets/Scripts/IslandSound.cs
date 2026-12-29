using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// One bank per journey. Positions belong to the world, never to a pooled
// visual prop. Playing a new variation cannot detune a previous sound.
internal sealed class IslandSound : System.IDisposable {
    // The finale schedules its shower separately on the exact frame of the first rain.
    internal enum Bed { Boughs,Lapping,Brook,Cascade,Abyss,Thermal,Crickets }
    internal enum Fx {
        Finch,Frog,Swift,Flap,Nose,Fawn,Hare,Owl,Fox,Bee,Whales,Shoal,Wings,
        Ripple,Splash,Bubbles,Leaves,Grass,Bark,Rock,Litter,Paper,Axle,Cloth,Keys,Drops,
        Clock,Ceramic,Fire,String,Quill,Swoop,Chop,
        Stroke,Oar,Shutter,Drum,Twig,Soil,Rigging,Bamboo,Chimes,Hoof,Thunder,
        Mantle,Dart,Dorsal,Ray,Turtle,Fluke,Reed,
        InkCrag,InkGale,InkReef,BladeCast,LanceCast,TwinCast,MaulCast,ArrowCast,FanCast,CaneCast,
        ShieldClasp,TrueClasp,ShellRupture,SharpHit,MaulHit
    }
    internal const int RimStart=33;
    internal static readonly string[] Titles={
        "Fir","Birch","Banyan","Cherry","Redwood","Mirage","Cove",
        "Wind","Petal","Spring","Orbit","Drift",
        "G0","G1","G2","G3","G4","G5","G6","G7","G8","G9","G10","G11","G12","G13",
        "Tide0","Tide1","Tide2","Tide3","Tide4","Tide5","Tide6",
        "Rim0","Rim1","Rim2","Rim3","Rim4","Rim5","Rim6","Rim7","Rim8",
        "Rim9","Rim10","Rim11","Rim12","Rim13","Rim14","Rim15","Rim16","Rim17"
    };
    sealed class Channel {
        internal AudioSource player;
        internal AudioLowPassFilter filter;
        internal float gain,want,pitch=1;
        internal Vector3 at;
        internal int track=-1;
    }
    // An animal rustling in the grass must not silence either traveller's
    // next step. Keep the repetition limit per cause, but vary takes together.
    enum Cause { World,Player,Guest,Action }
    sealed class SoundSet {
        internal readonly List<AudioClip> clips=new List<AudioClip>();
        internal readonly double[] next=new double[(int)Cause.Action+1];
        internal int last=-1;
    }
    readonly Transform root;
    const int ActionSlots=4,MotionSlots=2,WorldSlots=8;
    readonly Channel[] music=new Channel[2],beds=new Channel[7],
        effects=new Channel[ActionSlots+MotionSlots+WorldSlots];
    readonly SoundSet[] sounds=new SoundSet[System.Enum.GetValues(typeof(Fx)).Length];
    readonly System.Random random=new System.Random(152857);
    int requested=-1,playing=-1;
    // Small frame deltas must still advance cooldowns after a long journey.
    double elapsed;
    float dwell,mix,submerged;
    Vector3 ear;
    float environment=1;
    bool paused;
    public IslandSound(Transform host){
        root=new GameObject("群岛 · 声音").transform;
        root.SetParent(host,false);
        Channel Make(string name,int priority,bool loop){
            var go=new GameObject(name);
            go.transform.SetParent(root,false);
            var s=go.AddComponent<AudioSource>();
            s.playOnAwake=false;s.loop=loop;s.volume=0;s.priority=priority;
            s.dopplerLevel=0;s.rolloffMode=AudioRolloffMode.Linear;
            s.reverbZoneMix=0;s.minDistance=3;
            return new Channel{player=s};
        }
        for(int i=0;i<music.Length;i++){
            var c=music[i]=Make("配乐 "+i,48,true);
            c.filter=c.player.gameObject.AddComponent<AudioLowPassFilter>();
            c.filter.cutoffFrequency=22000;c.filter.lowpassResonanceQ=1;
            c.filter.enabled=false;
        }
        for(int i=0;i<beds.Length;i++){
            string name=((Bed)i).ToString();
            var c=beds[i]=Make(name,100,true);
            c.player.clip=Resources.Load<AudioClip>("Sound/World/"+name);
            c.player.spatialBlend=i>=1&&i<=3?1:0;
        }
        for(int i=0;i<effects.Length;i++)effects[i]=Make("近声 "+i,112,false);
        for(int i=0;i<sounds.Length;i++)sounds[i]=new SoundSet();
        foreach(var clip in Resources.LoadAll<AudioClip>("Sound/Foley")){
            if(System.Enum.TryParse(clip.name.TrimEnd('0','1','2','3','4','5','6','7','8','9'),out Fx kind))
                sounds[(int)kind].clips.Add(clip);
        }
    }
    public float Range(float low,float high)=>Lerp(low,high,(float)random.NextDouble());
    public void Begin(Vector3 listener,float dt,float ambience,bool pause){
        elapsed+=dt;ear=listener;paused=pause;
        environment=ambience;
        foreach(var c in beds)c.want=0;
        foreach(var c in effects)if(c.player.isPlaying)c.player.volume=c.gain*environment;
    }
    // A reply to a button press has its own cooldown. A chime swaying in
    // the wind must never swallow the player's answer to that same bell.
    public void Reply(Fx kind,Vector3 point,float gain,float distance=16,float interval=.12f,float pitch=1){
        Emit(kind,point,gain,distance,interval,pitch,false,Cause.Action);
    }
    public void Motion(bool remote,Fx kind,Vector3 point,float gain,float distance,float interval,float pitch=1){
        Emit(kind,point,gain,distance,interval,pitch,false,remote?Cause.Guest:Cause.Player);
    }
    public void Play(Fx kind,Vector3 point,float gain,float distance=16,float interval=.12f,float pitch=1,bool direct=false){
        Emit(kind,point,gain,distance,interval,pitch,direct,direct?Cause.Action:Cause.World);
    }
    void Emit(Fx kind,Vector3 point,float gain,float distance,float interval,float pitch,bool direct,Cause cause){
        if(environment<.001f || gain<=0 || (!direct && (paused || (point-ear).sqrMagnitude>=distance*distance)))return;
        var set=sounds[(int)kind];
        // A source with its own contact latch passes zero. It neither
        // consumes nor resets the cooldown for another source of this kind.
        if((interval>0 && set.next[(int)cause]>elapsed) || set.clips.Count==0)return;
        bool reply=cause==Cause.Action;
        Channel c=null;
        // Keep room for both travellers and a whole three-bell gate
        // over a previous reply, without cutting a sounding tail.
        const int shared=ActionSlots+MotionSlots;
        if(reply){
            for(int j=0;j<ActionSlots;j++)
                if(!effects[j].player.isPlaying){c=effects[j];break;}
        }else if(cause==Cause.Player || cause==Cause.Guest){
            var step=effects[cause==Cause.Player?ActionSlots:ActionSlots+1];
            if(!step.player.isPlaying)c=step;
        }
        if(c==null)for(int j=shared;j<effects.Length;j++){
            if(!effects[j].player.isPlaying){c=effects[j];break;}
        }
        if(c==null)return;
        int pick=random.Next(set.clips.Count);
        if(pick==set.last && set.clips.Count>1)pick=(pick+1)%set.clips.Count;
        set.last=pick;
        if(interval>0)set.next[(int)cause]=elapsed+interval;
        var s=c.player;
        s.priority=reply?64:cause==Cause.World?112:88;
        s.transform.position=point;s.spatialBlend=direct?0:1;
        s.maxDistance=distance;
        s.clip=set.clips[pick];
        s.pitch=pitch*Range(.955f,1.045f);
        c.gain=gain*Range(.87f,1);
        s.volume=c.gain*environment;
        s.Play();
    }
    public void BedAt(Bed id,float gain,Vector3 point=default,float radius=30,float pitch=1){
        var c=beds[(int)id];
        if(gain<=c.want)return;
        c.want=gain;c.pitch=pitch;c.at=point;
        c.player.maxDistance=radius;
    }
    public void End(float dt,int theme,float volume,float depth){
        // Debounce narrow shore boundaries and fly-overs. A third request
        // waits for an empty deck instead of cutting a sounding tail.
        if(requested!=theme){requested=theme;dwell=0;}
        dwell+=dt;
        if(playing<0 || dwell>.72f)playing=requested;
        int match=-1,idle=-1;
        for(int i=0;i<2;i++){
            if(music[i].track==playing)match=i;
            if(music[i].track<0)idle=i;
        }
        if(match<0 && idle>=0 && volume>0){
            var c=music[idle];
            var clip=Resources.Load<AudioClip>("Sound/Score/"+Titles[playing]);
            if(clip){
                c.track=playing;c.player.clip=clip;c.player.volume=0;
                c.player.Play();match=idle;
            }
        }
        // If we must reclaim a deck mid-transition, sustain the stronger
        // voice while the weaker one fades. Never make a hole in the mix.
        bool changing=match<0 && idle<0 && volume>0;
        if(changing)match=music[0].gain>music[1].gain?0:1;
        mix=Lerp(mix,volume,1-Exp(-dt*6));
        submerged=MoveTowards(submerged,depth,dt*1.6f);
        for(int i=0;i<2;i++){
            var c=music[i];if(c.track<0)continue;
            bool selected=i==match;
            c.gain=MoveTowards(c.gain,selected?1:0,dt*(changing?1.65f:.38f));
            c.player.volume=Sin(c.gain*PI*.5f)*mix;
            if(!selected && c.gain==0){
                c.player.Stop();c.player.clip=null;c.track=-1;continue;
            }
            c.filter.enabled=submerged>.01f;
            if(c.filter.enabled)c.filter.cutoffFrequency=22000*Pow(c.track>=26 && c.track<RimStart?.22f:.068f,submerged);
            if(mix<.0001f && volume==0 && c.player.isPlaying)c.player.Pause();
            else if(volume>0 && !c.player.isPlaying)c.player.UnPause();
        }
        foreach(var c in beds){
            var s=c.player;
            if(!s.clip)continue;
            float target=c.want*environment;
            c.gain=Lerp(c.gain,target,1-Exp(-dt*4.4f));
            if(c.gain<.0002f && target==0){
                if(s.isPlaying)s.Stop();
                c.gain=0;continue;
            }
            if(s.spatialBlend>0)s.transform.position=c.at;
            s.volume=c.gain;s.pitch=Lerp(s.pitch,c.pitch,1-Exp(-dt*5));
            if(!s.isPlaying)s.Play();
        }
    }
    public void Dispose(){
        if(!root)return;
        root.gameObject.SetActive(false);
        Object.Destroy(root.gameObject);
    }
}
