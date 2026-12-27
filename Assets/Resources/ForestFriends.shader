Shader "Kongling/ForestFriends" {
 SubShader {
    Tags {"Queue"="Geometry+9" "RenderType"="Opaque" "DisableBatching"="True"}
    CGINCLUDE
    #include "UnityCG.cginc"
    float4 _Habit;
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
        blink=max(blink,_Habit.x);
        alert=max(alert,_Habit.w);
        if(part==1){
            if(v.texcoord.x==7)pivot=kind<.5?.363:kind<1.5?.401:.035;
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
            }
            p.y+=smoothstep(.061,.39,p.y)*(.012*breath+.031*jump);
            p.z+=.024*jump*smoothstep(.14,.29,p.y);
        }else if(kind<1.5){
            float stride=t*10.4;
            if(part==6){
                float weight=(1-smoothstep(.06,.218,p.y))*(1.-max(_Habit.x,_Habit.y));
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
            float reach=smoothstep(.179,.427,p.z);
            if(part==10){
                float tip=smoothstep(.201,.372,p.y);
                float wag=.053*sin(t*2.1+side*1.36);
                p.x+=tip*wag;p.z+=tip*(.023*sin(3.64*t+side)+.042*alert);
                p.y-=.141*alert*tip;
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
        }else if(kind<3.5){
            float glide=(.18+.82*smoothstep(-.72,.1,sin(t*1.91)))*(1.-.96*_Habit.x);
            if(part==13){
                float span=saturate((abs(p.x)-.072)*1.07);
                float wave=sin(t*11.83-span*1.12+p.z*.94);
                float flap=side*(glide*wave*.86+.144);
                float2 shoulder=float2(side*.066,.024);
                p.xy=shoulder+turn(p.xy-shoulder,flap);
                v.normal.xy=turn(v.normal.xy,flap);
                p.z-=.072*span*abs(wave);
            }else if(part==14){
                float fork=smoothstep(.241,.538,-p.z);
                p.y+=fork*.047*sin(t*5.42);p.x*=1+.18*fork*sin(t*2.15);
            }
        }else{
            float fly=jump*(1.-max(_Habit.x,_Habit.y));
            if(part==15 || part==16){
                side=pivot;
                float2 root=float2(side*.083,.143);
                float a=side*fly*(part==15?.716:1.623);
                p.xz=root+turn(p.xz-root,a);
                v.normal.xz=turn(v.normal.xz,a);
                float stroke=side*fly*(part==15?.613:.53*sin(t*62.1));
                float2 pivotXY=float2(side*.08,.047);
                p.xy=pivotXY+turn(p.xy-pivotXY,stroke);
                v.normal.xy=turn(v.normal.xy,stroke);
            }else if(part==17){
                float tip=smoothstep(.444,.728,p.z);
                p.x+=tip*.039*sin(t*7.36+side);
                p.y+=tip*.036*sin(t*6.21+side);
            }
        }
        if(kind<2.5 && any(_Habit)){
            float face=smoothstep(.031,.33,p.z);
            if(kind>1.5){
                if(part!=12){
                    p.z-=face*.218*_Habit.x;
                    p.y-=face*smoothstep(.014,.269,p.y)*(.11*_Habit.x+.089*_Habit.y);
                    p.y=max(.001,p.y);
                }
            }else{
                float bend=face*((kind<.5?.696:.489)*_Habit.y+.18*_Habit.x);
                if(part==3 || part==4 || part==6)bend=0.;
                float2 neck=float2(.186,.106);
                p.yz=neck+turn(p.yz-neck,bend);
                v.normal.yz=turn(v.normal.yz,bend);
                p.y=max(.001,p.y)*(1.-.247*_Habit.x-.071*_Habit.w);
                p.z-=face*.093*_Habit.x;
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
        float mottling(float3 p){
            float3 q=floor(p);
            float3 f=frac(p);
            f=f*f*(3.-2.*f);
            float2 uv=q.xy+q.z*float2(37,101);
            float2 z=float2(37,101);
            float a=lerp(lerp(freckles(float3(uv,0)),freckles(float3(uv+float2(1,0),0)),f.x),
                lerp(freckles(float3(uv+float2(0,1),0)),freckles(float3(uv+1,0)),f.x),f.y);
            uv+=z;
            float c=lerp(lerp(freckles(float3(uv,0)),freckles(float3(uv+float2(1,0),0)),f.x),
                lerp(freckles(float3(uv+float2(0,1),0)),freckles(float3(uv+1,0)),f.x),f.y);
            return lerp(a,c,f.z);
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
                float3 p=i.rest*float3(287,242,72);
                float nap=freckles(p+float3(0,-1.39*p.z,0))-.5;
                float fine=1-smoothstep(.94,2.88,length(fwidth(p.xy)));
                color*=1+fine*nap*.289+detail*(mottling(p*.29)-.5)*.229;
            }else if(abs(k-1)<.25){
                float3 p=i.rest;
                float pore=mottling(157*p);
                if(_Creature.w<.5){
                    float whorl=mottling(18*p)+.421*mottling(49*p)+.123*pore;
                    float patches=smoothstep(.79,.952,whorl);
                    float backMask=smoothstep(.15,.36,p.y)+.43*(1.-smoothstep(.19,.33,p.z));
                    color=lerp(color,color*float3(.446,.357,.383),patches*saturate(backMask));
                    color*=1.+.29*(pore-.5);
                    rough=.327;
                }else{
                    float scale=mottling(73*p+.7*pore);
                    color*=.807+.36*smoothstep(.23,.74,scale)+.145*(pore-.5);
                    color+=.171*smoothstep(.66,.82,scale)*smoothstep(.14,.26,p.y);
                    rough=.423;
                }
            }else if(abs(k-5)<.25){
                float rad=length(i.rest.yz-float2(.362,-.083));
                float angle=atan2(i.rest.y-.362,i.rest.z+.083);
                float mottles=mottling(i.rest*33)+.446*mottling(i.rest*78);
                float ridges=sin(108*angle+169*rad+2.1*mottles);
                float cracks=1.-smoothstep(.013,.124,abs(mottles-.88));
                color=lerp(color,float3(.767,.611,.397),detail*.251*cracks);
                color*=1+detail*(.05*ridges+.32*(mottles-.59));
                rough=.364;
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
            if(_Creature.w>3.5){
                if(abs(k-10.)<.1)c=lerp(c,float3(1.,.932,.29)*1.31,_Creature.z);
                if(abs(k-9.)<.1){
                    c*=.94+.073*freckles(i.rest*float3(161,129,41));
                    c+=.17*pow(shine,63.);
                }
            }else if(k>6.5)c=creatureEye(i.uv.yz,color,facing,_Creature.w<.5?1.:0.);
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
