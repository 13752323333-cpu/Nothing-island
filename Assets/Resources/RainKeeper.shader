Shader "Kongling/RainKeeper" {
 SubShader {
    Tags {"Queue"="Geometry+18" "RenderType"="Opaque"}
    Pass {
        Cull Off
        CGPROGRAM
        #pragma target 3.0
        #pragma vertex vert
        #pragma fragment frag
        #include "UnityCG.cginc"
        float _RainTime,_RainMask,_Down,_Strike,_LaneClock,_BellWave;
        float3 _Dew;
        struct io{
            float4 pos:SV_POSITION;
            float3 p:TEXCOORD0;
            float3 n:TEXCOORD1;
            float3 local:TEXCOORD2;
            float2 type:TEXCOORD3;
            float3 ink:COLOR;
        };
        io vert(appdata_full v){
            io o;
            float3 p=v.vertex.xyz;
            float k=v.texcoord.x;
            float restored=0;
            if(k>3.5 && k<10.5)
                restored=fmod(floor(_RainMask/exp2(k-4)),2);
            if(k>10.5 && k<12.5){
                float scale=k<11.5?27:7;
                float rate=(k<11.5?.26:.31)*(1-2*_Down);
                // Translate each droplet as a unit. Only its vertical lane wraps.
                float phase=frac(k<11.5?_LaneClock*.26:_RainTime*rate);
                float lane=v.texcoord1.x;
                float laneShift=(phase-step(scale,lane+(k<11.5?14:0)+phase*scale))*scale;
                p.y+=laneShift;
                p.x+=sin(_RainTime*1.5+p.y*.76+p.z)*.29;
                p.z+=.23*cos(_RainTime+lane+p.x);
            }else if(k>12.5){
                float u=_RainTime*.48;
                p.xz=mul(float2x2(cos(u),-sin(u),sin(u),cos(u)),p.xz);
                p.y+=.26*sin(_RainTime+p.z);
            }
            o.local=p;o.p=mul(unity_ObjectToWorld,float4(p,1)).xyz;
            o.n=UnityObjectToWorldNormal(v.normal);
            o.pos=mul(UNITY_MATRIX_VP,float4(o.p,1));
            o.type=float2(k,restored);o.ink=v.color.rgb;
            return o;
        }
        float4 frag(io i):SV_Target{
            float k=i.type.x;
            float3 delta=_WorldSpaceCameraPos-i.p;
            float d=length(delta);
            float3 v=delta/max(.001,d);
            float3 n=normalize(i.n+.0001);
            if(dot(n,v)<0)n=-n;
            float rim=pow(1-saturate(dot(v,n)),3);
            float3 l=normalize(float3(.56,.75,-.41));
            float lit=saturate(dot(n,l)*.63+.41);
            float patina=sin(i.local.y*7+sin(i.local.x*4.7))+sin(dot(i.local,float3(6.3,8.4,5.3)));
            float3 c=i.ink*(float3(.29,.36,.48)+float3(.99,.84,.54)*lit)*(.96+.045*patina);
            c+=float3(.91,.73,.46)*(.27*rim+.42*pow(saturate(dot(n,normalize(v+l+.001))),19));
            if(k>1.5 && k<2.5)c=i.ink*(1.22+_Strike*1.4)+rim*.42;
            if(k>2.5 && k<3.5)c+=float3(.42,.04,.018)*(.72+.24*sin(_RainTime*3));
            if(k>3.5 && k<10.5){
                float pulse=sin(_RainTime*2.3+k);
                float3 bruise=float3(.064,.053,.135)+float3(.21,.098,.24)*(rim+.13*pulse);
                float chime=1-smoothstep(.06,.54,abs(_BellWave-.29-(k-4)*.38));
                chime*=smoothstep(0,.24,_BellWave);
                c=lerp(bruise,i.ink*(.94+_Strike+.15*pulse+1.6*chime)+rim*(.46+chime),i.type.y);
            }
            if(k>10.5){
                float3 fresh=k<11.5?i.ink:_Dew;
                float3 dark=float3(.061,.042,.13)+float3(.19,.13,.28)*rim;
                c=lerp(dark,fresh*(1.34+_Strike)+rim*.2,_Down);
                if(k>12.5)clip(.48-_Down);
                clip(d-.9);
            }
            float fog=1-exp(-max(0,d-26)*.0047);
            c=lerp(c,float3(.55,.78,.89),fog);
            if(k>11.5)c=lerp(c,float3(.085,.31,.4),smoothstep(14,62,d));
            return float4(c,1);
        }
        ENDCG
    }
 }
}
