Shader "Kongling/Footprint" {
 SubShader { Tags {"Queue"="Geometry+32" "RenderType"="Transparent"}
 Pass { ZWrite Off Cull Off Offset -1,-1 Blend DstColor Zero
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float _Now;
 sampler2D _Loam;
 struct io {float4 pos:SV_POSITION;float4 data:TEXCOORD0;float2 soil:TEXCOORD1;};
 io vert(appdata_full v){
    io o;o.pos=UnityObjectToClipPos(v.vertex);
    o.soil=mul(unity_ObjectToWorld,v.vertex).xz*.42553;
    float age=(_Now-v.texcoord.x)/max(.01,v.texcoord.y);
    o.data=float4(v.color.xy*2-1,v.color.z,v.color.w*(1-smoothstep(.16,1,age)));
    return o;
 }
 float4 frag(io i):SV_Target{
    float4 soil=tex2D(_Loam,i.soil);
    float2 p=i.data.xy+(soil.rg-.5)*.107;
    float centre=1-smoothstep(.0,1.,dot(p,p));
    float halo=1-smoothstep(.0,.31,abs(abs(p.x)-.44+.22*p.y));
    float contact=centre*(.22-.61*halo);
    float stamp=step(.5,i.data.z);
    float wet=saturate((i.data.z-stamp*.54)/.46);
    if(stamp>.5){
        float2 heel=(p-float2(.04,-.52))*float2(2.31,2.68);
        float2 pad=(p-float2(0,.30))*float2(1.57,2.58);
        float2 edge=(p-float2(.288,-.14))*float2(3.65,1.96);
        float2 toes=(p-float2(-.34,.77))*float2(4.53,6.25);
        float bed=min(dot(heel,heel),min(dot(pad,pad),dot(edge,edge)));
        contact=.79*(1-smoothstep(.41,1.16,min(bed,dot(toes,toes))));
    }
    float3 tint=lerp(float3(.68,.81,.92),float3(.94,.82,.71),wet);
    float deposit=saturate(.68+.33*soil.b-.54*soil.a+.13*wet);
    return float4(1-deposit*i.data.w*contact*tint,1);
 }
 ENDCG
 } } }
