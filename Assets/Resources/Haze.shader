Shader "Kongling/Haze" {
 SubShader{Tags{"Queue"="Transparent" "RenderType"="Transparent"}
 Pass{ Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float4 _Tint;
 struct v2f {float4 p:SV_POSITION; float2 uv:TEXCOORD0;};
 v2f vert(appdata_base v){v2f o;o.p=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy*2-1;return o;}
 float4 frag(v2f i):SV_Target{float a=saturate(1-length(i.uv));return float4(_Tint.rgb,_Tint.a*a*a);}
 ENDCG
 } } }
