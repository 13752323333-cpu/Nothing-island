#ifndef KONG_SILK_PAINT
#define KONG_SILK_PAINT
// Material-space pigments. Preserve differences between old wood, flowers
// and leaves by working before night light, mist and aerial perspective.
float3 SilkLeaf(float3 c){
    float green=max(0.,c.g-c.r);
    float blue=max(0.,c.b-c.r);
    float3 leaf=c+float3(.31*green+.089*blue,-.114*green,-.076*green);
    float y=dot(c,float3(.278,.609,.113));
    float petal=max(0.,c.r-c.g);
    leaf=lerp(leaf,y*float3(1.065,1.,.927),.063+.19*smoothstep(.172,.682,petal));
    return max(0.,leaf);
}
float3 SilkCoat(float3 c){
    float y=dot(c,float3(.274,.61,.116));
    float green=max(0.,c.g-c.r);
    float3 fur=c+green*float3(.233,-.045,-.067);
    fur*=float3(1.014,.984,.965);
    return lerp(fur,y*float3(1.047,1.,.95),.106);
}
// Keep the warning hue and the dark lines inside a particle. Halo energy
// is controlled separately, before premultiplied alpha compositing.
float3 SilkDye(float3 c){
    float y=dot(c,float3(.257,.63,.113));
    float jade=min(max(0.,c.g-c.r),max(0.,c.b-c.r));
    c+=float3(.174,.011,-.12)*jade;
    c=lerp(c,y*float3(1.,.926,.811),.121);
    float peak=max(c.r,max(c.g,c.b));
    return c*float3(.986,.954,.897)/(1.+.73*max(0.,peak-.847));
}
#endif
