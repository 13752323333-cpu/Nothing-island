Shader "Kongling/Drifting Ink" {
 Properties {
    [HideInInspector] _Hue("Reflection",Color) = (.7,.61,1,1)
    [HideInInspector] _Flow("Flow",Float) = 0
    [HideInInspector] _Warning("Cast",Float) = 0
    [HideInInspector] _Flash("Light",Float) = 0
 }
 SubShader {
    Tags { "Queue"="Geometry" "RenderType"="Opaque" }
    Cull Off
    CGINCLUDE
        #include "UnityCG.cginc"
        float4 _Hue;
        float _Flow,_Warning,_Flash;
        // The cloud compositor needs the same moving silhouette in camera
        // depth as in colour. Otherwise it replaces the ink with distant sky.
        float3 drift(float3 q,float kind){
            float wave=_Flow*2.6+q.y*4+q.x;
            float loose=smoothstep(.14,1.34,q.y);
            if(kind<1.5){
                q.xz+=float2(sin(wave),cos(wave*.81))*(.018+.17*loose);
            }else if(kind>2.5){
                q.y+=.17*sin(wave+q.z*4.6);
                q.xz*=.97+.123*cos(_Flow*1.8+q.y);
            }
            return q;
        }
    ENDCG
    Pass {
        CGPROGRAM
        #pragma target 3.0
        #pragma vertex vert
        #pragma fragment frag
        struct io {
            float4 pos:SV_POSITION;
            float3 tint:COLOR;
            float3 normal:TEXCOORD0;
            float3 world:TEXCOORD1;
            float4 local:TEXCOORD2;
        };
        io vert(appdata_full v){
            io o;
            float kind=v.texcoord.x;
            float3 q=drift(v.vertex.xyz,kind);
            o.local=float4(q,kind);
            o.pos=UnityObjectToClipPos(float4(q,1));
            o.normal=UnityObjectToWorldNormal(v.normal);
            o.world=mul(unity_ObjectToWorld,float4(q,1)).xyz;
            o.tint=v.color.rgb;
            return o;
        }
        half4 frag(io i):SV_Target{
            float3 n=normalize(i.normal);
            float3 eye=normalize(_WorldSpaceCameraPos-i.world);
            float edge=1-abs(dot(n,eye));
            float3 q=i.local.xyz;
            float3 glow=lerp(_Hue.rgb,float3(1,.19,.085),_Warning);
            float tide=q.y*12-_Flow*2.2+q.z*3+2.4*sin(q.x*3+q.z*1.5+_Flow*1.8);
            float streak=saturate(.5+.5*sin(tide+1.16*sin(tide*.48+q.z*6)));
            float shine=pow(saturate(dot(n,normalize(eye+float3(-.65,1.08,.1)))),34);
            float3 c=i.tint*(.47+.32*streak)+float3(.008,.004,.026);
            c+=glow*(edge*edge*.72+.082*pow(streak,6)+.41*shine);
            c+=float3(.34,.29,.55)*shine;
            // The centre of the seed stays gold even as the rim warms to red.
            if(abs(i.local.w-2)<.1)c=i.tint*(1.12+.11*sin(_Flow*4));
            c=lerp(c,float3(1,.93,.73),saturate(_Flash)*.82);
            return half4(c,1);
        }
        ENDCG
    }
    Pass {
        Name "INK_DEPTH"
        Tags { "LightMode"="ShadowCaster" }
        ZWrite On
        CGPROGRAM
        #pragma target 3.0
        #pragma vertex cast
        #pragma fragment depth
        #pragma multi_compile_shadowcaster
        struct shade { V2F_SHADOW_CASTER; };
        shade cast(appdata_full v){
            shade o;
            v.vertex.xyz=drift(v.vertex.xyz,v.texcoord.x);
            TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
            return o;
        }
        float4 depth(shade i):SV_Target{
            SHADOW_CASTER_FRAGMENT(i)
        }
        ENDCG
    }
 }
}
