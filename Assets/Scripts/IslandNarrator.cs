using System;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

// Private, pre-rendered lines. Text is the key so a script edit cannot play
// a take belonging to a different branch. The public build can omit this bank.
internal sealed class FengRecordings {
    const string Folder="FengVoice/";
    readonly Dictionary<string,string> cues=new Dictionary<string,string>(StringComparer.Ordinal);
    internal FengRecordings(){
        var index=Resources.Load<TextAsset>(Folder+"Cues");
        if(!index)return;
        using var reader=new System.IO.StringReader(index.text);
        int number=0;
        for(string line=reader.ReadLine();line!=null;line=reader.ReadLine()){
            number++;
            if(line.Length>0)cues.Add(line,Folder+number.ToString("D4"));
        }
    }
    internal AudioClip Find(string text){
        if(text==null || WindLines.IsThought(text))return null;
        return cues.TryGetValue(text.Replace('\n',' '),out var path)?Resources.Load<AudioClip>(path):null;
    }
    internal IEnumerable<string> Lines=>cues.Keys;
}

internal sealed class IslandNarrator : IDisposable {
    readonly FengRecordings takes=new FengRecordings();
    internal AudioClip Recording(string text)=>mode==Mode.Speech?takes.Find(text):null;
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
    string requested,waiting;
    float age,length,fade,away,duck;
    int origin;
    bool paused,fading;
    public string Caption {get;private set;}
    internal bool RoomForSpeech=>mode==Mode.Speech && !paused && Caption==null && waiting==null && requested==null;
    public float Opacity=>Mathf.Min(fade,Mathf.Clamp01(Mathf.Min(age*5,(length-age)*2.5f)));
    public float Mix=>1-.48f*duck;
    public string Setting=>mode==Mode.Off?"旁白已关":mode==Mode.Captions?"仅字幕":"旁白和字幕";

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
            voice.clip=null;
        }
        Caption=null;age=length=fade=away=0;fading=false;
    }
    // Feng only uses her recorded performance. A missing clip still advances
    // the story with its original caption, even on machines with system TTS.
    void PlayWaiting(bool muted){
        if(waiting==null || Caption!=null)return;
        Caption=waiting;waiting=null;age=0;fade=1;
        length=Mathf.Clamp(Caption.Length*.26f+1.2f,3.8f,11);
        var recording=muted?null:Recording(Caption);
        if(recording){
            voice.clip=recording;length=recording.length+.38f;
            voice.volume=.84f;voice.Play();
        }
        story.Started(Caption);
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
                waiting=scene;cue=Cue.Listen;origin=visit.place;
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
            PlayWaiting(muted);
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
            origin=visit.place;
        }
        PlayWaiting(muted);
    }
    public void Dispose(){
        Stop();
        if(voice)Object.Destroy(voice);
    }
}
