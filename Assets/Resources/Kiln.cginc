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
    float3 ambient=lerp(float3(.28,.244,.339),float3(.66,.72,.79),sky);
    float3 key=lerp(float3(1.,.825,.574),tint,.34);
    float3 diffuse=ambient*.78+key*(.34+.48*wake)*light;
    float3 color=base*diffuse*(.81+.32*mottled);
    float rough=.18+.36*coarse;
    if(k<27.5){
        // A broad sky reflection on the return, sharp sun on the chased edge.
        float raised=step(26.5,k);
        float bloom=smoothstep(.51,.78,mottled+.05*sin(p.y*27.))*(1.-.72*raised);
        float3 patina=lerp(base,float3(.048,.368,.325),bloom*.86);
        float scratch=sin(191.*p.y+coarse*9.+4.*sin(p.z*13.))*near;
        float metal=pow(h,lerp(113.,28.,rough+bloom*.36));
        color=patina*(diffuse+.14*sky+.26*horizon)*(.75+.48*fine+.055*scratch);
        color+=float3(.99,.795,.48)*(.81*metal+.49*pow(glint,53.)+.27*edge)*(.97-.56*bloom);
        color+=float3(.28,.49,.54)*(.12+.44*edge)*horizon;
    }else if(k<29.5 || abs(k-33.)<.25 || abs(k-39.)<.25){
        float pearl=step(28.5,k);
        float3 film=.5+.5*sin(float3(.1,2.18,4.12)+nV*7.5+mottled*2.3+n.y*4.);
        float rings=sin(67.*length(p.xz)+coarse*9.-.27*p.y);
        color=lerp(color*.83,color*(.92+.049*rings*near)+film*(.093+.29*edge),pearl);
        color+=pow(h,67.)*.69+pow(glint,34.)*.37;
        color+=float3(.58,.86,.96)*(.23*horizon+.32*edge);
        if(k>32.5)color+=base*(.19+.32*wake)+film*(.064+.06*sin(1.61*time));
        if(k>38.5)color=BellInPearl(color,refl,time,d);
    }else if(k<30.5){
        float braid=.5+.5*sin(115.*(p.x+p.z)+173.*p.y+coarse*2.);
        color*=.88+.17*braid*near;
        color+=float3(.96,.34,.124)*(.28*pow(h,12.)+.38*edge);
    }else if(k<31.5){
        float grain=sin((p.x+p.z*.57)*89.+p.y*4.7+coarse*4.);
        color*=.73+.33*mottled+.12*near*grain;
        color+=float3(.83,.46,.13)*(.24*pow(h,28.)+.14*edge+.074*horizon);
    }else if(k<32.5){
        float warp=sin(p.y*144.)*sin((p.x+p.z)*132.);
        color=base*(.74+.23*light+.19*mottled+.052*warp*near);
        color+=float3(.17,.114,.062)*edge;
    }else if(k<34.5){
        float pulse=.51+.29*sin(3.17*time+p.y*2.)+.20*sin(5.31*time-p.y);
        color=base*(.71+.23*pulse+.47*wake)+float3(.49,.266,.063)*pow(nV,4.);
    }else if(k<35.5){
        color=base*diffuse*(.69+.57*mottled);
        color+=.09*edge+.12*pow(h,13.);
    }else{
        float fibre=.5+.5*sin(173.*p.x+114.*p.z+19.*sin(p.y*9.)+mottled*3.);
        color*=.92+.13*fibre*near;
        color+=float3(.691,.81,.987)*(.24*edge+.163*pow(h,15.));
        color+=base*(.13+.19*max(0.,-tilt));
    }
    return max(0.,color);
}
#endif
