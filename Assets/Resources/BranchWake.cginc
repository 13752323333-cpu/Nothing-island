#ifndef ISLAND_BRANCH_WAKE
#define ISLAND_BRANCH_WAKE
// Local player only. Foliage bends in world space so the instanced trees
// keep their shared materials. Only the visible pass screens out leaves.
float4 _BranchWake;
float3 PartLeaves(float3 world){
    float3 delta=world-_BranchWake.xyz;
    float d2=dot(delta,delta);
    float push=saturate(1-d2*.36)*_BranchWake.w;
    return world+delta*(.38*push*push);
}
void ClearCanopy(float3 world,float2 pixel){
    float3 v=world-_WorldSpaceCameraPos;
    UNITY_BRANCH if(dot(v,v)<20 && _BranchWake.w>.01){
        float3 ray=_BranchWake.xyz-_WorldSpaceCameraPos;
        float t=dot(ray,v)/max(.001,dot(ray,ray));
        float3 side=v-ray*saturate(t);
        float fade=(1-smoothstep(.13,1.02,dot(side,side)))*(1-smoothstep(.94,1.18,t));
        float pattern=frac(52.982*frac(dot(floor(pixel),float2(.06711056,.00583715))));
        clip(pattern-.83*fade);
    }
}
#endif
