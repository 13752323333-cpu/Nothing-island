#ifndef KONG_ISLAND_AIR
#define KONG_ISLAND_AIR
float _IslandPresence,_IslandNumber,_MistDistance;
float3 _IslandSky,_IslandMist,_IslandLight,_IslandSun,_Traveller,_TeaLamp;
float3 IslandAir(float3 c,float3 p,float d){
    float m=_IslandPresence;
    if(m<.001)return c;
    float night=step(4.5,_IslandNumber);
    float3 result=c*lerp(.62+.45*_IslandLight,float3(.43,.56,.76),night);
    if(_IslandNumber==0)result=lerp(result,dot(result,float3(.28,.57,.15))*.97,.25);
    if(_IslandNumber==2)result*=float3(.79,.96,.76);
    if(_IslandNumber==3)result=lerp(result,dot(result,float3(.29,.55,.16))*float3(1.09,.98,1),.39);
    if(_IslandNumber==4){
        float3 delta=p-_TeaLamp;
        result+=float3(1,.51,.18)*(.12+result)*1.76/(.86+dot(delta,delta));
    }
    float extinction=1-exp(-pow(max(0,d-5)/max(1,_MistDistance),1.52));
    float fog=extinction*lerp(.98,.87,night);
    return lerp(c,lerp(result,_IslandMist,fog),m);
}
#endif
