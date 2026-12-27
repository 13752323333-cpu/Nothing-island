#ifndef KONGLING_WINDOWLIGHT
#define KONGLING_WINDOWLIGHT
// The shade and the copper cup are built into the room mesh. Shade the
// plaster, ornaments and their owner with the same two point sources.
float4 _PaperLamp,_ReadingLamp;
float WindowLight(float3 n,float3 delta){
    float r2=dot(delta,delta);
    float falloff=saturate(1.-r2*.071);
    float cosine=saturate(dot(n,delta)*rsqrt(.019+r2));
    return falloff*(.26+.74*cosine)/(.32+.94*r2);
}
float3 RoomGlow(float3 positionWS,float3 n,float time){
    float paper=WindowLight(n,_PaperLamp.xyz-positionWS)*(.865+.031*sin(time*1.52));
    float book=WindowLight(n,_ReadingLamp.xyz-positionWS)*(.536+.032*sin(time*5.24));
    return float3(1.,.635,.302)*(paper+book);
}
#endif
