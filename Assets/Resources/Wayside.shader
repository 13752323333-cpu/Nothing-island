Shader "Kongling/Wayside" {
    Properties {
        _Bark("Wood grain",2D)="white"{}
        _Litter("Weathering",2D)="white"{}
    }
    SubShader {
        Tags {"RenderType"="Opaque"}
        CGINCLUDE
        #include "UnityCG.cginc"
        #include "BranchWake.cginc"
        #include "VistaFade.cginc"
        float _Breeze;
        float4 _Answer;
        float4 _MailLight,_MailDye;
        float _LetterLit;
        float4 _BellLeft,_BellRight;
        float2x2 Rotary(float angle){
            float c=cos(angle),s=sin(angle);
            return float2x2(c,-s,s,c);
        }
        float BellSwing(float k){
            int j=clamp((int)round(k)-24,0,6);
            return j<4?_BellLeft[min(j,3)]:_BellRight[max(0,j-4)];
        }
        float3 WaysideVertex(appdata_full v,inout float3 normal){
            float k=v.texcoord.x;
            float3 q=v.vertex.xyz;
            float time=_Breeze+_Answer.z;
            float wake=_Answer.x;
            if(abs(k-34.)<.25){
                float2x2 twist=Rotary(.27*_Breeze+_Answer.y*1.49);
                q.xy=mul(twist,q.xy-float2(0.,4.623))+float2(0.,4.623);
                normal.xy=mul(twist,normal.xy);
            }else if(abs(k-31.)<.25){
                float u=v.texcoord1.x;
                float breeze=sin(u*5.561-time*4.16);
                q.z+=u*.102*breeze;
                q.y+=u*(.036*cos(u*4.-time*2.61)-.081*_LetterLit);
            }else if(k>=23.5 && k<30.5){
                float2x2 swing=Rotary(.215*BellSwing(k));
                q.yz=mul(swing,q.yz-float2(2.84,0))+float2(2.84,0);
                normal.yz=mul(swing,normal.yz);
            }else if(abs(k-19.)<.25){
                float u=v.texcoord1.x;
                float open=.32+.68*wake+.043*sin(time*1.74+u*2.);
                q.xz*=.75+.76*open*u;
                q.y-=u*u*(open*.52-.117);
            }else if(abs(k-20.)<.25){
                float2x2 sweep=Rotary(time*.176+_Answer.y*1.49);
                q.xz=mul(sweep,q.xz);
                normal.xz=mul(sweep,normal.xz);
            }else if(abs(k-21.)<.25){
                float chord=round(q.x/.28);
                float sway=sin(time*(2.16+wake*.59)+chord);
                q.z+=max(0.,3.154-q.y)*(.024+.127*wake)*sway;
            }else if(abs(k-16.)<.25){
                float2x2 spin=Rotary(_Breeze*.31+_Answer.y*1.49);
                q.xy=mul(spin,q.xy-float2(0.,6.397))+float2(0.,6.397);
                normal.xy=mul(spin,normal.xy);
            }else if(abs(k-18.)<.25){
                float2x2 mill=Rotary(_Breeze*.31+_Answer.y*1.49);
                q.xz=mul(mill,q.xz-float2(0.,-2.142))+float2(0.,-2.142);
                normal.xz=mul(mill,normal.xz);
            }else if(abs(k-17.)<.25){
                float2x2 page=Rotary(wake*2.59);
                q.xy=mul(page,q.xy-float2(0.,1.285))+float2(0.,1.285);
                normal.xy=mul(page,normal.xy);
            }
            float3 p=mul(unity_ObjectToWorld,float4(q,1.)).xyz;
            float sway=sin(time*2.47+.53*p.x+.861*p.z+.74*p.y);
            if(abs(k-5.)<.2 || abs(k-14.)<.2){
                float3 push=PlantContact(p);
                float f=smoothstep(.008,.826,q.y);
                p.xz+=f*(push.xy*.365+float2(.063,.038)*sway);
                p.y-=.197*f*push.z;
            }else if(abs(k-4.)<.2){
                float wind=.073*sway+.027*sin(p.z*4.+q.y*7.4+time*4.2);
                if(_MailLight.w>.5 && abs(fmod(_MailLight.w-1.,6.)-2.)<.1)
                    wind*=smoothstep(.01,1.316,3.01-q.y);
                p.z+=wind*(.632+wake)*smoothstep(0.,1.16,q.y);
                p.x+=wind*.31;
            }else if(abs(k-10.)<.2){
                p.x+=.017*sway+.078*wake*sin(time*12.37);
            }
            return p;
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
            #include "Handwork.cginc"
            sampler2D _Bark,_Litter;
            struct io {
                float4 pos:SV_POSITION;
                float3 p:TEXCOORD0;
                float3 n:TEXCOORD1;
                float3 local:TEXCOORD2;
                float3 c:COLOR;
                float3 tag:TEXCOORD3;
                SHADOW_COORDS(4)
            };
            io vert(appdata_full v){
                io o;
                o.local=v.vertex.xyz;
                float3 normal=v.normal;
                o.p=WaysideVertex(v,normal);
                o.pos=mul(UNITY_MATRIX_VP,float4(o.p,1));
                o.n=UnityObjectToWorldNormal(normal);
                o.tag=float3(v.texcoord.x,v.texcoord1.xy);
                o.c=v.color.rgb;
                TRANSFER_SHADOW(o);return o;
            }
            float4 frag(io i):SV_Target{
                float3 cam=_WorldSpaceCameraPos-i.p;
                float d=length(cam);
                VistaClip(i.pos.xy);
                clip(d-.179);
                float3 view=cam/max(.01,d);
                float3 n=normalize(i.n+float3(.00001,0.,0.));
                if(dot(view,n)<0.)n=-n;
                float3 sun=normalize(_IslandSun+float3(.012,.031,.013));
                float light=saturate(.54+.46*dot(n,sun));
                float shade=SHADOW_ATTENUATION(i);
                float facing=saturate(dot(n,view));
                float fresnel=pow(1.-facing,3.);
                float k=i.tag.x;
                float3 color=SilkLeaf(i.c);
                float strength=.066;
                float gloss=21.;
                float glow=0.;
                float wake=_Answer.x;
                float detail=1.-smoothstep(11.,61.,d);
                float3 q=i.local;
                float2 grain=float2(q.x*.47+q.z*.86,q.y+.12*q.x);
                float3 patina=tex2D(_Bark,grain*.721).rgb;
                if(k>33.5){
                    strength=.467;
                    color+=fresnel*float3(.196,.122,.076);
                }else if(k>32.5){
                    float halo=.5+.5*sin(3.194*_Breeze+q.x*2.37+q.z*5.73);
                    strength=.162;glow=.17+.591*halo+wake*.19;
                }else if(k>30.5){
                    color=lerp(color,float3(.217,.791,.694),_LetterLit*.82);
                    glow=.191+.164*wake+.091*_LetterLit;
                    strength=k>31.5?.381:.083;
                }else if(k>=23.5 && k<30.5){
                    float age=abs(BellSwing(k));
                    color*=.82+.43*patina;
                    color+=fresnel*float3(.212,.146,.074);
                    strength=.361;gloss=43.;glow=.38*age;
                }else if(k>21.5){
                    float pulse=sin(_Breeze*2.42+q.y*4.14+_Answer.z);
                    float hue=dot(n,normalize(float3(.31,.628,.97)))+pulse*.168;
                    float3 caustic=.54+.21*cos(float3(.7,2.51,4.71)+5.*hue);
                    strength=k<22.5?.946:.42;gloss=k<22.5?64.:33.;
                    color=lerp(color,caustic,.193+.34*fresnel);
                    color+=.33*fresnel+.075*pulse;
                    glow=(k<22.5?.094:.047)+(.261+.108*pulse)*wake;
                    color*=k<22.5?.836:.936;
                }else if(abs(k-19.)<.25){
                    float fold=cos(6.283185*i.tag.z);
                    float rib=pow(abs(fold),7.);
                    float veins=.5+.5*sin(i.tag.y*31.+6.*fold+19.*i.tag.z);
                    color*=.942+.13*rib+.078*veins;
                    color+=float3(.162,.09,.079)*fresnel;
                    glow=.133+.52*wake*smoothstep(.3,.97,i.tag.y);
                }else if(k<1.5){
                    float2 board=abs(n.y)>.53?q.xz:grain;
                    float curl=sin(6.17*board.x+3.31*board.y)+.233*sin(19.57*board.y);
                    float knot=sin(123.*board.y+5.34*curl+3.47*patina.r);
                    float streak=1.+detail*(.053*knot+.041*curl);
                    color*=k<.5?streak*(.825+.58*patina):(.61+1.051*patina);
                }else if(k<2.5){
                    float2 layer=float2(.67*q.x+.83*q.z,.216*q.x+q.y);
                    float sand=tex2D(_Bark,layer*.326).r;
                    float flake=tex2D(_Litter,q.xz*.391+q.y*.156).a;
                    float moss=smoothstep(.363,.942,n.y+.29*sin(q.x*8.318+q.y*3.2));
                    color*=.859+.294*sand;
                    color=lerp(color,color*float3(.48,.803,.39),.53*moss*flake);
                    float seam=abs(frac((layer.y+.249*sand)*3.81)-.5);
                    color*=1.-.091*detail*smoothstep(.413,.501,seam);
                }else if(k<3.5 || abs(k-10.)<.2 || abs(k-15.)<.2){
                    strength=.59;gloss=49.;
                    color+=fresnel*float3(.29,.192,.081);
                    color+=.069*abs(reflect(-view,n))*_IslandLight;
                }else if(abs(k-21.)<.25){
                    float lineGrain=.049*sin(84.*q.x)+.016*cos(22.*q.y);
                    color*=.961+lineGrain;
                    glow=.069*wake;
                }else if(k<4.5 || k>15.5 || abs(k-8.)<.15 || abs(k-12.)<.15){
                    float fiber=(sin(116.*q.y+68.*q.z)+sin(141.*q.x+38.*q.z))*.035;
                    color*=1.+fiber*detail;
                    glow=.136;
                }else if(k<5.5 || abs(k-14.)<.15){
                    float vein=1.-smoothstep(.013,.069,abs(i.tag.y-.5));
                    color*=1.+detail*(vein*.126+.053*sin(i.tag.z*56.));
                    glow=.21;
                }else if(k<6.5){
                    float band=sin(q.y*59.);
                    float breathe=sin(_Breeze*3.03+q.y*2.57+_Answer.z);
                    strength=.164;
                    glow=.29+.22*facing+.101*breathe+wake*.419;
                    color*=.944+detail*.056*band;
                }else if(k<7.5){
                    float2 flow=q.xz;
                    float wave=sin(37.*length(flow-float2(-.24,-.10))-_Breeze*6.28);
                    color=lerp(color,float3(.57,.936,.823),.37*fresnel+.127*wave+.28*wake);
                    strength=.72;gloss=84.;glow=.21;
                }else if(abs(k-11.)<.3){
                    float hue=sin(q.y*18.+q.x*4.65);
                    color+=fresnel*(float3(.082,.287,.25)+.133*hue);
                    strength=.31;glow=.092+.18*wake;
                }else if(abs(k-13.)<.2){
                    float tile=sin(15.41*q.z+12.86*q.x);
                    color*=.946+.071*tile;
                    strength=.159;
                }
                float lobe=pow(saturate(dot(n,normalize(view+sun))),gloss);
                float ao=.779+.221*smoothstep(-.056,.586,q.y);
                float3 c=color*(lerp(float3(.428,.431,.536),float3(.95,.919,.836),light)
                    +_IslandLight*.31*light)*(.759+.241*shade)*ao;
                c+=lobe*strength*shade*_IslandLight*.674+color*glow;
                // The same boards, plinths and chased fittings continue to
                // receive their local lantern light below.
                bool brass=abs(k-3.)<.2 || abs(k-10.)<.2 || abs(k-15.)<.2;
                UNITY_BRANCH if(_Handwork>.5 && d<29. && (brass || (k>=0. && k<2.5))){
                    bool stone=abs(k-2.)<.25;
                    float3 normal=n;
                    float3 scale=brass?float3(2.3,2.3,2.3):stone?float3(.71,.71,.71):float3(.59,1.12,.66);
                    float2 mark=CutRelief(normal,q*scale,brass?0.:stone?1.:3.,brass?.42:stone?.92:.46);
                    float rough=brass?.265+.24*mark.y:stone?.761+.126*mark.y:.538+.161*mark.y;
                    float3 base=brass?i.c:color;
                    base*=1.+(mark.x-.5)*(stone?.71:.44);
                    float metal=brass?.95-.39*mark.y:0.;
                    float3 plate=IslandBRDF(base,normal,view,sun,_IslandLight,shade,ao,rough,metal);
                    c=lerp(c,plate+color*glow,(1.-smoothstep(12.,29.,d))*(brass?.91:stone?.68:.52));
                }
                float r2=dot(q.xz,q.xz);
                c+=color*float3(.36,.194,.087)*wake*exp2(-.143*r2);
                UNITY_BRANCH if(_MailLight.w>.5){
                    float family=fmod(_MailLight.w-1.,6.);
                    float3 delta=q-_MailLight.xyz;
                    if(abs(family-2.)<.1)delta.x=abs(delta.x)-1.746;
                    float path=dot(delta,delta);
                    float inner=exp2(-1.273*path);
                    float glowEdge=exp2(-.257*path);
                    float flutter=.84+.15*sin(_Breeze*3.7+_Answer.z+q.y*1.15);
                    float caseShadow=1.-smoothstep(.4,1.98,abs(q.z));
                    c*=1.-.147*caseShadow*(1.-smoothstep(.18,1.41,q.y));
                    float3 wax=_MailDye.rgb*(.751+.249*flutter)*(.633+.46*wake);
                    c+=wax*(color*(inner*.51+glowEdge*.213)+.133*inner+.036*glowEdge);
                    // Cool sky rim against darker timber, warm reflected light on metal.
                    c+=fresnel*(.031+.085*max(0.,n.y))*float3(.86,.928,1.);
                    c+=fresnel*glowEdge*_MailDye.rgb*strength*.317;
                }
                return float4(IslandAir(FlightAir(c,i.p,d),i.p,d),1);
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
                io o;
                float3 n=v.normal;
                float3 p=WaysideVertex(v,n);
                v.normal=n;v.vertex=mul(unity_WorldToObject,float4(p,1));
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }
            float4 frag(io i):SV_Target{SHADOW_CASTER_FRAGMENT(i)}
            ENDCG
        }
    }
}
