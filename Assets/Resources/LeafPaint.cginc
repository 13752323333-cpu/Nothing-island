#ifndef KONG_LEAF_PAINT
#define KONG_LEAF_PAINT
 sampler2D _OrchardCanopy;
 float2 OrchardLeaf(float4 branch,float d){
    float3 p=branch.xyz*.30;
    float3 n=cross(ddx(p),ddy(p));
    float3 w=n*n;w/=max(1.e-24,w.x+w.y+w.z);
    float3 a=tex2D(_OrchardCanopy,p.zy).rgb*w.x+tex2D(_OrchardCanopy,p.xz).rgb*w.y+
             tex2D(_OrchardCanopy,p.xy).rgb*w.z;
    clip(a.b-.39*branch.w*(1-smoothstep(14,33,d)));
    return a.rg/max(.39,a.b);
 }
#endif
