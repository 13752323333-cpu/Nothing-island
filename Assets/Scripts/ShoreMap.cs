using UnityEngine;

// Draw the same outline and elevation that the traveller sees in flight.
// Textures are built once, only if the local map is opened.
internal sealed class ShoreMap {
    internal const float PixelsPerMetre=.74f/IslandRelief.Scale;
    internal static Vector2 Pin(Vector3 q)=>new Vector2(249+q.x*PixelsPerMetre,277-q.z*PixelsPerMetre);
    const int N=256;
    readonly Texture2D[] overview=new Texture2D[HiddenCove.Index+1],detail=new Texture2D[HiddenCove.Index+1];
    public void Draw(Place land,int id,Vector2 center,bool selected,float scale=PixelsPerMetre,WildAtlas.Region coast=null){
        var tiles=coast==null?overview:detail;
        bool secret=id==HiddenCove.Index;
        float span=secret?HiddenCove.Size*1.39f:land.s*1.26f;
        if(!tiles[id]){
            var colors=new Color32[N*N];
            Color low=secret?new Color(.09f,.33f,.28f):Color.Lerp(new Color(.082f,.203f,.241f),IslandWeather.Tint(id),.27f);
            for(int j=0;j<N;j++)for(int i=0;i<N;i++){
                float x=((i+.5f)*2/N-1)*span,z=((j+.5f)*2/N-1)*span;
                float edge=secret?HiddenCove.Coast(Mathf.Atan2(z,x)):land.relief.Coast(x,z);
                float inset=edge-Mathf.Sqrt(x*x+z*z);
                if(inset<0)continue;
                float h=secret?HiddenCove.Height(x,z):land.Floor(land.P+new Vector3(x,0,z))-land.y;
                float contour=Mathf.Floor(h/3.2f);
                Color c=Color.Lerp(low,low*1.79f,Mathf.InverseLerp(-2,6,contour));
                float trail=FarTrails.Distance(id,secret?HiddenCove.Size:land.s,x,z);
                if(trail<4.6f)c=Color.Lerp(c,new Color(.78f,.74f,.45f),Mathf.Clamp01(1.26f-trail*.27f)*.78f);
                if(coast!=null){
                    if(trail>4.6f && h-contour*3.2f<.42f)c*=.85f;
                    if(coast.Wet(coast.origin+new Vector3(x,0,z)))c=new Color(.083f,.49f,.62f);
                    c.a=1;
                }
                if(inset<1.53f)c=new Color(.55f,.75f,.71f,.93f);
                colors[j*N+i]=c;
            }
            // Detail pins can be hidden by the visitor. Only the overview
            // bakes its instrument diamonds into the terrain.
            if(coast==null)for(int arm=0;arm<FarTrails.Spokes;arm++){
                var q=FarTrails.Instrument(id,secret?HiddenCove.Size:land.s,arm);
                int x=Mathf.RoundToInt((q.x/span+1)*N*.5f),z=Mathf.RoundToInt((q.z/span+1)*N*.5f);
                for(int v=-8;v<=8;v++)for(int u=-8;u<=8;u++){
                    int d=Mathf.Abs(u)+Mathf.Abs(v);
                    if(d<=8)colors[(z+v)*N+x+u]=d<6?new Color32(255,227,139,255):new Color32(37,66,62,255);
                }
            }
            var tile=new Texture2D(N,N,TextureFormat.RGBA32,true){name="Island outline "+id,wrapMode=TextureWrapMode.Clamp};
            tile.SetPixels32(colors);tile.Apply(true,true);tiles[id]=tile;
        }
        float r=span*scale;
        var rect=new Rect(center.x-r,center.y-r,r*2,r*2);
        GUI.DrawTexture(rect,tiles[id],ScaleMode.StretchToFill,true,0,selected?new Color(1,.86f,.61f):Color.white,0,0);
    }
    public void Release(){
        foreach(var tile in overview)if(tile)Object.Destroy(tile);
        foreach(var tile in detail)if(tile)Object.Destroy(tile);
    }
}
