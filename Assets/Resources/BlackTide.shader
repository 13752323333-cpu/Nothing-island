Shader "Kongling/Black Tide" {
 Properties {
    [HideInInspector] _Resin("Core",Color) = (1,.37,.09,1)
    [HideInInspector] _Charge("Windup",Float) = 0
    [HideInInspector] _Heat("Rage",Float) = 0
    [HideInInspector] _Bruise("Hit",Float) = 0
    [HideInInspector] _Broken("Broken",Float) = 0
    [HideInInspector] _Flow("Age",Float) = 0
 }
 SubShader {
    Tags { "Queue"="Geometry" "RenderType"="Opaque" "DisableBatching"="True" }
    Cull Off
    Pass {
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #pragma target 3.5
        #include "UnityCG.cginc"
        #include "LumenAtmosphere.hlsl"
        float4 _Resin;
        float _Charge,_Heat,_Bruise,_Broken,_Flow;
        struct shape {
            float4 pos:SV_POSITION;
            float3 dye:COLOR;
            float3 world:TEXCOORD0;
            float3 normal:TEXCOORD1;
            float4 local:TEXCOORD2;
            float2 grain:TEXCOORD3;
        };
        shape vert(appdata_full v){
            shape o;
            o.pos=UnityObjectToClipPos(v.vertex);
            o.normal=UnityObjectToWorldNormal(v.normal);
            o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
            o.local=float4(v.vertex.xyz,v.texcoord.x);
            o.grain=v.texcoord1.xy;
            o.dye=v.color.rgb;
            return o;
        }
        float stoneHash(float2 p){
            float3 v=frac(float3(p.xyx)*float3(.1091,.1129,.13787));
            v+=dot(v,v.yzx+18.35);
            return frac((v.x+v.y)*v.z);
        }
        float ridges(float2 p){
            float2 i=floor(p),f=frac(p); f=f*f*(3.-2.*f);
            return lerp(lerp(stoneHash(i),stoneHash(i+float2(1,0)),f.x),
                lerp(stoneHash(i+float2(0,1)),stoneHash(i+1.),f.x),f.y);
        }
        float4 frag(shape i):SV_Target{
            float kind=i.local.w;
            float3 q=i.local.xyz;
            float3 n=normalize(i.normal);
            float3 eye=normalize(_WorldSpaceCameraPos-i.world);
            if(dot(n,eye)<0.)n=-n;
            float3 sun=dot(_IslandSun,_IslandSun)>.1?normalize(_IslandSun):normalize(float3(-.52,.83,.38));
            float3 base=i.dye;
            float2 p=q.xy+q.z*float2(.68,-.57);
            float wide=ridges(p*5.35);
            float fine=ridges(p*47.+wide*2.1);
            float grain=ridges(p*17.+float2(-1,1)*wide);
            float veins=abs(grain+.17*wide+.082*fine-.68);
            float split=1.-smoothstep(.012,.027,veins);
            float stroke=saturate(.5+.5*sin(q.y*50.+q.x*17.+wide*11.+grain*5.));
            float3 hot=lerp(_Resin.rgb,float3(1.,.224,.042),.5*_Heat+.47*_Charge);
            float facing=saturate(dot(eye,n));
            float edge=pow(1.-facing,2.5);
            float light=saturate(dot(sun,n)*.48+.52);
            float gloss=saturate(dot(n,normalize(eye+sun+.00001)));
            float3 r=reflect(-eye,n);
            float3 c=base*(.69+.44*light);
            float3 emission=0.;
            if(kind<.5){
                // Wet lacquer over a moving ink current.
                float wave=.5+.5*sin(19.*p.y-4.3*_Flow+10.*wide+sin(q.z*5.+_Flow));
                c*=.74+.38*wave+.19*grain;
                c+=float3(.4,.54,.75)*(.41*pow(gloss,27.)+.36*edge);
                emission=hot*(.17*edge+.067*wave*wave);
            }else if(kind<1.5){
                // Cold shale. Hairline fractures open as the shell gives way.
                float seam=smoothstep(.86,.996,i.grain.y);
                c*=.65+.32*wide+.19*fine+.22*stroke+.13*grain;
                c+=float3(.46,.52,.7)*(.32*pow(gloss,16.)+.18*edge);
                emission=hot*(.065+.31*_Heat+.8*_Broken+.3*_Charge)*split;
                emission+=hot*(.11*seam+.17*edge);
            }else if(kind<2.5){
                float keratin=.72+.14*stroke+.13*wide;
                c*=keratin;
                c+=.28*pow(gloss,23.)+.08*edge;
            }else if(kind<3.5){
                float pulse=.86+.12*sin(5.*_Flow+q.y*6.);
                c*=.62;
                emission=hot*(.93+.91*_Charge+_Broken)*pulse+base*base*.29;
            }else if(kind<4.5){
                float band=1.-smoothstep(.04,.26,abs(r.y+.13*r.x-.48));
                c*=.8+.35*grain+.3*saturate(r.y)+.23*band;
                c+=float3(1.,.77,.47)*(.3*edge+.58*pow(gloss,43.)+.16*band);
            }else if(kind<5.5){
                // Overlapping vanes. Barbules run obliquely away from the shaft.
                float v=i.grain.y;
                float x=cos(i.grain.x*6.283185);
                float flute=sin(175.*v-14.*abs(x)+wide*1.1);
                c*=.72+.35*v+.088*flute+.17*edge;
                c+=.09*(1.-smoothstep(.01,.18,abs(x)))+.17*pow(gloss,7.);
                emission=hot*pow(v,8.)*(.22+.74*_Charge);
            }else{
                if(kind>6.5){
                    float fire=.13+.12*grain+.75*facing;
                    c=float3(.46,.13,.036)*(.39+facing);
                    emission=lerp(float3(1.,.52,.08),hot,.23)*fire*(.72+.51*_Charge+.4*_Heat);
                    c+=.31*pow(gloss,33.);
                }else c=base*(.63+.49*light)+.04*edge;
                c+=pow(gloss,55.)*.88;
            }
            c=LumenLight(c,base,n,eye,i.world,.51);
            c+=emission+hot*(.23*edge*_Charge+.035*_Heat);
            float hit=saturate(_Bruise*_Bruise);
            c+=hit*float3(1.,.84,.51)*(.21+edge+.13*fine);
            #ifndef UNITY_COLORSPACE_GAMMA
                c=GammaToLinearSpace(max(0.,c));
            #endif
            return float4(c,1.);
        }
        ENDCG
    }
    Pass {
        Name "INK_BODY_DEPTH"
        Tags { "LightMode"="ShadowCaster" }
        ZWrite On
        CGPROGRAM
        #pragma target 3.0
        #pragma vertex cast
        #pragma fragment depth
        #pragma multi_compile_shadowcaster
        #include "UnityCG.cginc"
        struct shade { V2F_SHADOW_CASTER; };
        shade cast(appdata_full v){
            shade o;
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
