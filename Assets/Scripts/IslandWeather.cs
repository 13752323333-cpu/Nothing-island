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
    public static Vector3 SunDirection(int island)=>island<Sun.Length?Sun[island].normalized:new Vector3(.57f,.79f,-.34f).normalized;
    public static Color Tint(int i)=>C(Haze[i]);
    // Environment and render distance follow geography, even when the
    // locomotion controller no longer considers the traveller grounded.
    // Neighbouring weather envelopes are disjoint (narrowest channel >24 m).
    public static int Nearby(Chart map,Vector3 p,int island){
        if(island>=0)return island;
        for(int i=0;i<map.islands.Length;i++){
            var a=map.islands[i];
            float dx=p.x-a.x,dz=p.z-a.z,r=a.s+12;
            if(p.y-a.y<42 && dx*dx+dz*dz<r*r)return i;
        }
        return -1;
    }
    public static float Set(Chart map,Vector3 p,int index){
        Shader.SetGlobalVector("_Traveller",p);
        // Reset every sky uniform on a cold start or after leaving a biome.
        // The high sky follows the sun used by the upper cloud deck.
        float dusk=Shader.GetGlobalFloat("_Dusk");
        Vector3 horizon=Vector3.Slerp(new Vector3(.53f,.69f,.64f).normalized,
            new Vector3(.402f,.233f,.885f).normalized,Mathf.SmoothStep(0,1,Mathf.InverseLerp(40,101,p.y)));
        Color daylight=Color.Lerp(C(0xffe0ad),C(0xffb477),dusk);
        if(index<0)index=Nearby(map,p,index);
        var a=map.islands[Mathf.Max(index,0)];
        float dist=new Vector2(p.x-a.x,p.z-a.z).magnitude;
        float strength=index<0?0:Mathf.SmoothStep(0,1,Mathf.InverseLerp(a.s+12,a.s-8,dist))*
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(38,5,p.y-a.y));
        Shader.SetGlobalVector("_IslandOrigin",a.P);
        Shader.SetGlobalFloat("_IslandPresence",strength);
        Shader.SetGlobalFloat("_IslandNumber",index);
        int palette=Mathf.Max(0,index);
        Shader.SetGlobalColor("_IslandMist",index<0?C(0x6baab3):C(Haze[palette]));
        Shader.SetGlobalColor("_IslandSky",index<0?C(0x194663):C(Sky[palette]));
        Shader.SetGlobalColor("_IslandLight",Color.Lerp(daylight,C(Light[palette]),strength));
        Shader.SetGlobalVector("_IslandSun",Vector3.Slerp(horizon,Sun[palette].normalized,strength));
        Shader.SetGlobalFloat("_MistDistance",Mathf.Lerp(235,Distance[palette],strength));
        return strength;
    }
}
