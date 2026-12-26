using System.Collections.Generic;
using UnityEngine;

// Collision is built once when the island or the water cell is made. Reuse
// the sculpted outlines, including real holes, instead of blocking a whole
// ship or archway with its bounds. The draw mesh and its normals never change.
internal sealed partial class ForestMesh {
    List<Vector2Int> covered;
    internal ForestMesh TrackHulls(){
        covered=new List<Vector2Int>();return this;
    }
    void Covered(int start)=>covered?.Add(new Vector2Int(start,p.Count));

    internal enum Skin { Structure, Seabed, Prop, Pool }
    // SolidSkin reads triangle indices. Capture its cursor before adding a prop.
    internal int SkinStart=>ids.Count;
    internal void SolidSkin(int first=0,Skin kind=Skin.Structure,float pitch=.076f){
        if(first>=ids.Count)return;
        // Keep existing simplified hulls on timbers, terrain and vaults.
        var used=new bool[p.Count];
        foreach(int i in hard)used[i]=true;
        // A chamfer has separate render and hull corners. Doubled timber
        // rings also carry intermediate vertices. Neither needs another hull.
        if(covered!=null)foreach(var span in covered)
            for(int i=span.x;i<span.y;i++)used[i]=true;
        var map=new Dictionary<Vector3Int,int>();
        var faces=new HashSet<Vector3Int>();
        int Weld(int i){
            var cell=Vector3Int.RoundToInt(p[i]/pitch);
            if(map.TryGetValue(cell,out int at))return at;
            map.Add(cell,i);
            return i;
        }
        for(int j=first;j<ids.Count;j+=3){
            int a=ids[j],b=ids[j+1],c=ids[j+2];
            if(used[a] && used[b] && used[c])continue;
            if(kind==Skin.Seabed){
                int tag=(int)uv[a].x;
                // Water, drifting petals, plankton and living stems have
                // their own motion. Never cook them into the seabed.
                if(tag==3 || tag==7 || tag==8 || tag==9 || tag==10)continue;
            }
            if(kind==Skin.Prop && uv[a].x==3)continue;
            if(kind==Skin.Pool && (uv[a].x==1 || uv[a].x==3))continue;
            a=Weld(a);b=Weld(b);c=Weld(c);
            if(a==b || b==c || a==c)continue;
            if(Vector3.Cross(p[b]-p[a],p[c]-p[a]).sqrMagnitude<1e-10f)continue;
            // Silk, planks, glass and leaves on a screen can be approached
            // from either side. Canonicalize once before inserting both faces.
            if(a>b)(a,b)=(b,a);
            if(b>c)(b,c)=(c,b);
            if(a>b)(a,b)=(b,a);
            if(faces.Add(new Vector3Int(a,b,c))){
                Hull(a,b,c);
                Hull(a,c,b);
            }
        }
    }
}
