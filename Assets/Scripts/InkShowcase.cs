using UnityEngine;
using static UnityEngine.Mathf;

// This camera is never left enabled in the world. The preview shares the
// atelier layer, but is hundreds of metres away from all other portraits.
internal sealed class InkShowcase : System.IDisposable {
    const int Studio=24;
    readonly Material material;
    readonly Camera lens;
    readonly MeshFilter item;
    internal readonly RenderTexture Image;
    int model;
    float angle=float.NaN;
    internal InkShowcase(){
        material=new Material(Resources.Load<Shader>("DewJewel"));
        lens=new GameObject("村民货架 · 鉴赏").AddComponent<Camera>();
        lens.enabled=false;lens.cullingMask=1<<Studio;
        lens.clearFlags=CameraClearFlags.SolidColor;lens.backgroundColor=Color.clear;
        lens.allowHDR=false;lens.orthographic=true;
        lens.nearClipPlane=.02f;lens.farClipPlane=12;
        lens.transform.SetPositionAndRotation(Vector3.down*431+Vector3.forward*4,Quaternion.Euler(0,180,0));
        Image=new RenderTexture(448,672,24,RenderTextureFormat.ARGB32){name="卷轴与武器 · 鉴赏",antiAliasing=2};
        lens.targetTexture=Image;
        var go=new GameObject("案上陈列"){layer=Studio};
        go.SetActive(false);
        item=go.AddComponent<MeshFilter>();
        var surface=go.AddComponent<MeshRenderer>();
        surface.sharedMaterial=material;
        surface.receiveShadows=false;
        surface.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    internal void Turn(int id,bool arm,float yaw){
        int key=arm?id:-id;
        if(key!=model){
            IslandResources.Free(item.sharedMesh);
            item.sharedMesh=arm?InkArsenal.Forge(id,true):InkScrollwork.Make(id);
            model=key;angle=float.NaN;
        }
        if(angle==yaw && Image.IsCreated())return;
        angle=yaw;
        var box=item.sharedMesh.bounds;
        float roll=arm?id==InkWeapon.Bow?-9:id is InkWeapon.Fan or InkWeapon.Twins?0:-11:0;
        var tilt=Quaternion.Euler(arm?6:3,0,roll)*Quaternion.Euler(0,yaw,0);
        item.transform.SetPositionAndRotation(Vector3.down*431-tilt*box.center,tilt);
        var e=box.extents;
        lens.orthographicSize=Max(e.y*1.18f,(Max(e.x,e.z)+e.y*Abs(Sin(roll*Deg2Rad)))*1.63f);
        var previous=RenderTexture.active;
        try{
            item.gameObject.SetActive(true);
            lens.Render();
        }finally{
            item.gameObject.SetActive(false);
            RenderTexture.active=previous;
        }
    }
    public void Dispose(){
        lens.targetTexture=null;
        Image.Release();
        IslandResources.Free(Image);
        IslandResources.Free(lens.gameObject);
        IslandResources.Free(item.sharedMesh);
        IslandResources.Free(item.gameObject);
        IslandResources.Free(material);
    }
}

public sealed partial class IslandGame {
    InkShowcase scrollViewer;
    float turnGoods;
    int goodsId;
    void ShowGoods(float x,float y,int id,bool arm){
        if(goodsId!=(arm?id:-id)){goodsId=arm?id:-id;turnGoods=0;}
        var outer=new Rect(x,y,234,442);
        var pane=new Rect(x+5,y+37,224,336);
        Card(outer,.99f,13,UiBorderGold,UiMistDeep);
        string title=arm?InkWeapon.Rack[id].Name+" · "+InkWeapon.Rack[id].Style:InkManual.Name(id)+"卷";
        DrawStyledText(new Rect(x+12,y+10,210,32),title,text,19,UiGold,1);
        int key=GUIUtility.GetControlID(421212,FocusType.Passive,pane);
        var ev=Event.current;
        switch(ev.GetTypeForControl(key)){
            case EventType.MouseDown:
                if(pane.Contains(ev.mousePosition) && ev.button==0){GUIUtility.hotControl=key;ev.Use();}
                break;
            case EventType.MouseDrag:
                if(GUIUtility.hotControl==key){turnGoods=Repeat(turnGoods+ev.delta.x*1.21f,360);ev.Use();}
                break;
            case EventType.MouseUp:
                if(GUIUtility.hotControl==key){GUIUtility.hotControl=0;ev.Use();}
                break;
            case EventType.Repaint:
                scrollViewer??=new InkShowcase();
                scrollViewer.Turn(id,arm,turnGoods+11);
                GUI.DrawTexture(pane,scrollViewer.Image,ScaleMode.ScaleToFit,true);
                break;
        }
        Hairline(x+24,y+380,186);
        if(ActionButton(new Rect(x+12,y+391,48,36),"左转",fontSize:14))turnGoods-=30;
        if(ActionButton(new Rect(x+174,y+391,48,36),"右转",fontSize:14))turnGoods+=30;
        DrawStyledText(new Rect(x+59,y+390,116,36),"拖动旋转",text,14,UiMuted,1);
    }
}
