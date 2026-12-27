Shader "Kongling/TideLens" {
 Properties { _MainTex ("Scene",2D)="black" {} }
 SubShader { Cull Off ZWrite Off ZTest Always
 Pass {
    CGPROGRAM
    #pragma target 3.0
    #pragma vertex vert_img
    #pragma fragment frag
    #include "UnityCG.cginc"
    sampler2D _MainTex;
    float4 _MainTex_TexelSize;
    float _Wet;
    float4 frag(v2f_img i):SV_Target{
        // Scattering and occlusion are integrated in world space. This pass
        // only softens highlights and leaves blacks and the diver intact.
        float4 scene=tex2D(_MainTex,i.uv);
        float2 d=_MainTex_TexelSize.xy*2.2;
        float3 blur=tex2D(_MainTex,i.uv+d).rgb+tex2D(_MainTex,i.uv-d).rgb+
                    tex2D(_MainTex,i.uv+float2(d.x,-d.y)).rgb+tex2D(_MainTex,i.uv+float2(-d.x,d.y)).rgb;
        float3 c=scene.rgb+max(0,blur*.25-.803)*.038;
        c-=max(0,c-.822)*.2;
        return float4(lerp(scene.rgb,c,_Wet),scene.a);
    }
    ENDCG
 }
 } }
