#ifndef KONGLING_YIELDING_LEAVES
#define KONGLING_YIELDING_LEAVES
#include "Contact.cginc"

// Press a flexible surface out of the swept body volume. A shared holdfast
// keeps the midrib, both margins and flowers on the same side of the actor.
float3 LeanAround(float3 p,float2 root,float4 actor,float flex,float reach){
    float3 d=p-actor.xyz;
    d.y-=clamp(d.y,.18,1.86);
    float r2=dot(d,d);
    UNITY_BRANCH if(r2<3.42 && flex>.001){
        float2 stem=root-actor.xz;
        stem*=rsqrt(max(1,dot(stem,stem)));
        float2 bias=d.xz*.42+stem*1.13+float2(.006,.011);
        float2 outwards=bias*rsqrt(max(1e-6,dot(bias,bias)));
        float contact=(1-smoothstep(.62,2.85,r2))*(1-smoothstep(.26,1.16,abs(d.y)));
        float bend=flex*contact*max(0,reach+.17*actor.w-dot(d.xz,outwards));
        p.xz+=outwards*bend;
        p.y-=min(.26,.16*bend*bend);
    }
    return p;
}

// Bend a tuft coherently when the boom crosses its stems. Repelling
// individual vertices radially from the optical axis can pull the two
// margins of a single blade in opposite directions, stretching it across
// the face. Use one screen-side direction per holdfast instead.
float3 PartNearLens(float3 p,float2 root,float3 target,float flex,float height){
    float3 v=p-_WorldSpaceCameraPos;
    UNITY_BRANCH if(flex>0 && dot(v,v)<65){
        float3 ray=target-_WorldSpaceCameraPos;
        float t=dot(v,ray)/max(.001,dot(ray,ray));
        float3 side=v-ray*saturate(t);
        float3 right=UNITY_MATRIX_V[0].xyz;
        float lateral=dot(float3(root.x,0,root.y)-_WorldSpaceCameraPos,right);
        float3 down=-UNITY_MATRIX_V[1].xyz;
        float3 outwards=right*lateral+.43*down;
        outwards*=rsqrt(max(.01,dot(outwards,outwards)));
        float f=(1-smoothstep(.81,1.06,t))*(1-smoothstep(.54,4.,dot(side,side)));
        float width=1.21-.12*saturate(t);
        float3 offset=outwards*min(1.69,max(0,width-dot(side,outwards)))*flex*f;
        offset.y=max(offset.y,-.64*height);
        p+=offset;
    }
    return p;
}

float3 SwayFrond(float3 p,float2 root,float h,float2 current){
    float flex=smoothstep(.016,.83,h);
    p.xz+=current*smoothstep(.046,1.57,h);
    UNITY_BRANCH if(_WakeActors>.5){
        float3 local=p-_BrushNow.xyz;
        float3 guest=p-_BrushGuest.xyz;
        UNITY_BRANCH if(dot(local,local)<142 || (_WakeActors>1.5 && dot(guest,guest)<142)){
            float3 wake=PlantContact(p);
            // Swept drag decays over the preceding strokes. Short plants
            // flatten against the bottom instead of detaching at their roots.
            p.xz+=wake.xy*(.51*flex);
            p.y-=min(h*.73,.24)*wake.z;
            p=LeanAround(p,root,_BrushNow,flex,1.04);
            if(_WakeActors>1.5)p=LeanAround(p,root,_BrushGuest,flex,1.04);
            p=PartNearLens(p,root,_BrushNow.xyz+float3(0,1.17,0),flex,h);
        }
    }
    return p;
}
#endif
