Shader "Kongling/ShoreKin" {
    SubShader {
        Tags { "Queue"="Geometry+10" "RenderType"="Opaque" "DisableBatching"="True" }
        CGINCLUDE
        #include "UnityCG.cginc"
        #include "YieldingLeaves.cginc"
        float _WindTime,_Ease,_Sing,_Lift,_Study,_Hinge;
        float4 _Floor;
        float4 _Habit,_ChickA,_ChickB,_ChickC;
        // All moving parts use the same pose in the colour and shadow passes.
        float4 _Dancers;
        #include "CreatureEye.cginc"
        #include "SilkPaint.cginc"
        #include "Velvet.cginc"
        #include "WildCoat.cginc"
        // One vertex path for wild objects, the brass toys and their
        // casters. UV1 is either a local pivot or a pair of cell offsets.
        float3 ToyPose(float3 p, float tag, float2 pivot, inout float3 n){
            float t=_WindTime;
            float wake=smoothstep(.0,1.,_Ease);
            float angle=0.;
            if(tag<13.5){
                angle=(tag<11.5?1.:-1.)*1.5707963*wake;
            }else if(tag<14.5){
                angle=.043*sin(1.47*t+.2);
                p.y+=.032*sin(t*2.317)+wake*.114;
                p.x+=wake*.107*sin(t*1.19);
            }else if(tag<17.5){
                float i=tag-15.;
                float beat=frac(.22*t-i*.17);
                angle=sin(beat*23.)*(.024+.26*wake*exp(-5.6*beat));
            }else if(tag<18.5){
                float bud=sin(t*2.72+pivot.x*11.);
                p.y+=.057*wake*(1.+bud)-.183*(1.-wake);
                angle=.39*wake*bud;
            }else if(tag<19.5){
                p.xy+=_Dancers.xy*pivot;
            }else if(tag<20.5){
                float tail=smoothstep(.72,3.3,-pivot.x);
                p.y+=tail*sin(t*2.84+pivot.x*.71)*(.024+.109*wake);
            }else if(tag<21.5){
                angle=.17*t+wake*(1.257+.21*sin(t*1.36));
            }else if(tag<22.5){
                p.xy=pivot+(p.xy-pivot)*(.94+.11*sin(t*3.4-pivot.x*4.)+.08*wake);
            }else{
                if(tag<23.5)p.xy+=_Dancers.zw*pivot;
                else if(tag<24.5){
                    float rise=saturate((p.y-pivot.y)*1.95);
                    p.x+=rise*(.068*sin(8.*p.y-t*2.36)+.04*sin(pivot.x*8.+t));
                    p.y+=rise*.06*cos(t*2.03+pivot.x*3.);
                }else if(tag<26.5){
                    p.y+=.081*(p.x-pivot.x)*sin(t*1.89);
                }else if(tag<27.5){
                    float drop=frac(.469*t+pivot.x*3.16);
                    p.y-=1.54*pow(drop,6.);
                }else{
                    p.x+=.093*(pivot.y-p.y)*sin(2.21*t+p.z*2.+p.y);
                }
            }
            float si,co;
            sincos(angle,si,co);
            float2x2 turn=float2x2(co,-si,si,co);
            p.xy=pivot+mul(turn,p.xy-pivot);
            n.xy=mul(turn,n.xy);
            return p;
        }
        float3 ShorePose(float3 p,float k,float motion,float2 pivot,inout float3 n){
            float sway=sin(_WindTime*(1.1+_Ease)+p.y*2+p.z);
            if(k==2){
                p.x+=.059*sway*p.y;
                p.y-=.16*(1-_Ease)*saturate(p.y);
            }
            if(k==4){
                p.xz*=1+_Ease*.34+.066*sway+.36*_Study;
                p.y-=.76*_Study;
                p.y+=_Ease*_Ease*.74+.062*sin(4.7*p.x+_WindTime*1.27+p.z);
            }
            if(k>4.5 && k<7.5){
                float a=_WindTime;
                float ear=smoothstep(1.29,1.98,p.y);
                float twitch=pow(saturate(sin(a*1.36+p.x*2.7)),15);
                float side=p.x<0?-1:1;
                p.x+=side*ear*(.018*sway+.111*twitch);
                p.z+=ear*(.041*sway+.117*twitch);
                if(k>5.5){
                    float blink=1-smoothstep(.024,.135,abs(frac(a*.248)-.47)*4.03);
                    p.y=lerp(p.y,1.066,max(blink,_Habit.x)*.91);
                }
                p.y+=.016*sin(a*3.82)*smoothstep(.11,.85,p.y);
                p.z+=.025*sin(a*2.63)*smoothstep(.52,.97,p.y);
            }
            if(motion>.5 && motion<2.5){
                bool bell=motion>1.5;
                float y=bell?2.035:2.153;
                float angle=_Hinge;
                // This angle has already passed the two-player sweep.
                float2 along=p.xy-float2(0,y);
                float si=sin(angle),co=cos(angle);
                p.xy=float2(co*along.x-si*along.y,si*along.x+co*along.y+y);
                if(bell)p.x+=.041*sin(_WindTime*3.79+p.z)*smoothstep(.0,1.,1.4-p.y);
            }
            if(k>25.5 && p.y<.348){
                float floor=lerp(lerp(_Floor.x,_Floor.y,step(0,p.x)),
                                 lerp(_Floor.z,_Floor.w,step(0,p.x)),step(0,p.z));
                p.y+=floor*(1.-smoothstep(.017,.348,p.y));
            }
            if(abs(motion-3.)<.2){
                float bend=.047*sin(_WindTime*1.54+p.y-.6)*p.y;
                p.x+=bend*saturate(p.y);
                p.z-=.114*(1.-_Ease)*smoothstep(.04,1.82,p.y);
                p.y-=.084*(1.-_Ease)*smoothstep(.04,1.56,p.y);
            }
            if(motion>3.5){
                // Feather roots remain on the shoulder as the tips lift.
                float t=_WindTime;
                float chirp=saturate(_Sing);
                if(abs(motion-5.)<.2){
                    float s=p.x<0?-1.:1.;
                    float flap=.45+(.05+.5*sin(16.7*t+.48*p.z))*(1.-_Habit.x);
                    float reach=1.-smoothstep(-.79,.18,p.z);
                    float spread=(.089+.44*_Lift+.29*chirp)*(.21+.79*flap);
                    p.x+=s*reach*spread;
                    p.y+=reach*((flap-.42)*(.22+1.21*_Lift)+chirp*.23);
                }
                if(abs(motion-6.)<.2){
                    float end=smoothstep(.39,1.68,-p.z);
                    p.x+=.137*end*sin(4.13*t+p.z);
                    p.y+=end*(.106*sin(5.38*t+p.z)+.163*chirp);
                }
                if(abs(motion-7.)<.2){
                    float blink=1.-smoothstep(.02,.126,abs(frac(t*.293)-.43)*3.4);
                    p.y=lerp(p.y,1.057,.94*max(blink,_Habit.x));
                }
                if(motion>7.5){
                    float amount=motion>8.5?-.082:.031;
                    p.y+=amount*chirp*smoothstep(.584,.822,p.z);
                }
                float head=smoothstep(.68,.922,p.y);
                p.y+=head*(.028*sin(t*3.28)+chirp*.064);
                p.z+=head*(.022*sin(t*3.17)+chirp*.019);
                p.x+=head*.049*sin(t*1.66);
            }
            return p;
        }
        float3 GroundPose(float3 p,float k,float motion,float2 pivot,inout float3 n){
            float3 result=p;
            if(k<-.5){
                if(abs(motion-1.)<.2)p.y=lerp(p.y,1.555,_Habit.x*.91);
                if(abs(motion-13.)<.2)p.y=lerp(p.y,1.073,_Habit.x*.91);
                result=VelvetPose(p,motion,n);
            }
            else if(motion>9.5)result=ToyPose(p,motion,pivot,n);
            else result=ShorePose(p,k,motion,pivot,n);
            if(k<-.5 && motion<19.5 && any(_Habit)){
                bool deer=motion<9.5;
                float tuck=_Habit.x;
                bool feet=deer?(motion>3.5 && motion<7.5):motion>14.5;
                float shoulder=deer?1.09:.696;
                float2 hinge=deer?float2(1.06,.281):float2(.611,.23);
                float front=smoothstep(.01,.42,p.z)*smoothstep(shoulder-.33,shoulder+.31,p.y);
                if(feet || motion==3. || motion==11.)front=0.;
                if(motion==0. || motion==10.){
                    float fromRib=deer?smoothstep(.283,.593,p.z+.27*(p.y-1.23)):
                        smoothstep(.176,.536,p.z+.33*(p.y-.893));
                    front*=fromRib;
                }
                if((deer && motion>0. && !feet && motion!=3.) || (motion>11.5 && motion<14.5))front=1.;
                float bow=deer?1.49:1.037;
                float2x2 bend=FriendRotation(front*(bow*_Habit.y+.36*tuck+.11*_Habit.z));
                result.yz=hinge+mul(bend,result.yz-hinge);
                n.yz=mul(bend,n.yz);
                result.y-=front*(deer?.326:.026)*_Habit.y;
                result.y=max(.001,result.y);
                result.y-=max(0.,result.y)*(.39*tuck+.07*_Habit.w);
                result.z-=.14*_Habit.w*smoothstep(.18,.83,p.y);
            }
            // Joint 3 also drives the fawn's tail. Only grass follows the wake.
            if(k>=-.5 && abs(motion-3.)<.1 && _WakeActors>.5){
                float3 world=mul(unity_ObjectToWorld,float4(result,1)).xyz;
                float2 root=unity_ObjectToWorld._m03_m23;
                float flex=smoothstep(.037,.82,p.y);
                float3 wake=PlantContact(world);
                world.xz+=wake.xy*flex*.29;
                world.y-=min(p.y*.54,.23)*wake.z*flex;
                world=LeanAround(world,root,_BrushNow,flex,1.27);
                if(_WakeActors>1.5)world=LeanAround(world,root,_BrushGuest,flex,1.27);
                result=mul(unity_WorldToObject,float4(world,1)).xyz;
            }
            return result;
        }
        float3 Pose(float3 p,float k,float motion,float2 pivot,inout float3 n){
            float3 result=p;
            if(k<-20.5){
                float4 chick=pivot.x<-.17?_ChickA:pivot.x>.2?_ChickC:_ChickB;
                float t=_WindTime+pivot.x*4.2;
                float height=(p.y-pivot.y)/motion;
                if(k<-22.5 && k>-24.5){
                    float blink=1.-smoothstep(.02,.13,abs(frac(t*.281)-.37)*3.55);
                    p.y=lerp(p.y,pivot.y+.388*motion,.96*max(blink,chick.z));
                }
                if(k<-24.5)p.y-=motion*.053*chick.y;
                float2x2 lean=FriendRotation(.39*chick.x+.044*sin(t*1.36)*(1.-chick.z));
                p.xy=pivot+mul(lean,p.xy-pivot);
                n.xy=mul(lean,n.xy);
                float breath=.009*sin(t*3.71);
                p.y+=motion*(chick.w+smoothstep(0.,.4,height)*breath-max(height,0.)*(.12*chick.y+.23*chick.z));
                result=p;
            }else if(k<-.5 && (motion>59.5 || (motion>19.5 && motion<29.5))){
                result=BirdPose(p,motion,n);
            }else if(k<-.5 && motion>=45.5){
                result=HarePose(p,motion,n);
            }else result=GroundPose(p,k,motion,pivot,n);
            return result;
        }
        ENDCG
        Pass {
            Tags { "LightMode"="ForwardBase" }
            Cull Off
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #include "AutoLight.cginc"
            #include "Kiln.cginc"
            #include "IslandAir.cginc"
            float _Words;
            sampler2D _InkSheet;
            float3 _Tint;
            struct v2f {
                float4 pos:SV_POSITION;
                float3 local:TEXCOORD0;
                float3 n:TEXCOORD1;
                float3 p:TEXCOORD2;
                float k:TEXCOORD3;
                float2 ink:TEXCOORD4;
                float3 root:TEXCOORD6;
                SHADOW_COORDS(5)
                float3 c:COLOR;
            };
            v2f vert(appdata_full v){
                v2f o;
                float k=v.texcoord.x;
                float3 p=Pose(v.vertex.xyz,k,v.texcoord.y,v.texcoord1.xy,v.normal);
                o.local=k<25.5?p:v.vertex.xyz;
                o.root=v.vertex.xyz;
                o.ink=v.texcoord1.xy;
                o.pos=UnityObjectToClipPos(p);
                o.p=mul(unity_ObjectToWorld,float4(p,1)).xyz;
                o.n=UnityObjectToWorldNormal(v.normal);
                o.k=k;o.c=v.color.rgb;
                v.vertex.xyz=p;
                TRANSFER_SHADOW(o);
                return o;
            }
            #include "VistaFade.cginc"
        float4 frag(v2f i):SV_Target{
            VistaClip(i.pos.xy);
                float3 eye=_WorldSpaceCameraPos-i.p;
                float3 n=normalize(i.n+.00001);
                float rim=pow(1-saturate(abs(dot(normalize(eye),n))),3);
                float light=saturate(dot(n,normalize(float3(.53,1,-.66)))*.49+.51);
                float3 c=i.c*lerp(float3(.39,.487,.532),float3(1.045,.966,.847),light);
                float2 p=i.local.xz;
                float wave=sin(dot(p,float2(8.2,-11.8))+i.local.y*9-_WindTime*1.8);
                float lift=smoothstep(-.12,.13,_Ease*2.9-i.local.y-.27+wave*.114);
                c=lerp(float3(.052,.111,.125)+c*float3(.411,.517,.574),c,lift);
                c+=rim*lerp(float3(.368,.528,.527),_Tint,_Ease)*.436;
                if(i.k>2.5 && i.k<3.5)c=lerp(float3(.713,.384,.268),i.c*1.247+.237*_Tint,_Ease);
                if(i.k>4.5 && i.k<5.5){
                    float tufts=.5+.5*sin(173*i.local.x+69*i.local.z+sin(i.local.y*122)*1.61);
                    c+=i.c*(.147+.12*light+.036*tufts)*(1-lift);
                    c+=float3(.23,.171,.093)*rim;
                    c*=.71+.29*smoothstep(.0,.405,i.local.y);
                }else if(i.k>25.5){
                    float3 sun=normalize(_IslandSun+.0001);
                    bool mark=abs(i.k-38.)<.2;
                    c=Kiln(mark?31.:i.k,i.c,i.local,n,normalize(eye),sun,_IslandLight,_WindTime,_Ease,length(eye));
                    if(mark){
                        float ink=tex2Dlod(_InkSheet,float4(i.ink,0,0)).a;
                        c=lerp(c,float3(1.,.792,.437)+.24*_Ease,smoothstep(.034,.61,ink)*_Words);
                    }
                    float shadow=(1.-lift)*.46;
                    c=lerp(c,c*float3(.52,.731,.771)+float3(.031,.053,.065),shadow);
                    c+=_Tint*rim*.13;
                    if(i.k>40.5){
                        float steam=saturate(1.-1.977*(i.local.y-i.ink.y));
                        clip(steam*(.32+.218*sin(i.local.y*13.-2.2*_WindTime))-
                             frac(dot(floor(i.pos.xy),float2(.7549,.5698))));
                        c=lerp(float3(.44,.41,.36),float3(1.,.84,.636),steam);
                    }else if(i.k>39.5){
                        clip(_Ease-.72);
                        float flow=i.local.y*5.+i.local.x*6.-_WindTime*4.;
                        c=float3(.719,.892,.813)*(1.11+.216*sin(flow));
                    }
                }else if(i.k>6.5)c=float3(1.,.983,.886);
                else if(i.k>3.5 && i.k<4.5){
                    float turn=i.c.x;
                    float hem=abs(i.c.y-.5)*2.;
                    float feather=sin(71.*hem+turn*38.+.74*_WindTime);
                    float thread=sin(31.*turn+hem*4.+1.23*_WindTime);
                    float unbind=i.local.y+wave*.103+.21-_Ease*3.25;
                    clip(min(unbind,1.128-hem+.089*feather+.086*thread));
                    // The seal is silk dyed in the same indigo as the
                    // screen. A fine couching stitch catches the return light.
                    float nap=.47*feather+.36*sin(turn*207.+4.2*hem)+.17*thread;
                    c=lerp(float3(.042,.092,.113),float3(.117,.262,.269),.49+.32*wave+.14*nap);
                    c+=float3(.18,.367,.34)*(.46*rim+.133*thread+.056*nap);
                    float stitches=smoothstep(.71,.84,hem)*(1.-smoothstep(.88,.98,hem));
                    float dart=1.-smoothstep(.032,.127,abs(hem-.29-.141*sin(66.*turn)));
                    c+=float3(.71,.543,.278)*(.69*stitches+.194*dart)*(.71+.23*thread);
                    if(i.c.z<.52)c=lerp(c,float3(.614,.428,.21),.8+thread*.18);
                    c+=_Ease*.31*_Tint+float3(.94,.634,.32)*(1.-smoothstep(.0,.107,unbind));
                }
                if(i.k<-20.5){
                    c=i.c*(float3(.53,.565,.612)+light*float3(.56,.51,.41));
                    if(i.k>-21.5)c*=Fibre(i.root*.99);
                    else if(i.k<-22.5 && i.k>-23.5)c+=.174*rim;
                    else if(i.k<-23.5 && i.k>-24.5)c=1.;
                    c*=lerp(.73,1.,lift);
                }else if(i.k<-16.5)c=HareFur(i.c,i.root,n,normalize(eye),i.k,light,lift,rim);
                else if(i.k<-.5){
                    c=VelvetCoat(c,i.c,i.root,n,normalize(eye),i.k,i.ink,lift,rim,light);
                    if(abs(i.k+1.)<.2 || abs(i.k+7.)<.2 || abs(i.k+10.)<.2)c*=Fibre(i.root*.72);
                    if(abs(i.k+11.)<.2)c*=lerp(1.,Fibre(i.root*.562),.52);
                }
                float ao=smoothstep(-.025,.25,i.local.y);
                float glow=abs(i.k-34.)<1.4||abs(i.k-3.)<.2?1.:0.;
                c*=lerp((.81+.19*ao)*(.77+.23*SHADOW_ATTENUATION(i)),1.,glow);
                if(i.k<6.5)c=SilkCoat(c);
                float haze=smoothstep(17,69,length(eye));
                // Match the leaves, timber and foundation to the same
                // clearing as the terrain. Lit wicks and lettering stay hot.
                float blend=abs(i.k-35.)<.1?.69:abs(i.k-38.)<.1?.078:i.k<6.5?.39:.311;
                c=lerp(c,IslandAir(c,i.p,length(eye)),(1.-glow)*blend*(1.-haze));
                return float4(lerp(c,float3(.224,.284,.277),haze*.81),1);
            }
            ENDCG
        }
        Pass {
            Tags { "LightMode"="ShadowCaster" }
            Cull Off
            ZWrite On
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex cast
            #pragma fragment depth
            #pragma multi_compile_shadowcaster
            struct Shade { V2F_SHADOW_CASTER; float tendril:TEXCOORD2; };
            Shade cast(appdata_full v){
                Shade o;
                v.vertex.xyz=Pose(v.vertex.xyz,v.texcoord.x,v.texcoord.y,v.texcoord1.xy,v.normal);
                o.tendril=v.texcoord.x>39.5?-1:v.texcoord.x==4?v.vertex.y+.16-_Ease*3.7:1;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }
            float4 depth(Shade i):SV_Target{
                clip(i.tendril);
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
}
