using UnityEngine;
using static UnityEngine.Mathf;

// Four repeatable, linear data tiles, no imported images. Each tile gets its
// own wrapping gutter through mip 4. RG = signed slope, B = grain, A = wear.
internal static class IslandReliefMap {
    const int Size=256,Border=16,Period=Size-2*Border;
    static int Wrap(int x)=>((x%Period)+Period)%Period;
    static int At(int x,int y)=>Wrap(x)+Period*Wrap(y);
    static byte Byte(float v)=>(byte)RoundToInt(255*Clamp01(v));
    static float Value(int x,int y){
        uint u=unchecked((uint)(x*191030663+y*88153573+4359911));
        u^=u>>16;u=unchecked(u*0x7feb352du);
        u^=u>>15;u=unchecked(u*0x846ca68bu);
        return ((u^(u>>16))&65535)/65535f;
    }
    static float Field(float u,float v,int w,int h){
        u*=w;v*=h;
        int x=FloorToInt(u),y=FloorToInt(v);
        float a=u-x,b=v-y;
        a*=a*(3-2*a);b*=b*(3-2*b);
        int r=(x+1)%w,t=(y+1)%h;
        return LerpUnclamped(LerpUnclamped(Value(x,y),Value(r,y),a),
            LerpUnclamped(Value(x,t),Value(r,t),a),b);
    }
    static float Pebble(float u,float v){
        const int cells=26;
        float x=u*cells,y=v*cells,first=4,second=4;
        int a=(int)x,b=(int)y;
        for(int j=b-1;j<=b+1;j++)for(int i=a-1;i<=a+1;i++){
            int r=(i+cells)%cells,t=(j+cells)%cells;
            float dx=x-i-.15f-.7f*Value(r,t),dy=y-j-.15f-.7f*Value(t+31,r);
            float d=dx*dx+dy*dy;
            second=Min(second,Max(first,d));first=Min(first,d);
        }
        return SmoothStep(0,1,(second-first)*2.8f);
    }
    internal static Texture2D Create(){
        var pixels=new Color32[4*Size*Size];
        var scores=new float[Period*Period];
        var relief=new float[scores.Length];
        var wear=new float[scores.Length];
        var random=new System.Random(7465);
        float Next()=>(float)random.NextDouble();
        // Most tool marks follow a polishing direction. A handful cross it.
        for(int s=0;s<173;s++){
            float x=Next()*Period,y=Next()*Period,length=3+Next()*42;
            float angle=(Next()-.5f)*(s%7==0?3.14f:.42f);
            float dx=Cos(angle),dy=Sin(angle);
            float depth=.27f+.71f*Next();
            for(float i=0;i<length;i+=.54f){
                float f=i/length;
                int n=At(RoundToInt(x+dx*i),RoundToInt(y+dy*i));
                scores[n]=Max(scores[n],depth*4*f*(1-f));
            }
        }
        for(int tile=0;tile<4;tile++){
            for(int y=0;y<Period;y++)for(int x=0;x<Period;x++){
                int n=x+y*Period;
                float u=(float)x/Period,v=(float)y/Period;
                float wide=Field(u,v,7,7),fine=Field(u,v,43,43),dust=Value(x+553,y);
                float nick=scores[n];
                switch(tile){
                    case 0: // rubbed bronze
                        wear[n]=Clamp01(nick+.46f*SmoothStep(0,1,4*(wide+.31f*fine-.86f)));
                        relief[n]=.27f*wide+.14f*dust+.35f*Field(u,v,10,156)+.24f*fine-.37f*nick;
                        break;
                    case 1: // stone, granular fractures and open pores
                        float pore=SmoothStep(0,1,6*(.22f-fine));
                        wear[n]=pore;
                        relief[n]=.38f*wide+.34f*fine+.2f*Field(u,v,99,99)+.08f*dust-.17f*pore;
                        break;
                    case 2: // tumbled leather, light on the raised cells
                        float ridge=Pebble(u,v);
                        wear[n]=Clamp01(.59f*ridge+.76f*nick);
                        relief[n]=.36f*ridge+.33f*wide+.18f*fine+.13f*dust-.17f*nick;
                        break;
                    default: // cut timber along the grain
                        float ring=.5f+.5f*Sin(PI*2*(v*19+wide*1.7f+.16f*fine));
                        wear[n]=.41f*ring+.35f*nick;
                        relief[n]=.25f*ring+.26f*wide+.38f*Field(u,v,8,114)+.11f*dust-.23f*nick;
                        break;
                }
            }
            for(int y=0;y<Size;y++)for(int x=0;x<Size;x++){
                int i=x-Border,j=y-Border,n=At(i,j);
                float dx=relief[At(i-1,j)]-relief[At(i+1,j)];
                float dy=relief[At(i,j-1)]-relief[At(i,j+1)];
                int k=x+Size*(tile%2)+(y+Size*(tile/2))*2*Size;
                pixels[k]=new Color32(Byte(.5f+dx),Byte(.5f+dy),Byte(relief[n]),Byte(wear[n]));
            }
        }
        var map=new Texture2D(Size*2,Size*2,TextureFormat.RGBA32,true,true){
            name="Handwork | slope, grain and wear",wrapMode=TextureWrapMode.Clamp,
            filterMode=FilterMode.Trilinear,anisoLevel=0,hideFlags=HideFlags.HideAndDontSave};
        map.SetPixels32(pixels);map.Apply(true,true);
        return map;
    }
}
