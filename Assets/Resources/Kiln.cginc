#ifndef KONGLING_KILN
#define KONGLING_KILN

// Pigments are authored in display space. Keep grain in the object's space,
// including the glass, the swinging bells and the key rotating in the current.
float KilnHash(float3 p){
    p=frac(p*.1031);
    p+=dot(p,p.yzx+37.42);
    return frac((p.x+p.z)*p.y);
}
float KilnNoise(float3 p){
    float3 i=floor(p),f=frac(p);f=f*f*(3.-2.*f);
    float2 o=float2(0.,1.);
    float a=lerp(KilnHash(i),KilnHash(i+o.yxx),f.x);
    float b=lerp(KilnHash(i+o.xyx),KilnHash(i+o.yyx),f.x);
    float c=lerp(KilnHash(i+o.xxy),KilnHash(i+o.yxy),f.x);
    float d=lerp(KilnHash(i+o.xyy),KilnHash(i+1.),f.x);
    return lerp(lerp(a,b,f.y),lerp(c,d,f.y),f.z);
}
// A small inverted sky lives inside the calendar pearl. The view ray
// moves its image across the nacre when the swimmer circles the lotus.
float3 BellInPearl(float3 pearl,float3 ray,float t,float d){
    float2 p=ray.xy+float2(.038*sin(.83*t),.032*cos(.71*t));
    p.x+=.043*sin(4.3*p.y+.61*t);
    float antialias=min(.064,.007+.0036*d);
    float x=abs(p.x);
    float h=saturate((.44-p.y)*1.09);
    float flare=.301+.077*h+.161*pow(h,6.);
    float curve=.271+.143*sqrt(saturate(1.-p.x*p.x/.107));
    float hem=-.456+.038*cos(22.*p.x);
    float bell=1.-smoothstep(0.,antialias,max(x-flare,max(hem-p.y,p.y-curve)));
    float loop=1.-smoothstep(.024,.024+antialias,abs(length(p-float2(0,.513))-.123));
    float tongue=1.-smoothstep(.086,.086+antialias,length(p-float2(0,-.524)));
    float bellRim=1.-smoothstep(.017,.017+antialias,min(abs(p.y-hem-.069),abs(p.y-.17)));
    float ribs=pow(saturate(.5+.5*cos(p.x*41.)),6.);
    float3 bronze=lerp(float3(.183,.196,.39),float3(.745,.375,.158),
                      saturate(.14+.37*ribs+.23*h));
    bronze+=float3(.76,.477,.149)*bellRim;
    float zone=smoothstep(.24,.77,-ray.z)*max(loop,max(bell,tongue));
    return lerp(pearl,bronze+.077*pearl,zone*.68);
}
// Oiled brass, pale gold, kingfisher enamel, mother of pearl, red cord,
// dark wood, bast paper, living pearl, wick, soapstone, feathers, petals.
// Brass in a scene and brass on a tabletop share a highlight limit.
// Bring the whole triplet down together so a hot edge stays honey-coloured.
float3 FiredEdge(float3 c){
    float peak=max(c.r,max(c.g,c.b));
    float extra=max(0.,peak-.79);
    return c*((peak-extra+extra/(1.+2.83*extra))/max(.001,peak));
}
float3 Kiln(float k,float3 base,float3 p,float3 n,float3 v,float3 l,float3 tint,float time,float wake,float d){
    if(dot(v,n)<0)n=-n;
    float nV=saturate(dot(v,n));
    float edge=pow(1.-nV,3.);
    float tilt=dot(n,l);
    float light=saturate(.32+.73*tilt);
    float sky=saturate(.45+.55*n.y);
    float3 refl=reflect(-v,n);
    float h=saturate(dot(n,normalize(l+v+1e-5)));
    float glint=saturate(dot(refl,normalize(float3(-.73,.47,.56))));
    float horizon=pow(saturate(1.-abs(refl.y-.18)),9.);
    float near=1.-smoothstep(6.,19.,d);
    float coarse=KilnNoise(p*4.6);
    float fine=lerp(.5,KilnNoise(p*41.),near);
    float mottled=.65*coarse+.35*fine;
    float3 ambient=lerp(float3(.235,.264,.272),float3(.71,.747,.724),sky);
    float3 key=lerp(float3(1.,.869,.68),tint,.34);
    float3 diffuse=ambient*.78+key*(.34+.48*wake)*light;
    float3 color=base*diffuse*(.81+.32*mottled);
    float rough=.18+.36*coarse;
    if(k<27.5){
        // A broad sky reflection on the return, sharp sun on the chased edge.
        float raised=step(26.5,k);
        float bloom=smoothstep(.51,.78,mottled+.05*sin(p.y*27.))*(1.-.72*raised);
        float3 patina=lerp(base,float3(.118,.326,.278),bloom*.81);
        float scratch=sin(173.*p.y+coarse*9.+4.*sin(p.z*13.))*near;
        float fleck=smoothstep(.69,.86,coarse*.28+fine*.72)*near;
        float metal=pow(h,lerp(113.,28.,rough+bloom*.36));
        color=patina*(diffuse+.092*sky+.19*horizon)*(.75+.48*fine+.048*scratch-.24*fleck);
        color+=float3(.99,.795,.48)*(.61*metal+.36*pow(glint,47.)+.19*edge)*(.97-.56*bloom);
        color+=float3(.31,.46,.45)*(.11+.31*edge)*horizon;
        color=FiredEdge(color);
    }else if(k<29.5 || abs(k-33.)<.25 || abs(k-39.)<.25){
        float pearl=step(28.5,k);
        float3 film=.5+.5*sin(float3(.1,2.18,4.12)+nV*7.5+mottled*2.3+n.y*4.);
        float rings=sin(67.*length(p.xz)+coarse*9.-.27*p.y);
        color=lerp(color*.83,color*(.92+.049*rings*near)+film*(.093+.29*edge),pearl);
        float pool=smoothstep(.4,.94,mottled+.16*(1.-sky));
        color*=lerp(1.,.81,((1.-pearl)*pool));
        color+=pow(h,67.)*.53+pow(glint,34.)*.31;
        color+=float3(.61,.83,.841)*(.21*horizon+.27*edge);
        if(k>32.5)color+=base*(.19+.32*wake)+film*(.064+.06*sin(1.61*time));
        if(k>38.5)color=BellInPearl(color,refl,time,d);
    }else if(k<30.5){
        float braid=.5+.5*sin(115.*(p.x+p.z)+173.*p.y+coarse*2.);
        color*=.88+.17*braid*near;
        color+=float3(.96,.34,.124)*(.28*pow(h,12.)+.38*edge);
    }else if(k<31.5){
        float3 axis=abs(n);
        float u=axis.y>max(axis.x,axis.z)?p.z+.12*p.x:p.x+p.z*.57;
        float grain=sin(u*89.+p.y*4.7+coarse*4.+.68*fine);
        float cut=smoothstep(.79,.97,grain);
        color*=.782+.324*mottled+.081*near*grain-.069*near*cut;
        color+=float3(.86,.56,.267)*(.18*pow(h,28.)+.112*edge+.061*horizon);
    }else if(k<32.5){
        float warp=sin(p.y*144.)*sin((p.x+p.z)*132.);
        warp=warp*.51+fine-.5;
        color=base*(.74+.23*light+.19*mottled+.052*warp*near);
        color+=float3(.17,.114,.062)*edge;
    }else if(k<34.5){
        float pulse=.51+.29*sin(3.17*time+p.y*2.)+.20*sin(5.31*time-p.y);
        float fibre=lerp(1.,.89+.25*fine,near);
        color=base*(.71+.217*pulse+.38*wake)*fibre+float3(.47,.264,.109)*pow(nV,4.);
    }else if(k<35.5){
        float quartz=abs(frac(4.18*p.y+.19*sin(6.*p.x+2.*p.z)+.38*coarse+.16*fine)-.5);
        float fault=1.-smoothstep(.013,.065,quartz);
        float lichen=smoothstep(.54,.842,.62*coarse+.46*fine-.17*p.y);
        float chip=KilnNoise(p*73.+4.36);
        color=base*diffuse*(.57+.63*mottled+.204*chip-.173*fault*near);
        color=lerp(color,color*float3(.66,.92,.59),.79*lichen);
        color+=.041*edge+.084*pow(h,13.);
    }else{
        float fibre=.5+.5*sin(173.*p.x+114.*p.z+19.*sin(p.y*9.)+mottled*3.);
        color*=.92+.13*fibre*near;
        color+=float3(.691,.81,.987)*(.24*edge+.163*pow(h,15.));
        color+=base*(.13+.19*max(0.,-tilt));
    }
    return max(0.,color);
}
#endif
