#if UNITY_EDITOR
using UnityEngine;

// Same tailoring, articulated limbs, shoe buckles and fabric UVs as in town.
// Construct one resident without a day planner, player inventory or save.
public sealed class OpticsFixtures : System.IDisposable {
    readonly Islander resident;
    readonly IslandFolk village=new IslandFolk();
    public Transform Root=>resident.root;
    public Vector3 Eyes=>resident.Eyes;
    public OpticsFixtures(int island,Vector3 feet,float yaw,float clock){
        resident=village.ReviewResident(island);
        Root.SetPositionAndRotation(feet,Quaternion.Euler(0,yaw,0));
        resident.Pose(clock,1f/60,feet+Root.forward*2,false,0,false);
    }
    public void Dialogue(bool close,float aspect,out Vector3 eye,out Vector3 target,out float fov){
        village.ReviewDialogue(close);
        eye=target=Vector3.zero;
        village.Frame(aspect,ref eye,ref target,out fov);
    }
    public void Dispose()=>village.Dispose();
}

internal sealed partial class IslandFolk {
    internal Islander ReviewResident(int island){
        Index=island;
        return people[island]=new Islander(island,mat);
    }
    internal void ReviewDialogue(bool close)=>Showing=close?Page.Memory:Page.Welcome;
}

public sealed partial class IslandGame {
    public static void ReviewPicturePage(Camera camera,Spirit subject,string path){
        if(!Application.isBatchMode)throw new System.InvalidOperationException();
        var owner=new GameObject("Settings preview");owner.SetActive(false);
        var ui=owner.AddComponent<IslandGame>();
        ui.self=subject;ui.view=camera;ui.menu=true;ui.menuAnim=1;ui.menuTab=1;ui.picturePage=true;
        ui.showRate=true;
        for(int k=0;k<32;k++)ui.StepFrameRate(1f/60);
        if(ui.frameRateText==null || !ui.frameRateText.StartsWith("60 FPS"))
            throw new System.Exception("Frame counter");
        ui.showRate=false; // Never label a capture with a synthetic rate.
        var panel=EchoPanels.Open(path);
        try{
            panel.Capture("settings",camera,()=>{
                if(ui.text==null)ui.Styles();
                ui.DrawMenu(1280,720);
            });
        }finally{panel.Finish();DestroyImmediate(owner);}
    }
}
#endif
