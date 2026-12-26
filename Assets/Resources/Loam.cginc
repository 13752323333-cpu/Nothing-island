#ifndef KONGLING_LOAM
#define KONGLING_LOAM
#include "Contact.cginc"
sampler2D _Loam;
sampler2D _WaysideSoil;
float4 _WaysideWindow;

// Two independently filtered scales. Rotate the second normal back to the
// ground frame to keep the glint on the sunward side of a chip. All data is
// sampled in world metres so triangle seams and duplicated islets disappear.
float3 SoilFinish(float3 c,float3 p,float3 n,float3 light,float shadow,
                  float2 bed,float dist,float3 mineral){
    float amount=1-smoothstep(11,37,dist);
    float2 uv=p.xz*.42553;
    float4 soil=tex2D(_Loam,uv);
    float4 grain=tex2D(_Loam,float2(.8*uv.x+.6*uv.y,.8*uv.y-.6*uv.x)*3.13+.27);
    float2 detail=grain.rg*2-1;
    float2 slope=soil.rg*2-1+float2(.8*detail.x-.6*detail.y,.8*detail.y+.6*detail.x)*.59;
    float2 field=p.xz*_WaysideWindow.z+_WaysideWindow.xy;
    float4 verge=tex2D(_WaysideSoil,field)*_WaysideWindow.w*(1.-smoothstep(64.,81.,p.y));
    float wet=max(smoothstep(.003,.21,bed.x),verge.a*(.77+.29*grain.b));
    float chips=saturate(.93*soil.a+.43*grain.a);
    float path=max(bed.y,verge.g);
    float trail=smoothstep(.16,.88,path+(soil.b-.5)*.66+(.5-grain.b)*.25);
    float moss=saturate(verge.b*(1.-path)*(.34+.57*soil.b+.21*grain.b));
    c*=lerp(1.,float3(.91,1.139,.867),moss);
    float exposed=saturate(1-smoothstep(.58,.92,n.y)+chips*(.61+.3*trail));
    float3 dirt=min(.58,c*float3(.73,.48,.32)+min(1,.24+1.47*c.g)*mineral);
    c=lerp(c,dirt,trail*.82);
    float3 gravel=lerp(float3(.24,.23,.22),float3(.55,.515,.42),grain.b);
    c=lerp(c,gravel*(.43+c*1.38),exposed*amount*.7);
    float3 normal=normalize(n+float3(slope.x,0,slope.y)*(.66+.32*chips)*amount);
    float sun=saturate(dot(normal,light));
    float diffuse=(sun-saturate(dot(n,light)))*(.41+.57*shadow);
    float cavity=.89*(soil.b-.5)+.48*(grain.b-.5);
    c*=max(.38,1+amount*(cavity+diffuse+.12*chips));
    float3 v=normalize(_WorldSpaceCameraPos-p);
    float nh=saturate(dot(normal,normalize(light+v)));
    float gloss=pow(nh,lerp(23,93,wet));
    float fresnel=pow(1-saturate(dot(normal,v)),4);
    c*=1-.21*wet;
    c+=amount*(float3(.98,.88,.7)*gloss*shadow*(.016+.047*chips+.22*wet)+
        wet*fresnel*float3(.065,.125,.144));
    float groundShade=1.-verge.r*(.334+.115*(1.-soil.b));
    return c*groundShade*ShadeAtFeet(p);
}
#endif
