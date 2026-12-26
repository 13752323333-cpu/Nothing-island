Shader "Kongling/VeiledShore" {
 SubShader {
    Tags {"Queue"="Geometry" "RenderType"="Opaque"}
    CGINCLUDE
    #include "UnityCG.cginc"
    #include "BranchWake.cginc"
    float _T;
    // The cove has its original light and ship-free lagoon. Other materials
    // carry a fixed island identity even when viewed from a different shore.
    float4 _ShoreOrigin;
    float3 _ShoreSun,_ShoreLamp,_ShoreHue,_ShoreMist;
    float3 drift(float3 p,float kind){
        float a=p.x*.37+p.z*.243+_T*1.13;
        if(abs(kind-3)<.15)p.xz+=float2(.092,.038)*(sin(a)+.44*sin(p.y*.81+a*1.79));
        if(abs(kind-8)<.2)p.z+=.063*sin(a+p.y*1.6);
        if(kind>8.5)p.y+=.027*sin(a+p.z);
        if(abs(kind-10)<.25)p+=float3(.42*cos(a),.38*sin(a+p.z),.25*sin(a*1.03));
        if(abs(kind-3)<.15){
            float3 world=mul(unity_ObjectToWorld,float4(p,1)).xyz;
            p+=mul((float3x3)unity_WorldToObject,PartLeaves(world)-world);
        }
        return p;
    }
    ENDCG
    Pass {
        Tags {"LightMode"="ForwardBase"} Cull Off
        CGPROGRAM
        #pragma target 3.0
        #pragma vertex vert
        #pragma fragment frag
        #pragma multi_compile_fwdbase
        #include "AutoLight.cginc"
        #include "WindTrack.cginc"
        struct io {
            float4 pos:SV_POSITION;
            float3 p:TEXCOORD0;
            float3 n:TEXCOORD1;
            float kind:TEXCOORD2;
            float4 c:COLOR;
            SHADOW_COORDS(3)
        };
        io vert(appdata_full v){
            io o;
            o.kind=v.texcoord.x;
            v.vertex.xyz=drift(v.vertex.xyz,o.kind);
            o.p=mul(unity_ObjectToWorld,v.vertex).xyz;
            o.pos=mul(UNITY_MATRIX_VP,float4(o.p,1));
            o.c=v.color;o.n=UnityObjectToWorldNormal(v.normal);
            TRANSFER_SHADOW(o);
            return o;
        }
        float dust(float2 p){
            float3 b=frac(p.xyx*.1031);
            b+=dot(b,b.yzx+33.33);
            return frac((b.x+b.y)*b.z);
        }
        float brush(float2 p){
            float2 q=floor(p),v=frac(p);v=v*v*(3-2*v);
            return lerp(lerp(dust(q),dust(q+float2(1,0)),v.x),
                        lerp(dust(q+float2(0,1)),dust(q+1),v.x),v.y);
        }
        float4 frag(io i):SV_Target{
            bool garden=_ShoreOrigin.w>.5;
            float3 p=i.p-(garden?_ShoreOrigin.xyz:float3(-207,5,-31));
            float3 v=_WorldSpaceCameraPos-i.p;
            float d=length(v);
            v/=max(.01,d);
            float3 n=normalize(i.n+.0001);
            if(dot(v,n)<0)n=-n;
            float k=i.kind;
            if(abs(k-3)<.15)ClearCanopy(i.p,i.pos.xy);
            float3 sun=garden?_ShoreSun:normalize(float3(.61,1,-.44));
            float2 q=p.xz+float2(.43,.82)*p.y;
            float broad=brush(q*.41),fleck=brush(q*2.73),grain=brush(q*11);
            float mottled=broad*.5+fleck*.32+grain*.18;
            float3 c=i.c.rgb;
            if(k<1.5){
                float stratum=brush(float2(p.x*.26+p.z*.36,p.y*2.31+mottled*.87));
                float moss=smoothstep(.25,.77,n.y*.52+mottled*.78-.23);
                float3 rock=lerp(float3(.118,.19,.225),float3(.48,.52,.49),stratum);
                float grass=k<.5?smoothstep(.52,.91,n.y+fleck*.16):moss*.72;
                rock*=.74+.38*grain+.23*stratum;
                c=lerp(rock,k<.5?c:float3(.27,.44,.23),grass);
                c*=.62+.81*mottled;
                if(k<.5)c=lerp(c,float3(.19,.34,.32),.63*(1-smoothstep(-.04,.85,p.y)));
            }
            if(abs(k-2)<.2||abs(k-5)<.2){
                float split=brush(float2((p.x+p.z)*8.4,p.y*.39)+broad*2);
                c*=.51+.42*mottled+.51*split;
            }
            if(abs(k-3)<.2)c*=.71+.6*mottled;
            float2 s=p.xz-p.y*sun.xz/sun.y;
            float canopy=brush(s*.138+float2(.034*_T,0))*.72+brush(s*.56)*.28;
            float shaft=smoothstep(.34,.73,canopy);
            float light=saturate(.31+.71*dot(n,sun));
            float shadow=SHADOW_ATTENUATION(i);
            float rim=pow(1-saturate(dot(v,n)),4);
            float glow=exp(-length(garden?i.p-_ShoreLamp:p-float3(0,12.85,25))*.38);
            float3 fill=garden?lerp(float3(.36,.48,.6),_ShoreMist,.27):float3(.33,.48,.60);
            float3 key=garden?lerp(float3(.99,1,.78),_ShoreHue,.48):float3(1.04,1,.67);
            c*=fill+key*light*(.36+.64*shaft)*(.24+.76*shadow);
            c+=float3(.079,.18,.164)*rim+(garden?_ShoreHue*.69:float3(.91,.62,.24))*glow;
            if(abs(k-8)<.2)c+=_ShoreHue*(.11+.24*rim+.084*grain);
            if(garden && abs(k-3)<.2)c+=i.c.rgb*(.12+.24*saturate(dot(-v,sun)))*shadow;
            if(abs(k-3)<.2)c+=i.c.rgb*.27*shaft;
            if(abs(k-4)<.2){
                c=i.c.rgb*(1.28+.16*sin(_T*2+p.y))+.049;
                if(garden)c=i.c.rgb*(.89+.19*grain+.18*rim+.07*sin(_T*2+p.y));
            }
            if(abs(k-10)<.2)c=i.c.rgb*(1.38+.68*sin(_T*1.81+p.x));
            if(abs(k-6)<.2)c+=float3(.27,.135,.036)*(.71+rim);
            if(abs(k-7)<.2){
                float f=brush(float2(p.z*5+p.x*(garden?4.2:.42),p.y*.31+_T*3));
                c=lerp(float3(.11,.55,.63),float3(.82,1,.95),smoothstep(.27,.86,f));
                if(garden){
                    float f2=brush(float2(p.x*1.21,p.y*.65+_T*2.37));
                    c=lerp(float3(.062,.35,.41),c,.35+.42*f2);
                    c+=float3(.28,.52,.57)*(1-smoothstep(0,.65,p.y));
                }
                clip(p.y+34+5*fleck);
            }
            if(!garden && k<.5 && n.y>.52)c=WindTrackLight(c,i.p,mottled);
            float mist=1-exp(-max(0,d-12)*.0064);
            float3 air=lerp(float3(.055,.29,.31),float3(.38,.63,.68),smoothstep(55,235,d));
            if(garden)air=lerp(_ShoreMist,float3(.38,.63,.68),smoothstep(43,200,d));
            c=lerp(c,air,mist);
            c+=float3(.17,.22,.105)*shaft*smoothstep(5,48,d)*(1-mist);
            return float4(c,1);
        }
        ENDCG
    }
    Pass {
        Tags {"LightMode"="ShadowCaster"} Cull Off
        CGPROGRAM
        #pragma target 3.0
        #pragma multi_compile_shadowcaster
        #pragma vertex vert
        #pragma fragment frag
        struct io{V2F_SHADOW_CASTER;};
        io vert(appdata_full v){
            io o;
            v.vertex.xyz=drift(v.vertex.xyz,v.texcoord.x);
            TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
            return o;
        }
        float4 frag(io i):SV_Target{SHADOW_CASTER_FRAGMENT(i)}
        ENDCG
    }
 }
}
