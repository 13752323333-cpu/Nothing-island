using UnityEngine;
using static ForestMesh;

internal static class IslandWeather {
    // Linear distance to atmospheric extinction, with distinct sky and ground fill.
    static readonly int[] Haze={0x23636d,0xc48e4d,0x277567,0xac879b,0x975432,0x2d5982};
    static readonly int[] Sky={0x0b303f,0x625660,0x0e3637,0x514968,0x354256,0x101637};
    static readonly int[] Light={0xcce5ba,0xffc65b,0xffdd9a,0xffcddd,0xffb368,0x9edcff};
    static readonly float[] Distance={37,55,36,47,48,53};
    static readonly Vector3[] Sun={
        new Vector3(1.23f,1,.52f),new Vector3(-.88f,.31f,.34f),new Vector3(.41f,.66f,-.58f),
        new Vector3(.27f,.86f,.32f),new Vector3(.76f,.57f,.33f),new Vector3(.27f,.39f,.87f)};
    public static Color Tint(int i)=>C(Haze[i]);
    public static float Set(Chart map,Vector3 p,int index){
        Shader.SetGlobalVector("_Traveller",p);
        if(index<0){Shader.SetGlobalFloat("_IslandPresence",0);return 0;}
        var a=map.islands[index];
        float dist=new Vector2(p.x-a.x,p.z-a.z).magnitude;
        float strength=Mathf.SmoothStep(0,1,Mathf.InverseLerp(a.s,a.s-9,dist))*
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(16,5,p.y-a.y));
        Shader.SetGlobalVector("_IslandOrigin",a.P);
        Shader.SetGlobalFloat("_IslandPresence",strength);
        Shader.SetGlobalFloat("_IslandNumber",index);
        Shader.SetGlobalColor("_IslandMist",C(Haze[index]));
        Shader.SetGlobalColor("_IslandSky",C(Sky[index]));
        Shader.SetGlobalColor("_IslandLight",C(Light[index]));
        Shader.SetGlobalVector("_IslandSun",Sun[index].normalized);
        Shader.SetGlobalFloat("_MistDistance",Distance[index]);
        return strength;
    }
}
