#ifndef KONGLING_GROVE_LIGHT
#define KONGLING_GROVE_LIGHT
#include "IslandAir.cginc"
float _GroveMix;
float3 _GroveLight, _GroveDir, _GroveFog, _GroveSky, _GroveMid, _GroveGround;
float3 _LeafLight;
float4x4 _ToCanopy;
sampler2D _LeafCookie;

// Keep the whole orbit of a grounded camera clear. Fog belongs to distant geometry.
float ForestFogAmount(float d){
    return 1-exp(-pow(max(0,d-15)*.020,1.55));
}
float3 MistLayer(float3 c,float3 p,float d){
    // Match the new firs and open water without applying a second fog
    // layer to the ground. A thin low bank stays clear of the camera.
    if(_IslandPresence>.001 && _IslandNumber==0){
        float fog=1-exp(-pow(max(0,d-5)/max(1,_MistDistance),1.52));
        float veil=.064*(1-smoothstep(-1,2.2,p.y))*smoothstep(12,32,d);
        return lerp(c,_IslandMist,saturate(.98*fog+veil));
    }
    float depth=ForestFogAmount(d);
    float low=(1-smoothstep(-.9,2.5,p.y))*smoothstep(15,44,d);
    float3 mist=_GroveFog*lerp(float3(.67,.83,.92),float3(.94,1.02,1.04),smoothstep(18,78,d));
    return lerp(c,mist,saturate(depth*.91+low*.07));
}
float3 GroveSurface(float3 p,float3 vertex,float3 pigment,float kind,float shadow){
    float3 toEye=_WorldSpaceCameraPos-p;
    float d=length(toEye);
    float3 v=toEye/max(.001,d);
    // Mesh archives contain positions and colours only. Derive the visible
    // surface normal without editing their geometry or assuming winding.
    float3 n=cross(ddy(p),ddx(p));
    n*=rsqrt(max(1e-22,dot(n,n)));
    if(dot(v,n)<0)n=-n;
    float nl=saturate(.22+.78*dot(n,_GroveDir));
    float rim=pow(1-saturate(dot(n,v)),3);
    float3 ambient=lerp(_GroveMid,n.y>0?_GroveSky:_GroveGround,abs(n.y));
    float3 light=_GroveLight*shadow;
    if(kind==5){
        // Vertex colours already carry the painted facial shading.
        float pale=smoothstep(.48,.98,vertex.g);
        float3 skin=vertex*(float3(.973,1,1.042)+pale*float3(.166,.14,.12)+.18*nl*light);
        skin+=rim*float3(.135,.157,.142)*smoothstep(.13,.56,vertex.g);
        return skin;
    }
    if(kind==4)return vertex+float3(.31,.22,.087);
    float2 uv=mul(_ToCanopy,float4(p,1)).xy+.5;
    float shafts=tex2D(_LeafCookie,uv).a;
    float3 sun=(light+_LeafLight)*shafts*(.15+.85*nl);
    float3 fill=ambient*.68+float3(.142,.174,.213);
    float3 c=vertex*fill+float3(.009,.027,.042);
    if(kind==0 || kind==1 || kind==2) {
        float bark=kind==2?.83:.77;
        c=lerp(c,pigment*float3(.76,.86,.94),bark);
        c+=sun*(vertex*float3(.77,.69,.47)+float3(.14,.095,.023));
    }else if(kind==9 || kind==12) {
        // Keep the painted bark. Re-light the moss and the underside separately.
        float top=smoothstep(.49,1.13,p.y);
        c=lerp(pigment*float3(.82,.89,.96),vertex*fill,top*.24);
        c+=sun*(.065+vertex*(.28+.63*top));
    }else if(kind==7){
        c=float3(.53,.39,.25)*(fill+.42*sun);
    }else if(kind==8){
        c=vertex*(.64+.37*fill+.36*sun);
    }else{
        c=pigment+.2*vertex*sun;
    }
    return MistLayer(c,p,d);
}
#endif
