Shader "Kongling/RainSignal" {
 SubShader {
    Tags { "Queue"="Transparent+15" "RenderType"="Transparent" }
    Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
    Pass {
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #pragma target 3.0
        #include "UnityCG.cginc"
        // x = age, y = restoration, z = burst, w = island phase
        float4 _Chorus;
        float3 _Dye;
        struct vary {
            float4 pos:SV_POSITION;
            float3 world:TEXCOORD0;
            float4 flow:TEXCOORD1;
            float2 cover:TEXCOORD2;
        };
        vary vert(appdata_full v){
            vary o;
            float h=v.texcoord.y;
            float branch=v.texcoord1.x;
            float t=_Chorus.x;
            float index=_Chorus.w;
            float clean=_Chorus.y;
            float a=v.texcoord.x*6.2831853;
            float radius=v.texcoord1.y;
            float helix=h*(5+branch*1.4)-t*(.49+.07*branch)+index;
            float2 bend=float2(sin(helix),cos(helix));
            float2 d=float2(cos(a),sin(a));
            float fold=.73+.23*sin(3*a+helix*2)+.12*sin(7*a-h*18+t*.57);
            float top=smoothstep(.4,1,h);
            float2 funnel=lerp(float2(1.2,1.2)+bend*.75,float2(.49,.49)+.08*bend,clean);
            float2 q=d*radius*lerp(fold,1,clean)*funnel;
            q*=1+_Chorus.z*exp(-8*abs(h-.22));
            q+=bend*(1-clean)*(.23+top*1.6);
            float3 local=float3(q.x,h,q.y);
            o.world=mul(unity_ObjectToWorld,float4(local,1)).xyz;
            o.pos=UnityWorldToClipPos(o.world);
            // Keep the column beyond the nearby canopy, even when the
            // player is standing in the spring that drives the effect.
            float range=length(_WorldSpaceCameraPos.xz-unity_ObjectToWorld._m03_m23);
            float side=abs(dot(normalize(_WorldSpaceCameraPos-o.world),float3(d.x,0,d.y)));
            o.cover=float2(range,side);
            o.flow=float4(a,h,branch,fold);
            return o;
        }
        float hash21(float2 q){
            float3 k=frac(q.xyx*float3(.1031,.11369,.13787));
            k+=dot(k,k.yzx+19.19);
            return frac((k.x+k.y)*k.z);
        }
        float noise2(float2 st){
            float2 a=floor(st),f=frac(st);
            f=f*f*(3-2*f);
            return lerp(lerp(hash21(a),hash21(a+float2(1,0)),f.x),
                lerp(hash21(a+float2(0,1)),hash21(a+1),f.x),f.y);
        }
        float4 frag(vary i):SV_Target {
            float t=_Chorus.x,clean=_Chorus.y;
            float a=i.flow.x,h=i.flow.y,b=i.flow.z;
            float d=length(i.world-_WorldSpaceCameraPos);
            float2 coord=float2(2*sin(a)+cos(a*2+h*7),11*h-t*.66);
            float n=noise2(coord+_Chorus.w);
            float f=noise2(coord*3.9-n+t*.07);
            float k=pow(.5+.5*sin(4*a-22*h+1.93*t+3*n),5);
            float g=pow(.5+.5*cos(11*a+17*h-1.4*t),18);
            float salt=pow(saturate(f*.83+n*.3),6);
            float light=saturate(.12+.36*k+.21*g+salt*1.24+.7*_Chorus.z);
            float density=smoothstep(.12,.81,n*.65+f*.28+.35*k);
            float3 dark=lerp(float3(.021,.016,.08),float3(.14,.08,.21),f)+_Dye*(.08*k+.18*salt);
            float3 sun=lerp(float3(.96,.43,.064),float3(1,.88,.46),.35+.45*n);
            sun+=light*float3(1,.96,.65)+.22*_Dye;
            float edge=smoothstep(0,.048,h)*(1-smoothstep(.43,.99,h));
            float alpha=lerp(.34,.17,clean)*(.062+density)*edge;
            if(b<.5)alpha=edge*(.24+light*.56);
            if(b>1.5)alpha*=.54;
            float rim=smoothstep(.04,.81,i.cover.y);
            float curl=.33+.67*smoothstep(.2,.79,n+.32*f-.09);
            alpha*=rim*curl*smoothstep(3,11,d)*(1-smoothstep(862,1132,d));
            float distant=smoothstep(21,60,i.cover.x);
            alpha*=lerp(distant,.065+.935*smoothstep(9,48,i.cover.x),clean);
            alpha*=1+.35*_Chorus.z;
            sun+=float3(.65,.6,.36)*pow(saturate(.24+.71*k+.45*g),4);
            float3 rgb=lerp(dark,sun,clean);
            rgb=lerp(rgb,float3(.62,.75,.89),.42*smoothstep(140,900,d));
            return float4(rgb,saturate(alpha));
        }
        ENDCG
    }
 }
}
