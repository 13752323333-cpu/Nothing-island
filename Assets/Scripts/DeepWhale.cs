using UnityEngine;

// A single continuous breath. The returning sound has its own position and
// gain, so moving out of the whale's company silences only the reflection.
public sealed partial class DeepSea {
    bool answered;
    // Visual and silent play use the same response window as the second voice.
    internal bool EchoWindow=>Active && Isle==TideMoment.Whale && Story.Echoing &&
        voicePhase>=1.15f && voicePhase<4;
    void MakeVoice(){
        if(!Application.isPlaying)return;
        const int rate=22050;
        var data=new float[rate*3];
        double phase=0;
        for(int j=0;j<data.Length;j++){
            float u=(float)j/data.Length;
            float pitch=157+156*Mathf.Sin(4.5f*u-.14f)+23*Mathf.Cos(12*u)+4*Mathf.Sin(42*u);
            phase+=2*System.Math.PI*System.Math.Max(78,pitch)/rate;
            float breath=Mathf.Sin(Mathf.PI*u);
            data[j]=breath*breath*(float)(.49*System.Math.Sin(phase)+
                (.15+.09*breath)*System.Math.Sin(phase*2.013)+.06*System.Math.Sin(phase*3.01));
        }
        whaleCall=AudioClip.Create("独唱",data.Length,1,rate,false);
        whaleCall.SetData(data,0);
        AudioSource Place(Transform parent,string title,Vector3 offset){
            var a=new GameObject(title).AddComponent<AudioSource>();
            a.transform.SetParent(parent,false);a.transform.localPosition=offset;
            a.clip=whaleCall;a.playOnAwake=false;a.spatialBlend=.8f;a.dopplerLevel=0;
            a.minDistance=11;a.maxDistance=108;a.rolloffMode=AudioRolloffMode.Linear;
            return a;
        }
        voice=Place(animals[0],"歌声",Vector3.zero);
        answer=Place(root,"回声",new Vector3(-16,altar.y+12,-10));
        answer.pitch=.96f;
    }
    void Sing(float dt){
        voicePhase+=dt;
        if(!voice){voicePhase%=6;return;}
        if(voicePhase>=6){
            voicePhase=0;answered=false;voice.volume=.62f;voice.Play();
        }
        if(!Story.Echoing){
            if(answer.isPlaying)answer.Stop();
            answered=false;
        }else if(!answered && voicePhase>=1.15f && voicePhase<4){
            answer.time=voicePhase-1.15f;answer.Play();answered=true;
        }
        answer.volume=.37f*Mathf.Clamp01((13-Story.Distance)*.25f);
    }
}
