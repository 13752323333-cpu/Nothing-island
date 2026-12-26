#ifndef KONGLING_MARINE_WATER
#define KONGLING_MARINE_WATER
// x is vertical displacement, yz the exact surface gradient, w curvature.
// Spatial frequencies in radians per metre, deep water dispersion w²=gk.
float4 GravityTrain(float2 p,float time,float2 dir,float k,float a,float phase){
    float theta=dot(p,dir)*k-sqrt(9.81*k)*time+phase;
    float s,c;sincos(theta,s,c);
    return float4(a*s,a*k*c*dir,-a*k*k*s);
}
float4 SeaWaves(float2 p,float time){
    return GravityTrain(p,time,float2(.8,.6),.46,.235,0)
         + GravityTrain(p,time,float2(.96,-.28),.79,.102,1.43)
         + GravityTrain(p,time,float2(-.6,.8),1.37,.049,4.1)
         + GravityTrain(p,time,float2(.28,.96),2.14,.026,2.7);
}
float2 Capillary(float2 p,float t){
    return GravityTrain(p,t,float2(.6,-.8),5.21,.011,.3).yz
         + GravityTrain(p,t,float2(.96,.28),9.45,.004,5.1).yz
         + GravityTrain(p,t,float2(-.8,.6),16.32,.002,1.8).yz;
}
float WaterFresnel(float mu){
    // Normal incidence reflectance for air against seawater.
    return .0204+.9796*pow(saturate(1-mu),5);
}
float3 WetRay(float3 air){
    float2 h=air.xz/1.333;
    return float3(h.x,sqrt(saturate(1-dot(h,h))),h.y);
}
// Overlapping ray bundles focus at different depths. Project through
// the moving surface rather than scrolling a pattern on individual meshes.
float FocusedLight(float2 hit,float depth,float t){
    float4 wave=SeaWaves(hit,t);
    float2 p=hit-wave.yz*min(depth,17)*.29;
    float4 local=SeaWaves(p,t);
    float fold=abs(1+local.w*min(depth+1.4,16)*.55);
    float narrow=abs(.45+local.w*3.7+dot(Capillary(p,t),float2(.88,.45)));
    float aa=min(.33,fwidth(fold)*.67);
    float net=1-smoothstep(.012,.14+aa,min(fold,narrow));
    return (net/(1+aa*8)+.23*saturate(1-fold))*exp(-depth*.043);
}
#endif
