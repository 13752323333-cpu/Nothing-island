using UnityEngine;

// Enabled only below the physical waterline, after the grove lighting pass.
[ExecuteAlways,RequireComponent(typeof(Camera))]
public sealed class TideLens : MonoBehaviour {
    Material lens;
    public void Show(float immersion){
        if(!lens)lens=new Material(Resources.Load<Shader>("TideLens"));
        enabled=true;
        lens.SetFloat("_Wet",immersion);
    }
    void OnRenderImage(RenderTexture source,RenderTexture target){
        if(lens && lens.shader.isSupported)Graphics.Blit(source,target,lens);
        else Graphics.Blit(source,target);
    }
    void OnDestroy(){
        if(!lens)return;
        if(Application.isPlaying)Destroy(lens);else DestroyImmediate(lens);
    }
}
