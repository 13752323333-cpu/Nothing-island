Shader "Kongling/WindTrail" {
 SubShader { Tags {"Queue"="Transparent+9" "RenderType"="Transparent"}
 Pass { Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
    CGPROGRAM
    #pragma vertex vert
    #pragma fragment frag
    #include "UnityCG.cginc"
    struct io {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 tint:COLOR;};
    io vert(appdata_full v){
        io o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;o.tint=v.color;return o;
    }
    float4 frag(io i):SV_Target{
        float a=1-abs(2*i.uv.y-1);
        float z=rcp(max(.00001,i.pos.w));
        float fade=smoothstep(1.5,6.3,z)*(1-smoothstep(75,196,z));
        return float4(i.tint.rgb+.12*a,i.tint.a*saturate(a*1.62)*fade);
    }
    ENDCG
 }
 } }
