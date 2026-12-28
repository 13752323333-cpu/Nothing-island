Shader "Kongling/DewLight" {
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float _WeatherTime;
            float4 _VistaCut;
            struct Vary {
                float4 pos:SV_POSITION;
                float4 p:TEXCOORD0;
            };
            Vary vert(appdata_full v){
                Vary o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.p=float4(v.vertex.xyz,v.texcoord.x);
                return o;
            }
            float4 spectrum(float radius,float center,float width,float reverse){
                float u=(radius-center)/width;
                float3 hue=.57+.43*cos(5.18*(.5-reverse*u)+float3(0,-2.11,2.09));
                return float4(.28+.83*hue,(1.-smoothstep(.23,.73,abs(u)))*.66);
            }
            float4 frag(Vary i):SV_Target{
                float3 p=i.p.xyz;
                float t=_WeatherTime;
                float4 result;
                if(i.p.w<2.){
                    float r=length(p.xy+float2(0,2.6));
                    float4 a=spectrum(r,7.3,1.28,1.);
                    float4 b=spectrum(r,9.75,1.14,-1.);
                    result=float4(lerp(a.rgb,b.rgb,step(8.55,r)),a.a+b.a*.71);
                    result.a*=smoothstep(-2.6,.95,p.y)*(.93+.065*sin(t*.93+r*1.82));
                }else{
                    float u=atan2(p.x,p.z);
                    float fold=sin(u*5.+t*.42)+.44*cos(u*11.-t*.73);
                    float h=p.y-(.92+fold*1.13+.57*cos(u*3.-t*.39));
                    float sweep=u+.009*h+.019*sin(t+h*.54);
                    float ray=.59+.22*sin(sweep*133.+t*.75)+.19*sin(sweep*83.-t);
                    float glow=smoothstep(-.16,.75,h)*(1.-smoothstep(.62,8.+1.4*fold,h));
                    float3 c=lerp(float3(.24,1.,.76),float3(.16,.71,1.),smoothstep(0.,3.6,h));
                    c=lerp(c,float3(.81,.44,1.),smoothstep(2.1,7.,h+fold*.78));
                    result=float4(c+float3(.26,.41,.38)*exp(-1.4*abs(h-.6)),glow*(.35+.41*ray));
                }
                #ifndef UNITY_COLORSPACE_GAMMA
                    result.rgb=GammaToLinearSpace(result.rgb);
                #endif
                result.a*=1.-_VistaCut.y;
                return result;
            }
            ENDCG
        }
    }
}
