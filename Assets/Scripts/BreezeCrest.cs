using UnityEngine;
using static UnityEngine.Mathf;

// Carve the object seen at the clearing into a little two-colour seal.
// Draw at the plate's resolution only once, independent of the chosen font.
internal sealed partial class BreezeStage {
    Texture2D crest;
    internal Texture2D Crest=>crest?crest:crest=Engrave(game.Island);

    static Texture2D Engrave(int shore){
        const int n=128;
        var print=new Texture2D(n,n,TextureFormat.RGBA32,true){
            name=BreezeTrial.Instrument(shore)+" · 小印",filterMode=FilterMode.Trilinear,
            wrapMode=TextureWrapMode.Clamp
        };
        var strokes=new Color32[n*n];
        Color32 bronze=new Color32(249,211,135,255),celadon=new Color32(162,223,199,255);
        // Coordinates start at the lower left. Feather only the outer half
        // pixel so a fine line keeps its weight after mip selection.
        void Cut(Vector2 a,Vector2 b,float width,Color32 ink){
            var v=b-a;
            float inv=1/Max(.001f,v.sqrMagnitude);
            int l=Max(0,FloorToInt(Min(a.x,b.x)-width-1));
            int r=Min(n-1,CeilToInt(Max(a.x,b.x)+width+1));
            int bottom=Max(0,FloorToInt(Min(a.y,b.y)-width-1));
            int top=Min(n-1,CeilToInt(Max(a.y,b.y)+width+1));
            for(int y=bottom;y<=top;y++)for(int x=l;x<=r;x++){
                var q=new Vector2(x+.5f,y+.5f)-a;
                q-=v*Clamp01(Vector2.Dot(q,v)*inv);
                byte alpha=(byte)(255*Clamp01(width+.5f-q.magnitude));
                if(alpha>strokes[x+n*y].a)strokes[x+n*y]=new Color32(ink.r,ink.g,ink.b,alpha);
            }
        }
        Vector2 V(float x,float y)=>new Vector2(x,y);
        void Trace(Color32 ink,float width,params Vector2[] points){
            for(int k=1;k<points.Length;k++)Cut(points[k-1],points[k],width,ink);
        }
        void Bend(Color32 ink,float w,Vector2 a,Vector2 apex,Vector2 b){
            var p=a;
            for(int j=1;j<=18;j++){
                float u=j/18f;
                var q=Vector2.Lerp(Vector2.Lerp(a,apex,u),Vector2.Lerp(apex,b,u),u);
                Cut(p,q,w,ink);p=q;
            }
        }
        Vector2 D(float t)=>V(Cos(t),Sin(t));
        void Circle(Color32 ink,float x,float y,float r,float weight){
            var c=V(x,y);
            for(int k=0;k<40;k++)Cut(c+D(k*PI/20)*r,c+D((k+1)*PI/20)*r,weight,ink);
        }
        void Star(float x,float y,float size){
            var c=V(x,y);
            for(int j=0;j<4;j++)Cut(c,c+D(j*PI*.5f)*size,2.6f,bronze);
            Cut(c,c,5,bronze);
        }
        var o=V(64,64);
        switch(shore){
            case 0: // four wind-bent vanes
                for(int j=0;j<4;j++){
                    var a=D(PI*(.19f+j*.5f));var b=V(-a.y,a.x);
                    var hue=j%2==0?bronze:celadon;
                    Bend(hue,3,o+a*11,o+a*35+b*24,o+a*43-b*12);
                    Bend(hue,2.7f,o+a*11,o+a*18-b*14,o+a*43-b*12);
                }
                Circle(bronze,64,64,5,3);break;
            case 1: // folded letter under the glint of a mirror
                Trace(celadon,3,V(25,80),V(25,38),V(103,38),V(103,80));
                Trace(bronze,3.3f,V(25,80),V(64,54),V(103,80));
                Trace(bronze,2.8f,V(25,80),V(48,80));Trace(bronze,2.8f,V(80,80),V(103,80));
                Star(64,88,13);break;
            case 2: // ferry with a paper light
                Trace(bronze,3,V(19,60),V(32,43),V(90,43),V(108,62),V(86,57),V(38,57),V(19,60));
                Bend(bronze,3,V(35,58),V(40,101),V(76,96));
                Trace(bronze,2.6f,V(70,96),V(70,85),V(79,78),V(70,69),V(61,78),V(70,85));
                Bend(celadon,2.8f,V(30,30),V(45,37),V(62,31));
                Bend(celadon,2.8f,V(62,31),V(78,25),V(98,34));break;
            case 3: // five separate petals
                for(int j=0;j<5;j++){
                    var d=D((.5f+.4f*j)*PI);var side=V(-d.y,d.x);
                    var tip=o+d*41;
                    Bend(bronze,2.7f,o+d*14,tip+side*28,tip);
                    Bend(bronze,2.7f,o+d*14,tip-side*28,tip);
                }
                Circle(celadon,64,64,5.5f,3);break;
            case 4: // bell and ringing tongue
                Circle(bronze,64,99,6.5f,3);
                for(int j=-1;j<=1;j+=2){
                    Bend(bronze,3.2f,V(64,92),V(64+j*25,90),V(64+j*25,67));
                    Bend(bronze,3.2f,V(64+j*25,67),V(64+j*25,52),V(64+j*35,43));
                    Bend(celadon,2.7f,V(64+j*37,87),V(64+j*46,78),V(64+j*42,65));
                }
                Trace(bronze,3.2f,V(29,43),V(99,43));Trace(bronze,2.4f,V(41,55),V(87,55));
                Bend(bronze,3,V(55,42),V(64,19),V(73,42));break;
            case 5: // whale flukes and guiding star
                for(int j=-1;j<=1;j+=2){
                    Bend(celadon,3.3f,V(64,62),V(64+j*14,85),V(64+j*43,82));
                    Bend(celadon,3.3f,V(64+j*43,82),V(64+j*39,57),V(64+j*18,53));
                    Bend(celadon,3.3f,V(64+j*18,53),V(64+j*6,49),V(64+j*8,32));
                }
                Star(64,94,13);break;
            default: // door leaves
                Trace(bronze,3,V(31,34),V(31,91),V(97,91),V(97,34),V(31,34));
                Trace(bronze,3,V(64,91),V(64,34));Trace(bronze,2.5f,V(25,101),V(103,101));
                Circle(celadon,48,65,6.5f,3);Circle(celadon,80,65,6.5f,3);break;
        }
        print.SetPixels32(strokes);
        print.Apply(true,true);
        return print;
    }
}
