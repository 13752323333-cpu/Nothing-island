#ifndef KONGLING_HANDWORK
#define KONGLING_HANDWORK

// Authored pigments are display colours in the original built-in project.
// The BRDF, reflected sky and energy split work in linear radiance.
sampler2D _GrainAtlas;
float _Handwork;

float4 ToolMark(float2 p,float tile,float lod){
    float2 base=float2(frac(tile*.5),floor(tile*.5)*.5);
    float2 uv=base+(16.+frac(p)*224.)/512.;
    return tex2Dlod(_GrainAtlas,float4(uv,0,min(lod,4.)));
}
float TraceMip(float3 p){
    float3 width=fwidth(p)*224.;
    return max(0.,.5*log2(max(.1,dot(width,width)))-.28);
}
// Project axis-aligned solids in object space. Each normal's two components
// are slopes along that face's own UV axes. The projection weights vary
// continuously, without a dominant-axis seam around a rounded rock.
float2 CutRelief(inout float3 n,float3 p,float tile,float strength){
    float mip=TraceMip(p);
    float fade=1.-smoothstep(2.45,4.2,mip);
    float3 on=normalize(mul(n,(float3x3)unity_ObjectToWorld)+1e-6);
    float3 w=on*on;
    w*=w;w/=max(.01,w.x+w.y+w.z);
    float4 x=ToolMark(p.zy,tile,mip);
    float4 y=ToolMark(p.xz,tile,mip);
    float4 z=ToolMark(p.xy,tile,mip);
    float3 delta=float3(0,x.g-.5,x.r-.5)*w.x+
                 float3(y.r-.5,0,y.g-.5)*w.y+
                 float3(z.r-.5,z.g-.5,0)*w.z;
    delta-=on*dot(on,delta);
    float3 offset=mul(delta,(float3x3)unity_WorldToObject);
    float norm=rsqrt(max(.0001,dot(mul(on,(float3x3)unity_WorldToObject),mul(on,(float3x3)unity_WorldToObject))));
    n=normalize(n+offset*(norm*strength*fade));
    return lerp(float2(.5,.15),(x.ba*w.x+y.ba*w.y+z.ba*w.z),fade);
}
// The static river stones already use a continuous, tilted moss projection.
// Apply its two height derivatives in world space with one filtered sample.
float2 StoneRelief(inout float3 n,float3 p){
    const float3 u=float3(1.,.37,0.),v=float3(0.,.58,1.);
    float2 uv=float2(dot(p,u),dot(p,v));
    float mip=TraceMip(float3(uv,0.));
    float fade=1.-smoothstep(2.5,4.2,mip);
    float4 mark=ToolMark(uv,1.,mip);
    float3 delta=u*(mark.x-.5)+v*(mark.y-.5);
    n=normalize(n+(delta-n*dot(delta,n))*fade*.86);
    return lerp(float2(.5,.15),mark.ba,fade);
}
// The artisan's shoes flex. Follow the authored panel coordinates and form
// their tangent frame from the deformed surface, including mirrored UVs.
float2 SewnRelief(inout float3 n,float3 p,float2 uv,float tile,float strength){
    float2 a=ddx(uv),b=ddy(uv);
    float footprint=max(dot(a,a),dot(b,b))*50176.;
    float mip=.5*log2(max(1.,footprint));
    float4 data=ToolMark(uv,tile,mip);
    float3 dx=cross(ddy(p),n),dy=cross(n,ddx(p));
    float3 u=dx*a.x+dy*b.x,v=dx*a.y+dy*b.y;
    float inv=rsqrt(max(1e-16,max(dot(u,u),dot(v,v))));
    float fade=1.-smoothstep(2.7,4.2,mip);
    n=normalize(n+(u*(data.r-.5)+v*(data.g-.5))*(inv*strength*fade));
    return lerp(float2(.5,.15),data.ba,fade);
}

float3 IslandBRDF(float3 pigment,float3 n,float3 v,float3 l,float3 sun,
                  float shade,float ao,float roughness,float metal){
    const float pi=3.14159265;
    float3 albedo=GammaToLinearSpace(saturate(pigment));
    float3 h=normalize(l+v+.00001);
    float nv=max(.025,saturate(dot(n,v)));
    float nl=saturate(dot(n,l));
    float nh=saturate(dot(n,h));
    float vh=saturate(dot(v,h));
    float rough=clamp(roughness,.18,.96);
    float a=rough*rough,a2=a*a;
    float denom=nh*nh*(a2-1.)+1.;
    float D=a2/(pi*denom*denom);
    // Correlated Smith visibility, GGX distribution, Schlick reflectance.
    float G=.5/max(.001,nl*sqrt(nv*nv*(1.-a2)+a2)+nv*sqrt(nl*nl*(1.-a2)+a2));
    float3 f0=lerp(.04,albedo,metal);
    float3 F=f0+(1.-f0)*pow(1.-vh,5.);
    float3 kd=(1.-F)*(1.-metal);
    float3 direct=(kd*albedo/pi+F*D*G)*nl*shade*GammaToLinearSpace(saturate(sun))*2.92;
    float3 r=reflect(-v,n);
    float sky=smoothstep(-.26-.37*rough,.25+.5*rough,r.y);
    float3 ambient=lerp(float3(.162,.124,.094),float3(.57,.668,.712),.5+.5*n.y);
    float3 environment=lerp(float3(.136,.099,.072),float3(.717,.823,.919),sky);
    float horizon=exp2(-abs(r.y-.075)*lerp(24.,3.,rough));
    environment+=float3(.84,.681,.44)*horizon*(1.-rough);
    float3 fr=f0+(max(1.-rough,f0)-f0)*pow(1.-nv,5.);
    float3 indirect=(1.-metal)*(1.-fr)*albedo*ambient+
                    fr*environment*(1.-.62*rough);
    float3 hdr=direct+indirect*ao;
    // Soft shoulder for specular peaks. Preserve the hue of brushed brass.
    float peak=max(hdr.r,max(hdr.g,hdr.b));
    float roll=max(0.,peak-.68);
    hdr*=(peak-roll+roll/(1.+roll*1.85))/max(.0001,peak);
    return LinearToGammaSpace(max(0.,hdr));
}
#endif
