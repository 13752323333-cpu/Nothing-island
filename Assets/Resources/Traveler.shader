Shader "Kongling/Traveler" {
 Properties {
    _MainTex("Pigment", 2D) = "white" {}
    [HideInInspector] _Surface("Surface", Float) = 0
    [HideInInspector] _Rose("Rose water", Float) = 0
    [HideInInspector] _WingDye("Wing dye", Color) = (1,1,1,0)
    [HideInInspector] _SilkCut("Cut", Vector) = (0,0,0,0)
    [HideInInspector] _SilkGround("Silk ground", Vector) = (1,1,1,1)
    [HideInInspector] _SilkPanel("Silk panel", Vector) = (1,1,1,1)
    [HideInInspector] _SilkThread("Silk thread", Vector) = (1,1,1,1)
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
        #include "MarineWater.cginc"
        #include "TravelSilk.cginc"
        sampler2D _SwimDepth;
        float4 _SwimCell,_SwimSun,_SwimTint;
        float3 _SwimCore,_SwimGate;
        float4 _SwimLamps[4];
        sampler2D _MainTex;
        float _Surface;
        float4 _WingDye;
        float _OpenSky;
        float _Rose;
        struct io {
            float4 pos:SV_POSITION;
            float2 uv:TEXCOORD0;
            float3 normal:TEXCOORD1;
            float3 world:TEXCOORD2;
            half4 throat:TEXCOORD3;
            half2 detail:TEXCOORD4;
            float3 cloth:TEXCOORD5;
        };
        io vert(appdata_full v){
            io o;
            o.pos=UnityObjectToClipPos(v.vertex);
            o.uv=v.texcoord.xy;
            o.detail=v.texcoord1.xy;
            o.cloth=v.texcoord2.xyz;
            // Only the jaw and neck carry this colour set. An absent
            // attribute reads back as white on some platforms.
            o.throat=v.color*step(v.color.g,.96);
            o.normal=UnityObjectToWorldNormal(v.normal);
            o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
            return o;
        }
        // Keep the portrait fill, but let the same roof and refracted sun
        // that light the surrounding water reach the hair, skin and wings.
        float3 DiveLight(float3 paint,float3 p,float3 n,float rim){
            float3 q=p-_SwimCell.xyz;
            float3 sun=_SwimSun.xyz;
            float depth=max(0.,-q.y);
            float sky=MarineSky(_SwimDepth,q+n*.16,_SwimCell.w);
            float beam=MarineKey(_SwimDepth,q+n*.12,sun,_SwimCell.w,_SwimTint.w);
            float2 hit=q.xz+depth*sun.xz/sun.y;
            float focus=FocusedLight(hit,depth,_SkyClock);
            float up=saturate(.5+.5*n.y);
            float facing=saturate(dot(n,sun));
            float3 spectrum=lerp(float3(.99,1.,1.),float3(.855,.94,1.),smoothstep(6.,68.,depth));
            float3 ambient=lerp(float3(.80,.855,.936),float3(.957,.981,1.),sky);
            float3 tint=spectrum*ambient*(.90+.10*_SwimSun.w);
            // A little subsurface warmth survives on the face and hands.
            float flesh=(_Surface==0. || _Surface==3.)?saturate((paint.r-paint.b)*6.+.24):0.;
            float3 color=paint*lerp(tint,1.,.47*flesh);
            // Retain the fine folds and the silhouette against a luminous
            // grotto. Transparent wing membranes keep their silver edges.
            float fold=smoothstep(.08,.63,rim);
            if(_Surface<4. && _Surface!=1.)
                color*=.9+.13*up-.205*fold*(1.-.56*sky);
            float3 rays=paint*float3(.72,.95,1.)*beam*facing*(.044+.32*focus)*_SwimSun.w;
            // Light from the pearl and the ruin can reach the underside
            // of a sleeve even when the chamber blocks the sky.
            float3 toPearl=_SwimCore-p,toGate=_SwimGate-p;
            float a=dot(toPearl,toPearl),b=dot(toGate,toGate);
            float glow=(.37+.63*saturate(dot(n,toPearl)*rsqrt(a+.01)))*8.6/(7.+a)
                      +(.21+.79*saturate(dot(n,toGate)*rsqrt(b+.01)))*2.3/(6.+b);
            // Match the throw and falloff used by ForestMesh.LightPools.
            [unroll] for(int j=0;j<4;j++){
                float3 v=_SwimLamps[j].xyz-q;
                float r=dot(v,v);
                float incident=saturate(dot(v,n)*rsqrt(.08+r));
                float fade=saturate(1.-r/24.);
                glow+=_SwimLamps[j].w*fade*fade*(.23+.77*incident)/(1.+.71*r);
            }
            float3 lamp=_SwimTint.rgb;
            float3 spill=lamp*lamp*glow*(.16+paint*.64);
            spill+=lamp*(.023+.061*rim)*(1.-sky)*(.6+.4*up);
            // Compress the added energy smoothly near white. The shallow
            // wave crests should not erase the garment seams or wing veins.
            float3 extra=rays+spill,room=max(.002,.98-color);
            return color+room*extra/(room+extra);
        }
        float4 frag(io i):SV_Target{
            ClearNearLens(i.pos.xy,i.world);
            float4 ink=tex2D(_MainTex,i.uv);
            // Wispy cards are translucent in the studio. Very faint fibres
            // on an opaque pass break into bright flecks against the jaw.
            if(_Surface==2.)clip(ink.a-.465);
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
            if(_Surface==0.)diffuse=float3(.69,.588,.557)+float3(.35,.331,.305)*key+float3(.18,.15,.155)*bounce;
            if(_Surface==1.)diffuse=.97+.2*key;
            float3 c=base*diffuse;
            if(_Surface==2.){
                // Pearlescent silver highlights stay distinct from the
                // desaturated green shadow on the boy's lower hair.
                float pearl=smoothstep(.24,.61,dot(base,float3(.26,.65,.09)));
                c*=1.+pearl*(.065+.19*key);
                c+=float3(.232,.23,.224)*(.8*pow(gloss,26.)+edge+.58*rim+.2);
            }
            else c+=float3(1.,.96,.9)*((_Surface==1.?.056:.024)*pow(gloss,_Surface==1.?120.:32.)+.11*rim+.04*edge);
            if(_Surface==4.){
                c=base*(.72+.48*key)+.17*edge;
                c=lerp(c,pow(max(.001,_WingDye.rgb),1.75)*(.37+.9*dot(c,float3(.28,.57,.15)))+.12*edge,_WingDye.a);
            }
            float3 paint=LinearToGammaSpace(max(0.,c));
            if(_Surface==0. || _Surface==3.){
                float luma=dot(paint,float3(.27,.65,.08));
                // The atlas holds warm linear albedo. Roll the high values
                // into the same peach midtones as the studio portrait.
                float skin=smoothstep(.42,.78,paint.r)*smoothstep(.24,.496,luma);
                float3 peach=float3(.663*paint.r+.263,
                    .592*paint.g+.295*paint.r+.077,
                    .683*paint.b+.247*paint.r+.075);
                float shadeLift=1.-smoothstep(.45,.88,luma);
                peach+=float3(.052,.052,.033)*shadeLift;
                float blush=smoothstep(.40,.59,paint.r-paint.g)*(1.-smoothstep(.32,.46,paint.g));
                peach=lerp(peach,paint*float3(.928,.985,.991),.38*blush);
                if(_Surface==0.){
                    paint=lerp(paint*float3(.906,.851,.82)+.024,peach,skin);
                    // Restore the warm midtones of the cheeks and lips after
                    // the peach lift, without tinting white or dark lashes.
                    float rose=smoothstep(.074,.324,paint.r-paint.g);
                    float tint=(.204+.796*rose)*smoothstep(.16,.66,paint.r);
                    float lip=rose*smoothstep(.823,.975,paint.b/max(.06,paint.g));
                    paint=max(.0,paint-tint*float3(.011,.079,.069)-lip*float3(.004,.062,.056));
                }else{
                    // Cloth and skin share this atlas. Preserve the shades
                    // of the cream petals, lining and metal clasps.
                    float flesh=smoothstep(.082,.232,base.r-base.g)*smoothstep(.14,.4,base.b);
                    float pastel=smoothstep(.23,.71,luma);
                    float3 fabric=lerp(paint,luma,pastel*.10);
                    fabric=(fabric-.42)*(.94-.095*pastel)+.444;
                    paint=lerp(fabric,peach*float3(1.,.984,.968),skin*flesh);
                    // Keep reflected warmth under the jaw and between fingers.
                    // Ratios preserve the skin mask in deep painted occlusion.
                    float red=max(base.r,.001);
                    float warm=smoothstep(.19,.32,1.-base.g/red)*smoothstep(.25,.41,base.b/red);
                    float occlusion=(1.-smoothstep(.403,.72,luma))*smoothstep(.057,.157,red);
                    // UV2.x rolls off across the wrist and ankle. UV2.y
                    // distinguishes the nail plate from the surrounding skin.
                    float distal=step(1.5,i.detail.y)*saturate(i.detail.x);
                    float nail=saturate(i.detail.y-2.);
                    paint+=warm*occlusion*float3(.206,.109,.067)*(1.-.32*distal);
                    float form=.129*(key-.664)+.048*(bounce-.65)-.063*edge;
                    float glint=(.019+.054*nail)*pow(gloss,32.);
                    paint+=distal*(form*float3(.865,.958,1.)+glint);
                }
                // A common band of reflected light rounds the join below
                // the ear. Its mask follows the skinned mouth and neck.
                float nape=smoothstep(.07,.9,i.throat.b);
                float3 shadeNeck=lerp(float3(.592,.412,.327),float3(.693,.535,.457),nape);
                if(_Surface==0.){
                    paint+=float3(.055,.147,.128)*i.throat.r;
                    shadeNeck+=float3(.07,.119,.093)*i.throat.r;
                }else{
                    shadeNeck+=float3(.231,.265,.242)*i.throat.r;
                }
                shadeNeck*=.991+.021*key+.013*bounce;
                paint=lerp(paint,shadeNeck,i.throat.a);
                paint*=1.-float3(.312,.293,.306)*i.throat.g;
                // Continuous bounce light across the lip seam, tongue and
                // inner cheek. UV2 follows the moving surfaces through a smile.
                if(_Surface==0. && i.detail.x>0.){
                    float t=i.detail.y;
                    float3 inside=lerp(float3(.399,.138,.135),float3(.875,.51,.49),
                                       smoothstep(.035,.98,t));
                    float3 enamel=lerp(float3(.416,.155,.137),float3(.838,.612,.562),saturate(t-1.));
                    // Leave room for half-precision interpolation near the
                    // lightest part of the tongue. Enamel starts above 1.05.
                    float3 oral=lerp(inside,enamel,smoothstep(1.012,1.05,t));
                    paint=lerp(paint,oral,i.detail.x);
                }
            }
            if(_Surface==1.){
                // Preserve the pupil and both glints while bringing the
                // lower arc of the iris back into the olive range.
                float value=dot(paint,float3(.26,.65,.09));
                float leaf=saturate((paint.g-paint.b)*5.)*smoothstep(.12,.45,value);
                paint=lerp(paint,value*float3(1.048,.992,.895),.34*leaf);
                paint+=float3(.067,.055,.038)*(1.-smoothstep(.07,.54,value));
                // Let the bright lime lower arc turn into the darker rim.
                float lime=smoothstep(.014,.068,paint.g-paint.r)*smoothstep(.46,.84,value);
                paint*=1.-.081*leaf*lime;
                // Shade the sclera separately from the iris and catchlights.
                float sclera=smoothstep(.55,.81,value)*(1.-smoothstep(.91,.99,paint.g));
                paint*=1.-sclera*(1.-smoothstep(.087,.193,paint.g-paint.b))*.089;
            }
            // Rose water warms the existing skin colours without drawing
            // marks or relying on the shape of either traveler's UV map.
            if(_Surface==0. && _Rose>.5){
                float skin=smoothstep(.15,.64,paint.r)*saturate((paint.r-paint.g)*5.);
                paint=lerp(paint,float3(1.,.56,.62),skin*.16);
            }
            UNITY_BRANCH if(_SilkCut.x>.5){
                paint=WeaveSilk(i.cloth,paint,key,bounce,rim,gloss);
            }
            // Retain the portrait key in deep shade. The face, hands and
            // feet share a small shadow budget so the skin stays continuous.
            float weight=_Surface==0.?.10:_Surface==1.?.06:_Surface==2.?.19:_Surface==4.?.36:.18;
            float3 scene=LumenLight(paint,LinearToGammaSpace(base),n,view,i.world,weight);
            float shade=_Surface==1.?.02:_Surface==2.?.058:_Surface>=4.?.16:.043;
            paint=max(scene,paint-shade*(1.+1.5*saturate(_WaterView)));
            if(_SwimCell.w>0 && _WaterView>0 && unity_OrthoParams.w<.5 &&
               all(abs(i.world-_SwimCell.xyz)<float3(132,112,132)))
                paint=lerp(paint,DiveLight(paint,i.world,n,edge),saturate(_WaterView));
            // On an exposed slope the key light separates pale cloth and
            // the wing tips from the horizon. Keep the studio and eyes neutral.
            if(_OpenSky>.001 && unity_OrthoParams.w<.5 && _Surface>1.5){
                float day=_OpenSky*(1.-saturate(_WaterView))*(1.-smoothstep(24.,43.,i.world.y));
                float facing=dot(n,_IslandSun);
                float band=smoothstep(.045,.15,facing);
                float halo=smoothstep(.51,.93,1.-saturate(dot(n,view)));
                float back=saturate(.34-dot(view,_IslandSun));
                float3 tint=lerp(float3(.847,.896,.963),float3(1.046,1.015,.966),band);
                float3 sunlit=paint*tint+_IslandLight*halo*back*saturate(facing+.49)*.48;
                paint=lerp(paint,sunlit,day);
            }
            // The wings are almost the same value as the bank behind
            // them. Use amber veins and a cooler occluded fold in high
            // air. Keep portraits, the eyes and underwater light intact.
            float flight=smoothstep(28.,68.,i.world.y)*(1.-saturate(_WaterView));
            UNITY_BRANCH if(flight>0. && unity_OrthoParams.w<.5 && _Surface>1.5){
                float hem=1.-smoothstep(.08,.72,saturate(dot(n,view)));
                float shadow=saturate(.46-.53*n.y+.21*dot(n,right));
                float value=dot(paint,float3(.264,.642,.094));
                float3 patina=lerp(float3(.395,.289,.216),float3(.288,.324,.347),shadow);
                float3 inkFold=patina*(.53+.62*min(1.,value));
                float depth=(.46*hem+.246*shadow+.034)*smoothstep(.12,.59,value);
                if(_Surface==4.){
                    inkFold=lerp(float3(.241,.333,.314),float3(.486,.326,.167),saturate(key));
                    depth=(.44+.24*hem+.16*shadow)*(1.-.48*_WingDye.a);
                }else if(_Surface==5.){
                    inkFold=lerp(float3(.433,.244,.104),float3(.728,.508,.225),key);
                    depth=.93;
                }
                paint=lerp(paint,inkFold,flight*depth);
            }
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
            if(_Surface==2.)clip(tex2D(_MainTex,i.uv).a-.465);
            SHADOW_CASTER_FRAGMENT(i)
        }
        ENDCG
    }
 }
}
