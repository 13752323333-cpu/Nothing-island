Shader "Kongling/DewSprig" {
 Properties { _WindTime ("Breeze", Float) = 0 }
 SubShader {
  Tags { "RenderType"="Opaque" }
  Cull Off
  Pass {
   Tags { "LightMode"="ForwardBase" }
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.5
   #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
   #include "UnityCG.cginc"
   #include "AutoLight.cginc"
   #include "IslandAir.cginc"
   float _WindTime;
   struct IO {
       float4 pos:SV_POSITION;
       float3 p:TEXCOORD0;
       float3 n:TEXCOORD1;
       float4 leaf:TEXCOORD2;
       float3 tint:COLOR;
       SHADOW_COORDS(3)
   };
   IO vert(appdata_full v){
       IO o;
       float3 q=v.vertex.xyz;
       float kind=v.texcoord.x;
       float scale=length(unity_ObjectToWorld._m01_m11_m21);
       float phase=_WindTime*1.83+dot(unity_ObjectToWorld._m03_m23,float2(.86,.41));
       // Equal displacements at equal heights keep every stem attached
       // to its flower. The root does not move, even on a steep bank.
       float2 breeze=float2(sin(phase),cos(phase*1.17))*.041;
       float h=max(q.y,0.);
       q.xz+=breeze*h*h;
       v.normal.y-=2.*h*dot(v.normal.xz,breeze);
       if(kind>5.5){
           q.y+=.036*sin(phase*1.56);
           if(scale<.94)q=0;
       }
       v.vertex.xyz=q;
       o.pos=UnityObjectToClipPos(v.vertex);
       o.p=mul(unity_ObjectToWorld,v.vertex).xyz;
       o.n=UnityObjectToWorldNormal(v.normal);
       o.leaf=float4(v.texcoord1.xy,kind,q.y);
       o.tint=v.color.rgb;
       TRANSFER_SHADOW(o)
       return o;
   }
   float4 frag(IO i):SV_Target {
       float3 v=_WorldSpaceCameraPos-i.p;
       float d=length(v);
       v/=max(d,.001);
       float3 n=normalize(i.n+.00001);
       n=dot(n,v)<0?-n:n;
       float nl=dot(n,_IslandSun);
       float sun=SHADOW_ATTENUATION(i);
       float k=i.leaf.z;
       float3 c=i.tint*(float3(.44,.53,.57)+sun*_IslandLight*(.27+.68*saturate(nl)));
       float rim=pow(1.-saturate(dot(n,v)),3.);
       if(k<1.5 || abs(k-4.)<.5){
           float x=abs(i.leaf.x);
           float t=i.leaf.y;
           float nearDetail=1.-smoothstep(2.8,10.,d);
           float rib=1.-smoothstep(.018,.085+fwidth(x),x);
           float veins=sin((t-x*.24)*36.);
           c*=1.+nearDetail*(.18*rib+.036*veins*(1.-x));
           c+=i.tint*(.16*rim+.22*sun*saturate(-nl))*(.3+.7*t);
           if(k>3.5)c+=i.tint*(.22+.1*x);
       }else if(abs(k-3.)<.5)c+=i.tint*.25;
       else if(k>4.5){
           float gloss=pow(saturate(dot(n,normalize(v+_IslandSun+.00001))),26.);
           c=i.tint*(k>5.5?1.14:.71)+rim*.21+gloss*.65;
       }
       c*=lerp(.51,1.,smoothstep(-.035,.34,i.leaf.w));
       return float4(lerp(c,IslandAir(c,i.p,d),.46),1);
   }
   ENDCG
  }
 }
}
