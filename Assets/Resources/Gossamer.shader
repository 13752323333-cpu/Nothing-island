Shader "Kongling/Gossamer" {
 Properties { _Kind ("Surface",Float)=6 }
 SubShader {Tags{"Queue"="Transparent" "RenderType"="Transparent"}
 Pass {Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float _GroveMix;
 struct vary {float4 p:SV_POSITION;float4 c:COLOR;};
 vary vert(appdata_full v){
     vary o;o.p=UnityObjectToClipPos(v.vertex);
     float vein=smoothstep(.53,.65,v.color.r);
     o.c=lerp(float4(.79,.9,.94,.134),float4(1,.994,.953,.86),vein);
     o.c.rgb*=lerp(float3(1,1,1),float3(.88,.93,.98),_GroveMix);
     return o;
 }
 half4 frag(vary i):SV_Target{return i.c;}
 ENDCG
 } } }
