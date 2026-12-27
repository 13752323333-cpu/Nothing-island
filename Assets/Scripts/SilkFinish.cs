using UnityEngine;

// The grove HDR camera yields to CloudSea at altitude. Keep the paper
// white and ink point on the view through that hand-off and on the cast
// selection page. The map and HUD are drawn independently afterwards.
[ExecuteAlways,DisallowMultipleComponent,RequireComponent(typeof(Camera))]
public sealed class SilkFinish : MonoBehaviour {
    Material finish;
    internal static void Attach(GameObject host){
        if(!host.TryGetComponent<SilkFinish>(out _))host.AddComponent<SilkFinish>();
    }
    void OnEnable(){
        if(finish)return;
        var shader=Resources.Load<Shader>("SilkFinish");
        if(shader && shader.isSupported)finish=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
    }
    void OnRenderImage(RenderTexture source,RenderTexture target){
        if(finish)Graphics.Blit(source,target,finish);
        else Graphics.Blit(source,target);
    }
    void OnDestroy()=>IslandResources.Free(finish);
}
