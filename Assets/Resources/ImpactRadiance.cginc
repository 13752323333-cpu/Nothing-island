//UNITY_SHADER_NO_UPGRADE
#ifndef KONGLING_RADIANCE
#define KONGLING_RADIANCE
// The two brightest nearby discharges. A zero inverse radius disables a
// light completely, including editor views and unlit studio portraits.
float4 _InkLampA, _InkLampB, _InkLightA, _InkLightB;
float3 InkSpill(float3 position,float3 normal,float3 baseColor,float4 source,float4 power){
    float3 to=source.xyz-position;
    float d2=dot(to,to);
    float v=saturate(1.-d2*source.w);
    float incident=saturate(.36+.64*dot(normal,to*rsqrt(.025+d2)));
    float gloss=incident*incident;
    float energy=v*v*(.16+.84*incident)/(.71+1.3*(1.-v));
    return power.xyz*energy*(.24+.72*baseColor+.22*gloss*gloss);
}
float3 InkLit(float3 c,float3 p,float3 n){
    if(_InkLampA.w<=0.)return c;
    float3 light=InkSpill(p,n,c,_InkLampA,_InkLightA);
    if(_InkLampB.w>0.)light+=InkSpill(p,n,c,_InkLampB,_InkLightB);
    return c+light/(1.+1.16*light);
}
#endif
