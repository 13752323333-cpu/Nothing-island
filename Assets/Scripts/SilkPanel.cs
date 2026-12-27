using UnityEngine;

// A small ruyi head, a turning key and two tapering stems. Draw once
// into an antialiased mask, then reflect the same motif on each corner.
public sealed partial class IslandGame {
    Texture2D corner;
    GUIStyle brushLeft,brushCenter;

    static Texture2D MakeCorner(){
        const int n=96;
        var map=new Texture2D(n,n,TextureFormat.RGBA32,false){
            name="如意云头",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear
        };
        var pixels=new Color32[n*n];
        for(int i=0;i<pixels.Length;i++)pixels[i]=new Color32(255,255,255,0);
        void Line(Vector2 a,Vector2 b,float stroke=1.33f){
            Vector2 arm=b-a;
            int left=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(a.x,b.x)-3));
            int top=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(a.y,b.y)-3));
            for(int y=top;y<=Mathf.Min(n-1,Mathf.Max(a.y,b.y)+3);y++)
                for(int x=left;x<=Mathf.Min(n-1,Mathf.Max(a.x,b.x)+3);x++){
                    Vector2 v=new Vector2(x,y)-a;
                    float u=Mathf.Clamp01(Vector2.Dot(v,arm)/Mathf.Max(.001f,arm.sqrMagnitude));
                    float cover=Mathf.Clamp01(stroke+.57f-(v-arm*u).magnitude);
                    int index=x+(n-1-y)*n;
                    if(cover*255>pixels[index].a)pixels[index].a=(byte)(255*cover);
                }
        }
        for(int s=0;s<2;s++){
            Vector2 At(float x,float y)=>s==0?new Vector2(x,y):new Vector2(y,x);
            Line(At(21,21),At(21,36));
            Line(At(21,36),At(12,36));
            Line(At(12,36),At(12,28));
            Line(At(12,28),At(16,28));
            Line(At(12,36),At(12,77),1.11f);
            Line(At(12,84),At(12,84),2);
            var prev=At(16,16);
            for(int i=1;i<=27;i++){
                float u=i/27f;
                float theta=Mathf.PI*(.75f+1.89f*u);
                float r=11.32f-9.7f*u;
                var p=At(24+Mathf.Cos(theta)*r,8+Mathf.Sin(theta)*r);
                Line(prev,p,1.68f-.82f*u);prev=p;
            }
        }
        map.SetPixels32(pixels);map.Apply(false,true);
        return map;
    }

    void CornerScroll(Rect r,float opacity){
        if(Event.current.type!=EventType.Repaint)return;
        if(!corner)corner=MakeCorner();
        Color old=GUI.color;
        GUI.color=old*WithAlpha(UiGold,opacity*.68f);
        for(int side=0;side<=1;side++)for(int baseLine=0;baseLine<=1;baseLine++){
            var box=new Rect(side==0?r.x+1:r.xMax-37,baseLine==0?r.y+1:r.yMax-37,36,36);
            var uv=new Rect(side,baseLine,1-2*side,1-2*baseLine);
            GUI.DrawTextureWithTexCoords(box,corner,uv,true);
        }
        GUI.color=old;
    }
}
