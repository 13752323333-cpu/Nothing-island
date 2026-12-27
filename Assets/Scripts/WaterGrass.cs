using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// Broad phase for yielding growth. Hundreds of stems can share one draw
// mesh. Touching a blade stirs it and pushes water back against the stroke,
// without an invisible rigid wall across a whole bed of kelp.
internal sealed class WaterGrass {
    readonly struct Stem {
        internal readonly Vector3 a,along;
        internal readonly float inverse,radius;
        internal Stem(Vector3 a,Vector3 b,float radius){
            this.a=a;along=b-a;inverse=1/Max(.00001f,along.sqrMagnitude);this.radius=radius;
        }
        internal float Press(Vector3 feet){
            var delta=feet-a;
            float f=Clamp01((delta.y+.95f)/Max(.01f,along.y));
            // Closest points between a stalk and the vertical body segment.
            float h=Clamp(along.y*f-delta.y,.24f,1.75f);
            delta.y+=h;
            float t=Clamp01(Vector3.Dot(delta,along)*inverse);
            delta-=along*t;
            return 1-SmoothStep(0,1,InverseLerp(.045f,radius*radius,delta.sqrMagnitude));
        }
    }
    readonly Dictionary<Vector2Int,List<Stem>> cells=new Dictionary<Vector2Int,List<Stem>>();
    static Vector2Int Key(Vector3 v)=>new Vector2Int(FloorToInt(v.x*.25f),FloorToInt(v.z*.25f));
    internal void Clear()=>cells.Clear();
    // Concatenate in the same order as sequential growth. Press can stop
    // early in a dense meadow, so even the order inside a tile matters.
    internal void Include(WaterGrass strip){
        foreach(var tile in strip.cells){
            if(cells.TryGetValue(tile.Key,out var old))old.AddRange(tile.Value);
            else cells.Add(tile.Key,tile.Value);
        }
    }
    internal void Add(Vector3 a,Vector3 b,float width){
        if((a-b).sqrMagnitude<.235f)return;
        var stem=new Stem(a,b,.86f+width);
        var pad=Vector3.one*stem.radius;
        var low=Key(Vector3.Min(a,b)-pad);var high=Key(Vector3.Max(a,b)+pad);
        for(int x=low.x;x<=high.x;x++)for(int z=low.y;z<=high.y;z++){
            var key=new Vector2Int(x,z);
            if(!cells.TryGetValue(key,out var list))cells.Add(key,list=new List<Stem>(8));
            list.Add(stem);
        }
    }
    internal float Resistance(Vector3 feet){
        if(!cells.TryGetValue(Key(feet),out var list))return 0;
        float compression=0;
        for(int i=0;i<list.Count;i++){
            var stem=list[i];
            if(feet.y>stem.a.y+stem.along.y+stem.radius || feet.y+2+stem.radius<stem.a.y)continue;
            compression+=stem.Press(feet);
            if(compression>=4)return 1;
        }
        return Clamp01(compression)*.46f+.54f*Clamp01(compression*.25f);
    }
}

internal sealed partial class ForestMesh {
    WaterGrass growth;
    internal void ReserveGrowth(){
        const int n=49152;
        p.Capacity=normals.Capacity=colors.Capacity=uv.Capacity=grain.Capacity=n;
        ids.Capacity=n*4;
        hard.Capacity=n/2;
    }
    Vector3 bedOffset;
    internal ForestMesh InCurrent(WaterGrass stems,Vector3 offset=default){
        growth=stems;bedOffset=offset;return this;
    }

    // Reserve a negative UV weight for flexible geometry. Preserve the same
    // root on the three vertices of a blade, its veins and attached buds.
    internal void Aquatic(int start,Vector3 root,int kind){
        for(int i=start;i<p.Count;i++){
            if((int)uv[i].x!=kind)continue;
            uv[i]=new Vector2(kind,-1-Max(0,p[i].y-root.y));
            grain[i]=new Vector2(root.x,root.z);
        }
    }
}
