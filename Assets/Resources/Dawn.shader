Shader "Kongling/Dawn" {
 SubShader { Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
 Cull Off ZWrite Off
 Pass{
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float _Dusk,_Woods,_GroveMix;
 float3 _GroveFog;
 struct v2f {float4 pos:SV_POSITION;float3 dir:TEXCOORD0;};
 v2f vert(appdata_base v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.dir=v.vertex.xyz;return o;}
 float4 frag(v2f i):SV_Target {
   float3 n=normalize(i.dir);float t=saturate(n.y*1.66);
   float3 col=lerp(lerp(float3(.98,.946,.835),float3(.176,.643,.866),pow(t,.6)),
      lerp(float3(1,.73,.54),float3(.333,.359,.729),pow(t,.75)),_Dusk);
   col=lerp(col,float3(.67,.839,.95),saturate(-n.y*2));
   float s=distance(n,normalize(float3(.42,.272,1)));
   col+=float3(1,.814,.427)*(.66*(1-smoothstep(.046,.051,s))+.24*exp(-s*4.6)+.22*exp(-s*14));
   // A direction-only sky. Translation must never drag scenery across the view.
   float3 horizon=lerp(float3(.16,.42,.48),_GroveFog*float3(.94,1.02,1.04),_GroveMix);
   float3 forestSky=lerp(horizon,float3(.20,.60,.61),smoothstep(.0,.72,n.y));
   float sunlight=saturate(dot(n,normalize(float3(.63,.72,.34))));
   forestSky+=float3(.60,.49,.24)*pow(sunlight,9);
   return float4(lerp(col,forestSky,_Woods),1);
 }
 ENDCG
 } } }
