Shader "Kongling/MoonBell" {
    SubShader {
        Tags { "Queue"="Transparent+15" "RenderType"="Transparent" "DisableBatching"="True" }
        Pass {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "IslandAir.cginc"
            float _WindTime;
            float4 _Habit;
            struct v2f {
                float4 pos:SV_POSITION;
                float3 p:TEXCOORD0;
                float3 n:TEXCOORD1;
                float3 rest:TEXCOORD2;
                float part:TEXCOORD3;
                float3 c:COLOR;
            };
            v2f vert(appdata_full v){
                v2f o;
                float3 p=v.vertex.xyz;
                o.rest=p;
                float t=_WindTime;
                float beat=sin(2.76*t+.83*p.y);
                float curl=smoothstep(.23,.61,length(p.xz));
                p.xz*=1.+(.042+.079*curl)*beat;
                p.y+=(.016-.048*curl)*beat;
                float w=smoothstep(.022,.682,-p.y);
                p.x+=w*(.106+.076*_Habit.z)*sin(t*2.38+5.4*p.y);
                p.z+=w*.063*sin(3.1*t+6.32*p.y);
                o.p=mul(unity_ObjectToWorld,float4(p,1.)).xyz;
                o.pos=UnityObjectToClipPos(p);
                o.n=UnityObjectToWorldNormal(v.normal);
                o.part=v.texcoord.x;
                o.c=v.color.rgb;
                return o;
            }
            float4 _VistaCut;
            float4 frag(v2f i):SV_Target {
                float3 eye=_WorldSpaceCameraPos-i.p;
                float3 n=normalize(i.n);
                float3 v=normalize(eye);
                float rim=pow(1.-saturate(abs(dot(v,n))),2.4);
                float gloss=pow(saturate(abs(dot(n,normalize(v+float3(.32,.85,-.31))))),42.);
                float3 rgb=i.c;
                float opacity;
                if(i.part>-13.5){
                    float r=length(i.rest.xz);
                    float angle=atan2(i.rest.z,i.rest.x+.00001);
                    float forks=abs(sin(angle*8.))-.71*smoothstep(.26,.61,r);
                    float veinDistance=abs(forks);
                    float aa=max(.019,.69*fwidth(veinDistance));
                    float canal=(1.-smoothstep(.0,aa+.053,veinDistance))*smoothstep(.15,.4,r);
                    float lip=1.-smoothstep(.003,.026,abs(i.rest.y));
                    rgb+=float3(.16,.234,.217)*(rim+lip+.59*canal)+.39*gloss;
                    opacity=.104+.37*rim+.278*lip+.133*canal+.28*gloss;
                }else{
                    float organ=step(-15.5,i.part);
                    rgb+=.146*rim+.123*gloss;
                    opacity=.227+.37*organ+.26*rim;
                }
                rgb*=.954+.058*sin(2.76*_WindTime+i.rest.y*7.);
                rgb=IslandAir(rgb,i.p,length(eye));
                return float4(rgb,saturate(opacity)*(1.-_VistaCut.y));
            }
            ENDCG
        }
    }
}
