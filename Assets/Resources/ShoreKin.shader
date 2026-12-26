Shader "Kongling/ShoreKin" {
    SubShader {
        Tags { "Queue"="Geometry+10" "RenderType"="Opaque" }
        Pass {
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _WindTime,_Ease;
            float3 _Tint;
            struct v2f {
                float4 pos:SV_POSITION;
                float3 local:TEXCOORD0;
                float3 n:TEXCOORD1;
                float3 p:TEXCOORD2;
                float k:TEXCOORD3;
                float3 c:COLOR;
            };
            v2f vert(appdata_full v){
                v2f o;
                float k=v.texcoord.x;
                float3 p=v.vertex.xyz;
                float sway=sin(_WindTime*(1.1+_Ease)+p.y*2+p.z);
                if(k==2){
                    p.x+=.059*sway*p.y;
                    p.y-=.16*(1-_Ease)*saturate(p.y);
                }
                if(k==4){
                    p.xz*=1+_Ease*.45+.048*sway;
                    p.y+=_Ease*_Ease*.74;
                }
                if(k>4.5){
                    float a=_WindTime;
                    float ear=smoothstep(1.29,1.98,p.y);
                    float twitch=pow(saturate(sin(a*1.36+p.x*2.7)),15);
                    float side=p.x<0?-1:1;
                    p.x+=side*ear*(.018*sway+.111*twitch);
                    p.z+=ear*(.041*sway+.117*twitch);
                    if(k>5.5){
                        float blink=1-smoothstep(.024,.135,abs(frac(a*.248)-.47)*4.03);
                        p.y=lerp(p.y,1.066,blink*.91);
                    }
                    p.y+=.016*sin(a*3.82)*smoothstep(.11,.85,p.y);
                    p.z+=.025*sin(a*2.63)*smoothstep(.52,.97,p.y);
                }
                o.pos=UnityObjectToClipPos(p);
                o.p=mul(unity_ObjectToWorld,float4(p,1)).xyz;
                o.n=UnityObjectToWorldNormal(v.normal);
                o.local=p;o.k=k;o.c=v.color.rgb;
                return o;
            }
            float4 frag(v2f i):SV_Target{
                float3 eye=_WorldSpaceCameraPos-i.p;
                float3 n=normalize(i.n+.00001);
                float rim=pow(1-saturate(abs(dot(normalize(eye),n))),3);
                float light=saturate(dot(n,normalize(float3(.53,1,-.66)))*.49+.51);
                float3 c=i.c*lerp(float3(.42,.47,.65),float3(1.04,.93,.78),light);
                float2 p=i.local.xz;
                float wave=sin(dot(p,float2(8.2,-11.8))+i.local.y*9-_WindTime*1.8);
                float lift=smoothstep(-.12,.13,_Ease*2.9-i.local.y-.27+wave*.114);
                c=lerp(float3(.088,.068,.157)+c*float3(.31,.38,.56),c,lift);
                c+=rim*lerp(float3(.44,.31,.68),_Tint,_Ease)*.62;
                if(i.k>2.5 && i.k<3.5)c=lerp(float3(.76,.28,.42),i.c*1.43+.31*_Tint,_Ease);
                if(i.k>4.5 && i.k<5.5){
                    float tufts=.5+.5*sin(173*i.local.x+69*i.local.z+sin(i.local.y*122)*1.61);
                    c+=i.c*(.147+.12*light+.036*tufts)*(1-lift);
                    c+=float3(.23,.171,.093)*rim;
                    c*=.71+.29*smoothstep(.0,.405,i.local.y);
                }else if(i.k>6.5)c=float3(1.,.983,.886);
                else if(i.k>3.5 && i.k<4.5){
                    clip(i.local.y+wave*.086+.16-_Ease*3.7);
                    c=float3(.052,.031,.09)+float3(.24,.09,.35)*(rim+.16*wave)+_Ease*.49*_Tint;
                }
                float haze=smoothstep(17,69,length(eye));
                return float4(lerp(c,float3(.13,.24,.29),haze*.81),1);
            }
            ENDCG
        }
    }
}
