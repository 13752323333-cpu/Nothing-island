using UnityEditor;

public static class FreeSeasReview {
    [MenuItem("Kongling/Review Rain Guardians")]
    public static void Capture(){
        FreeSeasFrames.Capture(root=>{
            var skin=new LumenShots.PosePreview(root);
            return (skin,skin.Sample);
        });
    }
}
