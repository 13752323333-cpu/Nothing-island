#ifndef KONGLING_WIND_TRACK
#define KONGLING_WIND_TRACK
// Player XZ, phase, visible length. Direction is the horizontal projection
// of WindMotes.Thread's unit axis, followed by its perpendicular.
float4 _WindTrack, _WindTrackAxis;
float3 WindTrackLight(float3 soil,float3 world,float grain){
    float patch=0;
    float2 offset=world.xz-_WindTrack.xy;
    float2 axis=_WindTrackAxis.xy;
    float z=dot(offset,axis)/max(.25,dot(axis,axis));
    float across=dot(offset,_WindTrackAxis.zw);
    UNITY_BRANCH if(z>0 && z<_WindTrack.w && abs(across)<3){
        float bend=sin(z*.49+_WindTrack.z)*.51+sin(z*.91)*.18;
        float bank=abs(across-bend)+.47*(.5-grain);
        float fade=smoothstep(0,1.8,z)*smoothstep(0,4,_WindTrack.w-z);
        patch=fade*(1-smoothstep(.21,1.94,bank))*(.68+.58*grain);
    }
    // Keep the local soil, shadow and litter under a warm pool of light.
    return soil+patch*(float3(.061,.044,.014)+soil*float3(.34,.24,.085));
}
#endif
