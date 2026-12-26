#ifndef KONG_REEF_STROKE
#define KONG_REEF_STROKE
float4 _FinBeat;

// All surfaces, including the water-clear skin and the luminous canals,
// bind to the same object-space stroke. No phase resets on turns or LOD.
void MoonStroke(inout float3 p,inout float3 n,float pulse){
    float low=saturate(-p.y*.37);
    float bell=smoothstep(-.52,.48,p.y);
    float pressure=sin(pulse-.72*p.y+.3);
    float scale=1-(.08+.046*bell)*pressure*(1-low);
    p.xz*=scale;
    p.y+=.103*pressure*(.66+bell);
    p.x+=low*.25*sin(pulse+p.y*1.84);
    p.z+=low*.12*cos(pulse*.75+p.y*2.13);
    n.xz/=scale;
}
void ReefStroke(inout float3 p,inout float3 n,float family,float k){
    float phase=_FinBeat.x;
    float strength=1+.28*_FinBeat.y;
    float wing=step(11.5,k);
    if(family<1.5){
        MoonStroke(p,n,phase);
    }else if(abs(family-4)<.1){
        float reach=max(0,abs(p.x)-.27);
        float wave=phase-reach*.86+.42*p.z;
        float amp=reach*.339*strength;
        p.y+=amp*sin(wave);
        n.x-=sign(p.x)*n.y*step(.27,abs(p.x))*(.339*strength*sin(wave)-.86*amp*cos(wave));
        n.z-=n.y*.42*amp*cos(wave);
        float trail=max(0,-1.11-p.z);
        p.x+=.183*trail*sin(phase+p.z*1.14);
    }else if(abs(family-5)<.1){
        float look=.148*sin(.5*phase)*smoothstep(.945,1.264,p.z)*(1.-wing);
        float2 neck=p.xz-float2(0.,1.08);
        float ca=cos(look),sa=sin(look);
        p.xz=float2(neck.x*ca+neck.y*sa,neck.y*ca-neck.x*sa)+float2(0.,1.08);
        n.xz=float2(n.x*ca+n.z*sa,n.z*ca-n.x*sa);
        float front=smoothstep(-1.21,-.53,p.z);
        float origin=lerp(.41,.68,front);
        float s=sign(p.x);
        float extent=max(0,abs(p.x)-origin);
        float angle=wing*strength*lerp(.29,.48,front)*sin(phase-.61*extent+.39*p.z);
        float cs=cos(angle),sn=sin(angle)*s;
        float2 axis=float2(origin*s,-.12);
        float2 q=p.xy-axis;
        p.xy=axis+float2(q.x*cs-q.y*sn,q.x*sn+q.y*cs);
        n.xy=float2(n.x*cs-n.y*sn,n.x*sn+n.y*cs);
    }else if(abs(family-3)<.1){
        float curl=saturate(-.39-p.y);
        p.x+=curl*.12*sin(phase+p.y*2.71);
        p.z+=curl*.083*cos(phase+p.x*4.4);
        p.x+=wing*sign(p.x)*max(0,abs(p.x)-.21)*.51*sin(phase*3.-p.y*3.71);
    }else{
        float u=max(0,.16-p.z);
        float wave=phase+2.07*p.z;
        float flow=(abs(family-6)<.2?.324:.174)*strength;
        float y=sin(wave);
        p.x+=flow*u*y;
        n.z+=flow*step(p.z,.16)*n.x*(y-2.07*u*cos(wave));
        float fan=wing*max(0,abs(p.x)-.22)*.41;
        p.x+=fan*sign(p.x)*sin(phase*1.5+p.y*4.1);
        p.y+=fan*cos(phase*1.5+p.y*4.1);
    }
}
#endif
