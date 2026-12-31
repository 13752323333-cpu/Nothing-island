using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class RainVista {
    readonly Material weather=new Material(Resources.Load<Shader>("RainWeather"));
    static readonly int RainSpan=Shader.PropertyToID("_RainSpan"),Petal=Shader.PropertyToID("_Petal");
    readonly MeshRenderer[] sparks=new MeshRenderer[3];
    readonly MeshRenderer[] memories=new MeshRenderer[DewLedger.Plots];
    MeshRenderer clouds,shower,petals,heartGlow;
    Texture2D condensation;

    // Every weather field is a single draw. The seed, size and centre stay
    // in the mesh; changing the time uniform does not rebuild the particles.
    static Mesh Field(int mode,int count,string name){
        var positions=new Vector3[4*count];
        var info=new Color[positions.Length];
        var spans=new Vector2[positions.Length];
        var uv=new Vector2[positions.Length];
        var triangles=new int[count*6];
        var rand=new System.Random(173+mode*881);
        float R()=>(float)rand.NextDouble();
        for(int j=0;j<count;j++){
            int idx=j*4;
            var color=new Color(R(),R(),R(),1);
            Vector2 wh;Vector3 q;
            switch(mode){
            case 0:
                q=new Vector3(R()*33,R()*21,R()*33);
                wh=new Vector2(.0046f+.0046f*R(),.084f+.137f*R());
                break;
            case 1:
                int station=j/6;
                float a=(j%6+station*.26f)*(PI/3);
                float span=station==0?39:station>=8?39:23;
                float depth=station==0?48:station>=8?-170:14-20*station;
                q=new Vector3(Cos(a)*span,Sin(a)*span-.077f*Abs(depth),depth+R()*14);
                wh=Vector2.one*(span*(.85f+.17f*R()));
                if(station==0 || station>=8)wh*=1.53f;
                break;
            case 2:
                q=new Vector3(1+27*R(),2+39*R(),2+14*R());
                wh=color.b<.24f?Vector2.one*(.24f+R()*.27f):new Vector2(.11f,.188f)*(1+R()*.9f);
                break;
            default:
                q=new Vector3(.35f+.9f*R(),1.78f+R()*.75f,0);
                wh=Vector2.one*(.029f+R()*.097f);
                if(j==0){wh=Vector2.one*1.4f;color.a=0;}
                break;
            }
            for(int k=0;k<4;k++){
                positions[idx+k]=q;info[idx+k]=color;spans[idx+k]=wh;
                uv[idx+k]=new Vector2(k==0 || k==3?-1:1,k<2?-1:1);
            }
            int at=j*6;
            triangles[at]=idx;triangles[at+1]=idx+1;triangles[at+2]=idx+2;
            triangles[at+3]=idx+2;triangles[at+4]=idx+3;triangles[at+5]=idx;
        }
        var field=new Mesh{name=name,vertices=positions,colors=info,uv=uv,uv2=spans,triangles=triangles};
        field.bounds=mode switch{
            0=>new Bounds(Vector3.zero,Vector3.one*39),
            1=>new Bounds(-Z*59,new Vector3(230,230,406)),
            2=>new Bounds(Y*19,Vector3.one*72),
            _=>new Bounds(Vector3.zero,Vector3.one*7)
        };
        field.UploadMeshData(true);
        return field;
    }
    void SetupWeather(){
        var sample=new Color32[128*128];
        // Periodic noise, with a second scale for the denser cloud fringe.
        float Fog(float u,float v,int pitch){
            float s=u*pitch,t=v*pitch;
            return Lerp(Lerp(PerlinNoise(s+11,t+33),PerlinNoise(s+11-pitch,t+33),u),
                Lerp(PerlinNoise(s+11,t+33-pitch),PerlinNoise(s+11-pitch,t+33-pitch),u),v);
        }
        for(int y=0;y<128;y++)for(int x=0;x<128;x++){
            float u=x/128f,v=y/128f;
            sample[y*128+x]=new Color(Fog(u,v,6)*.77f+.23f*Fog(u,v,16),
                Fog(u,v,11)*.64f+Fog(u,v,28)*.36f,0,1);
        }
        condensation=new Texture2D(128,128,TextureFormat.RGBA32,true,true){
            name="风暴 · 墨云",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear};
        condensation.SetPixels32(sample);condensation.Apply(true,true);
        weather.SetTexture("_Fleck",condensation);
        clouds=Cast(Field(1,54,"缚钟者 · 墨风暴"),weather);
        shower=Cast(Field(0,1760,"斜雨"),weather);
        petals=Cast(Field(2,635,"霞光金雨"),weather);
        var mote=Field(3,34,"逐光 · 星尘");
        for(int j=0;j<3;j++){
            sparks[j]=Cast(mote,weather);tracers[j]=Cast(mote,weather);
        }
        heartGlow=Cast(mote,weather);
        for(int j=0;j<memories.Length;j++)memories[j]=Cast(mote,weather);
    }
    internal void Memento(int slot,int origin,Vector3 at){
        var r=memories[slot];
        if(origin<0){r.enabled=false;return;}
        Color tint=Color.Lerp(ForestMesh.C(RainBell.Pigment(origin)),honey,.47f);
        FieldAt(r,at,3,.54f+.12f*Sin(age*1.6f+slot),0,tint);
    }
    void FieldAt(MeshRenderer r,Vector3 site,int mode,float level,float moment,Color color){
        if(level<.008f){r.enabled=false;return;}
        r.enabled=true;r.transform.position=site;
        paint.Clear();paint.SetVector(RainSpan,new Vector4(age,level,mode,moment));
        paint.SetColor(Petal,color);r.SetPropertyBlock(paint);
    }
    internal void Weather(Vector3 player,bool squall,float rain,int bank,float eventAge){
        bool release=bank>=0 && eventAge>=0 && eventAge<5.9f;
        FieldAt(clouds,squall?RainRitual.Start(player):default,1,squall?1:0,0,honey);
        FieldAt(shower,player,0,squall?1:rain,squall?1:0,honey);
        FieldAt(petals,release?sources[bank]:default,2,release?1:0,eventAge,honey);
    }
}
