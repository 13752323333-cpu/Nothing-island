#ifndef KONG_CREATURE_EYE
#define KONG_CREATURE_EYE
// Material-space corneal reflections. The upper lid casts a soft shadow,
// while the lower iris catches warm bounce from the ground.
float3 creatureEye(float2 q,float3 hue,float facing,float slit){
    float r=length(q);
    float aa=clamp(fwidth(r)*.77,.012,.13);
    float angle=atan2(q.y,q.x+.00001);
    float fibres=.061*cos(angle*39.+8.*r)+.046*sin(angle*68.-3.*r);
    float3 ink=float3(.088,.057,.072);
    float3 tint=hue*(.48+.62*saturate(.49-.73*q.y)+fibres*(1.-smoothstep(.022,.08,aa)));
    float3 iris=lerp(tint,ink,smoothstep(.806-aa,.94+aa,r));
    float2 pupil=(q-float2(0,.09))/lerp(float2(.62,.686),float2(.743,.354),slit);
    float core=1.-smoothstep(.94-aa,1.+aa,length(pupil));
    float3 c=lerp(iris,float3(.051,.047,.094),core);
    c*=1.-.55*smoothstep(.28,.82,q.y);
    c+=float3(.118,.182,.23)*smoothstep(.055,.84,q.y)*(1.-smoothstep(.76,.95,r));
    float glint=length((q-float2(-.306,.398))*float2(.88,1.04));
    float sparkDist=length(q-float2(.427,.174));
    float reflected=exp2(-115.*pow(abs(r-.779),2.))*saturate(-q.y-.27);
    c+=.36*reflected*float3(1,.86,.55);
    float glare=(1.-smoothstep(.121-aa,.159+aa,glint))+.73*(1.-smoothstep(.047-aa*.5,.069+aa*.5,sparkDist));
    c+=saturate(glare)*float3(.936,.882,.782);
    return c+float3(.076,.109,.128)*pow(1.-facing,4.);
}
#endif
