Shader "Kongling/Islanders" {
 SubShader {
    Tags { "RenderType"="Opaque" "Queue"="Geometry" }
    Pass {
        Tags { "LightMode"="ForwardBase" }
        Cull Off
        CGPROGRAM
        #pragma target 3.0
        #pragma vertex vert
        #pragma fragment frag
        #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
        #include "UnityCG.cginc"
        #include "AutoLight.cginc"
        #include "LumenAtmosphere.hlsl"
        #include "WindowLight.cginc"
        float4 _HandLamp;
        struct io {
            float4 pos:SV_POSITION;
            float3 world:TEXCOORD0;
            float3 n:TEXCOORD1;
            float3 uv:TEXCOORD2;
            float3 c:COLOR;
            SHADOW_COORDS(3)
        };
        io vert(appdata_full v){
            io o;
            o.pos=UnityObjectToClipPos(v.vertex);
            o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
            o.n=UnityObjectToWorldNormal(v.normal);
            o.c=v.color.rgb;o.uv=v.texcoord.xyz;
            TRANSFER_SHADOW(o);
            return o;
        }
        float4 frag(io i):SV_Target{
            float3 v=_WorldSpaceCameraPos-i.world;
            float d=max(.001,length(v));v/=d;
            float3 n=normalize(i.n+.00001);
            if(dot(v,n)<0)n=-n;
            float3 key=normalize(lerp(float3(.42,.76,.47),_IslandSun,saturate(_IslandPresence))+.001);
            float h=saturate(dot(n,normalize(v+key+.0001)));
            float rim=pow(1.-saturate(dot(v,n)),3);
            float diffuse=smoothstep(-.72,.96,dot(n,key));
            float k=round(i.uv.z);
            float2 q=i.uv.xy;
            float3 c=i.c;
            float shadow=SHADOW_ATTENUATION(i);
            float weave=1.-smoothstep(.003,.026,max(fwidth(q.x),fwidth(q.y)));
            // Keep the fibres locked to each lock, panel or length of wood.
            if(k==0. || k==8. || k==9.){
                float2 f=q*float2(527.79,394.88);
                c*=.983+weave*(.023*cos(f.x+.5*cos(f.y))+.021*sin(f.y));
                if(k==8.){
                    float scallop=sin(q.x*100.53+1.54*cos(q.y*25.13));
                    float thread=smoothstep(.65,.98,cos(q.y*110.+2.38*scallop));
                    c*=.95+.114*thread*weave;
                }
            }else if(k==1.){
                float root=q.x+.019*sin(q.y*8.)+.003*sin(q.y*19.);
                c*=.921+.067*cos(root*49.)+weave*.124*cos(root*216.);
            }else if(k==7.){
                c*=.886+.08*cos(142.*q.x+2.*cos(q.y*7.))+.084*cos(36.*q.x+sin(8.*q.y));
            }
            float3 lit=c*(.67+.37*diffuse+.05*n.y);
            float3 col=LumenLight(lit,c,n,v,i.world,.78);
            col*=lerp(k==2.?.872:.714,1.,shadow);
            float glint=pow(h,41.);
            if(k==2.){
                // A soft warm bounce from the collar under the jaw.
                float wrap=smoothstep(-.61,1.,dot(n,normalize(.51*v+key)));
                float3 portrait=c*(float3(.69,.65,.666)+wrap*float3(.36,.378,.362));
                col=lerp(col,portrait,.61);
                col*=.907+.093*saturate(.41+.8*dot(n,v)+.63*n.y);
                col+=float3(.139,.067,.047)*(rim+.38*glint);
            }else if(k==1.){
                float shine=pow(saturate(1.-abs(q.y-.61+.06*sin(q.x*8.))),10.);
                col+=float3(.105,.092,.107)*shine*(.29+.71*h)+rim*.064;
                col+=float3(.084,.057,.055)*pow(saturate(1.-abs(n.y-.29)),7.)*saturate(dot(v,n))*.59;
            }else if(k==3. || k==4.){
                float brass=k==3.?1.:0.;
                col+=float3(1.,.837,.556)*(.55*glint+.098*rim+.064*pow(h,5.))*(.41+.59*brass);
                col+=float3(.088,.148,.151)*rim;
            }else if(k==5.){
                col=c*(1.03+.132*sin(3.*_SkyClock+i.world.y*2.));
            }else if(k==6.)col=lerp(c,col,.42);
            else col+=float3(.95,.87,.69)*((k==8.?.09:.036)*glint+rim*.058);
            // Local reflected light on the lamp bearer and her sleeves.
            float3 light=_HandLamp.xyz-i.world;
            float radius2=dot(light,light);
            float falloff=saturate(1.-radius2*.694);
            float lamp=_HandLamp.w*falloff*falloff*saturate(.38+.73*dot(n,light*rsqrt(.01+radius2)));
            col+=(k==5.?0.:lamp)*float3(.42,.168,.043)*(.29+c);
            UNITY_BRANCH if(_PaperLamp.w>.5 && k!=5.)
                col+=RoomGlow(i.world,n,_SkyClock)*(.194+.86*c);
            float haze=saturate(_IslandPresence)*(1.-exp(-max(0.,d-8.)*.028));
            col=lerp(col,_IslandMist,haze);
            return float4(col,1);
        }
        ENDCG
    }
    Pass {
        Tags {"LightMode"="ShadowCaster"} Cull Off
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #pragma multi_compile_shadowcaster
        #include "UnityCG.cginc"
        struct io { V2F_SHADOW_CASTER; };
        io vert(appdata_full v){io o;TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o;}
        float4 frag(io i):SV_Target{SHADOW_CASTER_FRAGMENT(i)}
        ENDCG
    }
 }
}
