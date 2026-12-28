using UnityEngine;
using static ForestMesh;

internal static class IslandWeather {
    // Linear distance to atmospheric extinction, with distinct sky and ground fill.
    static readonly int[] Haze={0x5b7365,0xb88a59,0x698263,0xb68d88,0x975936,0x405776};
    static readonly int[] Sky={0x284741,0x66585b,0x354d40,0x615367,0x524954,0x1c203b};
    static readonly int[] Light={0xf5daae,0xf2c47a,0xf6d7a6,0xf6c9bb,0xf9b774,0xbed6f3};
    static readonly float[] Distance={37,55,36,47,48,53};
    static readonly Vector3[] Sun={
        new Vector3(1.23f,.54f,.52f),new Vector3(-.88f,.31f,.34f),new Vector3(.41f,.66f,-.58f),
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
            float dx=p.x-a.x,dz=p.z-a.z;
            float r=(a.relief?.Coast(dx,dz)??a.s)+12;
            if(dx*dx+dz*dz<r*r && p.y-Mathf.Max(a.y,a.Floor(p))<42)return i;
        }
        return -1;
    }
    public static float Set(Chart map,Vector3 p,int index){
        Shader.SetGlobalVector("_Traveller",p);
        Shader.SetGlobalFloat("_OpenSky",0);
        // Reset every sky uniform on a cold start or after leaving a biome.
        // The high sky follows the sun used by the upper cloud deck.
        float dusk=Shader.GetGlobalFloat("_Dusk");
        Vector3 horizon=Vector3.Slerp(new Vector3(.53f,.69f,.64f).normalized,
            new Vector3(.402f,.233f,.885f).normalized,Mathf.SmoothStep(0,1,Mathf.InverseLerp(40,101,p.y)));
        Color daylight=Color.Lerp(C(0xffe0ad),C(0xffb477),dusk);
        if(index<0 && p.y<57){
            var q=p-HiddenCove.Center;
            float coast=HiddenCove.Coast(Mathf.Atan2(q.z,q.x));
            float margin=coast-Mathf.Sqrt(q.x*q.x+q.z*q.z);
            if(margin> -12){
                float amount=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-12,8,margin))*
                    Mathf.SmoothStep(0,1,Mathf.InverseLerp(37,7,p.y-HiddenCove.Floor(p)));
                Shader.SetGlobalFloat("_LocalRadius",coast);
                Shader.SetGlobalVector("_IslandOrigin",HiddenCove.Center);
                Shader.SetGlobalFloat("_IslandPresence",amount);
                Shader.SetGlobalFloat("_IslandNumber",HiddenCove.Index);
                Shader.SetGlobalColor("_IslandMist",C(0x597b70));
                Shader.SetGlobalColor("_IslandSky",C(0x274947));
                Shader.SetGlobalColor("_IslandLight",Color.Lerp(daylight,C(0xffe4ab),amount));
                Shader.SetGlobalVector("_IslandSun",Vector3.Slerp(horizon,new Vector3(.61f,1,-.44f).normalized,amount));
                Shader.SetGlobalFloat("_MistDistance",Mathf.Lerp(235,51,amount));
                return amount;
            }
        }
        var a=map.islands[Mathf.Max(index,0)];
        float dist=new Vector2(p.x-a.x,p.z-a.z).magnitude;
        float radius=a.relief?.Coast(p.x-a.x,p.z-a.z)??a.s;
        float ground=Mathf.Max(a.y,a.Floor(p));
        float strength=index<0?0:Mathf.SmoothStep(0,1,Mathf.InverseLerp(radius+12,radius-8,dist))*
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(38,5,p.y-ground));
        Shader.SetGlobalFloat("_LocalRadius",index<0?0:radius);
        Shader.SetGlobalVector("_IslandOrigin",a.P);
        Shader.SetGlobalFloat("_IslandPresence",strength);
        Shader.SetGlobalFloat("_IslandNumber",index);
        int palette=Mathf.Max(0,index);
        // Blend across a broad approach rather than switching skies under
        // individual trees. The leeward island keeps its moonlit palette.
        float open=OpenCountry.HasDowns(index)?.53f+.47f*OpenCountry.Glade(a,p):0;
        Shader.SetGlobalFloat("_OpenSky",open*strength);
        float sunlit=index==5?0:open;
        var mist=Color.Lerp(C(0xabc7cc),C(0xe7bd92),dusk);
        var sky=Color.Lerp(C(0x2b7bbd),C(0x576696),dusk);
        Shader.SetGlobalColor("_IslandMist",index<0?C(0x8ea8a3):Color.Lerp(C(Haze[palette]),mist,sunlit));
        Shader.SetGlobalColor("_IslandSky",index<0?C(0x395566):Color.Lerp(C(Sky[palette]),sky,sunlit));
        Shader.SetGlobalColor("_IslandLight",Color.Lerp(daylight,C(Light[palette]),strength));
        Shader.SetGlobalVector("_IslandSun",Vector3.Slerp(horizon,Sun[palette].normalized,strength));
        Shader.SetGlobalFloat("_MistDistance",Mathf.Lerp(235,Mathf.Lerp(Distance[palette],index==5?115:168,open),strength));
        return strength;
    }
}
