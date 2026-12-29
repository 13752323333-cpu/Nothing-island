using UnityEngine;

// The field book shows the in-game body and its fin shader. The preview
// camera sees one object only and is never left in the game camera list.
internal sealed partial class SkyCaravan {
    Body cover;
    Camera portrait;
    RenderTexture page;
    float lastPage=-99;
    int picture=-1;
    internal Texture Plate(bool fish,float t){
        const int layer=24;
        var at=new Vector3(4600,389,-4400);
        if(!portrait){
            cover=new Body(root,"云上图鉴");
            cover.at.gameObject.layer=layer;
            portrait=new GameObject("云上行记 · 观察镜").AddComponent<Camera>();
            portrait.enabled=false;portrait.transform.SetParent(root,false);
            portrait.clearFlags=CameraClearFlags.SolidColor;
            portrait.backgroundColor=new Color(.085f,.17f,.19f,0);
            portrait.cullingMask=1<<layer;
            portrait.nearClipPlane=.032f;portrait.farClipPlane=90;
            portrait.allowHDR=false;
            portrait.orthographic=true;
            page=new RenderTexture(1000,420,24,RenderTextureFormat.ARGB32){name="云上图鉴",antiAliasing=4};
            portrait.targetTexture=page;
        }
        int pick=fish?1:0;
        if(picture==pick && Mathf.Abs(t-lastPage)<1f/30 && page.IsCreated())return page;
        picture=pick;lastPage=t;
        portrait.orthographicSize=fish?1.39f:8.1f;
        var look=Quaternion.Euler(fish?21:26,180,0);
        portrait.transform.SetPositionAndRotation(at+look*Vector3.back*35,look);
        var pose=new RayVoyage.Frame{
            center=at+(fish?new Vector3(-.252f,-.246f,.07f):new Vector3(-1.65f,-1.8f,1.36f)),
            scale=1,rotation=Quaternion.Euler(fish?-6:0,(fish?-62:-32)+7*Mathf.Sin(t*.64f),fish?7:-5)
        };
        if(fish)Fish(cover,pose,0,t*3.72f,.52f,true);
        else{
            cover.Set(pose,mantle,ray);
            if(cover.view.HasPropertyBlock())cover.view.SetPropertyBlock(null);
        }
        var old=RenderTexture.active;
        try{portrait.Render();}
        finally{RenderTexture.active=old;cover.Hide();}
        return page;
    }
    void ClosePortrait(){
        if(portrait)portrait.targetTexture=null;
        if(page){page.Release();IslandResources.Free(page);}
    }
}
