using UnityEngine;
using System.Collections.Generic;

// A single dynamic draw for soft lights, four-point glints and their contact
// with the pond. Vertices are kept in their parent's local coordinates.
internal sealed class Radiance : System.IDisposable {
    readonly Material glow=new Material(Resources.Load<Shader>("BreezeGlow"));
    readonly Mesh mesh=new Mesh{name="微光"};
    readonly GameObject body=new GameObject("萤火与倒影");
    readonly List<int> tris=new List<int>(768);
    readonly List<Vector3> points=new List<Vector3>(512);
    readonly List<Vector2> corners=new List<Vector2>(512),types=new List<Vector2>(512);
    readonly List<Color32> tints=new List<Color32>(512);
    public Radiance(Transform parent){
        body.transform.SetParent(parent,false);
        mesh.MarkDynamic();
        body.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=body.AddComponent<MeshRenderer>();
        r.sharedMaterial=glow;
        r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows=false;
    }
    public void Dot(Vector3 q,float size,Color color,float alpha,int kind=0){
        if(size<.001f || alpha<.004f)return;
        int i=points.Count;
        color.a=alpha;
        var sizeType=new Vector2(size,kind);
        for(int k=0;k<4;k++){
            points.Add(q);tints.Add(color);types.Add(sizeType);
            corners.Add(new Vector2(k==0||k==3?-1:1,k<2?-1:1));
        }
        tris.Add(i);tris.Add(i+1);tris.Add(i+2);tris.Add(i+2);tris.Add(i+3);tris.Add(i);
    }
    public void Draw(float t){
        glow.SetFloat("_Hour",t);
        mesh.Clear();
        if(points.Count==0)return;
        mesh.SetVertices(points);mesh.SetUVs(0,corners);mesh.SetUVs(1,types);
        mesh.SetColors(tints);mesh.SetTriangles(tris,0);
        var box=mesh.bounds;box.Expand(3.4f);mesh.bounds=box;
        tris.Clear();points.Clear();tints.Clear();types.Clear();corners.Clear();
    }
    public void Dispose(){
        if(body)body.SetActive(false);
        IslandResources.Free(body);IslandResources.Free(mesh);IslandResources.Free(glow);
    }
}
