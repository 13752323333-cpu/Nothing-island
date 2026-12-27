Shader "Kongling/ForestFriends" {
 SubShader {
    Tags {"Queue"="Geometry+9" "RenderType"="Opaque" "DisableBatching"="True"}
    CGINCLUDE
    #include "UnityCG.cginc"
    float4 _Creature; // local clock, jump, proximity, species
    float2 turn(float2 v,float a){
        float s,c;sincos(a,s,c);
        return float2(c*v.x-s*v.y,s*v.x+c*v.y);
    }
    void articulate(inout appdata_full v){
        float t=_Creature.x,jump=_Creature.y,alert=_Creature.z,kind=_Creature.w;
        float part=v.texcoord.y,pivot=v.texcoord1.y;
        float3 p=v.vertex.xyz;
        float side=p.x<0?-1:1;
        float blink=1-smoothstep(.021,.105,abs(frac(.312*t+.39)-.5)*3.205);
        if(part==1){
            if(v.texcoord.x==7)pivot=kind<.5?.397:kind<1.5?.353:.082;
            p.y=lerp(p.y,pivot,.94*blink);
        }
        if(kind<.5){
            // Inflate just the throat. Feet stay planted until take-off.
            float breath=.5+.5*sin(t*4.26);
            if(part==2){
                p.y+=.014*breath*smoothstep(.02,.19,p.y);
                p.z+=.032*breath*(1-jump)*smoothstep(.079,.26,p.z);
            }else if(part==3){
                float bend=jump*saturate(.49-2.42*p.z)*(.39+.61*(1-smoothstep(.064,.24,p.y)));
                p.z-=bend*.31;p.y-=bend*.063;p.x*=1-.32*bend;
            }else if(part==4){
                float lift=jump*(1-smoothstep(.05,.21,p.y));
                p.z+=lift*.109;p.y+=lift*.044;
            }else if(part==5){
                float tip=saturate((p.y-.41)*5.4);
                p.x+=tip*(.026*sin(4*t)+.052*jump);p.z-=.084*tip*jump;
            }
            p.y+=smoothstep(.061,.39,p.y)*(.012*breath+.031*jump);
            p.z+=.024*jump*smoothstep(.14,.29,p.y);
        }else if(kind<1.5){
            float stride=t*10.4;
            if(part==6){
                float weight=1-smoothstep(.06,.218,p.y);
                p.z+=weight*sin(stride)*pivot*.069;
                p.y+=weight*max(0.,cos(stride)*pivot)*.051;
            }else if(part==7){
                float flick=pow(saturate(sin(2.45*t+side*.7)),14);
                p.z+=(.017*flick-.056*alert)*smoothstep(.425,.57,p.y);
            }else if(part==8){
                float raise=alert*smoothstep(.27,.48,length((p-float3(0,.32,-.12))*float3(1,1,.82)));
                p+=raise*float3(.089*p.x,.047,.019);
            }else if(part==9){
                p.y+=.009*sin(17*t);
            }
            float face=smoothstep(.127,.556,p.z);
            p.y+=.011*sin(stride*2)*smoothstep(.071,.21,p.y)+face*(.013*cos(t*5.1)-.053*alert);
            p.z-=face*alert*.072;
            p.x+=face*.033*sin(t*3.79);
        }else if(kind<2.5){
            float crawl=sin(p.z*21-t*5.2);
            float reach=smoothstep(.188,.38,p.z);
            if(part==10){
                float tip=smoothstep(.398,.577,p.y);
                float wag=.053*sin(t*2.1+side*1.36);
                p.x+=tip*wag;p.z+=tip*(.023*sin(3.64*t+side)+.042*alert);
                p.y-=.119*alert*tip;
            }else if(part==11){
                float edge=1-smoothstep(.07,.164,p.y);
                p.y+=.006*edge*(1+crawl);p.x*=1+.062*edge*crawl;
            }
            // The head folds towards the opening while the shell stays rigid.
            if(part!=12){
                p.x+=reach*.026*sin(t*1.6);
                p.z+=reach*(.019*sin(3*t)-.089*alert);
                p.y-=.072*alert*reach*smoothstep(.09,.29,p.y);
            }
        }else{
            float glide=.18+.82*smoothstep(-.72,.1,sin(t*1.91));
            if(part==13){
                float span=saturate((abs(p.x)-.072)*1.07);
                float wave=sin(t*11.83-span*1.12+p.z*.94);
                float flap=side*(glide*wave*.86+.144);
                float2 shoulder=float2(side*.066,.024);
                p.xy=shoulder+turn(p.xy-shoulder,flap);
                v.normal.xy=turn(v.normal.xy,flap);
                p.z-=.072*span*abs(wave);
            }else if(part==14){
                float fork=smoothstep(.31,1.03,-p.z);
                p.y+=fork*.075*sin(t*5.42);p.x*=1+.18*fork*sin(t*2.15);
            }
        }
        v.vertex.xyz=p;
    }
    ENDCG
    Pass {
        Tags {"LightMode"="ForwardBase"}
        Cull Off
        CGPROGRAM
        #pragma target 3.0
        #pragma vertex vert
        #pragma fragment frag
        #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
        #include "AutoLight.cginc"
        #include "IslandAir.cginc"
        #include "CreatureEye.cginc"
        struct io{
            float4 pos:SV_POSITION;
            float3 p:TEXCOORD0;
            float3 n:TEXCOORD1;
            float3 rest:TEXCOORD2;
            float3 uv:TEXCOORD3;
            float3 c:COLOR;
            SHADOW_COORDS(4)
        };
        io vert(appdata_full v){
            io o;o.rest=v.vertex.xyz;
            articulate(v);
            o.pos=UnityObjectToClipPos(v.vertex);
            o.p=mul(unity_ObjectToWorld,v.vertex).xyz;
            o.n=UnityObjectToWorldNormal(v.normal);o.uv=float3(v.texcoord.x,v.texcoord1.xy);
            o.c=v.color.rgb;
            TRANSFER_SHADOW(o);
            return o;
        }
        float freckles(float3 p){
            float3 k=frac(floor(p)*float3(.1427,.1931,.0861));
            k+=dot(k,k.yxz+19.19);
            return frac((k.x+k.z)*k.y);
        }
        float4 frag(io i):SV_Target{
            float3 n=normalize(i.n+.00001);
            float3 eye=_WorldSpaceCameraPos-i.p;
            float d=length(eye);eye/=max(.001,d);
            if(dot(n,eye)<0)n=-n;
            float3 L=normalize(_IslandSun+float3(-.31,1,.55));
            float3 halfVec=normalize(eye+L);
            float facing=saturate(dot(n,eye));
            float back=pow(1-facing,3);
            float soft=saturate(.55+.45*dot(L,n));
            float shine=saturate(dot(n,halfVec));
            float k=i.uv.x;
            float3 color=SilkCoat(i.c);
            float detail=1-smoothstep(1.7,6,d);
            float rough=.03;
            if(k<.5 || abs(k-2)<.25){
                // Fine directional guard hairs and warm-tipped barbs.
                float3 p=i.rest*float3(592,460,101);
                float nap=freckles(p+float3(0,1.4*p.z,0))-.5;
                float fine=1-smoothstep(.76,2.41,d);
                color*=1+fine*(nap*.067+.011*sin(p.y*1.05+p.x*.348+sin(p.z)*2.32+nap*6));
            }else if(abs(k-1)<.25){
                float3 p=i.rest*63;
                float bead=smoothstep(.94,.99,freckles(p));
                float speck=1-smoothstep(.08,.34,length(frac(p)-.5));
                color=lerp(color,color*float3(.61,.79,.62),detail*bead*speck);
                rough=.184;
            }else if(abs(k-5)<.25){
                float rad=length(i.rest.yz-float2(.376,-.092));
                float angle=atan2(i.rest.y-.376,i.rest.z+.092);
                float flute=sin(38*angle+97*rad)+.33*sin(113*angle+13*rad);
                color*=1+.057*flute*detail;rough=.29;
            }
            float shadow=SHADOW_ATTENUATION(i);
            float ao=_Creature.w>2.5?1:lerp(.66,1,smoothstep(0,.184,i.rest.y));
            float3 c=color*(lerp(float3(.46,.44,.54),float3(1.13,1.07,.94),soft)*.88
                +float3(.039,.061,.067)+.062*float3(.9,1,.92)*max(0,-n.y));
            c*=ao*(.79+.21*shadow);
            c+=back*(.13+.12*soft)*float3(.87,1,.91);
            c+=rough*(.31*pow(shine,12)+.525*pow(shine,69))*float3(.96,1,.95);
            if(abs(k-3)<.25){
                c=color*(.61+.63*soft)+float3(.047,.078,.094)*(.41+.59*n.y);
                c+=.311*pow(shine,111)+.124*back;
            }
            if(_Creature.w>.5 && _Creature.w<1.5)c*=float3(1.095,1.016,.947);
            if(abs(k-4)<.25)c=color*1.2;
            if(k>6.5)c=creatureEye(i.uv.yz,color,facing,_Creature.w<.5?1.:0.);
            return float4(IslandAir(FlightAir(c,i.p,d),i.p,d),1);
        }
        ENDCG
    }
    Pass {
        Tags {"LightMode"="ShadowCaster"}
        Cull Off ZWrite On
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #pragma target 3.0
        #pragma multi_compile_shadowcaster
        struct shadowData { V2F_SHADOW_CASTER; };
        shadowData vert(appdata_full v){
            shadowData o;
            articulate(v);
            TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
            return o;
        }
        float4 frag(shadowData i):SV_Target{SHADOW_CASTER_FRAGMENT(i)}
        ENDCG
    }
 }
}
