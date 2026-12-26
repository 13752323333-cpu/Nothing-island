using System;
using System.IO;
using UnityEngine;

// A souvenir is a view rendered by the game camera, with no HUD, desktop
// or personal files in it. A missing picture never blocks the chapter.
internal sealed class DewAlbum : IDisposable {
    const int W=480,H=270;
    public readonly Texture2D page=new Texture2D(3*W,2*H,TextureFormat.RGB24,false){name="六岛风景"};
    static string Folder=>Path.Combine(Application.isEditor?"Build":Application.persistentDataPath,"RainAlbum");
    static string FileName(int i)=>Path.Combine(Folder,"Shore-"+i+".jpg");
    public int Visible {get;private set;}
    public DewAlbum(DewLedger data){
        for(int i=0;i<6;i++){
            if(!data.HasPage(i))continue;
            var slot=new Texture2D(2,2,TextureFormat.RGB24,false);
            try{
                var file=new FileInfo(FileName(i));
                if(file.Exists && file.Length<512000 && slot.LoadImage(File.ReadAllBytes(file.FullName)) &&
                    slot.width==W && slot.height==H)Stamp(i,slot);
            }catch(IOException){/* The keepsake frame retains its original pigment. */}
            catch(UnauthorizedAccessException){}
            finally{IslandResources.Free(slot);}
        }
    }
    void Stamp(int i,Texture2D shot){
        page.SetPixels32(i%3*W,i/3*H,W,H,shot.GetPixels32());
        page.Apply(false);
        Visible|=1<<i;
    }
    public bool Frame(int i,Camera camera){
        var original=camera.targetTexture;
        var before=RenderTexture.active;
        var photo=RenderTexture.GetTemporary(W,H,24);
        var shot=new Texture2D(W,H,TextureFormat.RGB24,false);
        try{
            camera.targetTexture=photo;
            camera.Render();
            RenderTexture.active=photo;
            shot.ReadPixels(new Rect(0,0,W,H),0,0,false);
            shot.Apply(false);
            Stamp(i,shot);
            Directory.CreateDirectory(Folder);
            File.WriteAllBytes(FileName(i),shot.EncodeToJPG(92));
            return true;
        }catch(IOException){return false;}
        catch(UnauthorizedAccessException){return false;}
        finally{
            camera.targetTexture=original;RenderTexture.active=before;
            RenderTexture.ReleaseTemporary(photo);IslandResources.Free(shot);
        }
    }
    public void Dispose()=>IslandResources.Free(page);
}

public sealed partial class IslandGame {
    DewAlbum landscapes;
    bool readingAlbum;
    int photoChoice=-1;
    void ReadFrames(){
        if(landscapes==null)landscapes=new DewAlbum(dew);
        craft.Photos(landscapes);
    }
    void DrawFrames(float x,float y){
        ReadFrames();
        if(photoChoice>=0){
            GUI.DrawTextureWithTexCoords(new Rect(x+162,y,670,377),landscapes.page,
                new Rect(photoChoice%3/3f,photoChoice/3*.5f,1f/3,.5f));
            if(ActionButton(new Rect(x+405,y+386,184,36),NameOf(photoChoice)+"   ·   返回"))photoChoice=-1;
            return;
        }
        for(int i=0;i<6;i++){
            float a=x+i%3*338,b=y+i/3*189;
            Card(new Rect(a,b,316,181),.94f,12,UiBorderSoft);
            var frame=new Rect(a+8,b+8,300,165);
            if((landscapes.Visible&(1<<i))!=0){
                GUI.DrawTextureWithTexCoords(frame,landscapes.page,new Rect(i%3/3f,i/3*.5f,1f/3,.5f));
                if(GUI.Button(frame,GUIContent.none,GUIStyle.none))photoChoice=i;
            }else Label(frame,dew.HasPage(i)?"照片遗失，拓印仍在":"等一张风景",16,.68f);
            var caption=new Rect(a+15,b+132,94,34);
            Pill(caption,.87f);Label(caption,NameOf(i),15);
        }
        if(ActionButton(new Rect(x+402,y+383,196,40),"回到藏潮岛来信"))readingAlbum=false;
    }
}
