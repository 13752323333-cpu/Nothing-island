#ifndef KONG_HARBOR_STROKE
#define KONG_HARBOR_STROKE

// _FinBeat is unique to a resident. x is continuous motion phase, y is
// the response to a bell or a change of mood. All distances are local.
void QuayStroke(inout float3 p,inout float3 n,float family,float k){
    float t=_FinBeat.x;
    float strength=_FinBeat.y;
    float wing=step(11.5,k),limb=step(10.5,k)-wing;
    float side=sign(p.x);
    float spread=1.+strength;
    if(family<8.5){
        float leg=smoothstep(.3,.74,abs(p.x))*(1.-wing);
        float swing=sin(t+side*1.57+limb*3.14);
        float lift=leg*(1.-smoothstep(-.04,.17,p.y));
        p.z+=lift*.073*swing*spread;
        p.y+=lift*.054*max(0.,cos(t+side*1.57+limb*3.14))*spread;
        float grip=wing*smoothstep(.38,1.08,p.z);
        p.y+=grip*(.052+.054*sin(t+.87*side)+max(strength,0.)*.22);
        p.x-=grip*side*(.076*sin(.6*t)+.092*max(0.,-strength));
        p.z-=grip*.19*max(0.,-strength);
    }else if(family<9.5){
        float reach=max(0.,abs(p.x)-.127);
        float angle=.635*sin(t-.83*reach)*spread;
        p.x+=wing*side*reach*(cos(angle)-1.);
        p.z+=wing*reach*sin(angle);
        n.x-=wing*side*n.z*sin(angle);
        p.z+=.107*sin(t+.61*p.y)*saturate(-p.y);
    }else if(family<10.5){
        float u=max(0.,.629-p.z);
        float wave=t+3.13*p.z;
        p.x+=.094*u*sin(wave)*spread;
        n.z-=.094*step(.001,u)*(3.13*u*cos(wave)-sin(wave))*n.x*spread;
        p.y-=limb*smoothstep(.72,1.13,p.z)*(.012+.012*sin(t*.58));
    }else if(family<11.5){
        float reach=max(0.,abs(p.x)-.122);
        float theta=.098*sin(t*.41)+.15*strength;
        p.y+=wing*reach*theta;
        n.x-=wing*side*n.y*theta;
        p.x+=.136*max(0.,-p.z-.25)*sin(t+2.6*p.z)*(1.-wing);
    }else if(family<12.5){
        // Only the flexible belly distends. The eye sockets, flanks near
        // the paired fins and the caudal peduncle stay almost stationary.
        float u=1.-smoothstep(.14,.51,abs(p.z-.022));
        float swell=u*saturate(strength)*(1.-wing);
        float bag=swell*(1.-smoothstep(-.25,.034,p.y));
        float bulk=1.+.22*swell+.53*bag;
        p.x*=bulk;
        p.y=p.y*(1.+.36*swell+.58*bag)-.11*bag;
        n.x/=bulk;
        n.y/=1.+.9*bag;
        float joint=smoothstep(.286,.533,abs(p.x));
        p.z+=wing*joint*.076*sin(t);
        p.x+=wing*.057*saturate(strength);
        p.x+=.196*max(0.,-p.z-.496)*sin(.61*t+3*p.z);
    }else if(family<13.5){
        float reach=max(0.,abs(p.x)-.251);
        float a=.67*sin(t-.74*reach)*spread;
        p.y+=wing*reach*a;
        n.x-=wing*side*n.y*a;
        float web=saturate(-p.y*1.48);
        float gather=.17*web*web*sin(t-1.62*p.y);
        p.xz*=1.+gather;
        p.y+=.067*web*web*sin(t+p.z*3.17+p.x*1.86);
        n.y+=.5*web*gather;
    }else{
        float leaf=limb*.081*sin(t*.63+4.3*p.z+1.6*p.y)*abs(p.y);
        p.x+=leaf+.096*max(0.,-p.z-.46)*sin(t+1.7*p.z);
        p.x+=wing*.036*sin(6.*t+27.*p.z);
    }
}
#endif
