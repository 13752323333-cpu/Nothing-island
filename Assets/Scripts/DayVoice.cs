using System.Threading.Tasks;
using UnityEngine;

public sealed partial class IslandGame {
    readonly DayVoice neighbours=new DayVoice();
}

// Villagers use offline Mandarin synthesis and share the narration setting.
// Only an audible, current phrase can start. No recordings or background
// work accumulate when the listener leaves the room or skips ahead.
internal sealed class DayVoice : System.IDisposable {
    AudioSource source;
    Task<float[]> take;
    string recorded,last;
    int by;
    bool silent;

    internal static float Pitch(int id)=>id switch{0=>1.04f,1=>.913f,2=>.83f,3=>1.113f,4=>.794f,5=>.976f,_=>.88f};
    internal static float[] Render(int who,string line){
        float pitch=Pitch(who);
        int rate=(pitch<.9f?2:who==5?0:1)+(line.Length>15?1:0);
        try{
            var pcm=IslandVoice.Render(line,rate);
            if(pcm!=null && pcm.Length>IslandVoice.Rate*pitch*3.66f)
                pcm=IslandVoice.Render(line,rate+2);
            return pcm;
        }catch(System.Exception){return null;}
    }
    void Stop(){
        if(!source || !source.clip)return;
        var clip=source.clip;
        source.Stop();source.clip=null;
        IslandResources.Free(clip);
    }
    internal void Hear(IslandFolk people,Transform camera,float gain){
        if(silent)return;
        int id=people?.Speaker??-1;
        bool current=id>=0 && gain>.001f && people.Chatting;
        Vector3 at=default;
        if(current){
            at=(people.Index==id?people.Actor:people.Guest).Face;
            current=(camera.position-at).sqrMagnitude<9.5f*9.5f;
        }
        string line=current?people.Said:null;
        if(line!=last){
            Stop();last=null;
        }
        if(take!=null && take.IsCompleted){
            var pcm=take.Result;
            take=null;
            if(pcm==null){silent=true;return;}
            if(line==recorded && by==id && people.PhraseAge<1.17f){
                if(!source){
                    source=new GameObject("邻里闲谈").AddComponent<AudioSource>();
                    source.playOnAwake=false;
                    source.spatialBlend=.82f;source.dopplerLevel=0;
                    source.priority=118;source.rolloffMode=AudioRolloffMode.Linear;
                    source.minDistance=2;source.maxDistance=10;
                }
                var clip=AudioClip.Create("闲谈 · "+IslandFolk.Names[id],pcm.Length,1,IslandVoice.Rate,false);
                if(!clip.SetData(pcm,0)){IslandResources.Free(clip);silent=true;return;}
                Stop();source.clip=clip;
                source.pitch=Mathf.Max(Pitch(id),clip.length/(3.98f-people.PhraseAge));
                source.transform.position=at;
                source.volume=.49f*gain;
                source.Play();
            }
        }
        if(!current)return;
        if(source && source.clip){
            source.transform.position=at;
            float distance=Vector3.Distance(camera.position,at);
            source.volume=.49f*gain*Mathf.InverseLerp(9.5f,6,distance)*
                Mathf.InverseLerp(4,3.87f,people.PhraseAge);
        }
        if(take==null && line!=last && people.PhraseAge<.68f){
            last=recorded=line;by=id;
            take=Task.Run(()=>Render(id,line));
        }
    }
    public void Dispose(){
        Stop();
        if(source)IslandResources.Free(source.gameObject);
    }
}
