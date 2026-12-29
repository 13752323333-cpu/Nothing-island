Shader "Kongling/SkyWeft" {
 SubShader {
    Tags {"Queue"="Transparent+10" "RenderType"="Transparent" "DisableBatching"="True"}
    Pass {
        ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #include "UnityCG.cginc"
        struct io { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 tint:COLOR; float depth:TEXCOORD1; };
        io vert(appdata_full v){
            io o;
            o.pos=UnityObjectToClipPos(v.vertex);
            o.depth=o.pos.w;
            o.uv=v.texcoord.xy;o.tint=v.color;
            return o;
        }
        float4 frag(io i):SV_Target{
            float y=abs(i.uv.y*2-1);
            float a=1.-smoothstep(.03,1.,y);
            float core=1.-smoothstep(.01,.29,y);
            float cut=smoothstep(.9,3.6,i.depth)*(1.-smoothstep(238.,322.,i.depth));
            float3 glow=lerp(i.tint.rgb,float3(1.0,.989,.815),.68*core);
            return float4(glow+.17*a,saturate((.56*a+.5*core)*i.tint.a*cut));
        }
        ENDCG
    }
 }
}
