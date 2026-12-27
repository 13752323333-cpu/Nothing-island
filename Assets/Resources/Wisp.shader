Shader "Kongling/Wisp" {
    SubShader {
        Tags {"Queue"="Transparent+61" "RenderType"="Transparent" "DisableBatching"="True"}
        Pass {
            Name "WIND"
            ZWrite Off Cull Off
            Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "SilkPaint.cginc"
            float _WindTime,_BreezeStage;
            struct field {
                float4 pos:SV_POSITION;
                float4 ink:TEXCOORD0;
                float4 tint:COLOR;
                float2 aux:TEXCOORD1;
            };
            field vert(appdata_full v){
                field o;
                float3 at=v.vertex.xyz;
                float2 corner=v.texcoord.xy;
                float kind=v.texcoord1.y;
                float angle=v.texcoord1.z;
                float aspect=v.texcoord1.w;
                float seed=dot(v.vertex.xz,float2(.131,.197));
                // The pond has physical contact shadows and elongated
                // reflections. Both stay horizontal when the camera turns.
                if(kind>19.5)at.xz+=corner*(kind>20.5?float2(.32,1.41):float2(1.,.48))*v.texcoord1.x;
                float3 p=UnityObjectToViewPos(at);
                float scale=_BreezeStage>.5?length(unity_ObjectToWorld._m00_m10_m20):1.;
                if(kind<15.5){
                    float2 size=corner*float2(aspect,1.);
                    if(abs(kind-2.)<.25)size.x=corner.x*.044-corner.y*.038;
                    if(abs(kind-8.)<.25)size.x*=.36+.63*abs(sin(_WindTime*11.4+seed));
                    float s=sin(angle),c=cos(angle);
                    p.xy+=float2(c*size.x-s*size.y,s*size.x+c*size.y)*(v.texcoord1.x*scale);
                }
                o.pos=mul(UNITY_MATRIX_P,float4(p,1));
                o.ink=float4(corner,kind,seed);
                o.aux=float2(angle,aspect);
                o.tint=v.color;
                float haze=abs(kind-1.)<.25?1.:0.;
                if(_BreezeStage<.5)o.tint.a*=smoothstep(.31+haze,1.04+1.82*haze,-p.z);
                // A large stamp crossing the camera should never fill the view.
                if(kind<15.5 && haze<.5 && abs(kind-2.)>.2)
                    o.tint.a*=smoothstep(1.1,4.36,-p.z/max(.0001,v.texcoord1.x*scale));
                return o;
            }
            float hash(float2 p){
                float3 q=frac(p.xyx*float3(.109,.193,.128));
                q+=dot(q,q.yzx+19.19);
                return frac((q.x+q.z)*q.y);
            }
            float mist(float2 p){
                float2 a=floor(p),u=frac(p);u=u*u*(3.-2.*u);
                return lerp(lerp(hash(a),hash(a+float2(1,0)),u.x),lerp(hash(a+float2(0,1)),hash(a+1),u.x),u.y);
            }
            float disk(float2 q,float2 at,float2 halfSpan){
                float2 d=(q-at)/halfSpan;
                return 1.-smoothstep(.78,1.05,dot(d,d));
            }
            float mask(float distance,float width,float softness){
                return 1.-smoothstep(width,width+softness,abs(distance));
            }
            float4 frag(field i):SV_Target{
                float2 p=i.ink.xy;
                float seed=i.ink.w;
                float kind=i.ink.z;
                float3 base=i.tint.rgb;
                float alpha=i.tint.a;
                float r2=dot(p,p);
                float r=sqrt(r2);
                float aura=exp2(-5.91*r2);
                float sharp=exp2(-41.*r2);
                float2 a=abs(p);
                float clock=_WindTime;
                float3 c=base;
                float amount=0.,bloom=0.;
                UNITY_BRANCH
                if(kind>20.5){
                    float u=p.x+.23*sin(27.*p.y+clock*3.4)+.18*cos(61.*p.y-clock*2.);
                    float ripple=.5+.5*sin(37.*p.y+cos(85.*p.y)+4.*clock+2.*p.x);
                    float fade=saturate(1.-r2);
                    bloom=fade*fade*exp2(-5.1*u*u)*smoothstep(.14,.88,ripple);
                }else if(kind>19.5){
                    float fade=saturate(1.-r2);
                    amount=fade*fade;
                }else if(kind>18.5){
                    float glancing=pow(saturate(1.-abs(i.aux.x)),3.);
                    float2 tess=p*float2(16.,7.);
                    float beam=abs(sin(3.141593*tess.y));
                    float prism=abs(sin(3.141593*tess.x+.571*beam));
                    float fret=max(mask(prism,.029,.172),mask(beam,.031,.137));
                    float pulse=exp2(-108.*pow(abs(p.y-.5-.32*sin(clock*4.41)),2.));
                    float visible=smoothstep(0.,.13,min(1.-p.y,p.y));
                    amount=visible*(.018+.094*fret+.45*glancing+.112*pulse);
                    c=lerp(base,1.,.29*glancing+.327*fret*pulse);
                    bloom=visible*glancing*(.62+.44*pulse);
                }else if(kind>17.5){
                    float u=p.x,v=abs(p.y);
                    float edge=smoothstep(.773,1.,v);
                    float shaft=mask(v,.008,.069);
                    float curl=cos(i.aux.x+u*7.1);
                    float strand=abs(sin((u-.186*v+.031*v*v)*(17.+6.026*u)+.52*curl));
                    float ribs=mask(strand,.016,.137)*(1.-v)*.71;
                    float dew=disk(float2(u,v),float2(.737,.44),float2(.065,.217));
                    float facet=disk(float2(u,v),float2(.804,.42),float2(.029,.117));
                    float shimmer=pow(saturate(.51+.5*cos(u*7.63+v*3.68-.51*i.aux.x-clock*1.4)),4.);
                    float glint=shaft*.62+edge*.71+ribs+.483*dew+.32*facet;
                    c=lerp(base,1.,saturate(glint+.152*shimmer));
                    c+=float3(.063,.023,.126)*v*shimmer;
                    amount=.174+.55*glint+.141*shimmer+.153*(1.-u);
                    bloom=.112*shaft+.058*shimmer+.119*edge;
                }else if(kind>15.5){
                    // Ribbons use arc progress and signed distance across
                    // the joined strip. Waves have a second, broken crest.
                    float u=p.x,v=p.y,phase=i.aux.x;
                    float breath=6.283185*(u*3.-clock*.63+phase);
                    float wave=.283*sin(breath+u*6.283185);
                    float bead=pow(saturate(.49+.51*cos(breath)),14.);
                    float hot=exp2(-47.*v*v);
                    float edge=exp2(-97.*(v-wave)*(v-wave));
                    float silk=exp2(-5.36*v*v);
                    if(kind>16.5){
                        float crest=exp2(-154.*(v-.43)*(v-.43));
                        float gap=.34+.64*smoothstep(-.77,.37,sin(breath*3.)+.39*cos(2.*breath));
                        amount=.2*silk+hot*gap*.76+crest*(1.-gap)*.86;
                        bloom=(.32*silk+hot*.3)*(.49+bead);
                        c=lerp(base,1.,.64*bead+.23*hot);
                    }else{
                        float curl=.5+.5*sin(breath*.67);
                        float filigree=exp2(-142.*(v+.39-.15*curl)*(v+.39-.15*curl));
                        c=lerp(base,1.,.31*hot+.53*bead);
                        amount=.46*silk+.27*hot+edge*.44+filigree*.54*curl;
                        bloom=silk*(.15+bead*.59)+hot*.153;
                    }
                }else if(kind<.5){
                    amount=(sharp*1.34+aura*.48)*saturate(1.-r2);
                    c=lerp(base,1.,.31*sharp);bloom=.47*aura+.51*sharp;
                }else if(kind<1.5){
                    float2 q=p*1.68+float2(seed,-clock*.31);
                    float n=mist(q)*.57+mist(q*2.4+.14*clock)*.3+mist(q*5.6)*.13;
                    amount=smoothstep(.08,.78,n-.51*r2)*saturate(1.-r2);
                    c*=.67+n*.63;
                }else if(kind<2.5){
                    amount=saturate(1.-r2);
                    bloom=.14*amount;
                }else if(kind<3.5){
                    float2 ray=float2(a.x,a.y*.74);
                    float halo=exp2(-19.*(ray.x+ray.y));
                    float core=exp2(-94.*ray.x*ray.y-4.3*ray.x-2.4*ray.y);
                    float facet=1.-smoothstep(.403,.452,sqrt(ray.x)+sqrt(ray.y));
                    amount=.73*sharp+.239*aura+core*1.92+facet;
                    c=lerp(base,1.,saturate(halo+core*3.+.48*sharp));
                    bloom=.332*aura+.419*sharp+core*.962;
                }else if(kind<4.5 || abs(kind-9.)<.25){
                    float rose=kind<4.5?1.:0.;
                    float u=saturate(p.y*.5+.5);
                    float curve=.119*sin(3.47*u);
                    float x=p.x-curve;
                    float w=sqrt(saturate(4.*u*(1.-u)))*(.27+u*.463);
                    w*=rose>.5?1.:.732+.122*sin(18.*p.y);
                    float cut=rose*.19*exp2(-36.*x*x);
                    float face=mask(x,w,.059)*(1.-smoothstep(.881,.961,p.y+cut))*smoothstep(-.952,-.71,p.y);
                    float keel=mask(x,.014,.047);
                    float vein=pow(saturate(.5+.5*cos(26.*(u-.49*abs(x)))),18.);
                    c=base*(.63+.38*u+.21*keel+.077*vein)+float3(.23,.167,.18)*smoothstep(.13,.587,x);
                    amount=face;bloom=rose*(aura*.144+keel*face*.093);
                }else if(kind<5.5){
                    float u=p.y*.5+.5;
                    float shift=.356*u*u-.154;
                    float x=p.x-shift;
                    float vane=.392*sin(3.63*saturate(u-.125))*(.832+.42*u);
                    float barbs=.5+.5*cos(71.*(p.y-.581*abs(x)));
                    float notch=mask(p.y-.75*abs(x)-.23,.024,.04)*smoothstep(.082,.24,x);
                    float face=mask(x,vane-.071*barbs,.063)*smoothstep(.113,.376,u)*(1.-notch);
                    float spine=mask(x,.019,.037)*mask(p.y,.85,.106);
                    amount=max(face,spine);
                    c=lerp(base*(.641+.18*barbs+.121*sign(x)),1.,.91*spine+.2*face);
                    bloom=.15*aura;
                }else if(kind<6.5 || abs(kind-14.)<.25){
                    float band=mask(r-.821,.008,.082);
                    float pearl=disk(p,float2(-.413,.494),float2(.13,.083));
                    float lower=disk(p,float2(.382,-.584),float2(.104,.047));
                    float shell=pow(saturate(r*1.151),4.)*(1.-smoothstep(.839,.903,r));
                    float hue=2.4*p.y-1.67*p.x+clock*1.323+seed;
                    float3 rainbow=.65+.334*cos(hue+float3(.24,2.31,4.17));
                    c=lerp(base,rainbow,.471+.277*shell)+.24*band;
                    c=lerp(c,1.,saturate(pearl+lower));
                    amount=.077*(1.-smoothstep(.83,.884,r))+.528*band+.314*shell+pearl+.871*lower;
                    bloom=.214*shell+.184*band+.29*pearl;
                    if(kind>13.5){
                        c=base+.174*band;
                        amount=.817*(1.-smoothstep(.839,.951,r))+.18*band;
                        bloom=.144*band;
                    }
                }else if(kind<7.5){
                    float x=p.x+.108*p.y*p.y;
                    float w=.438*sqrt(saturate(1.-p.y*p.y))*(.91-.62*p.y);
                    float glass=mask(x,w,.062)*mask(p.y,.817,.097);
                    float flash=disk(p,float2(-.2,-.278),float2(.093,.19));
                    amount=glass*(.689+.277*saturate(.83-p.y))+.83*flash;
                    c=lerp(base,1.,saturate(flash+.381*abs(x)+.25-p.y*.197));
                    bloom=.214*aura+.347*flash;
                }else if(kind<8.5){
                    float2 q=float2(a.x,p.y-.23*a.x);
                    float body=disk(q,0,float2(.061,.341));
                    float wingA=disk(q,float2(.428,.225),float2(.459,.318));
                    float wingB=disk(q,float2(.31,-.279),float2(.349,.27));
                    float eye=disk(q,float2(.647,.282),float2(.102,.1))+
                          disk(q,float2(.441,-.316),float2(.089,.081));
                    float rib=cos(32.*(q.y-.52*q.x));
                    float feeler=mask(q.x-.224*(q.y-.193),.012,.026)*mask(q.y-.324,.133,.067);
                    c=lerp(base*(.836+.141*rib+.23*a.x),1.,saturate(eye+.36*wingA+body));
                    amount=saturate(.879*max(wingA,wingB)+body+feeler);
                    bloom=.283*aura+.281*eye;
                }else if(kind<10.5){
                    float head=disk(p,float2(-.224,-.481),float2(.339,.248));
                    float stem=mask(p.x-.065,.037,.03)*mask(p.y-.074,.546,.054);
                    float flag=mask(p.y-.61+.33*p.x+.274*p.x*p.x,.078,.062)*mask(p.x-.34,.3,.022);
                    amount=saturate(head+stem+flag);
                    c+=.194*flag;bloom=.279*aura+.19*amount;
                }else if(kind<11.5){
                    float flap=.083*sin(clock*35.+seed);
                    float w=disk(float2(a.x,p.y),float2(.326,.449+flap),float2(.253,.312));
                    float body=disk(p,float2(-.107,-.092),float2(.545,.332));
                    float head=disk(p,float2(.44,-.039),float2(.258,.269));
                    float eye=disk(p,float2(.53,.046),float2(.054,.056));
                    float stripe=.94*smoothstep(-.12,.124,cos(p.x*18.81));
                    amount=saturate(.644*w+head+body);
                    c=lerp(float3(.791,.966,1.),lerp(base,float3(.14,.088,.121),saturate(stripe+head)),max(head,body))+eye;
                    bloom=.092*aura;
                }else if(kind<12.5){
                    float cut=a.x+.362*a.y;
                    float gem=1.-smoothstep(.267,.335,cut);
                    float facet=step(.27*p.y,p.x);
                    c=lerp(base,1.,.27+.39*facet);
                    amount=gem;bloom=.382*aura+.314*sharp;
                }else if(kind<13.5){
                    float2 page=float2(p.x-.132*p.y*p.y,p.y+.15*p.x);
                    float border=max(abs(page.x)*1.67,abs(page.y));
                    float glyph=mask(page.y-.211,.36,.02)*mask(page.x,.334,.014)*smoothstep(.21,.53,sin(29.*page.y));
                    float fold=smoothstep(.69,.842,page.x+page.y*.64);
                    c=base*(1.-.34*glyph-.22*fold);
                    amount=mask(border,.724,.048);bloom=.118*aura;
                }else{
                    // Dandelion seed with a curved stalk and a fine radial tuft.
                    float x=p.x-.142*(p.y+.76)*(.29-p.y);
                    float husk=disk(float2(x,p.y),float2(0.,-.621),float2(.081,.227));
                    float stem=mask(x,.008,.026)*mask(p.y+.173,.475,.04);
                    float2 tuft=float2(p.x,p.y-.26);
                    float length2=dot(tuft,tuft);
                    float branch=tuft.y/sqrt(.0001+length2);
                    float rays=abs(sin(13.*branch+3.4*tuft.x));
                    float hairs=mask(rays,.063,.279)*smoothstep(.03,.34,branch);
                    float silk=(1.-smoothstep(.248,.36,length2))*smoothstep(-.04,.12,tuft.y);
                    c=lerp(base*float3(1.,.726,.55),1.,saturate(.91*silk+stem*.48));
                    amount=saturate(husk+stem+silk*(.131+.824*hairs));bloom=.108*aura;
                }
                float coverage=saturate(amount)*alpha;
                float fringe=bloom*alpha*.46;
                return float4(SilkDye(c)*(coverage+fringe),saturate(coverage+.29*fringe));
            }
            ENDCG
        }
    }
}
