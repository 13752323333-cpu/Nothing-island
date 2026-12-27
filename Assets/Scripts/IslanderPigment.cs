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
        readonly Color32 baseColor;
        internal PortraitPaint(Islander face){
            bottom=face.JawY+.0001f;
            span=.2669f-bottom;
            baseColor=(Color32)face.skin;
            for(int i=0;i<size;i++){
                float t=(i+.5f)/size;
                longitude[i]=Sin(Clamp((t-.5f)/PortraitSpan,-.5f,.5f)*PI);
                latitude[i]=bottom+span*t;
                breadth[i]=face.Width(latitude[i]);
            }
            for(int i=0;i<pixels.Length;i++)pixels[i]=baseColor;
        }
        int U(float x,float width)=>
            Clamp(FloorToInt(size*(.5f+PortraitSpan*Asin(Clamp(x/width,-1,1))/PI)),0,size-1);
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
        // Short, close-cropped stubble. Following the jaw in face UVs
        // keeps the cut edge continuous at both sideburns.
        internal void Beard(Islander a,Color charcoal){
            var seed=new System.Random(411);
            for(int j=0;j<size;j++){
                float y=latitude[j];
                if(y>.019f)break;
                for(int i=0;i<size;i++){
                    float x=Abs(longitude[i]*breadth[j]);
                    float edge=-.194f+Max(0,x-.027f)*.99f+Max(0,x-.103f)*.713f;
                    float beard=SmoothStep(0,1,InverseLerp(.036f,-.033f,y-edge));
                    float moustache=Hill((y+.128f+.024f*Pow(x/.079f,2))/.018f)*Hill(Pow(x/.087f,3));
                    float tuft=Hill(x/.034f)*Hill((y+.175f)/.012f);
                    float amount=Max(beard,.831f*moustache+.602f*tuft);
                    if(amount<.004f)continue;
                    int k=i+j*size;
                    float fibre=Lerp(.476f,(float)seed.NextDouble(),InverseLerp(.995f,.946f,Abs(longitude[i])));
                    float depth=InverseLerp(-.116f,a.JawY,y);
                    pixels[k]=(Color32)Color.Lerp(pixels[k],charcoal,amount*(.482f+.297f*fibre+.131f*depth));
                }
            }
        }

        internal Texture2D Finish(int id){
            const int margin=(int)(size*(1-PortraitSpan)/2);
            for(int row=0;row<size;row++){
                int first=row*size,last=first+size-1;
                for(int i=0;i<margin;i++){
                    float f=SmoothStep(0,1,i/(float)margin);
                    pixels[first+i]=Color32.Lerp(baseColor,pixels[first+margin],f);
                    pixels[last-i]=Color32.Lerp(baseColor,pixels[last-margin],f);
                }
            }
            var map=new Texture2D(size,size,TextureFormat.RGBA32,true){
                name=IslandFolk.Names[id]+" · 面部叠彩",
                wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=2
            };
            map.SetPixels32(pixels);
            map.Apply(true,VillageMesh.Discard);
            return map;
        }
    }

    float EyeSpacing=>id switch{0=>.09f,1=>.081f,2=>.079f,3=>.101f,4=>.075f,5=>.084f,_=>.087f};
    float EyeWidth=>id switch{0=>.041f,1=>.034f,2=>.034f,3=>.049f,4=>.036f,5=>.037f,_=>.043f};
    float EyeHeight=>id switch{0=>.026f,1=>.0154f,2=>.0113f,3=>.0446f,4=>.0132f,5=>.0166f,_=>.0214f};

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
        p.Brush(0,child?.179f:id==4?.101f:.199f,.318f,.121f,hairline,child?.668f:id==4?.718f:.53f);
        p.Brush(0,.085f,.11f,.072f,light,smith?.115f:.257f);
        p.Brush(0,JawY,.179f,.092f,shadow,.352f);
        p.Brush(0,-MouthY-.044f,.068f,.041f,light,child?.156f:.278f);
        if(id==1||id==6)p.Brush(0,-MouthY-.026f,.036f,.011f,shadow,.248f);
        for(int s=-1;s<=1;s+=2){
            float eye=s*EyeSpacing;
            float x=s*Cheek;
            p.Brush(x,.013f,.062f,.26f,shadow,child?.282f:smith?.611f:.41f);
            p.Brush(x*.898f,.077f,.084f,.172f,hairline,.338f);
            p.Brush(x*.759f,-.129f,.087f,.091f,shadow,child?.116f:.23f,s*.529f);
            p.Brush(x*.578f,-.08f,.117f,.076f,warm,child?.359f:.17f);
            p.Brush(x*.527f,-.06f,.069f,.042f,rouge,
                child?.258f:id==0?.187f:elder?.174f:.082f,s*.073f);
            p.Brush(x*.631f,-.041f,.041f,.019f,light,child?.209f:.266f,s*.19f);

            // Socket, lower lid bounce and soft contact from the lashes.
            p.Brush(eye,.013f,EyeWidth*1.717f,.056f,lid,child?.231f:elder?.533f:.471f,s*.113f);
            p.Brush(eye,smith?.02f:.05f,.078f,smith?.051f:.027f,hairline,smith?.553f:.127f,s*.14f);
            float h=EyeHeight;
            // A second soft crease under the folded lid is strongest
            // on Tao and Lu, and quieter behind the bookbinder's frames.
            if(!child){
                float strength=elder?.263f:smith?.217f:.12f;
                p.Stroke(new(eye-s*.033f,h+.002f),new(eye,h+.022f),
                    new(eye+s*.042f,h-.003f),.0045f,umber,strength);
                p.Stroke(new(eye-s*.03f,h+.012f),new(eye,h+.031f),
                    new(eye+s*.045f,h+.002f),.008f,light,strength*.82f);
            }
            p.Stroke(new(eye-s*EyeWidth,0),new(eye,.012f+2*h),
                new(eye+EyeWidth*s,.004f),.015f,lid,child?.199f:.323f);
            p.Stroke(new(eye-s*EyeWidth,-.004f),new(eye,-1.94f*h),
                new(eye+EyeWidth*s,-.002f),elder?.013f:.008f,shadow,elder?.239f:.137f);
            p.Stroke(new(eye-s*EyeWidth*.781f,-.01f),new(eye,-1.92f*h-.011f),
                new(eye+EyeWidth*s,-.008f),.0068f,light,child?.066f:elder?.172f:.088f);
            p.Brush(eye+s*.019f,h+.018f,.041f,.012f,light,.359f,s*.147f);
            // Tear duct, nose bridge and alae.
            p.Brush(eye-s*EyeWidth,-.003f,.016f,.013f,rouge,.281f);
            float wing=elder||smith?.032f:.023f;
            float baseY=-NoseY-.009f;
            p.Brush(s*.026f,-NoseY*.49f,.024f,.069f,shadow,child?.088f:smith?.36f:.19f,-s*.196f);
            p.Brush(s*wing,-NoseY-.004f,.022f,.021f,warm,child?.238f:.172f);
            p.Brush(s*wing,baseY,.013f,.0067f,umber,child?.195f:.421f,s*.195f);
            if(!child)p.Brush(s*(wing-.005f),baseY,.009f,.0044f,umber,elder||smith?.719f:.578f,s*.214f);
            p.Brush(s*(wing+.012f),baseY,.009f,.011f,shadow,child?.027f:.212f);
            p.Brush(s*.013f,-MouthY+.022f,.008f,.022f,light,.132f,-s*.165f);
            p.Brush(s*LipWidth,-MouthY+.004f,.017f,.014f,umber,elder?.356f:.214f);
            if(elder || smith){
                // Laugh lines, crow's feet and the hollow below the brow.
                p.Stroke(new(s*.041f,-NoseY+.002f),new(s*.081f,-.108f),
                    new(s*.085f,-.173f),.009f,umber,smith?.173f:.321f);
                p.Stroke(new(s*.047f,-NoseY),new(s*.089f,-.107f),
                    new(s*.091f,-.164f),.0085f,light,smith?.181f:.223f);
                for(int j=0;j<3;j++){
                    float v=-.008f*j-.002f;
                    p.Stroke(new(eye+s*.036f,v),new(eye+s*.053f,v-.006f*j),
                        new(eye+s*.071f,v+.003f-.009f*j),.0021f,umber,.267f);
                }
                p.Stroke(new(eye-s*.047f,-.021f),new(eye,-.054f),new(eye+s*.046f,-.024f),
                    .0035f,shadow,.188f);
            }
        }
        p.Brush(0,-NoseY*.49f,.016f,.061f,light,child?.135f:.351f);
        p.Brush(0,-NoseY,.037f,.023f,warm,child?.397f:.257f);
        p.Brush(-.004f,-NoseY+.005f,.016f,.009f,pearl,child?.397f:.406f);
        p.Brush(0,-NoseY-.014f,.033f,.012f,shadow,child?.137f:.361f);
        p.Brush(0,-MouthY,.077f,.032f,rouge,child?.173f:id==0?.218f:.132f);
        p.Brush(0,-MouthY-(child?.035f:.019f),.041f,.011f,shadow,child?.179f:.305f);
        p.Brush(0,-MouthY+.013f,.021f,.007f,light,.206f);
        if(id==1 || id==2 || smith){
            for(int s=-1;s<=1;s+=2){
                p.Brush(s*.051f,-.052f,.025f,.074f,shadow,smith?.432f:.228f,s*.28f);
                p.Stroke(new(s*.024f,.034f),new(s*.022f,-.038f),new(s*.038f,-NoseY),
                    .011f,shadow,smith?.321f:.193f);
                if(smith)p.Brush(s*.107f,-.122f,.048f,.061f,umber,.461f,s*.306f);
            }
        }
        if(id==3){
            p.Brush(0,-.159f,.036f,.018f,rouge,.353f);
            p.Brush(0,-.079f,.024f,.0069f,umber,.644f);
        }
        if(elder){
            for(int i=0;i<3;i++){
                float y=.079f+.017f*i;
                p.Stroke(new(-.102f,y+.011f),new(.003f,y-.008f),new(.1f,y+.006f),.0025f,shadow,.211f);
            }
        }
        if(id==2){
            // Sun-kissed cheeks and a hat shadow that clears the brows.
            p.Brush(0,.17f,.316f,.174f,Dye(0x4d2d25),.936f);
            p.Brush(0,-.235f,.098f,.05f,Dye(0xb3a58f),.882f);
            for(int s=-1;s<=1;s+=2){
                p.Brush(s*.106f,-.067f,.069f,.037f,light,.31f,s*.39f);
                p.Brush(s*.141f,-.082f,.03f,.12f,hair,.531f,s*1.36f);
                p.Stroke(new(s*.021f,-.103f),new(s*.058f,-.104f),new(s*.052f,-.08f),.0067f,umber,.371f);
                p.Stroke(new(s*.048f,-.098f),new(s*.092f,-.112f),new(s*.096f,-.179f),.009f,umber,.367f);
                p.Stroke(new(s*.024f,-.062f),new(s*.019f,.033f),new(s*.043f,.041f),.012f,shadow,.352f);
                p.Stroke(new(s*.038f,-.024f),new(s*.075f,-.065f),new(s*.136f,-.038f),
                    .004f,umber,.277f);
                p.Stroke(new(s*.039f,-.122f),new(s*.073f,-.137f),new(s*.083f,-.182f),
                    .004f,shadow,.236f);
            }
        }
        if(smith){
            p.Beard(this,Dye(0x473832));
            for(int s=-1;s<=1;s+=2){
                p.Brush(s*.019f,.022f,.02f,.047f,umber,.486f,s*.18f);
                p.Brush(s*.104f,-.135f,.039f,.078f,shadow,.389f,-s*.471f);
                p.Stroke(new(s*.006f,.007f),new(s*.009f,.033f),new(s*.021f,.054f),.0041f,umber,.39f);
                p.Brush(s*.102f,-.061f,.049f,.021f,light,.336f,s*.361f);
            }
        }
        // Deterministic, asymmetric sun marks and stubble. Never advance the
        // gameplay random stream or generate a different face on a revisit.
        var random=new System.Random(71+id*311);
        float Sample()=> (float)random.NextDouble();
        int dots=id switch{0=>11,1=>5,2=>51,3=>0,4=>16,5=>14,_=>13};
        for(int j=0;j<dots;j++){
            float side=Sample()>.5f?1:-1;
            float x=side*Lerp(.056f,.145f,Sample());
            float y=smith?-.174f+Sample()*.058f+Abs(x)*.328f:elder?-.044f-Sample()*.069f:-.053f-.022f*Sample();
            float r=Lerp(.0012f,elder?.0046f:.0034f,Sample());
            p.Brush(x,y,r,r*(smith?1.59f:.848f),smith?hair:shadow,.124f+Sample()*(elder?.246f:.196f));
        }
        if(id==0){
            // A cinnabar dot on the forehead, distinct from the small cheek mole.
            p.Brush(0,.092f,.0117f,.0124f,Dye(0xbc5140),.631f);
            p.Brush(0,.092f,.0087f,.0092f,Dye(0x842c23),1);
            p.Brush(-.0022f,.095f,.0028f,.0026f,pearl,.489f);
            float x=.107f,y=-.035f;
            p.Brush(x,y,.0035f,.0033f,umber,.786f);
        }
        for(int s=-1;s<=1;s+=2){
            float x=s*(smith||elder?.024f:.017f);
            p.Brush(x,-NoseY-.013f,.0083f,.004f,umber,child?.174f:id==0?.28f:.421f,-s*.23f);
            if(!elder)continue;
            for(int j=0;j<3;j++){
                float y=-.103f-.013f*j;
                p.Stroke(new(s*.097f,y),new(s*.126f,y+.014f),new(s*.139f,y+.035f),
                    .0023f,shadow,id==2?.244f:.129f);
            }
            p.Brush(s*.052f,-MouthY+.005f,.031f,.016f,warm,.144f,s*.24f);
        }
        return p.Finish(id);
    }
}
