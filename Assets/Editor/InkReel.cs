using System;
using UnityEngine;

// Camera.Render can reuse a skinned mesh within a single Editor frame.
// Sample the same skin preview as the character turntable on every exposure.
public static class InkReel {
    static (IDisposable lifetime,Action bake) Skin(Transform rig){
        var skin=new LumenShots.PosePreview(rig);
        return (skin,skin.Sample);
    }
    public static void Combat(){
        InkEffectChecks.Verify();
        Wheel();
    }
    public static void Wheel()=>IslandGame.CaptureWheel(Skin);
    public static void Bestiary()=>IslandGame.CaptureWheel(Skin,false,true);
    public static void Controls()=>IslandGame.CaptureWheel(Skin,true);
    public static void Stills(){
        InkEffectChecks.Stress();
        InkEffectChecks.Record(false,Skin);
    }
    public static void Film()=>InkEffectChecks.Record(true,Skin);
}
