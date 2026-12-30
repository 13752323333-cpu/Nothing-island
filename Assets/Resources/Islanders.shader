Shader "Kongling/Islanders" {
 Properties {
    [PerRendererData] _Portrait ("Face paint", 2D) = "white" {}
 }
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
        #include "Handwork.cginc"
        float4 _HandLamp;
        sampler2D _Portrait;
        struct io {
            float4 pos:SV_POSITION;
            float3 world:TEXCOORD0;
            float3 n:TEXCOORD1;
            float3 uv:TEXCOORD2;
            float3 c:COLOR;
            SHADOW_COORDS(3)
            float2 panel:TEXCOORD4;
        };
        io vert(appdata_full v){
            io o;
            o.pos=UnityObjectToClipPos(v.vertex);
            o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
            o.n=UnityObjectToWorldNormal(v.normal);
            o.c=v.color.rgb;o.uv=v.texcoord.xyz;o.panel=v.texcoord1.xy;
            TRANSFER_SHADOW(o);
            return o;
        }
        #include "VistaFade.cginc"
        float4 frag(io i):SV_Target{
            VistaClip(i.pos.xy);
            float3 v=_WorldSpaceCameraPos-i.world;
            float d=max(.001,length(v));v/=d;
            float3 n=normalize(i.n+.00001);
            if(dot(v,n)<0)n=-n;
            float3 key=normalize(lerp(float3(.42,.76,.47),_IslandSun,saturate(_IslandPresence))+.001);
            // A broad fill from above the viewer's left brings out small
            // forms in shade, including faces under the straw hat.
            float3 fill=normalize(.62*v-.46*UNITY_MATRIX_V[0].xyz+.68*UNITY_MATRIX_V[1].xyz);
            float soft=smoothstep(-.56,1.,dot(n,fill));
            float edge=saturate(dot(n,normalize(-.5*v+UNITY_MATRIX_V[0].xyz+.23*UNITY_MATRIX_V[1].xyz)));
            float h=saturate(dot(n,normalize(v+key+.0001)));
            float rim=pow(1.-saturate(dot(v,n)),3);
            float diffuse=smoothstep(-.72,.96,dot(n,key));
            float k=round(i.uv.z);
            bool leather=k==9. && i.panel.x>.5;
            bool steel=k==4. && i.panel.x>.5;
            float2 q=i.uv.xy;
            float3 c=i.c;
            UNITY_BRANCH if(k==10.){
                c=tex2D(_Portrait,q).rgb;
                k=2.;
            }
            float shadow=SHADOW_ATTENUATION(i);
            float weave=1.-smoothstep(.003,.026,max(fwidth(q.x),fwidth(q.y)));
            // Keep the fibres locked to each lock, panel or length of wood.
            UNITY_BRANCH if(k==0. || k==8. || (k==9. && !(leather && _Handwork>.5 && d<6.))){
                float2 f=q*float2(967.61,788.53);
                // Fade the fine weave before a thread becomes subpixel.
                float threadFade=1.-smoothstep(1.2,3.1,max(fwidth(f.x),fwidth(f.y)));
                c*=.987+threadFade*(.016*cos(f.x+.6*cos(f.y))+.013*sin(f.y));
                float fold=sin(q.x*72.36+.42*cos(q.y*9.41)+.17*sin(q.x*115.));
                c*=1.+.019*fold*smoothstep(0.,.27,q.y)*(1.-smoothstep(.79,1.,q.y));
                if(k==8.){
                    float scallop=sin(q.x*100.53+1.54*cos(q.y*25.13));
                    float thread=smoothstep(.65,.98,cos(q.y*110.+2.38*scallop));
                    c*=.981+.058*thread*weave;
                }
            }else if(k==1.){
                float root=q.x+.019*sin(q.y*8.)+.003*sin(q.y*19.);
                float fibre=1.-.541*smoothstep(.56,.87,c.g);
                c*=.929+fibre*(.059*cos(root*49.)+weave*.113*cos(root*216.));
            }else if(k==7.){
                c*=.886+.08*cos(142.*q.x+2.*cos(q.y*7.))+.084*cos(36.*q.x+sin(8.*q.y));
            }
            float3 lit=c*(.489+.349*diffuse+.204*soft+.077*n.y);
            lit+=c*float3(.061,.053,.048)*edge;
            float3 col=LumenLight(lit,c,n,v,i.world,.78);
            col*=lerp(k==2.?.867:.684,1.,shadow);
            col*=.892+.155*soft;
            col+=float3(.096,.115,.129)*rim*edge;
            float glint=pow(h,41.);
            if(k==2.){
                // A soft warm bounce from the collar under the jaw.
                float wrap=smoothstep(-.5,1.,dot(n,normalize(.38*key+.91*fill)));
                // Broad frontal bounce keeps the far cheek readable. The
                // nose and brow still cast local shading as the head turns.
                float facing=saturate(.28+.72*dot(n,v));
                float3 portrait=c*(float3(.659,.614,.61)+wrap*float3(.221,.234,.224)
                    +float3(.139,.163,.165)*facing);
                col=lerp(col,portrait,.754);
                col*=.899+.101*saturate(.39+.74*dot(n,v)+.391*n.y);
                col+=float3(.184,.089,.065)*rim*(.52+.76*edge);
                col+=float3(.034,.027,.023)*pow(saturate(dot(n,normalize(fill+v))),19.);
            }else if(k==1.){
                float shine=pow(saturate(1.-abs(q.y-.61+.06*sin(q.x*8.))),10.);
                col+=float3(.084,.074,.079)*shine*(.23+.77*h)+rim*.038;
                col+=float3(.084,.057,.055)*pow(saturate(1.-abs(n.y-.29)),7.)*saturate(dot(v,n))*.59;
            }else if(k==3. || k==4.){
                float brass=k==3.?1.:0.;
                col+=float3(1.,.837,.556)*(.55*glint+.098*rim+.064*pow(h,5.))*(.41+.59*brass);
                col+=float3(.088,.148,.151)*rim;
            }else if(k==5.){
                col=c*(1.057+.083*sin(3.*_SkyClock+i.world.y*2.))*(1.-.205*rim);
            }else if(k==6.)col=lerp(c,col,.42);
            else col+=float3(.95,.87,.69)*((k==8.?.086:.036)*glint+rim*.042);
            if(k==9.)col+=float3(.098,.069,.042)*pow(h,13.);
            UNITY_BRANCH if(_Handwork>.5 && d<12. && (leather || steel || k==3.)){
                float3 normal=n;
                float2 mark=SewnRelief(normal,i.world,(leather||steel)?i.panel:q*float2(1.,.62),
                                       leather?2.:0.,leather?.345:.51);
                float3 albedo=i.c*(1.+(mark.x-.5)*(leather?.42:.58))*(leather?.91:1.);
                if(steel)albedo=lerp(albedo,float3(.68,.695,.71),.58);
                float rough=leather?.67-.19*mark.y:(steel?.31:.235)+.28*mark.y;
                float3 response=IslandBRDF(albedo,normal,v,key,_IslandLight,shadow,1.,rough,leather?0.:.94-.38*mark.y);
                col=lerp(col,response,(1.-smoothstep(6.,12.,d))*.86);
            }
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
