Shader "Kongling/Bank Leaves" {
 Properties { _MainTex ("Canopy leaves",2D)="white" {} }
 SubShader { Tags {"Queue"="Transparent+15" "RenderType"="Transparent"}
 Pass { Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float _Vista, _Breeze;
 struct V {float4 p:SV_POSITION;float2 uv:TEXCOORD0;};
 V vert(appdata_base v){
     V o;float3 p=v.vertex.xyz;
     p.x+=.009*sin(p.y*3.7+_Breeze*1.21+p.x);
     o.p=UnityObjectToClipPos(float4(p,1));o.uv=v.texcoord.xy;return o;
 }
 float4 frag(V i):SV_Target {
    float4 c=tex2D(_MainTex,i.uv);
    float2 f=smoothstep(0,.022,min(i.uv,1-i.uv));
    c.a*=f.x*f.y*smoothstep(.64,.96,_Vista);
    return c;
 }
 ENDCG
 } } }
