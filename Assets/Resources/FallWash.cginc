#ifndef KONG_FALL_WASH
#define KONG_FALL_WASH
// The silk wraps from pole to pole with a closed seam. Inked bands and
// a lotus motif stay in the weave as the viewer walks around the light.
float3 FoldedSilk(float2 uv,float3 dye,float grain,float rim,float d,float phase){
    float t=uv.x*6.283185;
    float y=uv.y;
    float fold=cos(t*12.);
    float knot=abs(y-.086*cos(6.*t));
    float edge=1.-smoothstep(.02,.074,abs(knot-.786));
    float stripe=1.-smoothstep(.016,.053,abs(abs(y)-.934));
    float petal=1.-smoothstep(.014,.065,abs(abs(y)-.29-.194*cos(t*9.)));
    float cloth=.824+.092*grain+.101*rim+.046*sin(phase);
    cloth*=.942+.057*fold+.11*exp2(-3.2*y*y);
    float inkBand=max(max(edge,stripe),petal*.43);
    float3 ochre=lerp(float3(.535,.226,.097),float3(.652,.407,.158),.5+.5*fold);
    return lerp(dye*cloth,ochre,inkBand*(1.-smoothstep(10.,29.,d))*.78);
}
float3 FallingSilk(float3 p,float2 uv,float3 lane,float shadow,float sun,float d){
    // Keep the speed continuous through each falling section. The first
    // impact foams again before spilling over the second rock shelf.
    float age=uv.y-_T*.57;
    float depth=p.y+_T*2.91;
    float side=p.x+.086*sin(5.12*age+2.17*p.x);
    float swell=brush(float2(side*1.674,depth*.53));
    float broad=brush(float2(side*4.32+.62*swell,depth*1.23));
    float flecks=brush(float2(side*18.73+1.18*broad,depth*3.59+.89*swell));
    float thread=brush(float2(side*39.7+flecks*1.4,age*12.4+broad));
    float braid=smoothstep(.49,.837,broad*.384+flecks*.31+thread*.269+lane.g*.077);
    float lip=exp2(-7.81*pow(abs(p.y-4.),2.));
    float hit=1.-smoothstep(.126,1.132,p.y+.42*(flecks-.5));
    float crest=smoothstep(8.98,9.71,p.y);
    float churn=.182*crest+.428*lip+.624*hit;
    float foam=saturate(churn*(.636+.783*flecks)+braid*.71+.077*lane.r);
    float3 body=lerp(float3(.148,.341,.349),float3(.472,.697,.637),
        .091+.459*swell+.326*broad+.097*lane.g);
    float3 veil=lerp(body,float3(.856,.868,.762),foam);
    float glimmer=.5+.5*sin(depth*16.4+p.x*3.+thread*1.78);
    veil+=float3(.113,.117,.084)*glimmer*thread*(1.-smoothstep(17.,62.,d));
    return veil*(.79+.127*shadow+.124*sun);
}
#endif
