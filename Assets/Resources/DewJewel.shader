Shader "Kongling/Dew Jewel" {
 Properties {
    [HideInInspector] _DewTime("Day",Float) = 0
    [HideInInspector] _Flutter("Wing motion",Float) = 0
 }
 SubShader {
    Tags { "Queue"="Geometry" "RenderType"="Opaque" }
    Pass {
        Cull Off
        CGPROGRAM
        #pragma target 3.0
        #pragma vertex vert
        #pragma fragment frag
        #include "UnityCG.cginc"
        #include "LumenAtmosphere.hlsl"
        float _DewTime,_Flutter;
        struct io {
            float4 pos:SV_POSITION;
            float4 dye:COLOR;
            float3 normal:TEXCOORD0;
            float3 world:TEXCOORD1;
            float3 data:TEXCOORD2;
        };
        io vert(appdata_full v){
            io o;
            if(_Flutter>.01 && abs(v.vertex.x)>.002){
                // Each side folds about the insect's thorax. The veins and
                // rim share the same hinge as the coloured wing membrane.
                float beat=sin(_DewTime*(12.+_Flutter)+_Flutter*2.);
                float a=sign(v.vertex.x)*(.31+.74*beat);
                float s,c;sincos(a,s,c);
                float2x2 hinge=float2x2(c,-s,s,c);
                v.vertex.xz=mul(hinge,v.vertex.xz);
                v.normal.xz=mul(hinge,v.normal.xz);
            }
            o.pos=UnityObjectToClipPos(v.vertex);
            o.normal=UnityObjectToWorldNormal(v.normal);
            o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
            o.data=float3(v.texcoord.x,v.texcoord1.xy);
            if(o.data.x>7.5)o.data.yz=v.vertex.xy;
            o.dye=v.color;
            return o;
        }
        float4 frag(io i):SV_Target{
            if(_Flutter<.01)ClearNearLens(i.pos.xy,i.world);
            if(i.data.x>7.5){
                float2 p=i.data.yz*float2(.882,1.)-float2(0.,.056);
                float radius=length(p);
                float3 velvet=lerp(float3(.028,.091,.136),float3(.112,.354,.365),exp(-2.*dot(p-.12,p-.12)));
                float ring=1.-smoothstep(.0009,.0039,min(abs(radius-.823),abs(radius-.845)));
                float angle=atan2(p.y,p.x);
                float fade=saturate(.5+.81*sin(angle*3.+.5));
                velvet+=float3(.19,.156,.075)*ring*fade*fade;
                #ifndef UNITY_COLORSPACE_GAMMA
                    velvet=GammaToLinearSpace(velvet);
                #endif
                return float4(velvet,1.);
            }
            float3 v=normalize(lerp(UnityWorldSpaceViewDir(i.world),UNITY_MATRIX_V[2].xyz,unity_OrthoParams.w));
            float3 n=normalize(i.normal);
            if(dot(n,v)<0.)n=-n;
            float3 x=UNITY_MATRIX_V[0].xyz,y=UNITY_MATRIX_V[1].xyz;
            float3 l=normalize(v*.72+y*.69-x*.53);
            float light=saturate(dot(n,l));
            float upper=dot(n,y);
            float3 r=reflect(-v,n);
            float3 ref=float3(dot(r,x),dot(r,y),dot(r,v));
            float shine=saturate(dot(r,l));
            float rim=pow(1.-saturate(dot(n,v)),2.45);
            float3 base=i.dye.rgb;
            float3 c=base;
            float kind=i.data.x;
            if(kind<1.5){
                // Soft studio cards reflected in the rolled metal edges.
                float band=ref.y+.29*ref.x-.14*ref.z;
                float bright=.43+.53*smoothstep(-.21,.1,band)+.29*(1.-smoothstep(.07,.65,abs(band+.55)));
                float strip=1.-smoothstep(.024,.18,abs(band+.48));
                float soft=1.-smoothstep(.035,.42,abs(band-.52));
                float glint=pow(shine,38.)+.55*pow(saturate(dot(r,normalize(v*.26+x*.83+y*.38))),32.);
                c=base*bright+float3(1.,.91,.71)*(.43*strip+.27*soft+glint)+rim*.11;
            }else if(kind<2.5){
                float sheen=.5+.5*sin(4.2*ref.x+3.*ref.y);
                float3 shell=lerp(float3(.95,.72,.82),float3(.63,.92,1.),sheen);
                c=base*(.68+.25*light+.1*upper)+shell*(.19*rim+.17*pow(shine,5.))+.64*pow(shine,48.);
            }else if(kind<3.5){
                float flash=pow(shine,12.)+pow(saturate(dot(r,normalize(v*.64+x*.52-y*.44))),32.);
                float scatter=.5+.5*cos(ref.x*9.+ref.y*5.+ref.z*3.);
                float caustic=pow(saturate(.51+.49*cos(15.*ref.y-9.*ref.x)),8.);
                c=base*(.36+.55*scatter+.25*light)+float3(.39,.84,1.)*.26*rim+flash*.92;
                c+=base*base*.18*(1.-light)+caustic*float3(.31,.46,.54);
            }else if(kind<4.5){
                float rib=pow(1.-saturate(abs(i.data.y)),12.);
                c=base*(.76+.26*light+.10*upper)+.088*pow(shine,12.)+.14*rim+rib*.044;
            }else if(kind<5.5){
                float border=smoothstep(.75,.98,i.data.z)+1.-smoothstep(.02,.14,i.data.z);
                c=base*(.72+.39*light+.09*upper)+float3(.89,.87,.99)*(.095*border+.115*rim+.06*pow(shine,4.));
            }else if(kind<6.5){
                float vein=pow(1.-saturate(abs(i.data.y)),14.);
                c=base*(.96+.22*light)+.14*rim+.12*vein+.16*pow(shine,4.);
            }else c=base*1.18+.19*light;
            c=LumenLight(c,base,n,v,i.world,kind>5.5?.07:kind>4.5?.45:.18);
            #ifndef UNITY_COLORSPACE_GAMMA
                c=GammaToLinearSpace(max(0.,c));
            #endif
            return float4(c,1.);
        }
        ENDCG
    }
 }
}
