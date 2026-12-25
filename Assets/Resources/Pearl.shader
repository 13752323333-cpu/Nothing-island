Shader "Kongling/Pearl" {
 Properties { _Kind ("Surface", Float) = 5 }
 SubShader {
 Tags { "RenderType"="Opaque" }
 Pass { Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct io { float4 p:SV_POSITION; float3 ink:COLOR; float3 eye:TEXCOORD0; };
 io vert(appdata_full v){
    io o;o.p=UnityObjectToClipPos(v.vertex);
    o.ink=v.color.rgb;o.eye=UnityObjectToViewPos(v.vertex);return o;
 }
 half4 frag(io i):SV_Target{
    // Geometry carries its own warm cel shading. Preserve the dark eyes and fine gold rims.
    float3 N=normalize(cross(ddx(i.eye),ddy(i.eye)));
    float edge=1-saturate(abs(dot(normalize(i.eye),N)));
    float pearl=smoothstep(.38,.78,i.ink.g);
    float3 c=i.ink*(1+.045*pearl)+pearl*float3(.056,.055,.052);
    c=lerp(c,c*float3(.845,.872,.948),edge*edge*pearl);
    return half4(c,1);
 }
 ENDCG
 }
 UsePass "Kongling/Painted/SHADOWCASTER"
 }
}
