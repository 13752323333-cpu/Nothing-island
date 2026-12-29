Shader "Kongling/SkyPort" {
  SubShader {
    Tags {"RenderType"="Opaque" "DisableBatching"="True"}
    CGINCLUDE
    #include "UnityCG.cginc"
    float4 _Voyage; // proximity, local time, light, phase
    float4 _Spool,_Glaze; // enamel light, crossing number within a family
    void Billow(inout appdata_full v){
        float t=_Voyage.y+_Voyage.w;
        float2 uv=v.texcoord1.xy;
        float3 p=v.vertex.xyz;
        if(abs(v.texcoord.x-7.)<.25){
            float sway=sin(t*2.26+p.x*.84-uv.y*4.54)+.42*sin(t*4.12-uv.y*6.21);
            float wind=(.17+.23*_Voyage.x)*sway;
            p.z-=(.38+wind)*uv.y;
            p.x+=wind*uv.y;
            p.y+=.18*abs(wind)*uv.y;
        }else if(v.texcoord.x>14.5){
            // The cords are taut at the lintel. Shadow and colour passes
            // use the same breeze, including the still top stitch.
            float tilt=sin(t*2.17+p.x*1.84-uv.y*1.49);
            p.z+=(.109+.081*_Voyage.x)*uv.y*tilt;
            p.y+=.051*uv.y*tilt*tilt;
        }
        v.vertex.xyz=p;
    }
    ENDCG
    Pass {
        Tags {"LightMode"="ForwardBase"}
        Cull Off
        CGPROGRAM
        #pragma target 3.5
        #pragma vertex vert
        #pragma fragment frag
        #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
        #include "AutoLight.cginc"
        #include "IslandAir.cginc"
        #include "Contact.cginc"
        struct io {
            float4 pos:SV_POSITION;
            float3 p:TEXCOORD0;
            float3 local:TEXCOORD1;
            float3 n:TEXCOORD2;
            float3 tag:TEXCOORD3;
            float3 color:COLOR;
            SHADOW_COORDS(4)
        };
        io vert(appdata_full v){
            io o;
            Billow(v);
            o.local=v.vertex.xyz;o.pos=UnityObjectToClipPos(v.vertex);
            o.p=mul(unity_ObjectToWorld,v.vertex).xyz;
            o.n=UnityObjectToWorldNormal(v.normal);
            o.tag=float3(v.texcoord.x,v.texcoord1.xy);o.color=v.color.rgb;
            TRANSFER_SHADOW(o)
            return o;
        }
        float Line(float r,float width){
            float feather=max(.001,fwidth(r)*.716);
            return 1-smoothstep(width-feather,width+feather,abs(r));
        }
        float3 Brocade(float3 baseColor,float2 uv,float detail){
            // Scallop borders and a chain of eight-petalled flower medallions.
            // Periodic across the seam. LOD removes the tiny silk threads first.
            float a=6.2831853*uv.x;
            float border=min(uv.y,1.-uv.y);
            float hem=border-.186-.031*cos(a*12.);
            float2 p=float2(frac(uv.x*6.+.5)-.5,(uv.y-.503)*2.18);
            float rr=length(p);
            float2 d=p/max(.001,rr);
            float petal=2.*d.x*d.x-1.;
            petal=2.*petal*petal-1.;
            petal=2.*petal*petal-1.;
            float outer=.281+.078*petal;
            float seal=max(Line(rr-outer,.013),Line(rr-.178-.079*petal,.011));
            float dots=Line(rr-.415,.01)+Line(rr-.102,.014);
            float edge=max(Line(hem,.012),Line(hem-.031,.006));
            float3 cloth=baseColor*_Spool.rgb;
            cloth=lerp(cloth,baseColor*float3(.28,.38,.34),.715*(1.-smoothstep(-.015,.0,hem)));
            cloth=lerp(cloth,baseColor*float3(1.,.659,.396),.52*(1.-smoothstep(outer-.013,outer+.013,rr)));
            float pattern=saturate(max(edge,max(seal,dots))*detail);
            cloth=lerp(cloth,float3(.978,.794,.464),.795*pattern);
            float weave=sin(uv.y*923.)*sin(uv.x*2301.);
            return cloth*(1.-.062*cos(a*12.)+.022*detail*weave);
        }
        #include "VistaFade.cginc"
        float4 frag(io i):SV_Target{
            VistaClip(i.pos.xy);
            float3 view=_WorldSpaceCameraPos-i.p;
            float d=length(view);clip(d-.16);
            view/=max(.001,d);
            float3 n=normalize(i.n+float3(.00001,0,0));
            if(dot(n,view)<0)n=-n;
            float3 L=normalize(_IslandSun+float3(.013,.039,.03));
            float k=i.tag.x;
            float3 q=i.local,c=i.color;
            float2 uv=i.tag.yz;
            float shade=SHADOW_ATTENUATION(i);
            float light=saturate(.52+.48*dot(n,L));
            float detail=1.-smoothstep(46.,116.,d);
            float pulse=.86+.14*sin(2.47*_Voyage.y+_Voyage.w);
            float lift=_Voyage.z*pulse;
            float glow=0.,gloss=.047;
            float nearDeck=1.-smoothstep(.04,.24,abs(q.y));
            float3 fabric=Brocade(c,uv,1.-smoothstep(108.,252.,d));
            float seam=Line(abs(frac(q.x*2.43)-.5)-.497,.016);
            float end=Line(abs(frac(.33*floor(q.x*2.43)+q.z*.205)-.5)-.5,.0029);
            if(k<2.5){
                float grain=k<1.5?q.x:q.y;
                float t=grain*29.+sin(1.932*q.z+grain*6.09)+.48*sin(4.29*q.z+.825*grain);
                c*=.94+detail*(.063*sin(t)+.034*sin(t*3.23)+.027*sin(t*6.23));
                if(k<1.5)c*=1.-.489*detail*max(seam,end);
            }else if(k<3.5)gloss=.394;
            else if(k<4.5){
                c*=.925+.068*detail*sin(14.421*q.x);gloss=.224;
            }else if(k<5.5){
                float rib=.5+.5*cos(uv.x*43.982);
                float trim=abs(uv.y-.5)-.319-.033*cos(uv.x*43.982);
                c*=.995-.138*pow(rib,6.)-.048*cos(uv.y*69.);
                if(abs(trim)<.018)c*=float3(.687,.55,.407);
                glow=.316+.296*lift;
            }else if(k<6.5){
                c=fabric;
                glow=.135+.166*lift;
            }else if(k<7.5){
                c*=.88+.112*sin(uv.x*24.);glow=.17;
            }else if(k<8.5){
                c*=.89+.075*cos(length(q.xz-float2(0.,5.72))*22.);glow=.36*lift;
            }else if(k>14.5){
                float thread=cos(uv.x*12.566+uv.y*2.9);
                c*=.904+.091*thread;
                float border=Line(uv.y-.858+.045*thread,.016);
                c=lerp(c,_Glaze.rgb,border*.75);
                glow=.035+.151*lift;
            }else if(k>13.5){
                glow=.178+.32*lift;
                gloss=.236;
            }else if(k>12.5){
                float edge=1.-saturate(dot(n,view));
                c=lerp(c,c*_Spool.rgb,.255);
                c+=_Glaze.rgb*edge*edge*.099;
                gloss=.255;
            }else if(k>11.5){
                float f=abs(uv.x-.5);
                float curl=.5+.5*uv.y;
                float ribs=cos((f*4.-.56*uv.y)*31.41);
                c=lerp(c*.54,c,curl);
                c*=.98+.086*pow(.5+.5*ribs,3.)*detail;
                c=lerp(c,float3(.927,.697,.312),smoothstep(.436,.482,f));
                glow=.075+.14*lift;
            }else if(k>10.5){
                float row=floor(uv.y*13.);
                float2 scale=float2(frac(uv.x*21.+row*.5)-.5,frac(uv.y*13.));
                float r=length(float2(scale.x*.87,scale.y*.695));
                float brass=(1.-smoothstep(.023,.052,abs(r-.491)))*smoothstep(.041,.18,uv.y)
                            *(1.-smoothstep(.55,.663,uv.y));
                c=lerp(c*lerp(_Spool.rgb,1.,.59),float3(.94,.688,.351),brass*.797);
                glow=.083+.19*lift;
            }else if(k>9.5)glow=.065+.253*lift;
            if(nearDeck>.01 && detail>.01)shade*=lerp(1.,ShadeAtFeet(i.p),nearDeck);
            float roof=(1.-smoothstep(2.7,4.87,abs(q.z+3.96)))*(1.-smoothstep(2.11,4.5,abs(q.x)));
            float pillar=length(abs(float2(q.x,q.z+3.96))-float2(2.495,2.71));
            float shelter=(1.-.278*nearDeck*roof)*(1.-nearDeck*.415*exp2(-3.8*pillar*pillar));
            float bench=abs(abs(q.x)-2.064);
            shelter*=1.-.37*nearDeck*exp2(-4.6*bench*bench)*(1.-smoothstep(1.94,2.68,abs(q.z+3.96)));
            shelter*=1.-.138*roof*(1.-smoothstep(2.537,4.96,q.y));
            float3 fill=lerp(float3(.545,.553,.579),float3(.995,.95,.89),light);
            float glossLight=pow(saturate(dot(n,normalize(L+view))),38.);
            float3 ink=SilkCoat(c)*(fill*(.737+.263*shade)*shelter+_IslandLight*light*.23);
            ink+=c*glow+gloss*glossLight*shade*_IslandLight;
            float2 pool=q.xz-float2(0,5.72);
            if(q.y<5.86 && detail>.001){
                // Light settles on the boards and the underside of the eaves.
                float2 port=abs(q.xz-float2(0.,-3.96));
                float2 window=port-float2(2.52,1.713);
                float2 rail=float2(port.x-4.008,q.z-2.75);
                float hearth=exp2(-.58*dot(window,window));
                float lamps=exp2(-.603*dot(rail,rail));
                float table=abs(port.x-1.97);
                float pot=exp2(-11.*table*table-8.*port.y*port.y);
                float deck=exp2(-.254*dot(pool,pool));
                float arc=length(pool);
                float glint=Line(arc-1.6,.026);
                float band=Line(arc-1.9-.163*_Glaze.w,.018);
                float2 vase=port-float2(1.81,2.29);
                ink*=1.-nearDeck*.384*exp2(-6.281*dot(vase,vase));
                ink*=1.-.22*pot*(1.-smoothstep(.771,.857,q.y));
                ink*=lerp(.727,1.,smoothstep(-2.4,.09,q.y));
                float spill=(hearth*.214+lamps*.392+deck*.34)*(.211+.789*nearDeck);
                float under=exp2(-1.636*port.x*port.x-.896*q.z*q.z-1.78*(q.y-3.84)*(q.y-3.84));
                ink+=_Glaze.rgb*(.143+.857*lift)*detail*(
                    c*spill+under*.136+nearDeck*(glint*.34+band*.238));
            }
            return float4(IslandAir(FlightAir(ink,i.p,d),i.p,d),1);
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
        struct io { V2F_SHADOW_CASTER; };
        io vert(appdata_full v){
            io o;Billow(v);
            TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
            return o;
        }
        float4 frag(io i):SV_Target{SHADOW_CASTER_FRAGMENT(i)}
        ENDCG
    }
  }
}
