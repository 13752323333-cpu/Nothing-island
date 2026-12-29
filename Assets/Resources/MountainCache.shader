Shader "Kongling/MountainCache" {
 SubShader {
  Tags { "RenderType"="Opaque" }
  Cull Off
  Pass {
   Tags { "LightMode"="ForwardBase" }
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
   #include "UnityCG.cginc"
   #include "AutoLight.cginc"
   #include "Contact.cginc"
   #include "IslandAir.cginc"
   #include "VistaFade.cginc"
   float _Cliff;
   sampler2D _Loam;
    float4 _GateA,_GateB,_HeartA,_HeartB,_CaveLight,_CrestLamp,_EchoWarm;
    // Local light from the crystals and caps. Evaluate it on the rock
    // vertices so no extra pass or moving point lights are needed.
    float BasinLight(float3 q,float3 source){
        float3 v=q-source;
        return rcp(1.+1.3*dot(v,v));
    }
   struct IO {
       float4 pos:SV_POSITION;
       float3 q:TEXCOORD0;
       float3 p:TEXCOORD1;
       float3 n:TEXCOORD2;
       float3 tint:COLOR;
       float k:TEXCOORD3;
       SHADOW_COORDS(4)
        float pools:TEXCOORD5;
   };
   IO vert(appdata_full v){
       IO o;
       o.q=v.vertex.xyz;
       o.p=mul(unity_ObjectToWorld,v.vertex).xyz;
       o.pos=UnityObjectToClipPos(v.vertex);
       o.tint=v.color.rgb;
       o.n=UnityObjectToWorldNormal(v.normal);
       o.k=v.texcoord.x;
        o.pools=0.;
        if(_CaveLight.w>.5){
            o.pools=BasinLight(o.q,_GateA.xyz)+BasinLight(o.q,_GateB.xyz)
                   +BasinLight(o.q,_HeartA.xyz)+BasinLight(o.q,_HeartB.xyz);
        }
       TRANSFER_SHADOW(o)
       return o;
   }
   float4 frag(IO i):SV_Target{
       float3 n=normalize(i.n+.00001);
       float3 ray=_WorldSpaceCameraPos-i.p;
       float d=length(ray);
       // Static cave silhouettes last well beyond interactive objects.
       // The existing depth-tested cloud pass supplies the foreground mist.
       float2 band=lerp(float2(42.,67.),float2(194.,307.),_Cliff);
       float veil=smoothstep(band.x,band.y,d);
       if(veil>0 && VistaNoise(i.pos.xy)<veil)discard;
       float3 eye=ray/max(.001,d);
       n=dot(n,eye)<0?-n:n;
       float3 L=_IslandSun;
       float sun=SHADOW_ATTENUATION(i);
       float3 h=normalize(L+eye+.0001);
       float edge=pow(1.-saturate(dot(n,eye)),3.);
       float diffuse=saturate(dot(n,L));
       float gloss=saturate(dot(n,h));
       float3 tint=i.tint;
       float k=i.k;
       float2 uv=i.p.xz+i.p.y*float2(.57,.31);
       float4 soil=tex2D(_Loam,uv*.73);
       float fine=tex2D(_Loam,uv*3.7).b;
       float detail=1.-smoothstep(5.,24.,d);
       float grain=sin(i.q.y*157.+i.q.z*11.+3.*soil.b+1.4*sin(i.q.x*9.+soil.g*3.));
       if(k<.5){
           tint*=.98+.17*(soil.g-.5)+grain*.064*detail*(1.-smoothstep(.36,2.9,fwidth(i.q.y*157.)));
       }else if(k>3.5 && k<6.5){
           // Exposed rocks, moss, and the steep, thin leaves of the herb bed.
           float tide=sin(5.3*i.p.y+1.15*i.p.x+.74*i.p.z+soil.g*3.8);
           float lichen=smoothstep(.58,.84,soil.b*.62+fine*.27+n.y*.28);
           if(k<4.5){
               tint=lerp(tint,tint*float3(.72,1.17,.62),lichen*.82);
               float layer=i.q.y*4.62+.88*i.q.z+soil.r*1.13+.22*sin(i.q.x*1.16);
               float split=1.-smoothstep(.04,.29,abs(sin(layer)));
               tint*=1.+detail*(.12*split+.07*(fine-.42));
           }
           tint*=.86+.19*soil.g+.14*(fine-.35)*detail+.073*tide;
       }
       float3 c=tint*(float3(.46,.53,.59)*(.84+.22*n.y)+_IslandLight*(.21+.69*diffuse)*sun);
       if(k<3.5){
           float metal=1.-step(.25,abs(k-1.));
           float enamel=1.-step(.25,abs(k-2.));
           float stripe=saturate(.49+dot(reflect(-eye,n),float3(-.33,.77,.17)));
           float3 reflection=float3(1,.82,.48)*(.11+.41*stripe);
           c+=metal*reflection*(.37+.52*edge+.26*sun);
           c+=float3(.26,.46,.53)*enamel*(.6*edge+.17*stripe);
           c+=_IslandLight*(.023+metal*.68+enamel*.41)*pow(gloss,36.)*sun;
           c+=tint*(.10+.074*edge);
       }
       UNITY_BRANCH if(_CaveLight.w>.5 && k>3.5 && k<6.5){
           float depth=smoothstep(-2.7,-.7,i.q.z)*(1.-smoothstep(_CrestLamp.w-.72,_CrestLamp.w+.24,i.q.z));
           float vault=depth*(1.-smoothstep(1.43,2.75,abs(i.q.x)))*(1.-smoothstep(_CrestLamp.y-1.5,_CrestLamp.y,i.q.y));
           float relief=BasinLight(i.q,_CrestLamp.xyz);
           float speckle=.66+.34*sin(2.17*i.q.z+i.q.y*4.1+soil.b*3.);
           c=lerp(c,c*float3(.38,.46,.56),vault*.82);
           c+=_CaveLight.rgb*(i.pools*(.34+.17*tint)+.18*relief);
           c+=vault*(_CaveLight.rgb*.09*speckle+_EchoWarm.rgb*.11*BasinLight(i.q,float3(0,2.,0)));
           c+=_EchoWarm.rgb*(.33*relief*edge);
       }
       c*=ShadeAtFeet(i.p);
       if(abs(k-3.)<.2 || abs(k-7.)<.2)c=tint*(1.08+.16*edge)+float3(.10,.062,.016);
       if(abs(k-8.)<.2)c=tint*(.95+.18*n.y+.22*edge)+float3(.13,.09,.046);
       if(abs(k-9.)<.2){
           float flash=pow(saturate(dot(n,h)),24.);
           float facet=.5+.5*sin(i.q.y*5.6+11.*n.x+6.1*n.z);
           c=tint*(.62+.34*facet+.23*n.y)+float3(.74,.94,1.)*(.12+.28*edge+.42*flash);
       }
       if(abs(k-10.)<.2){
           float3 toVisitor=_Traveller-i.p;
           float near=1.-smoothstep(3.2,9.,length(toVisitor));
           float wave=.5+.5*sin(3.25*i.q.y+.8*i.q.x-1.6*_Time.y);
           c=tint*(.51+.13*edge+.16*wave+near*.43)+near*.13;
       }
       float3 fog=IslandAir(FlightAir(c,i.p,d),i.p,d);
       return float4(lerp(c,fog,smoothstep(.9,21.,d)),1.);
   }
   ENDCG
  }
  Pass {
   Tags { "LightMode"="ShadowCaster" }
   CGPROGRAM
   #pragma vertex cast
   #pragma fragment depth
   #pragma multi_compile_shadowcaster
   #include "UnityCG.cginc"
   struct ShadowIO { V2F_SHADOW_CASTER; };
   ShadowIO cast(appdata_base v){
       ShadowIO o;
       TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
       return o;
   }
   float4 depth(ShadowIO i):SV_Target{ SHADOW_CASTER_FRAGMENT(i) }
   ENDCG
  }
 }
}
