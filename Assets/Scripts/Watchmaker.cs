using UnityEngine;
using static UnityEngine.Mathf;

// The objects on shore and the pieces on the stage come from the same
// patterns. Cast them into one mesh per site, in the shore materials.
// The spare UV pair stores a hinge or travel, never a glyph on these parts.
internal sealed partial class ForestMesh {
    internal void Pivot(int start,int tag,Vector3 center){
        for(int i=start;i<Mark;i++){
            uv[i]=new Vector2(uv[i].x,tag);
            grain[i]=new Vector2(center.x,center.y);
        }
    }
    internal void Inlay(int start,Vector3 at,float size,float angle,int hinge=0){
        var q=Quaternion.AngleAxis(angle,Vector3.forward);
        for(int i=start;i<Mark;i++){
            p[i]=at+q*(p[i]*size);
            normals[i]=q*normals[i];
            int k=RoundToInt(uv[i].x);
            int finish=k switch{
                0=>RelicWork.Timber, 1=>RelicWork.Gilt, 2=>RelicWork.Lining,
                3=>RelicWork.Flame, 4=>RelicWork.Glaze, 8=>RelicWork.Braid, _=>RelicWork.Copper
            };
            uv[i]=new Vector2(finish,hinge);
            grain[i]=new Vector2(at.x,at.y);
        }
    }
}

internal sealed partial class BreezeStage {
    internal static void Wheel(ForestMesh m,Vector3 p,float radius){
        int start=m.Mark;
        Wreath(m);
        m.Inlay(start,p,radius/2.11f,0,21);
    }
    internal static void BoxMirror(ForestMesh m,int mirror,Vector3 center,float size,bool slash){
        int start=m.Mark;
        Disc(m,BreezeTrial.Coupled(mirror));
        m.Inlay(start,center,size,slash?45:-45,10+mirror);
    }
    internal static void LetterSeal(ForestMesh m,Vector3 p){
        int start=m.Mark;
        Envelope(m);
        m.Inlay(start,p,.537f,-6);
    }
    internal static void Drift(ForestMesh m,Vector3 p){
        int first=m.Mark;
        Boat(m);
        m.Inlay(first,p,1.14f,0);
        for(int i=-1;i<=1;i++){
            int start=m.Mark;
            Lantern(m);
            m.Inlay(start,p+1.14f*P(.26f*i,.248f,.239f),1.14f,0);
        }
        int oar=m.Mark;
        Paddle(m);
        m.Inlay(oar,p+P(-.801f,.012f,.227f),1.15f,-23);
        m.Pivot(first,14,p);
    }
    internal static void Resonator(ForestMesh m,int voice,Vector3 p,float scale){
        int start=m.Mark;
        Chime(m,voice);
        m.Inlay(start,p,scale,0);
        m.Pivot(start,15+voice,p+Y*1.69f*scale);
    }
    internal static void Constellation(ForestMesh m,Vector3 origin,float scale){
        Vector3 Point(int i)=>(Vector3)BreezeTrial.Stars[i]*scale+origin;
        foreach(var edge in BreezeTrial.Edges){
            var a=Point(edge.x);
            var b=Point(edge.y);
            int start=m.Mark;
            Rod(m,a,b,.0059f,IslandPigments.Jade,4);
            Dot(m,Vector3.Lerp(a,b,.48f),.012f,Gold,1);
            m.Inlay(start,Vector3.zero,1,0);
        }
        for(int i=0;i<BreezeTrial.Stars.Length;i++){
            int start=m.Mark;
            StarCarving(m,i==5?Pink:Ice);
            m.Inlay(start,Point(i)-Z*.044f,i==2 || i==5?.553f:.398f,0,22);
        }
    }
    internal static void Sides(ForestMesh m,Vector3 p,float scale){
        int start=m.Mark;
        Maze(m);
        m.Inlay(start,p,scale,0);
        for(int k=0;k<2;k++){
            bool wind=k==1;
            var from=Tile(wind?3:0,wind);
            var to=Tile(wind?12:15,wind);
            start=m.Mark;
            Traveller(m,wind?Sky:Gold,wind);
            m.Inlay(start,p+(Vector3)from*scale-Z*.127f,.454f,0);
            m.Pivot(start,wind?23:19,(Vector3)(to-from)*scale);
        }
    }
}
