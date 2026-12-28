#ifndef KONG_CLOUD_WATER
#define KONG_CLOUD_WATER
// The cloud deck is composited with opaque land. Spring water and waterfalls
// draw later. Reuse its per-pixel transmittance instead of putting the entire
// valley back over the clouds. A pool reflection uses a different camera.
sampler2D _CloudWaterMask;
float4 _CloudWaterEye;
float WaterThroughCloud(float2 raster,float3 at){
    float3 eye=_WorldSpaceCameraPos;
    float3 error=eye-_CloudWaterEye.xyz;
    if(_CloudWaterEye.w<=0 || dot(error,error)>.01)return 1.;
    float d=distance(eye,at);
    float span=smoothstep(32.,91.,d);
    float below=smoothstep(9.,68.,eye.y-at.y);
    float low=1.-smoothstep(58.,153.,at.y);
    float fog=tex2D(_CloudWaterMask,raster/_ScreenParams.xy).a;
    float extinction=saturate(fog)*_CloudWaterEye.w*below*low*span;
    // In profile the last visible shoreline should merge into the ground
    // haze at the same distance as the terrain.
    float haze=smoothstep(319.,786.,d)*smoothstep(65.,122.,eye.y)*low;
    return (1.-extinction)*(1.-haze);
}
#endif
