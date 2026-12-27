using UnityEngine;
using static UnityEngine.Mathf;
using I=IslandItems;

// Original two-tone enamel drawings. Paint the atlas once in 64-unit
// coordinates at twice resolution. IMGUI then draws one quad per object.
internal sealed partial class SatchelArt {
    internal const int Bag=I.Last+1,Dew=Bag+1,Food=Bag+2,Lock=Bag+3,Star=Bag+4;
    const int Cols=11,Rows=11,N=128,Width=Cols*N;
    const int Ink=0x382c30,Teal=0x235852,Pine=0x338774,Jade=0x71ce9d,
        Pale=0xd4f2c0,White=0xfff7d9,Gold=0xf0ba62,Sun=0xffe293,
        Oak=0xb96e40,Umber=0x754231,Russet=0xb64038,Scarlet=0xec6152,
        Pink=0xf4959d,Sky=0x71d7de,Blue=0x4677a1,Indigo=0x37446b;
    readonly int[] tile=new int[N*N];
    readonly float[] spans=new float[64];
    internal static Rect UV(int id)=>new Rect(id%Cols/(float)Cols,1-(id/Cols+1f)/Rows,1f/Cols,1f/Rows);
    static Color32 Pixel(int rgb,byte alpha=255)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,alpha);
    static int Mix(int a,int b,int t=1,int n=2){
        int Channel(int s)=>(((a>>s&255)*(n-t)+(b>>s&255)*t)/n)<<s;
        return Channel(16)|Channel(8)|Channel(0);
    }
    static int Shade(int c)=>Mix(c,Ink,2,5);
    static int Light(int c)=>Mix(c,White,2,5);
    // Crop each wedge to its bounds. Pixel ownership and pointer input share
    // one angle calculation, independent of IMGUI clipping and scale.
    internal sealed class Stamp {
        internal readonly Rect bounds;
        Color32[] pixels;
        Texture2D texture;
        internal Stamp(Color32[] pixels,Rect bounds){this.pixels=pixels;this.bounds=bounds;}
        // Only the main thread creates or releases engine resources.
        internal Texture2D Texture(){
            if(texture)return texture;
            bool atlas=bounds.width==Width;
            texture=new Texture2D((int)bounds.width,(int)bounds.height,TextureFormat.RGBA32,atlas){
                name=atlas?"物品图谱":"物品轮盘",hideFlags=HideFlags.HideAndDontSave,
                filterMode=atlas?FilterMode.Trilinear:FilterMode.Bilinear,
                wrapMode=TextureWrapMode.Clamp,mipMapBias=atlas?-.38f:0
            };
            texture.SetPixels32(pixels);texture.Apply(atlas,true);pixels=null;
            return texture;
        }
        internal void Release(){if(texture)Object.Destroy(texture);}
    }
    internal Stamp atlas;
    internal readonly Stamp[] discs=new Stamp[4];
    internal readonly Stamp[][] petals=new Stamp[4][];
    internal static SatchelArt Prepare(){
        var art=new SatchelArt();
        art.atlas=art.Paint();
        for(int i=3;i>=0;i--)Enamel(i+6,out art.discs[i],out art.petals[i]);
        return art;
    }
    internal void Release(){
        atlas.Release();
        foreach(var disc in discs)disc.Release();
        foreach(var row in petals)foreach(var petal in row)petal.Release();
    }
    static void Enamel(int count,out Stamp enamel,out Stamp[] active){
        const int size=544;
        var plate=new Color32[size*size];
        var tint=new Color32[size*size];
        var owners=new byte[size*size];
        int[] xmin=new int[count],xmax=new int[count],ymin=new int[count],ymax=new int[count];
        for(int j=0;j<count;j++)xmin[j]=ymin[j]=size;
        float half=PI/count;
        for(int y=0;y<size;y++)for(int x=0;x<size;x++){
            float dx=x+.5f-size*.5f,dy=y+.5f-size*.5f;
            float r=Sqrt(dx*dx+dy*dy);
            if(r>271)continue;
            float signed=Atan2(dx,dy),angle=Abs(signed),offset=Abs(Repeat(angle+half,2*half)-half);
            float edge=(half-offset)*r;
            int k=x+size*y;
            float grain=((x*193+y*41+x*y*67)&15)*.35f;
            int motif=FloorToInt((angle+half)/(2*half));
            float wave=Cos((r+.7f*edge)*.27f);
            float light=Clamp01(1-Abs(r-175)/97);
            float ink=light*18+grain+wave*1.4f+motif%2*3;
            Color32 color=new Color32((byte)(18+ink*.65f),(byte)(35+ink),(byte)(34+ink*.83f),239);
            if(r<86)color=new Color32(23,42,39,249);
            if(r>=244)color=Pixel(0x132522,250);
            if(r>258)color=Pixel(0x101712,(byte)(124*Clamp01((271-r)/13)));
            if(r>=89 && r<244 && edge<1.22f)color=Pixel(0xa58e63,(byte)(155-edge*39));
            if(Abs(r-257)<1.2f || Abs(r-244)<.75f || Abs(r-88)<1 || Abs(r-82)<.75f)
                color=Pixel(0xe4c488,226);
            if(Abs(r-252)<.66f || Abs(r-96)<.54f)color=Pixel(0xc1a86f,135);
            if(r>=246 && r<=255 && edge<1.5f*(1-Abs(r-251)/6))color=Pixel(0xffe0a1);
            if(r>=247 && r<=251 && Abs(Repeat(offset/half*8+.5f,1)-.5f)<.036f)color=Pixel(0xc5a66e,185);
            plate[k]=color;
            if(r>=88 && r<258){
                int j=PackGeometry.Index(signed,count);
                owners[k]=(byte)(j+1);
                xmin[j]=Min(xmin[j],x);xmax[j]=Max(xmax[j],x);
                ymin[j]=Min(ymin[j],y);ymax[j]=Max(ymax[j],y);
                float warm=Clamp01((r-141)/107);
                Color32 shine=new Color32((byte)(47+warm*87),(byte)(117+warm*22),(byte)(100-warm*25),(byte)(114+warm*39));
                if(r>243 || r<90 || edge<1.8f)shine=Pixel(0xffdb85,(byte)(r>246 && r<255?119:240));
                if(Abs(r-233)<1.1f && edge>10)shine=Pixel(0xfde1ab,123);
                tint[k]=shine;
            }
        }
        enamel=new Stamp(plate,new Rect(0,0,size,size));
        active=new Stamp[count];
        for(int j=0;j<count;j++){
            int w=xmax[j]-xmin[j]+1,h=ymax[j]-ymin[j]+1;
            var pixels=new Color32[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                int k=(y+ymin[j])*size+xmin[j]+x;
                if(owners[k]==j+1)pixels[y*w+x]=tint[k];
            }
            active[j]=new Stamp(pixels,new Rect(xmin[j],size-1-ymax[j],w,h));
        }
    }
    Stamp Paint(){
        var pixels=new Color32[Width*Rows*N];
        for(int id=1;id<=Star;id++){
            System.Array.Clear(tile,0,tile.Length);
            Draw(id);
            int corner=((Rows-1-id/Cols)*N)*Width+id%Cols*N;
            for(int y=2;y<N-2;y++)for(int x=2;x<N-2;x++){
                int k=x+y*N,c=tile[k],dest=corner+(N-1-y)*Width+x;
                if(c!=0)pixels[dest]=Pixel(c);
                else if(tile[k-1]!=0 || tile[k+1]!=0 || tile[k-N]!=0 || tile[k+N]!=0)
                    pixels[dest]=Pixel(0xffe4a5,221);
                else if(y>5 && tile[k-N*5]!=0)pixels[dest]=Pixel(0x10201f,155);
            }
        }
        return new Stamp(pixels,new Rect(0,0,Width,Rows*N));
    }
    void Band(int y,float a,float b,int color){
        int start=Max(0,CeilToInt(a-.5f)),end=Min(N,CeilToInt(b-.5f));
        for(int x=start;x<end;x++)tile[y*N+x]=color;
    }
    void Shape(int color,params float[] p){
        float lo=64,hi=0;
        for(int i=1;i<p.Length;i+=2){lo=Min(lo,p[i]);hi=Max(hi,p[i]);}
        int top=Max(0,FloorToInt(lo*2)),bottom=Min(N,CeilToInt(hi*2));
        for(int y=top;y<bottom;y++){
            int n=0;float sample=(y+.5f)*.5f;
            for(int i=0,j=p.Length-2;i<p.Length;j=i,i+=2){
                float a=p[i+1],b=p[j+1];
                if((a>sample)==(b>sample))continue;
                float x=2*(p[i]+(p[j]-p[i])*(sample-a)/(b-a));
                int pos=n++;
                while(pos>0 && spans[pos-1]>x){spans[pos]=spans[pos-1];pos--;}
                spans[pos]=x;
            }
            for(int i=1;i<n;i+=2)Band(y,spans[i-1],spans[i],color);
        }
    }
    void Oval(int color,float x,float y,float rx,float ry,float tilt=0){
        float s=Sin(tilt*Deg2Rad),c=Cos(tilt*Deg2Rad);
        float a=c*c/(rx*rx)+s*s/(ry*ry),b=s*c*(1/(rx*rx)-1/(ry*ry)),d=1/(rx*rx*ry*ry);
        float cap=Sqrt(a/d);
        int top=Max(0,FloorToInt((y-cap)*2)),end=Min(N,CeilToInt((y+cap)*2));
        for(int j=top;j<end;j++){
            float h=(j+.5f)*.5f-y;
            float half=Sqrt(Max(0,a-d*h*h))/a,mid=x-b*h/a;
            Band(j,2*(mid-half),2*(mid+half),color);
        }
    }
    void Dot(int ink,float x,float y,float r=1.5f)=>Oval(ink,x,y,r,r);
    void Line(int ink,float w,float ax,float ay,float bx,float by){
        float dx=bx-ax,dy=by-ay,l=Max(.01f,Sqrt(dx*dx+dy*dy));
        dx*=w*.5f/l;dy*=w*.5f/l;
        Shape(ink,ax-dy,ay+dx,ax+dy,ay-dx,bx+dy,by-dx,bx-dy,by+dx);
        Dot(ink,ax,ay,w*.5f);Dot(ink,bx,by,w*.5f);
    }
    void Trail(int ink,float w,params float[] points){
        for(int i=2;i<points.Length;i+=2)Line(ink,w,points[i-2],points[i-1],points[i],points[i+1]);
    }
    void Box(int color,float x,float y,float w,float h)=>Shape(color,x,y,x+w,y,x+w,y+h,x,y+h);
    void Gem(int c,float x,float y,float w,float h){
        Shape(Shade(c),x,y-h,x+w,y,x,y+h,x-w,y);
        Shape(c,x,y-h,x+w,y,x,y+h*.5f,x-w,y);
        Shape(Light(c),x,y-h,x,y,x-w,y);
    }
    void Gleam(float x,float y,float n){
        Shape(Sun,x,y-n,x+n*.25f,y-1,x+n*.8f,y,x+n*.25f,y+1,x,y+n,x-n*.22f,y+1,x-n*.8f,y,x-n*.22f,y-1);
        Dot(White,x,y,n*.24f);
    }
    void Leaf(float x,float y,float x2,float y2,float wide,int color=Jade){
        float dx=x2-x,dy=y2-y;
        float norm=Max(.1f,Sqrt(dx*dx+dy*dy));
        float a=dy*wide/norm,b=-dx*wide/norm;
        float u=x+dx*.45f,v=y+dy*.45f;
        Shape(Shade(color),x,y,u+a,v+b,x2,y2,u-a,v-b);
        Shape(color,x,y,u+a,v+b,x2,y2,u+a*.1f,v+b*.1f);
        Line(Light(color),.82f,x,y,x+dx*.86f,y+dy*.86f);
    }
    void Blossom(float x,float y,float radius,int c){
        for(int j=0;j<5;j++){
            float a=j*PI*.4f;
            Oval(j%2==0?c:Light(c),x+Sin(a)*radius*.52f,y-Cos(a)*radius*.52f,radius*.35f,radius*.56f,j*72);
        }
        Dot(Shade(c),x,y,radius*.34f);Dot(Sun,x,y-.6f,radius*.24f);
    }
    void Draw(int id){
        if(id<=16)Block(id);
        else if(id<=24)Fixture((Piece)id);
        else if(id<=35)Plant((Piece)id);
        else if(id<=40)Animal(id-36,false);
        else if(id<I.Home)Plan(id-41);
        else if(id<I.Wear)Furniture(I.Furniture(id));
        else if(id<I.Herb)Dress(id-I.Wear);
        else if(id<I.Pet)Bloom(id-I.Herb);
        else if(id<I.Bell)Animal(id-I.Pet,true);
        else if(I.Marine(id)){
            int k=id-I.SeaHerb;
            int c=DewLedger.SeaColors[k];
            Trail(Sky,2,13,51,25,55,40,52,51,55);
            for(int j=-1;j<=1;j++){
                int x=31+j*(11+k%3*2),y=11+Abs(j)*(6+k%3*3);
                Leaf(31,51,x,y,5+k%3,j==0?c:Mix(Teal,c));
                if(k<3)Gem(c,x,y,5,8);else Blossom(x,y,7,c);
            }
            Dot(White,48,14,3);Dot(Sky,53,8,2);Gleam(17,42,5);
        }else Tool(id);
    }
}
