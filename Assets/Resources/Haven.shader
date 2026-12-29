Shader "Kongling/Haven" {
 SubShader {Tags {"Queue"="Geometry" "RenderType"="Opaque"}
 CGINCLUDE
 #include "UnityCG.cginc"
 #include "BranchWake.cginc"
 float _T;
 float4 _Ages,_Lift,_Harbor,_Lantern;
 // The material is shared across all four gardens. Local distances also
 // work after the cloud deck has wrapped into a neighboring tile.
 float station(float4 values){
    return _Harbor.x<1.5?(_Harbor.x<.5?values.x:values.y):(_Harbor.x<2.5?values.z:values.w);
 }
 float3 glide(appdata_full v){
    float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
    if(abs(v.texcoord.x-2)<.3 || abs(v.texcoord.y)>.5){
        float flex=abs(v.texcoord.y)>.5?saturate(abs(v.texcoord.y)-1):1;
        float3 brush=PlantContact(p);
        float wave=sin(p.x*.45+p.z*.23+_T*1.6);
        p.xz+=flex*(float2(.076,.031)*wave+brush.xy*.41);
        p.y-=flex*.22*brush.z;
        p=OpenLeaves(p,BranchRoot(v.texcoord2.xyz),flex,1.22);
    }
    float k=v.texcoord.x;
    if(abs(k-8.)<.35){
        float f=v.texcoord1.x;
        float wind=sin(p.z*.58-_T*3.+f*4.1);
        p.xz+=f*float2(.42+.39*wind,.16*sin(p.x*1.27+_T+f*3.2));
        p.y+=f*f*(.14+.13*wind);
    }
    if(abs(k-13.)<.35){
        float strength=_Lift.y;
        float leaf=v.texcoord1.x;
        float bend=(.18+strength*.89)*leaf;
        p.y+=bend*sin(p.x*.82+p.z*.24+_T*2.13)-leaf*strength*1.09;
        p.xz+=(p.xz-unity_ObjectToWorld._m03_m23)*strength*.25*leaf;
    }
    return p;
 }
 #include "VistaFade.cginc"
 void visible(float3 p,float4 screen){
    float d=distance(p,_WorldSpaceCameraPos);
    // Reveal the upper gardens gradually as the camera climbs through
    // the cloud deck. The later depth pass still integrates the real cloud.
    float cover=smoothstep(63,108,_WorldSpaceCameraPos.y)*(1-smoothstep(250,354,d));
    if(VistaNoise(screen.xy)>=cover)discard;
 }
 ENDCG
 Pass {Cull Off
    CGPROGRAM
    #pragma target 3.0
    #pragma vertex vert
    #pragma fragment frag
    #include "UpperSky.cginc"
    #include "Loam.cginc"
    sampler2D _ForestLitter,_TrunkColor,_TrunkMask;
    struct io {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float4 c:COLOR;float kind:TEXCOORD1;float3 n:TEXCOORD2;float3 detail:TEXCOORD3;};
    io vert(appdata_full v){
        io o;o.p=glide(v);o.pos=mul(UNITY_MATRIX_VP,float4(o.p,1));
        o.detail=float3(v.texcoord1.xy,v.texcoord.y);
        o.c=v.color;o.kind=v.texcoord.x;o.n=UnityObjectToWorldNormal(v.normal);return o;
    }
    float fleck(float2 p){
        float3 q=frac(p.xyx*.1031);
        q+=dot(q,q.yzx+33.33);
        return frac((q.x+q.y)*q.z);
    }
    float grain(float2 p){
        float2 a=floor(p),b=frac(p);b=b*b*(3-2*b);
        return lerp(lerp(fleck(a),fleck(a+float2(1,0)),b.x),
                    lerp(fleck(a+float2(0,1)),fleck(a+1),b.x),b.y);
    }
    float4 frag(io i):SV_Target{
        visible(i.p,i.pos);
        if(abs(i.kind-2)<.3)ClearCanopy(i.p,i.pos.xy);
        float3 island=i.p-unity_ObjectToWorld._m03_m13_m23;
        float3 local=island-float3(0,0,5.*(1.-_Harbor.y));
        float radius=length(local.xz);
        float age=station(_Ages);
        float wake=station(_Lift);
        float3 ray=i.p-_WorldSpaceCameraPos;
        float d=length(ray);
        ray/=max(d,.01);
        float3 n=normalize(i.n+.00001);
        if(dot(ray,n)>0)n=-n;
        float wrap=saturate(dot(n,Morning)*.57+.43);
        float2 q=i.p.xz+i.p.y*float2(.45,.8);
        float shade=grain(q*.33)*.61+grain(q*2.8)*.24+grain(q*11)*.15;
        float sun=smoothstep(.43,.59,wrap);
        float3 c=i.c.rgb*lerp(float3(.46,.53,.76),float3(1.22,1.1,.91),.41*sun+.59*wrap);
        float rim=pow(saturate(1.+dot(ray,n)),3.);
        float halo=saturate(dot(ray,Morning));
        float3 porcelain=lerp(_Lantern.rgb,float3(1.,.76,.38),halo*.39);
        if(i.kind<.5){
            float patch=smoothstep(.29,.71,shade);
            c*=lerp(float3(.41,.68,.77),float3(1.29,1.18,.79),patch);
            c+=float3(.14,.11,.024)*smoothstep(.68,.76,shade);
        }else c*=.85+.31*shade;
        c+=rim*float3(.15,.15,.12)*(.84+.49*halo);
        if(abs(i.kind-3)<.25){
            if(abs(i.detail.z)<.5)c=i.c.rgb*(1.22+.19*sin(_T*2+i.p.y))+.045;
            else c=i.c.rgb*(.73+.33*wrap+.14*shade)+float3(.081,.053,.019);
        }
        if(i.kind<.5){
            float3 litter=tex2D(_ForestLitter,i.p.xz*.23).rgb;
            c*=.79+.4*litter.r;
            c=SoilFinish(c,i.p,n,Morning,1,i.detail.xy,d,float3(.31,.24,.17));
        }else if(i.kind<1.5){
            float2 plane=abs(n.y)>.62?i.p.xz:(abs(n.x)>abs(n.z)?i.p.zy:i.p.xy);
            float stain=tex2D(_TrunkMask,plane*.15).b;
            float4 grit=tex2D(_Loam,plane*.55);
            float wear=saturate(grit.b*.64+stain*.81);
            float3 slate=lerp(c*float3(.58,.69,.71),c*1.1,wear);
            c=slate*(.93+.27*grit.a+.17*dot(grit.rg-.5,Morning.xz))*ShadeAtFeet(i.p);
        }
        if(i.detail.z<-.5){
            float u=abs(i.detail.x-.5);
            float rib=1-smoothstep(.02,.072,u);
            c*=.78+.29*i.detail.y+.14*rib*(1-smoothstep(1,6,d));
            c+=i.c.rgb*.21*pow(saturate(dot(ray,Morning)),3);
        }
        if(abs(i.kind-5)<.25){
            float3 barkX=tex2D(_TrunkColor,i.p.zy*float2(.38,.19)).rgb;
            float3 barkZ=tex2D(_TrunkColor,i.p.xy*float2(.38,.19)).rgb;
            float3 bark=lerp(barkZ,barkX,smoothstep(.35,.79,abs(n.x)));
            float foot=1-smoothstep(.24,1.87,i.p.y-unity_ObjectToWorld._m13);
            c=lerp(c,bark*float3(.84,.59,.66)*(.62+.68*wrap),.66);
            c=lerp(c,c*float3(.58,.98,.71),foot*shade);
        }
        if(abs(i.kind-4)<.25){
            float falls=grain(float2((q.x+q.y-i.p.y*1.25)*6,i.p.y*.83+_T*6));
            c=lerp(float3(.14,.68,.86),float3(.97,1,1),smoothstep(.29,.76,falls));
        }
        // Ledge strata, gilded fittings, pennants, lanterns and enamel.
        // Keep their material response separate from stone and meadow.
        if(abs(i.kind-6.)<.25){
            float level=i.p.y*.62+shade*.46+i.p.x*.047+i.p.z*.052;
            float flake=smoothstep(.91,.99,.5+.5*cos(level*6.2832));
            float sky=smoothstep(-_Harbor.z*.77,-2.,island.y);
            c=i.c.rgb*(.38+.46*wrap+.16*shade+.25*sky);
            c+=porcelain*(.084*flake+.17*rim);
            c=lerp(c,float3(.35,.49,.72),(.25-.18*sky)*(1.-sun));
        }
        if(abs(i.kind-7.)<.25){
            float3 h=normalize(Morning-ray+.0001);
            float highlight=pow(saturate(dot(n,h)),26.);
            float band=abs(dot(reflect(ray,n),float3(.23,.88,.4)));
            c=i.c.rgb*(.77+.29*wrap+.26*band);
            c+=float3(1.,.73,.4)*(.64*highlight+.17*rim+.045*wake);
        }
        if(abs(i.kind-8.)<.25){
            float weave=sin(i.p.y*10.+shade+2.*_T);
            c=i.c.rgb*(.86+.19*wrap+.15*weave)+.17*rim*porcelain;
        }
        if(abs(i.kind-9.)<.25){
            c=i.c.rgb*(1.02+.11*sin(i.p.y*1.3+_T*2.4)+.44*wake);
            c+=.25*rim*porcelain+.1*sun;
        }
        if(abs(i.kind-10.)<.25){
            c=i.c.rgb*(.75+.33*sun)+porcelain*(.11+.19*rim+.37*wake);
        }
        if(abs(i.kind-11.)<.25){
            float flow=grain(float2(i.detail.x*16.,i.detail.y*1.3+_T*3.5));
            float white=smoothstep(.58,.84,flow+.15*sin(i.detail.x*77.));
            c=lerp(i.c.rgb*(.69+.36*shade),float3(.87,.99,1.),white+.17*rim);
        }
        if(abs(i.kind-13.)<.25){
            c=i.c.rgb*(.78+.35*wrap+.08*shade)+float3(1.,.62,.36)*(.14*rim+.16*wake+.05*halo);
        }
        // Skylight is occluded differently under a roof, a canopy or a bowl.
        // These small local pools stay attached when the sky wraps.
        if(_Harbor.y<.5 && island.y>-.67 && island.y<4.7){
            float low=1.-smoothstep(.29,4.7,island.y);
            float cover=0.;
            if(_Harbor.x<.5){
                float2 foot=local.xz+float2(1.86,3.56);
                cover=(1.-smoothstep(5.17,8.36,length(foot)))*.55;
            }else if(_Harbor.x<1.5){
                float dapples=grain(local.xz*.52+float2(.12*_T,.04*_T));
                cover=smoothstep(3.2,8.1,radius)*(1.-smoothstep(13.,19.,radius))*(.19+.39*dapples);
            }else if(_Harbor.x<2.5){
                cover=.72*(1.-smoothstep(3.24,4.32,radius));
            }else cover=.4*(1.-smoothstep(1.,4.4,length(local.xz+float2(1.9,4.8))));
            float skirt=1.-smoothstep(5.38,6.69,radius);
            float under=1.-smoothstep(.031,.091,island.y);
            c*=1.-(cover*low+.36*under*skirt);
            float bounce=1.-smoothstep(.37,5.89,radius);
            c+=_Lantern.rgb*low*bounce*(.15+.31*wake);
            if(abs(i.kind-1.)<.25 && radius<5.35 && island.y<.2){
                float gloss=pow(saturate(dot(reflect(ray,n),Morning)),19.);
                c+=(.11+.29*gloss)*porcelain;
                c*=ShadeAtFeet(i.p);
            }
        }
        float ring=radius-age*9.;
        c+=porcelain*.62*smoothstep(0.,.17,age)*exp(-ring*ring*.73-age*.45);
        return float4(lerp(c,ClearAir(ray),smoothstep(68,348,d)*.92),1);
    }
    ENDCG
 }
 Pass {Tags {"LightMode"="ShadowCaster"} Cull Off ZWrite On
    CGPROGRAM
    #pragma target 3.0
    #pragma vertex vert
    #pragma fragment frag
    struct io{float4 pos:SV_POSITION;float3 p:TEXCOORD0;};
    io vert(appdata_full v){
        io o;o.p=glide(v);o.pos=mul(UNITY_MATRIX_VP,float4(o.p,1));return o;
    }
    float4 frag(io i):SV_Target{visible(i.p,i.pos);return 0;}
    ENDCG
 }
 } }
