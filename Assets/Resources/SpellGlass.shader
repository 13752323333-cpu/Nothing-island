Shader "Kongling/SpellGlass" {
 SubShader {
    Tags { "Queue"="AlphaTest+28" "RenderType"="Opaque" "DisableBatching"="True" }
    Pass {
        Name "INLAY"
        Cull Off ZWrite On
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #pragma target 3.5
        #include "UnityCG.cginc"
        float _SpellTime;
        float4 _SpellFace;
        struct v2f { float4 pos:SV_POSITION; float3 p:TEXCOORD0; float2 silk:TEXCOORD1; float4 pigment:COLOR; };
        v2f vert(appdata_full v){
            v2f o;
            o.pos=UnityObjectToClipPos(v.vertex);
            o.p=mul(unity_ObjectToWorld,v.vertex).xyz;
            o.silk=v.texcoord.xy;
            o.pigment=v.color;
            return o;
        }
        float4 frag(v2f i):SV_Target{
            // Folded surfaces catch a thin white-gold glint. Keep two
            // broad tones even in a cave, away from the outdoor sun.
            float3 v=normalize(_WorldSpaceCameraPos-i.p);
            float3 face=cross(ddy(i.p),ddx(i.p));
            float3 n=face*rsqrt(max(dot(face,face),1e-19));
            n*=dot(n,v)<0?-1:1;
            float light=dot(n,float3(.39,.82,.416));
            float rim=1.-saturate(dot(n,v));
            float3 tint=i.pigment.rgb;
            float3 base=tint*lerp(float3(.52,.59,.75),float3(.99,.956,.94),smoothstep(.01,.14,light));
            float along=i.silk.y;
            float leaf=step(1.5,i.silk.x);
            float vein=abs(i.silk.x-3*leaf);
            float edge=smoothstep(.87,.993,vein);
            float thread=(1.-smoothstep(.006,.048,vein))*leaf;
            float rib=.5+.5*cos(along*37.-vein*6.);
            float stripes=leaf*pow(rib,9.)*smoothstep(.05,.35,along)*saturate(1.-fwidth(along)*22.);
            float3 inlay=lerp(tint,float3(1,.966,.748),.7);
            float dew=saturate(.5+.5*cos(12.*along-_SpellTime*6.+dot(i.p,float3(2,0,1))));
            float3 paint=lerp(base,inlay,.74*edge+.57*thread+.21*stripes);
            float flare=pow(saturate(dot(n,normalize(v+float3(.35,.89,.48)))),21);
            float gleam=.24*rim*rim*rim+.10*pow(dew,4.)+.38*flare;
            paint=lerp(paint,float3(1,.974,.87),gleam)+.051*tint;
            // Let the expression show through the nearest feathers when
            // orbiting the player. Never dim a spell viewed from behind.
            float3 delta=_SpellFace.xyz-i.p;
            float3 ray=lerp(-v,-UNITY_MATRIX_V[2].xyz,unity_OrthoParams.w);
            float d=dot(delta,ray);
            float gap=length(delta-ray*d);
            float front=smoothstep(.04,.22,d)*(1.-smoothstep(1.7,2.3,d));
            float alpha=1.-.938*_SpellFace.w*front*(1.-smoothstep(.161,.313,gap));
            return float4(paint,alpha);
        }
        ENDCG
    }
    // The high-altitude cloud pass reads camera depth after opaques.
    // Use the same double-sided silhouette as INLAY across cloud banks.
    Pass {
        Name "SPELL_DEPTH"
        Tags { "LightMode"="ShadowCaster" }
        Cull Off ZWrite On
        CGPROGRAM
        #pragma target 3.5
        #pragma vertex cast
        #pragma fragment depth
        #pragma multi_compile_shadowcaster
        #include "UnityCG.cginc"
        struct shade { V2F_SHADOW_CASTER; };
        shade cast(appdata_base v){
            shade o;
            TRANSFER_SHADOW_CASTER(o)
            return o;
        }
        float4 depth(shade i):SV_Target{
            SHADOW_CASTER_FRAGMENT(i)
        }
        ENDCG
    }
 }
}
