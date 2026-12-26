using UnityEngine;
using static UnityEngine.Mathf;

// Contact in the sand is much finer than the one-metre floor mesh. Only
// stamp surfaces that actually meet the bed. The roof of a ruin, suspended
// lanterns, moving animals and the upper leaves don't leave a mark.
internal sealed partial class ForestMesh {
    internal void TraceFoot(float[] floor,float[] print,int width,float density,Vector3 center){
        float half=width*.5f-.5f;
        for(int j=0;j<ids.Count;j+=3){
            var a=p[ids[j]]-center;
            if(Abs(a.x)>half/density+6 || Abs(a.z)>half/density+6)continue;
            var u=p[ids[j+1]]-center-a;
            var v=p[ids[j+2]]-center-a;
            float det=u.x*v.z-u.z*v.x;
            if(Abs(det)<.000001f)continue;
            int left=Max(0,CeilToInt(half+(a.x+Min(0,Min(u.x,v.x)))*density));
            int right=Min(width-1,FloorToInt(half+(a.x+Max(0,Max(u.x,v.x)))*density));
            int low=Max(0,CeilToInt(half+(a.z+Min(0,Min(u.z,v.z)))*density));
            int high=Min(width-1,FloorToInt(half+(a.z+Max(0,Max(u.z,v.z)))*density));
            for(int z=low;z<=high;z++)for(int x=left;x<=right;x++){
                float dx=(x-half)/density-a.x,dz=(z-half)/density-a.z;
                float s=(dx*v.z-dz*v.x)/det,t=(dz*u.x-dx*u.z)/det;
                if(s<0 || t<0 || s+t>1)continue;
                int at=x+z*width;
                float h=a.y+u.y*s+v.y*t-floor[at];
                // A stone buried just below its centre has two boundaries.
                // Keep the closer one, without staining beneath open arches.
                float contact=Clamp01(1-Max(h*.96f,-h*2.92f));
                print[at]=Max(print[at],contact);
            }
        }
    }
}

public sealed partial class DeepSea {
    Texture2D sediment;

    // Two small separable washes and a taper on the lee side. Bake once on
    // entry. No scene queries, second camera or per-frame texture writes.
    void TraceSand(ForestMesh bed,ForestMesh ruin,ForestMesh fittings){
        const int width=288;
        const float span=24,density=width/span,half=width*.5f-.5f;
        var floor=new float[width*width];
        var stamp=new float[floor.Length];
        for(int z=0;z<width;z++)for(int x=0;x<width;x++)
            floor[x+z*width]=bed.OnSand(anchor.x+(x-half)/density,anchor.z+(z-half)/density).y-anchor.y;
        ruin.TraceFoot(floor,stamp,width,density,anchor);
        fittings?.TraceFoot(floor,stamp,width,density,Vector3.zero);
        var scratch=new float[floor.Length];
        void Spread(float[] source,float[] dest,int skip){
            for(int line=0;line<width;line++){
                int begin=skip==1?line*width:line;
                for(int i=2,at=begin+2*skip;i<width-2;i++,at+=skip){
                    dest[at]=(.375f*source[at]+.25f*(source[at-skip]+source[at+skip])+
                              .0625f*(source[at-2*skip]+source[at+2*skip]));
                }
            }
        }
        Spread(stamp,scratch,1);
        Spread(scratch,stamp,width);
        var pixels=new Color32[stamp.Length];
        // The lee trails follow the current, independent of the camera.
        int drift=isle%2==0?1:-1;
        for(int z=2;z<width-2;z++)for(int x=2;x<width-2;x++){
            int k=x+z*width;
            float broad=0,lee=0;
            if(x>16 && x<width-17 && z>16 && z<width-17){
                for(int j=-3;j<=3;j++){
                    int row=k+j*3*width;
                    broad+=stamp[row-6]+stamp[row-3]+stamp[row]+stamp[row+3]+stamp[row+6];
                }
                broad/=35;
                for(int j=1;j<=7;j++)
                    lee+=stamp[k-j*2*drift-width*((j*3+2)/4)]*(8-j);
                lee/=28;
            }
            pixels[k]=new Color(stamp[k],broad,lee,.5f+floor[k]/14);
        }
        sediment=new Texture2D(width,width,TextureFormat.RGBA32,true,true){
            name="Silt around the mooring",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear
        };
        sediment.SetPixels32(pixels);sediment.Apply(true,true);
        mat.SetTexture("_Sediment",sediment);
        mat.SetVector("_Mooring",new Vector4(anchor.x,anchor.y,anchor.z,1/span));
    }
}
