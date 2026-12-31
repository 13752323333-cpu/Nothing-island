using System;
using UnityEngine;
using UnityEngine.Video;

// Keep the flight motor, saves, encounters and narration completely idle
// during the opening. Replays begin and end in the offline pause menu.
public sealed partial class IslandGame {
    RainPrologue cinema;
    internal AudioClip OpeningVoice(string line)=>quiet?null:narrator?.Recording(line);
    internal bool CanWatchOpening=>enabled && menu && !room.Online && !takingPhoto && !ritual.Performing;
    void Start(){
        if(!Application.isPlaying || !view || !enabled || Application.isBatchMode)return;
        cinema=gameObject.AddComponent<RainPrologue>();
        cinema.Attach(this,view);
    }
}

[DisallowMultipleComponent]
public sealed class RainPrologue : MonoBehaviour {
    const string Seen="isle.prologue.third-knock.1";
    const float StallLimit=6;
    IslandGame game;
    Camera eye;
    VideoPlayer film;
    AudioSource rain,wind;
    int spoken;
    // Match the burned-in captions in Cinema/RainPrologue.js. The first
    // question comes from behind the door, not from Feng.
    static readonly float[] VoiceAt={0,5,11,16.32f,20.35f,23.42f,27,33.12f};
    Font letters;
    GUIStyle words;
    Vector3 pointer;
    float showControls;
    bool active,finishing,ended,failed,paused,oldPause,wasEnabled;
    int oldMask;
    CameraClearFlags oldClear;
    Color oldColor;
    float idle,elapsed,hold,fade,card=-1;
    long lastFrame;
    static readonly string[] Story={
        "门外……有人吗？",
        "在空灵岛，没说完的话，会沉进海里。",
        "七片海把它们送到云上的雨钟。",
        "钟一响，话就化作雨，落回窗前。",
        "有一夜，钟声停了。",
        "话积在钟里，慢慢洇成了墨。",
        "墨雨倒灌七海，缠住了岛上的生灵。",
        "我叫风。跟着这点光，去看看那只小兔吧。",
        "空 灵 岛    ·    第 三 声"
    };
    static readonly float[] At={0,4.8f,10.8f,16.2f,20,23.3f,26.8f,33,37,40};
    internal void Attach(IslandGame owner,Camera camera){
        game=owner;
        eye=camera;
        // Start at the root bridge with full control. The narrated film remains on the pause menu.
    }
    internal void Begin(){
        if(active || !game || !eye)return;
        active=true;
        spoken=0;
        finishing=ended=failed=paused=false;
        idle=elapsed=hold=fade=0;card=-1;lastFrame=-1;
        pointer=Input.mousePosition;showControls=4;
        wasEnabled=game.enabled;
        game.enabled=false;
        oldMask=eye.cullingMask;oldClear=eye.clearFlags;oldColor=eye.backgroundColor;
        eye.cullingMask=0;eye.clearFlags=CameraClearFlags.SolidColor;
        eye.backgroundColor=new Color(.015f,.046f,.086f);
        oldPause=AudioListener.pause;
        AudioListener.pause=true;
        try{
            rain=gameObject.AddComponent<AudioSource>();
            rain.playOnAwake=false;rain.ignoreListenerPause=true;rain.spatialBlend=0;
            film=gameObject.AddComponent<VideoPlayer>();
            film.playOnAwake=false;film.isLooping=false;film.waitForFirstFrame=true;
            film.source=VideoSource.Url;
            film.url=Application.streamingAssetsPath+"/RainPrologue.mp4";
            film.renderMode=VideoRenderMode.APIOnly;
            film.timeUpdateMode=VideoTimeUpdateMode.UnscaledGameTime;
            film.audioOutputMode=VideoAudioOutputMode.AudioSource;
            film.controlledAudioTrackCount=1;
            film.EnableAudioTrack(0,true);
            film.SetTargetAudioSource(0,rain);
            film.prepareCompleted+=Prepared;
            film.loopPointReached+=Complete;
            film.errorReceived+=Error;
            film.Prepare();
        }catch(Exception ex){Error(film,ex.Message);}
    }
    void Prepared(VideoPlayer source){
        if(active && !failed && !finishing && !paused)source.Play();
    }
    void Complete(VideoPlayer source){ended=true;}
    void Error(VideoPlayer source,string reason){
        if(!failed)Debug.LogWarning("Opening film unavailable. Continuing with subtitles. "+reason);
        failed=true;
    }
    void Release(){
        if(film){
            film.prepareCompleted-=Prepared;film.loopPointReached-=Complete;film.errorReceived-=Error;
            film.Stop();Destroy(film);film=null;
        }
        if(rain){rain.Stop();Destroy(rain);rain=null;}
    }
    void Narrate(float seconds){
        int line=spoken;
        while(line+1<VoiceAt.Length && seconds>=VoiceAt[line+1])line++;
        if(line==spoken)return;
        spoken=line;
        var take=game.OpeningVoice(Story[line]);
        if(!take)return;
        float offset=seconds-VoiceAt[line];
        if(offset>=take.length)return;
        if(!wind){
            wind=gameObject.AddComponent<AudioSource>();
            wind.playOnAwake=false;wind.ignoreListenerPause=true;
            wind.spatialBlend=0;wind.priority=32;wind.volume=.84f;
        }
        wind.Stop();wind.clip=take;wind.time=offset;wind.Play();
    }
    void Finish(){
        if(finishing)return;
        finishing=true;paused=false;
    }
    void Update(){
        if(!game)return;
        if(!active){
            if(game.CanWatchOpening && Input.GetKeyDown(KeyCode.F9))Begin();
            return;
        }
        float dt=Mathf.Min(.1f,Time.unscaledDeltaTime);
        if((pointer-Input.mousePosition).sqrMagnitude>9){
            pointer=Input.mousePosition;showControls=2;
        }else showControls-=dt;
        if(!finishing){
            hold=Input.GetKey(KeyCode.Space)?hold+dt:0;
            if(Input.GetKeyDown(KeyCode.Escape) || hold>=.7f || ended)Finish();
        }
        if(finishing){
            fade=Mathf.MoveTowards(fade,1,dt*3.4f);
            if(rain)rain.volume=1-fade;
            if(wind)wind.volume=.84f*(1-fade);
            return;
        }
        if(Input.GetKeyDown(KeyCode.P)){
            paused=!paused;
            if(wind){
                if(paused)wind.Pause();else wind.UnPause();
            }
            if(film && film.isPrepared){
                if(paused)film.Pause();else film.Play();
            }
        }
        if(paused)return;
        elapsed+=dt;
        if(card>=0){
            card+=dt;
            Narrate(card);
            if(card>=At[At.Length-1])Finish();
            return;
        }
        if(!failed && film && film.texture && film.frame>=0 && film.frame!=lastFrame){
            lastFrame=film.frame;idle=0;
            Narrate(lastFrame/24f);
        }else idle+=dt;
        if(!failed && idle<StallLimit && elapsed<50)return;
        // On a missing file, failed decoder or lost end callback the player
        // can still read the remaining lines. Never strand a black screen.
        card=lastFrame<0?0:Mathf.Max(0,lastFrame/24f-.5f);
        Release();
    }
    void Restore(){
        if(!active)return;
        active=false;
        if(wind){wind.Stop();Destroy(wind);wind=null;}
        AudioListener.pause=oldPause;
        if(eye){eye.cullingMask=oldMask;eye.clearFlags=oldClear;eye.backgroundColor=oldColor;}
        if(game)game.enabled=wasEnabled;
        Release();
    }
    void LateUpdate(){
        if(!active || !finishing || fade<1)return;
        Restore();
        if(PlayerPrefs.GetInt(Seen,0)==0){
            try{
                PlayerPrefs.SetInt(Seen,1);
                PlayerPrefs.Save();
            }catch(PlayerPrefsException){
                Debug.LogWarning("Unable to save opening preference. The opening may play again next launch.");
            }
        }
    }
    void OnDisable(){Restore();}
    void OnDestroy(){
        Restore();
        IslandResources.FreeRuntimeFont(letters);
    }
    void OnGUI(){
        if(!active || !game)return;
        if(words==null){
            letters=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Microsoft YaHei","PingFang SC","Noto Sans CJK SC","SimHei","Arial"},36);
            words=new GUIStyle(GUI.skin.label){font=letters,alignment=TextAnchor.MiddleCenter,fontSize=28,wordWrap=true};
            words.normal.textColor=new Color(1,.946f,.77f);
        }
        var matrix=GUI.matrix;var color=GUI.color;
        int depth=GUI.depth;
        try{
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            if(scale<=0)return;
            GUI.depth=-95;GUI.matrix=Matrix4x4.Scale(Vector3.one*scale);
            float w=Screen.width/scale,h=Screen.height/scale;
            void Shade(float alpha){
                GUI.color=new Color(.016f,.046f,.086f,alpha);
                GUI.DrawTexture(new Rect(0,0,w,h),Texture2D.whiteTexture);
                GUI.color=Color.white;
            }
            Shade(1);
            if(card>=0){
                int i=0;
                while(i<Story.Length-1 && card>=At[i+1])i++;
                float a=Mathf.Clamp01(2.5f*Mathf.Min(card-At[i],At[i+1]-card));
                GUI.color=new Color(1,1,1,a);
                GUI.Label(new Rect(80,h*.5f-60,w-160,120),Story[i],words);
            }else if(film && film.texture && lastFrame>=0){
                GUI.DrawTexture(new Rect(0,0,w,h),film.texture,ScaleMode.ScaleToFit,false);
            }else GUI.Label(new Rect(0,h*.5f-32,w,64),"空  灵  岛",words);
            if(paused){
                Shade(.54f);
                GUI.Label(new Rect(0,h*.5f-35,w,70),"P    继续播放",words);
            }
            if(!finishing && (showControls>0 || paused || hold>0)){
                GUI.color=new Color(.88f,.94f,1,.85f);
                words.fontSize=15;
                GUI.Label(new Rect(w-334,h-42,316,38),hold>0?"长按空格跳过    "+Mathf.RoundToInt(100*hold/.7f)+"%":paused?"P  继续    ·    Esc  跳过序章":"P  暂停    ·    Esc  跳过序章",words);
                words.fontSize=28;
            }
            if(finishing)Shade(fade);
        }finally{
            GUI.color=color;GUI.depth=depth;GUI.matrix=matrix;
        }
    }
}
