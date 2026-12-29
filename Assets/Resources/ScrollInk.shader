Shader "Kongling/ScrollInk" {
    SubShader {
        Tags {"Queue"="Transparent+60" "RenderType"="Transparent" "DisableBatching"="True"}
        Pass {
            // The red targeting lines and enemy thorns are drawn *after* this ink.
            ZWrite Off ZTest LEqual Cull Off
            Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "SilkPaint.cginc"
            float _WindTime;
            struct Stroke {
                float4 pos:SV_POSITION;
                float4 tint:COLOR;
                float4 data:TEXCOORD0;
                float2 seed:TEXCOORD1;
            };
            Stroke vert(appdata_full v){
                Stroke o;
                float4 shape=v.texcoord1;
                float2 p=v.texcoord.xy;
                float3 eye=UnityObjectToViewPos(v.vertex.xyz);
                if(shape.y<15.5){
                    float2 d=p*float2(shape.w,1);
                    float s=sin(shape.z),c=cos(shape.z);
                    eye.xy+=float2(d.x*c-d.y*s,d.y*c+d.x*s)*shape.x;
                }
                o.pos=mul(UNITY_MATRIX_P,float4(eye,1));
                o.data=float4(p,shape.y,shape.z);
                o.seed=float2(shape.w,dot(v.vertex.xyz,float3(.63,.29,.37)));
                o.tint=v.color;
                float depth=-eye.z;
                // Leave the crosshair and the near side of the player's silhouette readable.
                float2 ndc=o.pos.xy/max(.01,o.pos.w);
                float peripheral=smoothstep(.06,.34,dot(ndc,ndc));
                o.tint.a*=smoothstep(.83,2.79,depth);
                o.tint.a*=lerp(.61,1.,max(peripheral,smoothstep(4.,7.5,depth)));
                if(shape.x>.001){
                    float limit=(shape.y>=3.5 && shape.y<=12.5)?13.:3.68;
                    o.tint.a*=smoothstep(.42*limit,limit,depth/shape.x);
                }
                return o;
            }
            float edge(float x,float w,float s){return 1-smoothstep(w,w+s,abs(x));}
            float bead(float2 q,float2 pos,float2 span){
                float2 d=(q-pos)/span;
                return 1-smoothstep(.78,1.1,dot(d,d));
            }
            float4 frag(Stroke i):SV_Target {
                float2 p=i.data.xy;
                float k=i.data.z;
                float2 a=abs(p);
                float phase=i.data.w;
                float u=p.x,r2=dot(p,p),d=sqrt(r2);
                // Mesh colours are authored as sRGB swatches. The translucent mesh
                // shares a linear target with the forest and the HDR sky.
                float3 dye=i.tint.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                dye=lerp(dye,dye*dye,.92);
                #endif
                float time=_WindTime;
                float body=0,lit=0,aura=0;
                UNITY_BRANCH
                if(k>17.5){
                    // Bent translucent silk. The raised fold and fine gold ribs are
                    // evaluated in each feather's local coordinates, even in a dive.
                    float f=sin(u*3.141593);
                    float vane=.5+.5*cos(69*u-6.7*a.y+phase);
                    float fil=.5+.5*sin(17*a.y+2.3*sin(u*5.7+phase)-4*u);
                    float rim=edge(a.y-.865,.038,.072);
                    float mid=edge(a.y,.029,.089);
                    float sweep=pow(saturate(.5+.5*cos(8.4*u+phase-5.1*time)),7.);
                    float taper=smoothstep(0,.36,f+.19)*(1-smoothstep(.87,1.,a.y));
                    body=(.38+.17*fil+.11*vane+.23*sweep)*taper;
                    lit=(.94*rim+.56*mid+.32*sweep+.073*vane)*taper;
                    dye*=.67+.28*f+.23*p.y+.28*fil;
                    aura=(rim+.55*mid)*.16*taper;
                } else if(k>15.5){
                    // A stroke splits into fine broken fibres along its outside edge.
                    float flow=phase+u*10.-time*4.7;
                    float x=p.y+.041*sin(2.1*flow+.7*sin(14.*u));
                    float fil=sin(38.*x+1.37*sin(flow*.84)+u*6.);
                    float fibre=smoothstep(-.47,.83,fil+cos(13.*x-u*9.)*.51);
                    float envelope=1-smoothstep(.21,1.,abs(x));
                    float core=exp2(-23.*x*x);
                    float glint=pow(.5+.5*sin(flow+1.4*sin(u*7.)),8.);
                    float thread=edge(x+.56+.084*sin(u*5.+phase),.021,.076);
                    body=(.21+.44*fibre)*envelope+.41*core;
                    lit=.61*core+.64*thread+.46*glint*envelope;
                    dye*=.76+.34*fibre+.16*p.y;
                    aura=.17*envelope+.15*thread+.16*core;
                    if(k>16.5){
                        body=.85*exp2(-6.*p.y*p.y);
                        lit=core*.56+thread*.25;
                        aura=.24*envelope;
                    }
                } else if(k<1.5){
                    float dust=exp2(-6.8*r2)*saturate(1.-r2);
                    aura=(k<.5?.81:.38)*dust;
                    lit=exp2(-37.*r2);
                    body=.13*dust;
                } else if(k<3.5){
                    float shaft=edge(a.x*(1.+14.*a.y),.026,.073)*(1.-smoothstep(.04,.98,a.y));
                    float barMask=edge(a.y*(1.+13.*a.x),.024,.066)*(1.-smoothstep(.0,.97,a.x));
                    float heart=exp2(-71.*r2);
                    body=saturate(shaft+barMask+heart);
                    lit=body; aura=.41*exp2(-5.8*r2)+.42*heart;
                } else if(k<5.5){
                    float x=p.x+.19*p.y*p.y;
                    float taper=1.-smoothstep(.78,1.,abs(p.y));
                    float halfW=sqrt(saturate(1.-p.y*p.y))*(.46+.18*p.y);
                    float cut=1.-smoothstep(.78,.87,p.y-.78*abs(x));
                    float fill=edge(x,halfW-.059,.08)*cut*taper;
                    float seam=edge(x,.011,.037);
                    float bark=.5+.5*sin(22*x+8*p.y+2.3*x*p.y);
                    body=fill*(.58+.12*bark);
                    lit=fill*(.06+.12*bark+.26*seam+.34*p.y);
                    dye*=.69+.31*p.y+.29*bark;
                    aura=.19*exp2(-3.6*r2);
                } else if(k<7.5){
                    float x=p.x/(k<6.5?.92:max(.3,.63-p.y*.3));
                    float rr=length(float2(x,p.y));
                    float gloss=bead(float2(x,p.y),float2(-.27,.36),float2(.18,.108));
                    body=(1-smoothstep(.79,.91,rr))*(.15+.67*pow(saturate(rr),3));
                    lit=edge(rr-.78,.021,.094)*.88+gloss;
                    aura=.23*exp2(-4.*r2);
                } else if(k<8.5){
                    float flutter=.63+.36*sin(time*17.+i.seed.y);
                    float2 q=float2(a.x/flutter,p.y-.17*a.x);
                    float wing=bead(q,float2(.48,.29),float2(.47,.34))+
                               bead(q,float2(.31,-.28),float2(.29,.29));
                    float eye=bead(q,float2(.67,.33),float2(.139,.099));
                    float ribs=.5+.5*sin(23.*(q.x*.51-q.y));
                    body=wing*(.68+.25*ribs)+bead(q,0,float2(.06,.32));
                    lit=eye+.23*body;
                    aura=.34*exp2(-4.*r2);
                } else if(k<12.5){
                    // Crystal, split down the middle into differently lit facets.
                    float border=a.x*2.18+a.y;
                    float gem=1-smoothstep(.89,1.,border);
                    float side=step(0.,p.x+.13*p.y);
                    dye*=.47+.53*side+.23*p.y;
                    body=.74*gem;
                    lit=gem*(.08+.21*side+.56*edge(border-.84,.049,.07));
                    aura=.29*exp2(-4.*r2);
                } else {
                    // A radial seal. Six angular branches, an inset diamond
                    // and interrupted rings. Thin strokes widen in the distance.
                    float angle=atan2(p.y,p.x+.00001);
                    float theta=abs(frac(angle*.95492966+.5)-.5)*1.047198;
                    float2 q=d*float2(cos(theta),sin(theta));
                    float w=clamp(fwidth(d),.009,.055);
                    float barMask=edge(q.y,.008,w)*edge(q.x-.4,.36,w);
                    float forks=edge(q.y-(q.x-.384)*.79,.011,w)*edge(q.x-.516,.137,w);
                    float hex=edge(q.x-.34,.009,w);
                    float ring=edge(d-.788,.006,w)+edge(d-.91,.01,w)*smoothstep(.12,.31,theta);
                    float tip=edge(abs(q.x-.786)+1.6*q.y-.127,.01,w);
                    body=saturate(barMask+forks+hex+ring+tip);
                    lit=.58*body;
                    aura=.17*body+.14*exp2(-3.*r2);
                }
                float alpha=i.tint.a;
                float fill=saturate(body+.44*lit);
                float3 shade=lerp(lerp(SilkDye(dye),dye,.55),float3(1.,.991,.944),saturate(lit*lit)*.8);
                float3 color=(shade*fill+(dye+.11)*aura+lit*lit*dye*.27)*alpha;
                clip((fill+aura)*alpha-.002);
                return float4(color,saturate(fill+.14*aura)*alpha);
            }
            ENDCG
        }
    }
}
