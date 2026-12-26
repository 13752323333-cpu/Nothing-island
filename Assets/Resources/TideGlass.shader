Shader "Kongling/TideGlass" {
    // The page, cage and ferrule have already written their depth. Only
    // the blown shell blends, so ink and silk remain legible behind it.
    SubShader {
        Tags { "Queue"="Transparent-14" "RenderType"="Transparent" }
        Pass {
            ZWrite Off
            Cull Back
            Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _T,_Bubble;
            float3 _Mist;
            struct data {
                float4 clip:SV_POSITION;float3 n:TEXCOORD0;
                float3 p:TEXCOORD1;float3 local:TEXCOORD2;
            };
            data vert(appdata_full v){
                data o;
                o.clip=UnityObjectToClipPos(v.vertex);o.n=UnityObjectToWorldNormal(v.normal);
                o.p=mul(unity_ObjectToWorld,v.vertex).xyz;o.local=v.vertex.xyz;
                return o;
            }
            float4 frag(data i):SV_Target {
                float3 v=_WorldSpaceCameraPos-i.p;
                float d=max(.001,length(v));v/=d;
                float seam=sin(dot(i.local,float3(43,19.13,31.7))+1.6*sin(i.local.y*7.8));
                float3 n=normalize(i.n+float3(.009,.007,-.013)*seam);
                float3 ray=reflect(-v,n);
                float cosine=saturate(dot(n,v));
                float fresnel=pow(1.-cosine,3.27);
                float3 ice=lerp(float3(.22,.715,.668),float3(.49,.787,.98),.31+.29*n.y);
                float3 milk=.5+.5*sin(float3(.91,2.78,5.1)+cosine*9.48+n.y*4.+.41*_T);
                float top=saturate(ray.y*.5+.5);
                float3 film=lerp(ice,lerp(milk,ice,.26),_Bubble*.84+fresnel*.16);
                float strip=pow(saturate(1.-abs(ray.x+.514+.18*ray.y)),37.)*smoothstep(-.55,.41,ray.z);
                float window=pow(saturate(dot(ray,normalize(float3(-.47,.62,-.64)))),62.);
                float sparkle=pow(saturate(dot(ray,normalize(float3(.51,.4,-.62)))),159.);
                float hot=strip*.41+window*.67+sparkle*.83;
                float lip=pow(saturate(1.-abs(ray.y+.05)),11.)*.08;
                float a=saturate(.119-.08*_Bubble+.72*fresnel+.61*hot+lip);
                float visibility=exp(-.042*d);
                float3 env=lerp(_Mist,film*(.86+.26*top)+.19*top+.13*fresnel,visibility);
                return float4(env*a+(float3(.83,.97,1.)*hot+.081*fresnel)*visibility,a);
            }
            ENDCG
        }
    }
}
