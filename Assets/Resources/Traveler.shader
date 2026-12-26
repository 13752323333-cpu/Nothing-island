Shader "Kongling/Traveler" {
 Properties {
    _MainTex("Pigment", 2D) = "white" {}
    [HideInInspector] _Surface("Surface", Float) = 0
    [HideInInspector] _Rose("Rose water", Float) = 0
    [HideInInspector] _WingDye("Wing dye", Color) = (1,1,1,0)
    [HideInInspector] _Depth("Write depth", Float) = 1
    [HideInInspector] _Source("Source", Float) = 1
    [HideInInspector] _Destination("Destination", Float) = 0
 }
 SubShader {
    Tags { "Queue"="Geometry" "RenderType"="Opaque" }
    Pass {
        Cull Off ZWrite [_Depth] Blend [_Source] [_Destination]
        CGPROGRAM
        #pragma target 3.0
        #pragma vertex vert
        #pragma fragment frag
        #include "UnityCG.cginc"
        #include "LumenAtmosphere.hlsl"
        sampler2D _MainTex;
        float _Surface;
        float4 _WingDye;
        float _Rose;
        struct io {
            float4 pos:SV_POSITION;
            float2 uv:TEXCOORD0;
            float3 normal:TEXCOORD1;
            float3 world:TEXCOORD2;
        };
        io vert(appdata_base v){
            io o;
            o.pos=UnityObjectToClipPos(v.vertex);
            o.uv=v.texcoord.xy;
            o.normal=UnityObjectToWorldNormal(v.normal);
            o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
            return o;
        }
        float4 frag(io i):SV_Target{
            ClearNearLens(i.pos.xy,i.world);
            float4 ink=tex2D(_MainTex,i.uv);
            if(_Surface==2.)clip(ink.a-.24);
            float3 view=normalize(lerp(UnityWorldSpaceViewDir(i.world),UNITY_MATRIX_V[2].xyz,unity_OrthoParams.w));
            float3 n=normalize(i.normal);
            n*=dot(n,view)<0.?-1.:1.;
            float3 right=UNITY_MATRIX_V[0].xyz,up=UNITY_MATRIX_V[1].xyz;
            float3 light=normalize(view*.61-right*.45+up*.69);
            float key=saturate(dot(n,light));
            float bounce=saturate(dot(n,normalize(view*.64+right*.72+up*.27)));
            float edge=pow(1.-saturate(dot(n,view)),3.);
            float rim=pow(saturate(dot(n,normalize(right*.73+up*.46+view*.08))),7.);
            float gloss=saturate(dot(n,normalize(light+view)));
            #ifdef UNITY_COLORSPACE_GAMMA
                ink.rgb=GammaToLinearSpace(ink.rgb);
            #endif
            float3 base=_Surface==5.?float3(1.,.914,.70):ink.rgb;
            float3 diffuse=float3(.58,.536,.533)+float3(.39,.375,.345)*key+float3(.15,.165,.184)*bounce;
            if(_Surface==0.)diffuse=float3(.71,.65,.64)+float3(.28,.267,.253)*key+float3(.13,.137,.149)*bounce;
            if(_Surface==1.)diffuse=.97+.2*key;
            float3 c=base*diffuse;
            if(_Surface==2.){
                // Pearlescent silver highlights stay distinct from the
                // desaturated green shadow on the boy's lower hair.
                float pearl=smoothstep(.24,.61,dot(base,float3(.26,.65,.09)));
                c*=1.+pearl*(.065+.19*key);
                c+=float3(.232,.23,.224)*(.8*pow(gloss,26.)+edge+.58*rim+.2);
            }
            else c+=float3(1.,.96,.9)*((_Surface==1.?.084:.024)*pow(gloss,_Surface==1.?120.:32.)+.11*rim+.04*edge);
            if(_Surface==4.){
                c=base*(.72+.48*key)+.17*edge;
                c=lerp(c,pow(max(.001,_WingDye.rgb),1.75)*(.37+.9*dot(c,float3(.28,.57,.15)))+.12*edge,_WingDye.a);
            }
            float3 paint=LinearToGammaSpace(max(0.,c));
            if(_Surface==0. || _Surface==3.){
                float luma=dot(paint,float3(.27,.65,.08));
                float pastel=smoothstep(.23,.71,luma);
                paint=lerp(paint,luma,pastel*(_Surface==0.?.19:.10));
                paint=(paint-.42)*(.94-.095*pastel)+.444;
                if(_Surface==0.){
                    paint+=float3(.036,.025,.033)*pastel;
                    paint*=lerp(float3(.83,.73,.74),float3(1,1,1),smoothstep(.15,.56,luma));
                    float warm=smoothstep(.39,.67,luma)*saturate((paint.r-paint.g)*5.);
                    paint=lerp(paint,float3(.986,.876,.814),.24*warm);
                }
            }
            if(_Surface==1.){
                // Keep the flecks bright, easing only the green mid-tones.
                float leaf=saturate((paint.g-paint.b)*4.);
                float value=dot(paint,float3(.26,.65,.09));
                paint=lerp(paint,value*float3(1.14,1.06,.91),.28*leaf);
                paint+=.038*leaf*(1.-value);
            }
            // Rose water warms the existing skin colours without drawing
            // marks or relying on the shape of either traveler's UV map.
            if(_Surface==0. && _Rose>.5){
                float skin=smoothstep(.15,.64,paint.r)*saturate((paint.r-paint.g)*5.);
                paint=lerp(paint,float3(1.,.56,.62),skin*.16);
            }
            // Retain the portrait key in deep shade. The face, hands and
            // feet share a small shadow budget so the skin stays continuous.
            float weight=_Surface==0.?.10:_Surface==1.?.06:_Surface==2.?.19:_Surface==4.?.36:.18;
            float3 scene=LumenLight(paint,LinearToGammaSpace(base),n,view,i.world,weight);
            float shade=_Surface==1.?.02:_Surface==2.?.058:_Surface>=4.?.16:.043;
            paint=max(scene,paint-shade*(1.+1.5*saturate(_WaterView)));
            #ifndef UNITY_COLORSPACE_GAMMA
                paint=GammaToLinearSpace(paint);
            #endif
            return float4(paint,_Surface==4.?clamp(ink.a*1.16,.17,.68)+.146*_WingDye.a:1.);
        }
        ENDCG
    }
    Pass {
        Name "SHADOWCASTER" Tags { "LightMode"="ShadowCaster" }
        Cull Off ZWrite On ZTest LEqual
        CGPROGRAM
        #pragma vertex caster
        #pragma fragment shadow
        #pragma multi_compile_shadowcaster
        #include "UnityCG.cginc"
        sampler2D _MainTex;
        float _Surface;
        struct shade { V2F_SHADOW_CASTER; float2 uv:TEXCOORD1; };
        shade caster(appdata_base v){
            shade o;o.uv=v.texcoord.xy;
            TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
            return o;
        }
        float4 shadow(shade i):SV_Target{
            if(_Surface==2.)clip(tex2D(_MainTex,i.uv).a-.24);
            SHADOW_CASTER_FRAGMENT(i)
        }
        ENDCG
    }
 }
}
