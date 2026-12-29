Shader "Kongling/Briar" {
    Properties {
        _Sprigs("Sprigs",2D)="white"{}
        _Bark("Bark",2D)="white"{}
    }
    SubShader {
        Tags {"RenderType"="TransparentCutout" "Queue"="AlphaTest"}
        CGINCLUDE
        #include "UnityCG.cginc"
        #include "BranchWake.cginc"
        sampler2D _Sprigs,_Bark;
        #include "VistaFade.cginc"
 #include "ImpactRadiance.cginc"
        float4 _StandRange;
        float _Breeze;
        float3 PlantVertex(appdata_full v){
            float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
            float k=v.texcoord.x;
            float height=max(0.,v.vertex.y);
            float amount=smoothstep(.01,.92,height);
            float stiff=abs(k-7.)<.3 || abs(k-4.)<.3?0.:k>=8.5 && k<=10.5?.24:1.;
            float2 root=float2(unity_ObjectToWorld._m03,unity_ObjectToWorld._m23);
            float phase=dot(root,float2(.54,.26))+_Breeze*1.693;
            float2 wind=float2(sin(phase),.53*cos(1.51*phase+.26*p.y));
            p.xz+=wind*stiff*(.066*amount+.019*height);
            float3 gap=p-_WorldSpaceCameraPos;
            UNITY_BRANCH if(dot(gap,gap)<1600.){
                float3 push=PlantContact(p)*amount*stiff;
                p.xz+=.67*push.xy;
                p.y-=.301*push.z;
                p=OpenLeaves(p,root,stiff*amount,height);
            }
            return p;
        }
        ENDCG
        Pass {
            Tags {"LightMode"="ForwardBase"}
            Cull Off
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "AutoLight.cginc"
            #include "IslandAir.cginc"
            float3 _LowLeaf,_SunLeaf,_Flower,_Reed,_Slate,_Fruit;
            struct io {
                float4 pos:SV_POSITION;
                float3 p:TEXCOORD0;
                float3 n:TEXCOORD1;
                float4 uv:TEXCOORD2;
                float3 tint:COLOR;
                float3 local:TEXCOORD3;
                float2 band:TEXCOORD5;
                SHADOW_COORDS(4)
            };
            io vert(appdata_full v){
                UNITY_SETUP_INSTANCE_ID(v);
                io o;
                o.local=v.vertex.xyz;
                o.p=PlantVertex(v);
                float3 anchor=float3(unity_ObjectToWorld._m03,unity_ObjectToWorld._m13,unity_ObjectToWorld._m23);
                float radius=distance(anchor,_WorldSpaceCameraPos);
                o.band=float2(1.-smoothstep(_StandRange.x,_StandRange.y,radius),
                              1.-smoothstep(_StandRange.z,_StandRange.w,radius));
                o.pos=mul(UNITY_MATRIX_VP,float4(o.p,1));
                o.n=UnityObjectToWorldNormal(v.normal);
                float2 foot=float2(unity_ObjectToWorld._m03,unity_ObjectToWorld._m23);
                float wild=.5+.5*sin(dot(foot,float2(.575,.893))+.96*sin(1.071*foot.x));
                o.uv=float4(v.texcoord1.xy,v.texcoord.x,wild);
                float height=saturate(v.vertex.y*.84);
                float k=v.texcoord.x;
                float3 base=lerp(_LowLeaf,_SunLeaf,saturate(.26*wild+.69*height));
                if(k<.5)base*=float3(.8,.818,.73);
                else if(abs(k-3.)<.2 || k>11.5)base=lerp(_Flower,float3(1.,.937,.73),.38*wild);
                else if(abs(k-4.)<.2)base=lerp(_Slate*.82,_Slate*1.26,wild);
                else if(abs(k-5.)<.2)base=_Fruit;
                else if(abs(k-6.)<.2)base=lerp(_LowLeaf,_Reed,.16+.74*height);
                else if(abs(k-7.)<.2)base=lerp(float3(.25,.134,.107),float3(.47,.29,.184),wild);
                else if(abs(k-8.)<.2)base=lerp(float3(1.,.643,.192),float3(1.,.91,.68),wild);
                else if(abs(k-9.)<.2)base=lerp(_Fruit,_Flower,wild*.7);
                else if(abs(k-10.)<.2)base=float3(.818,.711,.49);
                o.tint=base*v.color.rgb*(.898+.18*wild);
                TRANSFER_SHADOW(o);
                return o;
            }
            float4 frag(io i):SV_Target {
                float3 axis=_WorldSpaceCameraPos-i.p;
                float d=length(axis);
                clip(d-.284);
                float threshold=VistaNoise(i.pos.xy);
                if(threshold<i.band.x || threshold>=i.band.y)discard;
                if(abs(i.uv.z-4.)>.3 && abs(i.uv.z-7.)>.3)ClearCanopy(i.p,i.pos.xy);
                float3 view=axis/max(.01,d);
                float3 n=normalize(i.n+float3(0,.0001,0));
                float k=i.uv.z;
                float3 tone=i.tint;
                float detail=1.-smoothstep(6.,24.,d);
                float gloss=.047;
                float transmission=.19;
                float bulb=0.;
                if(k>11.5){
                    float2 v=i.uv.xy;
                    float len=length(v);
                    clip(.799+.169*cos(atan2(v.y,v.x+.00001)*6.)-len);
                    tone=lerp(float3(1.,.706,.279),tone,smoothstep(.152,.423,len));
                    bulb=.219;
                }else if(abs(k-1.)<.2){
                    float3 leaf=tex2D(_Sprigs,i.uv.xy).rgb;
                    clip(leaf.b-lerp(.352,.231,smoothstep(26.,64.,d)));
                    float2 ink=leaf.rg/max(.31,leaf.b);
                    tone*=.522+.853*ink.r+.174*ink.g;
                    gloss=.092;
                }else if(abs(k-2.)<.2 || abs(k-11.)<.2 || abs(k-6.)<.2){
                    float x=abs(i.uv.x-.5);
                    float rib=1.-smoothstep(.006,.062,x);
                    float vein=sin((i.uv.y-.61*x)*61.);
                    tone*=1.+detail*(.233*rib+.041*vein);
                }else if(abs(k-4.)<.2){
                    float3 f=i.local*9.;
                    float grain=sin(f.x+.1*sin(f.y*2.2)+sin(f.z))*sin(f.z*1.3+sin(f.y));
                    float strata=.3*sin(f.y*6.+.67*f.x+grain*1.17);
                    float moss=smoothstep(.63,.845,n.y+grain*.27);
                    tone=lerp(tone,_LowLeaf*1.184,moss*.737);
                    tone*=.95+detail*(.081*strata+.125*grain);
                    transmission=0.;
                }else if(abs(k-7.)<.2){
                    float2 q=float2(i.local.x+i.local.z,i.local.y*.64);
                    float3 fiber=tex2D(_Bark,q).rgb;
                    tone*=lerp(1.,.48+1.47*fiber,detail);
                    transmission=0.;
                }else if(abs(k-3.)<.2 || abs(k-8.)<.2){
                    bulb=.112+.127*saturate(i.local.y);
                    transmission=.329;
                }else if(abs(k-5.)<.2 || abs(k-9.)<.2){
                    gloss=.32;bulb=.17;
                }
                float3 sun=normalize(_IslandSun+float3(.01,.02,.01));
                float back=saturate(dot(-sun,view));
                float shadow=SHADOW_ATTENUATION(i);
                float diffuse=saturate(dot(n,sun)*.572+.51);
                float ao=.721+.279*smoothstep(-.067,.519,i.local.y);
                tone=SilkLeaf(tone);
                float3 c=tone*(float3(.474,.487,.533)+_IslandLight*(.159+.517*shadow*diffuse));
                c+=tone*(bulb+transmission*(.61*back+.86*saturate(-dot(n,sun)))*shadow);
                float highlight=pow(saturate(dot(n,normalize(view+sun))),25.);
                c+=highlight*_IslandLight*gloss*shadow*.678;
                if(abs(k-1.)<.3 || abs(k-2.)<.3 || abs(k-6.)<.3 || abs(k-11.)<.3){
                    float lit=.198+.096*i.uv.w;
                    c+=lit*tone*(1.-.48*diffuse);
                }
                c*=ao*(.84+.16*shadow);
                c=InkLit(c,i.p,n);
                return float4(IslandAir(FlightAir(c,i.p,d),i.p,d),1);
            }
            ENDCG
        }
        Pass {
            Tags {"LightMode"="ShadowCaster"}
            Cull Off
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #pragma multi_compile_instancing
            struct io { V2F_SHADOW_CASTER; float3 uv:TEXCOORD1; };
            io vert(appdata_full v){
                UNITY_SETUP_INSTANCE_ID(v);
                io o;
                o.uv=float3(v.texcoord1.xy,v.texcoord.x);
                v.vertex=mul(unity_WorldToObject,float4(PlantVertex(v),1));
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }
            float4 frag(io i):SV_Target{
                if(abs(i.uv.z-1.)<.2)clip(tex2D(_Sprigs,i.uv.xy).b-.35);
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
}
