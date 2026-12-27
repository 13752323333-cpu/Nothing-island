#ifndef ISLAND_BRANCH_WAKE
#define ISLAND_BRANCH_WAKE
#include "YieldingLeaves.cginc"

float4 _BranchWake;
float4 _AnimalPortrait;
// Clear the line to the chest only. Keep seed heads behind the subject,
// floor plants at its feet, and plants on either side of the picture.
void ClearPortrait(float3 fromEye,float2 pixel){
    float3 ray=_AnimalPortrait.xyz-_WorldSpaceCameraPos;
    float t=dot(ray,fromEye)/max(.0001,dot(ray,ray));
    if(t<=0 || t>=.983)return;
    float3 side=fromEye-t*ray;
    float width=max(.012,(.27+.96*t)*_AnimalPortrait.w);
    float edge=dot(side,side)/(width*width);
    float fade=1-smoothstep(.69,1.22,edge);
    fade*=1-smoothstep(.874,.983,t);
    clip(1.-fade-.00001-frac(52.982*frac(dot(floor(pixel),float2(.06711,.00584)))));
}
float2 BranchRoot(float3 basePoint){
    float2 offset=basePoint.z>.5?basePoint.xy:float2(0,0);
    return mul(unity_ObjectToWorld,float4(offset.x,0,offset.y,1)).xz;
}
// Both characters move the plant, including in the shadow caster. Only
// the local camera needs to part the fringe between the boom and the face.
float3 OpenLeaves(float3 p,float2 root,float flex,float height){
    UNITY_BRANCH if(_WakeActors>.5 && flex>.01){
        float3 a=p-_BrushNow.xyz;
        float3 b=p-_BrushGuest.xyz;
        UNITY_BRANCH if(dot(a,a)<121 || (_WakeActors>1.5 && dot(b,b)<121)){
            p=LeanAround(p,root,_BrushNow,flex,1.11);
            if(_WakeActors>1.5)p=LeanAround(p,root,_BrushGuest,flex,1.11);
            #if !defined(UNITY_PASS_SHADOWCASTER)
            float3 target=_BrushNow.xyz+float3(0,1.27,0);
            p=PartNearLens(p,root,target,flex,height);
            // Fold the near edge along the same side as the leaf base. A
            // very wide fan can still cross the lens after the first bend.
            float3 fromEye=p-_WorldSpaceCameraPos;
            float3 ray=target-_WorldSpaceCameraPos;
            float t=dot(fromEye,ray)/max(.001,dot(ray,ray));
            float3 side=fromEye-ray*saturate(t);
            float3 right=UNITY_MATRIX_V[0].xyz;
            float lead=dot(float3(root.x,0,root.y)-_WorldSpaceCameraPos,right);
            float3 fold=right*lead-.43*UNITY_MATRIX_V[1].xyz;
            fold*=rsqrt(max(.01,dot(fold,fold)));
            float f=flex*(1-smoothstep(.89,1.14,t))*(1-smoothstep(.63,3.4,dot(side,side)));
            p+=fold*(f*clamp(.94-dot(side,fold),0.,1.48));
            #endif
        }
    }
    return p;
}
float3 PartLeaves(float3 world,float2 root){
    float3 push=PlantContact(world);
    world.xz+=push.xy*.42;
    world.y-=.076*push.z;
    return OpenLeaves(world,root,1,1.46);
}
float3 PartLeaves(float3 world){
    return PartLeaves(world,unity_ObjectToWorld._m03_m23);
}
// Only remove a remaining triangle that straddles the narrow sightline.
// Applying screen-door alpha to a whole crown leaves a stippled face.
void ClearCanopy(float3 world,float2 pixel){
    float3 v=world-_WorldSpaceCameraPos;
    UNITY_BRANCH if(_AnimalPortrait.w>0){ClearPortrait(v,pixel);return;}
    UNITY_BRANCH if(dot(v,v)<36 && _WakeActors>.5){
        float3 focus=_BranchWake.w>.5?_BranchWake.xyz:_BrushNow.xyz+float3(0,1.28,0);
        float3 ray=focus-_WorldSpaceCameraPos;
        float t=dot(ray,v)/max(.001,dot(ray,ray));
        float3 side=v-ray*saturate(t);
        float3 right=UNITY_MATRIX_V[0].xyz;
        float w=dot(side,right);
        // Follow the head and shoulders, leaving a small margin at the
        // near plane. The canopy itself is already clear of the body.
        float y=dot(side,UNITY_MATRIX_V[1].xyz);
        float h=y+max(0.,min(.82*t,-y));
        if(t>=0 && t<1.025)clip(w*w+h*h-lerp(.007,.32,saturate(t*t)));
    }
}
#endif
