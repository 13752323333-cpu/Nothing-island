Shader "Kongling/SpellPrism" {
    SubShader {
        Tags {"Queue"="Transparent+58" "RenderType"="Transparent" "DisableBatching"="True"}
        Pass {
            Cull Off ZTest LEqual ZWrite Off
            Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _WindTime;
            float3 _IslandSun;
            // Camera-relative centers. Up to three masks and three incoming
            // darts. Never reveal an enemy through opaque scenery.
            float4 _InkSight[6];
            float visibility(float3 ray,float3 dir) {
                float shade=0.;
                float z=dot(ray,dir);
                UNITY_BRANCH
                if(_InkSight[0].w>0.){
                    [unroll] for(int j=0;j<6;j++){
                        float4 site=_InkSight[j];
                        float depth=dot(site.xyz,dir);
                        float3 d=site.xyz-dir*depth;
                        float off=dot(d,d)*(j<3?1.:4.95);
                        float overlap=1.-smoothstep(.054,1.54,off);
                        float inFront=smoothstep(.09,.98,depth-z);
                        shade=max(shade,site.w*overlap*inFront);
                    }
                }
                return 1.-shade;
            }
            struct Facet {
                float4 pos:SV_POSITION;
                float4 dye:COLOR;
                float2 uv:TEXCOORD0;
                float4 style:TEXCOORD1;
                float3 ray:TEXCOORD2;
            };
            Facet vert(appdata_full v) {
                Facet o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.ray=mul(unity_ObjectToWorld,v.vertex).xyz-_WorldSpaceCameraPos;
                o.uv=v.texcoord.xy;
                o.style=v.texcoord1;
                o.dye=v.color;
                #ifndef UNITY_COLORSPACE_GAMMA
                o.dye.rgb=lerp(o.dye.rgb,o.dye.rgb*o.dye.rgb,.91);
                #endif
                o.dye.a*=smoothstep(.75,2.5,-UnityObjectToViewPos(v.vertex.xyz).z);
                return o;
            }
            float grain(float2 q){
                float3 v=frac(q.xyx*float3(.1031,.11369,.13787));
                v+=dot(v,v.yzx+19.19);
                return frac((v.x+v.y)*v.z);
            }
            float noise(float2 p){
                float2 i=floor(p),f=frac(p);
                f=f*f*(3.-2.*f);
                return lerp(lerp(grain(i),grain(i+float2(1,0)),f.x),
                    lerp(grain(i+float2(0,1)),grain(i+1.),f.x),f.y);
            }
            float silk(float2 q){
                return noise(q)*.65+noise(mul(float2x2(1.72,1.35,-1.35,1.72),q))*.35;
            }
            #include "InkVolumes.cginc"
            float4 frag(Facet i):SV_Target {
                float3 slope=cross(ddx(i.ray),ddy(i.ray));
                float3 n=slope*rsqrt(max(1e-24,dot(slope,slope)));
                float3 toEye=-normalize(i.ray);
                n*=dot(n,toEye)<0 ? -1 : 1;
                float edge=1.-saturate(dot(n,toEye));
                float glint=saturate(dot(n,normalize(toEye+float3(-.42,.84,.24))));
                float3 sun=dot(_IslandSun,_IslandSun)>.2?_IslandSun:float3(-.52,.83,.21);
                float light=saturate(.53+.55*dot(n,sun));
                float2 uv=i.uv;
                float x=uv.x,y=uv.y,s=abs(x*2.-1.);
                float mode=i.style.x,age=i.style.y,seed=i.style.z;
                float t=_WindTime;
                float3 c=i.dye.rgb;
                float a=.84,spark=0.;
                UNITY_BRANCH
                if(mode<.5){
                    // The crown and bevel of each crystal catch light independently.
                    float slash=frac(y*2.8+x*.13+seed-.58*t);
                    float streak=1.-smoothstep(.0,.085,abs(slash-.68));
                    float rim=smoothstep(.88,1.,s);
                    float facet=light*.58+.32+sin(seed*47.)*.1;
                    c*=facet;
                    a=.74+.15*edge;
                    spark=.64*pow(glint,13.)+.18*streak+.45*rim+.31*edge*edge;
                    c+=i.dye.rgb*(.22+.63*streak+.49*edge);
                }else if(mode<1.5){
                    // Water curls over the lip. Advect the foam along the actual wave.
                    float2 q=float2(x*11.+seed,y*4.-age*2.7);
                    float flow=silk(q+float2(0,noise(q*.82)));
                    float lip=smoothstep(.73,1.,y+.47*(flow-.44));
                    float lacy=1.-smoothstep(.01,.064,abs(flow-.57));
                    float spume=noise(q*3.6+3.41*flow);
                    float sheet=1.-smoothstep(.045,.105,abs(spume-.51));
                    float whitecap=smoothstep(.28,.71,y)*(.69*lacy+.52*sheet*smoothstep(.24,.62,flow));
                    c*=.28+.42*light+.52*flow;
                    c=lerp(c,float3(.43,.82,.92),lip*.86);
                    spark=.16*lip+.37*whitecap+.09*edge+.21*pow(glint,14.);
                    a=(.46+.32*y+.19*lip)*smoothstep(.0,.16,y)*(1.-smoothstep(.87,1.22,y+.35*(spume-.38)));
                }else if(mode<2.5){
                    // Folded petals are lit on both sides. The centre is a raised rib.
                    float veins=.5+.5*sin(33.*s+sin(y*8.+seed)*1.2-24.*y);
                    float seam=1.-smoothstep(.006,.068,s);
                    float lip=smoothstep(.78,1.,s);
                    c*=.48+.56*light+.18*veins+.16*y;
                    c+=i.dye.rgb*(.24*seam+.12*veins+.23*edge);
                    spark=.11*seam+.38*lip+.26*pow(glint,9.)+.17*edge*edge;
                    a=.86+.1*lip;
                }else if(mode<3.5){
                    float f=silk(float2(4.*x+seed,3.*y-5.*t));
                    float tear=noise(float2(17.*x,9.*y-5.4*t)+f*3.+seed);
                    float heat=1.12-.91*y-.56*s+.93*(f-.47)+.36*(tear-.46);
                    float band=smoothstep(.19,.51,heat);
                    a=smoothstep(.04,.26,heat);
                    c=lerp(c*.83,float3(1.24,.38,.018),band);
                    c=lerp(c,float3(1.38,.91,.19),smoothstep(.48,.87,heat));
                    spark=.42*smoothstep(.68,.89,heat);
                }else if(mode<4.5){
                    // A travelling caustic on the back of the tide spirit.
                    float wave=silk(float2(12.*x,6.*y-t*1.7)+seed);
                    float fleck=1.-smoothstep(.012,.041,abs(wave-.46));
                    c*=.37+.51*light+.24*wave;
                    c+=float3(.025,.19,.23)*fleck;
                    spark=.11*fleck+.17*pow(glint,11.)+.28*edge*edge;
                    a=.92;
                }else if(mode<5.5){
                    float dist=abs(y*2.-1.);
                    float curl=silk(float2(4.*x-3.*t+seed,5.*y+.56*sin(8.*x-5.*t)));
                    float crest=smoothstep(.44,.81,curl);
                    c*=.56+1.23*curl;
                    a=smoothstep(.05,.34,y)*(1.-smoothstep(.78,1.,y))*(.26+.59*curl);
                    spark=.43*crest+.33*smoothstep(.69,.96,dist);
                }else if(mode<6.5){
                    c*=.57+.36*light+.3*edge;
                    spark=.79*pow(glint,19.)+.55*pow(edge,3.)+.12*smoothstep(.77,.96,y);
                    a=.47+.36*edge;
                }else if(mode<7.5){
                    // Small animated tufts, localised to the discharge or impact.
                    float2 q=uv*2.-1.;
                    float f=silk(q*2.3+float2(seed,-age*1.7));
                    float mass=1.-dot(q,q)+.9*(f-.55);
                    a=smoothstep(.0,.39,mass)*.84;
                    c*=.52+f*.64;
                    c+=i.dye.rgb*.45*smoothstep(.51,.63,f);
                    spark=.1*(1.-smoothstep(.04,.19,mass));
                }else if(mode<8.5){
                    float2 q=uv*2.-1.;
                    float r=length(q);
                    float f=silk(q*3.6+seed-age*.97);
                    float rim=1.-smoothstep(.0,.19,abs(r+.26*(f-.5)-.79));
                    a=(1.-smoothstep(.36,1.,r))*(.19+.34*f)+rim*(.21+.23*f);
                    c*=.69+1.17*f;
                    spark=.07*rim;
                }else if(mode>9.5){
                    inkFluid(mode,uv,age,seed,light,edge,glint,c,a,spark);
                }else{
                    float gild=smoothstep(.89,.97,s);
                    c*=.65+.43*light;
                    c=lerp(c,float3(1.24,.61,.05),.89*gild);
                    spark=.24*gild+.16*edge*edge;
                    a=.95;
                }
                float alpha=saturate(a*i.dye.a)*visibility(i.ray,-toEye);
                return float4((c+spark)*alpha,alpha);
            }
            ENDCG
        }
    }
}
