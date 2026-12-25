using UnityEngine;
using static ForestMesh;

internal static class IslandWeather {
    // Linear distance to atmospheric extinction, with distinct sky and ground fill.
    static readonly int[] Haze={0xa4b8b2,0xf2d59c,0x82967a,0xd9c5c7,0xcf9c69,0x8da7c3};
    static readonly int[] Sky={0x6e8987,0x819fba,0x577861,0x999aa8,0x718e89,0x192c50};
    static readonly int[] Light={0xc2d6d4,0xffce79,0xe3b86e,0xe6d4d2,0xffb366,0xacccff};
    static readonly float[] Distance={36,108,53,69,79,84};
    static readonly Vector3[] Sun={
        new Vector3(.32f,.92f,-.16f),new Vector3(-.88f,.31f,.34f),new Vector3(.41f,.66f,-.58f),
        new Vector3(.27f,.86f,.32f),new Vector3(.76f,.57f,.33f),new Vector3(.27f,.39f,.87f)};
    public static Color Tint(int i)=>C(Haze[i]);
    public static void Set(Chart map,Vector3 p,int index){
        Shader.SetGlobalVector("_Traveller",p);
        if(index<0){Shader.SetGlobalFloat("_IslandPresence",0);return;}
        var a=map.islands[index];
        float dist=new Vector2(p.x-a.x,p.z-a.z).magnitude;
        float strength=Mathf.SmoothStep(0,1,Mathf.InverseLerp(a.s,a.s-9,dist))*
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(16,5,p.y-a.y));
        Shader.SetGlobalFloat("_IslandPresence",strength);
        Shader.SetGlobalFloat("_IslandNumber",index);
        Shader.SetGlobalColor("_IslandMist",C(Haze[index]));
        Shader.SetGlobalColor("_IslandSky",C(Sky[index]));
        Shader.SetGlobalColor("_IslandLight",C(Light[index]));
        Shader.SetGlobalVector("_IslandSun",Sun[index].normalized);
        Shader.SetGlobalFloat("_MistDistance",Distance[index]);
    }
}
