using UnityEngine;

// Append after the underwater lens only while changing water volumes.
[DisallowMultipleComponent,RequireComponent(typeof(Camera))]
public sealed class SpringMist : MonoBehaviour {
    Material mist;
    public bool Show(float amount,float time){
        if(amount<=0){enabled=false;return false;}
        if(!mist){
            var shader=Resources.Load<Shader>("SpringMist");
            if(!shader || !shader.isSupported){enabled=false;return false;}
            mist=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
        }
        mist.SetFloat("_Crossing",amount);
        mist.SetFloat("_Clock",time);
        enabled=true;
        return true;
    }
    void OnRenderImage(RenderTexture source,RenderTexture target){
        if(mist)Graphics.Blit(source,target,mist);
        else Graphics.Blit(source,target);
    }
    void OnDestroy(){
        if(!mist)return;
        if(Application.isPlaying)Destroy(mist);else DestroyImmediate(mist);
    }
}
