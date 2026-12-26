Shader "Kongling/BreezeGlow" {
 SubShader {
    Tags {"Queue"="Transparent+46" "RenderType"="Transparent" "DisableBatching"="True"}
    Pass {
        Cull Off ZWrite Off
        Blend One OneMinusSrcAlpha
        CGPROGRAM
        #pragma target 3.0
        #pragma vertex vert
        #pragma fragment frag
        #include "UnityCG.cginc"
        float _Hour;
        struct V {
            float4 pos:SV_POSITION;
            float3 uv:TEXCOORD0;
            float4 tint:COLOR;
        };
        V vert(appdata_full a){
            V o;
            float k=a.texcoord1.y;
            float r=a.texcoord1.x;
            float2 corner=a.texcoord.xy;
            float3 p=a.vertex.xyz;
            if(k>1.5)p.xz+=corner*(k>2.5?float2(.32,1.41):float2(1,.48))*r;
            float3 q=UnityObjectToViewPos(p);
            if(k<1.5)q.xy+=corner*r*length(unity_ObjectToWorld._m00_m10_m20);
            o.pos=mul(UNITY_MATRIX_P,float4(q,1));
            o.tint=a.color;
            o.uv=float3(corner,k);
            return o;
        }
        float4 frag(V i):SV_Target{
            float2 uv=i.uv.xy;
            float d=dot(uv,uv);
            clip(1-d);
            float k=i.uv.z;
            float fade=1-d;
            if(k>2.5){
                float u=uv.x+.23*sin(27*uv.y+_Hour*3.4)+.18*cos(61*uv.y-_Hour*2);
                float ripple=.5+.5*sin(37*uv.y+cos(85*uv.y)+4*_Hour+2*uv.x);
                float v=fade*fade*exp2(-5.1*u*u)*smoothstep(.14,.88,ripple);
                return float4(i.tint.rgb*(v*i.tint.a),0);
            }
            if(k>1.5){
                float a=fade*fade*i.tint.a;
                return float4(i.tint.rgb*a,a);
            }
            float glow=exp2(-6.37*d)*fade;
            if(k>.5){
                float2 spikes=exp2(-abs(uv)*41);
                glow=.39*glow+.85*exp2(-127*d)+.71*fade*fade*(spikes.x+spikes.y);
            }
            return float4(i.tint.rgb*(glow*i.tint.a),0);
        }
        ENDCG
    }
 }
}
