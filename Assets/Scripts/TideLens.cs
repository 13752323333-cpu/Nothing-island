using UnityEngine;

// Enabled only below the physical waterline, after the grove lighting pass.
[ExecuteAlways,RequireComponent(typeof(Camera))]
public sealed class TideLens : MonoBehaviour {
    Material lens;
    public void Show(float clock,float immersion,Color deep,Color light){
        if(!lens)lens=new Material(Resources.Load<Shader>("TideLens"));
        enabled=true;
        lens.SetColor("_Deep",deep);lens.SetColor("_Tint",light);
        lens.SetFloat("_T",clock);lens.SetFloat("_Wet",immersion);
        var cam=GetComponent<Camera>();
        float k=Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*.5f);
        lens.SetVector("_Right",transform.right*cam.aspect*k);
        lens.SetVector("_Up",transform.up*k);
        lens.SetVector("_Look",transform.forward);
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
