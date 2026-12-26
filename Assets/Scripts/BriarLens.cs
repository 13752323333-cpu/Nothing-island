using UnityEngine;

// Submit once per actual camera render. A forest may receive several
// physics steps (or a photo and a map preview) in one rendered frame.
[ExecuteAlways,DisallowMultipleComponent]
internal sealed class BriarLens : MonoBehaviour {
    internal BriarField field;
    Camera eye;
    void OnPreCull(){
        if(!eye)eye=GetComponent<Camera>();
        field?.Render(eye);
    }
}
