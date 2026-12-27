Shader "Kongling/MoonVeil" {
SubShader {
    Tags {"Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True"}
    Pass {
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off Cull Off
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #pragma target 3.5
        #include "UnityCG.cginc"
        #include "ReefStroke.cginc"
        #include "HarborStroke.cginc"
        #include "SilkPaint.cginc"
        struct v2f { float4 pos:SV_POSITION; float3 n:TEXCOORD0; float3 world:TEXCOORD1; float3 local:TEXCOORD2; float4 c:COLOR; float3 surface:TEXCOORD3; };
        v2f vert(appdata_full v){
            v2f o;
            float3 p=v.vertex.xyz,n=v.normal;
            o.local=p;
            o.surface=float3(v.texcoord.y< -90.?1.:0.,v.texcoord1.xy);
            if(o.surface.x>.5)QuayStroke(p,n,9.,v.texcoord.x);
            else MoonStroke(p,n,_FinBeat.x);
            o.pos=UnityObjectToClipPos(p);
            o.world=mul(unity_ObjectToWorld,float4(p,1)).xyz;
            o.n=UnityObjectToWorldNormal(n);o.c=v.color;
            return o;
        }
        float4 frag(v2f i):SV_Target{
            float3 ray=_WorldSpaceCameraPos-i.world;
            float dist=max(.001,length(ray));
            float3 v=ray/dist,n=normalize(i.n);
            float rim=pow(1-saturate(abs(dot(n,v))),2);
            if(i.surface.x>.5){
                float threads=.5+.5*cos(81.68*i.surface.z+1.26*sin(9.*i.surface.y));
                float reflected=pow(saturate(dot(reflect(-v,n),float3(.43,.87,.24))),42.);
                float3 light=SilkCoat(i.c.rgb)+rim*.27+reflected*.31;
                float alpha=.179+.38*rim+.16*reflected+.109*pow(threads,8.);
                return float4(light,alpha*exp(-max(0.,dist-2.)*.071));
            }
            float angle=atan2(i.local.z,i.local.x+.00001);
            float fine=pow(abs(cos(8*angle+.12*sin(i.local.y*7))),36)*smoothstep(.28,.71,length(i.local.xz));
            float skirt=1-smoothstep(.03,.21,i.local.y-.067*cos(16*angle));
            float flash=pow(saturate(dot(reflect(-v,n),float3(.43,.87,.24))),34);
            float hue=.5+.5*sin(14*i.local.y-2*_FinBeat.x+.4*cos(angle*8));
            float3 cool=lerp(i.c.rgb,float3(.35,.59,.94),hue*.43);
            float3 tint=SilkCoat(cool)+rim*.269+flash*.292+float3(.36,.24,.21)*(fine*.46+skirt);
            float alpha=saturate(.175+.54*rim+.21*fine+.32*skirt+.32*flash);
            alpha*=smoothstep(.43,.99,dist)*exp(-max(0,dist-3)*.079);
            return float4(tint,alpha);
        }
        ENDCG
    }
} }
