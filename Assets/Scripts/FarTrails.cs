using UnityEngine;
using static UnityEngine.Mathf;

// One local coordinate system for the soil, clearings, map and waystones.
// The four spurs leave from the four outer bends of the old story walk.
internal static class FarTrails {
    internal const int Spokes=4;
    static float Bend(int id,float r)=>id*.16f+.113f*Sin(PI*InverseLerp(.345f,.689f,r));
    internal static float Ring(int id,float angle)=>.672f+.043f*Sin(angle*3+id)+.021f*Cos(angle*5-id);
    internal static Vector3 Point(int id,float radius,int arm){
        float angle=arm*PI*.5f+id*.16f;
        return ForestMesh.Rad(angle)*(radius*Ring(id,angle));
    }
    internal static Vector3 Instrument(int id,float radius,int arm){
        var cross=Point(id,radius,arm);
        return cross+cross.normalized*5.7f;
    }
    internal static float Distance(int id,float radius,float x,float z){
        float d2=x*x+z*z;
        if(d2<.27f*.27f*radius*radius || d2>.842f*.842f*radius*radius)return 1000;
        float r=Sqrt(d2),a=Atan2(z,x);
        float ring=Ring(id,a)*radius;
        float along=Abs(r-ring);
        float spoke=Bend(id,r/radius);
        float s=Sin(spoke),c=Cos(spoke);
        float width=Min(Abs(x*c+z*s),Abs(z*c-x*s));
        float end=Max(0,Max(.345f*radius-r,r-ring));
        return Min(along,Sqrt(width*width+end*end));
    }
    static float Fade(float from,float to,float v)=>SmoothStep(0,1,InverseLerp(from,to,v));
    static float Knoll(float v)=>Exp(-v*v);
    internal static float Height(int id,float x,float z,float start,float radius){
        float d2=x*x+z*z;
        if(d2<=start*start)return 0;
        float r=Sqrt(d2),a=Atan2(z,x);
        float u=x/radius,v=z/radius;
        // Broad landforms are locked to the island, while grass hummocks,
        // outcrops and weathering retain the same scale as on the inner paths.
        float h;
        switch(id){
            case 0: // Two wooded saddles and the high northern wall.
                h=3+5*Sin(3*a+1.8f)+13*Knoll((r/radius-.871f)*7)*(.52f+.48f*Cos(a*5));
                break;
            case 1: // Wind-swept folds along the birch downs.
                h=3.3f+3.5f*Sin(.083f*x+.041f*z)+5*Knoll((u+.57f-.12f*Sin(7*v))*6);
                break;
            case 2: // A sinuous channel between the banyan mesas.
                h=1+12*Fade(.07f,.42f,Abs(u+.29f*Sin(6*v)))+3.4f*Cos(8*v+3*u);
                break;
            case 3: // Blossom terraces.
                float bench=v+.137f*Sin(7*u);
                h=1.4f+4*Fade(-.68f,-.41f,bench)+5*Fade(.11f,.37f,bench)+4*Fade(.53f,.76f,bench);
                break;
            case 4: // A pair of crags separated by a long pass.
                h=17*Knoll((u-.65f)*4.2f)*Knoll((v+.24f)*2.2f)
                    +14*Knoll((u+.58f)*4)*Knoll((v-.41f)*2.6f)+3.7f*Sin(6*v+u);
                break;
            case 5: // Low drift lines along a sheltered lee.
                h=2.1f+1.5f*Sin(x*.094f+2*Cos(z*.071f))+7*Knoll((v+.81f)*6);
                break;
            default: // Tidal shelves around the willow wood.
                h=2+6.3f*Knoll((v+.59f+.12f*Sin(6*u))*6)+2.1f*Sin(a*5+.34f);
                break;
        }
        float glade=OpenCountry.Glade(id,radius,x,z);
        if(glade>0)h=Lerp(h,OpenCountry.Downs(id,u,v),glade);
        float trail=Fade(2,15,Distance(id,radius,x,z))*(1-.83f*glade);
        float folds=(PerlinNoise(31+x*.053f,73+z*.053f)-.5f)*4.7f
                  +(PerlinNoise(43+x*.16f,32+z*.16f)-.5f)*1.04f;
        return Fade(start,start+Min(37,radius*.225f),r)*
            (h+folds*(.18f+.82f*trail)+IslandRelief.Humus(x,z,id));
    }
}
