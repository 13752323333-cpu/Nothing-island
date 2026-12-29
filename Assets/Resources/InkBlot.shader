Shader "Kongling/Drifting Ink" {
 Properties {
    [HideInInspector] _Hue("Reflection",Color) = (.7,.61,1,1)
    [HideInInspector] _Stroke("Fold",Vector) = (1,0,1,1)
    [HideInInspector] _Flow("Flow",Float) = 0
    [HideInInspector] _Warning("Cast",Float) = 0
    [HideInInspector] _Flash("Light",Float) = 0
 }
 SubShader {
    Tags { "Queue"="Geometry" "RenderType"="Opaque" }
    Cull Off
    CGINCLUDE
        #include "UnityCG.cginc"
        float4 _Hue,_Stroke;
        float _Flow,_Warning,_Flash;
        // The cloud compositor needs the same moving silhouette in camera
        // depth as in colour. Otherwise it replaces the ink with distant sky.
        float3 drift(float3 q,float2 uv,inout float3 n){
            float kind=uv.x;
            float wave=_Flow*2.6+q.y*4+q.x;
            float loose=smoothstep(.14,1.34,q.y);
            if(kind<1.5){
                q.xz+=float2(sin(wave),cos(wave*.81))*(.018+.17*loose);
            }else if(kind>3.5){
                float u=uv.y;
                float s,c;
                float a=_Flow*_Stroke.w+q.y*.67;
                float draw=smoothstep(.05,.89,_Warning);
                float pressure=sin(a*2.+5.*u)*.09+draw*.13;
                float arc=u*(_Stroke.y+pressure-.42*draw);
                sincos(a*.73+arc,s,c);
                float2x2 turn=float2x2(c,-s,s,c);
                q.xz=mul(turn,q.xz)*lerp(1.,_Stroke.x+pressure-.34*draw,u);
                n.xz=mul(turn,n.xz);
                q.y+=u*(_Stroke.z-.22+pressure+.36*draw);
                // An uncoiling flare when the knot takes a cleansing hit.
                q+=n*(.23*u*_Flash);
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
            float3 q=drift(v.vertex.xyz,v.texcoord.xy,v.normal);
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
            if(i.local.w>3.5){
                float tip=smoothstep(.11,.79,i.tint.r);
                float pulse=pow(saturate(.5+.5*cos(q.y*6.2-_Flow*5.6)),5.);
                c+=glow*(tip*.38+(.11+.36*tip)*pulse+.18*_Warning);
            }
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
            v.vertex.xyz=drift(v.vertex.xyz,v.texcoord.xy,v.normal);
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
