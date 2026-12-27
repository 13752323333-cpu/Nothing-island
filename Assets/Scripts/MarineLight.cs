using UnityEngine;

// The sun refracts towards vertical as it crosses the sea surface. Bake
// both its first hit and the overhead cover from the solid geometry once
// per dive region. The second projection keeps skylight out of caverns.
public sealed partial class DeepSea {
    const int MapSize=768;
    const float Span=304;
    Texture2D lightMap;
    readonly Vector4[] closeLamps=new Vector4[4];
    readonly float[] lampRange=new float[4];
    // Keep the closest fixtures to either swimmer. World-space falloff in
    // the shader lets both bodies pass the same bell without tinting a
    // distant companion. A small guard band keeps the active cut invisible.
    void PlaceSwimmers(Vector3 feet,Vector3? guest){
        partner=guest.HasValue && Region(guest.Value)==isle?guest:null;
        mat.SetVector("_Diver",feet);
        mat.SetVector("_SwimPartner",partner.HasValue?
            new Vector4(partner.Value.x,partner.Value.y,partner.Value.z,1):Vector4.zero);
        var a=feet+Y-Origin;
        var b=partner.HasValue?partner.Value+Y-Origin:a;
        int end=closeLamps.Length-1;
        for(int i=0;i<=end;i++){
            closeLamps[i]=default;
            lampRange[i]=42.25f;
        }
        foreach(var q in guideLights){
            float d=Mathf.Min((a-q).sqrMagnitude,(b-q).sqrMagnitude);
            if(d>=lampRange[end])continue;
            int j=end;
            while(j>0 && d<lampRange[j-1]){
                lampRange[j]=lampRange[j-1];
                closeLamps[j]=closeLamps[j-1];
                j--;
            }
            lampRange[j]=d;
            closeLamps[j]=new Vector4(q.x,q.y,q.z,1);
        }
        Shader.SetGlobalVectorArray("_SwimLamps",closeLamps);
    }
    // The two travelers share the water cell's baked depth texture. No
    // additional lights, shadow cameras or CPU copies of the map are needed.
    void BindWaterLight(){
        var sun=mat.GetVector("_SeaSun");
        sun.w=mat.GetVector("_Atlas").z;
        var c=Origin;
        Shader.SetGlobalTexture("_SwimDepth",lightMap);
        Shader.SetGlobalVector("_SwimCell",new Vector4(c.x,c.y,c.z,1/Span));
        Shader.SetGlobalVector("_SwimSun",sun);
        Shader.SetGlobalVector("_SwimTint",new Vector4(light.r,light.g,light.b,1f/MapSize));
        Shader.SetGlobalVector("_SwimCore",Pearl);
        Shader.SetGlobalVector("_SwimGate",Ruin+Y*4);
        PlaceSwimmers(Arrival(isle),null);
    }
    void UnbindWaterLight(){
        if(!lightMap || Shader.GetGlobalTexture("_SwimDepth")!=lightMap)return;
        Shader.SetGlobalVector("_SwimCell",Vector4.zero);
        Shader.SetGlobalTexture("_SwimDepth",null);
    }
    // Keep the strongest four actual luminaires. Evaluate at the mesh
    // vertices so tiny glass fixtures never spawn dozens of Unity lights.
    readonly Vector4[] fires=new Vector4[4];
    void RegisterLamp(Vector3 q,float r){
        int weakest=0;
        for(int j=1;j<fires.Length;j++)if(fires[j].w<fires[weakest].w)weakest=j;
        float power=3.2f*Mathf.Pow(r,1.36f);
        if(power>fires[weakest].w)fires[weakest]=new Vector4(q.x,q.y,q.z,power);
    }
    static readonly float[] Particles={1.08f,.81f,1.32f,.94f,1.15f,.69f,1.19f};
    // Slope, split, half-width and scatter. Each pair is composed for
    // the silhouette it crosses. The vault carries the more confined beam.
    static readonly Vector4[] RuinBeam={
        new Vector4(.15f,0,.92f,.59f), new Vector4(-.67f,0,2.37f,.42f),
        new Vector4(.35f,3.18f,1.41f,.58f), new Vector4(-.38f,3.18f,2.87f,.32f),
        new Vector4(.39f,0,2.58f,.49f), new Vector4(-.37f,0,.91f,.52f),
        new Vector4(.18f,2.41f,.74f,.54f)
    };
    static readonly Vector4[] CaveBeam={
        new Vector4(-.28f,0,.84f,.46f), new Vector4(.48f,1.12f,1.22f,.38f),
        new Vector4(.24f,2.67f,1.37f,.61f), new Vector4(0,0,3.31f,.39f),
        new Vector4(-.39f,2.44f,1.53f,.43f), new Vector4(.64f,1.68f,.66f,.68f),
        new Vector4(-.19f,0,.77f,.62f)
    };
    void BakeLight(ForestMesh bed,ForestMesh ruin,ForestMesh fittings){
        var air=IslandWeather.SunDirection(isle);
        var sun=air/1.333f;
        sun.y=Mathf.Sqrt(1-sun.x*sun.x-sun.z*sun.z);
        var heights=new Vector2[MapSize*MapSize];
        for(int j=0;j<heights.Length;j++)heights[j]=new Vector2(-110,-110);
        var slope=new Vector2(sun.x,sun.z)/sun.y;
        bed.ProjectSea(heights,MapSize,Span,slope);
        ruin.ProjectSea(heights,MapSize,Span,slope);
        // Static eaves, petals, ribs and the folded parasol cast shadows
        // without requiring any of those fine details to be colliders.
        fittings?.ProjectSea(heights,MapSize,Span,slope,anchor,true);
        // The cave pearl must have a roof. The open-water arrival must
        // see the sky. Check the same data that is handed to the GPU.
        float Overhead(Vector3 p){
            int x=Mathf.FloorToInt((p.x/Span+.5f)*MapSize);
            int z=Mathf.FloorToInt((p.z/Span+.5f)*MapSize);
            return heights[z*MapSize+x].y;
        }
        var chamber=Pearl-Origin;
        var entry=Arrival(isle)-Origin;
        var pavilion=GardenPin(0)-Origin;
        var oculus=GardenPin(5)-Origin;
        Debug.Assert(sun.y>=.66f && Mathf.Abs(sun.sqrMagnitude-1)<=.0001f &&
                     Overhead(pavilion)>=pavilion.y+2 && Overhead(oculus)<=oculus.y &&
                     Overhead(chamber)>=chamber.y+2 && Overhead(entry)<=entry.y,
                     "Invalid marine light projection "+isle);
        lightMap=new Texture2D(MapSize,MapSize,TextureFormat.RGFloat,false,true){
            name="Seabed light depth",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp
        };
        lightMap.SetPixelData(heights,0);
        lightMap.Apply(false,true);
        mat.SetTexture("_MarineDepth",lightMap);
        mat.SetVectorArray("_Fires",fires);
        mat.SetVector("_RuinBeam",RuinBeam[isle]);
        mat.SetVector("_CaveBeam",CaveBeam[isle]);
        mat.SetVector("_SeaSun",new Vector4(sun.x,sun.y,sun.z,Particles[isle]));
        mat.SetVector("_Atlas",new Vector4(1/Span,1f/MapSize,isle==5?.53f:1,air.y));
    }
}

internal sealed partial class ForestMesh {
    public void ProjectSea(Vector2[] pixels,int width,float span,Vector2 shear,Vector3 offset=default,bool visible=false){
        var triangles=visible?ids:hard;
        float scale=width/span;
        var coords=new Vector3[p.Count];
        for(int layer=0;layer<2;layer++){
            for(int j=0;j<p.Count;j++){
                Vector3 v=p[j]+offset;
                float d=layer==0?v.y+40:0;
                coords[j]=new Vector3((v.x-d*shear.x)*scale+width*.5f-.5f,
                    (v.z-d*shear.y)*scale+width*.5f-.5f,v.y);
            }
            for(int j=0;j<triangles.Count;j+=3){
                if(visible && uv[triangles[j]].x==3)continue;
                Vector3 a=coords[triangles[j]],b=coords[triangles[j+1]],c=coords[triangles[j+2]];
                int x0=Mathf.Max(0,Mathf.CeilToInt(Mathf.Min(a.x,Mathf.Min(b.x,c.x))));
                int x1=Mathf.Min(width-1,Mathf.FloorToInt(Mathf.Max(a.x,Mathf.Max(b.x,c.x))));
                int y0=Mathf.Max(0,Mathf.CeilToInt(Mathf.Min(a.y,Mathf.Min(b.y,c.y))));
                int y1=Mathf.Min(width-1,Mathf.FloorToInt(Mathf.Max(a.y,Mathf.Max(b.y,c.y))));
                var e=b-a;var f=c-a;
                float det=e.x*f.y-e.y*f.x;
                if(Mathf.Abs(det)<1e-6f)continue;
                float inv=1/det;
                for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
                    float u=((x-a.x)*f.y-(y-a.y)*f.x)*inv;
                    float v=((y-a.y)*e.x-(x-a.x)*e.y)*inv;
                    if(u<-.0001f||v<-.0001f||u+v>1.0001f)continue;
                    float h=a.z+u*e.z+v*f.z;
                    int k=x+y*width;
                    if(pixels[k][layer]<h)pixels[k][layer]=h;
                }
            }
        }
    }
}
