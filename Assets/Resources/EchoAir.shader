Shader "Kongling/EchoAir" {
 SubShader {
  Tags {"Queue"="Transparent+8" "RenderType"="Transparent" "IgnoreProjector"="True"}
  Pass {
   ZWrite Off Cull Off Blend SrcAlpha One
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float _EchoClock;
   float4 _Cavern,_Resonance;
   struct io {
       float4 pos:SV_POSITION;
       float4 color:COLOR;
       float2 uv:TEXCOORD0;
       float2 fog:TEXCOORD1;
       float3 rel:TEXCOORD2;
   };
   io vert(appdata_full v){
       io o;
       float kind=v.texcoord.x;
       float3 w=mul(unity_ObjectToWorld,v.vertex).xyz;
       float t=_EchoClock;
       float3 q=w-float3(_Cavern.x,0,_Cavern.y);
       if(kind<1.5){
           if(kind>.5){
               w+=float3(.42*sin(1.26*t+q.y),.49*cos(.83*t+q.z),.32*sin(.83*t+q.x));
           }
           w+=unity_CameraToWorld._m00_m10_m20*v.texcoord1.x+unity_CameraToWorld._m01_m11_m21*v.texcoord1.y;
           o.uv=sign(v.texcoord1.xy);
       }else o.uv=v.texcoord1.xy;
       o.pos=mul(UNITY_MATRIX_VP,float4(w,1));
       o.color=v.color;o.rel=q;
       o.fog=float2(length(w-_WorldSpaceCameraPos),kind);
       return o;
   }
   float4 frag(io i):SV_Target{
       float d=i.fog.x,k=i.fog.y;
       float2 p=i.uv;
       float t=_EchoClock;
       float hall=clamp(floor((i.rel.z-6.)/42.),0.,3.);
       float4 window=saturate(1.-abs(hall-float4(0,1,2,3)));
       float answer=dot(window,_Resonance);
       float a;
       if(k<1.5){
           float s=saturate(1.-dot(p,p));
           a=k<.5?.22*pow(s,3.):pow(s,2.)*(.65+.34*sin(t*2.1+i.rel.z));
       }else{
           float x=saturate(1.-p.x*p.x);
           float y=saturate(1.-p.y*p.y);
           if(k<2.5){
               float beam=.83+.17*sin(p.x*20+sin(3*p.x)+.35*t);
               float bands=.69+.31*sin(18*p.x+.8*sin(12*p.x+2*p.y+.18*t));
               a=(.135+.095*answer)*x*x*sqrt(y)*beam*bands;
           }else if(k<3.5){
               float cascade=.67+.33*sin(41*p.x+3.1*sin(26*p.x+4*p.y+3.7*t)+.67*sin(89*p.x));
               a=.45*cascade*x*sqrt(y)*(.75+.25*sin(36*p.y+10*t+2*sin(8*p.x)));
           }else{
               // Firefly trails. Keep a lit core as the room settles.
               float stream=.5+.5*cos(13.*p.y-1.42*t+3.*i.rel.x);
               a=(.24+.56*stream*stream)*x*x*y*(.55+.45*answer);
           }
       }
       a*=smoothstep(.25,2,d)*(1-smoothstep(16,62,d))*(.93+.1*answer);
       return float4(i.color.rgb,a);
   }
   ENDCG
  }
 }
}
