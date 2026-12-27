Shader "Kongling/CloudKoi" {
 SubShader {
    Tags {"RenderType"="Opaque" "DisableBatching"="True"}
    CGINCLUDE
    #include "UnityCG.cginc"
    float4 _Shoal; // wing clock, tail clock, glide, proximity
    float4 _KoiTint;
    float2 fan(float2 p,float a){
        float s,c;sincos(a,s,c);
        return float2(p.x*c-p.y*s,p.x*s+p.y*c);
    }
    void Flutter(inout appdata_full v){
        float k=v.texcoord.x;
        float3 q=v.vertex.xyz;
        if(k>1.5 && k<3.5){
            float side=q.x<0?-1.:1.;
            float spread=saturate((abs(q.x)-.224)*.867);
            float phase=_Shoal.x-spread*1.263+.173*q.z;
            float lift=side*(.091+(.18+.472*_Shoal.z)*sin(phase));
            float2 root=float2(side*.218,-.063);
            q.xy=root+fan(q.xy-root,lift);
            v.normal.xy=fan(v.normal.xy,lift);
            q.z-=spread*.154*abs(sin(phase));
        }
        float h=smoothstep(.07,1.95,.19-q.z);
        float wave=sin(_Shoal.y+.186+q.z*1.787);
        float angle=.516*h*wave;
        q.x+=h*wave*(.394+.28*_Shoal.z);
        q.y+=h*(.089*cos(_Shoal.x*.56+q.z)+.058*_Shoal.w);
        v.normal.xz=fan(v.normal.xz,angle);
        v.vertex.xyz=q;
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
        #include "CreatureEye.cginc"
        struct io {
            float4 pos:SV_POSITION;
            float3 p:TEXCOORD0;
            float3 local:TEXCOORD1;
            float3 n:TEXCOORD2;
            float3 uv:TEXCOORD3;
            float3 color:COLOR;
            SHADOW_COORDS(4)
        };
        io vert(appdata_full v){
            io o;
            o.local=v.vertex.xyz;
            Flutter(v);
            o.p=mul(unity_ObjectToWorld,v.vertex).xyz;
            o.pos=UnityObjectToClipPos(v.vertex);
            o.n=UnityObjectToWorldNormal(v.normal);
            o.uv=float3(v.texcoord.x,v.texcoord1.xy);o.color=v.color.rgb;
            TRANSFER_SHADOW(o)
            return o;
        }
        float4 frag(io i):SV_Target{
            float3 view=_WorldSpaceCameraPos-i.p;
            float d=length(view);clip(d-.138);
            view/=max(.012,d);
            float3 n=normalize(i.n+float3(.00001,.00001,0.));
            if(dot(n,view)<0.)n=-n;
            float3 sun=normalize(_IslandSun+float3(.01,.03,.01));
            float light=saturate(.477+.523*dot(n,sun));
            float facing=saturate(dot(n,view));
            float rim=pow(1.-facing,2.61);
            float detail=1.-smoothstep(6.,29.,d);
            float k=i.uv.x;
            float2 uv=i.uv.yz;
            float3 q=i.local;
            float3 c=SilkCoat(i.color);
            float spec=.16,transmit=0.;
            if(k<1.5){
                float print=smoothstep(.094,.397,c.r-c.g);
                float spot=.47+.24*sin(q.z*21.8+cos(q.y*8.2)+q.x*10.37)+.213*sin(q.z*5.31-q.y*27.01);
                float pale=(1.-smoothstep(.236,.331,spot))*(1.-smoothstep(.342,.62,q.z));
                c=lerp(c,_KoiTint.rgb*(.671+.492*c.r),.91*print);
                // Two rows interlock; scales follow the rest pose, so a
                // beating tail cannot slide the mother-of-pearl highlights.
                c=lerp(c,float3(.961,.826,.671),.796*pale);
                float z=(q.z+.226)*11.63;
                float column=floor(z);
                float2 cell=float2(frac(z),frac(q.y*9.61+.5*column)-.5);
                float r=length(cell*float2(.83,1.06));
                float band=1.-smoothstep(.022,.092,abs(r-.611));
                float flank=detail*smoothstep(-1.,-.41,q.z)*(1.-smoothstep(.216,.442,q.z));
                c=lerp(c,float3(.977,.803,.489),flank*.571*band);
                c*=1.+.07*flank*cos((r-.77)*5.41);
                spec=.272;
            }else if(k<5.5){
                if(k<2.5 || k>3.5){
                    float t=uv.y;
                    float rays=pow(.5+.5*cos(50.265*uv.x),5.);
                    c*=.876+.173*rays+.066*sin(19.*t);
                    float hem=(1.-smoothstep(.009,.041,abs(t-.872-.042*sin(uv.x*25.13))));
                    c=lerp(c,float3(.94,.756,.427),hem*.691);
                }
                transmit=.113+.11*rim+.037*_Shoal.w;
            }
            float gloss=pow(saturate(dot(n,normalize(sun+view))),28.);
            float shade=SHADOW_ATTENUATION(i);
            float3 result=c*(lerp(float3(.494,.453,.46),float3(1.,.959,.865),light)+.199*light*_IslandLight);
            result*=.79+.21*shade;
            result+=spec*gloss*shade*_IslandLight+transmit*c+float3(.174,.118,.066)*rim;
            if(abs(k-7.)<.3)result=creatureEye(uv,i.color,facing,0.);
            return float4(IslandAir(FlightAir(result,i.p,d),i.p,d),1.);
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
            io o;Flutter(v);
            TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
            return o;
        }
        float4 frag(io i):SV_Target{SHADOW_CASTER_FRAGMENT(i)}
        ENDCG
    }
 }
}
