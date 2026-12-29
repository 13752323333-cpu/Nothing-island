Shader "Kongling/Undertow" {
 SubShader {
    Tags {"Queue"="Transparent-5" "RenderType"="Transparent" "DisableBatching"="True"}
    Pass {
        ZTest LEqual ZWrite Off Cull Off
        Blend One OneMinusSrcAlpha
        Offset -1,-1
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #pragma target 3.0
        #include "UnityCG.cginc"
        float4 _Start,_Finish,_TimeMark,_Shade,_Radii;
        struct shape { float4 pos:SV_POSITION; float2 world:TEXCOORD0; };
        shape vert(appdata_full v){
            shape o;
            o.pos=UnityObjectToClipPos(v.vertex);
            o.world=mul(unity_ObjectToWorld,v.vertex).xz;
            return o;
        }
        float salt(float2 p){
            float3 v=frac(p.xyx*float3(.1031,.11369,.13787));
            v+=dot(v,v.yzx+19.19);
            return frac((v.x+v.y)*v.z);
        }
        float plume(float2 x){
            float2 q=floor(x),f=frac(x);f*=f*(3.-2.*f);
            return lerp(lerp(salt(q),salt(q+float2(1,0)),f.x),
                lerp(salt(q+float2(0,1)),salt(q+1.),f.x),f.y);
        }
        float4 frag(shape i):SV_Target{
            float2 p=i.world-_Shade.xy;
            float2 axis=_Shade.zw;
            float2 v=float2(dot(axis.yx*float2(1,-1),p),dot(p,axis));
            float r=dot(v*v,float2(.43,.17));
            float foot=exp2(-r*1.76);
            float darkness=foot*_Radii.z*_TimeMark.w*.74;
            float4 shadow=float4(.024,.012,.061,1.)*darkness;
            float a=_TimeMark.x,impact=_TimeMark.y;
            float mode=_Start.w;
            if((a<0. && impact<=0.) || mode<.5 || abs(mode-4.)<.1)return shadow;
            float2 rel=i.world-_Finish.xy;
            float w=max(.01,_Start.z);
            float dist=length(rel);
            float sdf=dist-w;
            float2 dir=_Finish.zw;
            float2 ray=_Finish.xy-_Start.xy;
            float walk=dot(i.world-_Start.xy,ray)/max(.002,dot(ray,ray));
            float f=dist/w;
            if(mode<1.5){
                sdf=max(sdf,_Radii.x*dist-dot(rel,dir));
            }else if(mode>2.5 && mode<3.5){
                sdf=length(i.world-_Start.xy-saturate(walk)*ray)-w;
                f=saturate(walk*.84+.16*(sdf+w)/w);
            }else if(mode>4.5){
                sdf=max(sdf,_Radii.y-dist);
                f=(w-dist)/(w-_Radii.y);
            }
            if(sdf>.11)return shadow;
            float u=saturate(a);
            float t=_TimeMark.z;
            float ripple=plume(i.world*1.59+.16*t);
            float mote=plume(i.world*5.8+float2(.2,ripple));
            float stain=.34+.46*ripple+.29*mote;
            float crest=1.-smoothstep(.014,.122,abs(f-u));
            float edge=1.-smoothstep(.015,.16,abs(sdf+.079+.052*(ripple-.5)));
            float inZone=1.-smoothstep(-.042,.009,sdf);
            float cracks=smoothstep(.68,.85,stain)*.47;
            float stepIn=smoothstep(.5,.97,u);
            float filled=1.-smoothstep(-.018,.1,f-u);
            float show=a<0.?impact:smoothstep(0.,.09,u);
            float3 amber=float3(1.,.49,.065);
            float3 hue=lerp(float3(.51,.02,.086),float3(.99,.115,.036),filled*.65+stepIn*.35);
            hue=lerp(hue,amber,crest*.53+edge*.43);
            hue=lerp(hue,float3(.14,.56,.83),_Radii.w);
            float opacity=inZone*show*saturate(.19+.1*stain+.19*stepIn+.145*filled+.4*edge+.2*crest);
            float hot=show*inZone*max(edge,crest)*(.64+.33*stepIn);
            return float4((hue*(.63+cracks)+amber*hot)*opacity,opacity)+shadow*(1.-opacity);
        }
        ENDCG
    }
 }
}
