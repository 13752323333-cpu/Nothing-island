Shader "Kongling/Painted" {
 Properties { _Kind ("Surface", Float)=0 }
 SubShader { Tags { "RenderType"="Opaque" }
 Pass { Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float _Kind, _Dusk, _Breeze;
 struct v2f { float4 pos:SV_POSITION; float3 col:TEXCOORD0; float3 world:TEXCOORD1; };
 v2f vert(appdata_full v) {
    v2f o;
    float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
    if(_Kind==1) p.x+=.058*sin(_Breeze*2.4+p.x*1.2+p.z*.39);
    if(_Kind==2) p.y+=.14*sin(_Breeze*4.0+p.x*1.1);
    o.pos=mul(UNITY_MATRIX_VP,float4(p,1));o.world=p;
    o.col=v.color.rgb;
    return o;
 }
 float4 frag(v2f i):SV_Target {
    float d=distance(i.world,_WorldSpaceCameraPos);
    float fog=1-exp(-pow(d*.009,1.63));
    float3 cloud=lerp(float3(1,.955,.85),float3(.99,.659,.654),_Dusk);
    float3 mist=lerp(float3(.71,.884,.975),float3(.827,.624,.798),_Dusk);
    float3 c=i.col*lerp(float3(1.055,1.015,1.01),float3(1.06,.768,.854),_Dusk);
    if(_Kind==3)c=lerp(c*float3(.91,.95,1.08),cloud,.48);
    if(_Kind==4)c+=float3(.31,.22,.087);
    return float4(lerp(c,mist,min(.97,fog)),1);
 }
 ENDCG
 } } }
