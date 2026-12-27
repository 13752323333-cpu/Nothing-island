using System;
using System.Threading.Tasks;
using UnityEngine;
using Object=UnityEngine.Object;

internal sealed class IslandNarrator : IDisposable {
    const string Preference="isle.narration";
    enum Mode { Speech, Captions, Off }
    enum Cue { Travel, Sight, Listen }
    Cue cue;
    Mode mode=(Mode)Mathf.Clamp(PlayerPrefs.GetInt(Preference,0),0,2);
    readonly WindStory story;
    public bool ReadyToAnswer=>mode!=Mode.Off && !Delivered && story.ReadyToAnswer;
    public bool CanCall=>mode!=Mode.Off && story.CanCall;
    public bool CanName=>mode!=Mode.Off && story.Letter.CanName;
    public bool Delivered=>story.Letter.Delivered;
    public bool LetterComplete=>Delivered && !story.Letter.InEnding;
    public void FinishAtThreshold()=>story.Letter.FinishAtThreshold();
    public bool Answer(){
        if(!ReadyToAnswer || !story.Answer())return false;
        Listen(WindLines.Reply);
        return true;
    }
    public bool Call(){
        if(!CanCall || !story.Call())return false;
        Listen(WindLines.FirstCall);
        return true;
    }
    public bool TakeName(){
        if(!CanName || !story.Letter.TakeName())return false;
        Listen(WindLines.MyName);
        return true;
    }
    readonly AudioSource voice;
    Task<float[]> synthesis;
    string rendering,requested,waiting;
    float wait,age,length,fade,away,duck;
    int origin;
    bool paused,fading,unavailable;
    public string Caption {get;private set;}
    internal bool RoomForSpeech=>mode==Mode.Speech && !unavailable && !paused && Caption==null && waiting==null && requested==null;
    public float Opacity=>Mathf.Min(fade,Mathf.Clamp01(Mathf.Min(age*5,(length-age)*2.5f)));
    public float Mix=>1-.48f*duck;
    public string Setting=>mode==Mode.Off?"旁白已关":mode==Mode.Captions?"仅字幕":unavailable?"旁白缺少语音":"旁白和字幕";

    public IslandNarrator(GameObject host,bool remember=false){
        story=new WindStory(remember);
        voice=host.AddComponent<AudioSource>();
        voice.playOnAwake=false;voice.spatialBlend=0;voice.priority=32;
    }
    public void Cycle(){
        Stop();requested=waiting=sceneVoice=null;
        mode=(Mode)(((int)mode+1)%3);
        PlayerPrefs.SetInt(Preference,(int)mode);PlayerPrefs.Save();
    }
    public void Listen(string line){
        if(mode==Mode.Off || line==null)return;
        if(line==waiting || (line==Caption && !fading))cue=Cue.Listen;
        else requested=line;
    }
    public void CloseLetter(){
        if(requested==TideMoment.LetterText)requested=null;
        if(waiting==TideMoment.LetterText)waiting=null;
        if(Caption==TideMoment.LetterText)fading=true;
    }
    void Stop(){
        if(voice){
            voice.Stop();
            var clip=voice.clip;
            voice.clip=null;
            if(clip)Object.Destroy(clip);
        }
        Caption=null;age=length=fade=away=0;fading=false;
    }
    void StartLine(float[] samples){
        Caption=waiting;waiting=null;age=0;fade=1;
        length=Mathf.Clamp(Caption.Length*.26f+1.2f,3.8f,11);
        if(samples!=null){
            var clip=AudioClip.Create("Wind",samples.Length,1,IslandVoice.Rate,false);
            if(clip.SetData(samples,0)){
                voice.clip=clip;length=clip.length+.38f;
                voice.volume=.84f;voice.Play();
            }else Object.Destroy(clip);
        }
        story.Started(Caption);
    }
    void Prepare(float dt,bool muted){
        // Keep a single job in flight. Only the latest request may use its
        // result. No Unity API access or audio device access on the worker.
        if(synthesis!=null && synthesis.IsCompleted){
            var task=synthesis;synthesis=null;
            if(task.IsFaulted || task.IsCanceled || task.Result==null){
                unavailable=true;
                Debug.LogWarning("离线中文旁白不可用，已切换到字幕。"+task.Exception?.GetBaseException().Message);
            }else if(waiting==rendering && !muted && mode==Mode.Speech)StartLine(task.Result);
        }
        if(waiting==null || Caption!=null)return;
        wait+=dt;
        if(WindLines.IsThought(waiting) || mode!=Mode.Speech || muted || unavailable || wait>3){
            StartLine(null);return;
        }
        if(synthesis!=null)return;
        string line=rendering=waiting;
        synthesis=Task.Run(()=>IslandVoice.Render(line.Replace('\n',' ')));
    }
    string sceneVoice;
    // Scripted dialogue stays on screen until acknowledged. Only Feng is
    // voiced. Never count a line interrupted by a scene as a heard keepsake.
    public void Step(WindStory.Visit visit,float dt,bool pause,bool crossing,bool muted,string scene=null){
        if(mode==Mode.Off)return;
        if(paused!=pause){
            paused=pause;
            if(voice.clip){
                if(pause)voice.Pause();else voice.UnPause();
            }
        }
        duck=Mathf.MoveTowards(duck,!pause && voice.clip && !muted?1:0,dt*(pause?3:voice.clip?5:1.35f));
        if(pause)return;
        if(sceneVoice!=scene){
            Stop();waiting=null;sceneVoice=scene;
            if(!string.IsNullOrEmpty(scene)){
                waiting=scene;cue=Cue.Listen;wait=0;origin=visit.place;
            }
        }
        if(scene!=null){
            // Suppress ambient requests during the exchange. A new request on
            // the first frame back (the key or bell) belongs to that frame.
            requested=null;
            if(Caption!=null){
                age+=dt;
                if(age>=length && (!voice.clip || !voice.isPlaying))Stop();
            }
            Prepare(dt,muted);
            return;
        }
        if(crossing)requested=null;
        string sight=story.Observe(crossing?null:visit.keepsake,dt);
        if(waiting!=null && (crossing || (origin!=visit.place && !story.Portable(waiting)) ||
            (cue==Cue.Sight && waiting!=visit.keepsake)))waiting=null;
        // Looking at a new object can replace ambient speech, but a deliberate
        // listen takes precedence. Never queue an object that has left view.
        bool automatic=requested==null && sight!=null && sight!=waiting &&
            (cue!=Cue.Listen || (Caption==null && waiting==null));
        if(automatic)requested=sight;
        if(Caption!=null){
            away=origin==visit.place?0:away+dt;
            fading|=crossing || requested!=null || (away>.48f && !story.Portable(Caption));
            if(fading){
                fade=Mathf.Max(0,fade-5*dt);
                voice.volume=.84f*fade;
                if(fade==0)Stop();
            }else{
                age+=dt;
                if(age>=length && (!voice.clip || !voice.isPlaying)){story.Finished(Caption);Stop();}
            }
        }
        string next=story.Step(visit,dt,crossing || Caption!=null || waiting!=null || requested!=null);
        if(requested!=null || next!=null){
            cue=automatic?Cue.Sight:requested!=null?Cue.Listen:Cue.Travel;
            waiting=requested??next;requested=null;
            origin=visit.place;wait=0;
        }
        Prepare(dt,muted);
    }
    public void Dispose(){
        Stop();
        if(voice)Object.Destroy(voice);
    }
}
