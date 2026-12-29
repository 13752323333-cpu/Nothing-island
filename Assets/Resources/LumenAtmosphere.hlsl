//UNITY_SHADER_NO_UPGRADE
#ifndef KONGLING_LUMEN_ATMOSPHERE
#define KONGLING_LUMEN_ATMOSPHERE
#include "ImpactRadiance.cginc"

// The weather is set in Meadow.Step, then lifted by the current chapter.
// Sample the same moving gaps as the painted ground in island coordinates.
// The orthographic model sheets retain the neutral studio responses below.
float3 _IslandSun,_IslandLight,_IslandSky,_IslandMist,_IslandOrigin;
float _IslandPresence,_SkyClock,_WaterView;
float4 _GardenBeacon;
sampler2D _WoodlandGaps;

// A common screen-door mask keeps hair, face, clothing and jewellery
// together. Only the obstructed following camera supplies this position.
float4 _TravelerLens;
void ClearNearLens(float2 pixel,float3 world)
{
    UNITY_BRANCH if (_TravelerLens.w>0. && unity_OrthoParams.w<.5) {
        float3 offset=_WorldSpaceCameraPos-_TravelerLens.xyz;
        float3 ray=world-_WorldSpaceCameraPos;
        if (dot(offset,offset)<.0001 && dot(ray,ray)<12.25) {
            float sampleAt=frac(52.982*frac(dot(floor(pixel),float2(.06711,.00584))));
            clip(sampleAt-_TravelerLens.w);
        }
    }
}

float3 LumenLight(float3 studio,float3 pigment,float3 normal,float3 view,float3 position,float weight)
{
#if defined(SHADERGRAPH_PREVIEW)
    return studio;
#else
    if(unity_OrthoParams.w>.5 || dot(_IslandSun,_IslandSun)<.2 || weight<.001)return studio;
    float3 n=normal;
    if(dot(n,view)<0)n=-n;
    float water=saturate(_WaterView);
    float forest=_IslandPresence*(1.-water);
    float3 sun=lerp(_IslandSun,float3(.23,.936,-.27),water);
    float3 key=lerp(_IslandLight,float3(.51,.89,1.13),water);
    float3 ambient=lerp(_IslandMist*.56+_IslandSky*.44,float3(.064,.39,.63),water);
    float3 local=position-_IslandOrigin;
    float2 q=local.xz-local.y*_IslandSun.xz/max(.27,_IslandSun.y);
    float2 drift=.013*float2(sin(_SkyClock*.72+q.x*.46),cos(_SkyClock*.63+q.y*.71));
    float gap=tex2D(_WoodlandGaps,q*.086+drift*.34).a;
    float dots=tex2D(_WoodlandGaps,q*.27+drift).a;
    float open=lerp(1.,.43+.57*smoothstep(.23,.84,dots*.79+gap*.36),forest);
    float up=saturate(.52+.48*n.y);
    float3 fill=lerp(float3(.41,.398,.51),float3(.625,.665,.746),up);
    fill+=ambient*float3(.24,.238,.181);
    fill*=lerp(1.,float3(.78,.95,1.),water);
    float facing=saturate(dot(n,view));
    float light=smoothstep(-.43,.94,dot(n,sun));
    float3 radiance=fill+open*light*(.082+.289*key);
    float3 crest=lerp(.75+key*.25,key,water);
    float3 halfDir=normalize(view+sun+.0001);
    float pearl=pow(saturate(dot(n,halfDir)),27)*open;
    float rim=pow(1.-facing,3.1)*(.32+.68*saturate(dot(-sun,view)));
    float bright=smoothstep(.14,.68,pigment.g);
    float3 result=lerp(pigment,studio,.28)*radiance;
    result+=crest*bright*(pearl*.108+rim*.37);
    // A moving pool of reflected light; surface swimming blends into deep water.
    if(water>0){
        float2 w=position.xz+position.y*float2(.41,-.26);
        float crestA=sin(w.x*4.7+sin(w.y*3.1)+_SkyClock*1.32);
        float crestB=cos(w.y*4.1+cos(w.x*2.1)-_SkyClock*1.04);
        float glimmer=1.-smoothstep(.025,.28,abs(crestA+.82*crestB));
        result+=float3(.063,.153,.177)*glimmer*up*water*bright;
    }
    float3 toLamp=_GardenBeacon.xyz-position;
    float r2=dot(toLamp,toLamp);
    float wick=saturate(.49+.51*dot(n,toLamp*rsqrt(.01+r2)))*_GardenBeacon.w;
    result+=float3(.47,.245,.097)*wick*bright/(1.+.61*r2);
    // A soft shoulder preserves the colour of the bright fabric and wing veins.
    float peak=max(result.r,max(result.g,result.b));
    result/=1.+max(0.,peak-.86)*.69;
    return InkLit(lerp(studio,result,weight),position,n);
#endif
}

void LumenIvory_float(float3 Pigment,float3 UnitNormal,float3 ToCamera,float3 WorldPosition,
    out float3 Paint)
{
    float3 n=normalize(UnitNormal);
    float3 view=normalize(ToCamera);
    float facing=abs(dot(n,view));
    float key=dot(n,normalize(float3(.44,.73,.52)));
    float3 base=saturate(Pigment);
    float pearl=smoothstep(.53,.76,min(base.r,min(base.g,base.b)));
    float light=smoothstep(-.42,.38,key);
    float3 shade=lerp(float3(.763,.766,.859),float3(1.,.994,.984),light);
    float wrap=(1.-light)*smoothstep(.19,.88,facing);
    float3 paint=base*shade+wrap*float3(.208,.185,.136);
    float velvet=smoothstep(.03,.12,base.r-base.b);
    paint+=float3(.043,.033,.031)*pearl*(.66+.34*facing);
    paint+=float3(.016,.0,-.023)*velvet;
    float rim=(1.-smoothstep(.06,.47,facing))*(1.-smoothstep(-.62,.19,key));
    paint=lerp(paint,float3(.96,.958,.99),rim*.45);
    paint=lerp(paint,paint*float3(.68,.62,.64),.77*(1.-smoothstep(.018,.128,facing)));
    Paint=lerp(base,paint,pearl);
    Paint=LumenLight(Paint,base,n,view,WorldPosition,1.);
#ifndef UNITY_COLORSPACE_GAMMA
    Paint = pow(abs(Paint),2.2);
#endif
}

void LumenIvory_half(half3 Pigment,half3 UnitNormal,half3 ToCamera,half3 WorldPosition,
    out half3 Paint)
{
    float3 c;
    LumenIvory_float(Pigment,UnitNormal,ToCamera,WorldPosition,c);
    Paint=c;
}

void LumenFace_float(float4 Pigment,float3 UnitNormal,float3 ToCamera,float3 WorldPosition,
    out float3 Paint)
{
    float3 n=normalize(UnitNormal);
    float3 eye=normalize(ToCamera);
    n*=dot(n,eye)<0.?-1.:1.;
    float facing=saturate(dot(n,eye));
    // The neutral portrait key remains independent of the colour of the island.
    float3 right=UNITY_MATRIX_V[0].xyz;
    float3 up=UNITY_MATRIX_V[1].xyz;
    float3 key=normalize(eye*.68-right*.57+up*.57);
    float f=dot(n,key);
    float diffuse=smoothstep(-.65,1.,f);
    float3 base=saturate(Pigment.rgb);
    float3 soft=lerp(float3(.75,.72,.797),float3(1.042,1.02,1.005),diffuse);
    float3 pigment=base*soft;
    float warmth=smoothstep(.04,.15,base.r-base.b)*smoothstep(.61,.93,base.r);
    pigment+=warmth*float3(.033,.005,.003)*(1.-abs(f));
    float rim=(1.-smoothstep(.045,.42,facing))*(1.-smoothstep(.08,.55,f));
    float pale=smoothstep(.26,.79,base.g);
    pigment=lerp(pigment,float3(.929,.949,1.),rim*.48*pale);
    pigment*=1.-.096*(1.-smoothstep(.008,.098,facing));
    Paint=lerp(base,pigment,pale);
    // Vertex alpha isolates the facial surface from the original hair and ears.
    // White diffuse key and broad, neutral fill respond only to surface normals.
    float daylight=.805+.21*smoothstep(-.69,1.,f);
    Paint=lerp(base*daylight,Paint,Pigment.a);
    Paint=LumenLight(Paint,base,n,eye,WorldPosition,Pigment.a);
#ifndef UNITY_COLORSPACE_GAMMA
    Paint=pow(abs(Paint),2.2);
#endif
}

void LumenFace_half(half4 Pigment,half3 UnitNormal,half3 ToCamera,half3 WorldPosition,
    out half3 Paint)
{
    float3 c;
    LumenFace_float(Pigment,UnitNormal,ToCamera,WorldPosition,c);
    Paint=c;
}

void LumenVeil_float(float3 Pigment,float3 UnitNormal,float3 ToCamera,float3 WorldPosition,
    out float3 Paint,out float Opacity)
{
    float edge=1.-abs(dot(normalize(UnitNormal),normalize(ToCamera)));
    float vein=smoothstep(.54,.91,Pigment.x);
    float glint=saturate(dot(normalize(UnitNormal),float3(.49,.824,.287))*.5+.5);
    float film=saturate(.45+.44*sin(9.*edge+6.6*glint+3.*Pigment.z));
    float3 membrane=lerp(float3(.49,.79,.833),float3(.846,.74,.967),film);
    membrane=lerp(membrane,float3(1.,.84,.7),smoothstep(.69,1.,edge)*.55);
    Paint=lerp(membrane,float3(1.,.938,.804),vein);
    Opacity=lerp(.262+.134*edge*edge,.814,vein);
    Paint=LumenLight(Paint,Paint,normalize(UnitNormal),normalize(ToCamera),WorldPosition,.66);
    if(unity_OrthoParams.w<.5 && dot(_IslandSun,_IslandSun)>.2)
        Opacity+=.096*smoothstep(.13,.95,edge)*(1.-vein);
#ifndef UNITY_COLORSPACE_GAMMA
    Paint = pow(abs(Paint),2.2);
#endif
}

void LumenVeil_half(half3 Pigment,half3 UnitNormal,half3 ToCamera,half3 WorldPosition,
    out half3 Paint,out half Opacity)
{
    float3 c;float a;
    LumenVeil_float(Pigment,UnitNormal,ToCamera,WorldPosition,c,a);
    Paint=c;Opacity=a;
}

#endif
