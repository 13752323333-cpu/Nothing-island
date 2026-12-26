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
 float oval(float2 p,float2 c,float2 extent){return length((p-c)/extent);}
 float imprint(float2 p){
    float heel=oval(p,float2(-.058,-.54),float2(.553,.326));
    float toe=oval(p,float2(.052,.367),float2(.718,.534));
    float arch=oval(p,float2(-.137,-.07),float2(.434,.48));
    return 1-smoothstep(.77,1.03,min(arch,min(heel,toe)));
 }
 float4 frag(io i):SV_Target{
    float4 soil=tex2D(_Loam,i.soil);
    float2 p=i.data.xy+(soil.rg-.5)*.107;
    float body=imprint(p);
    float rim=imprint(p+float2(.081,.057))-body;
    float tread=smoothstep(-.4,.61,cos(36*p.y-5*abs(p.x)))*(1-smoothstep(.36,.54,abs(p.x)));
    float arch=1-smoothstep(.075,.14,abs(p.y+.213));
    float contact=body*(.54+.22*tread-.34*arch);
    float3 tint=lerp(float3(.68,.81,.92),float3(.94,.82,.71),i.data.z);
    float deposit=saturate(.68+.33*soil.b-.54*soil.a+.13*i.data.z);
    return float4(1+deposit*i.data.w*(.57*rim-contact*tint),1);
 }
 ENDCG
 } } }
