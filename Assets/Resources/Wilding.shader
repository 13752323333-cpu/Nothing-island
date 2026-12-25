Shader "Kongling/Wilding" {
 SubShader { Tags {"RenderType"="Opaque" "Queue"="Geometry+4"}
 Pass { Tags {"LightMode"="ForwardBase"} Cull Off
 CGPROGRAM
 #pragma target 3.0
 #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 #include "AutoLight.cginc"
 #include "IslandAir.cginc"
 float _Breeze,_GroveCalm;
 float4 _BrushNow,_BrushNear,_BrushGuest;
 struct io {
    float4 pos:SV_POSITION;
    float3 world:TEXCOORD0;
    float3 n:TEXCOORD1;
    float3 blade:TEXCOORD2;
    float3 tint:COLOR;
    SHADOW_COORDS(3)
 };
 float2 yieldTo(float3 p,float4 stepAt){
    float3 v=p-stepAt.xyz;
    return v.xz*(1-smoothstep(.04,1.17,dot(v,v)))*saturate(.31+stepAt.w);
 }
 io vert(appdata_full v){
    io o;
    float3 p=v.vertex.xyz;
    float h=max(0,v.texcoord1.x),flex=v.texcoord1.y;
    float d=distance(p,_Traveller);
    float fade=smoothstep(13,19,d);
    float wave=sin(dot(p.xz,float2(.75,.36))-_Breeze*1.46+.82*sin(.63*_Breeze+p.z*.84));
    float2 touch=yieldTo(p,_BrushNow)+yieldTo(p,_BrushNear)*.59+yieldTo(p,_BrushGuest);
    p.xz+=flex*h*(float2(.129,.056)*wave*(1-.87*_GroveCalm)+touch*1.48);
    p.y-=h*flex*min(.57,dot(touch,touch)*1.74);
    p.y-=fade*(h+.13);
    o.world=p;o.n=v.normal;o.tint=v.color.rgb;o.blade=float3(v.texcoord.xy,fade);
    o.pos=mul(UNITY_MATRIX_VP,float4(p,1));
    TRANSFER_SHADOW(o);return o;
 }
 float4 frag(io i):SV_Target{
    clip(.999-i.blade.z);
    float3 eye=_WorldSpaceCameraPos-i.world;
    float d=length(eye);eye/=max(d,.001);
    float3 n=normalize(i.n);
    float3 L=normalize(_IslandSun);
    float shadow=SHADOW_ATTENUATION(i);
    float mid=abs(i.blade.x-.5);
    float edge=smoothstep(.34,.48,mid);
    float ribs=cos((i.blade.y-mid*.27)*93);
    float vein=(1-smoothstep(.014,.062,mid)+.14*ribs)*(1-smoothstep(1.1,5,d));
    float green=1-smoothstep(.7,.99,i.tint.r);
    float base=lerp(.43,.97,1-green)+green*.74*smoothstep(.02,.95,i.blade.y);
    float back=pow(saturate(dot(-eye,L)),4);
    float lit=.46+.54*abs(dot(n,L));
    float3 c=i.tint*base*(float3(.51,.69,.76)+_IslandLight*(lit+.66*back)*shadow);
    c+=i.tint*(.14*vein+.12*edge)*base;
    c+=_IslandLight*pow(saturate(dot(n,normalize(L+eye))),24)*shadow*.135;
    c=lerp(c,c*(.65+shadow*.48),green);
    return float4(IslandAir(c,i.world,d),1);
 }
 ENDCG
 }
 }
}
