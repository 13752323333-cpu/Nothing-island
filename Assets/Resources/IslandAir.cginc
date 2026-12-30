#ifndef KONG_ISLAND_AIR
#define KONG_ISLAND_AIR
#include "SilkPaint.cginc"
float _IslandPresence,_IslandNumber,_MistDistance,_LocalRadius;
float3 _IslandSky,_IslandMist,_IslandLight,_IslandSun,_Traveller,_TeaLamp,_IslandOrigin;
sampler2D _WoodlandGaps;
float _SunPath,_AerialWeight;
// Integrate a smooth height profile along the sight line. A ridge seen from
// above is clearer than the same path through low valley haze. This runs on
// world surfaces, including distant meshes without a camera depth pass.
float AirColumn(float3 p,float d){
    float2 heights=float2(_WorldSpaceCameraPos.y,p.y);
    float2 ends=exp2(-max(heights-7.,0.)*.012);
    float mid=exp2(-max(0.,.5*(heights.x+heights.y)-7.)*.012);
    float density=(ends.x+4.*mid+ends.y)/6.;
    float path=max(0.,d-15.)*(.37+.63*density);
    float nearClarity=lerp(.48,1.,smoothstep(15.,82.,d));
    return (1.-exp2(-path*.0083))*nearClarity*_AerialWeight;
}
float3 Skyline(float3 dir,float warm){
    float night=saturate(1.-abs(_IslandNumber-5.))*_IslandPresence;
    float3 sky=lerp(float3(.382,.508,.621),float3(.545,.694,.831),smoothstep(-.69,.12,dir.y));
    sky+=_IslandLight*(.018+.096*warm);
    // The redwood and lantern forests have a coloured sky even at noon.
    float climate=saturate(_IslandNumber)*_IslandPresence;
    sky=lerp(sky,_IslandMist*.81+_IslandSky*.19,.45*climate);
    return lerp(sky,float3(.263,.337,.514)+_IslandLight*.055*warm,night);
}
float3 LoseChroma(float3 c,float loss){
    float grey=dot(c,float3(.244,.657,.099));
    return lerp(c,grey,saturate(loss));
}
float4 _PorchA,_PorchB,_GardenBeacon;
float PaperLight(float3 p,float4 lamp){
    float3 v=p-lamp.xyz;
    float r2=dot(v,v);
    float fade=saturate(1-r2*.058);
    return lamp.w*fade*fade/(.61+r2);
}
float IslandShadow(float3 p){
    // Project along the local sun direction, so that the pools of light
    // line up across bark, rocks, ground and water even when the view rotates.
    float2 projected=p.xz-p.y*_IslandSun.xz/max(.27,_IslandSun.y);
    return tex2D(_WoodlandGaps,projected*.053).a;
}
// Only the length of the sight line inside the local forest can fill with
// dense mist. Beyond its rim, keep the neighbouring island's own colours.
float LocalMist(float3 p){
    float distanceToRim=length(p.xz-_IslandOrigin.xz)-_LocalRadius;
    return _IslandPresence*(1-.78*smoothstep(1,21,distanceToRim));
}
// One atmospheric path for the hanging gardens, crowns and ground.
// Local mist takes over near the forest. Keep the first 18 metres clear.
float3 FlightAir(float3 c,float3 p,float d){
    float3 dir=(p-_WorldSpaceCameraPos)/max(.01,d);
    float light=pow(saturate(dot(dir,_IslandSun)),5);
    float3 air=lerp(float3(.34,.479,.507),float3(.628,.698,.697),smoothstep(-.82,.21,dir.y));
    air+=_IslandLight*(.19*light+.035);
    float extinction=1-exp(-max(0,d-18)*lerp(.00242,.0041,smoothstep(150,435,d)));
    float low=smoothstep(6,77,-p.y)*smoothstep(22,98,d);
    float weight=1.-LocalMist(p);
    UNITY_BRANCH if(_AerialWeight>.001 && d>13. && weight>.001){
        float column=AirColumn(p,d);
        // Use the existing extinction as a floor rather than stacking a
        // second full fog pass on water, distant terrain and the cloud deck.
        float target=column*(.83+.14*smoothstep(72.,290.,d));
        extinction=max(extinction,target);
        air=lerp(air,Skyline(dir,light),.79*column);
        c=LoseChroma(c,.29*column*weight);
    }
    return lerp(c,air,saturate(max(extinction,low))*weight);
}
float3 IslandAir(float3 c,float3 p,float d){
    float m=LocalMist(p);
    if(m<.001)return c;
    float3 local=p-_IslandOrigin;
    float gap=IslandShadow(p);
    float fire=step(3.5,_IslandNumber)*(1-step(4.5,_IslandNumber));
    float night=step(4.5,_IslandNumber)*(1-step(5.5,_IslandNumber));
    float grove=1-step(.5,_IslandNumber);
    float cloud=1-smoothstep(4,18,local.y);
    float noon=lerp(.30,1,smoothstep(.18,.94,gap));
    float highlight=smoothstep(.68,1.3,max(c.r,max(c.g,c.b)));
    // Grade only forest surfaces. The player and light seeds have separate shaders.
    float3 shade=lerp(float3(.492,.565,.624),float3(.442,.534,.56),grove);
    shade=lerp(shade,float3(.32,.44,.65),night);
    float3 filtered=lerp(shade,shade+_IslandLight*lerp(.34,.16,night),noon);
    // Cool undergrowth and broad patches of light connected by narrow sun flecks.
    // Use the same projected canopy for the soil, trunks, leaf tips and pond.
    float forest=1-step(5.5,_IslandNumber);
    float opening=smoothstep(.38,.79,gap);
    float edge=1-smoothstep(21,64,d);
    filtered+=forest*edge*(float3(.038,.05,.049)+_IslandLight*(.071+.298*opening)*lerp(1,.53,night));
    float3 result=c*filtered;
    result+=float3(.015,.022,.029)*saturate(1-c.g*1.3);
    result=lerp(result,c*.93,highlight*.68);
    if(_IslandNumber==2)result*=float3(.86,1.09,1.058);
    if(_IslandNumber==3)result=result*float3(1.08,.978,1.063)+float3(.048,.009,.05)*(1-noon);
    if(_IslandNumber==1)result*=float3(1.145,1.018,.852);
    if(fire>.5){
        float3 delta=p-_TeaLamp;
        result+=float3(1,.55,.22)*(.17+result)*2.34/(.81+dot(delta,delta));
    }
    // Two local pools of light per island. Never tint a travelling camera.
    float glow=PaperLight(p,_PorchA)+PaperLight(p,_PorchB);
    float3 paper=lerp(float3(1,.633,.265),float3(.509,.798,.91),night);
    if(_IslandNumber==3)paper=float3(1,.43,.38);
    result+=paper*(.29+result)*glow*1.23;
    // Only the current landmark illuminates the bank. No extra realtime lights.
    float3 offset=p-_GardenBeacon.xyz;
    float r2=dot(offset,offset);
    float pool=saturate(1-r2/122);
    result+=paper*(.29+result)*_GardenBeacon.w*pool*pool*6.14/(1.6+r2);
    // Keep the near silhouette crisp. Cooler, low fog lies between trunks,
    // with intermittent warm light through the high branches.
    float bank=(1-smoothstep(.25,4.9,local.y))*smoothstep(6,30,d);
    float veil=1-exp(-pow(max(0,d-6)/max(1,_MistDistance),1.45));
    float3 fog=lerp(_IslandMist*.76,_IslandMist,cloud);
    fog+=bank*float3(.048,.051,.049);
    float3 ray=(_WorldSpaceCameraPos-p)/max(d,.01);
    float angle=pow(saturate(dot(-ray,_IslandSun)),3);
    float shafts=smoothstep(.43,.98,gap)*smoothstep(3,23,d)*cloud*(1-.88*night);
    float mist=saturate(veil*.97+bank*.107);
    result=lerp(result,fog,mist);
    float3 unlitAir=result;
    result+=_IslandLight*shafts*(.012+.071*angle+.034*fire)*(1-veil);
    // Air between the crowns is warmer in the direction of the sun.
    // Integrate a second sample inside the sight line, never on the lens.
    float path=smoothstep(3,25,d)*(1-veil*.86);
    float volume=smoothstep(.25,.91,IslandShadow(p+ray*min(4.7,d*.24)));
    float silver=night*pow(saturate(dot(-ray,_IslandSun)),7);
    float scatter=path*volume*(.24+.76*volume)*(.39+.61*cloud);
    float lit=lerp(.071,.19,angle)+.05*fire;
    result+=_IslandLight*scatter*lerp(lit,.043+silver*.19,night);
    result+=_IslandLight*path*angle*(.105+.064*fire);
    float glade=path*opening*volume*(.56+.44*angle)*forest;
    result+=_IslandLight*glade*lerp(.164,.081,night);
    // Keep the original approximation for visitors without a shadow atlas.
    result=lerp(result,unlitAir,.76*_SunPath);
    UNITY_BRANCH if(_AerialWeight>.001 && d>13.){
        float column=AirColumn(p,d);
        float existing=saturate(mist);
        // Retain each island's characteristic near colour. Match a common
        // blue-grey horizon as the distance through the local air increases.
        float3 horizon=Skyline(-ray,angle);
        float balance=column*(.56+.211*existing);
        result=LoseChroma(result,column*.31);
        result=lerp(result,horizon,balance*(1.-.27*night));
    }
    return lerp(c,result,m);
}
#endif
