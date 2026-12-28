#ifndef KONG_VISTA_FADE
#define KONG_VISTA_FADE
// Interleaved gradient noise in physical pixels. A fixed mask avoids
// flicker at rest. A pair uses half-open intervals to prevent depth seams.
float VistaNoise(float2 pixel){
    return frac(52.982*frac(dot(floor(pixel),float2(.06711056,.00583715))));
}
float4 _VistaCut;
void VistaClip(float2 pixel){
    if(_VistaCut.x+_VistaCut.y<=0)return;
    float n=VistaNoise(pixel);
    if(n<_VistaCut.x || n>=1.-_VistaCut.y)discard;
}
#endif
