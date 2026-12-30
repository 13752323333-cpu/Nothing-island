using UnityEngine;

// One small strip of eight enamel illustrations, independent of inventory
// IDs. The existing satchel pen draws in a 64-unit square, top to bottom.
internal sealed partial class SatchelArt {
    internal static Texture2D OutfitIcons(){
        int count=TravelOutfit.All.Length;
        var pixels=new Color32[count*N*N];
        var pen=new SatchelArt();
        for(int id=0;id<count;id++){
            System.Array.Clear(pen.tile,0,pen.tile.Length);
            pen.CutIcon(id);
            for(int y=1;y<N-1;y++)for(int x=1;x<N-1;x++){
                int k=y*N+x,c=pen.tile[k];
                int pos=(N-y-1)*N*count+id*N+x;
                if(c!=0)pixels[pos]=Pixel(c);
                else if(pen.tile[k-1]!=0 || pen.tile[k+1]!=0 || pen.tile[k-N]!=0 || pen.tile[k+N]!=0)
                    pixels[pos]=Pixel(0xffdc96,218);
            }
        }
        var icon=new Texture2D(N*count,N,TextureFormat.RGBA32,true){
            name="七岛旅衣",hideFlags=HideFlags.HideAndDontSave,wrapMode=TextureWrapMode.Clamp,
            filterMode=FilterMode.Trilinear,mipMapBias=-.2f
        };
        icon.SetPixels32(pixels);icon.Apply(true,true);
        return icon;
    }
    static int ThreadColor(Color32 c)=>(c.r<<16)|(c.g<<8)|c.b;
    void CutIcon(int id){
        var suit=TravelOutfit.All[id];
        int body=ThreadColor(suit.ground),silk=ThreadColor(suit.panel),trim=ThreadColor(suit.thread);
        Oval(Shade(body),32,33,25,25);
        Shape(body,20,13,25,9,39,9,44,13,57,23,51,34,43,31,42,39,51,52,41,55,32,59,23,55,13,52,22,39,21,31,13,34,7,23);
        Shape(silk,21,16,32,22,43,16,41,37,47,50,34,55,33,40,29,55,17,51,23,37);
        Shape(Shade(body),23,9,41,9,37,16,32,19,27,16);
        Trail(trim,1.5f,17,51,29,55,32,52,35,55,47,51);
        Line(Shade(body),4,22,38,42,38);
        Line(trim,1,22,37,42,37);
        for(int s=-1;s<2;s+=2){
            float A(float x)=>32+s*x;
            Line(trim,1.4f,A(24),24,A(19),33);
            if(id==0){Leaf(32,22,A(11),9,5,White);Leaf(32,34,A(14),14,5,Pale);}
            if(id==1){Leaf(32,20,A(17),29,6,Jade);Leaf(32,16,A(14),16,5,silk);}
            if(id==2){Shape(White,32,25,A(22),11,A(14),29);Shape(trim,32,25,A(22),11,A(9),25);}
            if(id==3){Trail(White,3,A(13),13,A(9),21,32,26);Leaf(32,25,A(6),39,3,Scarlet);}
            if(id==4){Leaf(32,27,A(16),16,7,Pink);}
            if(id==5){
                Shape(silk,A(2),19,A(16),12,A(25),24,A(13),22,A(20),32);
                Line(trim,1.4f,A(13),22,A(20),32);
                Oval(Gold,A(9),30,3,4);
            }
            if(id==6){Gleam(A(14),18,3.8f);Gleam(A(9),43,3.5f);}
            if(id==7){Leaf(32,17,A(17),29,4,Pale);Leaf(32,19,A(13),35,3,Pine);}
        }
        if(id==4)Blossom(35,23,11,Scarlet);
        else if(id==6){
            Dot(Sun,31,24,10);Dot(body,35,21,8.6f);Gleam(36,23,6);
        }else if(id==1){
            Dot(White,29,24,4);Dot(White,36,28,4);Dot(Sun,29,30,2);
        }else if(id==5){
            Shape(Gold,29,24,35,24,38,33,26,33);
            Line(Sun,2,26,32,38,32);Dot(Scarlet,32,35,2);
        }else Gem(id==7?Sky:id==2 || id==3?Scarlet:Gold,32,24,5,6);
    }
}
