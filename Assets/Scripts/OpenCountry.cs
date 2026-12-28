using UnityEngine;
using static UnityEngine.Mathf;

// A continuous boundary for the turf, tree line and lower storey. The
// coordinate system is the finished island, including its stretched coast.
internal static class OpenCountry {
    internal static bool HasDowns(int id)=>id==0 || id==1 || id==3 || id==5;
    static float Belt(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));

    internal static float Glade(int id,float radius,float x,float z){
        if(!HasDowns(id))return 0;
        float u=x/radius,v=z/radius;
        float edge;
        switch(id){
            case 0:
                // From the mill to the south cape. Keep the old forest around
                // the spring and the home garden on the north-east hillside.
                edge=.18f-v+.16f*Sin(6*u-.7f)-.23f*u;
                edge=Max(edge,Abs(u+.055f)-.57f+.093f*Sin(9*v));
                // A low saddle opens the north-west cape to the outer trail.
                edge=Max(edge,-u+.19f*v-.39f);
                break;
            case 1:
                // A wide windswept river plain between two birch copses.
                edge=.64f-Abs(u-.24f*Sin(4*v)-.105f)+.17f*v;
                break;
            case 3:
                // Cherry stands hug the high shelf and curve around the lee.
                edge=.45f-v+.24f*Sin(5*u)-.17f*u;
                edge=Min(edge,.82f+u+.13f*Cos(8*v));
                break;
            default:
                edge=.57f+v-.17f*Cos(8*u+v);
                break;
        }
        edge+=.17f*(PerlinNoise(31+x*.039f,57+z*.039f)-.5f);
        return Belt(-.105f,.14f,edge);
    }
    internal static float Glade(Place land,Vector3 point)=>
        Glade(land.relief.Index,land.s,point.x-land.x,point.z-land.z);

    // Broad navigable slopes. One side of each ridge has a long, easy
    // approach. The higher silhouettes are offset from the instrument paths.
    static float Spur(float u,float v)=>Exp(-u*u-v*v);
    internal static float Downs(int id,float u,float v){
        switch(id){
            case 0:
                return 1.7f+1.5f*Sin(7*u+3*v)+1.2f*Cos(11*v-2*u)
                    +14*Spur((u+.69f)*5,(v+.37f+.36f*u)*3.5f)
                    +6*Spur((u-.53f)*4,(v+.69f)*6);
            case 1:
                return 1.4f+1.7f*Sin(7*v+3*u)
                    +9*Spur((u+.54f+.14f*Sin(4*v))*5,(v+.56f)*2.6f)
                    +5*Spur((u-.49f)*5,(v-.62f)*4);
            case 3:
                return 1.2f+3.8f*Belt(-.37f,.07f,v+.15f*Cos(5*u))
                    +1.05f*Sin(9*u-2*v)+6*Spur((u-.65f)*4,(v+.27f)*4);
            default:
                return 1.5f+1.38f*Sin(11*v-2*u+.85f*Sin(7*u))
                    +4*Spur((u+.67f)*5,(v-.54f)*3);
        }
    }
}
