using UnityEngine;

// A single continuous breath. The returning sound has its own position and
// gain, so moving out of the whale's company silences only the reflection.
public sealed partial class DeepSea {
    bool answered;
    float joining=-1;
    Transform companion;
    WhaleBody adultBody,calfBody;
    AudioClip calfCall;
    Vector3 reflection;
    internal bool Duet=>Active && Isle==TideMoment.Whale && joining>=0;
    internal void WelcomeAnswer(){
        if(!Active || Isle!=TideMoment.Whale || Duet)return;
        joining=0;
        calfBody.Reset();
        companion.gameObject.SetActive(true);
    }
    void FollowSong(float t,float dt){
        // One luminous line runs from the eye to the tail in the one-beat
        // delay. All seven lights change colour together on the answer.
        mat.SetVector("_Song",new Vector4(voicePhase,Story.Echoing?1:0,EchoWindow?1:0,Duet?1:0));
        if(!Duet)return;
        var adult=animals[0];
        joining=Mathf.Min(8,joining+dt);
        float f=Mathf.SmoothStep(0,1,Mathf.Clamp01(joining/5.2f));
        var day=Habits?.Get(InkId.Of(InkId.Ocean,isle,512),AnimalKind.Whale);
        float wave=(day?.travel??t)*.72f;
        Vector3 beside=-adult.right*(7.07f+.58f*Sin(wave*.47f))-adult.forward*(1.11f+1.78f*Sin(wave));
        beside+=Y*(2.077f+1.037f*Sin(wave*1.78f));
        var approach=-adult.forward*14+Y*7.36f-adult.right*2.52f;
        var pos=adult.localPosition+beside+approach*(1-f);
        // Use the same current as its parent. Ease through the tight turns.
        var heading=Quaternion.LookRotation(adult.forward+adult.right*(.42f*(1-f))+
            Y*(.183f*Mathf.Cos(wave*1.78f)-.27f*(1-f)));
        if(day!=null){
            pos=day.Drift(Origin+pos,lastVisitor,.96f*f)-Origin;
            heading*=Quaternion.Euler(day.Nod*.39f,0,day.Tilt);
        }
        if(joining<=dt){
            companion.localPosition=pos;
            companion.localRotation=heading;
        }else{
            float factor=1-Mathf.Exp(-2.98f*dt);
            companion.localPosition=Vector3.Lerp(companion.localPosition,pos,factor);
            companion.localRotation=Quaternion.Slerp(companion.localRotation,heading,factor);
        }
        companion.localScale=Vector3.one*Mathf.SmoothStep(.008f,.914f,joining/1.31f);
        calfBody.Swim(t,companion.position,companion.rotation,lastVisitor,partner,adultBody);
        day?.Swim(Habits,companion,companion.TransformPoint(-.682f*Z),
            Mathf.Max(.22f,3.46f*companion.localScale.x),"小星纹鲸");
        if(answer)answer.transform.position=Vector3.Lerp(reflection,Mouth(true),f);
    }
    // Visual and silent play use the same response window as the second voice.
    internal bool EchoWindow=>Active && Isle==TideMoment.Whale && Story.Echoing &&
        voicePhase>=1.15f && voicePhase<4;
    void MakeVoice(){
        // Clone the mesh before attaching the adult's audio emitter.
        companion=Object.Instantiate(animals[0],root);
        companion.name="晚到一拍";
        var milk=new MaterialPropertyBlock();
        milk.SetFloat("_Calf",1);
        companion.GetComponent<Renderer>().SetPropertyBlock(milk);
        companion.gameObject.SetActive(false);
        adultBody=new WhaleBody(animals[0]);
        calfBody=new WhaleBody(companion);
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
        reflection=answer.transform.position;
        calfCall=Resources.Load<AudioClip>("Sound/Foley/Whales1");
    }
    void Sing(float dt){
        voicePhase+=dt;
        if(!voice){voicePhase%=6;return;}
        voice.transform.position=Mouth(false);
        if(!Duet)answer.transform.position=reflection;
        if(voicePhase>=6){
            if(answer.isPlaying)answer.Stop();
            voicePhase=0;answered=false;voice.Play();
        }
        if(!Story.Echoing){
            if(answer.isPlaying)answer.Stop();
            answered=false;
        }else if(!answered && voicePhase>=1.15f && voicePhase<4){
            // Finish the current echo before the calf takes over. A diver
            // entering mid-phrase hears only the remaining part of the call.
            answer.clip=Duet && calfCall?calfCall:whaleCall;
            answer.pitch=answer.clip==whaleCall?.96f:answer.clip.length/3f;
            answer.time=(voicePhase-1.15f)*answer.pitch;
            answer.Play();answered=true;
        }
        voice.volume=.174f*EffectsVolume;
        float response=answer.clip==whaleCall?.104f:.247f;
        answer.volume=response*EffectsVolume*Mathf.Clamp01((13-Story.Distance)*.25f);
    }
}
