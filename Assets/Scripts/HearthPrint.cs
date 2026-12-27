using UnityEngine;
using static UnityEngine.Mathf;
using static ForestMesh;

// A small ink landscape printed onto the open leaf, generated only on
// opening a different title. All pigment lives in a single reusable page.
internal static class HearthPrint {
    const int W=688,H=404;
    sealed class Block {
        readonly Color32[] sheet=new Color32[W*H];
        uint state;
        float Grain(){
            state=state*1664525u+1013904223u;
            return (state>>9)*(1f/8388608f);
        }
        void Mix(int x,int y,Color color,float opacity){
            if(x<0 || y<0 || x>=W || y>=H || opacity<=0)return;
            int i=y*W+x;
            sheet[i]=Color.Lerp(sheet[i],color,opacity);
        }
        void Stroke(Vector2 a,Vector2 b,float width,Color color,float ink=1){
            var d=b-a;
            int n=Max(1,CeilToInt(d.magnitude));
            for(int k=0;k<=n;k++){
                var c=a+d*(k/(float)n);
                for(int x=(int)(c.x-width);x<=c.x+width;x++)for(int y=(int)(c.y-width);y<=c.y+width;y++)
                    Mix(x,y,color,ink*Clamp01(width-Sqrt((x-c.x)*(x-c.x)+(y-c.y)*(y-c.y))));
            }
        }
        void Pine(Vector2 q,float tall,Color tone){
            float lean=Grain()*.26f-.13f;
            Vector2 tip=q+new Vector2(lean,1)*tall;
            Stroke(q,tip,1.06f+tall*.014f,tone);
            for(int k=0;k<16;k++){
                float t=.12f+k*.054f;
                var mid=Vector2.Lerp(q,tip,t);
                float span=tall*(1-t)*(.14f+.16f*Grain());
                for(int j=0;j<6;j++){
                    float w=span*(j%2==0?1:-1)*(.54f+.52f*Grain());
                    Stroke(mid,mid+new Vector2(w,-Abs(w)*(.22f+.74f*Grain())),1.3f+.024f*tall,tone,.72f);
                }
            }
        }
        internal void Render(Texture2D texture,int id){
            state=(uint)(4079+id*53);
            Color paper=C(0xf4e8c8),fog=C(0xe1dac2);
            Color far=id%3==1?C(0x9ba7a0):id%3==2?C(0xb0ad8a):C(0x8caba7);
            Color ink=id%3==1?C(0x384c57):id%3==2?C(0x344f43):C(0x1e4c47);
            Color sun=C(id%2==0?0xd6754a:0xd48b42);
            float u0=.34f+.31f*Grain(),horizon=121,theta=Grain()*6.28f;
            for(int x=0;x<W;x++){
                float u=x/(float)W;
                for(int y=0;y<H;y++){
                    var color=y>horizon?Color.Lerp(fog,paper,(y-horizon)/(H-horizon)):Color.Lerp(far,paper,.64f+.26f*y/horizon);
                    float dx=(u-u0)*W,dy=y-283;
                    if(dx*dx+dy*dy<47*47)color=Color.Lerp(sun,paper,.12f);
                    sheet[y*W+x]=color;
                }
                for(int layer=0;layer<4;layer++){
                    float curve=theta+layer*3.16f;
                    float ridge=218-25*layer+31*Sin(11*u+curve)+13*Sin(34*u+curve)+4*Sin(66*u+curve)
                        +47*PerlinNoise(u*11+3,3+layer+id*1.76f)+7*Grain();
                    float low=horizon+21-7*layer;
                    var color=Color.Lerp(far,ink,layer*.186f);
                    for(int y=(int)low;y<=ridge;y++){
                        float coverage=InverseLerp(low,ridge,y);
                        Mix(x,y,Color.Lerp(fog,color,.24f+.69f*coverage),.67f+Grain()*.24f);
                    }
                }
            }
            for(int i=0;i<570;i++){
                float y=Grain()*horizon,x=Grain()*W;
                bool gild=Abs(x-u0*W)<Grain()*81;
                Stroke(new Vector2(x,y),new Vector2(x+Grain()*36,y),.94f,gild?sun:far,gild?.63f:.34f);
            }
            for(int i=0;i<5;i++){
                float x=71+Grain()*550,y=268+Grain()*84;
                var o=new Vector2(x,y);
                Stroke(o,o+new Vector2(-8,6),1.6f,ink);
                Stroke(o,o+new Vector2(10,4),1.57f,ink);
            }
            // A boat and its loose reflection.
            float bx=(1-u0)*W;
            Vector2 keel=new Vector2(bx,68);
            for(int k=0;k<4;k++)Stroke(keel+new Vector2(-27-k*2,k),keel+new Vector2(27+k*2,k),1.78f,ink);
            Stroke(keel,keel+new Vector2(0,61),1.49f,ink);
            for(int y=0;y<41;y++)Stroke(keel+new Vector2(3,y+9),keel+new Vector2(30-y*.63f,y+9),1.73f,sun);
            Stroke(keel+new Vector2(-24,-9),keel+new Vector2(27,-9),1.56f,far,.38f);
            for(int j=0;j<2;j++){
                for(int k=0;k<173;k++){
                    float x=j==0?k:W-1-k;
                    float y=(j==0?135:80)*(1-k/173f)+7*Sin(4.35f*k/173f)+4*Grain();
                    var color=Color.Lerp(ink,far,j*.3f);
                    if(k%6==0)Pine(new Vector2(x,y-6),12+(1-k/173f)*(27+Grain()*164),color);
                    for(int yy=0;yy<y;yy++)Mix((int)x,yy,color,.81f+.19f*Grain());
                }
            }
            for(int y=0;y<H;y++)for(int x=0;x<W;x++){
                float edge=Min(Min(x,W-1-x),Min(y,H-1-y));
                Color c=sheet[y*W+x];
                float amount=Clamp01((edge-11*Grain())*.053f);
                c*=.936f+.107f*Grain();c.a=amount;
                sheet[y*W+x]=c;
            }
            texture.SetPixels32(sheet);
            texture.Apply(true);
        }
    }
    internal static void Draw(ref Texture2D plate,int id){
        if(!plate)plate=new Texture2D(W,H,TextureFormat.RGBA32,true){name="檐下藏书 · 扉页",wrapMode=TextureWrapMode.Clamp};
        new Block().Render(plate,id);
    }
}
