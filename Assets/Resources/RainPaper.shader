Shader "Kongling/RainPaper" {
 SubShader {
    Tags {"Queue"="Geometry+19" "RenderType"="Opaque"}
    Cull Off
    CGINCLUDE
    #include "UnityCG.cginc"
    #include "Kiln.cginc"
    float _TimeAtWater;
    float4 _Visitor;
    // A window behind the visitor must never fill the near plane when the
    // camera orbits. Evaluate its centre as a unit in both colour and depth.
    void sight(){
        if(_Visitor.w<.5)return;
        float3 v=_Visitor.xyz-_WorldSpaceCameraPos;
        float3 w=unity_ObjectToWorld._m03_m13_m23-_WorldSpaceCameraPos;
        float along=saturate(dot(w,v)/max(.01,dot(v,v)));
        clip(length(w)-1.24);
        clip(length(w-along*v)-(.67+.79*along));
    }
    // Only move the pinned pieces. Do this in the depth pass too, otherwise
    // moving ears, fins and fingers leave holes against the cloud layer.
    void play(inout appdata_full v){
        float joint=v.texcoord.y;
        if(joint<.5)return;
        float t=_TimeAtWater;
        float2 pivot=v.texcoord1.xy;
        float2 delta=v.vertex.xy-pivot;
        float a=0;
        if(joint<1.5) a=.059*sin(2.31*t);                            // hem
        else if(joint<2.5) a=.39*pow(saturate(cos(2.57*t)),12);      // ears
        else if(joint<3.5) a=.15*(sin(t*2.28)-.17);                 // answering hand
        else if(joint<4.5) a=.16*sin(t*2.16+8*pivot.x);             // lamp
        else if(joint<5.5){
            a=.19*sin(2.51*t)+.079*cos(3.37*t);
            pivot+=float2(.151*sin(.95*t),.086*cos(1.9*t));         // silver fish
        }else if(joint<6.5) a=-.062*sin(2.1*t);                     // canopy
        else if(joint<7.5) a=.43*pow(saturate(cos(3.5*t)),4);       // bird
        else delta.x+=.043*sin(t*2.1+delta.y*13)*saturate(4*delta.y); // steam
        float s,c;
        sincos(a,s,c);
        float2x2 rot=float2x2(c,-s,s,c);
        v.vertex.xy=pivot+mul(rot,delta);
        v.normal.xy=mul(rot,v.normal.xy);
    }
    ENDCG
    Pass {
        CGPROGRAM
        #pragma target 3.0
        #pragma vertex vert
        #pragma fragment frag
        float _Listening;
        float3 _Glass;
        struct io{
            float4 pos:SV_POSITION;
            float3 world:TEXCOORD0;
            float3 local:TEXCOORD1;
            float3 normal:TEXCOORD2;
            float kind:TEXCOORD3;
            float3 tint:COLOR;
        };
        io vert(appdata_full v){
            io o;
            play(v);
            o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
            o.pos=UnityObjectToClipPos(v.vertex);
            o.normal=UnityObjectToWorldNormal(v.normal);
            o.local=v.vertex.xyz;
            o.kind=v.texcoord.x;o.tint=v.color.rgb;
            return o;
        }
        float hash(float2 p){
            float3 a=frac(p.xyx*float3(.1031,.103,.0973));
            a+=dot(a,a.yzx+33.33);
            return frac((a.x+a.y)*a.z);
        }
        float fibrous(float2 p){
            float2 u=frac(p);
            u=u*u*(3-2*u);
            float2 i=floor(p);
            return lerp(lerp(hash(i),hash(i+float2(1,0)),u.x),
                lerp(hash(i+float2(0,1)),hash(i+1),u.x),u.y);
        }
        float4 frag(io i):SV_Target{
            sight();
            float3 view=_WorldSpaceCameraPos-i.world;
            float d=length(view);
            view/=max(.001,d);
            float3 n=normalize(i.normal+.00001);
            if(dot(view,n)<0)n=-n;
            float edge=pow(1-saturate(dot(view,n)),3);
            float3 l=normalize(float3(.54,.76,-.38));
            float glint=pow(saturate(dot(l,reflect(-view,n))),26);
            float lit=.36+.64*saturate(dot(n,l)*.74+.24);
            float2 p=i.local.xy;
            float r=length(p);
            float k=i.kind;
            float t=_TimeAtWater;
            float3 c=i.tint;
            if(k<.5){
                c=Kiln(26.,i.tint,i.local,n,view,l,float3(.98,.888,.712),t,_Listening,d);
                c+=float3(.128,.082,.049)*(1-smoothstep(.69,.9,r));
            }else if(k<2.5){
                float veins=.63*fibrous(p*float2(63,228))+.37*fibrous(p*float2(250,92));
                float swirls=fibrous(p*6+float2(t*.049,0));
                float flicker=.032*sin(t*2.81)+.017*cos(t*4.2);
                float ell=length((p+float2(.23,-.13))*float2(.94,1.04));
                float bloom=exp2(-4*ell*ell);
                float3 amber=lerp(float3(.626,.276,.136),float3(1,.831,.512),saturate(.96-r*r+flicker));
                amber+=float3(.43,.34,.25)*bloom;
                float3 indigo=lerp(float3(.101,.222,.265),float3(.477,.714,.692),saturate(.79-p.y*.73));
                indigo+=float3(.51,.52,.35)*exp2(-11*dot(p-float2(-.27,.33),p-float2(-.27,.33)));
                c=k<1.5?amber:indigo;
                c*=.832+.143*swirls+.196*veins;
                c*=1-.45*smoothstep(.585,.753,r);
                c+=_Listening*.106;
                float2 q=p*14+float2(sin(t*.24),t*.87);
                float dust=hash(floor(q));
                c+=(1-smoothstep(.013,.089,length(frac(q)-.5)))*smoothstep(.82,.98,dust)*.45;
            }else if(k<3.5){
                c=lerp(c,Kiln(30.,c,i.local,n,view,l,float3(.97,.873,.71),t,.63,d),.67);
            }else if(k<4.5){
                c+=.092*float3(.68,.77,.92)*fibrous(float2(6*p.x+t*.12,48*p.y));
            }else if(k<5.5){
                c*=1.09+.044*sin(t*3.1);
            }else c=_Glass*(.69+.33*lit)+.44*edge+.28*glint;
            return float4(lerp(c,float3(.27,.46,.5),.78*smoothstep(7,34,d)),1);
        }
        ENDCG
    }
    // The same theatre hangs inside the cloud bell during the confession.
    // It must contribute depth there just like the rope around it.
    Pass {
        Tags {"LightMode"="ShadowCaster"}
        ZWrite On
        CGPROGRAM
        #pragma target 3.0
        #pragma vertex vert
        #pragma fragment frag
        #pragma multi_compile_shadowcaster
        struct v2f { V2F_SHADOW_CASTER; };
        v2f vert(appdata_full v){
            v2f o;
            play(v);
            TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
            return o;
        }
        float4 frag(v2f i):SV_Target{ sight(); SHADOW_CASTER_FRAGMENT(i) }
        ENDCG
    }
 }
}
