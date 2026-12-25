Shader "Kongling/Dawn" {
 SubShader { Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
 Cull Off ZWrite Off
 Pass{
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 #include "IslandAir.cginc"
 #include "ValleySky.cginc"
 struct v2f {float4 pos:SV_POSITION;float3 dir:TEXCOORD0;};
 v2f vert(appdata_base v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.dir=v.vertex.xyz;return o;}
 float4 frag(v2f i):SV_Target {
   float3 sky=ValleySky(normalize(i.dir));
   return float4(lerp(sky,lerp(float3(.17,.65,.73),float3(.19,.373,.359),_GroveMix),_WaterView),1);
 }
 ENDCG
 } } }
