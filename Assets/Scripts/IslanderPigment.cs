using UnityEngine;
using static UnityEngine.Mathf;
using static VillageMesh;

internal sealed partial class Islander {
    // Paint in face coordinates so that colour, eyelids and lip blend
    // shapes share the same landmarks. The texture follows the head, even
    // in profile. Only a small rectangle is visited for each brush stroke.
    sealed class PortraitPaint {
        const int size=512;
        readonly float[] longitude=new float[size],latitude=new float[size],breadth=new float[size];
        readonly Color32[] pixels=new Color32[size*size];
        readonly float bottom,span;
        internal PortraitPaint(Islander face){
            bottom=face.JawY+.0001f;
            span=.2669f-bottom;
            var baseColor=(Color32)face.skin;
            for(int i=0;i<size;i++){
                float t=(i+.5f)/size;
                longitude[i]=Sin((t-.5f)*PI);
                latitude[i]=bottom+span*t;
                breadth[i]=face.Width(latitude[i]);
            }
            for(int i=0;i<pixels.Length;i++)pixels[i]=baseColor;
        }
        int U(float x,float width)=>
            Clamp(FloorToInt(size*(.5f+Asin(Clamp(x/width,-1,1))/PI)),0,size-1);
        int VRow(float y)=>Clamp(FloorToInt(size*(y-bottom)/span),0,size-1);
        internal void Brush(float x,float y,float w,float h,Color tone,float opacity,float slope=0){
            var ink=(Color32)tone;
            float extent=h+w*Abs(slope);
            int first=VRow(y-extent),last=VRow(y+extent);
            float dx=1/w,dz=1/h;
            for(int j=first;j<=last;j++){
                float width=breadth[j];
                float v=latitude[j]-y;
                int left=U(x-w,width),right=U(x+w,width);
                for(int i=left;i<=right;i++){
                    float d=longitude[i]*width-x;
                    float a=d*dx,b=(v-slope*d)*dz;
                    float f=1-a*a-b*b;
                    if(f<=0)continue;
                    float mix=f*f*opacity;
                    int k=j*size+i;
                    var c=pixels[k];
                    pixels[k]=new Color32((byte)(c.r+(ink.r-c.r)*mix+.5f),(byte)(c.g+(ink.g-c.g)*mix+.5f),
                        (byte)(c.b+(ink.b-c.b)*mix+.5f),255);
                }
            }
        }

        // A tapered continuous stroke, with just enough overlap for a
        // smooth edge at this resolution. Used for folds and eyeshadow.
        internal void Stroke(Vector2 start,Vector2 mid,Vector2 end,float r,Color c,float amount){
            int n=CeilToInt(((start-mid).magnitude+(end-mid).magnitude)/Max(.00086f,r*.78f));
            for(int i=0;i<=n;i++){
                float t=i/(float)n;
                var v=start*((1-t)*(1-t))+mid*(2*t*(1-t))+end*(t*t);
                float pressure=.27f+.73f*Sin(PI*t);
                Brush(v.x,v.y,r*(.673f+.327f*pressure),r,c,amount*pressure);
            }
        }
        internal Texture2D Finish(int id){
            var map=new Texture2D(size,size,TextureFormat.RGBA32,true){
                name=IslandFolk.Names[id]+" · 面部叠彩",
                wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=2
            };
            map.SetPixels32(pixels);
            map.Apply(true,VillageMesh.Discard);
            return map;
        }
    }

    float EyeSpacing=>Cheek*(id switch{0=>.449f,1=>.426f,2=>.442f,3=>.434f,4=>.406f,5=>.45f,_=>.442f});
    float EyeWidth=>id switch{0=>.048f,1=>.041f,2=>.043f,3=>.055f,4=>.041f,5=>.042f,_=>.045f};
    float EyeHeight=>id switch{0=>.0231f,1=>.0172f,2=>.0151f,3=>.0381f,4=>.0169f,5=>.0147f,_=>.0191f};

    Texture2D PaintPortrait(){
        bool child=id==3,smith=id==4;
        var p=new PortraitPaint(this);
        var warm=Dye(child?0xfa7e68:elder?0xb9654c:0xcf6652);
        var rouge=Dye(id==0?0xcf6b70:child?0xef6159:0xbc6051);
        var light=Color.Lerp(skin,pearl,.836f);
        var shadow=Dye(elder?0x7e4136:0x854837);
        var umber=Dye(id==2?0x553123:0x6c3932);
        var lid=Dye(id switch{0=>0x80574a,3=>0xa55754,5=>0x9c6057,_=>0x815044});
        var hairline=Color.Lerp(hair,Dye(0x865347),elder?.83f:.69f);

        // Forehead, temples and reflected light across the cheek planes.
        p.Brush(0,.18f,.318f,.149f,hairline,child?.729f:.533f);
        p.Brush(0,.087f,.113f,.074f,light,.274f);
        p.Brush(0,JawY,.179f,.092f,shadow,.352f);
        p.Brush(0,-MouthY-.044f,.068f,.041f,light,child?.175f:.304f);
        for(int s=-1;s<=1;s+=2){
            float eye=s*EyeSpacing;
            float x=s*Cheek;
            p.Brush(x,.013f,.089f,.269f,shadow,.512f);
            p.Brush(x*.898f,.077f,.084f,.172f,hairline,.338f);
            p.Brush(x*.759f,-.129f,.087f,.091f,shadow,child?.116f:.23f,s*.529f);
            p.Brush(x*.578f,-.08f,.117f,.076f,warm,child?.359f:.17f);
            p.Brush(x*.527f,-.06f,.072f,.044f,rouge,
                child?.386f:id==0?.246f:elder?.201f:.104f,s*.073f);
            p.Brush(x*.631f,-.041f,.041f,.017f,light,child?.277f:.218f,s*.19f);

            // Socket, lower lid bounce and soft contact from the lashes.
            p.Brush(eye,.014f,EyeWidth*1.592f,.052f,lid,child?.313f:.373f,s*.113f);
            p.Brush(eye,.046f,.078f,.027f,hairline,smith?.366f:.132f,s*.088f);
            float h=EyeHeight;
            p.Stroke(new(eye-s*EyeWidth,0),new(eye,.012f+2*h),
                new(eye+EyeWidth*s,.004f),.014f,lid,child?.208f:.27f);
            p.Stroke(new(eye-s*EyeWidth,-.004f),new(eye,-1.94f*h),
                new(eye+EyeWidth*s,-.002f),elder?.013f:.008f,shadow,elder?.239f:.137f);
            p.Stroke(new(eye-s*EyeWidth*.781f,-.01f),new(eye,-1.92f*h-.011f),
                new(eye+EyeWidth*s,-.008f),.0045f,light,child?.092f:elder?.19f:.255f);
            p.Brush(eye+s*.019f,h+.018f,.041f,.012f,light,.359f,s*.147f);
            // Tear duct, nose bridge and alae.
            p.Brush(eye-s*EyeWidth,-.003f,.016f,.013f,rouge,.281f);
            p.Brush(s*.026f,-.032f,.024f,.065f,shadow,child?.093f:.192f,-s*.221f);
            p.Brush(s*.02f,-.074f,.022f,.019f,warm,child?.238f:.184f);
            p.Brush(s*.021f,-.081f,.011f,.0059f,umber,child?.109f:.38f,s*.196f);
            if(!child)p.Brush(s*.018f,-.081f,.0078f,.0034f,umber,.617f,s*.214f);
            p.Brush(s*.034f,-.082f,.01f,.01f,shadow,child?.035f:.259f);
            p.Brush(s*.013f,-MouthY+.022f,.008f,.022f,light,.151f,-s*.16f);
            p.Brush(s*LipWidth,-MouthY+.004f,.017f,.014f,umber,elder?.356f:.214f);
            if(elder){
                // Laugh lines, crow's feet and the hollow below the brow.
                p.Stroke(new(s*.034f,-.077f),new(s*.067f,-.098f),
                    new(s*.07f,-.161f),.009f,umber,.188f);
                p.Stroke(new(s*.041f,-.077f),new(s*.074f,-.099f),
                    new(s*.076f,-.15f),.0074f,light,.137f);
                for(int j=0;j<3;j++){
                    float v=-.008f*j-.002f;
                    p.Stroke(new(eye+s*.036f,v),new(eye+s*.053f,v-.006f*j),
                        new(eye+s*.071f,v+.003f-.009f*j),.0021f,umber,.267f);
                }
                p.Stroke(new(eye-s*.047f,-.021f),new(eye,-.054f),new(eye+s*.046f,-.024f),
                    .0035f,shadow,.188f);
            }
        }
        p.Brush(0,-.033f,.012f,.063f,light,child?.113f:.282f);
        p.Brush(0,-.069f,.036f,.021f,warm,child?.406f:.261f);
        p.Brush(-.004f,-.063f,.014f,.009f,pearl,child?.444f:.368f);
        p.Brush(0,-.086f,.024f,.012f,shadow,child?.124f:.273f);
        p.Brush(0,-MouthY,.077f,.032f,rouge,child?.173f:id==0?.218f:.132f);
        p.Brush(0,-MouthY-.017f,.041f,.011f,shadow,.213f);
        p.Brush(0,-MouthY+.013f,.021f,.007f,light,.207f);
        if(elder){
            for(int i=0;i<3;i++){
                float y=.079f+.017f*i;
                p.Stroke(new(-.102f,y+.011f),new(.003f,y-.008f),new(.1f,y+.006f),.0025f,shadow,.211f);
            }
        }
        if(id==2){
            for(int s=-1;s<=1;s+=2){
                p.Brush(s*.094f,-.158f,.119f,.057f,hairline,.627f,s*.667f);
                p.Brush(s*.066f,-.135f,.062f,.03f,shadow,.256f,-s*.366f);
            }
        }
        if(smith){
            p.Brush(0,-.194f,.188f,.078f,hair,.47f);
            for(int s=-1;s<=1;s+=2){
                p.Brush(s*.147f,-.113f,.066f,.079f,hair,.346f,s*.893f);
                p.Brush(s*.093f,-.1f,.041f,.023f,shadow,.151f,s*.46f);
            }
        }
        // Deterministic, asymmetric sun marks and stubble. Never advance the
        // gameplay random stream or generate a different face on a revisit.
        var random=new System.Random(71+id*311);
        float Sample()=> (float)random.NextDouble();
        int dots=id switch{0=>11,1=>5,2=>69,3=>19,4=>138,5=>32,_=>13};
        for(int j=0;j<dots;j++){
            float side=Sample()>.5f?1:-1;
            float x=side*Lerp(.056f,.145f,Sample());
            float y=smith?-.174f+Sample()*.058f+Abs(x)*.328f:elder?-.044f-Sample()*.069f:-.053f-.022f*Sample();
            float r=Lerp(.0012f,elder?.0046f:.0034f,Sample());
            p.Brush(x,y,r,r*(smith?1.59f:.848f),smith?hair:shadow,.124f+Sample()*(elder?.246f:.196f));
        }
        if(id==0 || id==1 || id==6){
            float x=id==0?.107f:id==1?-.119f:.052f;
            float y=id==0?-.035f:id==1?-.048f:-.102f;
            p.Brush(x,y,.0035f,.0033f,umber,.786f);
        }
        return p.Finish(id);
    }
}
