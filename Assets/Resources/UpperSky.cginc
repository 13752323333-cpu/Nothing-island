#ifndef KONGLING_HIGH_SKY
#define KONGLING_HIGH_SKY
static const float3 Morning=float3(.402,.233,.885);
float3 ClearAir(float3 ray){
    float y=ray.y;
    float sun=saturate(dot(ray,Morning));
    float3 horizon=lerp(float3(.72,.843,.956),float3(1,.804,.649),pow(sun,5));
    float3 blue=lerp(float3(.076,.489,.785),float3(.038,.14,.42),smoothstep(.05,.94,y));
    float3 c=lerp(horizon,blue,smoothstep(-.124,.534,y));
    // High, windswept ice clouds. Wrap the azimuth without a seam.
    float2 arc=ray.xz/max(.01,length(ray.xz));
    float curl=dot(arc,float2(5.37,4.31));
    float field=sin(curl*2+sin(curl*5)*.2)*.033+y;
    float band=sin(field*38+curl*2)+.56*sin(field*77+curl)+.39*cos(field*183-.94*curl);
    float silk=smoothstep(1,2.12,band)*smoothstep(.12,.33,y)*(1-smoothstep(.39,.72,y));
    c=lerp(c,float3(.967,.884,.837),silk*(.041+.059*sun));
    c+=float3(1,.68,.26)*(.155*pow(sun,12)+.26*pow(sun,114));
    c+=float3(1,.94,.68)*(.95*smoothstep(.99905,.99938,sun)+.32*pow(sun,428));
    float2 stars=floor(ray.xz*398);
    float pin=frac(sin(dot(stars,float2(21.74,67.63)))*6543.2);
    c+=float3(.55,.79,1)*smoothstep(.998,1,pin)*smoothstep(.47,.97,y)*.41;
    return c;
}
#endif
