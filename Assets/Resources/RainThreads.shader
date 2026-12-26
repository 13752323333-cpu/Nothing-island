Shader "Kongling/RainThreads" {
    SubShader {
        Tags { "Queue"="Transparent+6" "RenderType"="Transparent" "DisableBatching"="True" }
        Pass {
            Cull Off ZWrite Off
            Blend SrcAlpha One
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _BellWave,_RainTime,_LaneClock,_Strike,_RainMask;
            float3 _Hammer;
            struct io{
                float4 pos:SV_POSITION;
                float4 uv:TEXCOORD0;
                float4 color:COLOR;
                float response:TEXCOORD1;
            };
            io vert(appdata_full v){
                io o;
                float index=v.texcoord1.x,scale=v.texcoord1.y;
                float3 local=v.vertex.xyz;
                float4 view;
                if(scale>0){
                    if(index>6.5)local=_Hammer;
                    view=float4(UnityObjectToViewPos(local),1);
                    view.xy+=scale*v.texcoord.xy;
                }else{
                    float u=v.texcoord.y;
                    float3 side=v.normal;
                    float wind=_RainTime*.76+index*1.11;
                    float curl=sin(u*7.4+wind)+.4*sin(u*14-wind*1.5);
                    local+=side*(curl*u*1.44+v.texcoord.x*(1.67+.66*curl)*smoothstep(0,.32,u));
                    view=float4(UnityObjectToViewPos(local),1);
                }
                o.pos=mul(UNITY_MATRIX_P,view);
                o.uv=float4(v.texcoord.xy,index,scale);
                float free=index>6.5?1:fmod(floor(_RainMask/exp2(index)),2);
                float flare=1-smoothstep(.03,.68,abs(_BellWave-.29-index*.38));
                o.response=flare*smoothstep(0,.21,_BellWave);
                float fade=smoothstep(1.7,6,-view.z)*(1-smoothstep(54,85,-view.z));
                o.color=float4(v.color.rgb,free*fade);
                return o;
            }
            float4 frag(io i):SV_Target{
                float2 uv=i.uv.xy;
                float power=0;
                if(i.uv.w>0){
                    float r=dot(uv,uv);
                    float streak=exp2(-1024*uv.y*uv.y-8*uv.x*uv.x);
                    power=(.46*exp2(-6*r)+.68*exp2(-44*r)+.36*streak)*saturate(1-r);
                    power*=.29+.31*_Strike+.81*i.response;
                    if(i.uv.z>6.5)power*=1.47;
                }else{
                    float y=uv.y+_LaneClock*.163;
                    float twist=sin(uv.y*12+i.uv.z+_RainTime*.71);
                    float f=uv.x+.23*twist;
                    float rays=.5+.21*sin(f*43)+.19*sin(f*73+y*7)+.09*sin(f*133-y*21);
                    float central=exp2(-57*f*f);
                    float mist=exp2(-4.5*f*f)*rays;
                    float drops=pow(saturate(cos(y*71+i.uv.z*5+f*16)),15);
                    float edge=1-smoothstep(.68,1,abs(uv.x));
                    power=(.31*mist+central*(.22+.37*drops))*(1-smoothstep(.07,1,uv.y))*edge;
                    power*=.69+.29*_Strike+i.response;
                }
                return float4(i.color.rgb,i.color.a*power);
            }
            ENDCG
        }
    }
}
