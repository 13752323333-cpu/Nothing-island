#ifndef KONG_LEAF_PAINT
#define KONG_LEAF_PAINT
 sampler2D _OrchardCanopy;
 float3 LilyDetail(float3 c,float2 uv,float3 n,float3 view,float3 sun,float shadow){
    float ray=uv.x*16+.12*sin(uv.y*8+uv.x*6.283);
    float mid=abs(frac(ray+.5)-.5);
    float main=1-smoothstep(.008,.064,mid);
    float fine=pow(saturate(cos((uv.y-mid*.18)*72)),6);
    float fade=1-smoothstep(.12,.58,fwidth(ray));
    float rim=smoothstep(.88,1,uv.y);
    float shine=pow(saturate(dot(n,normalize(view+sun))),45);
    c*=.85+.14*rim+fade*(.23*main+.08*fine);
    return c+float3(.71,.89,.96)*shadow*(.28*shine+.037*rim);
 }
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
