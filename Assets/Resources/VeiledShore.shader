Shader "Kongling/VeiledShore" {
 SubShader {
    Tags {"Queue"="Geometry" "RenderType"="Opaque"}
    CGINCLUDE
    #include "UnityCG.cginc"
    #include "BranchWake.cginc"
    #include "SilkPaint.cginc"
    float _T;
    sampler2D _WillowSprigs;
    float2 WillowLeaf(float2 uv){
        float3 s=tex2D(_WillowSprigs,uv).rgb;
        clip(s.b-.336);
        return s.rg/max(.336,s.b);
    }
    // The cove has its original light and ship-free lagoon. Other materials
    // carry a fixed island identity even when viewed from a different shore.
    float4 _ShoreOrigin;
    float3 _ShoreSun,_ShoreLamp,_ShoreHue,_ShoreMist;
    float3 drift(float3 p,float2 info,float3 basePoint){
        float kind=info.x;
        bool stem=abs(info.y)>.5 && kind<8.5;
        float flex=stem?saturate(abs(info.y)-1):1;
        if(abs(kind-3)<.15 && info.y>3.5)flex=saturate(info.y-4);
        float a=p.x*.37+p.z*.243+_T*1.13;
        if(stem || abs(kind-3)<.15)p.xz+=flex*float2(.092,.038)*(sin(a)+.44*sin(p.y*.81+a*1.79));
        else if(abs(kind-8)<.2)p.z+=.063*sin(a+p.y*1.6);
        if(kind>8.5)p.y+=.027*sin(a+p.z);
        if(abs(_ShoreOrigin.w-1.)<.25){
            if(abs(kind-7.)<.25){
                // A continuous sheet over the lip, with narrow channels
                // separating and joining as they descend.
                float t=p.x*3.67+_T*2.91+p.y*.71;
                p.x+=.014*sin(t)+.021*sin(.53*t+1.22*p.z);
                p.z+=.034*sin(1.43*t+p.y*.71);
                float3 world=mul(unity_ObjectToWorld,float4(p,1)).xyz;
                float3 response=PlantContact(world);
                p.xz+=response.xy*float2(.169,.114);
            }
            if(abs(kind-11.)<.25){
                // Uniform acceleration along a short ballistic arc. The
                // entire droplet uses the same seed, including both poles.
                float s=info.y*2.399963;
                float travel=frac(_T*(1.91+.73*sin(s))+info.y*.619);
                float height=.184+.415*(.5+.5*cos(s*3.12));
                p.y+=height*(4.*travel*(1.-travel))-.102;
                p.xz+=float2(.372*cos(s),-.61-.26*sin(s))*travel;
            }
        }
        if(abs(kind-10)<.25)p+=float3(.42*cos(a),.38*sin(a+p.z),.25*sin(a*1.03));
        if(stem || abs(kind-3)<.15 || abs(kind-8)<.2 || abs(kind-9)<.2){
            float3 world=mul(unity_ObjectToWorld,float4(p,1)).xyz;
            float3 offset=PartLeaves(world,BranchRoot(basePoint))-world;
            if(kind>8.5)offset*=float3(.41,-.18,.41);
            p+=mul((float3x3)unity_WorldToObject,offset)*flex;
            // In the cove the petals and stems belong to the fixed bank.
            // Keep the narrow walk under the vault clear in both passes.
            UNITY_BRANCH if(stem && _CacheFoot.w>0. && _CacheAxis.w>0.){
                float3 d=world-_CacheFoot.xyz;
                float z=dot(d.xz,_CacheAxis.xz);
                float x=dot(d.xz,_CacheAxis.zx*float2(1,-1));
                float center=1.-smoothstep(1.22,2.19,abs(x));
                float path=smoothstep(-2.7,-.86,z)*(1.-smoothstep(_CacheAxis.w,_CacheAxis.w+1.46,z));
                p.y-=2.43*_CacheFoot.w*center*path*(1.-smoothstep(1.94,3.01,abs(d.y-z*_CacheAxis.y)));
            }
        }
        return p;
    }
    ENDCG
    Pass {
        Tags {"LightMode"="ForwardBase"} Cull Off
        CGPROGRAM
        #pragma target 3.0
        #pragma vertex vert
        #pragma fragment frag
        #pragma multi_compile_fwdbase
        #include "AutoLight.cginc"
        #include "WindTrack.cginc"
        #include "Loam.cginc"
        #include "LeafPaint.cginc"
        sampler2D _ForestLitter;
        struct io {
            float4 pos:SV_POSITION;
            float3 p:TEXCOORD0;
            float3 n:TEXCOORD1;
            float kind:TEXCOORD2;
            float4 c:COLOR;
            SHADOW_COORDS(3)
            float2 bed:TEXCOORD4;
            float leaf:TEXCOORD5;
        };
        io vert(appdata_full v){
            io o;
            o.kind=v.texcoord.x;o.bed=v.texcoord1.xy;
            o.leaf=v.texcoord.y;
            v.vertex.xyz=drift(v.vertex.xyz,v.texcoord.xy,v.texcoord2.xyz);
            o.p=mul(unity_ObjectToWorld,v.vertex).xyz;
            o.pos=mul(UNITY_MATRIX_VP,float4(o.p,1));
            o.c=v.color;o.n=UnityObjectToWorldNormal(v.normal);
            TRANSFER_SHADOW(o);
            return o;
        }
        float dust(float2 p){
            float3 b=frac(p.xyx*.1031);
            b+=dot(b,b.yzx+33.33);
            return frac((b.x+b.y)*b.z);
        }
        float brush(float2 p){
            float2 q=floor(p),v=frac(p);v=v*v*(3-2*v);
            return lerp(lerp(dust(q),dust(q+float2(1,0)),v.x),
                        lerp(dust(q+float2(0,1)),dust(q+1),v.x),v.y);
        }
        #include "FallWash.cginc"
        float4 frag(io i):SV_Target{
            bool garden=_ShoreOrigin.w>.5;
            float3 p=i.p-(garden?_ShoreOrigin.xyz:unity_ObjectToWorld._m03_m13_m23);
            float3 v=_WorldSpaceCameraPos-i.p;
            float d=length(v);
            v/=max(.01,d);
            float3 n=normalize(i.n+.0001);
            if(dot(v,n)<0)n=-n;
            float k=i.kind;
            float2 sprig=0;
            bool willow=abs(k-3)<.15 && i.leaf>3.5;
            UNITY_BRANCH if(willow)sprig=WillowLeaf(i.bed);
            if(abs(k-3)<.15 || (abs(i.leaf)>.5 && k<8.5))ClearCanopy(i.p,i.pos.xy);
            float3 sun=garden?_ShoreSun:normalize(float3(.61,1,-.44));
            float2 q=p.xz+float2(.43,.82)*p.y;
            float broad=brush(q*.41),fleck=brush(q*2.73),grain=brush(q*11);
            float mottled=broad*.5+fleck*.32+grain*.18;
            float3 c=i.c.rgb;
            float stoneWet=0;
            if(k<1.5){
                float stratum=brush(float2(p.x*.26+p.z*.36,p.y*2.31+mottled*.87));
                float moss=smoothstep(.25,.77,n.y*.52+mottled*.78-.23);
                float3 rock=lerp(float3(.118,.19,.225),float3(.48,.52,.49),stratum);
                float grass=k<.5?smoothstep(.52,.91,n.y+fleck*.16):moss*.72;
                rock*=.74+.38*grain+.23*stratum;
                c=lerp(rock,k<.5?c:float3(.27,.44,.23),grass);
                c*=.62+.81*mottled;
                if(k<.5)c=lerp(c,float3(.19,.34,.32),.63*(1-smoothstep(-.04,.85,p.y)));
            }
            float3 uv=i.p*.73,dx=ddx(uv),dy=ddy(uv);
            UNITY_BRANCH if(((garden && k<1.5) || abs(k-1)<.2) && d<32){
                // The three projections keep the grain on a vertical bank
                // as sharp as on the top. Apply relief only along the surface.
                float3 w=n*n;w*=w;w/=max(.001,w.x+w.y+w.z);
                float4 x=tex2Dgrad(_Loam,uv.yz,dx.yz,dy.yz);
                float4 y=tex2Dgrad(_Loam,uv.xz,dx.xz,dy.xz);
                float4 z=tex2Dgrad(_Loam,uv.xy,dx.xy,dy.xy);
                float3 relief=w.x*float3(0,x.rg-.5)+w.y*float3(y.r-.5,0,y.g-.5)+w.z*float3(z.rg-.5,0);
                float4 chips=x*w.x+y*w.y+z*w.z;
                float strength=1-smoothstep(12,32,d);
                n=normalize(n+(relief-n*dot(n,relief))*strength*1.35);
                stoneWet=strength*(1-smoothstep(.035,.39,p.y+.16*(mottled-.5)));
                c*=1+strength*((chips.b-.5)*1.31+.24*chips.a)-.19*stoneWet;
            }
            if(abs(k-2)<.2||abs(k-5)<.2){
                float split=brush(float2((p.x+p.z)*8.4,p.y*.39)+broad*2);
                c*=.51+.42*mottled+.51*split;
            }
            if(abs(k-3)<.2)c=SilkLeaf(c)*(.638+.632*mottled);
            if(willow){
                c*=.559+.841*sprig.r+.22*(sprig.g-.44);
                c=lerp(c,c*float3(1.29,1.079,.84),smoothstep(.57,.91,sprig.g));
            }
            float2 s=p.xz-p.y*sun.xz/sun.y;
            float canopy=brush(s*.138+float2(.034*_T,0))*.72+brush(s*.56)*.28;
            float shaft=smoothstep(.34,.73,canopy);
            float light=saturate(.31+.71*dot(n,sun));
            float shadow=SHADOW_ATTENUATION(i);
            float rim=pow(1-saturate(dot(v,n)),4);
            float glow=exp(-length(garden?i.p-_ShoreLamp:p-float3(0,12.85,25))*.38);
            float3 fill=garden?lerp(float3(.424,.482,.516),_ShoreMist,.21):float3(.397,.469,.501);
            float3 key=garden?lerp(float3(.99,1,.78),_ShoreHue,.48):float3(1.04,1,.67);
            c*=fill+key*light*(.36+.64*shaft)*(.24+.76*shadow);
            if(stoneWet>0)c+=stoneWet*(.17*key*shadow*pow(saturate(dot(n,normalize(sun+v))),62)
                                        +float3(.046,.09,.12)*rim);
            c+=float3(.127,.149,.124)*rim+(garden?_ShoreHue*.441:float3(.89,.596,.244))*glow;
            if(abs(k-8)<.2)c+=_ShoreHue*(.11+.24*rim+.084*grain);
            if(garden && abs(k-3)<.2)c+=i.c.rgb*(.12+.24*saturate(dot(-v,sun)))*shadow;
            if(abs(k-3)<.2)c+=i.c.rgb*.176*shaft;
            if(willow)c+=i.c.rgb*(.105+.24*sprig.r)*saturate(-dot(n,sun))*shadow;
            if(abs(k-9)<.2 && i.leaf>=0)c=LilyDetail(c,i.bed,n,v,sun,shadow);
            if(i.leaf<-.5){
                float u=abs(i.bed.x-.5);
                float mid=1-smoothstep(.008,.039,u);
                float veins=pow(saturate(cos((i.bed.y-.29*u)*92)),8);
                float edge=smoothstep(.37,.5,u);
                float back=pow(saturate(dot(-v,sun)),3);
                float detail=1-smoothstep(1.4,8,d);
                c*=.721+.301*i.bed.y+detail*(.271*mid+.117*edge+.082*veins);
                c*=.923+.101*smoothstep(.19,.812,mottled+i.bed.y*.094);
                c+=i.c.rgb*float3(.86,.72,.22)*(.12+.38*back)*shadow;
            }
            if(abs(k-4)<.2){
                c=i.c.rgb*(1.28+.16*sin(_T*2+p.y))+.049;
                if(garden)c=FoldedSilk(i.bed,i.c.rgb,grain,rim,d,_T*2+p.y);
            }
            if(abs(k-10)<.2)c=SilkDye(i.c.rgb)*(1.167+.436*sin(_T*1.81+p.x));
            if(abs(_ShoreOrigin.w-1.)<.25 && k>10.5){
                float3 foam=lerp(float3(.42,.671,.645),float3(.933,.886,.713),light);
                c=lerp(foam,i.c.rgb,.42)*(.729+.236*shaft);
                if(k>11.5)clip(brush(p.xz*24.71-_T*.63)+.21*i.bed.x-.325);
            }
            if(abs(k-6)<.2)c+=float3(.27,.135,.036)*(.71+rim);
            if(abs(k-7)<.2 && abs(_ShoreOrigin.w-1.)<.25){
                c=FallingSilk(p,i.bed,i.c.rgb,shadow,shaft,d);
            }else if(abs(k-7)<.2){
                float f=brush(float2(p.z*5+p.x*(garden?4.2:.42),p.y*.31+_T*3));
                c=lerp(float3(.11,.55,.63),float3(.82,1,.95),smoothstep(.27,.86,f));
                if(garden){
                    float f2=brush(float2(p.x*1.21,p.y*.65+_T*2.37));
                    c=lerp(float3(.062,.35,.41),c,.35+.42*f2);
                    c+=float3(.28,.52,.57)*(1-smoothstep(0,.65,p.y));
                }
                clip(p.y+34+5*fleck);
            }
            if(!garden && k<.5){
                float3 litter=tex2D(_ForestLitter,i.p.xz*.224).rgb;
                float meadow=smoothstep(.39,.65,mottled+(.5-litter.r)*.34);
                // Shell sand gathers along the basin. A scalloped line
                // of sea purslane follows it up the chalk slopes.
                float rimDistance=length(p.xz);
                float sand=1-smoothstep(11.7,19.,rimDistance+2.6*(broad-.5)+2.*p.y);
                float3 turf=lerp(float3(.13,.437,.369),float3(.429,.739,.433),meadow);
                turf=lerp(turf,float3(.94,.849,.59),max(sand,.28*litter.g));
                turf*=fill+key*light*(.27+.63*shaft)*(.36+.64*shadow);
                c=lerp(c,turf,smoothstep(.46,.87,n.y)*.94);
                c*=.47+.99*litter.r;
                c=SoilFinish(c,i.p,n,sun,shadow,i.bed,d,float3(.39,.285,.17));
                c=lerp(c,c*float3(.54,.95,1.13),1-smoothstep(-.3,.16,p.y));
                if(n.y>.52)c=WindTrackLight(c,i.p,mottled);
            }else if(k<2.5 || abs(k-5)<.2)c*=ShadeAtFeet(i.p);
            float mist=1-exp(-max(0,d-12)*.0064);
            float3 air;
            if(!garden)air=lerp(float3(.44,.842,.797),float3(.627,.815,.887),smoothstep(47,193,d));
            else air=lerp(_ShoreMist,float3(.48,.602,.604),smoothstep(43,200,d));
            c=lerp(c,air,mist);
            c+=float3(.156,.131,.071)*shaft*smoothstep(5,48,d)*(1-mist);
            return float4(c,1);
        }
        ENDCG
    }
    Pass {
        Tags {"LightMode"="ShadowCaster"} Cull Off
        CGPROGRAM
        #pragma target 3.0
        #pragma multi_compile_shadowcaster
        #pragma vertex vert
        #pragma fragment frag
        struct io{V2F_SHADOW_CASTER;float3 chart:TEXCOORD2;};
        io vert(appdata_full v){
            io o;
            v.vertex.xyz=drift(v.vertex.xyz,v.texcoord.xy,v.texcoord2.xyz);
            o.chart=float3(v.texcoord1.xy,abs(v.texcoord.x-3)<.15?v.texcoord.y:0);
            TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
            return o;
        }
        float4 frag(io i):SV_Target{
            UNITY_BRANCH if(i.chart.z>3.5)WillowLeaf(i.chart.xy);
            SHADOW_CASTER_FRAGMENT(i)
        }
        ENDCG
    }
 }
}
